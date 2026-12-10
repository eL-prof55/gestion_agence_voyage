using MboaTrip.Commun.Roles;

namespace MboaTrip.Commun.Assistant;

public static class QuestionsSuggereesParRole
{
    private static readonly Dictionary<string, List<string>> questionsParRole = new()
    {
        [NomsDesRoles.Administrateur] =
        [
            "Résume-moi la journée en 5 points.",
            "Quelles alertes dois-je traiter en premier ?",
            "Quel trajet rapporte le plus aujourd'hui ?",
            "Que dois-je vérifier avant la fermeture ce soir ?"
        ],
        [NomsDesRoles.Caissiere] =
        [
            "Quels départs ont encore des places ?",
            "Combien dois-je avoir en espèces dans ma caisse ?",
            "Comment rembourser un billet ?",
            "Comment clôturer ma caisse ?"
        ],
        [NomsDesRoles.Receptionniste] =
        [
            "Quel est le prochain départ pour Douala ?",
            "Quels bus sont en route en ce moment ?",
            "Comment enregistrer une réclamation ?",
            "Où le client peut-il récupérer un objet perdu ?"
        ],
        [NomsDesRoles.Comptable] =
        [
            "Quel est le résultat de la journée ?",
            "Y a-t-il des écarts de caisse à vérifier ?",
            "Quelles dépenses sont les plus élevées ?",
            "Comment envoyer le rapport du mois par e-mail ?"
        ],
        [NomsDesRoles.Hotesse] =
        [
            "Combien de passagers et de repas VIP sur ma mission ?",
            "Que dois-je contrôler avant le départ ?",
            "Que faire si un passager fait un malaise ?",
            "Comment faire embarquer les passagers ?"
        ],
        [NomsDesRoles.Chauffeur] =
        [
            "Quelle est ma mission aujourd'hui ?",
            "Combien de temps de repos après mon trajet ?",
            "Que faire en cas de panne sur la route ?",
            "Comment marche l'alerte des radars ?"
        ],
        [NomsDesRoles.Reparateur] =
        [
            "Quels bus sont en danger d'après Bus Health ?",
            "Quelles interventions sont en cours ?",
            "Quels papiers de bus expirent bientôt ?",
            "Comment faire valider une réparation ?"
        ]
    };

    public static List<string> PourLeRole(string role) => questionsParRole.TryGetValue(role, out List<string>? questions) ? questions : [];
}
