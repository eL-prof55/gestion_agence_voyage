using MboaTrip.Serveur.Fonctionnalites.Crud;

namespace MboaTrip.Serveur.Fonctionnalites.Clients;

public class HistoriqueDesReservationsClient : BaseEntity
{
public int ClientId { get; set; }
public int ReservationBilletId { get; set; }
public DateTime DateDeReservation { get; set; } = DateTime.UtcNow;
public decimal MontantPaye { get; set; }
public string Statut { get; set; } = "";
}
