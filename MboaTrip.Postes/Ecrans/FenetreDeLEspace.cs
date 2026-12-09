using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MboaTrip.Commun.Roles;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Session;

namespace MboaTrip.Postes.Ecrans;

public class FenetreDeLEspace : Window
{
    private const string LibelleRetourALaPagePrecedente = "←  Retour";
    private const string LibelleRetourAuChoixDeLEspace = "←  Retour aux espaces";

    private readonly ThemeDeLApplication theme;
    private readonly NavigateurDeLEspace navigateur;
    private readonly TextBlock titreDeLaPage;
    private readonly Button boutonRetour;
    private readonly List<Button> boutonsDuMenu = [];
    private readonly List<EntreeDuMenu> entreesDuMenu = [];
    private readonly TextBox champDeRecherche = new() { Height = 38, FontSize = 14, Padding = new Thickness(8, 6, 8, 6) };
    private readonly TextBlock aucunePageTrouvee = new() { Text = "Aucune page ne correspond.", FontSize = 13, Margin = new Thickness(26, 4, 16, 8), Visibility = Visibility.Collapsed };

    public bool LEmployeSEstDeconnecte { get; private set; }

    public FenetreDeLEspace(EspaceDeTravail espace)
    {
        theme = ThemeDeLApplication.PourLeRole(espace.RoleConcerne);
        Title = $"MboaTrip · Espace {espace.Titre}";
        Width = Math.Min(1280, SystemParameters.WorkArea.Width - 20);
        Height = Math.Min(820, SystemParameters.WorkArea.Height - 20);
        MinWidth = Math.Min(1000, SystemParameters.WorkArea.Width - 20);
        MinHeight = Math.Min(600, SystemParameters.WorkArea.Height - 20);
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = theme.Fond;

        var zoneDAffichage = new ContentControl();
        navigateur = new NavigateurDeLEspace(zoneDAffichage);
        titreDeLaPage = FabriqueDeControles.Texte("", 26, theme.Texte, enGras: true);
        boutonRetour = FabriqueDeControles.Bouton(LibelleRetourAuChoixDeLEspace, theme, estPrincipal: false);
        boutonRetour.Height = 40;
        boutonRetour.Click += async (expediteur, evenement) => await RevenirEnArriereAsync();

        var page = new DockPanel();
        UIElement menu = CreerLeMenu(espace);
        DockPanel.SetDock(menu, Dock.Left);
        page.Children.Add(menu);

        var partieDroite = new DockPanel { Margin = new Thickness(36, 24, 36, 0) };
        UIElement barreDuHaut = CreerLaBarreDuHaut();
        DockPanel.SetDock(barreDuHaut, Dock.Top);
        partieDroite.Children.Add(barreDuHaut);
        partieDroite.Children.Add(new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = zoneDAffichage,
            Padding = new Thickness(0, 0, 0, 32)
        });
        page.Children.Add(partieDroite);
        Content = page;

        navigateur.QuandLaPageChange += MettreAJourLaBarreDuHaut;
        PreviewKeyDown += async (expediteur, evenement) =>
        {
            if (evenement.Key == Key.Left && Keyboard.Modifiers == ModifierKeys.Alt)
            {
                evenement.Handled = true;
                await RevenirEnArriereAsync();
            }
            else if (evenement.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
            {
                evenement.Handled = true;
                champDeRecherche.Focus();
                champDeRecherche.SelectAll();
            }
        };
        PreviewMouseUp += async (expediteur, evenement) =>
        {
            if (evenement.ChangedButton == MouseButton.XButton1)
                await RevenirEnArriereAsync();
        };

        IReadOnlyList<EntreeDuMenu> entrees = MenuDeLEspace.EntreesPourLEspace(espace);
        EntreeDuMenu premierePage = espace.RoleConcerne == NomsDesRoles.Caissiere
            ? entrees.FirstOrDefault(entree => entree.Libelle == MenuDeLEspace.LibelleGuichet) ?? entrees[0]
            : entrees[0];
        Loaded += async (expediteur, evenement) => await OuvrirDepuisLeMenuAsync(premierePage);
    }

