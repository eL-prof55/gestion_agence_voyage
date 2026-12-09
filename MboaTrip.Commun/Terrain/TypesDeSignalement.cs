namespace MboaTrip.Commun.Terrain;

public static class TypesDeSignalement
{
    public const string Panne = "Panne du bus";
    public const string ManqueDeCarburant = "Manque de carburant";
    public const string Accident = "Accident";
    public const string MalaiseDUnPassager = "Malaise d'un passager";
    public const string Insecurite = "Agression ou insécurité";
    public const string RetardImportant = "Retard important";
    public const string ControleNonConforme = "Contrôle avant départ non conforme";
    public const string AppelAuReparateur = "Appel au réparateur";
    public const string Autre = "Autre";

    public static readonly IReadOnlyList<string> TypesProposes =
        [Panne, ManqueDeCarburant, Accident, MalaiseDUnPassager, Insecurite, RetardImportant, Autre];

    public static readonly IReadOnlyList<string> TypesToujoursUrgents = [Accident, MalaiseDUnPassager, Insecurite];

    public static readonly IReadOnlyList<string> TypesQuiConcernentLeMecanicien = [Panne, ManqueDeCarburant, ControleNonConforme, AppelAuReparateur];

    public static bool EstUnTypePropose(string type) => TypesProposes.Contains(type) || type == AppelAuReparateur;
}
