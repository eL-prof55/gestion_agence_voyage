using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.Departs;
using MboaTrip.Commun.Flotte;
using MboaTrip.Commun.Planning;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;

namespace MboaTrip.Postes.Ecrans.Departs;

public class PageDeCreationDUnDepart : PageDeLEspace
{
    private const string TousLesTypesDeBus = "Peu importe";
    private const int ChoixAutomatique = 0;
    private const int AucuneHotesse = -1;

    private readonly ComboBox listeDesTrajets = FabriqueDeControles.ListeDeChoix([]);
    private readonly DatePicker champDate;
    private readonly TextBox champHeure;
    private readonly ComboBox listeTypeDeBus;
    private readonly TextBox champTarifNormal;
    private readonly TextBox champTarifVip;
    private readonly ComboBox listeDesBus = FabriqueDeControles.ListeDeChoix([]);
    private readonly ComboBox listeDesChauffeurs = FabriqueDeControles.ListeDeChoix([]);
    private readonly ComboBox listeDesHotesses = FabriqueDeControles.ListeDeChoix([]);
    private readonly TextBlock resumeDuTrajet;
    private readonly TextBlock messageDEtat;
    private readonly Button boutonProgrammer;
    private List<TrajetAffiche> trajets = [];

    public PageDeCreationDUnDepart(DateTime jourPropose, ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base("Programmer un départ", theme, navigateur)
    {
        champDate = FabriqueDeControles.ChampDeDate(jourPropose < DateTime.Today ? DateTime.Today : jourPropose);
        champHeure = FabriqueDeControles.ChampDeSaisie(theme);
        champHeure.Text = "07:00";
        listeTypeDeBus = FabriqueDeControles.ListeDeChoix(new[] { TousLesTypesDeBus }.Concat(TypesDeBus.NomsDesTypes), TousLesTypesDeBus);
        champTarifNormal = FabriqueDeControles.ChampDeSaisie(theme);
        champTarifVip = FabriqueDeControles.ChampDeSaisie(theme);
        resumeDuTrajet = FabriqueDeControles.Texte("", 14, theme.TexteDiscret);
        resumeDuTrajet.Margin = new Thickness(0, 0, 0, 10);
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        RemplirAvecLeChoixAutomatique();
        listeDesTrajets.SelectionChanged += (expediteur, evenement) => QuandLeTrajetChange();
        champDate.SelectedDateChanged += (expediteur, evenement) => RemplirAvecLeChoixAutomatique();
        champHeure.TextChanged += (expediteur, evenement) => RemplirAvecLeChoixAutomatique();
        listeTypeDeBus.SelectionChanged += (expediteur, evenement) => RemplirAvecLeChoixAutomatique();

        var contenu = new StackPanel { MaxWidth = 1000, HorizontalAlignment = HorizontalAlignment.Left };

        var blocDuTrajet = new StackPanel();
        blocDuTrajet.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Trajet (destination)", listeDesTrajets, theme));
        blocDuTrajet.Children.Add(resumeDuTrajet);
        blocDuTrajet.Children.Add(LigneDeChamps(("Date du départ", champDate), ("Heure du départ (ex. 07:00)", champHeure), ("Type de bus souhaité", listeTypeDeBus)));
        blocDuTrajet.Children.Add(LigneDeChamps(("Tarif normal (FCFA)", champTarifNormal), ("Tarif VIP (FCFA)", champTarifVip), ("", new Border())));
        contenu.Children.Add(Carte("1. Le trajet, l'heure et les tarifs", blocDuTrajet));

        var blocDeLEquipe = new StackPanel();
        TextBlock aide = FabriqueDeControles.Texte(
            "Laissez « Smart Planning choisit » : il prend le premier bus, chauffeur et hôtesse disponibles (repos, permis, Bus Health). Pour choisir vous-même, cliquez sur « Voir les propositions ».",
            13, theme.TexteDiscret);
        aide.Margin = new Thickness(0, 0, 0, 10);
        blocDeLEquipe.Children.Add(aide);
        blocDeLEquipe.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Bus", listeDesBus, theme));
        blocDeLEquipe.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Chauffeur", listeDesChauffeurs, theme));
        blocDeLEquipe.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Hôtesse", listeDesHotesses, theme));
        Button boutonPropositions = FabriqueDeControles.Bouton("Voir les propositions de Smart Planning", theme, estPrincipal: false);
        boutonPropositions.HorizontalAlignment = HorizontalAlignment.Left;
        boutonPropositions.Click += async (expediteur, evenement) => await ChargerLesPropositionsAsync();
        blocDeLEquipe.Children.Add(boutonPropositions);
        contenu.Children.Add(Carte("2. Le bus et l'équipage", blocDeLEquipe));

        contenu.Children.Add(messageDEtat);
        var boutons = new StackPanel { Orientation = Orientation.Horizontal };
        boutonProgrammer = FabriqueDeControles.Bouton("Programmer le départ", theme, estPrincipal: true);
        boutonProgrammer.Click += async (expediteur, evenement) => await ProgrammerLeDepartAsync();
        Button boutonAnnuler = FabriqueDeControles.Bouton("Annuler", theme, estPrincipal: false);
        boutonAnnuler.Margin = new Thickness(12, 0, 0, 0);
        boutonAnnuler.Click += async (expediteur, evenement) => await Navigateur.RevenirALaPagePrecedenteAsync();
        boutons.Children.Add(boutonProgrammer);
        boutons.Children.Add(boutonAnnuler);
        contenu.Children.Add(boutons);
        Content = contenu;
    }

    public override async Task ChargerAsync()
    {
        ReponseDuServeur<List<TrajetAffiche>> reponse = await ClientDesDeparts.ListerLesTrajetsAsync(seulementActifs: true);
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }
        trajets = reponse.Resultat!;
        listeDesTrajets.Items.Clear();
        foreach (TrajetAffiche trajet in trajets)
            listeDesTrajets.Items.Add(new ChoixAffiche(trajet.Identifiant, $"{trajet.Nom} · {trajet.DureeAffichee}", true));
        if (listeDesTrajets.Items.Count > 0)
            listeDesTrajets.SelectedIndex = 0;
        else
            FabriqueDeControles.AfficherUnMessage(messageDEtat, "Aucun trajet actif : ajoutez d'abord un trajet dans « Trajets et tarifs ».", "", Theme);
    }

