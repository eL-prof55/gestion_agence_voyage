using System.ComponentModel.DataAnnotations;

namespace MboaTrip.Serveur.Fonctionnalites.Billets;

public class DemandeDeReservationDeBillet
{
[Required]
public int ClientId { get; set; }

[Required]
public int DepartId { get; set; }

[Required]
[Range(1, 10)]
public int NombreDePlaces { get; set; } = 1;

[Required]
[StringLength(100)]
public string NomDuPassager { get; set; } = "";

[Required]
[Phone]
public string TelephoneDuPassager { get; set; } = "";

public string? EmailDuPassager { get; set; }
}
