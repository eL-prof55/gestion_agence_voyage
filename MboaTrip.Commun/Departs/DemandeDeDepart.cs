namespace MboaTrip.Commun.Departs;

public record DemandeDeDepart(
    int TrajetId,
    DateTime HeureDeDepart,
    string TypeDeBusSouhaite,
    int? BusId,
    int? ChauffeurId,
    int? HotesseId,
    bool SansHotesse,
    decimal? TarifNormal,
    decimal? TarifVip);
