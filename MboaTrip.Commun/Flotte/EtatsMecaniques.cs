namespace MboaTrip.Commun.Flotte;

public static class EtatsMecaniques
{
    public const string Bon = "Bon";
    public const string Moyen = "Moyen";
    public const string AControler = "À contrôler";
    public const string Mauvais = "Mauvais";

    public static readonly IReadOnlyList<string> TousLesEtats = [Bon, Moyen, AControler, Mauvais];

    public static bool EstUnEtatConnu(string etat) => TousLesEtats.Contains(etat);
}
