using MboaTrip.Commun.Roles;

namespace MboaTrip.Serveur.Fonctionnalites.Assistant;

public static class GuideDesEcransParRole
{
    private const string EcransCommuns = "« Accueil » (chiffres du jour), « Assistant IA », « Ma sécurité » (mot de passe et code à 6 chiffres).";

    private static readonly Dictionary<string, string> ecransParRole = new()
    {
        [NomsDesRoles.Administrateur] = "Flotte et Bus Health, Personnel, Smart Planning, Départs, Clients, Billets, Caisses et écarts, Alertes, "
            + "Pannes et signalements, Interventions mécaniques (valider une réparation), Tableau des départs, Suivi GPS des bus, Radars et zones de vitesse, "
            + "Rapports (PDF et e-mail), Agency Watch, Sécurité de l'agence (sauvegardes, comptes), Demandes et réclamations.",
        [NomsDesRoles.Caissiere] = "Ma caisse (ouvrir avec le fond, dépenses avec photo du reçu, clôturer en comptant par coupure), Caisses et écarts, "
            + "Départs, Vendre un billet (choix du siège, paiement), Billets (annuler, réimprimer), Clients et Client 360°, Tableau des départs, Suivi GPS des bus, "
            + "Demandes et réclamations. Une caisse fermée empêche toute vente. Un remboursement passe par un administrateur ou un comptable.",
        [NomsDesRoles.Receptionniste] = "C'est elle qui programme les voyages : Smart Planning (bus, chauffeur, hôtesse, heure) et Départs (créer un départ). "
            + "Aussi : Demandes et réclamations, Clients, pré-réservation, Tableau des départs, Suivi GPS des bus, Itinéraires des voyages, "
            + "Pannes et signalements (lecture), Signaler un problème. La réceptionniste n'encaisse jamais d'argent et ne change pas les tarifs des trajets.",
        [NomsDesRoles.Comptable] = "Les comptes seulement : « Carburant et dépenses » (pleins, lavage, pièces, assurance des bus) et « Rapports » (aperçu, PDF, envoi par e-mail). Pas de billets ni de caisse.",
        [NomsDesRoles.Hotesse] = "Ma mission du jour (contrôle avant départ en 10 points, liste des passagers, repas VIP), Faire embarquer (scanner les billets), "
            + "Signaler un problème et bouton URGENCE, Mon planning, Ma route (itinéraire et radars).",
        [NomsDesRoles.Chauffeur] = "Ma route (carte de l'itinéraire, durée prévue, radars avec l'heure de passage, simulateur de conduite), "
            + "Ma mission du jour, Mon planning, Signaler un problème avec le bouton URGENCE (117 police, 118 pompiers, 119 urgence médicale).",
        [NomsDesRoles.Reparateur] = "Pannes et signalements (prendre en charge, ouvrir une intervention), Interventions mécaniques (diagnostic, pièces, "
            + "main-d'œuvre, passer « Terminée · à valider »), Bus Health. Seul l'administrateur remet un bus en service."
    };

    public static string DecrireLesEcrans(string role)
        => $"{(ecransParRole.TryGetValue(role, out string? ecrans) ? ecrans : "")} Toujours disponibles : {EcransCommuns}";
}
