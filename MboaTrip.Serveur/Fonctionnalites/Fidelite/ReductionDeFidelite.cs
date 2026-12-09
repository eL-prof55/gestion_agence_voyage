using MboaTrip.Serveur.Fonctionnalites.Crud;

namespace MboaTrip.Serveur.Fonctionnalites.Fidelite;

public class ReductionDeFidelite : BaseEntity
{
public string Nom { get; set; } = "";
public string Description { get; set; } = "";
public int PointsNecessaires { get; set; }
public decimal ValeurDeLaReduction { get; set; }
public bool EstActive { get; set; } = true;
public DateTime DateDeDebut { get; set; }
public DateTime? DateDeFin { get; set; }
}