    private UIElement CreerLeMenu(EspaceDeTravail espace)
    {
        var menu = new DockPanel { Width = 250, Background = theme.FondDuMenu };

        var hautDuMenu = new StackPanel();
        StackPanel logo = FabriqueDeControles.Logo(theme, 20);
        logo.Margin = new Thickness(24, 28, 24, 6);
        hautDuMenu.Children.Add(logo);
        TextBlock nomDeLEspace = FabriqueDeControles.Texte($"Espace {espace.Titre}", 13, theme.TexteDiscret);
        nomDeLEspace.Margin = new Thickness(26, 0, 24, 10);
        hautDuMenu.Children.Add(nomDeLEspace);
        Button boutonChangerDEspace = FabriqueDeControles.Bouton("⇦  Changer d'espace", theme, estPrincipal: false);
        boutonChangerDEspace.Margin = new Thickness(16, 0, 16, 16);
        boutonChangerDEspace.Click += (expediteur, evenement) => Close();
        hautDuMenu.Children.Add(boutonChangerDEspace);

        TextBlock etiquetteDeLaRecherche = FabriqueDeControles.Texte("🔍 Rechercher une page (Ctrl+F)", 12, theme.TexteDiscret);
        etiquetteDeLaRecherche.Margin = new Thickness(18, 0, 16, 4);
        hautDuMenu.Children.Add(etiquetteDeLaRecherche);
        champDeRecherche.Margin = new Thickness(16, 0, 16, 12);
        champDeRecherche.TextChanged += (expediteur, evenement) => FiltrerLeMenu();
        champDeRecherche.KeyDown += async (expediteur, evenement) => await QuandUneToucheEstAppuyeeDansLaRechercheAsync(evenement);
        hautDuMenu.Children.Add(champDeRecherche);
        aucunePageTrouvee.Foreground = theme.TexteDiscret;
        hautDuMenu.Children.Add(aucunePageTrouvee);

        foreach (EntreeDuMenu entree in MenuDeLEspace.EntreesPourLEspace(espace))
        {
            entreesDuMenu.Add(entree);
            Button boutonDuMenu = FabriqueDeControles.Bouton(entree.Libelle, theme, estPrincipal: false);
            boutonDuMenu.HorizontalContentAlignment = HorizontalAlignment.Left;
            boutonDuMenu.BorderThickness = new Thickness(0);
            boutonDuMenu.Margin = new Thickness(12, 0, 12, 4);
            boutonDuMenu.Click += async (expediteur, evenement) => await OuvrirDepuisLeMenuAsync(entree);
            boutonsDuMenu.Add(boutonDuMenu);
            hautDuMenu.Children.Add(boutonDuMenu);
        }

        var basDuMenu = new StackPanel { Margin = new Thickness(16, 0, 16, 20) };
        Button boutonChangerLeMotDePasse = FabriqueDeControles.Bouton("Changer mon mot de passe", theme, estPrincipal: false);
        boutonChangerLeMotDePasse.Margin = new Thickness(0, 0, 0, 8);
        boutonChangerLeMotDePasse.Click += (expediteur, evenement) => new FenetreDeChangementDuMotDePasse(estObligatoire: false) { Owner = this }.ShowDialog();
        basDuMenu.Children.Add(boutonChangerLeMotDePasse);
        Button boutonSeDeconnecter = FabriqueDeControles.Bouton("Se déconnecter", theme, estPrincipal: true);
        boutonSeDeconnecter.Click += (expediteur, evenement) =>
        {
            LEmployeSEstDeconnecte = true;
            Close();
        };
        basDuMenu.Children.Add(boutonSeDeconnecter);
        basDuMenu.Children.Add(FabriqueDeControles.BandeDuDrapeau(60, 4));

        DockPanel.SetDock(basDuMenu, Dock.Bottom);
        menu.Children.Add(basDuMenu);
        menu.Children.Add(new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = hautDuMenu
        });
        return menu;
    }

    private void FiltrerLeMenu()
    {
        string recherche = champDeRecherche.Text;
        int nombreDePagesVisibles = 0;
        foreach (Button bouton in boutonsDuMenu)
        {
            bool estVisible = RechercheDansLeMenu.LeLibelleCorrespond((string)bouton.Content, recherche);
            bouton.Visibility = estVisible ? Visibility.Visible : Visibility.Collapsed;
            if (estVisible)
                nombreDePagesVisibles++;
        }
        aucunePageTrouvee.Visibility = nombreDePagesVisibles == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private async Task QuandUneToucheEstAppuyeeDansLaRechercheAsync(KeyEventArgs evenement)
    {
        if (evenement.Key == Key.Escape)
        {
            champDeRecherche.Text = "";
            evenement.Handled = true;
            return;
        }
        if (evenement.Key != Key.Enter)
            return;

        evenement.Handled = true;
        int positionDuPremierBoutonVisible = boutonsDuMenu.FindIndex(bouton => bouton.Visibility == Visibility.Visible);
        if (positionDuPremierBoutonVisible < 0)
            return;
        champDeRecherche.Text = "";
        await OuvrirDepuisLeMenuAsync(entreesDuMenu[positionDuPremierBoutonVisible]);
    }

    private UIElement CreerLaBarreDuHaut()
    {
        var barre = new DockPanel { Margin = new Thickness(0, 0, 0, 22) };
        boutonRetour.Margin = new Thickness(0, 0, 20, 0);
        DockPanel.SetDock(boutonRetour, Dock.Left);
        barre.Children.Add(boutonRetour);

        var employe = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        TextBlock nom = FabriqueDeControles.Texte(SessionDuPoste.NomComplet, 14, theme.Texte, enGras: true);
        nom.TextAlignment = TextAlignment.Right;
        TextBlock role = FabriqueDeControles.Texte(SessionDuPoste.Role, 12, theme.TexteDiscret);
        role.TextAlignment = TextAlignment.Right;
        employe.Children.Add(nom);
        employe.Children.Add(role);
        DockPanel.SetDock(employe, Dock.Right);
        barre.Children.Add(employe);

        var voyantDuServeur = new VoyantDuServeur(theme) { Margin = new Thickness(0, 0, 18, 0) };
        DockPanel.SetDock(voyantDuServeur, Dock.Right);
        barre.Children.Add(voyantDuServeur);

        titreDeLaPage.VerticalAlignment = VerticalAlignment.Center;
        barre.Children.Add(titreDeLaPage);
        return barre;
    }

    private async Task OuvrirDepuisLeMenuAsync(EntreeDuMenu entree)
    {
        if (navigateur.PageActuelle?.Titre == entree.Libelle)
            return;
        await navigateur.OuvrirLaPageAsync(entree.CreerLaPage(theme, navigateur));
    }

    private async Task RevenirEnArriereAsync()
    {
        bool estRevenu = await navigateur.RevenirALaPagePrecedenteAsync();
        if (!estRevenu)
            Close();
    }

    private void MettreAJourLaBarreDuHaut()
    {
        string titreActuel = navigateur.PageActuelle?.Titre ?? "";
        titreDeLaPage.Text = titreActuel;
        boutonRetour.Content = navigateur.PeutRevenirALaPagePrecedente ? LibelleRetourALaPagePrecedente : LibelleRetourAuChoixDeLEspace;
        MettreEnValeurLeBoutonDuMenu(titreActuel);
    }

    private void MettreEnValeurLeBoutonDuMenu(string libelle)
    {
        bool laPageFaitPartieDuMenu = boutonsDuMenu.Any(bouton => (string)bouton.Content == libelle);
        if (!laPageFaitPartieDuMenu)
            return;

        foreach (Button bouton in boutonsDuMenu)
        {
            bool estActif = (string)bouton.Content == libelle;
            bouton.Background = estActif ? theme.Accent : System.Windows.Media.Brushes.Transparent;
            bouton.Foreground = estActif ? theme.TexteSurAccent : theme.Texte;
        }
    }
}
