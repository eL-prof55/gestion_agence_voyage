namespace MboaTrip.Commun.Reparations;

public static class StatutsDIntervention
{
    public const string Diagnostic = "Diagnostic en cours";
    public const string EnAttenteDePieces = "En attente de pièces";
    public const string EnCours = "Réparation en cours";
    public const string AValider = "Terminée · à valider";
    public const string Validee = "Validée";

    public static readonly IReadOnlyList<string> StatutsChoisisParLeReparateur = [Diagnostic, EnAttenteDePieces, EnCours, AValider];

    public static readonly IReadOnlyList<string> StatutsActifs = [Diagnostic, EnAttenteDePieces, EnCours, AValider];

    public static bool LeReparateurPeutChoisir(string statut) => StatutsChoisisParLeReparateur.Contains(statut);
}
