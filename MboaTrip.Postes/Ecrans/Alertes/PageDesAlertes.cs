using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MboaTrip.Commun.Alertes;
using MboaTrip.Commun.BusHealth;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;

namespace MboaTrip.Postes.Ecrans.Alertes;

public class PageDesAlertes : PageDeLEspace
{
    private readonly CheckBox caseSeulementNonTraitees;
    private readonly ContentControl zoneDuTableau = new();
    private readonly ContentControl zoneDuDetail = new();
    private readonly TextBlock messageDEtat;

    public PageDesAlertes(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base(MenuDeLEspace.LibelleAlertes, theme, navigateur)
    {
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        caseSeulementNonTraitees = new CheckBox
        {
            Content = FabriqueDeControles.Texte("Afficher seulement les alertes non traitées", 14, theme.Texte),
            IsChecked = true,
            Margin = new Thickness(0, 0, 0, 12)
        };
        caseSeulementNonTraitees.Click += async (expediteur, evenement) => await ChargerAsync();

        var grille = new Grid();
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grille.Children.Add(zoneDuTableau);
        Grid.SetColumn(zoneDuDetail, 2);
        grille.Children.Add(zoneDuDetail);

        var contenu = new StackPanel();
        contenu.Children.Add(caseSeulementNonTraitees);
        contenu.Children.Add(messageDEtat);
        contenu.Children.Add(grille);
        Content = contenu;
    }

    public override async Task ChargerAsync()
    {
        ReponseDuServeur<List<AlerteDeLAgenceAffichee>> reponse = await ClientDesAlertes.ListerLesAlertesAsync(caseSeulementNonTraitees.IsChecked == true);
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }

        zoneDuDetail.Content = null;
        zoneDuTableau.Content = FabriqueDeControles.Tableau(Theme,
            ["Date", "Catégorie", "Alerte", "Niveau"],
            [1, 0.8, 2.4, 0.8],
            reponse.Resultat!.Select(alerte => new LigneDuTableau(
                [FormatsDAffichage.DateEtHeure(alerte.DateEtHeure), alerte.Categorie, alerte.Titre, alerte.EstTraitee ? "Traitée" : alerte.Niveau],
                CouleurDeLAlerte(alerte),
                () => zoneDuDetail.Content = CreerLeDetail(alerte))));
    }

    private Brush CouleurDeLAlerte(AlerteDeLAgenceAffichee alerte)
        => alerte.EstTraitee ? Theme.Succes : alerte.Niveau == NiveauxDAlerte.Critique ? Theme.Danger : Theme.Attention;

    private UIElement CreerLeDetail(AlerteDeLAgenceAffichee alerte)
    {
        var detail = new StackPanel();
        detail.Children.Add(FabriqueDeControles.Badge(alerte.EstTraitee ? "Traitée" : alerte.Niveau, CouleurDeLAlerte(alerte), Theme.Fond));
        TextBlock titre = FabriqueDeControles.Texte(alerte.Titre, 17, Theme.Texte, enGras: true);
        titre.TextWrapping = TextWrapping.Wrap;
        titre.Margin = new Thickness(0, 10, 0, 6);
        detail.Children.Add(titre);
        detail.Children.Add(FabriqueDeControles.Texte($"{alerte.Categorie} · {FormatsDAffichage.DateEtHeure(alerte.DateEtHeure)}", 13, Theme.TexteDiscret));
        TextBlock message = FabriqueDeControles.Texte(alerte.Message, 14, Theme.Texte);
        message.TextWrapping = TextWrapping.Wrap;
        message.Margin = new Thickness(0, 10, 0, 10);
        detail.Children.Add(message);

        if (alerte.EstTraitee)
            detail.Children.Add(FabriqueDeControles.Texte(
                $"Traitée par {alerte.TraiteeParNom} le {FormatsDAffichage.DateEtHeure(alerte.DateDeTraitement ?? alerte.DateEtHeure)}", 13, Theme.Succes));
        else
        {
            Button boutonTraiter = FabriqueDeControles.Bouton("Marquer comme traitée", Theme, estPrincipal: true);
            boutonTraiter.HorizontalAlignment = HorizontalAlignment.Left;
            boutonTraiter.Click += async (expediteur, evenement) =>
            {
                string? erreur = await ClientDesAlertes.MarquerCommeTraiteeAsync(alerte.Identifiant);
                if (erreur is null)
                    await ChargerAsync();
                FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, "Alerte traitée.", Theme);
            };
            detail.Children.Add(boutonTraiter);
        }
        return FabriqueDeControles.Carte(detail, Theme, 20);
    }
}
