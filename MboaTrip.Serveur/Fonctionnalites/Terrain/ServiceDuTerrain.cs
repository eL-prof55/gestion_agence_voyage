using MboaTrip.Commun.Comptes;
using MboaTrip.Commun.Alertes;
using MboaTrip.Commun.Billets;
using MboaTrip.Commun.BusHealth;
using MboaTrip.Commun.Flotte;
using MboaTrip.Commun.Planning;
using MboaTrip.Commun.Roles;
using MboaTrip.Commun.Terrain;
using MboaTrip.Serveur.BaseDeDonnees;
using MboaTrip.Serveur.Fonctionnalites.ActivityTrace;
using MboaTrip.Serveur.Fonctionnalites.Alertes;
using MboaTrip.Serveur.Fonctionnalites.Departs;
using MboaTrip.Serveur.Fonctionnalites.Flotte;
using MboaTrip.Serveur.Fonctionnalites.Planning;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using Microsoft.EntityFrameworkCore;

namespace MboaTrip.Serveur.Fonctionnalites.Terrain;

public class ServiceDuTerrain
{
    private readonly BaseDeDonneesMboaTrip baseDeDonnees;
    private readonly ServiceDesAlertes serviceDesAlertes;
    private readonly ServiceActivityTrace serviceActivityTrace;

    public ServiceDuTerrain(BaseDeDonneesMboaTrip baseDeDonnees, ServiceDesAlertes serviceDesAlertes, ServiceActivityTrace serviceActivityTrace)
    {
        this.baseDeDonnees = baseDeDonnees;
        this.serviceDesAlertes = serviceDesAlertes;
        this.serviceActivityTrace = serviceActivityTrace;
    }

    public List<BusSimple> ListerLesBusSimples()
        => baseDeDonnees.Bus.OrderBy(bus => bus.NumeroInterne)
            .Select(bus => new BusSimple(bus.Id, bus.NumeroInterne, bus.TypeDeBus))
            .ToList();

    public List<ReparateurJoignable> ListerLesReparateursJoignables()
        => baseDeDonnees.Employes
            .Where(employe => employe.Role == NomsDesRoles.Reparateur && employe.Statut == StatutsDuCompte.Actif)
            .OrderBy(employe => employe.Nom)
            .ToList()
            .Select(employe => new ReparateurJoignable(employe.NomComplet, employe.Telephone))
            .ToList();

