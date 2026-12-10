using System.Text.Json;
using MboaTrip.Commun.Comptes;
using MboaTrip.Serveur.Fonctionnalites.Comptes;
using MboaTrip.Serveur.Fonctionnalites.Securite;

namespace MboaTrip.Serveur.BaseDeDonnees;

public static class ReinitialisationDUnMotDePasse
{
    public const string NomDuFichierDeReinitialisation = "reinitialisation.json";
    private const int LongueurMinimaleDuMotDePasseTemporaire = 12;

    private record DemandeDeReinitialisation(string Identifiant, string NouveauMotDePasseTemporaire, bool DesactiverLaDoubleAuthentification);

    public static void AppliquerSiLeFichierExiste(BaseDeDonneesMboaTrip baseDeDonnees, string dossierDuServeur, ILogger journal)
    {
        string cheminDuFichier = Path.Combine(dossierDuServeur, NomDuFichierDeReinitialisation);
        if (!File.Exists(cheminDuFichier))
            return;

        DemandeDeReinitialisation? demande;
        try
        {
            demande = JsonSerializer.Deserialize<DemandeDeReinitialisation>(File.ReadAllText(cheminDuFichier));
        }
        catch (JsonException)
        {
            journal.LogWarning("Réinitialisation ignorée : {Fichier} est mal écrit.", NomDuFichierDeReinitialisation);
            return;
        }

        if (demande is null || string.IsNullOrWhiteSpace(demande.Identifiant)
            || (demande.NouveauMotDePasseTemporaire ?? "").Length < LongueurMinimaleDuMotDePasseTemporaire)
        {
            journal.LogWarning("Réinitialisation ignorée : identifiant vide ou mot de passe temporaire de moins de {Longueur} caractères.", LongueurMinimaleDuMotDePasseTemporaire);
            return;
        }

        Employe? employe = baseDeDonnees.Employes.FirstOrDefault(compte => compte.Identifiant == demande.Identifiant);
        if (employe is null)
        {
            journal.LogWarning("Réinitialisation impossible : aucun compte avec l'identifiant {Identifiant}.", demande.Identifiant);
            return;
        }

        employe.EmpreinteDuMotDePasse = HachageDesMotsDePasse.CalculerLEmpreinte(demande.NouveauMotDePasseTemporaire!);
        employe.DoitChangerSonMotDePasse = true;
        employe.NombreDEchecsConsecutifs = 0;
        employe.BloqueJusquA = null;
        employe.Statut = StatutsDuCompte.Actif;

        if (demande.DesactiverLaDoubleAuthentification)
        {
            DoubleAuthentification? doubleAuthentification = baseDeDonnees.DoublesAuthentifications.FirstOrDefault(code => code.EmployeId == employe.Id);
            if (doubleAuthentification is not null)
                baseDeDonnees.DoublesAuthentifications.Remove(doubleAuthentification);
        }

        baseDeDonnees.SaveChanges();
        File.Delete(cheminDuFichier);
        journal.LogWarning("Mot de passe du compte {Identifiant} réinitialisé. Le fichier {Fichier} a été supprimé. Connectez-vous et choisissez un nouveau mot de passe.",
            demande.Identifiant, NomDuFichierDeReinitialisation);
    }
}
