using System.ComponentModel.DataAnnotations;

namespace MboaTrip.Serveur.Fonctionnalites.Clients;

public class DemandeDeModificationDeClient
{
[StringLength(100)]
public string? Nom { get; set; }

[StringLength(100)]
public string? Prenom { get; set; }

[Phone]
public string? Telephone { get; set; }

[EmailAddress]
public string? Email { get; set; }

public bool? EstActif { get; set; }
}
