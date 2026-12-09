using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.Terrain;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;

namespace MboaTrip.Postes.Ecrans.Terrain;

public class PageDuControleAvantDepart : PageDeLEspace
{
    private readonly MissionDuJour mission;
    private readonly List<(string Point, CheckBox CaseConforme)> casesDesPoints = [];
    private readonly TextBox champCoutDuLavage;
    private readonly TextBox champRemarque;
    private readonly TextBlock messageDEtat;

    public PageDuControleAvantDepart(MissionDuJour mission, ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base($"Contrôle du bus {mission.NumeroInterneDuBus}", theme, navigateur)
    {
        this.mission = mission;
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        champCoutDuLavage = FabriqueDeControles.ChampDeSaisie(theme);
        champCoutDuLavage.Text = "0";
        champRemarque = FabriqueDeControles.ChampDeSaisie(theme);

        var formulaire = new StackPanel();
        formulaire.Children.Add(FabriqueDeControles.Texte($"{mission.Trajet} · départ à {FormatsDAffichage.Heure(mission.Debut)}", 20, theme.Texte, enGras: true));
        TextBlock aide = FabriqueDeControles.Texte(
            "Décochez chaque point qui ne va pas. Un point non conforme crée un signalement pour le réparateur et une alerte pour l'administrateur.",
            14, theme.TexteDiscret);
        aide.TextWrapping = TextWrapping.Wrap;
        aide.Margin = new Thickness(0, 6, 0, 14);
        formulaire.Children.Add(aide);

        foreach (string point in PointsDuControleAvantDepart.TousLesPoints)
        {
            var caseConforme = new CheckBox
            {
                Content = FabriqueDeControles.Texte(point, 16, theme.Texte),
                IsChecked = true,
                Margin = new Thickness(0, 0, 0, 10)
            };
            casesDesPoints.Add((point, caseConforme));
            formulaire.Children.Add(caseConforme);
        }

        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Coût du lavage payé aujourd'hui (FCFA, 0 si gratuit)", champCoutDuLavage, theme));
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Remarque (obligatoire si un point ne va pas)", champRemarque, theme));
        Button boutonEnregistrer = FabriqueDeControles.Bouton("Enregistrer le contrôle", theme, estPrincipal: true);
        boutonEnregistrer.Margin = new Thickness(0, 12, 0, 0);
        boutonEnregistrer.HorizontalAlignment = HorizontalAlignment.Left;
        boutonEnregistrer.Click += async (expediteur, evenement) => await EnregistrerAsync();
        formulaire.Children.Add(boutonEnregistrer);
        formulaire.Children.Add(messageDEtat);

        Border carte = FabriqueDeControles.Carte(formulaire, theme, 24);
        carte.MaxWidth = 720;
        carte.HorizontalAlignment = HorizontalAlignment.Left;
        Content = carte;
    }

    private async Task EnregistrerAsync()
    {
        if (!FormatsDAffichage.LireUnMontant(champCoutDuLavage.Text, out decimal coutDuLavage))
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, "Le coût du lavage doit être un montant.", "", Theme);
            return;
        }
        var demande = new DemandeDeControleAvantDepart(mission.MissionId,
            casesDesPoints.Select(ligne => new ResultatDUnPoint(ligne.Point, ligne.CaseConforme.IsChecked == true)).ToList(),
            coutDuLavage, champRemarque.Text);
        string? erreur = await ClientDuTerrain.EnregistrerUnControleAsync(demande);
        if (erreur is null)
        {
            await Navigateur.RevenirALaPagePrecedenteAsync();
            return;
        }
        FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, "", Theme);
    }
}