    public (string? Erreur, int NumeroDuSignalement) Signaler(DemandeDeSignalement demande, EmployeConnecte employe)
    {
        if (!TypesDeSignalement.EstUnTypePropose(demande.TypeDeSignalement))
            return ("Choisissez le type de problème.", 0);
        if (demande.Description.Trim().Length < 5 && !demande.EstUneUrgence)
            return ("Décrivez le problème en quelques mots.", 0);

        Mission? mission = demande.MissionId is int missionId
            ? baseDeDonnees.Missions.Include(m => m.Bus).FirstOrDefault(m => m.Id == missionId)
            : null;
        if (demande.MissionId is not null && mission is null)
            return ("Mission introuvable.", 0);
        if (mission is not null && employe.Role != NomsDesRoles.Administrateur && employe.Role != NomsDesRoles.Receptionniste
            && mission.ChauffeurId != employe.Identifiant && mission.HotesseId != employe.Identifiant)
            return ("Vous ne pouvez signaler un problème que sur vos propres missions.", 0);

        Bus? bus = mission?.Bus ?? (demande.BusId is int busId ? baseDeDonnees.Bus.Find(busId) : null);
        bool estUneUrgence = demande.EstUneUrgence || TypesDeSignalement.TypesToujoursUrgents.Contains(demande.TypeDeSignalement);
        if (demande.TypeDeSignalement == TypesDeSignalement.AppelAuReparateur
            && !AutorisationsDuTerrain.LeRoleEstDansLaListe(employe.Role, AutorisationsDuTerrain.RolesQuiAppellentLeReparateur))
            return ("Seuls le chauffeur, l'hôtesse et l'administrateur appellent le réparateur.", 0);

        var signalement = new SignalementTerrain
        {
            DateEtHeure = DateTime.Now,
            TypeDeSignalement = demande.TypeDeSignalement,
            EstUneUrgence = estUneUrgence,
            BusId = bus?.Id,
            NumeroInterneDuBus = bus?.NumeroInterne ?? "",
            MissionId = mission?.Id,
            Trajet = mission is null ? "" : $"{mission.VilleDeDepart} → {mission.VilleDArrivee}",
            Lieu = demande.Lieu.Trim(),
            Description = demande.Description.Trim(),
            SignaleParId = employe.Identifiant,
            SignaleParNom = employe.NomComplet,
            RoleDuSignaleur = employe.Role,
            Statut = StatutsDuSignalement.Ouvert
        };
        baseDeDonnees.SignalementsTerrain.Add(signalement);
        baseDeDonnees.SaveChanges();

        string busEtTrajet = $"{(bus is null ? "" : $"Bus {bus.NumeroInterne} · ")}{signalement.Trajet}".Trim(' ', '·');
        serviceDesAlertes.LeverUneAlerte(
            estUneUrgence ? NiveauxDAlerte.Critique : NiveauxDAlerte.Attention,
            CategoriesDAlerte.Terrain,
            $"{(estUneUrgence ? "URGENCE · " : "")}{demande.TypeDeSignalement}{(busEtTrajet == "" ? "" : $" · {busEtTrajet}")}",
            $"Signalé par {employe.NomComplet} ({employe.Role}). Lieu : {(signalement.Lieu == "" ? "non précisé" : signalement.Lieu)}. {signalement.Description}",
            $"signalement-{signalement.Id}");
        serviceActivityTrace.Enregistrer(employe, estUneUrgence ? "Alerte d'urgence" : "Signalement terrain", $"{demande.TypeDeSignalement} · {busEtTrajet}");
        return (null, signalement.Id);
    }

    public List<SignalementAffiche> ListerLesSignalements(EmployeConnecte employe)
    {
        DateTime depuis = DateTime.Today.AddDays(-30);
        IQueryable<SignalementTerrain> requete = baseDeDonnees.SignalementsTerrain
            .Where(signalement => signalement.Statut != StatutsDuSignalement.Resolu || signalement.DateEtHeure >= depuis);
        if (!AutorisationsDuTerrain.LeRoleEstDansLaListe(employe.Role, AutorisationsDuTerrain.RolesQuiSuiventLesSignalements))
            requete = requete.Where(signalement => signalement.SignaleParId == employe.Identifiant);

        return requete.OrderByDescending(signalement => signalement.DateEtHeure)
            .Take(200)
            .ToList()
            .Select(TransformerEnSignalementAffiche)
            .ToList();
    }

    public string? PrendreEnCharge(int identifiantDuSignalement, EmployeConnecte employe)
    {
        SignalementTerrain? signalement = baseDeDonnees.SignalementsTerrain.Find(identifiantDuSignalement);
        if (signalement is null)
            return "Signalement introuvable.";
        if (signalement.Statut != StatutsDuSignalement.Ouvert)
            return $"Ce signalement est déjà « {signalement.Statut} ».";

        signalement.Statut = StatutsDuSignalement.PrisEnCharge;
        signalement.PrisEnChargeParNom = employe.NomComplet;
        baseDeDonnees.SaveChanges();
        serviceActivityTrace.Enregistrer(employe, "Signalement pris en charge", $"n° {signalement.Id} · {signalement.TypeDeSignalement}");
        return null;
    }

    public string? Resoudre(int identifiantDuSignalement, DemandeDeResolution demande, EmployeConnecte employe)
    {
        SignalementTerrain? signalement = baseDeDonnees.SignalementsTerrain.Find(identifiantDuSignalement);
        if (signalement is null)
            return "Signalement introuvable.";
        if (signalement.Statut == StatutsDuSignalement.Resolu)
            return "Ce signalement est déjà résolu.";
        if (demande.Resolution.Trim().Length < 5)
            return "Expliquez comment le problème a été résolu.";

        MarquerCommeResolu(signalement, demande.Resolution.Trim(), employe.NomComplet);
        baseDeDonnees.SaveChanges();
        serviceActivityTrace.Enregistrer(employe, "Signalement résolu", $"n° {signalement.Id} · {signalement.Resolution}");
        return null;
    }

