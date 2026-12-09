namespace MboaTrip.Commun.Terrain;

public record SignalementAffiche(
    int Identifiant,
    DateTime DateEtHeure,
    string TypeDeSignalement,
    bool EstUneUrgence,
    int? BusId,
    string NumeroInterneDuBus,
    string Trajet,
    string Lieu,
    string Description,
    string SignaleParNom,
    string RoleDuSignaleur,
    string Statut,
    string PrisEnChargeParNom,
    string Resolution,
    int? InterventionId);
