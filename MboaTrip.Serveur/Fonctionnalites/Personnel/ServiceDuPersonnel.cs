using MboaTrip.Commun.Comptes;
using MboaTrip.Commun.Personnel;
using MboaTrip.Commun.Planning;
using MboaTrip.Commun.Roles;
using MboaTrip.Serveur.BaseDeDonnees;
using MboaTrip.Serveur.Fonctionnalites.ActivityTrace;
using MboaTrip.Serveur.Fonctionnalites.Comptes;
using MboaTrip.Serveur.Fonctionnalites.Planning;
using MboaTrip.Serveur.Fonctionnalites.Securite;

namespace MboaTrip.Serveur.Fonctionnalites.Personnel;

public class ServiceDuPersonnel
{
    private readonly BaseDeDonneesMboaTrip baseDeDonnees;
    private readonly ServiceSmartPlanning serviceSmartPlanning;
    private readonly ServiceActivityTrace serviceActivityTrace;

    public ServiceDuPersonnel(BaseDeDonneesMboaTrip baseDeDonnees, ServiceSmartPlanning serviceSmartPlanning, ServiceActivityTrace serviceActivityTrace)
    {
        this.baseDeDonnees = baseDeDonnees;
        this.serviceSmartPlanning = serviceSmartPlanning;
        this.serviceActivityTrace = serviceActivityTrace;
    }

    public FicheDEmploye? LireLaFicheDeLEmploye(int identifiantDeLEmploye)
    {
        Employe? employe = baseDeDonnees.Employes.Find(identifiantDeLEmploye);
        if (employe is null)
            return null;

        FicheDuPersonnel? fiche = baseDeDonnees.FichesDuPersonnel.FirstOrDefault(ficheCherchee => ficheCherchee.EmployeId == employe.Id);
        List<MissionAffichee> missions = serviceSmartPlanning.LireLesMissionsDeLEmploye(employe.Id);
        List<MissionAffichee> missionsTerminees = missions.Where(mission => mission.Statut == StatutsDeMission.Terminee).ToList();
        List<int> notes = missionsTerminees.Where(mission => mission.Note is not null).Select(mission => mission.Note!.Value).ToList();

        return new FicheDEmploye(
            new CompteAffiche(employe.Id, employe.NomComplet, employe.Telephone, employe.Role, employe.Statut, employe.DateDeCreation),
            employe.NumeroDuPermis,
            fiche?.CategorieDuPermis ?? "",
            fiche?.DateDExpirationDuPermis,
            fiche?.DateDExpirationDuPermis is DateTime dateDExpiration ? (dateDExpiration.Date - DateTime.Today).Days : null,
            employe.DateDeDerniereConnexion,
            serviceSmartPlanning.CalculerLaDisponibilite(employe.Id),
            serviceSmartPlanning.HeuresDeMissionDeLaSemaine(employe.Id, ParametresDuPlanning.DebutDeLaSemaine(DateTime.Today)),
            missionsTerminees.Count,
            notes.Count == 0 ? null : notes.Average(),
            missions.Where(mission => mission.FinPrevue >= DateTime.Now).ToList(),
            missions.Where(mission => mission.FinPrevue < DateTime.Now).ToList(),
            baseDeDonnees.IncidentsDuPersonnel
                .Where(incident => incident.EmployeId == employe.Id)
                .OrderByDescending(incident => incident.DateDeLIncident)
                .Select(incident => new IncidentAffiche(incident.Id, incident.DateDeLIncident, incident.TypeDIncident,
                    incident.Gravite, incident.Description, incident.EnregistreParNom))
                .ToList());
    }

    public string? MettreAJourLePermis(int identifiantDeLEmploye, DemandeDePermis demande, EmployeConnecte administrateur)
    {
        Employe? employe = baseDeDonnees.Employes.Find(identifiantDeLEmploye);
        if (employe is null)
            return "Employé introuvable.";
        if (employe.Role != NomsDesRoles.Chauffeur)
            return "Seuls les chauffeurs ont un permis à suivre.";
        if (string.IsNullOrWhiteSpace(demande.NumeroDuPermis))
            return "Le numéro du permis est obligatoire.";
        if (!CategoriesDePermis.ToutesLesCategories.Contains(demande.CategorieDuPermis))
            return "Choisissez la catégorie du permis.";

        FicheDuPersonnel? fiche = baseDeDonnees.FichesDuPersonnel.FirstOrDefault(ficheCherchee => ficheCherchee.EmployeId == employe.Id);
        if (fiche is null)
        {
            fiche = new FicheDuPersonnel { EmployeId = employe.Id };
            baseDeDonnees.FichesDuPersonnel.Add(fiche);
        }
        fiche.CategorieDuPermis = demande.CategorieDuPermis;
        fiche.DateDExpirationDuPermis = demande.DateDExpirationDuPermis.Date;
        employe.NumeroDuPermis = demande.NumeroDuPermis.Trim();
        baseDeDonnees.SaveChanges();

        serviceActivityTrace.Enregistrer(administrateur, "Permis mis à jour",
            $"{employe.NomComplet} · permis {demande.CategorieDuPermis} n° {demande.NumeroDuPermis}, expire le {demande.DateDExpirationDuPermis:dd/MM/yyyy}");
        return null;
    }

    public string? AjouterUnIncident(int identifiantDeLEmploye, DemandeDIncident demande, EmployeConnecte administrateur)
    {
        Employe? employe = baseDeDonnees.Employes.Find(identifiantDeLEmploye);
        if (employe is null)
            return "Employé introuvable.";
        if (!TypesDIncident.EstUnTypeConnu(demande.TypeDIncident))
            return "Choisissez le type d'incident.";
        if (!GravitesDIncident.EstUneGraviteConnue(demande.Gravite))
            return "Choisissez la gravité.";
        if (demande.Description.Trim().Length < 5)
            return "Décrivez l'incident en quelques mots.";
        if (demande.DateDeLIncident.Date > DateTime.Today)
            return "La date de l'incident ne peut pas être dans le futur.";

        baseDeDonnees.IncidentsDuPersonnel.Add(new IncidentDuPersonnel
        {
            EmployeId = employe.Id,
            DateDeLIncident = demande.DateDeLIncident.Date,
            TypeDIncident = demande.TypeDIncident,
            Gravite = demande.Gravite,
            Description = demande.Description.Trim(),
            EnregistreParNom = administrateur.NomComplet,
            DateDEnregistrement = DateTime.Now
        });
        baseDeDonnees.SaveChanges();

        serviceActivityTrace.Enregistrer(administrateur, "Incident du personnel", $"{employe.NomComplet} · {demande.TypeDIncident} ({demande.Gravite})");
        return null;
    }
}
