using MboaTrip.Serveur.Fonctionnalites.Crud;

namespace MboaTrip.Serveur.Fonctionnalites.Gps;

public class ZoneDeVitesse : BaseEntity
{
    public string Nom { get; set; } = "";
    public string TypeDeZone { get; set; } = "";
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public int RayonEnMetres { get; set; }
    public int VitesseLimiteEnKmH { get; set; }
    public string Remarque { get; set; } = "";
}
