namespace MboaTrip.Commun.Personnel;

public static class TypesDIncident
{
    public const string Retard = "Retard";
    public const string Accident = "Accident";
    public const string ExcesDeVitesse = "Excès de vitesse";
    public const string Infraction = "Infraction routière";
    public const string Comportement = "Comportement";
    public const string PlainteDUnClient = "Plainte d'un client";
    public const string Autre = "Autre";

    public static readonly IReadOnlyList<string> TousLesTypes = [Retard, Accident, ExcesDeVitesse, Infraction, Comportement, PlainteDUnClient, Autre];

    public static bool EstUnTypeConnu(string type) => TousLesTypes.Contains(type);
}
