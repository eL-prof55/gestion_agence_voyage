using MboaTrip.Commun.Gps;
using MboaTrip.Commun.Planning;
using MboaTrip.Commun.Roles;
using MboaTrip.Serveur.BaseDeDonnees;
using MboaTrip.Serveur.Fonctionnalites.Departs;
using MboaTrip.Serveur.Fonctionnalites.Planning;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using Microsoft.EntityFrameworkCore;

namespace MboaTrip.Serveur.Fonctionnalites.Gps;

public class ServiceDesItineraires
{
    private const int MetresAutourDeLaRoutePourUnRadar = 150;
    private const int JoursDeVoyagesAffiches = 14;

    private readonly BaseDeDonneesMboaTrip baseDeDonnees;
    private readonly CalculateurDeRoute calculateurDeRoute;
    private readonly ServiceDuSuiviGps serviceDuSuiviGps;
    private readonly ParametresDuGps parametresDuGps;

    public ServiceDesItineraires(BaseDeDonneesMboaTrip baseDeDonnees, CalculateurDeRoute calculateurDeRoute,
        ServiceDuSuiviGps serviceDuSuiviGps, ParametresDuGps parametresDuGps)
    {
        this.baseDeDonnees = baseDeDonnees;
        this.calculateurDeRoute = calculateurDeRoute;
        this.serviceDuSuiviGps = serviceDuSuiviGps;
        this.parametresDuGps = parametresDuGps;
    }

    private static bool VoitTousLesVoyages(EmployeConnecte employe)
        => employe.Role is NomsDesRoles.Administrateur or NomsDesRoles.Receptionniste;

    public List<VoyageAVenir> ListerLesVoyages(EmployeConnecte employe)
    {
        DateTime debutDeLaFenetre = DateTime.Today.AddDays(-1);
        DateTime finDeLaFenetre = DateTime.Today.AddDays(JoursDeVoyagesAffiches);
        bool voitTout = VoitTousLesVoyages(employe);
        int identifiant = employe.Identifiant;

        List<Mission> missions = baseDeDonnees.Missions
            .Include(mission => mission.Bus)
            .Include(mission => mission.Chauffeur)
            .Where(mission => mission.Statut != StatutsDeMission.Annulee && mission.Debut >= debutDeLaFenetre && mission.Debut <= finDeLaFenetre)
            .Where(mission => voitTout || mission.ChauffeurId == identifiant || mission.HotesseId == identifiant)
            .OrderBy(mission => mission.Debut)
            .ToList();
        List<int> identifiantsDesMissions = missions.Select(mission => mission.Id).ToList();
        Dictionary<int, string> etatParMission = baseDeDonnees.Departs
            .Where(depart => identifiantsDesMissions.Contains(depart.MissionId))
            .Select(depart => new { depart.MissionId, depart.Etat })
            .ToList()
            .GroupBy(ligne => ligne.MissionId)
            .ToDictionary(groupe => groupe.Key, groupe => groupe.First().Etat);

        return missions.Select(mission => new VoyageAVenir(mission.Id, $"{mission.VilleDeDepart} → {mission.VilleDArrivee}", mission.Debut, mission.FinPrevue,
                mission.Bus?.NumeroInterne ?? "", mission.Chauffeur?.NomComplet ?? "",
                etatParMission.TryGetValue(mission.Id, out string? etat) ? etat : mission.Statut))
            .ToList();
    }

