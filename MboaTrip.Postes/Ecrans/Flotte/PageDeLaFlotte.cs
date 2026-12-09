using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MboaTrip.Commun.Flotte;
using MboaTrip.Commun.Roles;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;
using MboaTrip.Postes.Session;

namespace MboaTrip.Postes.Ecrans.Flotte;

public class PageDeLaFlotte : PageDeLEspace
{
    private const string TousLesTypes = "Tous les types";
    private const string TousLesStatuts = "Tous les statuts";

    private readonly ComboBox filtreDuType;
    private readonly ComboBox filtreDuStatut;
    private readonly TextBox champDeRecherche;
    private readonly ContentControl zoneDuTableau = new();
    private readonly TextBlock messageDEtat;
    private List<BusAffiche> tousLesBus = [];

    public PageDeLaFlotte(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base(MenuDeLEspace.LibelleFlotte, theme, navigateur)
    {
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        filtreDuType = FabriqueDeControles.ListeDeChoix(new[] { TousLesTypes }.Concat(TypesDeBus.NomsDesTypes), TousLesTypes);
        filtreDuStatut = FabriqueDeControles.ListeDeChoix(new[] { TousLesStatuts }.Concat(StatutsDuBus.TousLesStatuts), TousLesStatuts);
        champDeRecherche = FabriqueDeControles.ChampDeSaisie(theme);
        filtreDuType.SelectionChanged += (expediteur, evenement) => AfficherLeTableau();
        filtreDuStatut.SelectionChanged += (expediteur, evenement) => AfficherLeTableau();
        champDeRecherche.TextChanged += (expediteur, evenement) => AfficherLeTableau();

        var contenu = new StackPanel();
        contenu.Children.Add(CreerLaBarreDesFiltres());
        contenu.Children.Add(messageDEtat);
        contenu.Children.Add(zoneDuTableau);
        TextBlock aide = FabriqueDeControles.Texte("Cliquez sur un bus pour ouvrir son dossier complet.", 13, theme.TexteDiscret);
        aide.Margin = new Thickness(0, 10, 0, 0);
        contenu.Children.Add(aide);
        Content = contenu;
    }

    public override async Task ChargerAsync()
    {
        messageDEtat.Foreground = Theme.TexteDiscret;
        messageDEtat.Text = "Chargement de la flotte…";
        ReponseDuServeur<List<BusAffiche>> reponse = await ClientDeLaFlotte.ListerLesBusAsync();
        if (!reponse.EstReussie)
        {
            messageDEtat.Foreground = Theme.Danger;
            messageDEtat.Text = reponse.Erreur;
            return;
        }

        tousLesBus = reponse.Resultat!;
        messageDEtat.Text = $"{tousLesBus.Count} bus · {tousLesBus.Count(bus => bus.PeutEtreAffecte)} affectables.";
        AfficherLeTableau();
    }

    private UIElement CreerLaBarreDesFiltres()
    {
        var barre = new Grid { Margin = new Thickness(0, 0, 0, 6) };
        barre.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        barre.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.3, GridUnitType.Star) });
        barre.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.3, GridUnitType.Star) });
        barre.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        AjouterDansLaGrille(barre, FabriqueDeControles.ChampAvecEtiquette("Rechercher (immatriculation ou numéro interne)", champDeRecherche, Theme), 0);
        AjouterDansLaGrille(barre, FabriqueDeControles.ChampAvecEtiquette("Type de bus", filtreDuType, Theme), 1);
        AjouterDansLaGrille(barre, FabriqueDeControles.ChampAvecEtiquette("Statut", filtreDuStatut, Theme), 2);

        if (AutorisationsDeLaFlotte.LeRoleEstDansLaListe(SessionDuPoste.Role, AutorisationsDeLaFlotte.RolesQuiPeuventGererLesBus))
        {
            Button boutonAjouter = FabriqueDeControles.Bouton("+  Ajouter un bus", Theme, estPrincipal: true);
            boutonAjouter.VerticalAlignment = VerticalAlignment.Bottom;
            boutonAjouter.Margin = new Thickness(0, 0, 0, 14);
            boutonAjouter.Click += async (expediteur, evenement) => await Navigateur.OuvrirLaPageAsync(new PageDAjoutDUnBus(Theme, Navigateur));
            AjouterDansLaGrille(barre, boutonAjouter, 3);
        }
        return barre;
    }

    private static void AjouterDansLaGrille(Grid grille, UIElement element, int colonne)
    {
        if (element is FrameworkElement elementAvecMarge && colonne < 3)
            elementAvecMarge.Margin = new Thickness(0, 0, 14, 0);
        Grid.SetColumn(element, colonne);
        grille.Children.Add(element);
    }

    private void AfficherLeTableau()
    {
        string typeChoisi = filtreDuType.SelectedItem as string ?? TousLesTypes;
        string statutChoisi = filtreDuStatut.SelectedItem as string ?? TousLesStatuts;
        string recherche = champDeRecherche.Text.Trim().ToUpperInvariant();

        IEnumerable<BusAffiche> busFiltres = tousLesBus
            .Where(bus => typeChoisi == TousLesTypes || bus.TypeDeBus == typeChoisi)
            .Where(bus => statutChoisi == TousLesStatuts || bus.Statut == statutChoisi)
            .Where(bus => recherche.Length == 0
                || bus.Immatriculation.Contains(recherche)
                || bus.NumeroInterne.Contains(recherche));

        zoneDuTableau.Content = FabriqueDeControles.Tableau(
            Theme,
            ["N° interne", "Immatriculation", "Type", "Places", "Kilométrage", "État", "Statut", "Santé"],
            [1, 1.3, 1.2, 0.7, 1.1, 1, 1.1, 1.6],
            busFiltres.Select(bus => new LigneDuTableau(
                [
                    bus.NumeroInterne,
                    bus.Immatriculation,
                    bus.TypeDeBus,
                    bus.CapaciteReelle.ToString(),
                    FormatsDAffichage.Kilometrage(bus.Kilometrage),
                    bus.EtatMecanique,
                    bus.Statut,
                    TexteDeLaSante(bus)
                ],
                CouleurDeLaSante(bus),
                () => _ = Navigateur.OuvrirLaPageAsync(new PageDuDossierDuBus(bus.Identifiant, bus.NumeroInterne, Theme, Navigateur)))));
    }

    private static string TexteDeLaSante(BusAffiche bus)
    {
        string affectation = bus.PeutEtreAffecte ? "Affectable" : "Non affectable";
        if (bus.NombreDAlertesCritiques > 0)
            return $"{affectation} · {bus.NombreDAlertesCritiques} critique(s)";
        if (bus.NombreDAlertesAttention > 0)
            return $"{affectation} · {bus.NombreDAlertesAttention} à surveiller";
        return affectation;
    }

    private Brush CouleurDeLaSante(BusAffiche bus)
    {
        if (!bus.PeutEtreAffecte || bus.NombreDAlertesCritiques > 0)
            return Theme.Danger;
        return bus.NombreDAlertesAttention > 0 ? Theme.Attention : Theme.Succes;
    }
}
