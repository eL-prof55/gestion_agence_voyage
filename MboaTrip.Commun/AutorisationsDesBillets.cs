namespace MboaTrip.Commun.Roles;

public static class AutorisationsDesBillets
{
    public const string RolesQuiPeuventConsulter =
        NomsDesRoles.Administrateur + "," + NomsDesRoles.Caissiere + "," + NomsDesRoles.Receptionniste + "," + NomsDesRoles.Hotesse;

    public const string RolesQuiPeuventVendre = NomsDesRoles.Administrateur + "," + NomsDesRoles.Caissiere;

    public const string RolesQuiPeuventPreReserver = NomsDesRoles.Administrateur + "," + NomsDesRoles.Caissiere + "," + NomsDesRoles.Receptionniste;

    public const string RolesQuiPeuventEncaisser = NomsDesRoles.Administrateur + "," + NomsDesRoles.Caissiere;

    public const string RolesQuiPeuventAnnuler = NomsDesRoles.Administrateur + "," + NomsDesRoles.Caissiere;

    public const string RolesQuiPeuventRembourser = NomsDesRoles.Administrateur;

    public const string RolesQuiPeuventVerifier =
        NomsDesRoles.Administrateur + "," + NomsDesRoles.Caissiere + "," + NomsDesRoles.Receptionniste + "," + NomsDesRoles.Hotesse;

    public const string RolesQuiGerentLesBagages = NomsDesRoles.Administrateur + "," + NomsDesRoles.Caissiere + "," + NomsDesRoles.Receptionniste;

    public static bool LeRoleEstDansLaListe(string role, string listeDeRoles) => listeDeRoles.Split(',').Contains(role);
}
