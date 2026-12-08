namespace MboaTrip.Commun.Roles;

public static class AutorisationsDeLaSecurite
{
    public const string RolesQuiGerentLaSecuriteDeLAgence = NomsDesRoles.Administrateur;

    public static bool LeRoleEstDansLaListe(string role, string listeDeRoles) => listeDeRoles.Split(',').Contains(role);
}
