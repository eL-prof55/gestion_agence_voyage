using MboaTrip.Serveur.Fonctionnalites.Crud;
using MboaTrip.Serveur.Fonctionnalites.Flotte;

namespace MboaTrip.Serveur.Fonctionnalites.Reparations;

public class InterventionDeReparation : BaseEntity
{
public int BusId { get; set; }
public Bus? Bus { get; set; }

public string TypeDIntervention { get; set; } = "";
public string Description { get; set; } = "";
public string Garage { get; set; } = "";

public DateTime DateDeDebut { get; set; }
public DateTime? DateDeFin { get; set; }

public decimal Cout { get; set; }
public string Statut { get; set; } = "En attente";
}
