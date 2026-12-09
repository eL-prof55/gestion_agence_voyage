namespace MboaTrip.Commun.Flotte;

public static class ReglesDuBus
{
    public const int CapaciteMaximale = 80;

    public static string? VerifierLaDemande(DemandeDeBus demande)
    {
        if (demande.Immatriculation.Trim().Length < 5)
            return "L'immatriculation est obligatoire (exemple : LT 482 AB).";
        if (string.IsNullOrWhiteSpace(demande.NumeroInterne))
            return "Le numéro interne est obligatoire (exemple : TE-004).";
        if (!TypesDeBus.EstUnTypeConnu(demande.TypeDeBus))
            return "Choisissez un type de bus : Grand porteur, Coaster ou Moyen bus.";
        if (demande.CapaciteReelle < 1 || demande.CapaciteReelle > CapaciteMaximale)
            return $"La capacité réelle doit être comprise entre 1 et {CapaciteMaximale} places.";
        if (demande.AnneeDeMiseEnService < 1980 || demande.AnneeDeMiseEnService > DateTime.Today.Year)
            return "L'année de mise en service n'est pas valable.";
        if (demande.Kilometrage < 0)
            return "Le kilométrage ne peut pas être négatif.";
        if (!EtatsMecaniques.EstUnEtatConnu(demande.EtatMecanique))
            return "Choisissez un état mécanique.";
        return null;
    }

    public static string NormaliserLImmatriculation(string immatriculation)
        => string.Join(' ', immatriculation.Trim().ToUpperInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));
}
