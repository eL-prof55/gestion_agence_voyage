namespace MboaTrip.Commun.Flotte;

public record DocumentAffiche(
    int Identifiant,
    string TypeDeDocument,
    string Numero,
    DateTime DateDeDelivrance,
    DateTime? DateDExpiration,
    int? JoursAvantExpiration);
