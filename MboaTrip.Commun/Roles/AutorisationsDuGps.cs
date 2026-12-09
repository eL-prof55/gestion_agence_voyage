namespace MboaTrip.Commun.Roles;

public static class AutorisationsDuGps
{
    public const string RolesQuiEnvoientLeurPosition = NomsDesRoles.Administrateur + "," + NomsDesRoles.Chauffeur + "," + NomsDesRoles.Hotesse;

    public const string RolesQuiSuiventLesBus = NomsDesRoles.Administrateur + "," + NomsDesRoles.Receptionniste + "," + NomsDesRoles.Caissiere;

    public const string RolesQuiVoientLesItineraires =
        NomsDesRoles.Administrateur + "," + NomsDesRoles.Receptionniste + "," + NomsDesRoles.Chauffeur + "," + NomsDesRoles.Hotesse;

    public const string RolesQuiGerentLesZones = NomsDesRoles.Administrateur;

    public static bool LeRoleEstDansLaListe(string role, string listeDeRoles) => listeDeRoles.Split(',').Contains(role);
}
