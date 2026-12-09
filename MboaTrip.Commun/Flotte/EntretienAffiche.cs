namespace MboaTrip.Commun.Flotte;

public record EntretienAffiche(
    int Identifiant,
    string TypeDEntretien,
    DateTime DatePrevue,
    int? KilometragePrevu,
    bool EstEffectue,
    DateTime? DateEffectuee,
    string Remarque);
