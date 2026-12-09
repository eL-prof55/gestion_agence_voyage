using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.Exports;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Exports;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;
using Microsoft.Win32;

namespace MboaTrip.Postes.Ecrans.Exports;

public class PageDeLExportDesVentes : PageDeLEspace
{
    private readonly DatePicker champDuJour;
    private readonly WrapPanel zoneDesTotaux = new() { Margin = new Thickness(0, 14, 0, 8) };
    private readonly ContentControl zoneDuTableau = new();
    private readonly Button boutonExporter;
    private readonly TextBlock messageDEtat;
    private List<LigneDeVente> ventesAffichees = [];

    public PageDeLExportDesVentes(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base(MenuDeLEspace.LibelleExportDesVentes, theme, navigateur)
    {
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        champDuJour = FabriqueDeControles.ChampDeDate(DateTime.Today);
        champDuJour.Width = 200;
        champDuJour.SelectedDateChanged += async (expediteur, evenement) => await ChargerLesVentesAsync();

        boutonExporter = FabriqueDeControles.Bouton("📊 Exporter pour Excel", theme, estPrincipal: true);
        boutonExporter.Margin = new Thickness(14, 0, 0, 0);
        boutonExporter.VerticalAlignment = VerticalAlignment.Bottom;
        boutonExporter.Click += (expediteur, evenement) => ExporterLesVentes();

        var ligneDuHaut = new StackPanel { Orientation = Orientation.Horizontal };
        ligneDuHaut.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Jour des ventes", champDuJour, theme));
        ligneDuHaut.Children.Add(boutonExporter);

        TextBlock aide = FabriqueDeControles.Texte(
            "Le fichier s'ouvre dans Excel (colonnes séparées par des points-virgules, accents conservés). La caissière n'exporte que ses propres ventes.",
            13, theme.TexteDiscret);
        aide.TextWrapping = TextWrapping.Wrap;
        aide.Margin = new Thickness(0, 10, 0, 0);

        var contenu = new StackPanel();
        contenu.Children.Add(messageDEtat);
        contenu.Children.Add(ligneDuHaut);
        contenu.Children.Add(aide);
        contenu.Children.Add(zoneDesTotaux);
        contenu.Children.Add(zoneDuTableau);
        Content = contenu;
    }

    public override Task ChargerAsync() => ChargerLesVentesAsync();

    private async Task ChargerLesVentesAsync()
    {
        DateTime jour = champDuJour.SelectedDate ?? DateTime.Today;
        ReponseDuServeur<List<LigneDeVente>> reponse = await ClientDesExports.ListerLesVentesDuJourAsync(jour);
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }
        ventesAffichees = reponse.Resultat!;
        AfficherLesVentes();
    }

    private void AfficherLesVentes()
    {
        boutonExporter.IsEnabled = ventesAffichees.Count > 0;
        zoneDesTotaux.Children.Clear();
        zoneDesTotaux.Children.Add(Total("Billets vendus", ventesAffichees.Count.ToString(), Theme.Texte));
        zoneDesTotaux.Children.Add(Total("Montant des billets", FormatsDAffichage.Montant(ventesAffichees.Sum(vente => vente.PrixDuBillet + vente.FraisDesBagages)), Theme.Accent));
        zoneDesTotaux.Children.Add(Total("Montant encaissé", FormatsDAffichage.Montant(ventesAffichees.Sum(vente => vente.MontantPaye)), Theme.Succes));

        zoneDuTableau.Content = ventesAffichees.Count == 0
            ? FabriqueDeControles.Texte("Aucune vente ce jour-là.", 14, Theme.TexteDiscret)
            : FabriqueDeControles.Tableau(
                Theme,
                ["Heure", "Billet", "Client", "Trajet", "Bus", "Classe", "Siège", "Payé", "Vendu par"],
                [0.6, 1.1, 1.4, 1.4, 0.7, 0.7, 0.5, 0.9, 1.1],
                ventesAffichees.Select(vente => new LigneDuTableau(
                    [
                        vente.DateDeVente.ToString("HH:mm"),
                        vente.NumeroDuBillet,
                        vente.NomDuClient,
                        vente.Trajet,
                        vente.NumeroDuBus,
                        vente.Classe,
                        vente.NumeroDeSiege.ToString(),
                        FormatsDAffichage.Montant(vente.MontantPaye),
                        vente.VenduPar
                    ],
                    Theme.Texte)));
    }

    private Border Total(string libelle, string valeur, System.Windows.Media.Brush couleur)
    {
        var contenu = new StackPanel();
        contenu.Children.Add(FabriqueDeControles.Texte(libelle, 13, Theme.TexteDiscret));
        contenu.Children.Add(FabriqueDeControles.Texte(valeur, 22, couleur, enGras: true));
        Border carte = FabriqueDeControles.Carte(contenu, Theme, 14);
        carte.Width = 230;
        carte.Margin = new Thickness(0, 0, 12, 8);
        return carte;
    }

    private void ExporterLesVentes()
    {
        DateTime jour = champDuJour.SelectedDate ?? DateTime.Today;
        var fenetreDEnregistrement = new SaveFileDialog
        {
            Title = "Enregistrer les ventes pour Excel",
            Filter = "Fichier Excel (CSV)|*.csv",
            FileName = $"Ventes_MboaTrip_{jour:yyyy-MM-dd}.csv"
        };
        if (fenetreDEnregistrement.ShowDialog() != true)
            return;

        try
        {
            FichierCsvPourExcel.EnregistrerLesVentes(fenetreDEnregistrement.FileName, ventesAffichees);
        }
        catch (Exception)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, "Impossible d'écrire le fichier : il est peut-être déjà ouvert dans Excel. Fermez-le et réessayez.", "", Theme);
            return;
        }

        FabriqueDeControles.AfficherUnMessage(messageDEtat, null, $"{ventesAffichees.Count} ventes exportées.", Theme);
        MessageBoxResult ouvrir = MessageBox.Show("Ouvrir le fichier dans Excel maintenant ?", "Export terminé", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (ouvrir == MessageBoxResult.Yes)
            Process.Start(new ProcessStartInfo(fenetreDEnregistrement.FileName) { UseShellExecute = true });
    }
}
