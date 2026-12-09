namespace MboaTrip.Commun.Roles;

public static class AutorisationsDuTerrain
{
    public const string RolesQuiSignalent =
        NomsDesRoles.Administrateur + "," + NomsDesRoles.Chauffeur + "," + NomsDesRoles.Hotesse + "," + NomsDesRoles.Receptionniste;

    public const string RolesQuiVoientLesSignalements = RolesQuiSignalent + "," + NomsDesRoles.Reparateur;

    public const string RolesQuiAppellentLeReparateur = NomsDesRoles.Administrateur + "," + NomsDesRoles.Chauffeur + "," + NomsDesRoles.Hotesse;

    public const string RolesQuiSuiventLesSignalements = NomsDesRoles.Administrateur + "," + NomsDesRoles.Reparateur + "," + NomsDesRoles.Receptionniste;

    public const string RolesQuiResolventLesSignalements = NomsDesRoles.Administrateur + "," + NomsDesRoles.Reparateur;

    public const string RolesQuiControlentLesBus = NomsDesRoles.Administrateur + "," + NomsDesRoles.Hotesse;

    public const string RolesQuiOntDesMissions = NomsDesRoles.Administrateur + "," + NomsDesRoles.Hotesse + "," + NomsDesRoles.Chauffeur;

    public const string RolesQuiReparent = NomsDesRoles.Administrateur + "," + NomsDesRoles.Reparateur;

    public const string RolesQuiValidentLesReparations = NomsDesRoles.Administrateur;

    public const string RolesQuiAffichentLeTableauDInformation = NomsDesRoles.Administrateur + "," + NomsDesRoles.Receptionniste + "," + NomsDesRoles.Caissiere;

    public static bool LeRoleEstDansLaListe(string role, string listeDeRoles) => listeDeRoles.Split(',').Contains(role);
}
