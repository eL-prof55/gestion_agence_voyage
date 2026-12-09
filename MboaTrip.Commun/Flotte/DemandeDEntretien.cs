namespace MboaTrip.Commun.Flotte;

public record DemandeDEntretien(
    string TypeDEntretien,
    DateTime DatePrevue,
    int? KilometragePrevu,
    string Remarque);
