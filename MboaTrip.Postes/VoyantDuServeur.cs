using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Serveur;

namespace MboaTrip.Postes.Navigation;

public class VoyantDuServeur : Border
{
    private static readonly TimeSpan IntervalleDeVerification = TimeSpan.FromSeconds(15);
    private const long TempsDeReponseLentEnMillisecondes = 1500;

    private readonly ThemeDeLApplication theme;
    private readonly Ellipse pastille = new() { Width = 12, Height = 12, Margin = new Thickness(0, 0, 8, 0) };
    private readonly TextBlock texteDeLEtat;
    private readonly DispatcherTimer minuterieDeVerification = new() { Interval = IntervalleDeVerification };
    private bool uneVerificationEstEnCours;

    public VoyantDuServeur(ThemeDeLApplication theme)
    {
        this.theme = theme;
        texteDeLEtat = FabriqueDeControles.Texte("Vérification du serveur…", 12, theme.TexteDiscret);
        texteDeLEtat.VerticalAlignment = VerticalAlignment.Center;
        pastille.Fill = theme.TexteDiscret;

        var contenu = new StackPanel { Orientation = Orientation.Horizontal };
        contenu.Children.Add(pastille);
        contenu.Children.Add(texteDeLEtat);
        Child = contenu;
        Padding = new Thickness(12, 6, 12, 6);
        CornerRadius = new CornerRadius(14);
        BorderThickness = new Thickness(1);
        BorderBrush = theme.Bordure;
        VerticalAlignment = VerticalAlignment.Center;

        minuterieDeVerification.Tick += async (expediteur, evenement) => await VerifierLeServeurAsync();
        Loaded += async (expediteur, evenement) =>
        {
            minuterieDeVerification.Start();
            await VerifierLeServeurAsync();
        };
        Unloaded += (expediteur, evenement) => minuterieDeVerification.Stop();
    }

    public async Task VerifierLeServeurAsync()
    {
        if (uneVerificationEstEnCours)
            return;
        uneVerificationEstEnCours = true;
        EtatMesureDuServeur mesure = await ClientDeLEtatDuServeur.MesurerLEtatDuServeurAsync();
        AfficherLEtat(mesure);
        uneVerificationEstEnCours = false;
    }

    private void AfficherLEtat(EtatMesureDuServeur mesure)
    {
        if (!mesure.LeServeurRepond)
        {
            Afficher(theme.Danger, "Serveur injoignable", "Le poste ne joint plus le serveur de l'agence. Vérifiez le réseau local.");
            return;
        }

        string detail = $"Temps de réponse : {mesure.TempsDeReponseEnMillisecondes} ms\n"
            + $"Heure du serveur : {mesure.Etat!.HeureDuServeur:HH:mm:ss}\n"
            + $"Version : {mesure.Etat.VersionDuServeur}\n"
            + $"En marche depuis : {FormaterLaDuree(mesure.Etat.MinutesDeFonctionnement)}";

        if (!mesure.Etat.LaBaseDeDonneesRepond)
            Afficher(theme.Danger, "Base de données injoignable", "Le serveur répond mais MySQL est arrêté.\n" + detail);
        else if (mesure.TempsDeReponseEnMillisecondes > TempsDeReponseLentEnMillisecondes)
            Afficher(theme.Attention, "Serveur lent", detail);
        else
            Afficher(theme.Succes, "Serveur connecté", detail);
    }

    private void Afficher(Brush couleur, string texte, string infobulle)
    {
        pastille.Fill = couleur;
        texteDeLEtat.Text = texte;
        texteDeLEtat.Foreground = couleur;
        ToolTip = infobulle;
    }

    private static string FormaterLaDuree(int minutes)
        => minutes < 60 ? $"{minutes} min" : $"{minutes / 60} h {minutes % 60:00} min";
}
