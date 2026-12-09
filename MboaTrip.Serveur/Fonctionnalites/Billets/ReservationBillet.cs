using MboaTrip.Serveur.Fonctionnalites.Crud;

namespace MboaTrip.Serveur.Fonctionnalites.Billets;

public class ReservationBillet : BaseEntity
{
public int ClientId { get; set; }
public int DepartId { get; set; }
public string Reference { get; set; } = "";
public DateTime DateReservation { get; set; } = DateTime.UtcNow;
public int NombreDePlaces { get; set; } = 1;
public decimal MontantTotal { get; set; }
public string Statut { get; set; } = "En attente";
}
