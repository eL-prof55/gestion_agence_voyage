using MboaTrip.Commun.Alertes;
using MboaTrip.Commun.BusHealth;
using MboaTrip.Commun.Departs;
using MboaTrip.Commun.Gps;
using MboaTrip.Commun.Planning;
using MboaTrip.Commun.Roles;
using MboaTrip.Serveur.BaseDeDonnees;
using MboaTrip.Serveur.Fonctionnalites.Alertes;
using MboaTrip.Serveur.Fonctionnalites.Crud;
using MboaTrip.Serveur.Fonctionnalites.Planning;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using Microsoft.EntityFrameworkCore;

namespace MboaTrip.Serveur.Fonctionnalites.Gps;

public class ServiceDuSuiviGps
{
    private const int NombreMaximumDePositionsParEnvoi = 500;
    private const int HeuresDeMargeAutourDeLaMission = 3;

    private readonly BaseDeDonneesMboaTrip baseDeDonnees;
    private readonly CrudService<ZoneDeVitesse> crudDesZones;
    private readonly ParametresDuGps parametres;
    private readonly ServiceDesAlertes serviceDesAlertes;

    public ServiceDuSuiviGps(BaseDeDonneesMboaTrip baseDeDonnees, CrudService<ZoneDeVitesse> crudDesZones,
        ParametresDuGps parametres, ServiceDesAlertes serviceDesAlertes)
    {
        this.baseDeDonnees = baseDeDonnees;
        this.crudDesZones = crudDesZones;
        this.parametres = parametres;
        this.serviceDesAlertes = serviceDesAlertes;
    }

    public List<ZoneDeVitesseAffichee> ListerLesZones()
        => crudDesZones.GetAll().Select(TransformerEnZoneAffichee).ToList();

    public ParametresDeConduite LireLesParametresDeConduite()
        => new(parametres.VitesseHorsAgglomerationEnKmH, parametres.ToleranceEnKmH, parametres.IntervalleDEnvoiEnSecondes, ListerLesZones());

    public (string? Erreur, ReponseALEnvoiDesPositions? Reponse) EnregistrerDesPositions(LotDePositions lot, EmployeConnecte employe)
    {
        if (lot.Positions.Count == 0)
            return (null, new ReponseALEnvoiDesPositions(0, parametres.VitesseHorsAgglomerationEnKmH, ""));
        if (lot.Positions.Count > NombreMaximumDePositionsParEnvoi)
            return ($"Pas plus de {NombreMaximumDePositionsParEnvoi} positions par envoi.", null);

        List<int> identifiantsDesMissions = lot.Positions.Select(position => position.MissionId).Distinct().ToList();
        Dictionary<int, Mission> missions = baseDeDonnees.Missions
            .Include(mission => mission.Bus)
            .Where(mission => identifiantsDesMissions.Contains(mission.Id))
            .ToDictionary(mission => mission.Id);
        List<ZoneDeVitesseAffichee> zones = ListerLesZones();
        DateTime maintenant = DateTime.Now;
        int nombreEnregistrees = 0;
        int derniereVitesseLimite = parametres.VitesseHorsAgglomerationEnKmH;
        string avertissement = "";

        foreach (PositionEnvoyee position in lot.Positions.OrderBy(position => position.DateEtHeure))
        {
            if (!missions.TryGetValue(position.MissionId, out Mission? mission))
                return ("Mission introuvable.", null);
            if (employe.Role != NomsDesRoles.Administrateur && mission.ChauffeurId != employe.Identifiant && mission.HotesseId != employe.Identifiant)
                return ("Vous ne pouvez envoyer la position que de vos propres missions.", null);
            if (mission.Statut == StatutsDeMission.Annulee
                || position.DateEtHeure < mission.Debut.AddHours(-HeuresDeMargeAutourDeLaMission)
                || position.DateEtHeure > mission.FinPrevue.AddHours(HeuresDeMargeAutourDeLaMission)
                || position.DateEtHeure > maintenant.AddMinutes(5))
                continue;
            if (Math.Abs(position.Latitude) > 90 || Math.Abs(position.Longitude) > 180)
                continue;

            double vitesse = Math.Max(0, position.VitesseEnKmH ?? 0);
            (int vitesseLimite, ZoneDeVitesseAffichee? zone) =
                CalculsGeographiques.TrouverLaVitesseLimite(position.Latitude, position.Longitude, zones, parametres.VitesseHorsAgglomerationEnKmH);
            derniereVitesseLimite = vitesseLimite;

            baseDeDonnees.PositionsDesBus.Add(new PositionDuBus
            {
                MissionId = mission.Id,
                BusId = mission.BusId,
                EnvoyeeParId = employe.Identifiant,
                Latitude = position.Latitude,
                Longitude = position.Longitude,
                VitesseEnKmH = Math.Round(vitesse, 1),
                PrecisionEnMetres = Math.Round(position.PrecisionEnMetres ?? 0, 1),
                VitesseLimiteEnKmH = vitesseLimite,
                DateEtHeure = position.DateEtHeure,
                DateDeReception = maintenant
            });
            nombreEnregistrees++;

            if (vitesse > vitesseLimite + parametres.ToleranceEnKmH)
            {
                avertissement = $"Ralentissez : {vitesse:0} km/h pour {vitesseLimite} km/h autorisés.";
                string lieu = zone is null ? "hors agglomération" : $"{zone.TypeDeZone} « {zone.Nom} »";
                serviceDesAlertes.LeverUneAlerte(NiveauxDAlerte.Attention, CategoriesDAlerte.Terrain,
                    $"Excès de vitesse · bus {mission.Bus?.NumeroInterne} · {vitesse:0} km/h",
                    $"Mission {mission.VilleDeDepart} → {mission.VilleDArrivee} : {vitesse:0} km/h pour {vitesseLimite} km/h ({lieu}) à {position.DateEtHeure:HH:mm}. "
                    + $"Position : {position.Latitude:0.00000}, {position.Longitude:0.00000}.",
                    $"vitesse-{mission.Id}-{position.DateEtHeure:yyyyMMddHH}");
            }
        }

        baseDeDonnees.SaveChanges();
        return (null, new ReponseALEnvoiDesPositions(nombreEnregistrees, derniereVitesseLimite, avertissement));
    }

