namespace MboaTrip.Serveur.Fonctionnalites.Gps;

public class PositionDuBus
{
    public long Id { get; set; }
    public int MissionId { get; set; }
    public int BusId { get; set; }
    public int EnvoyeeParId { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double VitesseEnKmH { get; set; }
    public double PrecisionEnMetres { get; set; }
    public int VitesseLimiteEnKmH { get; set; }
    public DateTime DateEtHeure { get; set; }
    public DateTime DateDeReception { get; set; }
}
