using MboaTrip.Commun.Comptes;
using MboaTrip.Commun.Roles;
using MboaTrip.Serveur.Fonctionnalites.Comptes;
using MboaTrip.Serveur.Fonctionnalites.Securite;

namespace MboaTrip.Serveur.BaseDeDonnees;

public static class DonneesDeDepart
{
    public static void CreerLePremierAdministrateurSiAucunCompte(BaseDeDonneesMboaTrip baseDeDonnees, IConfiguration configuration)
    {
        if (baseDeDonnees.Employes.Any())
            return;

        string identifiant = configuration["PremierAdministrateur:Identifiant"] ?? "600000001";
        string motDePasseTemporaire = configuration["PremierAdministrateur:MotDePasseTemporaire"] ?? "";
        if (string.IsNullOrWhiteSpace(motDePasseTemporaire) || motDePasseTemporaire.Length < 12)
            throw new InvalidOperationException("Définissez PremierAdministrateur__MotDePasseTemporaire (12 caractères minimum) avant le premier démarrage.");

        baseDeDonnees.Employes.Add(new Employe
        {
            Identifiant = identifiant,
            Nom = "ADMINISTRATEUR",
            Prenom = "Principal",
            Telephone = identifiant,
            Role = NomsDesRoles.Administrateur,
            Statut = StatutsDuCompte.Actif,
            EmpreinteDuMotDePasse = HachageDesMotsDePasse.CalculerLEmpreinte(motDePasseTemporaire),
            DoitChangerSonMotDePasse = true,
            DateDeCreation = DateTime.Now
        });
        baseDeDonnees.SaveChanges();
    }
}