    public static void MarquerCommeResolu(SignalementTerrain signalement, string resolution, string nomDeLEmploye)
    {
        signalement.Statut = StatutsDuSignalement.Resolu;
        signalement.Resolution = resolution.Length > 500 ? resolution[..500] : resolution;
        signalement.DateDeResolution = DateTime.Now;
        if (signalement.PrisEnChargeParNom == "")
            signalement.PrisEnChargeParNom = nomDeLEmploye;
    }

    public List<MissionDuJour> ListerMesMissionsDuJour(EmployeConnecte employe)
    {
        DateTime debutDuJour = DateTime.Today;
        DateTime finDuJour = debutDuJour.AddDays(1);
        DateTime maintenant = DateTime.Now;
        bool estAdministrateur = employe.Role == NomsDesRoles.Administrateur;
        int identifiant = employe.Identifiant;

        List<Mission> missions = baseDeDonnees.Missions
            .Include(mission => mission.Bus)
            .Include(mission => mission.Chauffeur)
            .Include(mission => mission.Hotesse)
            .Where(mission => mission.Statut != StatutsDeMission.Annulee)
            .Where(mission => (mission.Debut >= debutDuJour && mission.Debut < finDuJour) || (mission.Debut <= maintenant && mission.FinPrevue >= maintenant))
            .Where(mission => estAdministrateur || mission.ChauffeurId == identifiant || mission.HotesseId == identifiant)
            .OrderBy(mission => mission.Debut)
            .ToList();

        var resultat = new List<MissionDuJour>();
        foreach (Mission mission in missions)
        {
            int missionId = mission.Id;
            Depart? depart = baseDeDonnees.Departs.FirstOrDefault(d => d.MissionId == missionId);
            int departId = depart?.Id ?? 0;
            List<Billets.Billet> billets = depart is null
                ? []
                : baseDeDonnees.Billets
                    .Where(billet => billet.DepartId == departId
                        && (billet.Statut == StatutsDuBillet.Reserve || billet.Statut == StatutsDuBillet.Valide || billet.Statut == StatutsDuBillet.Utilise))
                    .ToList();
            bool controleDejaFait = baseDeDonnees.ControlesAvantDepart.Any(controle => controle.MissionId == missionId);

            resultat.Add(new MissionDuJour(mission.Id, depart?.Id, depart?.NumeroDuDepart ?? "",
                $"{mission.VilleDeDepart} → {mission.VilleDArrivee}", mission.Debut, mission.FinPrevue, mission.BusId,
                mission.Bus?.NumeroInterne ?? "", mission.Chauffeur?.NomComplet ?? "", mission.Hotesse?.NomComplet ?? "",
                depart?.Etat ?? "Sans départ", billets.Count, billets.Count(billet => billet.DateDEmbarquement is not null),
                billets.Count(billet => billet.RepasVip != ""), controleDejaFait));
        }
        return resultat;
    }

