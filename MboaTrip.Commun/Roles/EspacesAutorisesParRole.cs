namespace MboaTrip.Commun.Roles;

public static class EspacesAutorisesParRole
{
    public static readonly IReadOnlyList<EspaceDeTravail> TousLesEspaces =
    [
        new(NomsDesRoles.Administrateur, "Administrateur", "Vue générale de toute l'agence"),
        new(NomsDesRoles.Caissiere, "Caissière", "Ventes, billets et caisse"),
        new(NomsDesRoles.Receptionniste, "Réceptionniste", "Clients, réservations et informations"),
        new(NomsDesRoles.Hotesse, "Hôtesse", "Départs, passagers et missions"),
        new(NomsDesRoles.Chauffeur, "Chauffeur", "Mes voyages, GPS et urgences"),
        new(NomsDesRoles.Comptable, "Comptable", "Recettes, dépenses et rapports"),
        new(NomsDesRoles.Reparateur, "Réparateur", "Véhicules, pannes et interventions")
    ];

    public static bool LeRolePeutOuvrirLEspace(string roleDeLEmploye, string roleDeLEspace)
        => roleDeLEmploye == NomsDesRoles.Administrateur || roleDeLEmploye == roleDeLEspace;

    public static IReadOnlyList<string> EspacesDuRole(string roleDeLEmploye)
        => TousLesEspaces
            .Where(espace => LeRolePeutOuvrirLEspace(roleDeLEmploye, espace.RoleConcerne))
            .Select(espace => espace.RoleConcerne)
            .ToList();
}
