namespace MboaTrip.Commun.Rapports;

public record DemandeDeRapport(string TypeDeRapport, DateTime Debut, DateTime Fin, bool EnvoyerParEmail);

public record RapportGenereAffiche(
    int Identifiant,
    string TypeDeRapport,
    DateTime Debut,
    DateTime Fin,
    DateTime DateDeGeneration,
    string GenerePar,
    string NomDuFichier,
    bool EnvoyeParEmail,
    string ErreurDEnvoi,
    string Resume);

public record DocumentPdf(string NomDuFichier, string ContenuEnBase64);

public record EtatDeLEnvoiDesEmails(bool EstConfigure, int NombreDeDestinataires, string HeureDuRapportJournalier);
