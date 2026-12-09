namespace MboaTrip.Commun.Roles;

public static class AutorisationsDesCaisses
{
    public const string RolesQuiTiennentUneCaisse = NomsDesRoles.Administrateur + "," + NomsDesRoles.Caissiere;

    public const string RolesQuiSurveillentLesCaisses = NomsDesRoles.Administrateur;

    public const string RolesQuiConsultentLesCaisses = NomsDesRoles.Administrateur + "," + NomsDesRoles.Caissiere;

    public const string RolesQuiRecoiventLesAlertes = NomsDesRoles.Administrateur;

    public static bool LeRoleEstDansLaListe(string role, string listeDeRoles) => listeDeRoles.Split(',').Contains(role);
}