    private TrajetAffiche? TrajetChoisi
        => listeDesTrajets.SelectedItem is ChoixAffiche choix ? trajets.FirstOrDefault(trajet => trajet.Identifiant == choix.Identifiant) : null;

    private void QuandLeTrajetChange()
    {
        if (TrajetChoisi is not TrajetAffiche trajet)
            return;
        champTarifNormal.Text = trajet.TarifNormal.ToString("0");
        champTarifVip.Text = trajet.TarifVip.ToString("0");
        string escales = trajet.Escales.Count == 0 ? "sans escale" : $"escale(s) : {string.Join(", ", trajet.Escales)}";
        resumeDuTrajet.Text = $"{trajet.DistanceEnKilometres} km · durée {trajet.DureeAffichee} · {escales}";
        RemplirAvecLeChoixAutomatique();
    }

    private void RemplirAvecLeChoixAutomatique()
    {
        RemplirLaListe(listeDesBus, [new ChoixAffiche(ChoixAutomatique, "Smart Planning choisit le bus", true)]);
        RemplirLaListe(listeDesChauffeurs, [new ChoixAffiche(ChoixAutomatique, "Smart Planning choisit le chauffeur", true)]);
        RemplirLaListe(listeDesHotesses, [new ChoixAffiche(ChoixAutomatique, "Smart Planning choisit l'hôtesse", true), new ChoixAffiche(AucuneHotesse, "Sans hôtesse", true)]);
    }

    private static void RemplirLaListe(ComboBox liste, IEnumerable<ChoixAffiche> choix)
    {
        liste.Items.Clear();
        foreach (ChoixAffiche unChoix in choix)
            liste.Items.Add(unChoix);
        liste.SelectedIndex = 0;
    }

