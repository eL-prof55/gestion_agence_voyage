using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace MboaTrip.Postes.Apparence;

public static class FabriqueDeControles
{
    public static readonly FontFamily PoliceDuTexte = new("Segoe UI");
    public static readonly FontFamily PoliceDesTitres = new("Segoe UI Semibold");

    public static TextBlock Texte(string contenu, double taille, Brush couleur, bool enGras = false)
        => new()
        {
            Text = contenu,
            FontSize = taille,
            Foreground = couleur,
            FontFamily = enGras ? PoliceDesTitres : PoliceDuTexte,
            FontWeight = enGras ? FontWeights.SemiBold : FontWeights.Normal,
            TextWrapping = TextWrapping.Wrap
        };

    public static Button Bouton(string libelle, ThemeDeLApplication theme, bool estPrincipal)
    {
        var bouton = new Button
        {
            Content = libelle,
            Height = 48,
            Padding = new Thickness(18, 0, 18, 0),
            FontSize = 15,
            FontWeight = FontWeights.SemiBold,
            Cursor = System.Windows.Input.Cursors.Hand,
            Background = estPrincipal ? theme.Accent : Brushes.Transparent,
            Foreground = estPrincipal ? theme.TexteSurAccent : theme.Texte,
            BorderBrush = estPrincipal ? theme.Accent : theme.Bordure,
            BorderThickness = new Thickness(1)
        };
        bouton.Template = ModeleDeBoutonArrondi();
        return bouton;
    }

    public static TextBox ChampDeSaisie(ThemeDeLApplication theme)
        => new()
        {
            Height = 46,
            FontSize = 16,
            Padding = new Thickness(12, 0, 12, 0),
            VerticalContentAlignment = VerticalAlignment.Center,
            Background = theme.Fond,
            Foreground = theme.Texte,
            CaretBrush = theme.Texte,
            BorderBrush = theme.Bordure,
            BorderThickness = new Thickness(1)
        };

    public static PasswordBox ChampDeMotDePasse(ThemeDeLApplication theme)
        => new()
        {
            Height = 46,
            FontSize = 16,
            Padding = new Thickness(12, 0, 12, 0),
            VerticalContentAlignment = VerticalAlignment.Center,
            Background = theme.Fond,
            Foreground = theme.Texte,
            CaretBrush = theme.Texte,
            BorderBrush = theme.Bordure,
            BorderThickness = new Thickness(1)
        };

    public static StackPanel ChampAvecEtiquette(string etiquette, Control champ, ThemeDeLApplication theme)
    {
        var bloc = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
        TextBlock texteDeLEtiquette = Texte(etiquette, 13, theme.TexteDiscret);
        texteDeLEtiquette.Margin = new Thickness(0, 0, 0, 6);
        bloc.Children.Add(texteDeLEtiquette);
        bloc.Children.Add(champ);
        return bloc;
    }

    public static Border Carte(UIElement contenu, ThemeDeLApplication theme, double marge = 20)
        => new()
        {
            Child = contenu,
            Background = theme.FondDesCartes,
            BorderBrush = theme.Bordure,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(marge)
        };

    public static StackPanel Logo(ThemeDeLApplication theme, double tailleDuTexte)
    {
        double tailleDeLIcone = tailleDuTexte * 1.4;
        var icone = new Canvas { Width = tailleDeLIcone, Height = tailleDeLIcone, Margin = new Thickness(0, 0, 10, 0) };
        double echelle = tailleDeLIcone / 64;

        var soleil = new Ellipse { Width = 26 * echelle, Height = 26 * echelle, Fill = theme.SoleilDuLogo };
        Canvas.SetLeft(soleil, 19 * echelle);
        Canvas.SetTop(soleil, 11 * echelle);
        icone.Children.Add(soleil);
        icone.Children.Add(new Line { X1 = 6 * echelle, Y1 = 38 * echelle, X2 = 58 * echelle, Y2 = 38 * echelle, Stroke = theme.Texte, StrokeThickness = 2.5 * echelle });
        icone.Children.Add(new Line { X1 = 14 * echelle, Y1 = 60 * echelle, X2 = 28 * echelle, Y2 = 38 * echelle, Stroke = theme.Texte, StrokeThickness = 4 * echelle, StrokeStartLineCap = PenLineCap.Round });
        icone.Children.Add(new Line { X1 = 50 * echelle, Y1 = 60 * echelle, X2 = 36 * echelle, Y2 = 38 * echelle, Stroke = theme.Texte, StrokeThickness = 4 * echelle, StrokeStartLineCap = PenLineCap.Round });

        var nom = new TextBlock { FontSize = tailleDuTexte, VerticalAlignment = VerticalAlignment.Center, FontFamily = PoliceDesTitres };
        nom.Inlines.Add(new System.Windows.Documents.Run("mboa") { Foreground = theme.Texte });
        nom.Inlines.Add(new System.Windows.Documents.Run("trip") { Foreground = theme.MotTripDuLogo, FontWeight = FontWeights.Bold });

        var logo = new StackPanel { Orientation = Orientation.Horizontal };
        logo.Children.Add(icone);
        logo.Children.Add(nom);
        return logo;
    }

    public static Grid BandeDuDrapeau(double largeur, double hauteur)
    {
        var bande = new Grid { Width = largeur, Height = hauteur };
        foreach (Brush couleur in new[] { ThemeDeLApplication.VertDuDrapeau, ThemeDeLApplication.RougeDuDrapeau, ThemeDeLApplication.JauneDuDrapeau })
        {
            bande.ColumnDefinitions.Add(new ColumnDefinition());
            var morceau = new Rectangle { Fill = couleur };
            Grid.SetColumn(morceau, bande.ColumnDefinitions.Count - 1);
            bande.Children.Add(morceau);
        }
        return bande;
    }

