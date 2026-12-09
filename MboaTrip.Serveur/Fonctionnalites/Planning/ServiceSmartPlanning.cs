using MboaTrip.Commun.Comptes;
using MboaTrip.Commun.Flotte;
using MboaTrip.Commun.Planning;
using MboaTrip.Commun.Roles;
using MboaTrip.Serveur.BaseDeDonnees;
using MboaTrip.Serveur.Fonctionnalites.ActivityTrace;
using MboaTrip.Serveur.Fonctionnalites.Comptes;
using MboaTrip.Serveur.Fonctionnalites.Flotte;
using MboaTrip.Serveur.Fonctionnalites.Personnel;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using Microsoft.EntityFrameworkCore;

namespace MboaTrip.Serveur.Fonctionnalites.Planning;

public class ServiceSmartPlanning
{
    private readonly BaseDeDonneesMboaTrip baseDeDonnees;
    private readonly ServiceDesBus serviceDesBus;
    private readonly ServiceActivityTrace serviceActivityTrace;
    private readonly ParametresDuPlanning parametres;

    public ServiceSmartPlanning(BaseDeDonneesMboaTrip baseDeDonnees, ServiceDesBus serviceDesBus,
        ServiceActivityTrace serviceActivityTrace, ParametresDuPlanning parametres)
    {
        this.baseDeDonnees = baseDeDonnees;
        this.serviceDesBus = serviceDesBus;
        this.serviceActivityTrace = serviceActivityTrace;
        this.parametres = parametres;
    }

    public List<MissionAffichee> LireLePlanningDeLaSemaine(DateTime unJourDeLaSemaine)
    {
        DateTime lundi = ParametresDuPlanning.DebutDeLaSemaine(unJourDeLaSemaine);
        DateTime lundiSuivant = lundi.AddDays(7);
        return RequeteDesMissionsAvecLeurEquipage()
            .Where(mission => mission.Debut >= lundi && mission.Debut < lundiSuivant)
            .OrderBy(mission => mission.Debut)
            .ToList()
            .Select(TransformerEnMissionAffichee)
            .ToList();
    }

    public MissionAffichee? LireUneMission(int identifiantDeLaMission)
    {
        Mission? mission = RequeteDesMissionsAvecLeurEquipage().FirstOrDefault(missionCherchee => missionCherchee.Id == identifiantDeLaMission);
        return mission is null ? null : TransformerEnMissionAffichee(mission);
    }

    public List<MissionAffichee> LireLesMissionsDeLEmploye(int identifiantDeLEmploye)
    {
        DateTime maintenant = DateTime.Now;
        List<Mission> missions = RequeteDesMissionsAvecLeurEquipage()
            .Where(mission => mission.ChauffeurId == identifiantDeLEmploye || mission.HotesseId == identifiantDeLEmploye)
            .Where(mission => mission.Statut != StatutsDeMission.Annulee)
            .ToList();

        IEnumerable<Mission> missionsAVenir = missions.Where(mission => mission.FinPrevue >= maintenant).OrderBy(mission => mission.Debut);
        IEnumerable<Mission> dernieresMissions = missions.Where(mission => mission.FinPrevue < maintenant).OrderByDescending(mission => mission.Debut).Take(10);
        return missionsAVenir.Concat(dernieresMissions).Select(TransformerEnMissionAffichee).ToList();
    }

