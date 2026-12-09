namespace MboaTrip.Commun.Gps;

public record PointGps(double Latitude, double Longitude);

public record VilleSurLaRoute(string Nom, double Latitude, double Longitude, double KilometreDepuisLeDepart);

public record RadarSurLaRoute(
    string Nom,
    string TypeDeZone,
    int VitesseLimiteEnKmH,
    double Latitude,
    double Longitude,
    int RayonEnMetres,
    double KilometreDepuisLeDepart,
    int MinutesDepuisLeDepart);

public record VoyageAVenir(int MissionId, string Trajet, DateTime Debut, DateTime FinPrevue, string NumeroInterneDuBus, string NomDuChauffeur, string EtatDuDepart);

public record ItineraireDuVoyage(
    int MissionId,
    string Trajet,
    DateTime Debut,
    DateTime FinPrevue,
    string NumeroInterneDuBus,
    string NomDuChauffeur,
    string EtatDuDepart,
    int DureePrevueEnMinutes,
    double DistanceEnKm,
    string SourceDuTrace,
    List<PointGps> Trace,
    List<VilleSurLaRoute> Villes,
    List<RadarSurLaRoute> Radars,
    int VitesseHorsAgglomerationEnKmH,
    int ToleranceEnKmH,
    List<ZoneDeVitesseAffichee> ZonesDeVitesse);
