namespace MboaTrip.Commun.Personnel;

public static class GravitesDIncident
{
    public const string Faible = "Faible";
    public const string Moyenne = "Moyenne";
    public const string Grave = "Grave";

    public static readonly IReadOnlyList<string> ToutesLesGravites = [Faible, Moyenne, Grave];

    public static bool EstUneGraviteConnue(string gravite) => ToutesLesGravites.Contains(gravite);
}