    private bool LireLHeureDeDepart(out DateTime heureDeDepart)
    {
        heureDeDepart = DateTime.MinValue;
        if (champDate.SelectedDate is not DateTime date || !FormatsDAffichage.LireUneHeure(champHeure.Text, out TimeSpan heure))
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, "Choisissez la date et écrivez l'heure sous la forme 07:00.", "", Theme);
            return false;
        }
        heureDeDepart = date.Date + heure;
        return true;
    }

    private string TypeDeBusChoisi => listeTypeDeBus.SelectedItem as string is string type && type != TousLesTypesDeBus ? type : "";

    private async Task ChargerLesPropositionsAsync()
    {
        if (TrajetChoisi is not TrajetAffiche trajet || !LireLHeureDeDepart(out DateTime heureDeDepart))
            return;

        ReponseDuServeur<SuggestionsDePlanning> reponse = await ClientDuPlanning.ProposerDesSuggestionsAsync(
            heureDeDepart, heureDeDepart.AddMinutes(trajet.DureeEstimeeEnMinutes), TypeDeBusChoisi);
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }

        SuggestionsDePlanning suggestions = reponse.Resultat!;
        RemplirLaListe(listeDesBus, new[] { new ChoixAffiche(ChoixAutomatique, "Smart Planning choisit le bus", true) }
            .Concat(suggestions.Bus.Select(bus => new ChoixAffiche(bus.Identifiant, $"{bus.NumeroInterne} · {bus.TypeDeBus} {bus.CapaciteReelle} places · {bus.Explication}", bus.EstDisponible))));
        RemplirLaListe(listeDesChauffeurs, new[] { new ChoixAffiche(ChoixAutomatique, "Smart Planning choisit le chauffeur", true) }
            .Concat(suggestions.Chauffeurs.Select(chauffeur => new ChoixAffiche(chauffeur.Identifiant, $"{chauffeur.NomComplet} · {chauffeur.Explication}", chauffeur.EstDisponible))));
        RemplirLaListe(listeDesHotesses, new[] { new ChoixAffiche(ChoixAutomatique, "Smart Planning choisit l'hôtesse", true), new ChoixAffiche(AucuneHotesse, "Sans hôtesse", true) }
            .Concat(suggestions.Hotesses.Select(hotesse => new ChoixAffiche(hotesse.Identifiant, $"{hotesse.NomComplet} · {hotesse.Explication}", hotesse.EstDisponible))));
        FabriqueDeControles.AfficherUnMessage(messageDEtat, null,
            $"{suggestions.Bus.Count(bus => bus.EstDisponible)} bus et {suggestions.Chauffeurs.Count(chauffeur => chauffeur.EstDisponible)} chauffeur(s) disponibles.", Theme);
    }

    private async Task ProgrammerLeDepartAsync()
    {
        if (TrajetChoisi is not TrajetAffiche trajet || !LireLHeureDeDepart(out DateTime heureDeDepart))
            return;
        if (!FormatsDAffichage.LireUnMontant(champTarifNormal.Text, out decimal tarifNormal) || !FormatsDAffichage.LireUnMontant(champTarifVip.Text, out decimal tarifVip))
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, "Les tarifs doivent être des nombres (exemple : 6000).", "", Theme);
            return;
        }

        int bus = (listeDesBus.SelectedItem as ChoixAffiche)?.Identifiant ?? ChoixAutomatique;
        int chauffeur = (listeDesChauffeurs.SelectedItem as ChoixAffiche)?.Identifiant ?? ChoixAutomatique;
        int hotesse = (listeDesHotesses.SelectedItem as ChoixAffiche)?.Identifiant ?? ChoixAutomatique;
        var demande = new DemandeDeDepart(
            trajet.Identifiant,
            heureDeDepart,
            TypeDeBusChoisi,
            bus == ChoixAutomatique ? null : bus,
            chauffeur == ChoixAutomatique ? null : chauffeur,
            hotesse is ChoixAutomatique or AucuneHotesse ? null : hotesse,
            hotesse == AucuneHotesse,
            tarifNormal,
            tarifVip);

        boutonProgrammer.IsEnabled = false;
        ReponseDuServeur<ResultatDeCreationDeDepart> reponse = await ClientDesDeparts.CreerUnDepartAsync(demande);
        boutonProgrammer.IsEnabled = true;
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }

        ResultatDeCreationDeDepart resultat = reponse.Resultat!;
        if (!resultat.EstReussi || resultat.IdentifiantDuDepart is not int identifiantDuDepart)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, resultat.Message, "", Theme);
            return;
        }

        MessageBox.Show(resultat.Message, "MboaTrip · Départ programmé", MessageBoxButton.OK, MessageBoxImage.Information);
        await Navigateur.RevenirALaPagePrecedenteAsync();
        await Navigateur.OuvrirLaPageAsync(new PageDuDepart(identifiantDuDepart, resultat.NumeroDuDepart, Theme, Navigateur));
    }

    private Grid LigneDeChamps(params (string Etiquette, FrameworkElement Champ)[] champs)
    {
        var ligne = new Grid();
        for (int position = 0; position < champs.Length; position++)
        {
            ligne.ColumnDefinitions.Add(new ColumnDefinition());
            FrameworkElement element = champs[position].Champ is Control controle
                ? FabriqueDeControles.ChampAvecEtiquette(champs[position].Etiquette, controle, Theme)
                : champs[position].Champ;
            element.Margin = new Thickness(0, 0, position < champs.Length - 1 ? 14 : 0, 0);
            Grid.SetColumn(element, position);
            ligne.Children.Add(element);
        }
        return ligne;
    }

    private Border Carte(string titre, UIElement contenuDeLaCarte)
    {
        var bloc = new StackPanel();
        TextBlock texteDuTitre = FabriqueDeControles.Texte(titre, 17, Theme.Texte, enGras: true);
        texteDuTitre.Margin = new Thickness(0, 0, 0, 12);
        bloc.Children.Add(texteDuTitre);
        bloc.Children.Add(contenuDeLaCarte);
        Border carte = FabriqueDeControles.Carte(bloc, Theme, 22);
        carte.Margin = new Thickness(0, 0, 0, 16);
        return carte;
    }
}