    public List<BusSurLaCarte> ListerLesBusSurLaCarte()
    {
        DateTime maintenant = DateTime.Now;
        DateTime debutDeLaFenetre = maintenant.AddHours(-HeuresDeMargeAutourDeLaMission);
        var departsEnCours = baseDeDonnees.Departs
            .Include(depart => depart.Trajet)
            .Include(depart => depart.Mission).ThenInclude(mission => mission!.Bus)
            .Include(depart => depart.Mission).ThenInclude(mission => mission!.Chauffeur)
            .Where(depart => depart.Etat == EtatsDuDepart.Embarquement || depart.Etat == EtatsDuDepart.EnRoute
                || (depart.Etat == EtatsDuDepart.Arrive && depart.Mission!.FinPrevue >= debutDeLaFenetre))
            .ToList();

        var resultat = new List<BusSurLaCarte>();
        foreach (var depart in departsEnCours)
        {
            int missionId = depart.MissionId;
            PositionDuBus? dernierePosition = baseDeDonnees.PositionsDesBus
                .Where(position => position.MissionId == missionId)
                .OrderByDescending(position => position.DateEtHeure)
                .FirstOrDefault();
            if (dernierePosition is null)
                continue;
            resultat.Add(new BusSurLaCarte(missionId, depart.Mission!.BusId, depart.Mission.Bus?.NumeroInterne ?? "",
                $"{depart.Trajet!.VilleDeDepart} → {depart.Trajet.VilleDArrivee}", depart.Mission.Chauffeur?.NomComplet ?? "", depart.Etat,
                dernierePosition.Latitude, dernierePosition.Longitude, dernierePosition.VitesseEnKmH, dernierePosition.VitesseLimiteEnKmH,
                dernierePosition.DateEtHeure));
        }
        return resultat;
    }

    public List<PointDuTrajet> LireLeTrajetDUneMission(int identifiantDeLaMission)
        => baseDeDonnees.PositionsDesBus
            .Where(position => position.MissionId == identifiantDeLaMission)
            .OrderBy(position => position.DateEtHeure)
            .Select(position => new PointDuTrajet(position.Latitude, position.Longitude, position.VitesseEnKmH, position.DateEtHeure))
            .ToList();

    public DateTime? LireLaDernierePositionDeLaMission(int identifiantDeLaMission)
        => baseDeDonnees.PositionsDesBus
            .Where(position => position.MissionId == identifiantDeLaMission)
            .OrderByDescending(position => position.DateEtHeure)
            .Select(position => (DateTime?)position.DateEtHeure)
            .FirstOrDefault();

    public int SupprimerLesPositionsAnciennes()
    {
        DateTime limite = DateTime.Today.AddDays(-parametres.JoursDeConservationDesPositions);
        List<PositionDuBus> anciennesPositions = baseDeDonnees.PositionsDesBus.Where(position => position.DateEtHeure < limite).Take(5000).ToList();
        baseDeDonnees.PositionsDesBus.RemoveRange(anciennesPositions);
        baseDeDonnees.SaveChanges();
        return anciennesPositions.Count;
    }

    public static string? VerifierLaZone(ZoneDeVitesseAffichee zone)
    {
        if (zone.Nom.Trim().Length < 2)
            return "Donnez un nom à la zone (ex. : « Entrée d'Edéa »).";
        if (!TypesDeZoneDeVitesse.EstUnTypeConnu(zone.TypeDeZone))
            return "Choisissez le type de zone.";
        if (zone.Latitude is < -90 or > 90 || zone.Longitude is < -180 or > 180)
            return "Latitude ou longitude impossible.";
        if (zone.RayonEnMetres is < 20 or > 20000)
            return "Le rayon doit être entre 20 m et 20 km.";
        if (zone.VitesseLimiteEnKmH is < 10 or > 130)
            return "La vitesse limite doit être entre 10 et 130 km/h.";
        return null;
    }

    public static void CopierLaZone(ZoneDeVitesseAffichee source, ZoneDeVitesse destination)
    {
        destination.Nom = source.Nom.Trim();
        destination.TypeDeZone = source.TypeDeZone;
        destination.Latitude = source.Latitude;
        destination.Longitude = source.Longitude;
        destination.RayonEnMetres = source.RayonEnMetres;
        destination.VitesseLimiteEnKmH = source.VitesseLimiteEnKmH;
        destination.Remarque = source.Remarque.Trim();
    }

    private static ZoneDeVitesseAffichee TransformerEnZoneAffichee(ZoneDeVitesse zone)
        => new()
        {
            Id = zone.Id,
            Nom = zone.Nom,
            TypeDeZone = zone.TypeDeZone,
            Latitude = zone.Latitude,
            Longitude = zone.Longitude,
            RayonEnMetres = zone.RayonEnMetres,
            VitesseLimiteEnKmH = zone.VitesseLimiteEnKmH,
            Remarque = zone.Remarque
        };
}
