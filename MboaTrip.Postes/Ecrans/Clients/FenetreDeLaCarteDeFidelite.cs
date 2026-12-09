using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.Fidelite;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Impression;
using Microsoft.Win32;

namespace MboaTrip.Postes.Ecrans.Clients;

public class FenetreDeLaCarteDeFidelite : Window
{
    private const double LargeurDUneCarteBancaireEnPoints = 323.5;
    private const double HauteurDUneCarteBancaireEnPoints = 204;
    private const double MargeDImpression = 40;

    private readonly ThemeDeLApplication theme = ThemeDeLApplication.VertForet;
    private readonly string nomDuClient;
    private readonly FideliteDuClient fideliteDuClient;
    private readonly TextBlock messageDEtat;

    public FenetreDeLaCarteDeFidelite(string nomDuClient, FideliteDuClient fideliteDuClient)
    {
        this.nomDuClient = nomDuClient;
        this.fideliteDuClient = fideliteDuClient;

        Title = $"MboaTrip · Carte de fidélité de {nomDuClient}";
        Width = 1000;
        Height = 820;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = theme.Fond;
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);

        var page = new StackPanel { Margin = new Thickness(40, 28, 40, 28) };
        page.Children.Add(FabriqueDeControles.Texte("Voici votre carte de fidélité", 28, theme.Texte, enGras: true));
        TextBlock explication = FabriqueDeControles.Texte(
            $"Au prochain achat, présentez cette carte au guichet : le caissier scanne le QR code ou tape le numéro, et la réduction de {ReglesDeLaFidelite.PourcentageDeReduction} % s'applique automatiquement.",
            15, theme.TexteDiscret);
        explication.TextWrapping = TextWrapping.Wrap;
        explication.Margin = new Thickness(0, 6, 0, 20);
        page.Children.Add(explication);

        page.Children.Add(new Viewbox
        {
            Height = 500,
            Child = DessinateurDeLaCarteDeFidelite.DessinerLaCarte(nomDuClient, fideliteDuClient)
        });

        var boutons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 22, 0, 8) };
        Button boutonImprimer = FabriqueDeControles.Bouton("Imprimer la carte", theme, estPrincipal: true);
        boutonImprimer.Click += (expediteur, evenement) => ImprimerLaCarte();
        boutons.Children.Add(boutonImprimer);
        Button boutonEnregistrer = FabriqueDeControles.Bouton("Enregistrer en image", theme, estPrincipal: false);
        boutonEnregistrer.Margin = new Thickness(12, 0, 0, 0);
        boutonEnregistrer.Click += (expediteur, evenement) => EnregistrerLaCarteEnImage();
        boutons.Children.Add(boutonEnregistrer);
        Button boutonFermer = FabriqueDeControles.Bouton("Fermer", theme, estPrincipal: false);
        boutonFermer.Margin = new Thickness(12, 0, 0, 0);
        boutonFermer.Click += (expediteur, evenement) => Close();
        boutons.Children.Add(boutonFermer);
        page.Children.Add(boutons);
        page.Children.Add(messageDEtat);

        Content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = page };
    }

    private void ImprimerLaCarte()
    {
        var fenetreDImpression = new PrintDialog();
        if (fenetreDImpression.ShowDialog() != true)
            return;

        var miseEnPage = new Border
        {
            Padding = new Thickness(MargeDImpression),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Child = new Viewbox
            {
                Width = LargeurDUneCarteBancaireEnPoints,
                Height = HauteurDUneCarteBancaireEnPoints,
                Child = DessinateurDeLaCarteDeFidelite.DessinerLaCarte(nomDuClient, fideliteDuClient)
            }
        };
        var tailleDeLaPage = new Size(fenetreDImpression.PrintableAreaWidth, fenetreDImpression.PrintableAreaHeight);
        miseEnPage.Measure(tailleDeLaPage);
        miseEnPage.Arrange(new Rect(tailleDeLaPage));
        miseEnPage.UpdateLayout();

        fenetreDImpression.PrintVisual(miseEnPage, $"MboaTrip · Carte {fideliteDuClient.NumeroDeLaCarte}");
        FabriqueDeControles.AfficherUnMessage(messageDEtat, null, "Carte envoyée à l'imprimante (format carte bancaire).", theme);
    }

    private void EnregistrerLaCarteEnImage()
    {
        var fenetreDEnregistrement = new SaveFileDialog
        {
            Title = "Enregistrer la carte de fidélité",
            Filter = "Image PNG|*.png",
            FileName = $"Carte_{fideliteDuClient.NumeroDeLaCarte}.png"
        };
        if (fenetreDEnregistrement.ShowDialog() != true)
            return;

        try
        {
            byte[] imagePng = DessinateurDeLaCarteDeFidelite.TransformerEnImagePng(
                DessinateurDeLaCarteDeFidelite.DessinerLaCarte(nomDuClient, fideliteDuClient));
            File.WriteAllBytes(fenetreDEnregistrement.FileName, imagePng);
        }
        catch (Exception)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, "Impossible d'écrire l'image à cet endroit. Choisissez un autre dossier.", "", theme);
            return;
        }

        FabriqueDeControles.AfficherUnMessage(messageDEtat, null, "Carte enregistrée : vous pouvez l'envoyer au client par WhatsApp.", theme);
        Process.Start(new ProcessStartInfo(fenetreDEnregistrement.FileName) { UseShellExecute = true });
    }
}
