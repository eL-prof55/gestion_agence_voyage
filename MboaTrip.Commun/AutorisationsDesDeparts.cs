namespace MboaTrip.Commun.Roles;

public static class AutorisationsDesDeparts
{
    public const string RolesQuiPeuventConsulter =
        NomsDesRoles.Administrateur + "," + NomsDesRoles.Caissiere + "," + NomsDesRoles.Receptionniste + "," + NomsDesRoles.Hotesse;

    public const string RolesQuiPeuventProgrammer = NomsDesRoles.Administrateur + "," + NomsDesRoles.Receptionniste;

    public const string RolesQuiGerentLesTrajets = NomsDesRoles.Administrateur;

    public const string RolesQuiPeuventChangerLEtat = NomsDesRoles.Administrateur + "," + NomsDesRoles.Receptionniste + "," + NomsDesRoles.Hotesse;

    public const string RolesQuiPeuventAnnuler = NomsDesRoles.Administrateur;

    public static bool LeRoleEstDansLaListe(string role, string listeDeRoles) => listeDeRoles.Split(',').Contains(role);
}
