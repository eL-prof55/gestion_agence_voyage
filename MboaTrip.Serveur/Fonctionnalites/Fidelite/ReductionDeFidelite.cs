using MboaTrip.Serveur.Fonctionnalites.Crud;

namespace MboaTrip.Serveur.Fonctionnalites.Fidelite;

public class ReductionDeFidelite : BaseEntity
{
public int BilletId { get; set; }
public string NumeroDeLaCarte { get; set; } = "";
public decimal PrixAvantReduction { get; set; }
public decimal MontantDeLaReduction { get; set; }
public int PointsNecessaires { get; set; }
public bool EstActive { get; set; } = true;
public DateTime DateDeDebut { get; set; }
public DateTime? DateDeFin { get; set; }
}
