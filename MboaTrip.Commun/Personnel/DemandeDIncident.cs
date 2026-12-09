namespace MboaTrip.Commun.Personnel;

public record DemandeDIncident(
    string TypeDIncident,
    string Gravite,
    DateTime DateDeLIncident,
    string Description);
