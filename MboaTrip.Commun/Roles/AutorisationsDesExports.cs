namespace MboaTrip.Commun.Roles;

public static class AutorisationsDesExports
{
    public const string RolesQuiExportentLesVentes =
        NomsDesRoles.Administrateur + "," + NomsDesRoles.Comptable + "," + NomsDesRoles.Caissiere;

    public const string RolesQuiVoientToutesLesVentes = NomsDesRoles.Administrateur + "," + NomsDesRoles.Comptable;

    public static bool LeRoleEstDansLaListe(string role, string listeDesRoles)
        => listeDesRoles.Split(',').Contains(role);
}
