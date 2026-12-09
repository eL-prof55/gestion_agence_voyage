namespace MboaTrip.Serveur.Fonctionnalites.Assistant;

public class ParametresDeLAssistant
{
    public const string FournisseurAnthropic = "Anthropic";
    public const string FournisseurCompatibleOpenAI = "OpenAI";

    public ParametresDeLAssistant(IConfiguration configuration)
    {
        Fournisseur = configuration["AssistantIA:Fournisseur"] ?? FournisseurAnthropic;
        CleApi = configuration["AssistantIA:CleApi"] ?? "";
        Modele = configuration["AssistantIA:Modele"] ?? (Fournisseur == FournisseurAnthropic ? "claude-haiku-5-5" : "");
        string adresseParDefaut = Fournisseur == FournisseurAnthropic ? "https://api.anthropic.com/v1" : "https://api.openai.com/v1";
        AdresseDeLApi = (configuration["AssistantIA:AdresseDeLApi"] is { Length: > 0 } adresse ? adresse : adresseParDefaut).TrimEnd('/');
        QuestionsMaximumParHeure = configuration.GetValue("AssistantIA:QuestionsMaximumParHeure", 30);
        LongueurMaximumDeLaReponse = configuration.GetValue("AssistantIA:LongueurMaximumDeLaReponseEnJetons", 700);
    }

    public string Fournisseur { get; }
    public string CleApi { get; }
    public string Modele { get; }
    public string AdresseDeLApi { get; }
    public int QuestionsMaximumParHeure { get; }
    public int LongueurMaximumDeLaReponse { get; }

    public bool EstConfigure => CleApi != "" && Modele != "" && (Fournisseur == FournisseurAnthropic || Fournisseur == FournisseurCompatibleOpenAI);
}
