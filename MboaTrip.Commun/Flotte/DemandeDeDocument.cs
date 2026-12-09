namespace MboaTrip.Commun.Flotte;

public record DemandeDeDocument(
    string TypeDeDocument,
    string Numero,
    DateTime DateDeDelivrance,
    DateTime? DateDExpiration);
