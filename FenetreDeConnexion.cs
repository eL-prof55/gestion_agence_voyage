using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MboaTrip.Commun.Connexion;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Configuration;
using MboaTrip.Postes.Serveur;
using MboaTrip.Postes.Session;

namespace MboaTrip.Postes.Ecrans;

public class FenetreDeConnexion : Window
{
    private readonly ThemeDeLApplication theme = ThemeDeLApplication.VertForet;
    private readonly TextBox champIdentifiant;
    private readonly PasswordBox champMotDePasse;
    private readonly TextBox champCodeADeuxFacteurs;
    private readonly StackPanel blocDuCode;
    private readonly TextBlock texteDErreur;
    private readonly TextBlock texteEtatDuServeur;
    private readonly Button boutonSeConnecter;
    private readonly System.Windows.Threading.DispatcherTimer minuterieDeRechercheDuServeur = new() { Interval = TimeSpan.FromSeconds(3) };

    public bool DoitChangerSonMotDePasse { get; private set; }

    public FenetreDeConnexion()
    {
        Title = "MboaTrip · Connexion";
        Width = 1200;
        Height = 760;
        MinWidth = 900;
        MinHeight = 620;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = theme.Fond;

        champIdentifiant = FabriqueDeControles.ChampDeSaisie(theme);
        champMotDePasse = FabriqueDeControles.ChampDeMotDePasse(theme);
        champCodeADeuxFacteurs = FabriqueDeControles.ChampDeSaisie(theme);
        blocDuCode = FabriqueDeControles.ChampAvecEtiquette("Code à 6 chiffres (application d'authentification)", champCodeADeuxFacteurs, theme);
        blocDuCode.Visibility = Visibility.Collapsed;
        texteDErreur = FabriqueDeControles.Texte("", 14, theme.Danger);
        texteEtatDuServeur = FabriqueDeControles.Texte("Recherche du serveur de l'agence…", 13, theme.TexteDiscret);
        boutonSeConnecter = FabriqueDeControles.Bouton("Se connecter", theme, estPrincipal: true);
        boutonSeConnecter.IsDefault = true;
        boutonSeConnecter.Click += async (expediteur, evenement) => await SeConnecterAsync();

        var grillePrincipale = new Grid();
        grillePrincipale.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.4, GridUnitType.Star) });
        grillePrincipale.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(520) });
        grillePrincipale.Children.Add(CreerLaPartieAvecLaPhoto());
        UIElement formulaire = CreerLeFormulaire();
        Grid.SetColumn(formulaire, 1);
        grillePrincipale.Children.Add(formulaire);
        Content = grillePrincipale;

        minuterieDeRechercheDuServeur.Tick += async (expediteur, evenement) => await VerifierLeServeurAsync();
        Loaded += async (expediteur, evenement) =>
        {
            champIdentifiant.Focus();
            await VerifierLeServeurAsync();
        };
        Closed += (expediteur, evenement) => minuterieDeRechercheDuServeur.Stop();
    }

    private UIElement CreerLaPartieAvecLaPhoto()
    {
        var partie = new Grid();
        string cheminDeLaPhoto = Path.Combine(AppContext.BaseDirectory, "Images", "bus-route-nationale.jpg");
        if (File.Exists(cheminDeLaPhoto))
        {
            partie.Background = new ImageBrush(new BitmapImage(new Uri(cheminDeLaPhoto)))
            {
                Stretch = Stretch.UniformToFill,
                AlignmentY = AlignmentY.Center
            };
        }
        else
        {
            partie.Background = theme.FondDuMenu;
        }

        StackPanel logo = FabriqueDeControles.Logo(theme, 28);
        logo.Margin = new Thickness(40);
        logo.VerticalAlignment = VerticalAlignment.Top;
        partie.Children.Add(logo);

        var bandeauDuBas = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Background = ThemeDeLApplication.Couleur("#C80A1A14") };
        var contenuDuBandeau = new StackPanel { Margin = new Thickness(40, 30, 40, 36) };
        contenuDuBandeau.Children.Add(FabriqueDeControles.Texte("TOURISTIQUE EXPRESS · LOGICIEL DE GESTION D'AGENCE", 13, theme.Accent, enGras: true));
        TextBlock accroche = FabriqueDeControles.Texte("Chaque départ, du guichet jusqu'à la route nationale.", 36, theme.Texte, enGras: true);
        accroche.Margin = new Thickness(0, 8, 0, 8);
        contenuDuBandeau.Children.Add(accroche);
        contenuDuBandeau.Children.Add(FabriqueDeControles.Texte("Billets, réservations, caisses, flotte, chauffeurs et suivi GPS des bus, sur le réseau de l'agence.", 16, theme.TexteDiscret));
        bandeauDuBas.Children.Add(contenuDuBandeau);
        partie.Children.Add(bandeauDuBas);
        return partie;
    }

    private UIElement CreerLeFormulaire()
    {
        var formulaire = new DockPanel { Background = theme.FondDuMenu, LastChildFill = true };

        var piedDePage = new StackPanel { Margin = new Thickness(56, 0, 56, 36) };
        var lienDemandeDeCompte = FabriqueDeControles.Texte("Nouveau chauffeur ? Demander un compte (validé par l'administrateur)", 14, theme.Accent);
        lienDemandeDeCompte.Cursor = Cursors.Hand;
        lienDemandeDeCompte.TextDecorations = TextDecorations.Underline;
        lienDemandeDeCompte.MouseLeftButtonUp += (expediteur, evenement) => new FenetreDeDemandeDeCompte { Owner = this }.ShowDialog();
        piedDePage.Children.Add(lienDemandeDeCompte);
        var ligneDuPoste = new DockPanel { Margin = new Thickness(0, 14, 0, 0) };
        Grid bandeDuDrapeau = FabriqueDeControles.BandeDuDrapeau(60, 8);
        DockPanel.SetDock(bandeDuDrapeau, Dock.Right);
        ligneDuPoste.Children.Add(bandeDuDrapeau);
        ligneDuPoste.Children.Add(FabriqueDeControles.Texte($"Poste {ParametresDuPoste.Actuels.NomDuPoste}", 12, theme.TexteDiscret));
        piedDePage.Children.Add(ligneDuPoste);
        DockPanel.SetDock(piedDePage, Dock.Bottom);
        formulaire.Children.Add(piedDePage);

        texteEtatDuServeur.Margin = new Thickness(56, 36, 56, 0);
        texteEtatDuServeur.HorizontalAlignment = HorizontalAlignment.Right;
        DockPanel.SetDock(texteEtatDuServeur, Dock.Top);
        formulaire.Children.Add(texteEtatDuServeur);

        var champs = new StackPanel { Margin = new Thickness(56, 0, 56, 0), VerticalAlignment = VerticalAlignment.Center };
        champs.Children.Add(FabriqueDeControles.Texte("Connexion au poste", 30, theme.Texte, enGras: true));
        TextBlock sousTitre = FabriqueDeControles.Texte("Réservé au personnel de l'agence.", 15, theme.TexteDiscret);
        sousTitre.Margin = new Thickness(0, 4, 0, 24);
        champs.Children.Add(sousTitre);
        champs.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Identifiant (téléphone)", champIdentifiant, theme));
        champs.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Mot de passe", champMotDePasse, theme));
        champs.Children.Add(blocDuCode);
        texteDErreur.Margin = new Thickness(0, 0, 0, 12);
        champs.Children.Add(texteDErreur);
        champs.Children.Add(boutonSeConnecter);
        TextBlock aide = FabriqueDeControles.Texte("Mot de passe oublié : contactez l'administrateur. Après 5 essais ratés, le compte est bloqué 15 minutes.", 13, theme.TexteDiscret);
        aide.Margin = new Thickness(0, 14, 0, 0);
        champs.Children.Add(aide);
        formulaire.Children.Add(champs);
        return formulaire;
    }

    private async Task VerifierLeServeurAsync()
    {
        bool serveurJoignable = await ClientDuServeur.LeServeurRepondAsync();
        texteEtatDuServeur.Text = serveurJoignable ? "● Serveur de l'agence connecté" : "● Serveur injoignable : nouvel essai toutes les 3 secondes…";
        texteEtatDuServeur.Foreground = serveurJoignable ? theme.Succes : theme.Danger;
        if (serveurJoignable)
            minuterieDeRechercheDuServeur.Stop();
        else
            minuterieDeRechercheDuServeur.Start();
    }

    private async Task SeConnecterAsync()
    {
        texteDErreur.Text = "";
        if (champIdentifiant.Text.Trim().Length == 0 || champMotDePasse.Password.Length == 0)
        {
            texteDErreur.Text = "Saisissez votre identifiant et votre mot de passe.";
            return;
        }

        boutonSeConnecter.IsEnabled = false;
        boutonSeConnecter.Content = "Connexion…";
        ReponseDeConnexion reponse = await ClientDuServeur.SeConnecterAsync(champIdentifiant.Text, champMotDePasse.Password, champCodeADeuxFacteurs.Text);
        boutonSeConnecter.IsEnabled = true;
        boutonSeConnecter.Content = "Se connecter";

        if (reponse.CodeDeDoubleAuthentificationDemande)
        {
            blocDuCode.Visibility = Visibility.Visible;
            champCodeADeuxFacteurs.Text = "";
            champCodeADeuxFacteurs.Focus();
            texteDErreur.Text = reponse.MessageDErreur;
            return;
        }

        champMotDePasse.Clear();
        champCodeADeuxFacteurs.Text = "";
        blocDuCode.Visibility = Visibility.Collapsed;
        if (!reponse.ConnexionReussie)
        {
            texteDErreur.Text = reponse.MessageDErreur;
            return;
        }

        SessionDuPoste.Ouvrir(reponse);
        DoitChangerSonMotDePasse = reponse.DoitChangerSonMotDePasse;
        DialogResult = true;
    }
}
