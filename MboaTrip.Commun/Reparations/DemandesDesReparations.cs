namespace MboaTrip.Commun.Reparations;

public record DemandeDOuvertureDIntervention(int BusId, int? SignalementId, string Diagnostic);

public record DemandeDeMiseAJourDIntervention(string Statut, string Diagnostic, string TravauxEffectues, decimal MainDOeuvre, int? KilometrageAuCompteur);

public record DemandeDePiece(string NomDeLaPiece, int Quantite, decimal PrixUnitaire, string Fournisseur);

public record DemandeDeDecisionSurLIntervention(bool EstAcceptee, string Commentaire, string EtatMecaniqueApresReparation);