    public List<ProblemeDePlanning> VerifierUneMission(DemandeDeMission demande, int? missionAIgnorer = null, bool verifierQueLeDepartEstAVenir = true)
    {
        var problemes = new List<ProblemeDePlanning>();

        if (string.IsNullOrWhiteSpace(demande.VilleDeDepart) || string.IsNullOrWhiteSpace(demande.VilleDArrivee))
            problemes.Add(new(true, "Choisissez la ville de départ et la ville d'arrivée."));
        else if (demande.VilleDeDepart == demande.VilleDArrivee)
            problemes.Add(new(true, "La ville d'arrivée doit être différente de la ville de départ."));
        if (demande.FinPrevue <= demande.Debut)
            problemes.Add(new(true, "L'heure de retour doit être après l'heure de départ."));
        else if ((demande.FinPrevue - demande.Debut).TotalHours > parametres.DureeMaximumDUneMissionEnHeures)
            problemes.Add(new(true, $"Une mission ne peut pas dépasser {parametres.DureeMaximumDUneMissionEnHeures} heures."));
        if (verifierQueLeDepartEstAVenir && demande.Debut < DateTime.Now)
            problemes.Add(new(true, "L'heure de départ est déjà passée."));
        if (problemes.Any(probleme => probleme.EstBloquant))
            return problemes;

        List<Mission> missionsActives = LireLesMissionsActives(missionAIgnorer);
        VerifierLeBus(demande, missionsActives, problemes);

        Employe? chauffeur = baseDeDonnees.Employes.Find(demande.ChauffeurId);
        problemes.AddRange(VerifierUnMembreDEquipage(chauffeur, NomsDesRoles.Chauffeur, demande.Debut, demande.FinPrevue, missionsActives));

        if (demande.HotesseId is int identifiantDeLHotesse)
            problemes.AddRange(VerifierUnMembreDEquipage(baseDeDonnees.Employes.Find(identifiantDeLHotesse), NomsDesRoles.Hotesse,
                demande.Debut, demande.FinPrevue, missionsActives));
        else
            problemes.Add(new(false, "Aucune hôtesse n'est prévue pour cette mission."));

        return problemes;
    }

    public string? ProgrammerUneMission(DemandeDeMission demande, EmployeConnecte administrateur)
        => ProgrammerUneMissionEtRenvoyerSonNumero(demande, administrateur).Erreur;

    public (string? Erreur, int NumeroDeLaMission) ProgrammerUneMissionEtRenvoyerSonNumero(DemandeDeMission demande, EmployeConnecte administrateur)
    {
        List<ProblemeDePlanning> problemesBloquants = VerifierUneMission(demande).Where(probleme => probleme.EstBloquant).ToList();
        if (problemesBloquants.Count > 0)
            return (string.Join(" ", problemesBloquants.Select(probleme => probleme.Message)), 0);

        var mission = new Mission
        {
            VilleDeDepart = demande.VilleDeDepart,
            VilleDArrivee = demande.VilleDArrivee,
            Debut = demande.Debut,
            FinPrevue = demande.FinPrevue,
            BusId = demande.BusId,
            ChauffeurId = demande.ChauffeurId,
            HotesseId = demande.HotesseId,
            Statut = StatutsDeMission.Programmee,
            ProgrammeeParId = administrateur.Identifiant,
            DateDeProgrammation = DateTime.Now
        };
        baseDeDonnees.Missions.Add(mission);
        baseDeDonnees.SaveChanges();

        serviceActivityTrace.Enregistrer(administrateur, "Mission programmée",
            $"{demande.VilleDeDepart} → {demande.VilleDArrivee} le {demande.Debut:dd/MM/yyyy HH:mm} (mission n° {mission.Id})");
        return (null, mission.Id);
    }

    public SuggestionsDePlanning ProposerDesSuggestions(DateTime debut, DateTime finPrevue, string typeDeBus)
    {
        List<Mission> missionsActives = LireLesMissionsActives(null);
        DateTime lundi = ParametresDuPlanning.DebutDeLaSemaine(debut);

        List<SuggestionDEmploye> SuggererLesEmployesDuRole(string role)
            => baseDeDonnees.Employes
                .Where(employe => employe.Role == role && employe.Statut == StatutsDuCompte.Actif)
                .ToList()
                .Select(employe =>
                {
                    List<ProblemeDePlanning> problemes = VerifierUnMembreDEquipage(employe, role, debut, finPrevue, missionsActives);
                    ProblemeDePlanning? premierBlocage = problemes.FirstOrDefault(probleme => probleme.EstBloquant);
                    double heures = HeuresDeMissionDeLaSemaine(employe.Id, lundi, missionsActives);
                    string explication = premierBlocage?.Message ?? $"Disponible · {heures:0.#} h de mission cette semaine";
                    return new SuggestionDEmploye(employe.Id, employe.NomComplet, premierBlocage is null, explication, heures);
                })
                .OrderByDescending(suggestion => suggestion.EstDisponible)
                .ThenBy(suggestion => suggestion.HeuresDeMissionCetteSemaine)
                .ToList();

        List<SuggestionDeBus> bus = serviceDesBus.ListerLesBus()
            .Where(unBus => string.IsNullOrEmpty(typeDeBus) || unBus.TypeDeBus == typeDeBus)
            .Select(unBus =>
            {
                Mission? missionEnMemeTemps = missionsActives.FirstOrDefault(mission => mission.BusId == unBus.Identifiant && mission.ChevaucheLaPeriode(debut, finPrevue));
                string explication = !unBus.PeutEtreAffecte
                    ? $"Non affectable ({unBus.Statut}, voir Bus Health)"
                    : missionEnMemeTemps is not null
                        ? $"Déjà sur {missionEnMemeTemps.VilleDeDepart} → {missionEnMemeTemps.VilleDArrivee} à {missionEnMemeTemps.Debut:HH:mm}"
                        : "Disponible";
                return new SuggestionDeBus(unBus.Identifiant, unBus.NumeroInterne, unBus.TypeDeBus, unBus.CapaciteReelle,
                    unBus.PeutEtreAffecte && missionEnMemeTemps is null, explication);
            })
            .OrderByDescending(suggestion => suggestion.EstDisponible)
            .ThenBy(suggestion => suggestion.NumeroInterne)
            .ToList();

        return new SuggestionsDePlanning(SuggererLesEmployesDuRole(NomsDesRoles.Chauffeur), SuggererLesEmployesDuRole(NomsDesRoles.Hotesse), bus);
    }

