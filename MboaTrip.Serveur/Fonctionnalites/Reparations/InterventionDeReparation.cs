using MboaTrip.Serveur.Fonctionnalites.Flotte;

namespace MboaTrip.Serveur.Fonctionnalites.Reparations;

public class InterventionDeReparation
{
    public int Id { get; set; }
    public int BusId { get; set; }
    public Bus? Bus { get; set; }
    public int? SignalementId { get; set; }
    public string Statut { get; set; } = "";
    public string Diagnostic { get; set; } = "";
    public string TravauxEffectues { get; set; } = "";
    public decimal MainDOeuvre { get; set; }
    public int? KilometrageAuCompteur { get; set; }
    public int ReparateurId { get; set; }
    public string NomDuReparateur { get; set; } = "";
    public DateTime DateDOuverture { get; set; }
    public DateTime? DateDeFin { get; set; }
    public string ValideeParNom { get; set; } = "";
    public DateTime? DateDeValidation { get; set; }
    public string CommentaireDeValidation { get; set; } = "";

    public List<PieceDIntervention> Pieces { get; set; } = [];
}