    public string? EnregistrerUnControle(DemandeDeControleAvantDepart demande, EmployeConnecte employe)
    {
        Mission? mission = baseDeDonnees.Missions.Include(m => m.Bus).FirstOrDefault(m => m.Id == demande.MissionId);
        if (mission is null)
            return "Mission introuvable.";
        if (employe.Role != NomsDesRoles.Administrateur && mission.HotesseId != employe.Identifiant)
            return "Seule l'hôtesse de cette mission peut faire le contrôle.";
        if (demande.Points.Count != PointsDuControleAvantDepart.TousLesPoints.Count
            || demande.Points.Any(point => !PointsDuControleAvantDepart.TousLesPoints.Contains(point.Point)))
            return "Le contrôle doit contenir tous les points de la liste.";
        if (demande.CoutDuLavage < 0)
            return "Le coût du lavage ne peut pas être négatif.";

        List<string> pointsNonConformes = demande.Points.Where(point => !point.EstConforme).Select(point => point.Point).ToList();
        string remarque = demande.Remarque.Trim();
        if (pointsNonConformes.Count > 0 && remarque.Length < 5)
            return "Expliquez les points non conformes dans la remarque.";

        Bus bus = mission.Bus!;
        baseDeDonnees.ControlesAvantDepart.Add(new ControleAvantDepart
        {
            DateEtHeure = DateTime.Now,
            MissionId = mission.Id,
            BusId = bus.Id,
            NumeroInterneDuBus = bus.NumeroInterne,
            HotesseId = employe.Identifiant,
            NomDeLHotesse = employe.NomComplet,
            NombreDePointsNonConformes = pointsNonConformes.Count,
            PointsNonConformes = string.Join(" ; ", pointsNonConformes),
            CoutDuLavage = demande.CoutDuLavage,
            Remarque = remarque.Length > 500 ? remarque[..500] : remarque
        });

        if (demande.CoutDuLavage > 0)
            baseDeDonnees.DepensesDesBus.Add(new DepenseDuBus
            {
                BusId = bus.Id,
                Categorie = CategoriesDeDepense.Lavage,
                Montant = demande.CoutDuLavage,
                DateDeLaDepense = DateTime.Today,
                Description = $"Lavage avant la mission n° {mission.Id}",
                EnregistreeParId = employe.Identifiant,
                EnregistreeParNom = employe.NomComplet,
                DateDEnregistrement = DateTime.Now
            });
        baseDeDonnees.SaveChanges();
        serviceActivityTrace.Enregistrer(employe, "Contrôle avant départ",
            $"Bus {bus.NumeroInterne} · mission n° {mission.Id} · {pointsNonConformes.Count} point(s) non conforme(s)");

        if (pointsNonConformes.Count > 0)
        {
            baseDeDonnees.SignalementsTerrain.Add(new SignalementTerrain
            {
                DateEtHeure = DateTime.Now,
                TypeDeSignalement = TypesDeSignalement.ControleNonConforme,
                BusId = bus.Id,
                NumeroInterneDuBus = bus.NumeroInterne,
                MissionId = mission.Id,
                Trajet = $"{mission.VilleDeDepart} → {mission.VilleDArrivee}",
                Lieu = "Gare de l'agence",
                Description = $"{string.Join(" ; ", pointsNonConformes)}. {remarque}",
                SignaleParId = employe.Identifiant,
                SignaleParNom = employe.NomComplet,
                RoleDuSignaleur = employe.Role,
                Statut = StatutsDuSignalement.Ouvert
            });
            baseDeDonnees.SaveChanges();
            serviceDesAlertes.LeverUneAlerte(NiveauxDAlerte.Attention, CategoriesDAlerte.Flotte,
                $"Bus {bus.NumeroInterne} : contrôle avant départ non conforme",
                $"{employe.NomComplet} a relevé : {string.Join(" ; ", pointsNonConformes)}. {remarque}",
                $"controle-mission-{mission.Id}");
        }
        return null;
    }

    public List<ControleAvantDepartAffiche> ListerLesDerniersControles()
        => baseDeDonnees.ControlesAvantDepart
            .OrderByDescending(controle => controle.DateEtHeure)
            .Take(100)
            .Select(controle => new ControleAvantDepartAffiche(controle.Id, controle.DateEtHeure, controle.MissionId,
                controle.NumeroInterneDuBus, controle.NomDeLHotesse, controle.NombreDePointsNonConformes, controle.PointsNonConformes, controle.Remarque))
            .ToList();

    private static SignalementAffiche TransformerEnSignalementAffiche(SignalementTerrain signalement)
        => new(signalement.Id, signalement.DateEtHeure, signalement.TypeDeSignalement, signalement.EstUneUrgence, signalement.BusId,
            signalement.NumeroInterneDuBus, signalement.Trajet, signalement.Lieu, signalement.Description, signalement.SignaleParNom,
            signalement.RoleDuSignaleur, signalement.Statut, signalement.PrisEnChargeParNom, signalement.Resolution, signalement.InterventionId);
}
