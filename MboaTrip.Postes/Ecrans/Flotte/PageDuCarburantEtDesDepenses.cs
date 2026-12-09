using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.Flotte;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;

namespace MboaTrip.Postes.Ecrans.Flotte;

public class PageDuCarburantEtDesDepenses : PageDeLEspace
{
    private const string ToutesLesCategories = "Toutes les catégories";
    private const string CeMois = "Ce mois";
    private const string TrenteDerniersJours = "30 derniers jours";
    private const string TroisDerniersMois = "3 derniers mois";

    private readonly ComboBox listeDesBus = new() { Height = 46, FontSize = 15 };
    private readonly ComboBox listeDesCategories;
    private readonly TextBox champMontant;
    private readonly DatePicker champDate;
    private readonly TextBox champKilometrage;
    private readonly TextBox champDescription;
    private readonly ComboBox filtreDeLaPeriode;
    private readonly ComboBox filtreDeLaCategorie;
    private readonly WrapPanel zoneDesTotaux = new();
    private readonly ContentControl zoneDuTableau = new();
    private readonly TextBlock messageDEtat;
    private List<DepenseDeLaFlotte> depenses = [];

    public PageDuCarburantEtDesDepenses(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base(MenuDeLEspace.LibelleCarburantEtDepenses, theme, navigateur)
    {
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        listeDesCategories = FabriqueDeControles.ListeDeChoix(CategoriesDeDepense.ToutesLesCategories, CategoriesDeDepense.Carburant);
        champMontant = FabriqueDeControles.ChampDeSaisie(theme);
        champDate = FabriqueDeControles.ChampDeDate(DateTime.Today);
        champKilometrage = FabriqueDeControles.ChampDeSaisie(theme);
        champDescription = FabriqueDeControles.ChampDeSaisie(theme);
        filtreDeLaPeriode = FabriqueDeControles.ListeDeChoix([CeMois, TrenteDerniersJours, TroisDerniersMois], CeMois);
        filtreDeLaCategorie = FabriqueDeControles.ListeDeChoix(new[] { ToutesLesCategories }.Concat(CategoriesDeDepense.ToutesLesCategories), ToutesLesCategories);
        filtreDeLaPeriode.SelectionChanged += async (expediteur, evenement) => await ChargerLesDepensesAsync();
        filtreDeLaCategorie.SelectionChanged += (expediteur, evenement) => AfficherLesDepenses();

        Button boutonEnregistrer = FabriqueDeControles.Bouton("Enregistrer", theme, estPrincipal: true);
        boutonEnregistrer.Click += async (expediteur, evenement) => await EnregistrerLaDepenseAsync();

        var formulaire = new StackPanel();
        formulaire.Children.Add(FabriqueDeControles.Texte("Nouveau plein ou nouvelle dépense", 17, theme.Texte, enGras: true));
        TextBlock aide = FabriqueDeControles.Texte("Pour un plein : catégorie Carburant, montant payé à la station, kilométrage du compteur et litres dans la description.", 13, theme.TexteDiscret);
        aide.TextWrapping = TextWrapping.Wrap;
        aide.Margin = new Thickness(0, 4, 0, 10);
        formulaire.Children.Add(aide);
        formulaire.Children.Add(LigneDeFormulaireDeLaFlotte.Creer(theme,
            ("Bus", listeDesBus, 1.3),
            ("Catégorie", listeDesCategories, 1.1),
            ("Montant (FCFA)", champMontant, 1),
            ("Date", champDate, 1)));
        formulaire.Children.Add(LigneDeFormulaireDeLaFlotte.Creer(theme,
            ("Km au compteur (facultatif)", champKilometrage, 1),
            ("Description (station, litres, facture…)", champDescription, 2.4),
            ("", boutonEnregistrer, 0.8)));

        var filtres = LigneDeFormulaireDeLaFlotte.Creer(theme, ("Période", filtreDeLaPeriode, 1), ("Catégorie", filtreDeLaCategorie, 1), ("", new ContentControl(), 2));
        zoneDesTotaux.Margin = new Thickness(0, 4, 0, 8);

        var contenu = new StackPanel();
        contenu.Children.Add(messageDEtat);
        Border carteDuFormulaire = FabriqueDeControles.Carte(formulaire, theme);
        carteDuFormulaire.Margin = new Thickness(0, 0, 0, 16);
        contenu.Children.Add(carteDuFormulaire);
        contenu.Children.Add(filtres);
        contenu.Children.Add(zoneDesTotaux);
        contenu.Children.Add(zoneDuTableau);
        Content = contenu;
    }

    public override async Task ChargerAsync()
    {
        ReponseDuServeur<List<BusAffiche>> bus = await ClientDeLaFlotte.ListerLesBusAsync();
        if (bus.EstReussie)
        {
            listeDesBus.ItemsSource = bus.Resultat!
                .OrderBy(unBus => unBus.NumeroInterne)
                .Select(unBus => new ChoixSimple(unBus.Identifiant, $"{unBus.NumeroInterne} · {unBus.TypeDeBus}"))
                .ToList();
            if (bus.Resultat.Count > 0)
                listeDesBus.SelectedIndex = 0;
        }
        await ChargerLesDepensesAsync();
    }

    private DateTime DebutDeLaPeriode() => (filtreDeLaPeriode.SelectedItem as string) switch
    {
        TrenteDerniersJours => DateTime.Today.AddDays(-30),
        TroisDerniersMois => DateTime.Today.AddMonths(-3),
        _ => new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1)
    };

