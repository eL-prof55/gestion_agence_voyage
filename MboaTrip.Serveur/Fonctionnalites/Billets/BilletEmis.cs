using MboaTrip.Serveur.Fonctionnalites.Crud;

namespace MboaTrip.Serveur.Fonctionnalites.Billets;

public class BilletEmis : BaseEntity
{
public int ReservationBilletId { get; set; }
public string NumeroDeBillet { get; set; } = "";
public string NomDuPassager { get; set; } = "";
public string TelephoneDuPassager { get; set; } = "";
public string NumeroDeSiege { get; set; } = "";
public DateTime DateEmission { get; set; } = DateTime.UtcNow;
public string Statut { get; set; } = "Valide";
}
