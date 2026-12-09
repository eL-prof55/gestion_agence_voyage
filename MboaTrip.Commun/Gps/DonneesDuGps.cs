namespace MboaTrip.Commun.Gps;

public class ZoneDeVitesseAffichee
{
    public int Id { get; set; }
    public string Nom { get; set; } = "";
    public string TypeDeZone { get; set; } = "";
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public int RayonEnMetres { get; set; }
    public int VitesseLimiteEnKmH { get; set; }
    public string Remarque { get; set; } = "";
}

public record ParametresDeConduite(int VitesseHorsAgglomerationEnKmH, int ToleranceEnKmH, int IntervalleDEnvoiEnSecondes, List<ZoneDeVitesseAffichee> Zones);

public record PositionEnvoyee(int MissionId, double Latitude, double Longitude, double? VitesseEnKmH, double? PrecisionEnMetres, DateTime DateEtHeure);

public record LotDePositions(List<PositionEnvoyee> Positions);

public record ReponseALEnvoiDesPositions(int NombreEnregistrees, int VitesseLimiteActuelle, string Avertissement);

public record BusSurLaCarte(
    int MissionId,
    int BusId,
    string NumeroInterneDuBus,
    string Trajet,
    string NomDuChauffeur,
    string EtatDuDepart,
    double Latitude,
    double Longitude,
    double VitesseEnKmH,
    int VitesseLimiteEnKmH,
    DateTime DerniereMiseAJour)
{
    public bool EstEnExcesDeVitesse => VitesseEnKmH > VitesseLimiteEnKmH;
}

public record PointDuTrajet(double Latitude, double Longitude, double VitesseEnKmH, DateTime DateEtHeure);
