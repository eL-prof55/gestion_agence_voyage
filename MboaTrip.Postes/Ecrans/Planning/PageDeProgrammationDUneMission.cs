using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.Flotte;
using MboaTrip.Commun.Planning;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;

namespace MboaTrip.Postes.Ecrans.Planning;

public class PageDeProgrammationDUneMission : PageDeLEspace
{
    private const string TousLesTypesDeBus = "Tous les types";
    private const int AucuneHotesse = 0;

    private readonly ComboBox listeVilleDeDepart;
    private readonly ComboBox listeVilleDArrivee;
    private readonly DatePicker champDateDeDepart;
    private readonly TextBox champHeureDeDepart;
    private readonly DatePicker champDateDeRetour;
    private readonly TextBox champHeureDeRetour;
    private readonly ComboBox listeTypeDeBus;
    private readonly ComboBox listeDesChauffeurs;
    private readonly ComboBox listeDesHotesses;
    private readonly ComboBox listeDesBus;
    private readonly StackPanel zoneDesProblemes = new();
    private readonly TextBlock messageDEtat;

    public PageDeProgrammationDUneMission(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base("Programmer une mission", theme, navigateur)
    {
        DateTime demain = DateTime.Today.AddDays(1);
        listeVilleDeDepart = FabriqueDeControles.ListeDeChoix(VillesDesTrajets.ToutesLesVilles, "Douala");
        listeVilleDArrivee = FabriqueDeControles.ListeDeChoix(VillesDesTrajets.ToutesLesVilles, "Yaoundé");
        champDateDeDepart = FabriqueDeControles.ChampDeDate(demain);
        champHeureDeDepart = FabriqueDeControles.ChampDeSaisie(theme);
        champHeureDeDepart.Text = "07:00";
        champDateDeRetour = FabriqueDeControles.ChampDeDate(demain);
        champHeureDeRetour = FabriqueDeControles.ChampDeSaisie(theme);
        champHeureDeRetour.Text = "11:30";
        listeTypeDeBus = FabriqueDeControles.ListeDeChoix(new[] { TousLesTypesDeBus }.Concat(TypesDeBus.NomsDesTypes), TousLesTypesDeBus);
        listeDesChauffeurs = FabriqueDeControles.ListeDeChoix([]);
        listeDesHotesses = FabriqueDeControles.ListeDeChoix([]);
        listeDesBus = FabriqueDeControles.ListeDeChoix([]);
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        champDateDeDepart.SelectedDateChanged += (expediteur, evenement) => champDateDeRetour.SelectedDate = champDateDeDepart.SelectedDate;

        var contenu = new StackPanel { MaxWidth = 1000, HorizontalAlignment = HorizontalAlignment.Left };

        contenu.Children.Add(CarteDEtape("1. Le trajet et les horaires", CreerUneGrille(
            [("Ville de départ", listeVilleDeDepart), ("Ville d'arrivée", listeVilleDArrivee), ("Type de bus souhaité", listeTypeDeBus)],
            [("Date de départ", champDateDeDepart), ("Heure de départ (ex. 07:00)", champHeureDeDepart), ("", new Border())],
            [("Date de retour prévue", champDateDeRetour), ("Heure de retour prévue (ex. 11:30)", champHeureDeRetour), ("", new Border())]),
            "Chercher l'équipe disponible", async () => await ChercherLEquipeDisponibleAsync()));

        TextBlock aideDeLEquipe = FabriqueDeControles.Texte(
            "✓ = disponible (repos respecté, pas d'autre mission, permis valable). ✗ = Smart Planning explique pourquoi la personne ou le bus n'est pas recommandé.",
            13, theme.TexteDiscret);
        aideDeLEquipe.Margin = new Thickness(0, 0, 0, 10);
        var blocDeLEquipe = new StackPanel();
        blocDeLEquipe.Children.Add(aideDeLEquipe);
        blocDeLEquipe.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Chauffeur", listeDesChauffeurs, theme));
        blocDeLEquipe.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Hôtesse", listeDesHotesses, theme));
        blocDeLEquipe.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Bus", listeDesBus, theme));
        contenu.Children.Add(CarteDEtape("2. L'équipe et le bus proposés par Smart Planning", blocDeLEquipe,
            "Vérifier la mission", async () => await VerifierLaMissionAsync()));

        contenu.Children.Add(zoneDesProblemes);
        contenu.Children.Add(messageDEtat);

        var boutons = new StackPanel { Orientation = Orientation.Horizontal };
        Button boutonProgrammer = FabriqueDeControles.Bouton("3. Programmer la mission", theme, estPrincipal: true);
        boutonProgrammer.Click += async (expediteur, evenement) => await ProgrammerLaMissionAsync();
        Button boutonAnnuler = FabriqueDeControles.Bouton("Annuler", theme, estPrincipal: false);
        boutonAnnuler.Margin = new Thickness(12, 0, 0, 0);
        boutonAnnuler.Click += async (expediteur, evenement) => await Navigateur.RevenirALaPagePrecedenteAsync();
        boutons.Children.Add(boutonProgrammer);
        boutons.Children.Add(boutonAnnuler);
        contenu.Children.Add(boutons);
        Content = contenu;
    }

    private Grid CreerUneGrille(params (string Etiquette, FrameworkElement Champ)[][] lignes)
    {
        var grille = new Grid();
        for (int colonne = 0; colonne < 3; colonne++)
            grille.ColumnDefinitions.Add(new ColumnDefinition());

        for (int numeroDeLigne = 0; numeroDeLigne < lignes.Length; numeroDeLigne++)
        {
            grille.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (int colonne = 0; colonne < lignes[numeroDeLigne].Length; colonne++)
            {
                (string etiquette, FrameworkElement champ) = lignes[numeroDeLigne][colonne];
                FrameworkElement element = champ is Control controle ? FabriqueDeControles.ChampAvecEtiquette(etiquette, controle, Theme) : champ;
                element.Margin = new Thickness(0, 0, colonne < 2 ? 14 : 0, element.Margin.Bottom);
                Grid.SetRow(element, numeroDeLigne);
                Grid.SetColumn(element, colonne);
                grille.Children.Add(element);
            }
        }
        return grille;
    }

    private Border CarteDEtape(string titre, UIElement contenuDeLEtape, string libelleDuBouton, Func<Task> actionDuBouton)
    {
        var bloc = new StackPanel();
        TextBlock texteDuTitre = FabriqueDeControles.Texte(titre, 17, Theme.Texte, enGras: true);
        texteDuTitre.Margin = new Thickness(0, 0, 0, 12);
        bloc.Children.Add(texteDuTitre);
        bloc.Children.Add(contenuDeLEtape);
        Button bouton = FabriqueDeControles.Bouton(libelleDuBouton, Theme, estPrincipal: false);
        bouton.HorizontalAlignment = HorizontalAlignment.Left;
        bouton.Click += async (expediteur, evenement) => await actionDuBouton();
        bloc.Children.Add(bouton);

        Border carte = FabriqueDeControles.Carte(bloc, Theme, 22);
        carte.Margin = new Thickness(0, 0, 0, 16);
        return carte;
    }

    private bool LireLesHoraires(out DateTime debut, out DateTime finPrevue)
    {
        debut = finPrevue = DateTime.MinValue;
        if (champDateDeDepart.SelectedDate is not DateTime dateDeDepart || champDateDeRetour.SelectedDate is not DateTime dateDeRetour)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, "Choisissez la date de départ et la date de retour.", "", Theme);
            return false;
        }
        if (!FormatsDAffichage.LireUneHeure(champHeureDeDepart.Text, out TimeSpan heureDeDepart)
            || !FormatsDAffichage.LireUneHeure(champHeureDeRetour.Text, out TimeSpan heureDeRetour))
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, "Écrivez les heures sous la forme 07:00.", "", Theme);
            return false;
        }
        debut = dateDeDepart.Date + heureDeDepart;
        finPrevue = dateDeRetour.Date + heureDeRetour;
        return true;
    }

    private async Task ChercherLEquipeDisponibleAsync()
    {
        if (!LireLesHoraires(out DateTime debut, out DateTime finPrevue))
            return;

        string typeDeBus = listeTypeDeBus.SelectedItem as string is string typeChoisi && typeChoisi != TousLesTypesDeBus ? typeChoisi : "";
        ReponseDuServeur<SuggestionsDePlanning> reponse = await ClientDuPlanning.ProposerDesSuggestionsAsync(debut, finPrevue, typeDeBus);
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }

        SuggestionsDePlanning suggestions = reponse.Resultat!;
        RemplirLaListe(listeDesChauffeurs, suggestions.Chauffeurs.Select(chauffeur =>
            new ChoixAffiche(chauffeur.Identifiant, $"{chauffeur.NomComplet} · {chauffeur.Explication}", chauffeur.EstDisponible)));
        RemplirLaListe(listeDesHotesses, new[] { new ChoixAffiche(AucuneHotesse, "Aucune hôtesse", false) }.Concat(suggestions.Hotesses.Select(hotesse =>
            new ChoixAffiche(hotesse.Identifiant, $"{hotesse.NomComplet} · {hotesse.Explication}", hotesse.EstDisponible))));
        RemplirLaListe(listeDesBus, suggestions.Bus.Select(bus =>
            new ChoixAffiche(bus.Identifiant, $"{bus.NumeroInterne} · {bus.TypeDeBus} {bus.CapaciteReelle} places · {bus.Explication}", bus.EstDisponible)));

        int nombreDeChauffeursDisponibles = suggestions.Chauffeurs.Count(chauffeur => chauffeur.EstDisponible);
        int nombreDeBusDisponibles = suggestions.Bus.Count(bus => bus.EstDisponible);
        messageDEtat.Foreground = nombreDeChauffeursDisponibles > 0 && nombreDeBusDisponibles > 0 ? Theme.Succes : Theme.Attention;
        messageDEtat.Text = $"{nombreDeChauffeursDisponibles} chauffeur(s) et {nombreDeBusDisponibles} bus disponibles pour ce créneau. Les meilleurs choix sont déjà sélectionnés.";
    }

    private static void RemplirLaListe(ComboBox liste, IEnumerable<ChoixAffiche> choix)
    {
        liste.Items.Clear();
        foreach (ChoixAffiche unChoix in choix)
            liste.Items.Add(unChoix);
        liste.SelectedItem = liste.Items.OfType<ChoixAffiche>().FirstOrDefault(unChoix => unChoix.EstRecommande)
            ?? liste.Items.OfType<ChoixAffiche>().FirstOrDefault();
    }

    private DemandeDeMission? PreparerLaDemande()
    {
        if (!LireLesHoraires(out DateTime debut, out DateTime finPrevue))
            return null;
        if (listeDesChauffeurs.SelectedItem is not ChoixAffiche chauffeur || listeDesBus.SelectedItem is not ChoixAffiche bus)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, "Cliquez d'abord sur « Chercher l'équipe disponible », puis choisissez le chauffeur et le bus.", "", Theme);
            return null;
        }
        int? hotesse = listeDesHotesses.SelectedItem is ChoixAffiche choixDeLHotesse && choixDeLHotesse.Identifiant != AucuneHotesse
            ? choixDeLHotesse.Identifiant
            : null;

        return new DemandeDeMission(listeVilleDeDepart.SelectedItem as string ?? "", listeVilleDArrivee.SelectedItem as string ?? "",
            debut, finPrevue, bus.Identifiant, chauffeur.Identifiant, hotesse);
    }

    private async Task<bool> VerifierLaMissionAsync()
    {
        zoneDesProblemes.Children.Clear();
        DemandeDeMission? demande = PreparerLaDemande();
        if (demande is null)
            return false;

        ReponseDuServeur<List<ProblemeDePlanning>> reponse = await ClientDuPlanning.VerifierUneMissionAsync(demande);
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return false;
        }

        List<ProblemeDePlanning> problemes = reponse.Resultat!;
        bool aucunBlocage = problemes.All(probleme => !probleme.EstBloquant);
        FabriqueDeControles.AfficherUnMessage(messageDEtat,
            aucunBlocage ? null : "Smart Planning bloque cette mission : corrigez les points en rouge.",
            problemes.Count == 0 ? "Aucun problème : la mission peut être programmée." : "La mission peut être programmée (voir les remarques en orange).",
            Theme);
        foreach (ProblemeDePlanning probleme in problemes)
        {
            TextBlock ligne = FabriqueDeControles.Texte($"{(probleme.EstBloquant ? "✗ Bloquant" : "! À savoir")} : {probleme.Message}", 14,
                probleme.EstBloquant ? Theme.Danger : Theme.Attention);
            ligne.Margin = new Thickness(0, 0, 0, 6);
            zoneDesProblemes.Children.Add(ligne);
        }
        return aucunBlocage;
    }

    private async Task ProgrammerLaMissionAsync()
    {
        if (!await VerifierLaMissionAsync())
            return;
        DemandeDeMission? demande = PreparerLaDemande();
        if (demande is null)
            return;

        string? erreur = await ClientDuPlanning.ProgrammerUneMissionAsync(demande);
        FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, "Mission programmée.", Theme);
        if (erreur is null)
            await Navigateur.RevenirALaPagePrecedenteAsync();
    }
}
