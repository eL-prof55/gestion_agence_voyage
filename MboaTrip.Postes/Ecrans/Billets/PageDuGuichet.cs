using MboaTrip.Commun.Fidelite;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MboaTrip.Commun.Billets;
using MboaTrip.Commun.Clients;
using MboaTrip.Commun.Departs;
using MboaTrip.Commun.Flotte;
using MboaTrip.Commun.Roles;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Ecrans.Clients;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;
using MboaTrip.Postes.Session;

namespace MboaTrip.Postes.Ecrans.Billets;

public class PageDuGuichet : PageDeLEspace
{
    private const string AllerSimple = "Aller simple";
    private const string AllerRetour = "Aller-retour";
    private const string BilletPaye = "Billet payé maintenant";
    private const string Reservation = "Réservation (bon de réservation)";

    private readonly bool estUnePreReservation = SessionDuPoste.Role == NomsDesRoles.Receptionniste;
    private readonly int? departPreselectionne;

    private readonly WrapPanel zoneDesTrajets = new();
    private readonly ContentControl zoneDesDeparts = new();
    private readonly TextBlock departChoisiAffiche;
    private readonly TextBox champRechercheClient;
    private readonly ContentControl zoneDesClientsTrouves = new();
    private readonly TextBlock clientChoisiAffiche;
    private readonly ComboBox listeDesClasses;
    private readonly ComboBox listeTypeDeVoyage;
    private readonly PlanDesSiegesInteractif planAller;
    private readonly StackPanel blocDuRetour = new();
    private readonly ComboBox listeDesDepartsRetour = FabriqueDeControles.ListeDeChoix([]);
    private readonly PlanDesSiegesInteractif planRetour;
    private readonly TextBlock aideDuSiegeAller = new() { TextWrapping = TextWrapping.Wrap, FontSize = 14, Margin = new Thickness(0, 6, 0, 6) };
    private readonly TextBlock aideDuRetour = new() { TextWrapping = TextWrapping.Wrap, FontSize = 14, Margin = new Thickness(0, 6, 0, 6) };
    private readonly TextBlock aideDeLaClasse = new() { TextWrapping = TextWrapping.Wrap, FontSize = 14, Margin = new Thickness(0, 0, 0, 8) };
    private readonly TextBlock destinationChoisieAffichee = new() { FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 4, 0, 10) };
    private readonly Border carteDuRepasVip;
    private readonly ComboBox listeDesRepas;
    private readonly StackPanel listeDesBagages = new();
    private readonly TextBox champDescriptionDuBagage;
    private readonly TextBox champPoidsDuBagage;
    private readonly TextBox champColisDuBagage;
    private readonly TextBox champFraisDuBagage;
    private readonly CheckBox caseBagageSpecial;
    private readonly ComboBox listeTypeDeVente;
    private readonly ComboBox listeDesModesDePaiement;
    private readonly TextBox champMontantVerse;
    private readonly TextBox champReference;
    private readonly StackPanel blocDuPaiement = new();
    private readonly TextBlock resumeDuPrix;
    private readonly TextBlock messageDEtat;
    private readonly Button boutonValider;

    private List<DepartAffiche> departsDuTrajet = [];
    private string nomDeLaDestinationChoisie = "";
    private List<DepartAffiche> departsRetourPossibles = [];
    private DepartAffiche? departAller;
    private ClientAffiche? clientChoisi;
    private readonly List<DemandeDeBagage> bagages = [];
    private readonly TextBlock indicateurDesEtapes = new() { FontSize = 16, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 14) };
    private readonly StackPanel zoneDeLaFidelite = new() { Margin = new Thickness(0, 10, 0, 0) };
    private Border carteDeLIdentification = new();
    private readonly StackPanel blocDuBillet = new();
    private FideliteDuClient? fideliteDuClient;

    public PageDuGuichet(ThemeDeLApplication theme, NavigateurDeLEspace navigateur, int? departPreselectionne = null, ClientAffiche? clientPreselectionne = null)
        : base(SessionDuPoste.Role == NomsDesRoles.Receptionniste ? MenuDeLEspace.LibellePreReservation : MenuDeLEspace.LibelleGuichet, theme, navigateur)
    {
        this.departPreselectionne = departPreselectionne;
        clientChoisi = clientPreselectionne;
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        departChoisiAffiche = FabriqueDeControles.Texte("Aucun départ choisi.", 15, theme.TexteDiscret);
        departChoisiAffiche.Margin = new Thickness(0, 10, 0, 0);
        champRechercheClient = FabriqueDeControles.ChampDeSaisie(theme);
        champRechercheClient.KeyDown += async (expediteur, evenement) => { if (evenement.Key == Key.Enter) await RechercherLesClientsAsync(); };
        clientChoisiAffiche = FabriqueDeControles.Texte("", 15, theme.Texte, enGras: true);
        listeDesClasses = FabriqueDeControles.ListeDeChoix(ClassesDeVoyage.ToutesLesClasses, ClassesDeVoyage.Normale);
        listeTypeDeVoyage = FabriqueDeControles.ListeDeChoix([AllerSimple, AllerRetour], AllerSimple);
        planAller = new PlanDesSiegesInteractif(theme);
        planRetour = new PlanDesSiegesInteractif(theme);
        listeDesRepas = FabriqueDeControles.ListeDeChoix(ClassesDeVoyage.RepasVipProposes, ClassesDeVoyage.RepasVipProposes[0]);
        listeDesRepas.IsEditable = true;
        champDescriptionDuBagage = FabriqueDeControles.ChampDeSaisie(theme);
        champPoidsDuBagage = FabriqueDeControles.ChampDeSaisie(theme);
        champColisDuBagage = FabriqueDeControles.ChampDeSaisie(theme);
        champColisDuBagage.Text = "1";
        champFraisDuBagage = FabriqueDeControles.ChampDeSaisie(theme);
        champFraisDuBagage.Text = "0";
        caseBagageSpecial = new CheckBox { Content = "Bagage spécial (fragile, hors format)", Foreground = theme.Texte, FontSize = 14, VerticalAlignment = VerticalAlignment.Center };
        listeTypeDeVente = FabriqueDeControles.ListeDeChoix(estUnePreReservation ? [Reservation] : [BilletPaye, Reservation], estUnePreReservation ? Reservation : BilletPaye);
        listeDesModesDePaiement = FabriqueDeControles.ListeDeChoix(ModesDePaiement.TousLesModes, ModesDePaiement.Especes);
        champMontantVerse = FabriqueDeControles.ChampDeSaisie(theme);
        champReference = FabriqueDeControles.ChampDeSaisie(theme);
        resumeDuPrix = FabriqueDeControles.Texte("", 17, theme.Texte, enGras: true);
        resumeDuPrix.Margin = new Thickness(0, 6, 0, 10);
        boutonValider = FabriqueDeControles.Bouton(estUnePreReservation ? "Enregistrer la pré-réservation" : "Valider la vente", theme, estPrincipal: true);
        boutonValider.Click += async (expediteur, evenement) => await ValiderAsync();

        listeDesClasses.SelectionChanged += async (expediteur, evenement) => await QuandLaClasseChangeAsync();
        listeTypeDeVoyage.SelectionChanged += async (expediteur, evenement) => await QuandLeTypeDeVoyageChangeAsync();
        listeDesDepartsRetour.SelectionChanged += async (expediteur, evenement) => await QuandLeDepartRetourChangeAsync();
        planAller.QuandLeSiegeChoisiChange += siege => MettreAJourLeResume();
        planRetour.QuandLeSiegeChoisiChange += siege => MettreAJourLeResume();
        listeTypeDeVente.SelectionChanged += (expediteur, evenement) => MettreAJourLeResume();
        listeDesModesDePaiement.SelectionChanged += (expediteur, evenement) => MettreAJourLeResume();
        champMontantVerse.TextChanged += (expediteur, evenement) => MettreAJourLeResume();

        carteDuRepasVip = Section("Repas VIP servi à bord", FabriqueDeControles.ChampAvecEtiquette("Choisissez ou écrivez le repas", listeDesRepas, theme));

        var contenu = new StackPanel { MaxWidth = 1100, HorizontalAlignment = HorizontalAlignment.Left };
        if (estUnePreReservation)
            contenu.Children.Add(Section("Pré-réservation à la réception",
                FabriqueDeControles.Texte("La réception bloque le siège sans encaisser : le client paie ensuite à la caisse, avant la fermeture du guichet de ce départ.", 14, theme.TexteDiscret)));
        contenu.Children.Add(indicateurDesEtapes);
        contenu.Children.Add(Section("Étape 1 · Où part le client ?", CreerLaSectionDuDepart()));
        carteDeLIdentification = Section("Étape 2 · Identification du client", CreerLaSectionDuClient());
        contenu.Children.Add(carteDeLIdentification);
        blocDuBillet.Children.Add(Section("Étape 3 · Billet : siège, classe et voyage", CreerLaSectionDesSieges()));
        blocDuBillet.Children.Add(carteDuRepasVip);
        blocDuBillet.Children.Add(Section("Bagages (soute)", CreerLaSectionDesBagages()));
        blocDuBillet.Children.Add(Section(estUnePreReservation ? "Validation" : "Paiement", CreerLaSectionDuPaiement()));
        contenu.Children.Add(blocDuBillet);
        contenu.Children.Add(messageDEtat);
        var boutons = new StackPanel { Orientation = Orientation.Horizontal };
        boutons.Children.Add(boutonValider);
        Button boutonAnnuler = FabriqueDeControles.Bouton("Tout annuler et libérer les sièges", theme, estPrincipal: false);
        boutonAnnuler.Margin = new Thickness(12, 0, 0, 0);
        boutonAnnuler.Click += async (expediteur, evenement) => await ReinitialiserLaVenteAsync();
        boutons.Children.Add(boutonAnnuler);
        blocDuBillet.Children.Add(boutons);
        Content = contenu;

        if (clientChoisi is not null)
            _ = ChargerLaFideliteDuClientAsync(clientChoisi);
        AfficherLesEtapes();
        AfficherLeClientChoisi();
        AfficherLesAidesDesSieges();
        MettreAJourLeResume();
    }

    private void AfficherLesAidesDesSieges()
    {
        aideDuSiegeAller.Text = departAller is null
            ? "↑ Choisissez d'abord la destination, puis un bus dans la section 1 : le plan des sièges apparaîtra ici."
            : "";
        aideDuSiegeAller.Visibility = departAller is null ? Visibility.Visible : Visibility.Collapsed;

        if (departAller is null)
            aideDuRetour.Text = "Choisissez d'abord le départ aller : les départs retour possibles s'afficheront ici.";
        else if (departsRetourPossibles.Count == 0)
            aideDuRetour.Text = $"Aucun départ {departAller.VilleDArrivee} → {departAller.VilleDeDepart} n'est programmé après l'arrivée de l'aller "
                + $"({FormatsDAffichage.DateEtHeure(departAller.HeureDArriveePrevue)}). L'administrateur doit en programmer un dans « Départs ».";
        else
            aideDuRetour.Text = "";
        aideDuRetour.Visibility = aideDuRetour.Text == "" ? Visibility.Collapsed : Visibility.Visible;
    }

    private Border Section(string titre, UIElement contenuDeLaSection)
    {
        var bloc = new StackPanel();
        TextBlock texteDuTitre = FabriqueDeControles.Texte(titre, 17, Theme.Texte, enGras: true);
        texteDuTitre.Margin = new Thickness(0, 0, 0, 12);
        bloc.Children.Add(texteDuTitre);
        bloc.Children.Add(contenuDeLaSection);
        Border carte = FabriqueDeControles.Carte(bloc, Theme, 20);
        carte.Margin = new Thickness(0, 0, 0, 14);
        return carte;
    }

    private UIElement CreerLaSectionDuDepart()
    {
        var bloc = new StackPanel();
        bloc.Children.Add(FabriqueDeControles.Texte("Cliquez sur la destination : les bus disponibles s'affichent, un choix par type de bus.", 14, Theme.TexteDiscret));
        zoneDesTrajets.Margin = new Thickness(0, 8, 0, 8);
        bloc.Children.Add(zoneDesTrajets);
        destinationChoisieAffichee.Foreground = Theme.Texte;
        destinationChoisieAffichee.Visibility = Visibility.Collapsed;
        bloc.Children.Add(destinationChoisieAffichee);
        bloc.Children.Add(zoneDesDeparts);
        bloc.Children.Add(departChoisiAffiche);
        return bloc;
    }

    private UIElement CreerLaSectionDuClient()
    {
        var ligne = new Grid();
        ligne.ColumnDefinitions.Add(new ColumnDefinition());
        ligne.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        ligne.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        StackPanel blocDeRecherche = FabriqueDeControles.ChampAvecEtiquette("Nom, téléphone, CNI ou n° de carte de fidélité (puis Entrée)", champRechercheClient, Theme);
        blocDeRecherche.Margin = new Thickness(0, 0, 10, 0);
        ligne.Children.Add(blocDeRecherche);
        Button boutonRechercher = FabriqueDeControles.Bouton("Rechercher", Theme, estPrincipal: false);
        boutonRechercher.VerticalAlignment = VerticalAlignment.Bottom;
        boutonRechercher.Margin = new Thickness(0, 0, 10, 14);
        boutonRechercher.Click += async (expediteur, evenement) => await RechercherLesClientsAsync();
        Grid.SetColumn(boutonRechercher, 1);
        ligne.Children.Add(boutonRechercher);
        Button boutonNouveau = FabriqueDeControles.Bouton("+  Nouveau client (scan CNI)", Theme, estPrincipal: false);
        boutonNouveau.VerticalAlignment = VerticalAlignment.Bottom;
        boutonNouveau.Margin = new Thickness(0, 0, 0, 14);
        boutonNouveau.Click += async (expediteur, evenement) =>
            await Navigateur.OuvrirLaPageAsync(new PageDEnregistrementDUnClient(null, Theme, Navigateur, client => { ChoisirLeClient(client); return Task.CompletedTask; }));
        Grid.SetColumn(boutonNouveau, 2);
        ligne.Children.Add(boutonNouveau);

        var bloc = new StackPanel();
        bloc.Children.Add(ligne);
        bloc.Children.Add(zoneDesClientsTrouves);
        bloc.Children.Add(clientChoisiAffiche);
        bloc.Children.Add(zoneDeLaFidelite);
        return bloc;
    }

    private UIElement CreerLaSectionDesSieges()
    {
        var options = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        options.ColumnDefinitions.Add(new ColumnDefinition());
        options.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
        options.ColumnDefinitions.Add(new ColumnDefinition());
        options.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Classe", listeDesClasses, Theme));
        StackPanel blocDuType = FabriqueDeControles.ChampAvecEtiquette("Type de voyage", listeTypeDeVoyage, Theme);
        Grid.SetColumn(blocDuType, 2);
        options.Children.Add(blocDuType);

        var bloc = new StackPanel();
        bloc.Children.Add(options);
        aideDeLaClasse.Foreground = Theme.Attention;
        aideDeLaClasse.Visibility = Visibility.Collapsed;
        bloc.Children.Add(aideDeLaClasse);
        bloc.Children.Add(FabriqueDeControles.Texte("Siège à l'aller (cliquez un siège vert) :", 14, Theme.TexteDiscret));
        planAller.Margin = new Thickness(0, 8, 0, 8);
        aideDuSiegeAller.Foreground = Theme.Attention;
        bloc.Children.Add(aideDuSiegeAller);
        bloc.Children.Add(planAller);

        blocDuRetour.Visibility = Visibility.Collapsed;
        blocDuRetour.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Départ du retour (date et heure)", listeDesDepartsRetour, Theme));
        aideDuRetour.Foreground = Theme.Attention;
        blocDuRetour.Children.Add(aideDuRetour);
        blocDuRetour.Children.Add(FabriqueDeControles.Texte("Siège au retour :", 14, Theme.TexteDiscret));
        planRetour.Margin = new Thickness(0, 8, 0, 0);
        blocDuRetour.Children.Add(planRetour);
        bloc.Children.Add(blocDuRetour);
        return bloc;
    }

    private UIElement CreerLaSectionDesBagages()
    {
        var ligne = new Grid();
        double[] proportions = [2.2, 0.8, 0.7, 0.9];
        Control[] champs = [champDescriptionDuBagage, champPoidsDuBagage, champColisDuBagage, champFraisDuBagage];
        string[] etiquettes = ["Description (valise, sac, carton…)", "Poids (kg)", "Colis", "Frais (FCFA)"];
        for (int position = 0; position < champs.Length; position++)
        {
            ligne.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(proportions[position], GridUnitType.Star) });
            StackPanel blocDuChamp = FabriqueDeControles.ChampAvecEtiquette(etiquettes[position], champs[position], Theme);
            blocDuChamp.Margin = new Thickness(0, 0, 10, 0);
            Grid.SetColumn(blocDuChamp, position);
            ligne.Children.Add(blocDuChamp);
        }
        var ligneDuBas = new StackPanel { Orientation = Orientation.Horizontal };
        ligneDuBas.Children.Add(caseBagageSpecial);
        Button boutonAjouter = FabriqueDeControles.Bouton("Ajouter ce bagage", Theme, estPrincipal: false);
        boutonAjouter.Height = 40;
        boutonAjouter.Margin = new Thickness(16, 0, 0, 0);
        boutonAjouter.Click += (expediteur, evenement) => AjouterLeBagage();
        ligneDuBas.Children.Add(boutonAjouter);

        var bloc = new StackPanel();
        bloc.Children.Add(ligne);
        bloc.Children.Add(ligneDuBas);
        listeDesBagages.Margin = new Thickness(0, 10, 0, 0);
        bloc.Children.Add(listeDesBagages);
        return bloc;
    }

    private UIElement CreerLaSectionDuPaiement()
    {
        var bloc = new StackPanel();
        bloc.Children.Add(resumeDuPrix);
        if (estUnePreReservation)
            return bloc;

        bloc.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Type de vente", listeTypeDeVente, Theme));
        var ligne = new Grid();
        for (int colonne = 0; colonne < 3; colonne++)
            ligne.ColumnDefinitions.Add(new ColumnDefinition());
        StackPanel[] blocs =
        [
            FabriqueDeControles.ChampAvecEtiquette("Mode de paiement", listeDesModesDePaiement, Theme),
            FabriqueDeControles.ChampAvecEtiquette("Montant versé (FCFA)", champMontantVerse, Theme),
            FabriqueDeControles.ChampAvecEtiquette("Référence Orange / MTN / banque", champReference, Theme)
        ];
        for (int colonne = 0; colonne < blocs.Length; colonne++)
        {
            blocs[colonne].Margin = new Thickness(0, 0, colonne < 2 ? 12 : 0, 0);
            Grid.SetColumn(blocs[colonne], colonne);
            ligne.Children.Add(blocs[colonne]);
        }
        blocDuPaiement.Children.Add(ligne);
        bloc.Children.Add(blocDuPaiement);
        return bloc;
    }

    public override async Task ChargerAsync()
    {
        ReponseDuServeur<List<TrajetAffiche>> trajets = await ClientDesDeparts.ListerLesTrajetsAsync(seulementActifs: true);
        if (!trajets.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, trajets.Erreur, "", Theme);
            return;
        }

        zoneDesTrajets.Children.Clear();
        if (trajets.Resultat!.Count == 0)
            zoneDesTrajets.Children.Add(FabriqueDeControles.Texte(
                "Aucune destination : l'administrateur doit d'abord créer les trajets (menu « Trajets » de l'espace Administrateur).", 14, Theme.Attention));
        foreach (TrajetAffiche trajet in trajets.Resultat!)
        {
            Button boutonDuTrajet = FabriqueDeControles.Bouton($"📍 {trajet.Nom}", Theme, estPrincipal: false);
            boutonDuTrajet.Height = 46;
            boutonDuTrajet.FontSize = 16;
            boutonDuTrajet.Margin = new Thickness(0, 0, 8, 8);
            boutonDuTrajet.Click += async (expediteur, evenement) => await AfficherLesBusDeLaDestinationAsync(trajet.Identifiant, trajet.Nom);
            zoneDesTrajets.Children.Add(boutonDuTrajet);
        }

        if (departPreselectionne is int depart && departAller is null)
        {
            ReponseDuServeur<List<DepartAffiche>> departs = await ClientDesDeparts.ListerLesDepartsAVenirAsync(null);
            if (departs.EstReussie && departs.Resultat!.FirstOrDefault(unDepart => unDepart.Identifiant == depart) is DepartAffiche trouve)
            {
                departsDuTrajet = departs.Resultat!.Where(unDepart => unDepart.TrajetId == trouve.TrajetId).ToList();
                nomDeLaDestinationChoisie = trouve.Trajet;
                departAller = trouve;
                AfficherLesBusParType();
                await ChoisirLeDepartAllerAsync(trouve);
            }
        }
    }

    private async Task AfficherLesBusDeLaDestinationAsync(int identifiantDuTrajet, string nomDeLaDestination)
    {
        ReponseDuServeur<List<DepartAffiche>> reponse = await ClientDesDeparts.ListerLesDepartsAVenirAsync(identifiantDuTrajet);
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }
        departsDuTrajet = reponse.Resultat!;
        nomDeLaDestinationChoisie = nomDeLaDestination;
        AfficherLesBusParType();
    }

    private void AfficherLesBusParType()
    {
        destinationChoisieAffichee.Text = $"Bus disponibles pour {nomDeLaDestinationChoisie} :";
        destinationChoisieAffichee.Visibility = Visibility.Visible;

        var grilleDesTypes = new Grid();
        IReadOnlyList<TypeDeBus> typesDeBus = TypesDeBus.TousLesTypes;
        for (int position = 0; position < typesDeBus.Count; position++)
        {
            grilleDesTypes.ColumnDefinitions.Add(new ColumnDefinition());
            Border carteDuType = CreerLaCarteDUnTypeDeBus(typesDeBus[position]);
            carteDuType.Margin = new Thickness(0, 0, position < typesDeBus.Count - 1 ? 12 : 0, 0);
            Grid.SetColumn(carteDuType, position);
            grilleDesTypes.Children.Add(carteDuType);
        }
        zoneDesDeparts.Content = grilleDesTypes;
    }

    private Border CreerLaCarteDUnTypeDeBus(TypeDeBus typeDeBus)
    {
        bool vipPossible = TypesDeBus.PeutAvoirDesPlacesVip(typeDeBus.Nom);
        List<DepartAffiche> departsDuType = departsDuTrajet
            .Where(depart => depart.TypeDeBus == typeDeBus.Nom)
            .OrderBy(depart => depart.HeureDeDepart)
            .ToList();

        var contenuDeLaCarte = new StackPanel();
        contenuDeLaCarte.Children.Add(FabriqueDeControles.Texte($"🚌 {typeDeBus.Nom}", 18, Theme.Texte, enGras: true));
        TextBlock classesProposees = FabriqueDeControles.Texte(
            vipPossible ? $"{typeDeBus.CapaciteParDefaut} places · Normal et VIP" : $"{typeDeBus.CapaciteParDefaut} places · Normal seulement",
            13, vipPossible ? Theme.Accent : Theme.TexteDiscret);
        classesProposees.Margin = new Thickness(0, 2, 0, 10);
        contenuDeLaCarte.Children.Add(classesProposees);

        if (departsDuType.Count == 0)
        {
            TextBlock aucunDepart = FabriqueDeControles.Texte("Aucun bus de ce type programmé pour cette destination.", 14, Theme.TexteDiscret);
            aucunDepart.TextWrapping = TextWrapping.Wrap;
            contenuDeLaCarte.Children.Add(aucunDepart);
        }

        foreach (DepartAffiche depart in departsDuType)
        {
            bool estLeDepartChoisi = departAller?.Identifiant == depart.Identifiant;
            string prix = vipPossible
                ? $"Normal {FormatsDAffichage.Montant(depart.TarifNormal)} · VIP {FormatsDAffichage.Montant(depart.TarifVip)}"
                : $"Normal {FormatsDAffichage.Montant(depart.TarifNormal)}";
            string guichet = depart.PlacesLibres == 0 ? "Complet"
                : depart.LesReservationsSontOuvertes ? $"{depart.PlacesLibres} places libres"
                : $"{depart.PlacesLibres} places · billets payés seulement";

            var texteDuBouton = new StackPanel();
            texteDuBouton.Children.Add(new TextBlock { Text = $"{FormatsDAffichage.DateEtHeure(depart.HeureDeDepart)} · bus {depart.NumeroInterneDuBus}", FontWeight = FontWeights.Bold, FontSize = 14 });
            texteDuBouton.Children.Add(new TextBlock { Text = guichet, FontSize = 13 });
            texteDuBouton.Children.Add(new TextBlock { Text = prix, FontSize = 13 });

            Button boutonDuDepart = FabriqueDeControles.Bouton("", Theme, estPrincipal: estLeDepartChoisi);
            boutonDuDepart.Content = texteDuBouton;
            boutonDuDepart.Height = double.NaN;
            boutonDuDepart.Padding = new Thickness(12, 8, 12, 8);
            boutonDuDepart.HorizontalContentAlignment = HorizontalAlignment.Left;
            boutonDuDepart.Margin = new Thickness(0, 0, 0, 8);
            boutonDuDepart.IsEnabled = depart.PlacesLibres > 0;
            boutonDuDepart.Click += async (expediteur, evenement) => await ChoisirLeDepartAllerAsync(depart);
            contenuDeLaCarte.Children.Add(boutonDuDepart);
        }

        return FabriqueDeControles.Carte(contenuDeLaCarte, Theme, 16);
    }

    private bool LaClasseVipEstPossible(DepartAffiche? depart) => depart is null || TypesDeBus.PeutAvoirDesPlacesVip(depart.TypeDeBus);

    private void AdapterLaClasseAuBus()
    {
        bool vipPossible = LaClasseVipEstPossible(departAller);
        if (!vipPossible && listeDesClasses.SelectedItem as string == ClassesDeVoyage.Vip)
            listeDesClasses.SelectedItem = ClassesDeVoyage.Normale;
        listeDesClasses.IsEnabled = vipPossible;
        aideDeLaClasse.Text = vipPossible ? "" : $"Ce bus est un {departAller!.TypeDeBus} : la classe VIP n'existe que dans le {TypesDeBus.GrandPorteur.Nom}.";
        aideDeLaClasse.Visibility = vipPossible ? Visibility.Collapsed : Visibility.Visible;
    }

    private async Task QuandLaClasseChangeAsync()
    {
        if (listeTypeDeVoyage.SelectedItem as string == AllerRetour)
            await QuandLeTypeDeVoyageChangeAsync();
        else
            MettreAJourLeResume();
    }

    private async Task ChoisirLeDepartAllerAsync(DepartAffiche depart)
    {
        departAller = depart;
        departChoisiAffiche.Foreground = Theme.Texte;
        departChoisiAffiche.Text = $"Bus choisi : {depart.Trajet} · {depart.TypeDeBus} {depart.NumeroInterneDuBus} · {FormatsDAffichage.DateEtHeure(depart.HeureDeDepart)} · {depart.PlacesLibres} places libres";
        AfficherLesBusParType();
        AdapterLaClasseAuBus();
        await planAller.AfficherLeDepartAsync(depart.Identifiant);
        await QuandLeTypeDeVoyageChangeAsync();
        AfficherLesAidesDesSieges();
        MettreAJourLeResume();
        AfficherLesEtapes();
        AllerALEtapeSuivante(clientChoisi is null ? carteDeLIdentification : blocDuBillet);
    }

    private void AfficherLesEtapes()
    {
        bool laDestinationEstChoisie = departAller is not null;
        bool leClientEstIdentifie = clientChoisi is not null;
        carteDeLIdentification.Visibility = laDestinationEstChoisie ? Visibility.Visible : Visibility.Collapsed;
        blocDuBillet.Visibility = laDestinationEstChoisie && leClientEstIdentifie ? Visibility.Visible : Visibility.Collapsed;

        string Etape(int numero, string libelle, bool estFaite, bool estEnCours)
            => estFaite ? $"✔ {numero}. {libelle}" : estEnCours ? $"▶ {numero}. {libelle}" : $"{numero}. {libelle}";
        indicateurDesEtapes.Foreground = Theme.Accent;
        indicateurDesEtapes.Text = string.Join("     ",
            Etape(1, "Où aller", laDestinationEstChoisie, !laDestinationEstChoisie),
            Etape(2, "Identification", laDestinationEstChoisie && leClientEstIdentifie, laDestinationEstChoisie && !leClientEstIdentifie),
            Etape(3, "Billet", false, laDestinationEstChoisie && leClientEstIdentifie));
    }

    private void AllerALEtapeSuivante(FrameworkElement etapeSuivante)
        => Dispatcher.InvokeAsync(() => etapeSuivante.BringIntoView(), System.Windows.Threading.DispatcherPriority.Loaded);

    private async Task RechercherLesClientsAsync()
    {
        ReponseDuServeur<List<ClientAffiche>> reponse = await ClientDesClients.RechercherDesClientsAsync(champRechercheClient.Text);
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }
        zoneDesClientsTrouves.Content = FabriqueDeControles.Tableau(
            Theme,
            ["Client", "Téléphone", "CNI", "Statut"],
            [2, 1.2, 1.3, 0.8],
            reponse.Resultat!.Take(8).Select(client => new LigneDuTableau(
                [client.NomComplet, client.Telephone, client.NumeroCni.Length == 0 ? "—" : client.NumeroCni, client.EstVip ? "VIP" : "Normal"],
                client.EstVip ? Theme.Accent : Theme.TexteDiscret,
                () => ChoisirLeClient(client))));

        bool rechercheParCarteDeFidelite = champRechercheClient.Text.Trim().StartsWith("FID-", StringComparison.OrdinalIgnoreCase);
        if (rechercheParCarteDeFidelite && reponse.Resultat!.Count == 1)
            ChoisirLeClient(reponse.Resultat[0]);
        else if (rechercheParCarteDeFidelite && reponse.Resultat!.Count == 0)
            FabriqueDeControles.AfficherUnMessage(messageDEtat, "Aucune carte de fidélité active avec ce numéro.", "", Theme);
    }

    private void ChoisirLeClient(ClientAffiche client)
    {
        clientChoisi = client;
        fideliteDuClient = null;
        zoneDesClientsTrouves.Content = null;
        if (client.EstVip && LaClasseVipEstPossible(departAller))
            listeDesClasses.SelectedItem = ClassesDeVoyage.Vip;
        AfficherLeClientChoisi();
        MettreAJourLeResume();
        AfficherLesEtapes();
        AllerALEtapeSuivante(blocDuBillet);
        _ = ChargerLaFideliteDuClientAsync(client);
    }

    private async Task ChargerLaFideliteDuClientAsync(ClientAffiche client)
    {
        ReponseDuServeur<FideliteDuClient> reponse = await ClientDeLaFidelite.LireLaFideliteDuClientAsync(client.Identifiant);
        if (clientChoisi?.Identifiant != client.Identifiant)
            return;
        fideliteDuClient = reponse.EstReussie ? reponse.Resultat : null;
        AfficherLaFidelite();
        MettreAJourLeResume();
    }

    private void AfficherLaFidelite()
    {
        zoneDeLaFidelite.Children.Clear();
        if (clientChoisi is null)
            return;

        if (clientChoisi.EstVip && !clientChoisi.ALaPhotoVip)
        {
            var ligneDeLaPhoto = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            TextBlock aideDeLaPhoto = FabriqueDeControles.Texte("📷 Client VIP sans photo : elle ne pourra pas être imprimée sur son billet.", 14, Theme.Attention);
            aideDeLaPhoto.VerticalAlignment = VerticalAlignment.Center;
            ligneDeLaPhoto.Children.Add(aideDeLaPhoto);
            Button boutonPhoto = FabriqueDeControles.Bouton("Prendre sa photo", Theme, estPrincipal: false);
            boutonPhoto.Margin = new Thickness(12, 0, 0, 0);
            ClientAffiche clientAModifier = clientChoisi;
            boutonPhoto.Click += async (expediteur, evenement) =>
                await Navigateur.OuvrirLaPageAsync(new PageDEnregistrementDUnClient(clientAModifier, Theme, Navigateur, client => { ChoisirLeClient(client); return Task.CompletedTask; }));
            ligneDeLaPhoto.Children.Add(boutonPhoto);
            zoneDeLaFidelite.Children.Add(ligneDeLaPhoto);
        }

        if (fideliteDuClient is null)
            return;
        if (fideliteDuClient.ALaCarteDeFidelite)
        {
            zoneDeLaFidelite.Children.Add(FabriqueDeControles.Texte(
                $"💳 Carte de fidélité {fideliteDuClient.NumeroDeLaCarte} : -{ReglesDeLaFidelite.PourcentageDeReduction} % sur le prix du billet.", 15, Theme.Succes, enGras: true));
            return;
        }

        var ligne = new StackPanel { Orientation = Orientation.Horizontal };
        string texte = fideliteDuClient.PeutRecevoirLaCarte
            ? $"💳 {fideliteDuClient.NombreDeVoyages} voyages : ce client peut recevoir la carte de fidélité (-{ReglesDeLaFidelite.PourcentageDeReduction} %)."
            : $"💳 {fideliteDuClient.NombreDeVoyages} voyage(s) : carte de fidélité après {ReglesDeLaFidelite.NombreDeVoyagesPourDevenirFidele} voyages (encore {fideliteDuClient.VoyagesManquantsPourLaCarte}).";
        TextBlock texteDeLaFidelite = FabriqueDeControles.Texte(texte, 14, fideliteDuClient.PeutRecevoirLaCarte ? Theme.Accent : Theme.TexteDiscret);
        texteDeLaFidelite.VerticalAlignment = VerticalAlignment.Center;
        ligne.Children.Add(texteDeLaFidelite);
        if (fideliteDuClient.PeutRecevoirLaCarte || SessionDuPoste.Role == NomsDesRoles.Administrateur)
        {
            Button boutonCarte = FabriqueDeControles.Bouton("Délivrer la carte", Theme, estPrincipal: fideliteDuClient.PeutRecevoirLaCarte);
            boutonCarte.Margin = new Thickness(12, 0, 0, 0);
            boutonCarte.Click += async (expediteur, evenement) => await DelivrerLaCarteDeFideliteAsync();
            ligne.Children.Add(boutonCarte);
        }
        zoneDeLaFidelite.Children.Add(ligne);
    }

    private async Task DelivrerLaCarteDeFideliteAsync()
    {
        if (clientChoisi is null)
            return;
        string? erreur = await ClientDeLaFidelite.DelivrerLaCarteAsync(clientChoisi.Identifiant);
        FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, "Carte de fidélité délivrée : la réduction s'applique dès ce billet.", Theme);
        if (erreur is null)
        {
            ClientAffiche clientFidele = clientChoisi;
            await ChargerLaFideliteDuClientAsync(clientFidele);
            if (fideliteDuClient is { ALaCarteDeFidelite: true })
                new FenetreDeLaCarteDeFidelite(clientFidele.NomComplet, fideliteDuClient) { Owner = Window.GetWindow(this) }.ShowDialog();
        }
    }

    private void AfficherLeClientChoisi()
    {
        clientChoisiAffiche.Margin = new Thickness(0, 10, 0, 0);
        if (clientChoisi is null)
        {
            clientChoisiAffiche.Foreground = Theme.TexteDiscret;
            clientChoisiAffiche.Text = "Aucun client choisi.";
            return;
        }
        clientChoisiAffiche.Foreground = clientChoisi.EstVip ? Theme.Accent : Theme.Texte;
        clientChoisiAffiche.Text = $"Client : {clientChoisi.NomComplet} · {clientChoisi.Telephone}{(clientChoisi.EstVip ? " · VIP" : "")}"
            + (clientChoisi.BesoinsParticuliers.Length > 0 ? $" · Besoins : {clientChoisi.BesoinsParticuliers}" : "");
    }

    private async Task QuandLeTypeDeVoyageChangeAsync()
    {
        bool estUnAllerRetour = listeTypeDeVoyage.SelectedItem as string == AllerRetour;
        blocDuRetour.Visibility = estUnAllerRetour ? Visibility.Visible : Visibility.Collapsed;
        if (!estUnAllerRetour || departAller is null)
        {
            departsRetourPossibles = [];
            AfficherLesAidesDesSieges();
            await planRetour.AfficherLeDepartAsync(null);
            MettreAJourLeResume();
            return;
        }

        ReponseDuServeur<List<DepartAffiche>> reponse = await ClientDesDeparts.ListerLesDepartsAVenirAsync(null);
        departsRetourPossibles = reponse.EstReussie
            ? reponse.Resultat!.Where(depart => depart.VilleDeDepart == departAller.VilleDArrivee && depart.VilleDArrivee == departAller.VilleDeDepart
                && depart.HeureDeDepart > departAller.HeureDArriveePrevue
                && (listeDesClasses.SelectedItem as string != ClassesDeVoyage.Vip || TypesDeBus.PeutAvoirDesPlacesVip(depart.TypeDeBus))).ToList()
            : [];
        listeDesDepartsRetour.Items.Clear();
        foreach (DepartAffiche depart in departsRetourPossibles)
            listeDesDepartsRetour.Items.Add(new ChoixAffiche(depart.Identifiant,
                $"{FormatsDAffichage.DateEtHeure(depart.HeureDeDepart)} · {depart.TypeDeBus} {depart.NumeroInterneDuBus} · {depart.PlacesLibres} places libres", depart.PlacesLibres > 0));
        if (listeDesDepartsRetour.Items.Count > 0)
            listeDesDepartsRetour.SelectedIndex = 0;
        AfficherLesAidesDesSieges();
        await QuandLeDepartRetourChangeAsync();
    }

    private DepartAffiche? DepartRetourChoisi
        => listeDesDepartsRetour.SelectedItem is ChoixAffiche choix && blocDuRetour.Visibility == Visibility.Visible
            ? departsRetourPossibles.FirstOrDefault(depart => depart.Identifiant == choix.Identifiant)
            : null;

    private async Task QuandLeDepartRetourChangeAsync()
    {
        await planRetour.AfficherLeDepartAsync(DepartRetourChoisi?.Identifiant);
        MettreAJourLeResume();
    }

    private void AjouterLeBagage()
    {
        if (!FormatsDAffichage.LireUnMontant(champPoidsDuBagage.Text, out decimal poids)
            || !FormatsDAffichage.LireUnEntier(champColisDuBagage.Text, out int colis)
            || !FormatsDAffichage.LireUnMontant(champFraisDuBagage.Text, out decimal frais))
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, "Le poids, le nombre de colis et les frais du bagage doivent être des nombres.", "", Theme);
            return;
        }
        var bagage = new DemandeDeBagage(champDescriptionDuBagage.Text, poids, colis, frais, caseBagageSpecial.IsChecked == true, "");
        if (bagage.Description.Trim().Length < 2)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, "Décrivez le bagage (valise, sac, carton…).", "", Theme);
            return;
        }
        bagages.Add(bagage);
        champDescriptionDuBagage.Text = "";
        champPoidsDuBagage.Text = "";
        champColisDuBagage.Text = "1";
        champFraisDuBagage.Text = "0";
        caseBagageSpecial.IsChecked = false;
        AfficherLesBagages();
        MettreAJourLeResume();
    }

    private void AfficherLesBagages()
    {
        listeDesBagages.Children.Clear();
        foreach (DemandeDeBagage bagage in bagages.ToList())
        {
            var ligne = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            Button boutonRetirer = FabriqueDeControles.Bouton("Retirer", Theme, estPrincipal: false);
            boutonRetirer.Height = 34;
            boutonRetirer.Click += (expediteur, evenement) => { bagages.Remove(bagage); AfficherLesBagages(); MettreAJourLeResume(); };
            DockPanel.SetDock(boutonRetirer, Dock.Right);
            ligne.Children.Add(boutonRetirer);
            ligne.Children.Add(FabriqueDeControles.Texte(
                $"{bagage.Description} · {bagage.PoidsEnKilos:0.#} kg · {bagage.NombreDeColis} colis · {FormatsDAffichage.Montant(bagage.Frais)}{(bagage.EstSpecial ? " · spécial" : "")}",
                14, Theme.Texte));
            listeDesBagages.Children.Add(ligne);
        }
    }

    private bool EstUneReservation => estUnePreReservation || listeTypeDeVente.SelectedItem as string == Reservation;

    private decimal CalculerLeTotal()
    {
        bool estVip = listeDesClasses.SelectedItem as string == ClassesDeVoyage.Vip;
        bool avecLaCarteDeFidelite = fideliteDuClient?.ALaCarteDeFidelite == true;
        decimal PrixDuDepart(DepartAffiche? depart)
        {
            decimal prix = depart is null ? 0 : estVip ? depart.TarifVip : depart.TarifNormal;
            return avecLaCarteDeFidelite ? ReglesDeLaFidelite.AppliquerLaReduction(prix) : prix;
        }
        return PrixDuDepart(departAller) + PrixDuDepart(DepartRetourChoisi) + bagages.Sum(bagage => bagage.Frais);
    }

    private void MettreAJourLeResume()
    {
        carteDuRepasVip.Visibility = listeDesClasses.SelectedItem as string == ClassesDeVoyage.Vip ? Visibility.Visible : Visibility.Collapsed;
        decimal total = CalculerLeTotal();
        string sieges = $"siège aller {(planAller.SiegeChoisi?.ToString() ?? "à choisir")}"
            + (blocDuRetour.Visibility == Visibility.Visible ? $" · siège retour {(planRetour.SiegeChoisi?.ToString() ?? "à choisir")}" : "");
        string texte = $"Total : {FormatsDAffichage.Montant(total)}"
            + (fideliteDuClient?.ALaCarteDeFidelite == true ? $" (fidélité -{ReglesDeLaFidelite.PourcentageDeReduction} % inclus)" : "")
            + $" · {sieges}";

        if (!estUnePreReservation)
        {
            if (!EstUneReservation && string.IsNullOrWhiteSpace(champMontantVerse.Text))
                champMontantVerse.Text = total.ToString("0");
            if (FormatsDAffichage.LireUnMontant(champMontantVerse.Text, out decimal verse)
                && listeDesModesDePaiement.SelectedItem as string == ModesDePaiement.Especes && verse > total && !EstUneReservation)
                texte += $" · Monnaie à rendre : {FormatsDAffichage.Montant(verse - total)}";
            if (EstUneReservation)
                texte += " · Réservation : acompte possible (0 si rien n'est payé maintenant)";
        }
        resumeDuPrix.Text = texte;
    }

    private async Task ValiderAsync()
    {
        if (departAller is null || clientChoisi is null || planAller.SiegeChoisi is not int siegeAller)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, "Choisissez le départ, le client et le siège de l'aller.", "", Theme);
            return;
        }
        DepartAffiche? retour = DepartRetourChoisi;
        if (blocDuRetour.Visibility == Visibility.Visible && (retour is null || planRetour.SiegeChoisi is null))
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, "Pour un aller-retour, choisissez le départ et le siège du retour.", "", Theme);
            return;
        }

        decimal montantVerse = 0;
        if (!estUnePreReservation && !string.IsNullOrWhiteSpace(champMontantVerse.Text) && !FormatsDAffichage.LireUnMontant(champMontantVerse.Text, out montantVerse))
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, "Le montant versé doit être un nombre.", "", Theme);
            return;
        }

        var demande = new DemandeDeVente(
            clientChoisi.Identifiant,
            departAller.Identifiant,
            siegeAller,
            retour?.Identifiant,
            retour is null ? null : planRetour.SiegeChoisi,
            listeDesClasses.SelectedItem as string ?? ClassesDeVoyage.Normale,
            EstUneReservation,
            montantVerse,
            listeDesModesDePaiement.SelectedItem as string ?? ModesDePaiement.Especes,
            champReference.Text,
            listeDesRepas.Text,
            bagages.ToList());

        boutonValider.IsEnabled = false;
        ReponseDuServeur<ResultatDeVente> reponse = await ClientDesBillets.VendreDesBilletsAsync(demande);
        boutonValider.IsEnabled = true;
        if (!reponse.EstReussie || !reponse.Resultat!.EstReussi)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur ?? reponse.Resultat!.Message, "", Theme);
            return;
        }

        int premierBillet = reponse.Resultat.IdentifiantsDesBillets[0];
        planAller.OublierLeSiegeChoisiApresLaVente();
        planRetour.OublierLeSiegeChoisiApresLaVente();
        await ReinitialiserLaVenteAsync();
        FabriqueDeControles.AfficherUnMessage(messageDEtat, null, reponse.Resultat.Message, Theme);
        await Navigateur.OuvrirLaPageAsync(new PageDuBillet(premierBillet, Theme, Navigateur, vientDEtreVendu: true));
    }

    private async Task ReinitialiserLaVenteAsync()
    {
        await planAller.AfficherLeDepartAsync(null);
        await planRetour.AfficherLeDepartAsync(null);
        departAller = null;
        clientChoisi = null;
        fideliteDuClient = null;
        zoneDeLaFidelite.Children.Clear();
        bagages.Clear();
        AfficherLesBagages();
        zoneDesDeparts.Content = null;
        zoneDesClientsTrouves.Content = null;
        champRechercheClient.Text = "";
        champMontantVerse.Text = "";
        champReference.Text = "";
        listeTypeDeVoyage.SelectedItem = AllerSimple;
        listeDesClasses.SelectedItem = ClassesDeVoyage.Normale;
        departChoisiAffiche.Foreground = Theme.TexteDiscret;
        departChoisiAffiche.Text = "Aucun départ choisi.";
        destinationChoisieAffichee.Visibility = Visibility.Collapsed;
        departsDuTrajet = [];
        AdapterLaClasseAuBus();
        departsRetourPossibles = [];
        listeDesDepartsRetour.Items.Clear();
        AfficherLesAidesDesSieges();
        AfficherLeClientChoisi();
        MettreAJourLeResume();
        AfficherLesEtapes();
    }
}
