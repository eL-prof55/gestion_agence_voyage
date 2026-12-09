using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using MboaTrip.Commun.Departs;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;

namespace MboaTrip.Postes.Ecrans.Information;

public class PageDuTableauDInformation : PageDeLEspace
{
    private const int SecondesEntreDeuxActualisations = 30;

    private readonly DispatcherTimer minuterieDActualisation = new() { Interval = TimeSpan.FromSeconds(SecondesEntreDeuxActualisations) };
    private readonly TextBlock texteDeLHeure;
    private readonly StackPanel zoneDesDeparts = new();
    private readonly StackPanel zoneDesArrivees = new();
    private readonly TextBlock messageDEtat;

    public PageDuTableauDInformation(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base(MenuDeLEspace.LibelleTableauDInformation, theme, navigateur)
    {
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        texteDeLHeure = FabriqueDeControles.Texte("", 16, theme.TexteDiscret);
        minuterieDActualisation.Tick += async (expediteur, evenement) => await ChargerAsync();
        Loaded += (expediteur, evenement) => minuterieDActualisation.Start();
        Unloaded += (expediteur, evenement) => minuterieDActualisation.Stop();

        var grille = new Grid();
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.3, GridUnitType.Star) });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grille.Children.Add(CreerUnPanneau("DÉPARTS", zoneDesDeparts));
        UIElement panneauDesArrivees = CreerUnPanneau("ARRIVÉES", zoneDesArrivees);
        Grid.SetColumn(panneauDesArrivees, 2);
        grille.Children.Add(panneauDesArrivees);

        var contenu = new StackPanel();
        contenu.Children.Add(texteDeLHeure);
        contenu.Children.Add(messageDEtat);
        contenu.Children.Add(grille);
        Content = contenu;
    }

    public override async Task ChargerAsync()
    {
        texteDeLHeure.Text = $"{FormatsDAffichage.JourComplet(DateTime.Now)} · mis à jour à {DateTime.Now:HH:mm:ss} · actualisation toutes les {SecondesEntreDeuxActualisations} s";
        ReponseDuServeur<List<DepartAffiche>> reponse = await ClientDesDeparts.ListerLesDepartsDuJourAsync(DateTime.Today);
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }
        messageDEtat.Text = "";

        List<DepartAffiche> departsDuJour = reponse.Resultat!;
        zoneDesDeparts.Children.Clear();
        foreach (DepartAffiche depart in departsDuJour
                     .Where(depart => depart.Etat is EtatsDuDepart.Programme or EtatsDuDepart.Embarquement or EtatsDuDepart.Annule)
                     .OrderBy(depart => depart.HeureDeDepart))
            zoneDesDeparts.Children.Add(CreerUneLigne(FormatsDAffichage.Heure(depart.HeureDeDepart), depart.VilleDArrivee,
                $"Bus {depart.NumeroInterneDuBus} · {depart.PlacesLibres} place(s) libre(s)", depart.Etat, CouleurDeLEtat(depart.Etat)));

        zoneDesArrivees.Children.Clear();
        foreach (DepartAffiche depart in departsDuJour
                     .Where(depart => depart.Etat is EtatsDuDepart.EnRoute or EtatsDuDepart.Arrive)
                     .OrderBy(depart => depart.HeureDArriveePrevue))
        {
            bool estEnRetard = depart.Etat == EtatsDuDepart.EnRoute && depart.HeureDArriveePrevue < DateTime.Now;
            zoneDesArrivees.Children.Add(CreerUneLigne(FormatsDAffichage.Heure(depart.HeureDArriveePrevue), $"{depart.VilleDeDepart} → {depart.VilleDArrivee}",
                $"Bus {depart.NumeroInterneDuBus}", estEnRetard ? "En retard" : depart.Etat, estEnRetard ? Theme.Danger : CouleurDeLEtat(depart.Etat)));
        }

        if (zoneDesDeparts.Children.Count == 0)
            zoneDesDeparts.Children.Add(FabriqueDeControles.Texte("Plus aucun départ aujourd'hui.", 16, Theme.TexteDiscret));
        if (zoneDesArrivees.Children.Count == 0)
            zoneDesArrivees.Children.Add(FabriqueDeControles.Texte("Aucun bus en route.", 16, Theme.TexteDiscret));
    }

    private Brush CouleurDeLEtat(string etat)
        => etat switch
        {
            EtatsDuDepart.Embarquement => Theme.Accent,
            EtatsDuDepart.Annule => Theme.Danger,
            EtatsDuDepart.Arrive => Theme.Succes,
            EtatsDuDepart.EnRoute => Theme.Attention,
            _ => Theme.Texte
        };

    private UIElement CreerUnPanneau(string titre, StackPanel zone)
    {
        var panneau = new StackPanel();
        TextBlock texteDuTitre = FabriqueDeControles.Texte(titre, 26, Theme.Accent, enGras: true);
        texteDuTitre.Margin = new Thickness(0, 0, 0, 12);
        panneau.Children.Add(texteDuTitre);
        panneau.Children.Add(zone);
        return FabriqueDeControles.Carte(panneau, Theme, 22);
    }

    private UIElement CreerUneLigne(string heure, string destination, string detail, string etat, Brush couleurDeLEtat)
    {
        var ligne = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };
        TextBlock texteDeLHeureDeLaLigne = FabriqueDeControles.Texte(heure, 28, Theme.Texte, enGras: true);
        texteDeLHeureDeLaLigne.Width = 100;
        DockPanel.SetDock(texteDeLHeureDeLaLigne, Dock.Left);
        ligne.Children.Add(texteDeLHeureDeLaLigne);
        Border badge = FabriqueDeControles.Badge(etat.ToUpperInvariant(), couleurDeLEtat, Theme.Fond);
        DockPanel.SetDock(badge, Dock.Right);
        ligne.Children.Add(badge);
        var milieu = new StackPanel();
        milieu.Children.Add(FabriqueDeControles.Texte(destination, 22, Theme.Texte, enGras: true));
        milieu.Children.Add(FabriqueDeControles.Texte(detail, 14, Theme.TexteDiscret));
        ligne.Children.Add(milieu);
        return ligne;
    }
}
