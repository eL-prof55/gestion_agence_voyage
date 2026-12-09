namespace MboaTrip.Commun.Departs;

public static class EtatsDuDepart
{
    public const string Programme = "Programmé";
    public const string Embarquement = "Embarquement";
    public const string EnRoute = "En route";
    public const string Arrive = "Arrivé";
    public const string Annule = "Annulé";

    public static readonly IReadOnlyList<string> TousLesEtats = [Programme, Embarquement, EnRoute, Arrive, Annule];

    private static readonly Dictionary<string, string[]> EtatsSuivantsAutorises = new()
    {
        [Programme] = [Embarquement, Annule],
        [Embarquement] = [EnRoute, Annule],
        [EnRoute] = [Arrive],
        [Arrive] = [],
        [Annule] = []
    };

    public static IReadOnlyList<string> EtatsSuivants(string etatActuel)
        => EtatsSuivantsAutorises.TryGetValue(etatActuel, out string[]? etats) ? etats : [];

    public static bool LeChangementEstAutorise(string etatActuel, string nouvelEtat)
        => EtatsSuivants(etatActuel).Contains(nouvelEtat);
}
