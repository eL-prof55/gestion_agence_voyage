namespace MboaTrip.Commun.Caisses;

public static class ComptesDeDestination
{
    public const string CoffreDeLAgence = "Coffre de l'agence";
    public const string CompteBancaire = "Compte bancaire de l'agence";
    public const string CompteOrangeMoney = "Compte Orange Money de l'agence";
    public const string CompteMtnMobileMoney = "Compte MTN Mobile Money de l'agence";

    public static readonly IReadOnlyList<string> TousLesComptes = [CoffreDeLAgence, CompteBancaire, CompteOrangeMoney, CompteMtnMobileMoney];

    public static bool EstUnCompteConnu(string compte) => TousLesComptes.Contains(compte);
}
