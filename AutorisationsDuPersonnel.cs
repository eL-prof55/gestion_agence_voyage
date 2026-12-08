namespace MboaTrip.Commun.Roles;

public static class AutorisationsDuPersonnel
{
    public const string RolesQuiPeuventGererLePersonnel = NomsDesRoles.Administrateur;

    public const string RolesQuiPeuventConsulterLePlanning = NomsDesRoles.Administrateur + "," + NomsDesRoles.Receptionniste;

    public const string RolesQuiPeuventProgrammerDesMissions = NomsDesRoles.Administrateur + "," + NomsDesRoles.Receptionniste;

    public const string RolesQuiEvaluentLesMissions = NomsDesRoles.Administrateur;

    public const string RolesQuiPartentEnMission = NomsDesRoles.Chauffeur + "," + NomsDesRoles.Hotesse;

    public static bool LeRoleEstDansLaListe(string role, string listeDeRoles)
        => listeDeRoles.Split(',').Contains(role);
}
