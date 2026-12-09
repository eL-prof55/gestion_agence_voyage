using System.ComponentModel.DataAnnotations;

namespace MboaTrip.Serveur.Fonctionnalites.Billets;

public class DemandeDeVerificationDeBillet
{
[Required]
[StringLength(100)]
public string NumeroDeBillet { get; set; } = "";

[Required]
public int DepartId { get; set; }

public DateTime DateDeVerification { get; set; } = DateTime.UtcNow;
}
