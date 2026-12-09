using System.ComponentModel.DataAnnotations;

namespace MboaTrip.Serveur.Fonctionnalites.Fidelite;

public class DemandeDeConsultationDeFidelite
{
[Required]
public int ClientId { get; set; }

public bool InclureHistorique { get; set; } = true;

public bool InclureReductionsDisponibles { get; set; } = true;
}