    public List<ConflitDePlanning> DetecterLesConflits()
    {
        DateTime maintenant = DateTime.Now;
        var conflits = new List<ConflitDePlanning>();
        List<Mission> missionsProgrammees = RequeteDesMissionsAvecLeurEquipage()
            .Where(mission => mission.Statut == StatutsDeMission.Programmee)
            .OrderBy(mission => mission.Debut)
            .ToList();

        foreach (Mission mission in missionsProgrammees)
        {
            if (mission.FinPrevue < maintenant)
            {
                conflits.Add(new(TransformerEnMissionAffichee(mission), "Mission passée mais pas encore clôturée : terminez-la avec une évaluation, ou annulez-la."));
                continue;
            }

            var demande = new DemandeDeMission(mission.VilleDeDepart, mission.VilleDArrivee, mission.Debut, mission.FinPrevue,
                mission.BusId, mission.ChauffeurId, mission.HotesseId);
            foreach (ProblemeDePlanning probleme in VerifierUneMission(demande, mission.Id, verifierQueLeDepartEstAVenir: false).Where(probleme => probleme.EstBloquant))
                conflits.Add(new(TransformerEnMissionAffichee(mission), probleme.Message));
        }
        return conflits;
    }

    public string? TerminerUneMission(int identifiantDeLaMission, DemandeDeFinDeMission demande, EmployeConnecte administrateur)
    {
        Mission? mission = baseDeDonnees.Missions.Find(identifiantDeLaMission);
        if (mission is null)
            return "Mission introuvable.";
        if (mission.Statut != StatutsDeMission.Programmee)
            return $"Cette mission est déjà « {mission.Statut} ».";
        if (mission.Debut > DateTime.Now)
            return "Cette mission n'a pas encore commencé.";
        if (demande.Note < 1 || demande.Note > 5)
            return "La note de la mission doit aller de 1 à 5.";

        mission.Statut = StatutsDeMission.Terminee;
        mission.Note = demande.Note;
        mission.Commentaire = demande.Commentaire.Trim();
        mission.DateDeCloture = DateTime.Now;
        baseDeDonnees.SaveChanges();

        serviceActivityTrace.Enregistrer(administrateur, "Mission terminée", $"Mission n° {mission.Id}, note {demande.Note}/5");
        return null;
    }

    public string? AnnulerUneMission(int identifiantDeLaMission, DemandeDAnnulation demande, EmployeConnecte administrateur)
    {
        Mission? mission = baseDeDonnees.Missions.Find(identifiantDeLaMission);
        if (mission is null)
            return "Mission introuvable.";
        if (mission.Statut != StatutsDeMission.Programmee)
            return $"Cette mission est déjà « {mission.Statut} ».";
        if (string.IsNullOrWhiteSpace(demande.Motif))
            return "Le motif de l'annulation est obligatoire.";

        mission.Statut = StatutsDeMission.Annulee;
        mission.MotifDAnnulation = demande.Motif.Trim();
        mission.DateDeCloture = DateTime.Now;
        baseDeDonnees.SaveChanges();

        serviceActivityTrace.Enregistrer(administrateur, "Mission annulée", $"Mission n° {mission.Id} : {demande.Motif}");
        return null;
    }

