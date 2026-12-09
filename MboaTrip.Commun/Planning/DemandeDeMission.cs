namespace MboaTrip.Commun.Planning;

public record DemandeDeMission(
    string VilleDeDepart,
    string VilleDArrivee,
    DateTime Debut,
    DateTime FinPrevue,
    int BusId,
    int ChauffeurId,
    int? HotesseId);
