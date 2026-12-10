namespace MboaTrip.Serveur.Fonctionnalites.Billets;

public class ReponseDeRechercheDeBillets
{
public bool Succes { get; set; }
public string Message { get; set; } = string.Empty;
public int NombreTotal { get; set; }
public int Page { get; set; }
public int TaillePage { get; set; }
public List<ReservationBillet> Reservations { get; set; } = new();
}
