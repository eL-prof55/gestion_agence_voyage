namespace MboaTrip.Commun.Roles;

public static class AutorisationsDesRapports
{
    public const string RolesQuiConsultentLesRapports = NomsDesRoles.Administrateur + "," + NomsDesRoles.Comptable;

    public const string RolesQuiGerentAgencyWatch = NomsDesRoles.Administrateur;

    public static bool LeRoleEstDansLaListe(string role, string listeDeRoles) => listeDeRoles.Split(',').Contains(role);
}
