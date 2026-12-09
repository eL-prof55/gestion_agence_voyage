using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using MboaTrip.Commun.Fidelite;
using MboaTrip.Postes.Apparence;

namespace MboaTrip.Postes.Impression;

public static class DessinateurDeLaCarteDeFidelite
{
    public const double LargeurDeLaCarte = 856;
    public const double HauteurDeLaCarte = 540;
    private const double ResolutionEnPointsParPouce = 192;

    private static readonly Color NoirProfond = (Color)ColorConverter.ConvertFromString("#0A0A0A");
    private static readonly Color NoirAnthracite = (Color)ColorConverter.ConvertFromString("#232323");
    private static readonly Brush Or = ThemeDeLApplication.Couleur("#D4AF37");
    private static readonly Brush OrClair = ThemeDeLApplication.Couleur("#F1D98A");
    private static readonly Brush OrDiscret = ThemeDeLApplication.Couleur("#9C8340");
    private static readonly Brush Blanc = ThemeDeLApplication.Couleur("#FFFFFF");

    public static FrameworkElement DessinerLaCarte(string nomDuClient, FideliteDuClient fideliteDuClient)
    {
        var fond = new LinearGradientBrush(NoirAnthracite, NoirProfond, new Point(0, 0), new Point(1, 1));
        var surface = new Grid { Width = LargeurDeLaCarte, Height = HauteurDeLaCarte };

        surface.Children.Add(DessinerLesVagues());
        surface.Children.Add(DessinerLEnTete());
        surface.Children.Add(DessinerLaPuce());
        surface.Children.Add(DessinerLaReduction());
        surface.Children.Add(DessinerLeTitulaire(nomDuClient, fideliteDuClient));
        surface.Children.Add(DessinerLeQrCode(fideliteDuClient.NumeroDeLaCarte));

        return new Border
        {
            Width = LargeurDeLaCarte,
            Height = HauteurDeLaCarte,
            CornerRadius = new CornerRadius(36),
            Background = fond,
            BorderBrush = Or,
            BorderThickness = new Thickness(4),
            ClipToBounds = true,
            Child = surface
        };
    }

    public static byte[] TransformerEnImagePng(FrameworkElement carteDessinee)
    {
        var taille = new Size(LargeurDeLaCarte, HauteurDeLaCarte);
        carteDessinee.Measure(taille);
        carteDessinee.Arrange(new Rect(taille));
        carteDessinee.UpdateLayout();

        double echelle = ResolutionEnPointsParPouce / 96;
        var image = new RenderTargetBitmap((int)(taille.Width * echelle), (int)(taille.Height * echelle),
            ResolutionEnPointsParPouce, ResolutionEnPointsParPouce, PixelFormats.Pbgra32);
        image.Render(carteDessinee);

        var encodeur = new PngBitmapEncoder();
        encodeur.Frames.Add(BitmapFrame.Create(image));
        using var flux = new MemoryStream();
        encodeur.Save(flux);
        return flux.ToArray();
    }

    private static UIElement DessinerLesVagues()
    {
        var vagues = new Canvas { IsHitTestVisible = false };
        for (int numeroDeLaVague = 0; numeroDeLaVague < 6; numeroDeLaVague++)
        {
            double decalage = numeroDeLaVague * 26;
            var vague = new System.Windows.Shapes.Path
            {
                Stroke = OrDiscret,
                StrokeThickness = 1.2,
                Opacity = 0.35,
                Data = Geometry.Parse($"M 380,{560 - decalage} C 520,{420 - decalage} 680,{520 - decalage} 870,{300 - decalage}")
            };
            vagues.Children.Add(vague);
        }
        return vagues;
    }