    private async Task ChargerLesDepensesAsync()
    {
        ReponseDuServeur<List<DepenseDeLaFlotte>> reponse = await ClientDeLaFlotte.ListerLesDepensesDeLaFlotteAsync(DebutDeLaPeriode());
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }
        depenses = reponse.Resultat!;
        AfficherLesDepenses();
    }

    private void AfficherLesDepenses()
    {
        string categorieChoisie = filtreDeLaCategorie.SelectedItem as string ?? ToutesLesCategories;
        List<DepenseDeLaFlotte> depensesAffichees = categorieChoisie == ToutesLesCategories
            ? depenses
            : depenses.Where(depense => depense.Categorie == categorieChoisie).ToList();

        zoneDesTotaux.Children.Clear();
        zoneDesTotaux.Children.Add(Total("Carburant", depenses.Where(depense => depense.Categorie == CategoriesDeDepense.Carburant).Sum(depense => depense.Montant), Theme.Accent));
        zoneDesTotaux.Children.Add(Total("Toutes les dépenses", depenses.Sum(depense => depense.Montant), Theme.Texte));
        zoneDesTotaux.Children.Add(Total("Lignes affichées", depensesAffichees.Sum(depense => depense.Montant), Theme.TexteDiscret));

        zoneDuTableau.Content = depensesAffichees.Count == 0
            ? FabriqueDeControles.Texte("Aucune dépense sur cette période.", 14, Theme.TexteDiscret)
            : FabriqueDeControles.Tableau(
                Theme,
                ["Date", "Bus", "Catégorie", "Description", "Km", "Saisie par", "Montant"],
                [0.9, 0.8, 1, 2.2, 0.8, 1.3, 1.1],
                depensesAffichees.Select(depense => new LigneDuTableau(
                    [
                        FormatsDAffichage.Date(depense.DateDeLaDepense),
                        depense.NumeroInterneDuBus,
                        depense.Categorie,
                        depense.Description == "" ? "—" : depense.Description,
                        depense.KilometrageAuCompteur is int kilometrage ? FormatsDAffichage.Kilometrage(kilometrage) : "—",
                        depense.EnregistreePar,
                        FormatsDAffichage.Montant(depense.Montant)
                    ],
                    depense.Categorie == CategoriesDeDepense.Carburant ? Theme.Accent : Theme.Texte)));
    }

    private Border Total(string libelle, decimal montant, System.Windows.Media.Brush couleur)
    {
        var contenu = new StackPanel();
        contenu.Children.Add(FabriqueDeControles.Texte(libelle, 13, Theme.TexteDiscret));
        contenu.Children.Add(FabriqueDeControles.Texte(FormatsDAffichage.Montant(montant), 22, couleur, enGras: true));
        Border carte = FabriqueDeControles.Carte(contenu, Theme, 14);
        carte.Width = 230;
        carte.Margin = new Thickness(0, 0, 12, 8);
        return carte;
    }

    private async Task EnregistrerLaDepenseAsync()
    {
        if (listeDesBus.SelectedItem is not ChoixSimple busChoisi)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, "Choisissez le bus.", "", Theme);
            return;
        }
        if (!FormatsDAffichage.LireUnMontant(champMontant.Text, out decimal montant))
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, "Le montant doit être un nombre (exemple : 45000).", "", Theme);
            return;
        }
        int? kilometrageAuCompteur = FormatsDAffichage.LireUnEntier(champKilometrage.Text, out int kilometrage) ? kilometrage : null;
        var demande = new DemandeDeDepense(listeDesCategories.SelectedItem as string ?? "", montant,
            champDate.SelectedDate ?? DateTime.Today, champDescription.Text, kilometrageAuCompteur);

        string? erreur = await ClientDeLaFlotte.AjouterUneDepenseAsync(busChoisi.Identifiant, demande);
        if (erreur is null)
        {
            champMontant.Text = "";
            champKilometrage.Text = "";
            champDescription.Text = "";
            await ChargerLesDepensesAsync();
        }
        FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, "Dépense enregistrée.", Theme);
    }
}
