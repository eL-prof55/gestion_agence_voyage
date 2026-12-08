using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MboaTrip.Commun.ActivityTrace;
using MboaTrip.Commun.Comptes;
using MboaTrip.Commun.Connexion;
using MboaTrip.Postes.Configuration;
using MboaTrip.Postes.Session;

namespace MboaTrip.Postes.Serveur;

public static class ClientDuServeur
{
    private const string MessageServeurInjoignable = "Le serveur de l'agence ne répond pas. Vérifiez le réseau local.";

    private static readonly HttpClient clientHttp = CreerLeClientHttp();

    private static HttpClient CreerLeClientHttp()
    {
        var client = new HttpClient
        {
            BaseAddress = new Uri(ParametresDuPoste.Actuels.AdresseDuServeur),
            Timeout = TimeSpan.FromSeconds(30)
        };
        client.DefaultRequestHeaders.Add("X-Nom-Du-Poste", ParametresDuPoste.Actuels.NomDuPoste);
        return client;
    }

    public static async Task<bool> LeServeurRepondAsync()
    {
        try
        {
            using HttpResponseMessage reponse = await clientHttp.GetAsync("api/sante");
            return reponse.IsSuccessStatusCode;
        }
        catch (HttpRequestException) { return false; }
        catch (TaskCanceledException) { return false; }
    }

    public static async Task<ReponseDeConnexion> SeConnecterAsync(string identifiant, string motDePasse, string codeDeDoubleAuthentification = "")
    {
        var demande = new DemandeDeConnexion(identifiant, motDePasse, ParametresDuPoste.Actuels.NomDuPoste, codeDeDoubleAuthentification.Trim());
        try
        {
            using HttpResponseMessage reponse = await clientHttp.PostAsJsonAsync("api/connexion", demande);
            if (reponse.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
                return ReponseEnErreur("Trop d'essais depuis ce poste. Attendez une minute.");
            ReponseDeConnexion? resultat = await reponse.Content.ReadFromJsonAsync<ReponseDeConnexion>();
            return resultat ?? ReponseEnErreur("Réponse vide du serveur.");
        }
        catch (HttpRequestException) { return ReponseEnErreur(MessageServeurInjoignable); }
        catch (TaskCanceledException) { return ReponseEnErreur(MessageServeurInjoignable); }
    }

    public static Task<string?> ChangerLeMotDePasseAsync(string ancienMotDePasse, string nouveauMotDePasse)
        => EnvoyerAsync("api/connexion/changer-mot-de-passe", new DemandeDeChangementDuMotDePasse(ancienMotDePasse, nouveauMotDePasse));

    public static Task<string?> DemanderUnCompteAsync(DemandeDeCompte demande)
        => EnvoyerAsync("api/comptes/demande", demande);

    public static Task<string?> TracerUneOperationAsync(string action, string detail)
        => EnvoyerAsync("api/activity-trace", new DemandeDeTrace(action, detail));

    internal static async Task<string?> EnvoyerAsync<TContenu>(string adresse, TContenu contenu)
    {
        try
        {
            using var requete = new HttpRequestMessage(HttpMethod.Post, adresse) { Content = JsonContent.Create(contenu) };
            AjouterLeJetonDeLaSession(requete);

            using HttpResponseMessage reponse = await clientHttp.SendAsync(requete);
            if (reponse.IsSuccessStatusCode)
                return null;
            return await LireLeMessageDErreurAsync(reponse);
        }
        catch (HttpRequestException) { return MessageServeurInjoignable; }
        catch (TaskCanceledException) { return MessageServeurInjoignable; }
    }

    internal static async Task<ReponseDuServeur<TResultat>> LireAsync<TResultat>(string adresse)
    {
        try
        {
            using var requete = new HttpRequestMessage(HttpMethod.Get, adresse);
            AjouterLeJetonDeLaSession(requete);

            using HttpResponseMessage reponse = await clientHttp.SendAsync(requete);
            if (!reponse.IsSuccessStatusCode)
                return ReponseDuServeur<TResultat>.Echec(await LireLeMessageDErreurAsync(reponse));

            TResultat? resultat = await reponse.Content.ReadFromJsonAsync<TResultat>();
            return resultat is null
                ? ReponseDuServeur<TResultat>.Echec("Réponse vide du serveur.")
                : ReponseDuServeur<TResultat>.Reussite(resultat);
        }
        catch (HttpRequestException) { return ReponseDuServeur<TResultat>.Echec(MessageServeurInjoignable); }
        catch (TaskCanceledException) { return ReponseDuServeur<TResultat>.Echec(MessageServeurInjoignable); }
    }

    internal static async Task<ReponseDuServeur<TResultat>> EnvoyerEtLireAsync<TContenu, TResultat>(string adresse, TContenu contenu)
    {
        try
        {
            using var requete = new HttpRequestMessage(HttpMethod.Post, adresse) { Content = JsonContent.Create(contenu) };
            AjouterLeJetonDeLaSession(requete);

            using HttpResponseMessage reponse = await clientHttp.SendAsync(requete);
            if (!reponse.IsSuccessStatusCode)
                return ReponseDuServeur<TResultat>.Echec(await LireLeMessageDErreurAsync(reponse));

            TResultat? resultat = await reponse.Content.ReadFromJsonAsync<TResultat>();
            return resultat is null
                ? ReponseDuServeur<TResultat>.Echec("Réponse vide du serveur.")
                : ReponseDuServeur<TResultat>.Reussite(resultat);
        }
        catch (HttpRequestException) { return ReponseDuServeur<TResultat>.Echec(MessageServeurInjoignable); }
        catch (TaskCanceledException) { return ReponseDuServeur<TResultat>.Echec(MessageServeurInjoignable); }
    }

    private static void AjouterLeJetonDeLaSession(HttpRequestMessage requete)
    {
        if (SessionDuPoste.EstOuverte)
            requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", SessionDuPoste.Jeton);
    }

    private static async Task<string> LireLeMessageDErreurAsync(HttpResponseMessage reponse)
    {
        if (reponse.StatusCode == HttpStatusCode.Unauthorized)
            return "Votre session a expiré. Déconnectez-vous puis reconnectez-vous.";
        if (reponse.StatusCode == HttpStatusCode.Forbidden)
            return "Votre rôle ne permet pas cette action.";

        string message = await reponse.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(message) || message.TrimStart().StartsWith('{'))
            return $"Refusé par le serveur ({(int)reponse.StatusCode}).";
        return message.Trim('"');
    }

    private static ReponseDeConnexion ReponseEnErreur(string message)
        => new(false, message, "", DateTime.MinValue, 0, "", "", [], false);
}
