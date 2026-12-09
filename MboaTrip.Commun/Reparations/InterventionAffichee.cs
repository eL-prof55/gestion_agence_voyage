namespace MboaTrip.Commun.Reparations;

public record PieceAffichee(int Identifiant, string NomDeLaPiece, int Quantite, decimal PrixUnitaire, string Fournisseur)
{
    public decimal Total => Quantite * PrixUnitaire;
}

public record InterventionAffichee(
    int Identifiant,
    int BusId,
    string NumeroInterneDuBus,
    string Immatriculation,
    string Statut,
    string Diagnostic,
    string TravauxEffectues,
    string NomDuReparateur,
    DateTime DateDOuverture,
    DateTime? DateDeFin,
    decimal MainDOeuvre,
    int? KilometrageAuCompteur,
    int? SignalementId,
    string ValideeParNom,
    string CommentaireDeValidation,
    List<PieceAffichee> Pieces)
{
    public decimal CoutDesPieces => Pieces.Sum(piece => piece.Total);

    public decimal CoutTotal => CoutDesPieces + MainDOeuvre;
}
