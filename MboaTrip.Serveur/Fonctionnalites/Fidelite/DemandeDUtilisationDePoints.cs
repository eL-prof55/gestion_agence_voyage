using System.ComponentModel.DataAnnotations;

namespace MboaTrip.Serveur.Fonctionnalites.Fidelite;

public class DemandeDUtilisationDePoints
{
[Required]
public int ClientId { get; set; }

[Required]
public int CarteDeFideliteId { get; set; }

[Range(1, int.MaxValue)]
public int NombreDePoints { get; set; }

public string? Motif { get; set; }
}
