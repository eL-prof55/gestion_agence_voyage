namespace MboaTrip.Commun.Flotte;

public record DepenseDeLaFlotte(
    int Identifiant,
    DateTime DateDeLaDepense,
    int BusId,
    string NumeroInterneDuBus,
    string Categorie,
    decimal Montant,
    string Description,
    int? KilometrageAuCompteur,
    string EnregistreePar);

public record EntretienDeLaFlotte(
    int Identifiant,
    int BusId,
    string NumeroInterneDuBus,
    string TypeDeBus,
    int KilometrageActuelDuBus,
    string TypeDEntretien,
    DateTime DatePrevue,
    int? KilometragePrevu,
    bool EstEffectue,
    DateTime? DateEffectuee,
    string Remarque)
{
    public bool EstEnRetard => !EstEffectue
        && (DatePrevue.Date < DateTime.Today || (KilometragePrevu is int kilometrage && KilometrageActuelDuBus >= kilometrage));
}