    public static ComboBox ListeDeChoix(IEnumerable<string> choix, string? choixInitial = null)
    {
        var liste = new ComboBox { Height = 46, FontSize = 15, VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(10, 0, 10, 0) };
        foreach (string unChoix in choix)
            liste.Items.Add(unChoix);
        liste.SelectedItem = choixInitial;
        return liste;
    }

    public static DatePicker ChampDeDate(DateTime? dateInitiale)
        => new()
        {
            Height = 46,
            FontSize = 15,
            VerticalContentAlignment = VerticalAlignment.Center,
            SelectedDate = dateInitiale,
            SelectedDateFormat = DatePickerFormat.Short
        };

    public static Border Badge(string texte, Brush couleurDuFond, Brush couleurDuTexte)
        => new()
        {
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(10, 3, 10, 3),
            Background = couleurDuFond,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Child = Texte(texte, 12, couleurDuTexte, enGras: true)
        };

    public static TextBlock MessageDEtat(ThemeDeLApplication theme)
    {
        TextBlock message = Texte("", 14, theme.TexteDiscret);
        message.Margin = new Thickness(0, 8, 0, 8);
        return message;
    }

    public static void AfficherUnMessage(TextBlock zoneDuMessage, string? erreur, string messageDeReussite, ThemeDeLApplication theme)
    {
        zoneDuMessage.Foreground = erreur is null ? theme.Succes : theme.Danger;
        zoneDuMessage.Text = erreur ?? messageDeReussite;
    }

    public static Border Tableau(ThemeDeLApplication theme, string[] entetes, double[] proportionsDesColonnes, IEnumerable<LigneDuTableau> lignes)
    {
        var contenu = new StackPanel();
        contenu.Children.Add(CreerUneLigne(entetes, proportionsDesColonnes, theme.TexteDiscret, null, theme, estUnEntete: true));

        bool aucuneLigne = true;
        foreach (LigneDuTableau ligne in lignes)
        {
            aucuneLigne = false;
            contenu.Children.Add(CreerUneLigne(ligne.Valeurs, proportionsDesColonnes, theme.Texte, ligne, theme, estUnEntete: false));
        }
        if (aucuneLigne)
        {
            TextBlock texteVide = Texte("Aucune donnée pour le moment.", 14, theme.TexteDiscret);
            texteVide.Margin = new Thickness(14, 12, 14, 12);
            contenu.Children.Add(texteVide);
        }

        return new Border
        {
            Child = contenu,
            Background = theme.FondDesCartes,
            BorderBrush = theme.Bordure,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12)
        };
    }

    private static Border CreerUneLigne(string[] valeurs, double[] proportionsDesColonnes, Brush couleurDuTexte, LigneDuTableau? ligne, ThemeDeLApplication theme, bool estUnEntete)
    {
        var grille = new Grid();
        for (int numeroDeColonne = 0; numeroDeColonne < proportionsDesColonnes.Length; numeroDeColonne++)
        {
            grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(proportionsDesColonnes[numeroDeColonne], GridUnitType.Star) });
            string valeur = numeroDeColonne < valeurs.Length ? valeurs[numeroDeColonne] : "";
            bool estLaDerniereColonne = numeroDeColonne == proportionsDesColonnes.Length - 1;
            Brush couleur = !estUnEntete && estLaDerniereColonne && ligne?.CouleurDeLaDerniereColonne is not null
                ? ligne.CouleurDeLaDerniereColonne
                : couleurDuTexte;
            TextBlock cellule = Texte(valeur, estUnEntete ? 12 : 14, couleur, enGras: estUnEntete || (estLaDerniereColonne && ligne?.CouleurDeLaDerniereColonne is not null));
            cellule.Margin = new Thickness(0, 0, 10, 0);
            Grid.SetColumn(cellule, numeroDeColonne);
            grille.Children.Add(cellule);
        }

        var bordureDeLaLigne = new Border
        {
            Child = grille,
            Padding = new Thickness(14, estUnEntete ? 10 : 12, 14, estUnEntete ? 10 : 12),
            BorderBrush = theme.Bordure,
            BorderThickness = new Thickness(0, 0, 0, 1),
            Background = Brushes.Transparent
        };

        if (ligne?.QuandOnClique is Action actionAuClic)
        {
            bordureDeLaLigne.Cursor = System.Windows.Input.Cursors.Hand;
            bordureDeLaLigne.MouseEnter += (expediteur, evenement) => bordureDeLaLigne.Background = theme.FondDuMenu;
            bordureDeLaLigne.MouseLeave += (expediteur, evenement) => bordureDeLaLigne.Background = Brushes.Transparent;
            bordureDeLaLigne.MouseLeftButtonUp += (expediteur, evenement) => actionAuClic();
        }
        return bordureDeLaLigne;
    }

    private static ControlTemplate ModeleDeBoutonArrondi()
    {
        var bordure = new FrameworkElementFactory(typeof(Border));
        bordure.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
        bordure.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        bordure.SetBinding(Border.BorderBrushProperty, new System.Windows.Data.Binding("BorderBrush") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        bordure.SetBinding(Border.BorderThicknessProperty, new System.Windows.Data.Binding("BorderThickness") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        bordure.SetBinding(Border.PaddingProperty, new System.Windows.Data.Binding("Padding") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });

        var contenu = new FrameworkElementFactory(typeof(ContentPresenter));
        contenu.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        contenu.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        bordure.AppendChild(contenu);

        return new ControlTemplate(typeof(Button)) { VisualTree = bordure };
    }
}
