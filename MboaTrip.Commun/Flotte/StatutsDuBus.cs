namespace MboaTrip.Commun.Flotte;

public static class StatutsDuBus
{
    public const string Disponible = "Disponible";
    public const string EnService = "En service";
    public const string EnReparation = "En réparation";
    public const string Immobilise = "Immobilisé";
    public const string HorsService = "Hors service";

    public static readonly IReadOnlyList<string> TousLesStatuts = [Disponible, EnService, EnReparation, Immobilise, HorsService];

    public static readonly IReadOnlyList<string> StatutsQuiEmpechentLAffectation = [EnReparation, Immobilise, HorsService];

    public static bool EstUnStatutConnu(string statut) => TousLesStatuts.Contains(statut);
}
