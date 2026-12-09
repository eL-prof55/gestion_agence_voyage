namespace MboaTrip.Commun.Departs;

public record TrajetAffiche(
    int Identifiant,
    string VilleDeDepart,
    string VilleDArrivee,
    int DureeEstimeeEnMinutes,
    int DistanceEnKilometres,
    decimal TarifNormal,
    decimal TarifVip,
    List<string> Escales,
    bool EstActif)
{
    public string Nom => $"{VilleDeDepart} → {VilleDArrivee}";

    public string DureeAffichee => $"{DureeEstimeeEnMinutes / 60} h {DureeEstimeeEnMinutes % 60:00}";
}
