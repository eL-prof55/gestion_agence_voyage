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
    private const double LargeurDuDecor = 1672;
    private const double HauteurDuDecor = 891;
    private const string NomDuDecorDeConnexion = "connexion-fond.jpg";
    private const string NomDuFichierDeLIdentifiantMemorise = "identifiant-memorise.txt";

    private static readonly Brush VertVif = ThemeDeLApplication.Couleur("#7ED957");
    private static readonly Brush RougeErreur = ThemeDeLApplication.Couleur("#FF6B6B");
    private static readonly Brush Blanc = ThemeDeLApplication.Couleur("#FFFFFF");
    private static readonly Brush GrisIndicatif = ThemeDeLApplication.Couleur("#C9D3CB");
    private static readonly Brush FondDesChamps = ThemeDeLApplication.Couleur("#050F08");
    private static readonly Brush FondDesMessages = ThemeDeLApplication.Couleur("#B3041209");
    private static readonly Brush SurvolDuBouton = ThemeDeLApplication.Couleur("#26FFFFFF");

    private readonly TextBox champIdentifiant = CreerUnChampDeTexte();
    private readonly PasswordBox champMotDePasse = new();
    private readonly TextBox champMotDePasseVisible = CreerUnChampDeTexte();
    private readonly TextBlock indicationDeLIdentifiant = CreerUneIndication("Entrez votre numéro");
    private readonly TextBlock indicationDuMotDePasse = CreerUneIndication("Entrez votre mot de passe");
    private readonly Border oeilOuvert;
    private readonly CheckBox caseSeSouvenirDeMoi;
    private readonly TextBlock texteDuMessage;
    private readonly Button boutonSeConnecter;
    private readonly Border survolDuBouton;
    private readonly System.Windows.Threading.DispatcherTimer minuterieDeRechercheDuServeur = new() { Interval = TimeSpan.FromSeconds(3) };

    private bool leServeurEstJoignable;

    public bool DoitChangerSonMotDePasse { get; private set; }

    public FenetreDeConnexion()
    {
        Title = "MboaTrip";
        Width = 1340;
        Height = 760;
        MinWidth = 1000;
        MinHeight = 580;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = ThemeDeLApplication.Couleur("#04140B");

        StylerLeChampDuMotDePasse();
        champMotDePasseVisible.Visibility = Visibility.Collapsed;
        oeilOuvert = CreerLOeilOuvert();
        caseSeSouvenirDeMoi = new CheckBox
        {
            Content = FabriqueDeControles.Texte("Se souvenir de moi", 14, Blanc),
            VerticalAlignment = VerticalAlignment.Center,
            Cursor = Cursors.Hand
        };
        texteDuMessage = new TextBlock
        {
            FontSize = 15,
            FontWeight = FontWeights.SemiBold,
            Foreground = GrisIndicatif,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            Text = "Recherche du serveur de l'agence…"
        };
        survolDuBouton = new Border { CornerRadius = new CornerRadius(38), Background = SurvolDuBouton, Visibility = Visibility.Collapsed, IsHitTestVisible = false };
        boutonSeConnecter = CreerLeBoutonInvisible();

        Content = new Viewbox { Stretch = Stretch.Uniform, Child = CreerLeDecorAvecLesChamps() };

        champIdentifiant.TextChanged += (expediteur, evenement) => MettreAJourLesIndications();
        champMotDePasse.PasswordChanged += (expediteur, evenement) => MettreAJourLesIndications();
        champMotDePasseVisible.TextChanged += (expediteur, evenement) => MettreAJourLesIndications();
        RemplirLIdentifiantMemorise();

        minuterieDeRechercheDuServeur.Tick += async (expediteur, evenement) => await VerifierLeServeurAsync();
        Loaded += async (expediteur, evenement) =>
        {
            MettreAJourLesIndications();
            if (champIdentifiant.Text.Length > 0)
                champMotDePasse.Focus();
            else
                champIdentifiant.Focus();
            await VerifierLeServeurAsync();
        };
        Closed += (expediteur, evenement) => minuterieDeRechercheDuServeur.Stop();
    }

    private Canvas CreerLeDecorAvecLesChamps()
    {
        var decor = new Canvas { Width = LargeurDuDecor, Height = HauteurDuDecor };
        string cheminDuDecor = Path.Combine(AppContext.BaseDirectory, "Images", NomDuDecorDeConnexion);
        if (File.Exists(cheminDuDecor))
            decor.Background = new ImageBrush(new BitmapImage(new Uri(cheminDuDecor))) { Stretch = Stretch.Fill };

        var zoneDuMessage = new Border { Width = 600, Child = texteDuMessage };
        Placer(decor, zoneDuMessage, 104, 100);

        Placer(decor, indicationDeLIdentifiant, 242, 380);
        PlacerAvecTaille(decor, champIdentifiant, 236, 374, 380, 44);

        Placer(decor, indicationDuMotDePasse, 242, 514);
        PlacerAvecTaille(decor, champMotDePasse, 236, 508, 370, 44);
        PlacerAvecTaille(decor, champMotDePasseVisible, 236, 508, 370, 44);
        PlacerAvecTaille(decor, oeilOuvert, 618, 510, 46, 40);
        PlacerAvecTaille(decor, CreerLaZoneCliquableDeLOeil(), 612, 504, 58, 52);

        PlacerAvecTaille(decor, survolDuBouton, 153, 580, 529, 76);
        PlacerAvecTaille(decor, boutonSeConnecter, 153, 580, 529, 76);

        PlacerAvecTaille(decor, CreerLaLigneDesOptions(), 92, 756, 620, 32);
        return decor;
    }

    private static void Placer(Canvas decor, UIElement element, double gauche, double haut)
    {
        Canvas.SetLeft(element, gauche);
        Canvas.SetTop(element, haut);
        decor.Children.Add(element);
    }

    private static void PlacerAvecTaille(Canvas decor, FrameworkElement element, double gauche, double haut, double largeur, double hauteur)
    {
        element.Width = largeur;
        element.Height = hauteur;
        Placer(decor, element, gauche, haut);
    }

    private static TextBox CreerUnChampDeTexte()
        => new()
        {
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Foreground = Blanc,
            CaretBrush = VertVif,
            FontSize = 21,
            VerticalContentAlignment = VerticalAlignment.Center
        };

    private static TextBlock CreerUneIndication(string texte)
        => new() { Text = texte, FontSize = 21, Foreground = GrisIndicatif, IsHitTestVisible = false };

    private void StylerLeChampDuMotDePasse()
    {
        champMotDePasse.Background = Brushes.Transparent;
        champMotDePasse.BorderThickness = new Thickness(0);
        champMotDePasse.Foreground = Blanc;
        champMotDePasse.CaretBrush = VertVif;
        champMotDePasse.FontSize = 21;
        champMotDePasse.VerticalContentAlignment = VerticalAlignment.Center;
    }

    private static Border CreerLOeilOuvert()
        => new()
        {
            Background = FondDesChamps,
            Visibility = Visibility.Collapsed,
            IsHitTestVisible = false,
            Child = new TextBlock
            {
                Text = "👁",
                FontSize = 24,
                Foreground = Blanc,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };

    private Border CreerLaZoneCliquableDeLOeil()
    {
        var zone = new Border { Background = Brushes.Transparent, Cursor = Cursors.Hand, ToolTip = "Afficher ou cacher le mot de passe" };
        zone.MouseLeftButtonUp += (expediteur, evenement) => BasculerLaVisibiliteDuMotDePasse();
        return zone;
    }

    private Button CreerLeBoutonInvisible()
    {
        var fabriqueDuCadre = new FrameworkElementFactory(typeof(Border));
        fabriqueDuCadre.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        var bouton = new Button
        {
            Cursor = Cursors.Hand,
            IsDefault = true,
            ToolTip = "Se connecter (Entrée)",
            Template = new ControlTemplate(typeof(Button)) { VisualTree = fabriqueDuCadre }
        };
        bouton.MouseEnter += (expediteur, evenement) => survolDuBouton.Visibility = Visibility.Visible;
        bouton.MouseLeave += (expediteur, evenement) => survolDuBouton.Visibility = Visibility.Collapsed;
        bouton.Click += async (expediteur, evenement) => await SeConnecterAsync("");
        return bouton;
    }

    private Border CreerLaLigneDesOptions()
    {
        var ligne = new DockPanel { LastChildFill = false, Margin = new Thickness(14, 0, 14, 0) };

        TextBlock lienDemandeDeCompte = CreerUnLien("Nouveau chauffeur ? Demander un compte");
        lienDemandeDeCompte.MouseLeftButtonUp += (expediteur, evenement) => new FenetreDeDemandeDeCompte { Owner = this }.ShowDialog();
        DockPanel.SetDock(lienDemandeDeCompte, Dock.Right);
        ligne.Children.Add(lienDemandeDeCompte);

        TextBlock lienMotDePasseOublie = CreerUnLien("Mot de passe oublié ?");
        lienMotDePasseOublie.Margin = new Thickness(22, 0, 0, 0);
        lienMotDePasseOublie.MouseLeftButtonUp += (expediteur, evenement) => MessageBox.Show(
            "Contactez l'administrateur de l'agence : il vous donnera un mot de passe temporaire, à changer à la première connexion.\n\nAprès 5 essais ratés, le compte est bloqué 15 minutes.",
            "Mot de passe oublié", MessageBoxButton.OK, MessageBoxImage.Information);

        DockPanel.SetDock(caseSeSouvenirDeMoi, Dock.Left);
        DockPanel.SetDock(lienMotDePasseOublie, Dock.Left);
        ligne.Children.Add(caseSeSouvenirDeMoi);
        ligne.Children.Add(lienMotDePasseOublie);

        return new Border { CornerRadius = new CornerRadius(16), Background = FondDesMessages, Child = ligne };
    }

    private static TextBlock CreerUnLien(string texte)
    {
        TextBlock lien = FabriqueDeControles.Texte(texte, 14, VertVif, enGras: true);
        lien.VerticalAlignment = VerticalAlignment.Center;
        lien.Cursor = Cursors.Hand;
        return lien;
    }

    private void BasculerLaVisibiliteDuMotDePasse()
    {
        bool leMotDePasseEstCache = champMotDePasseVisible.Visibility == Visibility.Collapsed;
        if (leMotDePasseEstCache)
        {
            champMotDePasseVisible.Text = champMotDePasse.Password;
            champMotDePasse.Visibility = Visibility.Collapsed;
            champMotDePasseVisible.Visibility = Visibility.Visible;
            oeilOuvert.Visibility = Visibility.Visible;
            champMotDePasseVisible.Focus();
            champMotDePasseVisible.CaretIndex = champMotDePasseVisible.Text.Length;
        }
        else
        {
            champMotDePasse.Password = champMotDePasseVisible.Text;
            champMotDePasseVisible.Visibility = Visibility.Collapsed;
            champMotDePasse.Visibility = Visibility.Visible;
            oeilOuvert.Visibility = Visibility.Collapsed;
            champMotDePasse.Focus();
        }
    }

    private string LireLeMotDePasseSaisi()
        => champMotDePasseVisible.Visibility == Visibility.Visible ? champMotDePasseVisible.Text : champMotDePasse.Password;

    private void EffacerLeMotDePasse()
    {
        champMotDePasse.Clear();
        champMotDePasseVisible.Text = "";
    }

    private void MettreAJourLesIndications()
    {
        indicationDeLIdentifiant.Visibility = champIdentifiant.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        indicationDuMotDePasse.Visibility = LireLeMotDePasseSaisi().Length == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void AfficherUnMessage(string message, Brush couleur)
    {
        texteDuMessage.Text = message;
        texteDuMessage.Foreground = couleur;
    }

    private void AfficherLEtatDuServeur()
    {
        if (leServeurEstJoignable)
            AfficherUnMessage("● Serveur de l'agence connecté", VertVif);
        else
            AfficherUnMessage("● Serveur injoignable : nouvel essai toutes les 3 secondes…", RougeErreur);
    }

    private static string CheminDeLIdentifiantMemorise()
        => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MboaTrip", NomDuFichierDeLIdentifiantMemorise);

    private void RemplirLIdentifiantMemorise()
    {
        try
        {
            string chemin = CheminDeLIdentifiantMemorise();
            if (!File.Exists(chemin))
                return;
            champIdentifiant.Text = File.ReadAllText(chemin).Trim();
            caseSeSouvenirDeMoi.IsChecked = champIdentifiant.Text.Length > 0;
        }
        catch (Exception erreur) when (erreur is IOException or UnauthorizedAccessException)
        {
        }
    }

    private void MemoriserOuOublierLIdentifiant()
    {
        try
        {
            string chemin = CheminDeLIdentifiantMemorise();
            if (caseSeSouvenirDeMoi.IsChecked == true)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(chemin)!);
                File.WriteAllText(chemin, champIdentifiant.Text.Trim());
            }
            else if (File.Exists(chemin))
            {
                File.Delete(chemin);
            }
        }
        catch (Exception erreur) when (erreur is IOException or UnauthorizedAccessException)
        {
        }
    }

    private async Task VerifierLeServeurAsync()
    {
        leServeurEstJoignable = await ClientDuServeur.LeServeurRepondAsync();
        AfficherLEtatDuServeur();
        if (leServeurEstJoignable)
            minuterieDeRechercheDuServeur.Stop();
        else
            minuterieDeRechercheDuServeur.Start();
    }

    private async Task SeConnecterAsync(string codeADeuxFacteurs)
    {
        string motDePasse = LireLeMotDePasseSaisi();
        if (champIdentifiant.Text.Trim().Length == 0 || motDePasse.Length == 0)
        {
            AfficherUnMessage("Saisissez votre numéro d'identification et votre mot de passe.", RougeErreur);
            return;
        }

        boutonSeConnecter.IsEnabled = false;
        AfficherUnMessage("Connexion…", GrisIndicatif);
        ReponseDeConnexion reponse = await ClientDuServeur.SeConnecterAsync(champIdentifiant.Text, motDePasse, codeADeuxFacteurs);
        boutonSeConnecter.IsEnabled = true;

        if (reponse.CodeDeDoubleAuthentificationDemande)
        {
            string? codeSaisi = FenetreDuCodeDeDoubleAuthentification.Demander(this, reponse.MessageDErreur);
            if (codeSaisi is null)
            {
                AfficherLEtatDuServeur();
                return;
            }
            await SeConnecterAsync(codeSaisi);
            return;
        }

        if (!reponse.ConnexionReussie)
        {
            EffacerLeMotDePasse();
            AfficherUnMessage(reponse.MessageDErreur, RougeErreur);
            return;
        }

        EffacerLeMotDePasse();
        MemoriserOuOublierLIdentifiant();
        SessionDuPoste.Ouvrir(reponse);
        DoitChangerSonMotDePasse = reponse.DoitChangerSonMotDePasse;
        DialogResult = true;
    }
}
