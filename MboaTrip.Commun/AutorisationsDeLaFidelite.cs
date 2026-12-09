namespace MboaTrip.Commun.Roles;

public static class AutorisationsDeLaFidelite
{
public const string RolesQuiConsultent =
NomsDesRoles.Administrateur + "," +
NomsDesRoles.Comptable + "," +
NomsDesRoles.Receptionniste;

public const string RolesQuiGerent =
NomsDesRoles.Administrateur + "," +
NomsDesRoles.Comptable;
}
