namespace MboaTrip.Serveur.Fonctionnalites.Billets;

public class CritereDeRechercheDeBillet
{
public string? Reference { get; set; }
public int? ClientId { get; set; }
public int? DepartId { get; set; }
public string? Statut { get; set; }
public DateTime? DateDebut { get; set; }
public DateTime? DateFin { get; set; }
public int Page { get; set; } = 1;
public int TaillePage { get; set; } = 20;
}
