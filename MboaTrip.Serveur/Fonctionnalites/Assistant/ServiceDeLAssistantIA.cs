using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using MboaTrip.Commun.Assistant;
using MboaTrip.Serveur.Fonctionnalites.ActivityTrace;
using MboaTrip.Serveur.Fonctionnalites.Securite;

namespace MboaTrip.Serveur.Fonctionnalites.Assistant;

public class ServiceDeLAssistantIA
{
    private const int LongueurMaximumDUneQuestion = 1000;
    private const int NombreMaximumDeMessagesDHistorique = 8;
    private const int LongueurMaximumDUnMessageDHistorique = 1500;

    private static readonly System.Globalization.CultureInfo CultureFrancaise = new("fr-FR");

    private readonly ParametresDeLAssistant parametres;
    private readonly ConstructeurDuContexte constructeurDuContexte;
    private readonly LimiteurDeQuestions limiteurDeQuestions;
    private readonly IHttpClientFactory fabriqueDeClientsHttp;
    private readonly ServiceActivityTrace serviceActivityTrace;
    private readonly ILogger<ServiceDeLAssistantIA> journal;

    public ServiceDeLAssistantIA(ParametresDeLAssistant parametres, ConstructeurDuContexte constructeurDuContexte, LimiteurDeQuestions limiteurDeQuestions,
        IHttpClientFactory fabriqueDeClientsHttp, ServiceActivityTrace serviceActivityTrace, ILogger<ServiceDeLAssistantIA> journal)
    {
        this.parametres = parametres;
        this.constructeurDuContexte = constructeurDuContexte;
        this.limiteurDeQuestions = limiteurDeQuestions;
        this.fabriqueDeClientsHttp = fabriqueDeClientsHttp;
        this.serviceActivityTrace = serviceActivityTrace;
        this.journal = journal;
    }

    public EtatDeLAssistant LireLEtat(string role)
        => new(parametres.EstConfigure, parametres.Fournisseur, QuestionsSuggereesParRole.PourLeRole(role));

    public async Task<(string? Erreur, ReponseDeLAssistant? Reponse)> PoserUneQuestionAsync(DemandeALAssistant demande, EmployeConnecte employe)
    {
        if (!parametres.EstConfigure)
            return ("L'assistant IA n'est pas encore activé : l'administrateur doit mettre la clé API dans appsettings.json du serveur (section « AssistantIA »).", null);
        string question = demande.Question.Trim();
        if (question.Length == 0)
            return ("Écrivez votre question.", null);
        if (question.Length > LongueurMaximumDUneQuestion)
            return ($"La question est trop longue (maximum {LongueurMaximumDUneQuestion} caractères).", null);
        if (!limiteurDeQuestions.LEmployePeutPoserUneQuestion(employe.Identifiant, parametres.QuestionsMaximumParHeure))
            return ($"Vous avez déjà posé {parametres.QuestionsMaximumParHeure} questions cette heure-ci. Réessayez plus tard.", null);

        string consignes = ConstruireLesConsignes(employe);
        List<MessageDeLAssistant> conversation = PreparerLaConversation(demande.Historique, question);

        try
        {
            string reponse = parametres.Fournisseur == ParametresDeLAssistant.FournisseurAnthropic
                ? await DemanderAAnthropicAsync(consignes, conversation)
                : await DemanderAUnServiceCompatibleOpenAIAsync(consignes, conversation);
            serviceActivityTrace.Enregistrer(employe, "Question à l'assistant IA", $"{question.Length} caractères");
            return (null, new ReponseDeLAssistant(reponse.Trim()));
        }
        catch (ErreurDuFournisseurIA erreur)
        {
            journal.LogWarning("Assistant IA : {Message}", erreur.Message);
            return (erreur.Message, null);
        }
        catch (Exception erreur) when (erreur is HttpRequestException or TaskCanceledException)
        {
            journal.LogWarning(erreur, "Assistant IA injoignable");
            return ("Le service d'intelligence artificielle ne répond pas. Le serveur a-t-il accès à Internet ?", null);
        }
    }

    private string ConstruireLesConsignes(EmployeConnecte employe)
        => $"""
            Tu es l'assistant de MboaTrip, le logiciel de gestion de l'agence de voyage Touristique Express au Cameroun (bus entre les villes).
            Tu parles à {employe.NomComplet}, qui a le rôle « {employe.Role} ». Nous sommes le {DateTime.Now.ToString("dddd dd MMMM yyyy 'à' HH:mm", CultureFrancaise)}.

            Règles :
            - Réponds en français simple, en 6 phrases maximum ou une courte liste. Les montants sont en FCFA.
            - Utilise seulement les données ci-dessous pour les chiffres, départs, caisses et missions. Si une information n'y est pas, dis-le franchement : n'invente jamais.
            - Tu ne peux rien modifier dans MboaTrip. Pour agir, indique l'écran à ouvrir. Écrans de ce rôle : {GuideDesEcransParRole.DecrireLesEcrans(employe.Role)}
            - Refuse poliment d'aider à contourner une règle de l'agence (caisse, remboursement, sécurité, repos des chauffeurs, vitesse).
            - En cas d'urgence sur la route (accident, malaise, agression) : dis d'utiliser le bouton URGENCE et d'appeler le 117 (police), le 118 (pompiers) ou le 119 (urgence médicale).
            - Ne demande jamais de mot de passe, de code PIN Mobile Money ni de numéro de carte.

            Données de l'agence en ce moment :
            {constructeurDuContexte.ConstruirePourLEmploye(employe)}
            """;

