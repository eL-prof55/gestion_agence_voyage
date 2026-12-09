using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MboaTrip.Commun.Comptes;
using MboaTrip.Commun.Roles;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;

namespace MboaTrip.Postes.Ecrans.Personnel;

public class PageDuPersonnel : PageDeLEspace
{
    private const string TousLesRoles = "Tous les rôles";
    private const string TousLesStatuts = "Tous les statuts";

    private readonly ComboBox filtreDuRole;
    private readonly ComboBox filtreDuStatut;
    private readonly TextBox champDeRecherche;
    private readonly ContentControl zoneDuTableau = new();
    private readonly TextBlock messageDEtat;
    private List<CompteAffiche> tousLesComptes = [];

    public PageDuPersonnel(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base(MenuDeLEspace.LibellePersonnel, theme, navigateur)
    {
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        filtreDuRole = FabriqueDeControles.ListeDeChoix(new[] { TousLesRoles }.Concat(NomsDesRoles.TousLesRoles), TousLesRoles);
        filtreDuStatut = FabriqueDeControles.ListeDeChoix(
            [TousLesStatuts, StatutsDuCompte.EnAttenteDeValidation, StatutsDuCompte.Actif, StatutsDuCompte.Desactive], TousLesStatuts);
        champDeRecherche = FabriqueDeControles.ChampDeSaisie(theme);
        filtreDuRole.SelectionChanged += (expediteur, evenement) => AfficherLeTableau();
        filtreDuStatut.SelectionChanged += (expediteur, evenement) => AfficherLeTableau();
        champDeRecherche.TextChanged += (expediteur, evenement) => AfficherLeTableau();

        var barre = new Grid { Margin = new Thickness(0, 0, 0, 6) };
        barre.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        barre.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.3, GridUnitType.Star) });
        barre.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.3, GridUnitType.Star) });
        barre.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        AjouterDansLaBarre(barre, FabriqueDeControles.ChampAvecEtiquette("Rechercher (nom ou téléphone)", champDeRecherche, theme), 0);
        AjouterDansLaBarre(barre, FabriqueDeControles.ChampAvecEtiquette("Rôle", filtreDuRole, theme), 1);
        AjouterDansLaBarre(barre, FabriqueDeControles.ChampAvecEtiquette("Statut du compte", filtreDuStatut, theme), 2);
        Button boutonCreer = FabriqueDeControles.Bouton("+  Créer un compte", theme, estPrincipal: true);
        boutonCreer.VerticalAlignment = VerticalAlignment.Bottom;
        boutonCreer.Margin = new Thickness(0, 0, 0, 14);
        boutonCreer.Click += async (expediteur, evenement) => await Navigateur.OuvrirLaPageAsync(new PageDeCreationDeCompte(Theme, Navigateur));
        Grid.SetColumn(boutonCreer, 3);
        barre.Children.Add(boutonCreer);

        var contenu = new StackPanel();
        contenu.Children.Add(barre);
        contenu.Children.Add(messageDEtat);
        contenu.Children.Add(zoneDuTableau);
        Content = contenu;
    }

    private static void AjouterDansLaBarre(Grid barre, FrameworkElement element, int colonne)
    {
        element.Margin = new Thickness(0, 0, 14, 0);
        Grid.SetColumn(element, colonne);
        barre.Children.Add(element);
    }

    public override async Task ChargerAsync()
    {
        ReponseDuServeur<List<CompteAffiche>> reponse = await ClientDuPersonnel.ListerLesComptesAsync();
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }

        tousLesComptes = reponse.Resultat!;
        int nombreEnAttente = tousLesComptes.Count(compte => compte.Statut == StatutsDuCompte.EnAttenteDeValidation);
        messageDEtat.Foreground = nombreEnAttente > 0 ? Theme.Attention : Theme.TexteDiscret;
        messageDEtat.Text = nombreEnAttente > 0
            ? $"{nombreEnAttente} demande(s) de compte chauffeur attendent votre validation. Cliquez dessus pour valider."
            : $"{tousLesComptes.Count} employé(s). Cliquez sur un employé pour ouvrir sa fiche.";
        AfficherLeTableau();
    }

    private void AfficherLeTableau()
    {
        string roleChoisi = filtreDuRole.SelectedItem as string ?? TousLesRoles;
        string statutChoisi = filtreDuStatut.SelectedItem as string ?? TousLesStatuts;
        string recherche = champDeRecherche.Text.Trim().ToUpperInvariant();

        IEnumerable<CompteAffiche> comptesFiltres = tousLesComptes
            .Where(compte => roleChoisi == TousLesRoles || compte.Role == roleChoisi)
            .Where(compte => statutChoisi == TousLesStatuts || compte.Statut == statutChoisi)
            .Where(compte => recherche.Length == 0
                || compte.NomComplet.ToUpperInvariant().Contains(recherche)
                || compte.Telephone.Contains(recherche))
            .OrderBy(compte => compte.Statut == StatutsDuCompte.EnAttenteDeValidation ? 0 : 1)
            .ThenBy(compte => compte.Role)
            .ThenBy(compte => compte.NomComplet);

        zoneDuTableau.Content = FabriqueDeControles.Tableau(
            Theme,
            ["Nom", "Téléphone (identifiant)", "Rôle", "Compte créé le", "Statut"],
            [2, 1.4, 1.2, 1.1, 1.6],
            comptesFiltres.Select(compte => new LigneDuTableau(
                [compte.NomComplet, compte.Telephone, compte.Role, FormatsDAffichage.Date(compte.DateDeCreation), compte.Statut],
                CouleurDuStatut(compte.Statut),
                () => _ = Navigateur.OuvrirLaPageAsync(new PageDeLaFicheDEmploye(compte.Identifiant, compte.NomComplet, Theme, Navigateur)))));
    }

    private Brush CouleurDuStatut(string statut) => statut switch
    {
        StatutsDuCompte.Actif => Theme.Succes,
        StatutsDuCompte.EnAttenteDeValidation => Theme.Attention,
        _ => Theme.Danger
    };
}
