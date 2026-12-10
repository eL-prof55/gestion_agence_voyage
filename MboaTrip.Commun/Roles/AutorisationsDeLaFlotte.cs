namespace MboaTrip.Commun.Roles;

public static class AutorisationsDeLaFlotte
{
    public const string RolesQuiPeuventConsulter =
        NomsDesRoles.Administrateur + "," + NomsDesRoles.Comptable + "," + NomsDesRoles.Reparateur + "," + NomsDesRoles.Receptionniste;

    public const string RolesQuiVoientLeMenuDeLaFlotte =
        NomsDesRoles.Administrateur + "," + NomsDesRoles.Reparateur + "," + NomsDesRoles.Receptionniste;

    public const string RolesQuiConsultentBusHealth = NomsDesRoles.Administrateur + "," + NomsDesRoles.Receptionniste;

    public const string RolesQuiSuiventLeCarburantEtLesDepenses = NomsDesRoles.Administrateur + "," + NomsDesRoles.Comptable;

    public const string RolesQuiPeuventGererLesBus = NomsDesRoles.Administrateur;

    public const string RolesQuiPeuventAjouterUneDepense = NomsDesRoles.Administrateur + "," + NomsDesRoles.Comptable;

    public const string RolesQuiPeuventGererLEntretien = NomsDesRoles.Administrateur + "," + NomsDesRoles.Reparateur;

    public static bool LeRoleEstDansLaListe(string role, string listeDeRoles)
        => listeDeRoles.Split(',').Contains(role);
}
