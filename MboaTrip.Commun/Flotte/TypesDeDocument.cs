namespace MboaTrip.Commun.Flotte;

public static class TypesDeDocument
{
    public const string CarteGrise = "Carte grise";
    public const string Assurance = "Assurance";
    public const string VisiteTechnique = "Visite technique";
    public const string LicenceDeTransport = "Licence de transport";

    public static readonly IReadOnlyList<string> TousLesTypes = [CarteGrise, Assurance, VisiteTechnique, LicenceDeTransport];

    public static readonly IReadOnlyList<string> DocumentsObligatoiresPourRouler = [Assurance, VisiteTechnique];

    public static bool EstUnTypeConnu(string typeDeDocument) => TousLesTypes.Contains(typeDeDocument);
}