    public DateTime? CalculerLaDisponibilite(int identifiantDeLEmploye)
    {
        DateTime maintenant = DateTime.Now;
        DateTime? finDeLaDerniereMission = LireLesMissionsActives(null)
            .Where(mission => (mission.ChauffeurId == identifiantDeLEmploye || mission.HotesseId == identifiantDeLEmploye) && mission.Debut <= maintenant)
            .Select(mission => (DateTime?)mission.FinPrevue)
            .Max();
        if (finDeLaDerniereMission is null)
            return null;

        DateTime finDuRepos = finDeLaDerniereMission.Value.AddHours(parametres.HeuresDeReposMinimum);
        return finDuRepos > maintenant ? finDuRepos : null;
    }

    public double HeuresDeMissionDeLaSemaine(int identifiantDeLEmploye, DateTime lundi, List<Mission>? missionsActives = null)
        => (missionsActives ?? LireLesMissionsActives(null))
            .Where(mission => mission.ChauffeurId == identifiantDeLEmploye || mission.HotesseId == identifiantDeLEmploye)
            .Where(mission => mission.Debut >= lundi && mission.Debut < lundi.AddDays(7))
            .Sum(mission => mission.DureeEnHeures);

    public MissionAffichee TransformerEnMissionAffichee(Mission mission)
        => new(
            mission.Id,
            mission.VilleDeDepart,
            mission.VilleDArrivee,
            mission.Debut,
            mission.FinPrevue,
            mission.BusId,
            mission.Bus?.NumeroInterne ?? "",
            mission.Bus?.TypeDeBus ?? "",
            mission.ChauffeurId,
            mission.Chauffeur?.NomComplet ?? "",
            mission.HotesseId,
            mission.Hotesse?.NomComplet ?? "",
            mission.Statut,
            mission.Note,
            mission.Statut == StatutsDeMission.Annulee ? $"Annulée : {mission.MotifDAnnulation}" : mission.Commentaire);

    public IQueryable<Mission> RequeteDesMissionsAvecLeurEquipage()
        => baseDeDonnees.Missions
            .Include(mission => mission.Bus)
            .Include(mission => mission.Chauffeur)
            .Include(mission => mission.Hotesse);

    private List<Mission> LireLesMissionsActives(int? missionAIgnorer)
    {
        int identifiantDeLaMissionAIgnorer = missionAIgnorer ?? 0;
        return baseDeDonnees.Missions
            .Where(mission => mission.Statut != StatutsDeMission.Annulee && mission.Id != identifiantDeLaMissionAIgnorer)
            .AsNoTracking()
            .ToList();
    }

    private void VerifierLeBus(DemandeDeMission demande, List<Mission> missionsActives, List<ProblemeDePlanning> problemes)
    {
        BusAffiche? bus = serviceDesBus.ListerLesBus().FirstOrDefault(unBus => unBus.Identifiant == demande.BusId);
        if (bus is null)
        {
            problemes.Add(new(true, "Choisissez un bus."));
            return;
        }
        if (!bus.PeutEtreAffecte)
            problemes.Add(new(true, $"Le bus {bus.NumeroInterne} ne peut pas être affecté ({bus.Statut} ou documents non valables, voir Bus Health)."));

        Mission? missionDuBus = missionsActives.FirstOrDefault(mission => mission.BusId == bus.Identifiant && mission.ChevaucheLaPeriode(demande.Debut, demande.FinPrevue));
        if (missionDuBus is not null)
            problemes.Add(new(true, $"Le bus {bus.NumeroInterne} est déjà sur {missionDuBus.VilleDeDepart} → {missionDuBus.VilleDArrivee} le {missionDuBus.Debut:dd/MM HH:mm}."));
        else if (bus.PeutEtreAffecte && bus.NombreDAlertesCritiques + bus.NombreDAlertesAttention > 0)
            problemes.Add(new(false, $"Le bus {bus.NumeroInterne} a {bus.NombreDAlertesCritiques + bus.NombreDAlertesAttention} alerte(s) dans Bus Health (entretien, documents…)."));
    }

