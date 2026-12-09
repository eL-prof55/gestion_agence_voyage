namespace MboaTrip.Commun.Roles;

public static class NomsDesRoles
{
    public const string Administrateur = "Administrateur";
    public const string Caissiere = "Caissière";
    public const string Receptionniste = "Réceptionniste";
    public const string Hotesse = "Hôtesse";
    public const string Chauffeur = "Chauffeur";
    public const string Comptable = "Comptable";
    public const string Reparateur = "Réparateur";

    public static readonly IReadOnlyList<string> TousLesRoles =
    [
        Administrateur, Caissiere, Receptionniste, Hotesse, Chauffeur, Comptable, Reparateur
    ];

    public static bool EstUnRoleConnu(string nomDuRole) => TousLesRoles.Contains(nomDuRole);
}
