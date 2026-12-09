namespace MboaTrip.Commun.Personnel;

public record IncidentAffiche(
    int Identifiant,
    DateTime DateDeLIncident,
    string TypeDIncident,
    string Gravite,
    string Description,
    string EnregistrePar);
