namespace MboaTrip.Commun.Departs;

public record DepartAffiche(
    int Identifiant,
    string NumeroDuDepart,
    int TrajetId,
    string VilleDeDepart,
    string VilleDArrivee,
    DateTime HeureDeDepart,
    DateTime HeureDArriveePrevue,
    int MissionId,
    int BusId,
    string NumeroInterneDuBus,
    string TypeDeBus,
    string NomDuChauffeur,
    string NomDeLHotesse,
    decimal TarifNormal,
    decimal TarifVip,
    string Etat,
    int PlacesTotales,
    int PlacesVendues,
    int PlacesReservees,
    bool LesReservationsSontOuvertes,
    DateTime FermetureDesReservations)
{
    public string Trajet => $"{VilleDeDepart} → {VilleDArrivee}";

    public int PlacesLibres => Math.Max(0, PlacesTotales - PlacesVendues - PlacesReservees);
}