    private static List<MessageDeLAssistant> PreparerLaConversation(List<MessageDeLAssistant> historique, string question)
    {
        List<MessageDeLAssistant> conversation = historique
            .TakeLast(NombreMaximumDeMessagesDHistorique)
            .Select(message => message with
            {
                Texte = message.Texte.Length > LongueurMaximumDUnMessageDHistorique ? message.Texte[..LongueurMaximumDUnMessageDHistorique] : message.Texte
            })
            .SkipWhile(message => !message.EstDeLEmploye)
            .ToList();
        conversation.Add(new MessageDeLAssistant(true, question));

        var conversationAlternee = new List<MessageDeLAssistant>();
        foreach (MessageDeLAssistant message in conversation)
        {
            if (conversationAlternee.Count > 0 && conversationAlternee[^1].EstDeLEmploye == message.EstDeLEmploye)
                conversationAlternee[^1] = message with { Texte = $"{conversationAlternee[^1].Texte}\n{message.Texte}" };
            else
                conversationAlternee.Add(message);
        }
        return conversationAlternee;
    }

    private async Task<string> DemanderAAnthropicAsync(string consignes, List<MessageDeLAssistant> conversation)
    {
        var corps = new JsonObject
        {
            ["model"] = parametres.Modele,
            ["max_tokens"] = parametres.LongueurMaximumDeLaReponse,
            ["system"] = consignes,
            ["messages"] = new JsonArray(conversation.Select(message => (JsonNode)new JsonObject
            {
                ["role"] = message.EstDeLEmploye ? "user" : "assistant",
                ["content"] = message.Texte
            }).ToArray())
        };
        using var requete = new HttpRequestMessage(HttpMethod.Post, $"{parametres.AdresseDeLApi}/messages")
        {
            Content = new StringContent(corps.ToJsonString(), Encoding.UTF8, "application/json")
        };
        requete.Headers.Add("x-api-key", parametres.CleApi);
        requete.Headers.Add("anthropic-version", "2023-06-01");

        JsonNode reponse = await EnvoyerAsync(requete);
        return reponse["content"]?.AsArray()
                   .Where(bloc => bloc?["type"]?.GetValue<string>() == "text")
                   .Select(bloc => bloc!["text"]!.GetValue<string>())
                   .Aggregate("", (texte, morceau) => texte + morceau)
               ?? throw new ErreurDuFournisseurIA("Réponse vide de l'assistant.");
    }

    private async Task<string> DemanderAUnServiceCompatibleOpenAIAsync(string consignes, List<MessageDeLAssistant> conversation)
    {
        var messages = new JsonArray { new JsonObject { ["role"] = "system", ["content"] = consignes } };
        foreach (MessageDeLAssistant message in conversation)
            messages.Add(new JsonObject { ["role"] = message.EstDeLEmploye ? "user" : "assistant", ["content"] = message.Texte });
        var corps = new JsonObject
        {
            ["model"] = parametres.Modele,
            ["max_tokens"] = parametres.LongueurMaximumDeLaReponse,
            ["messages"] = messages
        };
        using var requete = new HttpRequestMessage(HttpMethod.Post, $"{parametres.AdresseDeLApi}/chat/completions")
        {
            Content = new StringContent(corps.ToJsonString(), Encoding.UTF8, "application/json")
        };
        requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", parametres.CleApi);

        JsonNode reponse = await EnvoyerAsync(requete);
        return reponse["choices"]?[0]?["message"]?["content"]?.GetValue<string>()
               ?? throw new ErreurDuFournisseurIA("Réponse vide de l'assistant.");
    }

    private async Task<JsonNode> EnvoyerAsync(HttpRequestMessage requete)
    {
        HttpClient clientHttp = fabriqueDeClientsHttp.CreateClient("AssistantIA");
        clientHttp.Timeout = TimeSpan.FromSeconds(60);
        using HttpResponseMessage reponse = await clientHttp.SendAsync(requete);
        string contenu = await reponse.Content.ReadAsStringAsync();
        if (!reponse.IsSuccessStatusCode)
            throw new ErreurDuFournisseurIA(reponse.StatusCode switch
            {
                HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => "La clé API de l'assistant est refusée. L'administrateur doit la vérifier dans appsettings.json.",
                HttpStatusCode.TooManyRequests => "Le quota de l'assistant IA est atteint pour le moment. Réessayez dans quelques minutes.",
                HttpStatusCode.NotFound => "Le modèle d'IA configuré est introuvable. Vérifiez « Modele » dans appsettings.json.",
                _ => $"Le service d'IA a répondu une erreur ({(int)reponse.StatusCode})."
            });
        return JsonNode.Parse(contenu) ?? throw new ErreurDuFournisseurIA("Réponse illisible de l'assistant.");
    }
}

public class ErreurDuFournisseurIA : Exception
{
    public ErreurDuFournisseurIA(string message) : base(message) { }
}
