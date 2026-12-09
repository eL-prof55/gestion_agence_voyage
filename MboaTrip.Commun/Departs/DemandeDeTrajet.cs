namespace MboaTrip.Commun.Departs;

public record DemandeDeTrajet(
    string VilleDeDepart,
    string VilleDArrivee,
    int DureeEstimeeEnMinutes,
    int DistanceEnKilometres,
    decimal TarifNormal,
    decimal TarifVip,
    List<string> Escales,
    bool EstActif);
