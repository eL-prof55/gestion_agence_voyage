namespace MboaTrip.Commun.Rapports;

public static class TypesDeRapport
{
    public const string Journalier = "Journalier";
    public const string Mensuel = "Mensuel";
    public const string Personnalise = "Personnalisé";

    public static readonly IReadOnlyList<string> TousLesTypes = [Journalier, Mensuel, Personnalise];

    public static bool EstUnTypeConnu(string type) => TousLesTypes.Contains(type);
}
