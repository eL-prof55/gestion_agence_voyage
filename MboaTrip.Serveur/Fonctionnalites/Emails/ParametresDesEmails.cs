namespace MboaTrip.Serveur.Fonctionnalites.Emails;

public class ParametresDesEmails
{
    public ParametresDesEmails(IConfiguration configuration)
    {
        ServeurSmtp = configuration["Email:ServeurSmtp"] ?? "";
        Port = configuration.GetValue("Email:Port", 587);
        UtiliserSsl = configuration.GetValue("Email:UtiliserSsl", true);
        AdresseDeLExpediteur = configuration["Email:AdresseDeLExpediteur"] ?? "";
        NomDeLExpediteur = configuration["Email:NomDeLExpediteur"] ?? "MboaTrip · Touristique Express";
        Utilisateur = configuration["Email:Utilisateur"] ?? AdresseDeLExpediteur;
        MotDePasse = configuration["Email:MotDePasse"] ?? "";
        Destinataires = (configuration["Email:Destinataires"] ?? "")
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();
    }

    public string ServeurSmtp { get; }
    public int Port { get; }
    public bool UtiliserSsl { get; }
    public string AdresseDeLExpediteur { get; }
    public string NomDeLExpediteur { get; }
    public string Utilisateur { get; }
    public string MotDePasse { get; }
    public IReadOnlyList<string> Destinataires { get; }

    public bool EstConfigure => ServeurSmtp != "" && AdresseDeLExpediteur != "" && MotDePasse != "" && Destinataires.Count > 0;
}