    private List<ProblemeDePlanning> VerifierUnMembreDEquipage(Employe? employe, string roleAttendu, DateTime debut, DateTime finPrevue, List<Mission> missionsActives)
    {
        string nomDuRole = roleAttendu == NomsDesRoles.Chauffeur ? "chauffeur" : "hôtesse";
        var problemes = new List<ProblemeDePlanning>();
        if (employe is null || employe.Role != roleAttendu)
        {
            problemes.Add(new(true, $"Choisissez un(e) {nomDuRole}."));
            return problemes;
        }
        if (employe.Statut != StatutsDuCompte.Actif)
            problemes.Add(new(true, $"{employe.NomComplet} n'a pas un compte actif ({employe.Statut})."));

        List<Mission> missionsDeLEmploye = missionsActives
            .Where(mission => mission.ChauffeurId == employe.Id || mission.HotesseId == employe.Id)
            .ToList();

        Mission? missionEnMemeTemps = missionsDeLEmploye.FirstOrDefault(mission => mission.ChevaucheLaPeriode(debut, finPrevue));
        if (missionEnMemeTemps is not null)
        {
            problemes.Add(new(true, $"{employe.NomComplet} est déjà en mission {missionEnMemeTemps.VilleDeDepart} → {missionEnMemeTemps.VilleDArrivee} le {missionEnMemeTemps.Debut:dd/MM HH:mm}."));
            return problemes;
        }

        TimeSpan reposMinimum = TimeSpan.FromHours(parametres.HeuresDeReposMinimum);
        Mission? missionPrecedente = missionsDeLEmploye.Where(mission => mission.FinPrevue <= debut).MaxBy(mission => mission.FinPrevue);
        if (missionPrecedente is not null && debut - missionPrecedente.FinPrevue < reposMinimum)
            problemes.Add(new(true, $"Repos obligatoire de {parametres.HeuresDeReposMinimum} h : {employe.NomComplet} rentre le {missionPrecedente.FinPrevue:dd/MM à HH:mm}, disponible à partir du {missionPrecedente.FinPrevue.Add(reposMinimum):dd/MM à HH:mm}."));

        Mission? missionSuivante = missionsDeLEmploye.Where(mission => mission.Debut >= finPrevue).MinBy(mission => mission.Debut);
        if (missionSuivante is not null && missionSuivante.Debut - finPrevue < reposMinimum)
            problemes.Add(new(true, $"Repos obligatoire de {parametres.HeuresDeReposMinimum} h : {employe.NomComplet} repart le {missionSuivante.Debut:dd/MM à HH:mm}."));

        double heuresDeLaSemaine = HeuresDeMissionDeLaSemaine(employe.Id, ParametresDuPlanning.DebutDeLaSemaine(debut), missionsActives) + (finPrevue - debut).TotalHours;
        if (heuresDeLaSemaine > parametres.HeuresDeMissionMaximumParSemaine)
            problemes.Add(new(false, $"{employe.NomComplet} dépasserait {parametres.HeuresDeMissionMaximumParSemaine} h de mission cette semaine ({heuresDeLaSemaine:0.#} h)."));

        if (roleAttendu == NomsDesRoles.Chauffeur)
            VerifierLePermis(employe, debut, problemes);

        return problemes;
    }

    private void VerifierLePermis(Employe chauffeur, DateTime debut, List<ProblemeDePlanning> problemes)
    {
        FicheDuPersonnel? fiche = baseDeDonnees.FichesDuPersonnel.FirstOrDefault(ficheCherchee => ficheCherchee.EmployeId == chauffeur.Id);
        if (fiche?.DateDExpirationDuPermis is not DateTime dateDExpiration)
        {
            problemes.Add(new(false, $"La date d'expiration du permis de {chauffeur.NomComplet} n'est pas renseignée (fiche du personnel)."));
            return;
        }
        if (dateDExpiration.Date < debut.Date)
            problemes.Add(new(true, $"Le permis de {chauffeur.NomComplet} a expiré le {dateDExpiration:dd/MM/yyyy}."));
        else if ((dateDExpiration.Date - debut.Date).Days <= parametres.JoursAvantExpirationDuPermisPourAlerter)
            problemes.Add(new(false, $"Le permis de {chauffeur.NomComplet} expire le {dateDExpiration:dd/MM/yyyy}."));
    }
}
