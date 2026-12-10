namespace MboaTrip.Serveur.Fonctionnalites.Clients;

public class DemandeDeConsultationHistoriqueClient
{
public int ClientId { get; set; }
public DateTime? DateDebut { get; set; }
public DateTime? DateFin { get; set; }
public string? StatutReservation { get; set; }
public int Page { get; set; } = 1;
public int TaillePage { get; set; } = 20;
}
