using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MboaTrip.Commun.Gps;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Carte;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;

namespace MboaTrip.Postes.Ecrans.Gps;

public class PageDeMaRoute : PageDeLEspace
{
    private static readonly Dictionary<string, int> AccelerationsProposees = new()
    {
        ["Lent (×30)"] = 30,
        ["Normal (×60)"] = 60,
        ["Rapide (×120)"] = 120,
        ["Très rapide (×300)"] = 300
    };

    private readonly int? voyageAPreselectionner;
    private readonly ComboBox listeDesVoyages = new() { Height = 46, FontSize = 15, MinWidth = 520 };
    private readonly CarteOpenStreetMap carte;
    private readonly StackPanel zoneDuResume = new();
    private readonly ContentControl zoneDesRadars = new();
    private readonly TextBlock messageDEtat;
    private readonly TextBlock texteDeLaVitesse;
    private readonly TextBlock texteDeLaLimite;
    private readonly TextBlock texteDeLaZone;
    private readonly TextBlock texteDuProchainRadar;
    private readonly TextBlock texteDeLAvancement;
    private readonly TextBlock texteDeLEnvoi;
    private readonly Border bandeauDAvertissement;
    private readonly TextBlock texteDAvertissement;
    private readonly ComboBox listeDesAccelerations;
    private readonly CheckBox caseSuivreLeBus;
    private readonly Button boutonDemarrer;
    private ItineraireDuVoyage? itineraire;
    private SimulateurDuTrajet? simulateur;

