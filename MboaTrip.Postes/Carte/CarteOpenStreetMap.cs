using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using MboaTrip.Postes.Apparence;

namespace MboaTrip.Postes.Carte;

public class CarteOpenStreetMap : Grid
{
    private const int TailleDUneTuile = 256;
    private const int ZoomMinimum = 5;
    private const int ZoomMaximum = 18;

    private readonly Canvas toileDesTuiles = new() { ClipToBounds = true, Background = new SolidColorBrush(Color.FromRgb(0xE8, 0xE4, 0xD8)) };
    private readonly Canvas toileDesDessins = new() { ClipToBounds = true };
    private readonly ThemeDeLApplication theme;
    private List<MarqueurDeLaCarte> marqueurs = [];
    private List<(double Latitude, double Longitude)> pointsDuTrajet = [];
    private double latitudeDuCentre = 4.4;
    private double longitudeDuCentre = 10.8;
    private int niveauDeZoom = 8;
    private int numeroDuDessin;
    private Point? pointDeDepartDuGlissement;

    public CarteOpenStreetMap(ThemeDeLApplication theme)
    {
        this.theme = theme;
        ClipToBounds = true;
        Children.Add(toileDesTuiles);
        Children.Add(toileDesDessins);
        Children.Add(CreerLesBoutonsDeZoom());
        Children.Add(CreerLAttribution());

        SizeChanged += (expediteur, evenement) => Redessiner();
        MouseWheel += (expediteur, evenement) => ChangerLeZoom(evenement.Delta > 0 ? 1 : -1);
        MouseLeftButtonDown += (expediteur, evenement) =>
        {
            pointDeDepartDuGlissement = evenement.GetPosition(this);
            CaptureMouse();
        };
        MouseMove += (expediteur, evenement) => DeplacerEnGlissant(evenement.GetPosition(this));
        MouseLeftButtonUp += (expediteur, evenement) =>
        {
            pointDeDepartDuGlissement = null;
            ReleaseMouseCapture();
        };
    }

    public void Centrer(double latitude, double longitude, int? nouveauZoom = null)
    {
        latitudeDuCentre = latitude;
        longitudeDuCentre = longitude;
        if (nouveauZoom is int zoom)
            niveauDeZoom = Math.Clamp(zoom, ZoomMinimum, ZoomMaximum);
        Redessiner();
    }

    public void CadrerSur(IReadOnlyCollection<(double Latitude, double Longitude)> points)
    {
        if (points.Count == 0)
            return;
        double latitudeMinimum = points.Min(point => point.Latitude);
        double latitudeMaximum = points.Max(point => point.Latitude);
        double longitudeMinimum = points.Min(point => point.Longitude);
        double longitudeMaximum = points.Max(point => point.Longitude);
        latitudeDuCentre = (latitudeMinimum + latitudeMaximum) / 2;
        longitudeDuCentre = (longitudeMinimum + longitudeMaximum) / 2;

        double largeurDisponible = Math.Max(ActualWidth, 600) * 0.85;
        double hauteurDisponible = Math.Max(ActualHeight, 400) * 0.85;
        niveauDeZoom = ZoomMaximum;
        while (niveauDeZoom > ZoomMinimum)
        {
            (double xMinimum, double yMaximum) = EnPixelsDuMonde(latitudeMinimum, longitudeMinimum);
            (double xMaximum, double yMinimum) = EnPixelsDuMonde(latitudeMaximum, longitudeMaximum);
            if (xMaximum - xMinimum <= largeurDisponible && yMaximum - yMinimum <= hauteurDisponible)
                break;
            niveauDeZoom--;
        }
        Redessiner();
    }

    public void AfficherLesMarqueurs(IEnumerable<MarqueurDeLaCarte> nouveauxMarqueurs)
    {
        marqueurs = nouveauxMarqueurs.ToList();
        RedessinerSeulementLesDessins();
    }

    public void AfficherUnTrajet(IEnumerable<(double Latitude, double Longitude)> points)
    {
        pointsDuTrajet = points.ToList();
        RedessinerSeulementLesDessins();
    }

    private void ChangerLeZoom(int ecart)
    {
        niveauDeZoom = Math.Clamp(niveauDeZoom + ecart, ZoomMinimum, ZoomMaximum);
        Redessiner();
    }

    private void DeplacerEnGlissant(Point positionDeLaSouris)
    {
        if (pointDeDepartDuGlissement is not Point depart)
            return;
        (double xDuCentre, double yDuCentre) = EnPixelsDuMonde(latitudeDuCentre, longitudeDuCentre);
        (latitudeDuCentre, longitudeDuCentre) = EnCoordonnees(xDuCentre - (positionDeLaSouris.X - depart.X), yDuCentre - (positionDeLaSouris.Y - depart.Y));
        pointDeDepartDuGlissement = positionDeLaSouris;
        Redessiner();
    }

    private (double X, double Y) EnPixelsDuMonde(double latitude, double longitude)
    {
        double tailleDuMonde = TailleDUneTuile * Math.Pow(2, niveauDeZoom);
        double latitudeEnRadians = Math.Clamp(latitude, -85, 85) * Math.PI / 180;
        double x = (longitude + 180) / 360 * tailleDuMonde;
        double y = (1 - Math.Log(Math.Tan(latitudeEnRadians) + 1 / Math.Cos(latitudeEnRadians)) / Math.PI) / 2 * tailleDuMonde;
        return (x, y);
    }

    private (double Latitude, double Longitude) EnCoordonnees(double x, double y)
    {
        double tailleDuMonde = TailleDUneTuile * Math.Pow(2, niveauDeZoom);
        double longitude = x / tailleDuMonde * 360 - 180;
        double n = Math.PI - 2 * Math.PI * y / tailleDuMonde;
        double latitude = 180 / Math.PI * Math.Atan(Math.Sinh(n));
        return (latitude, longitude);
    }

