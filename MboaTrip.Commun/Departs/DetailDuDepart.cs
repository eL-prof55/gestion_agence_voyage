namespace MboaTrip.Commun.Departs;

public record DetailDuDepart(
    DepartAffiche Depart,
    List<string> Escales,
    int DureeEstimeeEnMinutes,
    List<ChangementDEtatAffiche> HistoriqueDesEtats,
    string MotifDAnnulation);
