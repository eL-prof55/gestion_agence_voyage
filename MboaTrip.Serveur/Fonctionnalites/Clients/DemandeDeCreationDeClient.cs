using System.ComponentModel.DataAnnotations;

namespace MboaTrip.Serveur.Fonctionnalites.Clients;

public class DemandeDeCreationDeClient
{
[Required]
[StringLength(100)]
public string Nom { get; set; } = "";

[Required]
[StringLength(100)]
public string Prenom { get; set; } = "";

[Required]
[Phone]
public string Telephone { get; set; } = "";

[EmailAddress]
public string? Email { get; set; }
}