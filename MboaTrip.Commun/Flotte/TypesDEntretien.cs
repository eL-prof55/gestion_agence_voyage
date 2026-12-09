namespace MboaTrip.Commun.Flotte;

public static class TypesDEntretien
{
    public const string Vidange = "Vidange";
    public const string Pneus = "Pneus";
    public const string Freins = "Freins";
    public const string Climatisation = "Climatisation";
    public const string RevisionGenerale = "Révision générale";

    public static readonly IReadOnlyList<string> TousLesTypes = [Vidange, Pneus, Freins, Climatisation, RevisionGenerale];

    public static bool EstUnTypeConnu(string typeDEntretien) => TousLesTypes.Contains(typeDEntretien);
}
