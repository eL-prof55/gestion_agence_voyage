using System.ComponentModel.DataAnnotations;

namespace MboaTrip.Serveur.Fonctionnalites.Billets;

public class DemandeDAnnulationDeReservation
{
[Required]
public int ReservationBilletId { get; set; }

[Required]
[StringLength(300)]
public string Motif { get; set; } = "";

public DateTime DateDeDemande { get; set; } = DateTime.UtcNow;
}