    public async Task<(string? Erreur, ItineraireDuVoyage? Itineraire)> LireLItineraireAsync(int identifiantDeLaMission, EmployeConnecte employe)
    {
        Mission? mission = baseDeDonnees.Missions
            .Include(m => m.Bus)
            .Include(m => m.Chauffeur)
            .FirstOrDefault(m => m.Id == identifiantDeLaMission);
        if (mission is null)
            return ("Voyage introuvable.", null);
        if (!VoitTousLesVoyages(employe) && mission.ChauffeurId != employe.Identifiant && mission.HotesseId != employe.Identifiant)
            return ("Ce voyage n'est pas le vôtre.", null);

        Depart? depart = baseDeDonnees.Departs.Include(d => d.Trajet).FirstOrDefault(d => d.MissionId == identifiantDeLaMission);
        Trajet? trajet = depart?.Trajet ?? baseDeDonnees.Trajets
            .FirstOrDefault(t => t.VilleDeDepart == mission.VilleDeDepart && t.VilleDArrivee == mission.VilleDArrivee);

        List<string> nomsDesVilles = [mission.VilleDeDepart, .. trajet?.ListeDesEscales() ?? [], mission.VilleDArrivee];
        var villes = new List<VilleSurLaRoute>();
        foreach (string nomDeLaVille in nomsDesVilles)
        {
            if (CoordonneesDesVilles.TrouverLaVille(nomDeLaVille) is not { } coordonnees)
                return ($"La position de la ville « {nomDeLaVille} » est inconnue : ajoutez-la dans MboaTrip.Commun/Gps/CoordonneesDesVilles.cs.", null);
            villes.Add(new VilleSurLaRoute(nomDeLaVille, coordonnees.Latitude, coordonnees.Longitude, 0));
        }

        (List<PointGps> trace, double distanceEnMetres, string source) = await calculateurDeRoute.CalculerLaRouteAsync(villes);
        List<double> kilometresCumules = CalculsGeographiques.CalculerLesKilometresCumules(trace);
        double distanceEnKm = Math.Round(distanceEnMetres / 1000, 1);
        int dureePrevueEnMinutes = trajet?.DureeEstimeeEnMinutes > 0 ? trajet.DureeEstimeeEnMinutes : (int)(mission.FinPrevue - mission.Debut).TotalMinutes;

        List<VilleSurLaRoute> villesPlacees = villes
            .Select(ville => ville with
            {
                KilometreDepuisLeDepart = Math.Round(CalculsGeographiques.PositionerSurLaRoute(ville.Latitude, ville.Longitude, trace, kilometresCumules).KilometreSurLaRoute, 1)
            })
            .ToList();

        List<ZoneDeVitesseAffichee> zones = serviceDuSuiviGps.ListerLesZones();
        double longueurDuTrace = Math.Max(kilometresCumules[^1], 0.1);
        List<RadarSurLaRoute> radars = zones
            .Select(zone => (Zone: zone, Position: CalculsGeographiques.PositionerSurLaRoute(zone.Latitude, zone.Longitude, trace, kilometresCumules)))
            .Where(ligne => ligne.Position.DistanceALaRouteEnMetres <= ligne.Zone.RayonEnMetres + MetresAutourDeLaRoutePourUnRadar)
            .OrderBy(ligne => ligne.Position.KilometreSurLaRoute)
            .Select(ligne => new RadarSurLaRoute(ligne.Zone.Nom, ligne.Zone.TypeDeZone, ligne.Zone.VitesseLimiteEnKmH, ligne.Zone.Latitude, ligne.Zone.Longitude,
                ligne.Zone.RayonEnMetres, Math.Round(ligne.Position.KilometreSurLaRoute, 1),
                (int)Math.Round(ligne.Position.KilometreSurLaRoute / longueurDuTrace * dureePrevueEnMinutes)))
            .ToList();

        string etatDuDepart = depart?.Etat ?? mission.Statut;
        return (null, new ItineraireDuVoyage(mission.Id, $"{mission.VilleDeDepart} → {mission.VilleDArrivee}", mission.Debut, mission.FinPrevue,
            mission.Bus?.NumeroInterne ?? "", mission.Chauffeur?.NomComplet ?? "", etatDuDepart, dureePrevueEnMinutes, distanceEnKm, source,
            trace, villesPlacees, radars, parametresDuGps.VitesseHorsAgglomerationEnKmH, parametresDuGps.ToleranceEnKmH, zones));
    }
}
