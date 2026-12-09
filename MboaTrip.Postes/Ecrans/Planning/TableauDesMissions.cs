using System.Windows.Controls;
using System.Windows.Media;
using MboaTrip.Commun.Planning;
using MboaTrip.Postes.Apparence;

namespace MboaTrip.Postes.Ecrans.Planning;

public static class TableauDesMissions
{
    public static Border Creer(ThemeDeLApplication theme, IEnumerable<MissionAffichee> missions, Action<MissionAffichee>? quandOnCliqueSurUneMission)
        => FabriqueDeControles.Tableau(
            theme,
            ["Départ", "Retour prévu", "Trajet", "Bus", "Chauffeur", "Hôtesse", "Statut"],
            [1.2, 1.2, 1.6, 0.8, 1.4, 1.4, 1],
            missions.Select(mission => new LigneDuTableau(
                [
                    FormatsDAffichage.DateEtHeure(mission.Debut),
                    FormatsDAffichage.DateEtHeure(mission.FinPrevue),
                    mission.Trajet,
                    mission.NumeroInterneDuBus,
                    mission.NomDuChauffeur,
                    string.IsNullOrEmpty(mission.NomDeLHotesse) ? "—" : mission.NomDeLHotesse,
                    mission.Note is int note ? $"{mission.Statut} · {note}/5" : mission.Statut
                ],
                CouleurDuStatut(theme, mission.Statut),
                quandOnCliqueSurUneMission is null ? null : () => quandOnCliqueSurUneMission(mission))));

    public static Brush CouleurDuStatut(ThemeDeLApplication theme, string statut) => statut switch
    {
        StatutsDeMission.Terminee => theme.Succes,
        StatutsDeMission.Annulee => theme.Danger,
        _ => theme.Attention
    };
}
