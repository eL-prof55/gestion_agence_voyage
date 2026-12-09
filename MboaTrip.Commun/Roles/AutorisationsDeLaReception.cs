namespace MboaTrip.Commun.Roles;

public static class AutorisationsDeLaReception
{
    public const string RolesQuiGerentLesDemandes = NomsDesRoles.Administrateur + "," + NomsDesRoles.Receptionniste + "," + NomsDesRoles.Caissiere;

    public const string RolesQuiPeuventSupprimer = NomsDesRoles.Administrateur;

    public static bool LeRoleEstDansLaListe(string role, string listeDeRoles) => listeDeRoles.Split(',').Contains(role);
}
