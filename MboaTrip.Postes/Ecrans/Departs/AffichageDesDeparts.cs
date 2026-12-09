using System.Windows.Controls;
using System.Windows.Media;
using MboaTrip.Commun.Departs;
using MboaTrip.Postes.Apparence;

namespace MboaTrip.Postes.Ecrans.Departs;

public static class AffichageDesDeparts
{
    public static Border TableauDesDeparts(ThemeDeLApplication theme, IEnumerable<DepartAffiche> departs, Action<DepartAffiche> quandOnClique)
        => FabriqueDeControles.Tableau(
            theme,
            ["Heure", "N° du départ", "Trajet", "Bus", "Chauffeur", "Places libres", "Tarifs", "État"],
            [0.7, 1.4, 1.5, 0.9, 1.3, 1, 1.3, 1.1],
            departs.Select(depart => new LigneDuTableau(
                [
                    FormatsDAffichage.Heure(depart.HeureDeDepart),
                    depart.NumeroDuDepart,
                    depart.Trajet,
                    $"{depart.NumeroInterneDuBus}",
                    depart.NomDuChauffeur,
                    $"{depart.PlacesLibres} / {depart.PlacesTotales}",
                    $"{FormatsDAffichage.Montant(depart.TarifNormal)}",
                    TexteDeLEtat(depart)
                ],
                CouleurDeLEtat(theme, depart.Etat),
                () => quandOnClique(depart))));

    public static string TexteDeLEtat(DepartAffiche depart)
        => depart.Etat == EtatsDuDepart.Programme && !depart.LesReservationsSontOuvertes
            ? "Programmé · guichet fermé"
            : depart.Etat;

    public static Brush CouleurDeLEtat(ThemeDeLApplication theme, string etat) => etat switch
    {
        EtatsDuDepart.Embarquement => theme.Attention,
        EtatsDuDepart.EnRoute => theme.Accent,
        EtatsDuDepart.Arrive => theme.Succes,
        EtatsDuDepart.Annule => theme.Danger,
        _ => theme.Texte
    };
}
