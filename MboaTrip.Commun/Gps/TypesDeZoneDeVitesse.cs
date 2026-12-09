namespace MboaTrip.Commun.Gps;

public static class TypesDeZoneDeVitesse
{
    public const string RadarFixe = "Radar fixe";
    public const string Agglomeration = "Agglomération";
    public const string ZoneScolaire = "Zone scolaire";
    public const string ZoneDangereuse = "Zone dangereuse";
    public const string PosteDeControle = "Poste de contrôle";

    public static readonly IReadOnlyList<string> TousLesTypes = [RadarFixe, Agglomeration, ZoneScolaire, ZoneDangereuse, PosteDeControle];

    public static bool EstUnTypeConnu(string type) => TousLesTypes.Contains(type);
}
