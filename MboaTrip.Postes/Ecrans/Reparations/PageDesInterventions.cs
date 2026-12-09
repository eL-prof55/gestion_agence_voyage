using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.Reparations;
using MboaTrip.Commun.Terrain;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;

namespace MboaTrip.Postes.Ecrans.Reparations;

public class PageDesInterventions : PageDeLEspace
{
    private readonly ComboBox listeDesBus = new() { Height = 46, FontSize = 15 };
    private readonly TextBox champDiagnostic;
    private readonly ContentControl zoneDesInterventionsActives = new();
    private readonly ContentControl zoneDesInterventionsTerminees = new();
    private readonly TextBlock messageDEtat;

    public PageDesInterventions(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base(MenuDeLEspace.LibelleInterventions, theme, navigateur)
    {
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        champDiagnostic = FabriqueDeControles.ChampDeSaisie(theme);

        var formulaire = new StackPanel();
        formulaire.Children.Add(FabriqueDeControles.Texte("Nouvelle intervention", 17, theme.Texte, enGras: true));
        TextBlock aide = FabriqueDeControles.Texte("Le bus passe « En réparation » et ne peut plus partir tant que l'administrateur n'a pas validé la réparation.", 13, theme.TexteDiscret);
        aide.TextWrapping = TextWrapping.Wrap;
        aide.Margin = new Thickness(0, 4, 0, 8);
        formulaire.Children.Add(aide);
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Bus", listeDesBus, theme));
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Premier diagnostic", champDiagnostic, theme));
        Button boutonOuvrir = FabriqueDeControles.Bouton("Ouvrir l'intervention", theme, estPrincipal: true);
        boutonOuvrir.Margin = new Thickness(0, 10, 0, 0);
        boutonOuvrir.HorizontalAlignment = HorizontalAlignment.Left;
        boutonOuvrir.Click += async (expediteur, evenement) => await OuvrirUneInterventionAsync();
        formulaire.Children.Add(boutonOuvrir);

        var listes = new StackPanel();
        listes.Children.Add(CreerUnTitre("Interventions en cours"));
        listes.Children.Add(zoneDesInterventionsActives);
        listes.Children.Add(CreerUnTitre("Interventions validées (60 derniers jours)"));
        listes.Children.Add(zoneDesInterventionsTerminees);

        var grille = new Grid();
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grille.Children.Add(listes);
        Border carte = FabriqueDeControles.Carte(formulaire, theme, 20);
        carte.VerticalAlignment = VerticalAlignment.Top;
        Grid.SetColumn(carte, 2);
        grille.Children.Add(carte);

        var contenu = new StackPanel();
        contenu.Children.Add(messageDEtat);
        contenu.Children.Add(grille);
        Content = contenu;
    }

    public override async Task ChargerAsync()
    {
        ReponseDuServeur<List<BusSimple>> bus = await ClientDuTerrain.ListerLesBusAsync();
        if (bus.EstReussie)
        {
            listeDesBus.ItemsSource = bus.Resultat!.Select(unBus => new ChoixSimple(unBus.Identifiant, $"{unBus.NumeroInterne} · {unBus.TypeDeBus}")).ToList();
            listeDesBus.SelectedIndex = 0;
        }

        ReponseDuServeur<List<InterventionAffichee>> reponse = await ClientDesReparations.ListerLesInterventionsAsync();
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }
        zoneDesInterventionsActives.Content = CreerLeTableau(reponse.Resultat!.Where(intervention => intervention.Statut != StatutsDIntervention.Validee));
        zoneDesInterventionsTerminees.Content = CreerLeTableau(reponse.Resultat!.Where(intervention => intervention.Statut == StatutsDIntervention.Validee));
    }

    private UIElement CreerLeTableau(IEnumerable<InterventionAffichee> interventions)
        => FabriqueDeControles.Tableau(Theme,
            ["Ouverte le", "Bus", "Diagnostic", "Réparateur", "Coût", "Statut"],
            [1, 0.7, 2, 1.1, 0.9, 1.3],
            interventions.Select(intervention => new LigneDuTableau(
                [FormatsDAffichage.DateEtHeure(intervention.DateDOuverture), intervention.NumeroInterneDuBus, intervention.Diagnostic,
                 intervention.NomDuReparateur, FormatsDAffichage.Montant(intervention.CoutTotal), intervention.Statut],
                intervention.Statut == StatutsDIntervention.Validee ? Theme.Succes
                    : intervention.Statut == StatutsDIntervention.AValider ? Theme.Accent : Theme.Attention,
                async () => await Navigateur.OuvrirLaPageAsync(new PageDeLIntervention(intervention.Identifiant, Theme, Navigateur)))));

    private async Task OuvrirUneInterventionAsync()
    {
        if (listeDesBus.SelectedItem is not ChoixSimple busChoisi)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, "Choisissez le bus.", "", Theme);
            return;
        }
        string? erreur = await ClientDesReparations.OuvrirUneInterventionAsync(new DemandeDOuvertureDIntervention(busChoisi.Identifiant, null, champDiagnostic.Text));
        if (erreur is null)
        {
            champDiagnostic.Text = "";
            await ChargerAsync();
        }
        FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, "Intervention ouverte. Le bus est bloqué pour les départs.", Theme);
    }

    private TextBlock CreerUnTitre(string titre)
    {
        TextBlock texte = FabriqueDeControles.Texte(titre, 16, Theme.Texte, enGras: true);
        texte.Margin = new Thickness(0, 4, 0, 8);
        return texte;
    }
}