    private Point EnPointALEcran(double latitude, double longitude)
    {
        (double xDuCentre, double yDuCentre) = EnPixelsDuMonde(latitudeDuCentre, longitudeDuCentre);
        (double x, double y) = EnPixelsDuMonde(latitude, longitude);
        return new Point(x - xDuCentre + ActualWidth / 2, y - yDuCentre + ActualHeight / 2);
    }

    private void Redessiner()
    {
        if (ActualWidth <= 0 || ActualHeight <= 0)
            return;
        DessinerLesTuiles();
        DessinerLeTrajetEtLesMarqueurs();
    }

    private void RedessinerSeulementLesDessins()
    {
        if (ActualWidth > 0 && ActualHeight > 0)
            DessinerLeTrajetEtLesMarqueurs();
    }

    private void DessinerLesTuiles()
    {
        int numeroDeCeDessin = ++numeroDuDessin;
        toileDesTuiles.Children.Clear();
        (double xDuCentre, double yDuCentre) = EnPixelsDuMonde(latitudeDuCentre, longitudeDuCentre);
        double gauche = xDuCentre - ActualWidth / 2;
        double haut = yDuCentre - ActualHeight / 2;
        int nombreDeTuilesParCote = (int)Math.Pow(2, niveauDeZoom);

        for (int colonne = (int)Math.Floor(gauche / TailleDUneTuile); colonne <= (int)Math.Floor((gauche + ActualWidth) / TailleDUneTuile); colonne++)
            for (int ligne = (int)Math.Floor(haut / TailleDUneTuile); ligne <= (int)Math.Floor((haut + ActualHeight) / TailleDUneTuile); ligne++)
            {
                if (ligne < 0 || ligne >= nombreDeTuilesParCote)
                    continue;
                int colonneDansLeMonde = ((colonne % nombreDeTuilesParCote) + nombreDeTuilesParCote) % nombreDeTuilesParCote;
                var image = new Image { Width = TailleDUneTuile, Height = TailleDUneTuile };
                Canvas.SetLeft(image, colonne * TailleDUneTuile - gauche);
                Canvas.SetTop(image, ligne * TailleDUneTuile - haut);
                toileDesTuiles.Children.Add(image);
                _ = ChargerLaTuileAsync(image, niveauDeZoom, colonneDansLeMonde, ligne, numeroDeCeDessin);
            }
    }

    private async Task ChargerLaTuileAsync(Image image, int zoom, int colonne, int ligne, int numeroDeCeDessin)
    {
        ImageSource? tuile = await TelechargeurDeTuiles.LireLaTuileAsync(zoom, colonne, ligne);
        if (numeroDeCeDessin == numeroDuDessin)
            image.Source = tuile;
    }

    private void DessinerLeTrajetEtLesMarqueurs()
    {
        toileDesDessins.Children.Clear();
        if (pointsDuTrajet.Count > 1)
        {
            var ligneDuTrajet = new Polyline { Stroke = theme.Accent, StrokeThickness = 4, Opacity = 0.85 };
            foreach ((double latitude, double longitude) in pointsDuTrajet)
                ligneDuTrajet.Points.Add(EnPointALEcran(latitude, longitude));
            toileDesDessins.Children.Add(ligneDuTrajet);
        }

        foreach (MarqueurDeLaCarte marqueur in marqueurs)
        {
            Point position = EnPointALEcran(marqueur.Latitude, marqueur.Longitude);
            var pastille = new Border
            {
                Background = marqueur.Couleur,
                BorderBrush = Brushes.White,
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(10, 4, 10, 4),
                Cursor = marqueur.QuandOnClique is null ? Cursors.Arrow : Cursors.Hand,
                Child = new TextBlock { Text = marqueur.Texte, Foreground = Brushes.White, FontWeight = FontWeights.Bold, FontSize = 13 }
            };
            if (marqueur.QuandOnClique is Action action)
                pastille.MouseLeftButtonDown += (expediteur, evenement) =>
                {
                    evenement.Handled = true;
                    action();
                };
            pastille.Loaded += (expediteur, evenement) =>
            {
                Canvas.SetLeft(pastille, position.X - pastille.ActualWidth / 2);
                Canvas.SetTop(pastille, position.Y - pastille.ActualHeight - 4);
            };
            Canvas.SetLeft(pastille, position.X);
            Canvas.SetTop(pastille, position.Y);
            toileDesDessins.Children.Add(pastille);

            var point = new Ellipse { Width = 10, Height = 10, Fill = marqueur.Couleur, Stroke = Brushes.White, StrokeThickness = 2 };
            Canvas.SetLeft(point, position.X - 5);
            Canvas.SetTop(point, position.Y - 5);
            toileDesDessins.Children.Add(point);
        }
    }

    private UIElement CreerLesBoutonsDeZoom()
    {
        var boutons = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(10) };
        foreach ((string texte, int ecart) in new[] { ("+", 1), ("−", -1) })
        {
            var bouton = new Button { Content = texte, Width = 40, Height = 40, FontSize = 20, Margin = new Thickness(0, 0, 0, 6) };
            bouton.Click += (expediteur, evenement) => ChangerLeZoom(ecart);
            boutons.Children.Add(bouton);
        }
        return boutons;
    }

    private static UIElement CreerLAttribution()
        => new Border
        {
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Background = new SolidColorBrush(Color.FromArgb(0xCC, 0xFF, 0xFF, 0xFF)),
            Padding = new Thickness(6, 2, 6, 2),
            Child = new TextBlock { Text = "© contributeurs OpenStreetMap", FontSize = 11, Foreground = Brushes.Black }
        };
}
