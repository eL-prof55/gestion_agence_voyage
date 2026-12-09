using MboaTrip.Commun.Exports;
using MboaTrip.Commun.Roles;
using MboaTrip.Serveur.BaseDeDonnees;
using MboaTrip.Serveur.Fonctionnalites.Billets;
using MboaTrip.Serveur.Fonctionnalites.Securite;

namespace MboaTrip.Serveur.Fonctionnalites.Exports;

public class ServiceDesExports
{
    private readonly BaseDeDonneesMboaTrip baseDeDonnees;

    public ServiceDesExports(BaseDeDonneesMboaTrip baseDeDonnees) => this.baseDeDonnees = baseDeDonnees;

    public List<LigneDeVente> ListerLesVentesDuJour(DateTime jour, EmployeConnecte employe)
    {
        DateTime debutDuJour = jour.Date;
        DateTime finDuJour = debutDuJour.AddDays(1);
        IQueryable<Billet> billetsDuJour = baseDeDonnees.Billets
            .Where(billet => billet.DateDeVente >= debutDuJour && billet.DateDeVente < finDuJour);

        if (!AutorisationsDesExports.LeRoleEstDansLaListe(employe.Role, AutorisationsDesExports.RolesQuiVoientToutesLesVentes))
        {
            int identifiantDuVendeur = employe.Identifiant;
            billetsDuJour = billetsDuJour.Where(billet => billet.VenduParId == identifiantDuVendeur);
        }

        return billetsDuJour
            .OrderBy(billet => billet.DateDeVente)
            .Select(billet => new LigneDeVente(
                billet.Numero,
                billet.DateDeVente,
                billet.Client == null ? "" : billet.Client.Prenom + " " + billet.Client.Nom,
                billet.Depart == null || billet.Depart.Trajet == null ? "" : billet.Depart.Trajet.VilleDeDepart + " → " + billet.Depart.Trajet.VilleDArrivee,
                billet.Depart == null || billet.Depart.Mission == null ? DateTime.MinValue : billet.Depart.Mission.Debut,
                billet.Depart == null || billet.Depart.Mission == null || billet.Depart.Mission.Bus == null ? "" : billet.Depart.Mission.Bus.NumeroInterne,
                billet.Classe,
                billet.NumeroDeSiege,
                billet.Prix,
                billet.FraisDesBagages,
                billet.MontantPaye,
                billet.ModeDePaiement,
                billet.Statut,
                billet.VenduParNom))
            .ToList();
    }
}
