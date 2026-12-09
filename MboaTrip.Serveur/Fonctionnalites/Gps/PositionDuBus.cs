using MboaTrip.Serveur.Fonctionnalites.Crud;
using MboaTrip.Serveur.Fonctionnalites.Flotte;

namespace MboaTrip.Serveur.Fonctionnalites.Gps;

public class PositionDuBus : BaseEntity
{
public int BusId { get; set; }
public Bus? Bus { get; set; }

public double Latitude { get; set; }
public double Longitude { get; set; }

public double Vitesse { get; set; }
public DateTime DateEtHeure { get; set; } = DateTime.UtcNow;
}