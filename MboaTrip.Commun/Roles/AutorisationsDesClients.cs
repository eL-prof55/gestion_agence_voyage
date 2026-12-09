namespace MboaTrip.Commun.Roles;

public static class AutorisationsDesClients
{
    public const string RolesQuiPeuventGererLesClients =
        NomsDesRoles.Administrateur + "," + NomsDesRoles.Caissiere + "," + NomsDesRoles.Receptionniste;

    public const string RolesQuiPeuventVoirLaCni =
        NomsDesRoles.Administrateur + "," + NomsDesRoles.Caissiere + "," + NomsDesRoles.Receptionniste;

    public static bool LeRoleEstDansLaListe(string role, string listeDeRoles) => listeDeRoles.Split(',').Contains(role);
}