    private static UIElement DessinerLEnTete()
    {
        var enTete = new DockPanel { Margin = new Thickness(48, 40, 48, 0), VerticalAlignment = VerticalAlignment.Top };

        var titreDeLaCarte = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right };
        titreDeLaCarte.Children.Add(Texte("CARTE DE FIDÉLITÉ", 22, Or, gras: true, alignement: TextAlignment.Right));
        titreDeLaCarte.Children.Add(Texte("MEMBRE PRIVILÈGE", 14, OrDiscret, alignement: TextAlignment.Right));
        DockPanel.SetDock(titreDeLaCarte, Dock.Right);
        enTete.Children.Add(titreDeLaCarte);

        var marque = new StackPanel();
        marque.Children.Add(Texte("MboaTrip", 40, OrClair, gras: true));
        marque.Children.Add(Texte("Touristique Express", 16, Or));
        enTete.Children.Add(marque);
        return enTete;
    }

    private static UIElement DessinerLaPuce()
    {
        var puce = new Grid { Width = 86, Height = 64, Margin = new Thickness(48, 170, 0, 0), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        puce.Children.Add(new Rectangle
        {
            RadiusX = 10,
            RadiusY = 10,
            Fill = new LinearGradientBrush((Color)ColorConverter.ConvertFromString("#F1D98A"), (Color)ColorConverter.ConvertFromString("#B08D2E"), 45)
        });
        puce.Children.Add(new System.Windows.Shapes.Path { Stroke = OrDiscret, StrokeThickness = 1.5, Data = Geometry.Parse("M 0,22 H 30 V 42 H 0 M 86,22 H 56 V 42 H 86 M 30,0 V 64 M 56,0 V 64") });
        return puce;
    }

    private static UIElement DessinerLaReduction()
    {
        var reduction = new StackPanel { Margin = new Thickness(0, 150, 48, 0), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top };
        reduction.Children.Add(Texte($"-{ReglesDeLaFidelite.PourcentageDeReduction} %", 84, Or, gras: true, alignement: TextAlignment.Right));
        reduction.Children.Add(Texte("sur chaque billet", 18, OrClair, alignement: TextAlignment.Right));
        return reduction;
    }

    private static UIElement DessinerLeTitulaire(string nomDuClient, FideliteDuClient fideliteDuClient)
    {
        var titulaire = new StackPanel { Margin = new Thickness(48, 0, 0, 44), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom };
        titulaire.Children.Add(Texte(EspacerLeNumero(fideliteDuClient.NumeroDeLaCarte), 30, OrClair, gras: true, police: "Consolas"));
        TextBlock nom = Texte(nomDuClient.ToUpperInvariant(), 26, Blanc, gras: true);
        nom.Margin = new Thickness(0, 14, 0, 4);
        titulaire.Children.Add(nom);
        string membreDepuis = fideliteDuClient.DateDeDelivrance is DateTime date ? $"MEMBRE DEPUIS LE {FormatsDAffichage.Date(date)}" : "MEMBRE FIDÈLE";
        titulaire.Children.Add(Texte(membreDepuis, 15, Or));
        return titulaire;
    }

    private static UIElement DessinerLeQrCode(string numeroDeLaCarte)
    {
        var qrCode = new Image { Source = GenerateurDeQrCode.CreerLImageDuQrCode(numeroDeLaCarte), Width = 118, Height = 118 };
        return new Border
        {
            Background = Blanc,
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(8),
            Margin = new Thickness(0, 0, 48, 40),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            BorderBrush = Or,
            BorderThickness = new Thickness(3),
            Child = qrCode
        };
    }

    private static string EspacerLeNumero(string numeroDeLaCarte) => numeroDeLaCarte.Replace("-", "  ");

    private static TextBlock Texte(string contenu, double taille, Brush couleur, bool gras = false,
        TextAlignment alignement = TextAlignment.Left, string police = "Segoe UI")
        => new()
        {
            Text = contenu,
            FontSize = taille,
            Foreground = couleur,
            FontWeight = gras ? FontWeights.Bold : FontWeights.Normal,
            TextAlignment = alignement,
            FontFamily = new FontFamily(police)
        };
}
