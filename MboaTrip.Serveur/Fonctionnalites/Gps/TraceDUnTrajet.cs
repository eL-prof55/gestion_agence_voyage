namespace MboaTrip.Serveur.Fonctionnalites.Gps;

public class TraceDUnTrajet
{
    public int Id { get; set; }
    public string VillesDuTrace { get; set; } = "";
    public string PointsEnJson { get; set; } = "";
    public double DistanceEnMetres { get; set; }
    public double DureeEnSecondes { get; set; }
    public string Source { get; set; } = "";
    public DateTime DateDeCalcul { get; set; }
}
