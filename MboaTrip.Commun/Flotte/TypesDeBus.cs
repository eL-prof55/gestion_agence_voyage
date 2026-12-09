namespace MboaTrip.Commun.Flotte;

public record TypeDeBus(string Nom, int CapaciteParDefaut);

public static class TypesDeBus
{
    public static readonly TypeDeBus GrandPorteur = new("Grand porteur", 50);
    public static readonly TypeDeBus Coaster = new("Coaster", 30);
    public static readonly TypeDeBus MoyenBus = new("Moyen bus", 20);

    public static readonly IReadOnlyList<TypeDeBus> TousLesTypes = [GrandPorteur, Coaster, MoyenBus];

    public static IReadOnlyList<string> NomsDesTypes => TousLesTypes.Select(type => type.Nom).ToList();

    public static bool EstUnTypeConnu(string nomDuType) => TousLesTypes.Any(type => type.Nom == nomDuType);

    public static bool PeutAvoirDesPlacesVip(string nomDuType) => nomDuType == GrandPorteur.Nom;

    public static int CapaciteParDefautDuType(string nomDuType)
        => TousLesTypes.FirstOrDefault(type => type.Nom == nomDuType)?.CapaciteParDefaut ?? 0;
}
