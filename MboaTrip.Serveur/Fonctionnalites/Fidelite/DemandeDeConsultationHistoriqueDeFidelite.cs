namespace MboaTrip.Serveur.Fonctionnalites.Fidelite;

public class DemandeDeConsultationHistoriqueDeFidelite
{
public int ClientId { get; set; }
public int? CarteDeFideliteId { get; set; }
public DateTime? DateDebut { get; set; }
public DateTime? DateFin { get; set; }
public string? TypeOperation { get; set; }
public int Page { get; set; } = 1;
public int TaillePage { get; set; } = 20;
}
