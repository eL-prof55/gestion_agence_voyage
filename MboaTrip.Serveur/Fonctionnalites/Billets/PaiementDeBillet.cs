using MboaTrip.Serveur.Fonctionnalites.Crud;

namespace MboaTrip.Serveur.Fonctionnalites.Billets;

public class PaiementDeBillet : BaseEntity
{
public int ReservationBilletId { get; set; }
public decimal Montant { get; set; }
public string ModeDePaiement { get; set; } = "";
public string ReferenceTransaction { get; set; } = "";
public string Statut { get; set; } = "En attente";
public DateTime DateDePaiement { get; set; } = DateTime.UtcNow;
}
