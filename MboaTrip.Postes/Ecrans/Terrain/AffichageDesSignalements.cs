using System.Windows;
using MboaTrip.Commun.Terrain;
using MboaTrip.Postes.Apparence;

namespace MboaTrip.Postes.Ecrans.Terrain;

public static class AffichageDesSignalements
{
    public static UIElement CreerLeTableau(IEnumerable<SignalementAffiche> signalements, ThemeDeLApplication theme, Action<SignalementAffiche>? quandOnClique)
        => FabriqueDeControles.Tableau(theme,
            ["Date", "Problème", "Bus · trajet", "Signalé par", "Statut"],
            [1, 1.5, 1.4, 1.3, 1],
            signalements.Select(signalement => new LigneDuTableau(
                [FormatsDAffichage.DateEtHeure(signalement.DateEtHeure),
                 (signalement.EstUneUrgence ? "🚨 " : "") + signalement.TypeDeSignalement,
                 $"{signalement.NumeroInterneDuBus} {signalement.Trajet}".Trim(),
                 signalement.SignaleParNom, signalement.Statut],
                signalement.Statut == StatutsDuSignalement.Resolu ? theme.Succes : signalement.EstUneUrgence ? theme.Danger : theme.Attention,
                quandOnClique is null ? null : () => quandOnClique(signalement))));
}