    public PageDeMaRoute(string titre, ThemeDeLApplication theme, NavigateurDeLEspace navigateur, int? voyageAPreselectionner = null)
        : base(titre, theme, navigateur)
    {
        this.voyageAPreselectionner = voyageAPreselectionner;
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        carte = new CarteOpenStreetMap(theme) { Height = 600 };
        listeDesVoyages.SelectionChanged += async (expediteur, evenement) => await AfficherLeVoyageChoisiAsync();

        texteDeLaVitesse = FabriqueDeControles.Texte("0", 64, theme.Texte, enGras: true);
        texteDeLaVitesse.HorizontalAlignment = HorizontalAlignment.Center;
        texteDeLaLimite = FabriqueDeControles.Texte("–", 28, Brushes.Black, enGras: true);
        texteDeLaLimite.HorizontalAlignment = HorizontalAlignment.Center;
        texteDeLaLimite.VerticalAlignment = VerticalAlignment.Center;
        texteDeLaZone = CreerUnTexteDInformation(14);
        texteDuProchainRadar = CreerUnTexteDInformation(14);
        texteDeLAvancement = CreerUnTexteDInformation(14);
        texteDeLEnvoi = CreerUnTexteDInformation(12);
        texteDAvertissement = FabriqueDeControles.Texte("", 15, Brushes.Black, enGras: true);
        texteDAvertissement.TextWrapping = TextWrapping.Wrap;
        bandeauDAvertissement = new Border
        {
            Child = texteDAvertissement,
            Background = ThemeDeLApplication.JauneDuDrapeau,
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(12, 8, 12, 8),
            Margin = new Thickness(0, 10, 0, 0),
            Visibility = Visibility.Collapsed
        };
        listeDesAccelerations = FabriqueDeControles.ListeDeChoix(AccelerationsProposees.Keys, "Normal (×60)");
        listeDesAccelerations.SelectionChanged += (expediteur, evenement) =>
        {
            if (simulateur is not null)
                simulateur.FacteurDAcceleration = AccelerationsProposees[listeDesAccelerations.SelectedItem as string ?? "Normal (×60)"];
        };
        caseSuivreLeBus = new CheckBox { Content = FabriqueDeControles.Texte("La carte suit le bus", 14, theme.Texte), Margin = new Thickness(0, 8, 0, 0) };
        boutonDemarrer = FabriqueDeControles.Bouton("▶  Simuler le trajet", theme, estPrincipal: true);
        boutonDemarrer.Click += (expediteur, evenement) => DemarrerOuMettreEnPause();
        Button boutonRecommencer = FabriqueDeControles.Bouton("↺  Recommencer", theme, estPrincipal: false);
        boutonRecommencer.Click += (expediteur, evenement) =>
        {
            simulateur?.Recommencer();
            boutonDemarrer.Content = "▶  Simuler le trajet";
        };

        var barreDuHaut = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
        barreDuHaut.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Voyage", listeDesVoyages, theme));

        var grille = new Grid();
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2.3, GridUnitType.Star) });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 330 });
        grille.Children.Add(FabriqueDeControles.Carte(carte, theme, 6));
        UIElement colonneDroite = CreerLaColonneDuSimulateur(boutonRecommencer);
        Grid.SetColumn(colonneDroite, 2);
        grille.Children.Add(colonneDroite);

        TextBlock titreDesRadars = FabriqueDeControles.Texte("Radars et zones de vitesse sur la route", 16, theme.Texte, enGras: true);
        titreDesRadars.Margin = new Thickness(0, 18, 0, 8);

        var contenu = new StackPanel();
        contenu.Children.Add(barreDuHaut);
        contenu.Children.Add(messageDEtat);
        contenu.Children.Add(zoneDuResume);
        contenu.Children.Add(grille);
        contenu.Children.Add(titreDesRadars);
        contenu.Children.Add(zoneDesRadars);
        Content = contenu;
        Unloaded += (expediteur, evenement) => simulateur?.MettreEnPause();
    }

    private TextBlock CreerUnTexteDInformation(double taille)
    {
        TextBlock texte = FabriqueDeControles.Texte("", taille, Theme.TexteDiscret);
        texte.TextWrapping = TextWrapping.Wrap;
        texte.Margin = new Thickness(0, 6, 0, 0);
        return texte;
    }

    private UIElement CreerLaColonneDuSimulateur(Button boutonRecommencer)
    {
        var panneauDeLimite = new Border
        {
            Width = 86,
            Height = 86,
            CornerRadius = new CornerRadius(43),
            BorderBrush = ThemeDeLApplication.RougeDuDrapeau,
            BorderThickness = new Thickness(9),
            Background = Brushes.White,
            Child = texteDeLaLimite,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 4, 0, 4)
        };

        var colonne = new StackPanel();
        colonne.Children.Add(FabriqueDeControles.Texte("Simulateur de conduite", 17, Theme.Texte, enGras: true));
        colonne.Children.Add(texteDeLaVitesse);
        TextBlock unite = FabriqueDeControles.Texte("km/h", 14, Theme.TexteDiscret);
        unite.HorizontalAlignment = HorizontalAlignment.Center;
        colonne.Children.Add(unite);
        colonne.Children.Add(panneauDeLimite);
        colonne.Children.Add(texteDeLaZone);
        colonne.Children.Add(texteDuProchainRadar);
        colonne.Children.Add(texteDeLAvancement);
        colonne.Children.Add(bandeauDAvertissement);
        colonne.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Vitesse de la simulation", listeDesAccelerations, Theme));
        var boutons = new WrapPanel();
        boutonDemarrer.Margin = new Thickness(0, 0, 8, 8);
        boutons.Children.Add(boutonDemarrer);
        boutons.Children.Add(boutonRecommencer);
        colonne.Children.Add(boutons);
        colonne.Children.Add(caseSuivreLeBus);
        colonne.Children.Add(texteDeLEnvoi);

        Border carteDuSimulateur = FabriqueDeControles.Carte(colonne, Theme, 18);
        carteDuSimulateur.VerticalAlignment = VerticalAlignment.Top;
        return carteDuSimulateur;
    }

    public override async Task ChargerAsync()
    {
        if (listeDesVoyages.Items.Count > 0)
            return;
        ReponseDuServeur<List<VoyageAVenir>> voyages = await ClientDuGps.ListerLesVoyagesAsync();
        if (!voyages.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, voyages.Erreur, "", Theme);
            return;
        }
        if (voyages.Resultat!.Count == 0)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, "Aucun voyage programmé pour vous dans les 14 prochains jours. La réceptionniste programme les voyages.", "", Theme);
            return;
        }

        foreach (VoyageAVenir voyage in voyages.Resultat)
            listeDesVoyages.Items.Add(new ChoixSimple(voyage.MissionId,
                $"{FormatsDAffichage.DateEtHeure(voyage.Debut)} · {voyage.Trajet} · bus {voyage.NumeroInterneDuBus} · {voyage.NomDuChauffeur} · {voyage.EtatDuDepart}"));
        int indiceAChoisir = voyageAPreselectionner is int voyageVoulu
            ? Math.Max(0, voyages.Resultat.FindIndex(voyage => voyage.MissionId == voyageVoulu))
            : Math.Max(0, voyages.Resultat.FindIndex(voyage => voyage.FinPrevue >= DateTime.Now));
        listeDesVoyages.SelectedIndex = indiceAChoisir;
    }

    private async Task AfficherLeVoyageChoisiAsync()
    {
        if (listeDesVoyages.SelectedItem is not ChoixSimple voyageChoisi)
            return;
        simulateur?.MettreEnPause();
        boutonDemarrer.Content = "▶  Simuler le trajet";
        messageDEtat.Foreground = Theme.TexteDiscret;
        messageDEtat.Text = "Calcul de la route…";

        ReponseDuServeur<ItineraireDuVoyage> reponse = await ClientDuGps.LireLItineraireAsync(voyageChoisi.Identifiant);
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }
        messageDEtat.Text = "";
        itineraire = reponse.Resultat!;
        AfficherLeResume(itineraire);
        AfficherLesRadars(itineraire);

        carte.AfficherUnTrajet(itineraire.Trace.Select(point => (point.Latitude, point.Longitude)));
        carte.CadrerSur(itineraire.Trace.Select(point => (point.Latitude, point.Longitude)).ToList());
        simulateur = new SimulateurDuTrajet(itineraire)
        {
            FacteurDAcceleration = AccelerationsProposees[listeDesAccelerations.SelectedItem as string ?? "Normal (×60)"]
        };
        simulateur.QuandLEtatChange += AfficherLEtatDeLaSimulation;
        simulateur.Recommencer();
    }

    private void AfficherLeResume(ItineraireDuVoyage voyage)
    {
        zoneDuResume.Children.Clear();
        var resume = new StackPanel();
        resume.Children.Add(FabriqueDeControles.Texte($"{voyage.Trajet} · bus {voyage.NumeroInterneDuBus} · {voyage.NomDuChauffeur}", 22, Theme.Texte, enGras: true));
        TimeSpan duree = TimeSpan.FromMinutes(voyage.DureePrevueEnMinutes);
        TextBlock horaires = FabriqueDeControles.Texte(
            $"Départ {FormatsDAffichage.DateEtHeure(voyage.Debut)} · arrivée prévue {FormatsDAffichage.Heure(voyage.Debut.AddMinutes(voyage.DureePrevueEnMinutes))} · "
            + $"durée prévue {(int)duree.TotalHours} h {duree.Minutes:00} · {voyage.DistanceEnKm:0} km · {voyage.Radars.Count} radar(s) ou zone(s) sur la route · {voyage.EtatDuDepart}",
            15, Theme.Texte);
        horaires.TextWrapping = TextWrapping.Wrap;
        horaires.Margin = new Thickness(0, 6, 0, 4);
        resume.Children.Add(horaires);
        TextBlock etapes = FabriqueDeControles.Texte(
            "Étapes : " + string.Join("  →  ", voyage.Villes.Select(ville => $"{ville.Nom} (km {ville.KilometreDepuisLeDepart:0})")), 14, Theme.TexteDiscret);
        etapes.TextWrapping = TextWrapping.Wrap;
        resume.Children.Add(etapes);
        resume.Children.Add(FabriqueDeControles.Texte($"Tracé : {voyage.SourceDuTrace}", 12, Theme.TexteDiscret));

        Border carteDuResume = FabriqueDeControles.Carte(resume, Theme, 18);
        carteDuResume.Margin = new Thickness(0, 0, 0, 14);
        zoneDuResume.Children.Add(carteDuResume);
    }

    private void AfficherLesRadars(ItineraireDuVoyage voyage)
    {
        zoneDesRadars.Content = voyage.Radars.Count == 0
            ? FabriqueDeControles.Texte("Aucun radar enregistré sur cette route. L'administrateur les ajoute dans « Radars et zones de vitesse ».", 14, Theme.TexteDiscret)
            : FabriqueDeControles.Tableau(Theme,
                ["Km", "Heure prévue", "Type", "Nom", "Limite"],
                [0.5, 0.9, 1.1, 2, 0.7],
                voyage.Radars.Select(radar => new LigneDuTableau(
                    [$"{radar.KilometreDepuisLeDepart:0}", FormatsDAffichage.Heure(voyage.Debut.AddMinutes(radar.MinutesDepuisLeDepart)),
                     radar.TypeDeZone, radar.Nom, $"{radar.VitesseLimiteEnKmH} km/h"],
                    Theme.Attention,
                    () => carte.Centrer(radar.Latitude, radar.Longitude, 15))));
    }

    private void DemarrerOuMettreEnPause()
    {
        if (simulateur is null)
            return;
        if (simulateur.EstEnCours)
        {
            simulateur.MettreEnPause();
            boutonDemarrer.Content = "▶  Continuer";
        }
        else
        {
            simulateur.Demarrer();
            boutonDemarrer.Content = "⏸  Pause";
        }
    }

    private void AfficherLEtatDeLaSimulation(EtatDeLaSimulation etat)
    {
        texteDeLaVitesse.Text = $"{etat.VitesseEnKmH:0}";
        texteDeLaVitesse.Foreground = etat.EstEnExcesDeVitesse ? Theme.Danger : Theme.Texte;
        texteDeLaLimite.Text = etat.VitesseLimiteEnKmH.ToString();
        texteDeLaZone.Text = etat.ZoneActuelle;
        texteDuProchainRadar.Text = $"Prochain : {etat.ProchainRadar}";
        texteDeLAvancement.Text = $"{etat.KilometresParcourus:0} km sur {etat.KilometresTotal:0} · heure simulée {FormatsDAffichage.Heure(etat.HeureSimulee)}";
        texteDeLEnvoi.Text = etat.EtatDeLEnvoi;
        bandeauDAvertissement.Visibility = etat.Avertissement == "" ? Visibility.Collapsed : Visibility.Visible;
        bandeauDAvertissement.Background = etat.EstEnExcesDeVitesse ? ThemeDeLApplication.RougeDuDrapeau : ThemeDeLApplication.JauneDuDrapeau;
        texteDAvertissement.Foreground = etat.EstEnExcesDeVitesse ? Brushes.White : Brushes.Black;
        texteDAvertissement.Text = etat.Avertissement;
        if (etat.EstArrive)
            boutonDemarrer.Content = "▶  Simuler le trajet";

        if (itineraire is null)
            return;
        var marqueurs = itineraire.Villes
            .Select(ville => new MarqueurDeLaCarte(ville.Latitude, ville.Longitude, ville.Nom, Theme.Succes, null))
            .Concat(itineraire.Radars.Select(radar => new MarqueurDeLaCarte(radar.Latitude, radar.Longitude, $"{radar.VitesseLimiteEnKmH}",
                ThemeDeLApplication.RougeDuDrapeau, () => carte.Centrer(radar.Latitude, radar.Longitude, 15))))
            .Append(new MarqueurDeLaCarte(etat.Position.Latitude, etat.Position.Longitude, $"🚌 {etat.VitesseEnKmH:0} km/h",
                etat.EstEnExcesDeVitesse ? Theme.Danger : Theme.Accent, null))
            .ToList();
        carte.AfficherLesMarqueurs(marqueurs);
        if (caseSuivreLeBus.IsChecked == true && simulateur?.EstEnCours == true)
            carte.Centrer(etat.Position.Latitude, etat.Position.Longitude, 13);
    }
}
