using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MboaTrip.Commun.BusHealth;
using MboaTrip.Commun.Flotte;
using MboaTrip.Commun.Roles;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;
using MboaTrip.Postes.Session;

namespace MboaTrip.Postes.Ecrans.Flotte;

public class PageDuDossierDuBus : PageDeLEspace
{
    private const string OngletAlertes = "Alertes Bus Health";
    private const string OngletDepenses = "Dépenses";
    private const string OngletDocuments = "Documents";
    private const string OngletEntretiens = "Calendrier d'entretien";

    private readonly int identifiantDuBus;
    private readonly TextBlock messageDEtat;
    private readonly ContentControl zoneDuResume = new();
    private readonly ContentControl zoneDeLaMiseAJour = new();
    private readonly StackPanel barreDesOnglets = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 22, 0, 14) };
    private readonly ContentControl zoneDeLOnglet = new();

    private DossierDuBus? dossier;
    private string ongletActif = OngletAlertes;

    public PageDuDossierDuBus(int identifiantDuBus, string numeroInterne, ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base($"Dossier du bus {numeroInterne}", theme, navigateur)
    {
        this.identifiantDuBus = identifiantDuBus;
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);

        var contenu = new StackPanel();
        contenu.Children.Add(zoneDuResume);
        contenu.Children.Add(messageDEtat);
        contenu.Children.Add(zoneDeLaMiseAJour);
        contenu.Children.Add(barreDesOnglets);
        contenu.Children.Add(zoneDeLOnglet);
        Content = contenu;
    }

    private static bool LEmployePeut(string listeDeRoles) => AutorisationsDeLaFlotte.LeRoleEstDansLaListe(SessionDuPoste.Role, listeDeRoles);

    public override async Task ChargerAsync()
    {
        ReponseDuServeur<DossierDuBus> reponse = await ClientDeLaFlotte.LireLeDossierDuBusAsync(identifiantDuBus);
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }

        dossier = reponse.Resultat!;
        zoneDuResume.Content = CreerLeResume(dossier);
        zoneDeLaMiseAJour.Content = LEmployePeut(AutorisationsDeLaFlotte.RolesQuiPeuventGererLEntretien) ? CreerLaCarteDeMiseAJour(dossier) : null;
        AfficherLesOnglets();
    }

    private async Task ApresUneModificationAsync(string? erreur, string messageDeReussite)
    {
        if (erreur is null)
            await ChargerAsync();
        FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, messageDeReussite, Theme);
    }

    private UIElement CreerLeResume(DossierDuBus dossierDuBus)
    {
        BusAffiche bus = dossierDuBus.Bus;
        var resume = new DockPanel();

        var chiffres = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        chiffres.Children.Add(CreerUnChiffre("Kilométrage", FormatsDAffichage.Kilometrage(bus.Kilometrage), Theme.Texte));
        chiffres.Children.Add(CreerUnChiffre("Dépenses du mois", FormatsDAffichage.Montant(dossierDuBus.TotalDesDepensesDuMois), Theme.Texte));
        chiffres.Children.Add(CreerUnChiffre("Dépenses totales", FormatsDAffichage.Montant(dossierDuBus.TotalDesDepenses), Theme.TexteDiscret));
        DockPanel.SetDock(chiffres, Dock.Right);
        resume.Children.Add(chiffres);

        var identite = new StackPanel();
        identite.Children.Add(FabriqueDeControles.Texte($"{bus.NumeroInterne} · {bus.Immatriculation}", 24, Theme.Texte, enGras: true));
        string marqueEtModele = $"{dossierDuBus.Marque} {dossierDuBus.Modele}".Trim();
        TextBlock details = FabriqueDeControles.Texte(
            $"{bus.TypeDeBus} · {bus.CapaciteReelle} places · {marqueEtModele} ({dossierDuBus.AnneeDeMiseEnService})", 14, Theme.TexteDiscret);
        details.Margin = new Thickness(0, 4, 0, 10);
        identite.Children.Add(details);

        var badges = new WrapPanel();
        Brush couleurDuStatut = StatutsDuBus.StatutsQuiEmpechentLAffectation.Contains(bus.Statut) ? Theme.Danger : Theme.Succes;
        AjouterUnBadge(badges, bus.Statut, couleurDuStatut, Theme.Fond);
        AjouterUnBadge(badges, $"État : {bus.EtatMecanique}", Theme.FondDuMenu, Theme.Texte);
        AjouterUnBadge(badges, bus.PeutEtreAffecte ? "Peut être affecté à un départ" : "Ne peut pas être affecté",
            bus.PeutEtreAffecte ? Theme.Succes : Theme.Danger, Theme.Fond);
        identite.Children.Add(badges);
        if (!string.IsNullOrWhiteSpace(dossierDuBus.MotifDuStatut) && StatutsDuBus.StatutsQuiEmpechentLAffectation.Contains(bus.Statut))
        {
            TextBlock motif = FabriqueDeControles.Texte(
                $"Motif : {dossierDuBus.MotifDuStatut} (depuis le {FormatsDAffichage.Date(dossierDuBus.DateDuDernierChangementDeStatut)})", 13, Theme.Attention);
            motif.Margin = new Thickness(0, 8, 0, 0);
            identite.Children.Add(motif);
        }
        resume.Children.Add(identite);

        return FabriqueDeControles.Carte(resume, Theme, 24);
    }

    private static void AjouterUnBadge(WrapPanel badges, string texte, Brush couleurDuFond, Brush couleurDuTexte)
    {
        Border badge = FabriqueDeControles.Badge(texte, couleurDuFond, couleurDuTexte);
        badge.Margin = new Thickness(0, 0, 8, 4);
        badges.Children.Add(badge);
    }

    private Border CreerUnChiffre(string libelle, string valeur, Brush couleur)
    {
        var bloc = new StackPanel();
        bloc.Children.Add(FabriqueDeControles.Texte(libelle, 12, Theme.TexteDiscret));
        TextBlock texteDeLaValeur = FabriqueDeControles.Texte(valeur, 18, couleur, enGras: true);
        texteDeLaValeur.Margin = new Thickness(0, 4, 0, 0);
        bloc.Children.Add(texteDeLaValeur);
        return new Border { Child = bloc, Margin = new Thickness(28, 0, 0, 0) };
    }

    private UIElement CreerLaCarteDeMiseAJour(DossierDuBus dossierDuBus)
    {
        TextBox champKilometrage = FabriqueDeControles.ChampDeSaisie(Theme);
        champKilometrage.Text = dossierDuBus.Bus.Kilometrage.ToString();
        ComboBox listeDesEtats = FabriqueDeControles.ListeDeChoix(EtatsMecaniques.TousLesEtats, dossierDuBus.Bus.EtatMecanique);
        ComboBox listeDesStatuts = FabriqueDeControles.ListeDeChoix(StatutsDuBus.TousLesStatuts, dossierDuBus.Bus.Statut);
        TextBox champMotif = FabriqueDeControles.ChampDeSaisie(Theme);
        Button boutonEnregistrer = FabriqueDeControles.Bouton("Mettre à jour", Theme, estPrincipal: true);
        boutonEnregistrer.Click += async (expediteur, evenement) =>
        {
            if (!FormatsDAffichage.LireUnEntier(champKilometrage.Text, out int kilometrage))
            {
                FabriqueDeControles.AfficherUnMessage(messageDEtat, "Le kilométrage doit être un nombre.", "", Theme);
                return;
            }
            var demande = new DemandeDeMiseAJourDuBus(kilometrage, listeDesEtats.SelectedItem as string ?? "",
                listeDesStatuts.SelectedItem as string ?? "", champMotif.Text);
            await ApresUneModificationAsync(await ClientDeLaFlotte.MettreAJourLeBusAsync(identifiantDuBus, demande), "Bus mis à jour.");
        };

        var carte = new StackPanel();
        carte.Children.Add(FabriqueDeControles.Texte("Mettre à jour le bus", 16, Theme.Texte, enGras: true));
        TextBlock aide = FabriqueDeControles.Texte(
            "Un bus « En réparation », « Immobilisé » ou « Hors service » ne peut plus être affecté. Sa remise en service doit être validée par l'administrateur.",
            13, Theme.TexteDiscret);
        aide.Margin = new Thickness(0, 4, 0, 12);
        carte.Children.Add(aide);
        carte.Children.Add(CreerUneLigneDeFormulaire(
            ("Kilométrage", champKilometrage, 1),
            ("État mécanique", listeDesEtats, 1),
            ("Statut", listeDesStatuts, 1.1),
            ("Motif (obligatoire si le bus est arrêté)", champMotif, 2),
            ("", boutonEnregistrer, 0.9)));

        Border bordure = FabriqueDeControles.Carte(carte, Theme);
        bordure.Margin = new Thickness(0, 4, 0, 0);
        return bordure;
    }

    private Grid CreerUneLigneDeFormulaire(params (string Etiquette, Control Champ, double Proportion)[] champs)
    {
        var ligne = new Grid();
        for (int position = 0; position < champs.Length; position++)
        {
            ligne.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(champs[position].Proportion, GridUnitType.Star) });
            UIElement element = champs[position].Champ is Button bouton
                ? EnvelopperLeBouton(bouton)
                : FabriqueDeControles.ChampAvecEtiquette(champs[position].Etiquette, champs[position].Champ, Theme);
            if (element is FrameworkElement elementAvecMarge && position < champs.Length - 1)
                elementAvecMarge.Margin = new Thickness(0, 0, 12, elementAvecMarge.Margin.Bottom);
            Grid.SetColumn(element, position);
            ligne.Children.Add(element);
        }
        return ligne;
    }

    private static UIElement EnvelopperLeBouton(Button bouton)
    {
        bouton.VerticalAlignment = VerticalAlignment.Bottom;
        bouton.Margin = new Thickness(0, 0, 0, 14);
        return bouton;
    }

    private void AfficherLesOnglets()
    {
        if (dossier is null)
            return;

        barreDesOnglets.Children.Clear();
        int nombreDAlertes = dossier.Alertes.Count;
        AjouterUnOnglet(OngletAlertes, nombreDAlertes == 0 ? OngletAlertes : $"{OngletAlertes} ({nombreDAlertes})");
        AjouterUnOnglet(OngletDepenses, $"{OngletDepenses} ({dossier.Depenses.Count})");
        AjouterUnOnglet(OngletDocuments, $"{OngletDocuments} ({dossier.Documents.Count})");
        AjouterUnOnglet(OngletEntretiens, OngletEntretiens);

        zoneDeLOnglet.Content = ongletActif switch
        {
            OngletDepenses => CreerLOngletDesDepenses(dossier),
            OngletDocuments => CreerLOngletDesDocuments(dossier),
            OngletEntretiens => CreerLOngletDesEntretiens(dossier),
            _ => CreerLOngletDesAlertes(dossier)
        };
    }

    private void AjouterUnOnglet(string nomDeLOnglet, string libelle)
    {
        Button bouton = FabriqueDeControles.Bouton(libelle, Theme, estPrincipal: nomDeLOnglet == ongletActif);
        bouton.Height = 40;
        bouton.Margin = new Thickness(0, 0, 8, 0);
        bouton.Click += (expediteur, evenement) =>
        {
            ongletActif = nomDeLOnglet;
            AfficherLesOnglets();
        };
        barreDesOnglets.Children.Add(bouton);
    }

    private UIElement CreerLOngletDesAlertes(DossierDuBus dossierDuBus)
    {
        var liste = new StackPanel();
        if (dossierDuBus.Alertes.Count == 0)
        {
            liste.Children.Add(FabriqueDeControles.Carte(
                FabriqueDeControles.Texte("Aucune alerte : documents à jour, entretiens dans les temps, dépenses normales.", 15, Theme.Succes), Theme));
            return liste;
        }

        foreach (AlerteBusHealth alerte in dossierDuBus.Alertes)
            liste.Children.Add(CarteDUneAlerte(alerte, Theme));
        return liste;
    }

    public static Border CarteDUneAlerte(AlerteBusHealth alerte, ThemeDeLApplication theme, Action? quandOnClique = null)
    {
        Brush couleur = alerte.Niveau == NiveauxDAlerte.Critique ? theme.Danger : theme.Attention;
        var ligne = new DockPanel();
        Border badge = FabriqueDeControles.Badge(alerte.Niveau, couleur, theme.Fond);
        badge.Margin = new Thickness(0, 0, 14, 0);
        DockPanel.SetDock(badge, Dock.Left);
        ligne.Children.Add(badge);
        var textes = new StackPanel();
        textes.Children.Add(FabriqueDeControles.Texte($"{alerte.NumeroInterne} · {alerte.TypeDAlerte}", 15, theme.Texte, enGras: true));
        textes.Children.Add(FabriqueDeControles.Texte(alerte.Message, 14, theme.TexteDiscret));
        ligne.Children.Add(textes);

        Border carte = FabriqueDeControles.Carte(ligne, theme, 16);
        carte.BorderBrush = couleur;
        carte.Margin = new Thickness(0, 0, 0, 10);
        if (quandOnClique is not null)
        {
            carte.Cursor = System.Windows.Input.Cursors.Hand;
            carte.MouseLeftButtonUp += (expediteur, evenement) => quandOnClique();
        }
        return carte;
    }

    private UIElement CreerLOngletDesDepenses(DossierDuBus dossierDuBus)
    {
        var onglet = new StackPanel();
        if (LEmployePeut(AutorisationsDeLaFlotte.RolesQuiPeuventAjouterUneDepense))
        {
            ComboBox listeDesCategories = FabriqueDeControles.ListeDeChoix(CategoriesDeDepense.ToutesLesCategories, CategoriesDeDepense.Carburant);
            TextBox champMontant = FabriqueDeControles.ChampDeSaisie(Theme);
            DatePicker champDate = FabriqueDeControles.ChampDeDate(DateTime.Today);
            TextBox champKilometrage = FabriqueDeControles.ChampDeSaisie(Theme);
            TextBox champDescription = FabriqueDeControles.ChampDeSaisie(Theme);
            Button boutonAjouter = FabriqueDeControles.Bouton("Ajouter", Theme, estPrincipal: true);
            boutonAjouter.Click += async (expediteur, evenement) =>
            {
                if (!FormatsDAffichage.LireUnMontant(champMontant.Text, out decimal montant))
                {
                    FabriqueDeControles.AfficherUnMessage(messageDEtat, "Le montant doit être un nombre (exemple : 15000).", "", Theme);
                    return;
                }
                int? kilometrageAuCompteur = FormatsDAffichage.LireUnEntier(champKilometrage.Text, out int kilometrage) ? kilometrage : null;
                var demande = new DemandeDeDepense(listeDesCategories.SelectedItem as string ?? "", montant,
                    champDate.SelectedDate ?? DateTime.Today, champDescription.Text, kilometrageAuCompteur);
                await ApresUneModificationAsync(await ClientDeLaFlotte.AjouterUneDepenseAsync(identifiantDuBus, demande), "Dépense enregistrée.");
            };

            onglet.Children.Add(CarteDuFormulaire("Nouvelle dépense (carburant, lavage, entretien…)", CreerUneLigneDeFormulaire(
                ("Catégorie", listeDesCategories, 1.2),
                ("Montant (FCFA)", champMontant, 1),
                ("Date", champDate, 1.1),
                ("Km au compteur (facultatif)", champKilometrage, 1.1),
                ("Description", champDescription, 1.8),
                ("", boutonAjouter, 0.8))));
        }

        onglet.Children.Add(FabriqueDeControles.Tableau(
            Theme,
            ["Date", "Catégorie", "Description", "Saisie par", "Montant"],
            [1, 1.1, 2.4, 1.6, 1.2],
            dossierDuBus.Depenses.Select(depense => new LigneDuTableau(
                [
                    FormatsDAffichage.Date(depense.DateDeLaDepense),
                    depense.Categorie,
                    depense.Description,
                    depense.EnregistreePar,
                    FormatsDAffichage.Montant(depense.Montant)
                ]))));
        return onglet;
    }

    private UIElement CreerLOngletDesDocuments(DossierDuBus dossierDuBus)
    {
        var onglet = new StackPanel();
        if (LEmployePeut(AutorisationsDeLaFlotte.RolesQuiPeuventGererLesBus))
        {
            ComboBox listeDesTypes = FabriqueDeControles.ListeDeChoix(TypesDeDocument.TousLesTypes, TypesDeDocument.Assurance);
            TextBox champNumero = FabriqueDeControles.ChampDeSaisie(Theme);
            DatePicker champDelivrance = FabriqueDeControles.ChampDeDate(DateTime.Today);
            DatePicker champExpiration = FabriqueDeControles.ChampDeDate(DateTime.Today.AddYears(1));
            Button boutonAjouter = FabriqueDeControles.Bouton("Enregistrer", Theme, estPrincipal: true);
            boutonAjouter.Click += async (expediteur, evenement) =>
            {
                var demande = new DemandeDeDocument(listeDesTypes.SelectedItem as string ?? "", champNumero.Text,
                    champDelivrance.SelectedDate ?? DateTime.Today, champExpiration.SelectedDate);
                await ApresUneModificationAsync(await ClientDeLaFlotte.AjouterUnDocumentAsync(identifiantDuBus, demande), "Document enregistré.");
            };

            onglet.Children.Add(CarteDuFormulaire("Nouveau document (un renouvellement s'ajoute, l'ancien reste dans l'historique)", CreerUneLigneDeFormulaire(
                ("Type de document", listeDesTypes, 1.3),
                ("Numéro", champNumero, 1.3),
                ("Délivré le", champDelivrance, 1.1),
                ("Expire le (vide si sans fin)", champExpiration, 1.2),
                ("", boutonAjouter, 0.9))));
        }

        onglet.Children.Add(FabriqueDeControles.Tableau(
            Theme,
            ["Document", "Numéro", "Délivré le", "Expire le", "Validité"],
            [1.3, 1.4, 1, 1, 1.3],
            dossierDuBus.Documents.Select(document => new LigneDuTableau(
                [
                    document.TypeDeDocument,
                    document.Numero,
                    FormatsDAffichage.Date(document.DateDeDelivrance),
                    FormatsDAffichage.DateOuTiret(document.DateDExpiration),
                    TexteDeValidite(document)
                ],
                CouleurDeValidite(document)))));
        return onglet;
    }

    private static string TexteDeValidite(DocumentAffiche document) => document.JoursAvantExpiration switch
    {
        null => "Sans expiration",
        < 0 => $"Expiré depuis {-document.JoursAvantExpiration} j",
        0 => "Expire aujourd'hui",
        <= 30 => $"Expire dans {document.JoursAvantExpiration} j",
        _ => "Valide"
    };

    private Brush CouleurDeValidite(DocumentAffiche document) => document.JoursAvantExpiration switch
    {
        null => Theme.TexteDiscret,
        < 0 => Theme.Danger,
        <= 30 => Theme.Attention,
        _ => Theme.Succes
    };

    private UIElement CreerLOngletDesEntretiens(DossierDuBus dossierDuBus)
    {
        bool peutGererLEntretien = LEmployePeut(AutorisationsDeLaFlotte.RolesQuiPeuventGererLEntretien);
        var onglet = new StackPanel();
        if (peutGererLEntretien)
        {
            ComboBox listeDesTypes = FabriqueDeControles.ListeDeChoix(TypesDEntretien.TousLesTypes, TypesDEntretien.Vidange);
            DatePicker champDatePrevue = FabriqueDeControles.ChampDeDate(DateTime.Today.AddDays(30));
            TextBox champKilometragePrevu = FabriqueDeControles.ChampDeSaisie(Theme);
            TextBox champRemarque = FabriqueDeControles.ChampDeSaisie(Theme);
            Button boutonPlanifier = FabriqueDeControles.Bouton("Planifier", Theme, estPrincipal: true);
            boutonPlanifier.Click += async (expediteur, evenement) =>
            {
                int? kilometragePrevu = FormatsDAffichage.LireUnEntier(champKilometragePrevu.Text, out int kilometrage) ? kilometrage : null;
                var demande = new DemandeDEntretien(listeDesTypes.SelectedItem as string ?? "",
                    champDatePrevue.SelectedDate ?? DateTime.Today, kilometragePrevu, champRemarque.Text);
                await ApresUneModificationAsync(await ClientDeLaFlotte.PlanifierUnEntretienAsync(identifiantDuBus, demande), "Entretien planifié.");
            };

            onglet.Children.Add(CarteDuFormulaire("Planifier un entretien", CreerUneLigneDeFormulaire(
                ("Type d'entretien", listeDesTypes, 1.3),
                ("Date prévue", champDatePrevue, 1.1),
                ("Ou au kilométrage (facultatif)", champKilometragePrevu, 1.2),
                ("Remarque", champRemarque, 1.8),
                ("", boutonPlanifier, 0.9))));
        }

        onglet.Children.Add(FabriqueDeControles.Tableau(
            Theme,
            ["Entretien", "Prévu le", "Km prévu", "Remarque", "État"],
            [1.2, 1, 1, 2, 1.4],
            dossierDuBus.Entretiens.Select(entretien => new LigneDuTableau(
                [
                    entretien.TypeDEntretien,
                    FormatsDAffichage.Date(entretien.DatePrevue),
                    entretien.KilometragePrevu is int kilometrage ? FormatsDAffichage.Kilometrage(kilometrage) : "—",
                    entretien.Remarque,
                    entretien.EstEffectue
                        ? $"Effectué le {FormatsDAffichage.DateOuTiret(entretien.DateEffectuee)}"
                        : peutGererLEntretien ? "À faire · cliquer si fait" : "À faire"
                ],
                entretien.EstEffectue ? Theme.Succes : Theme.Attention,
                entretien.EstEffectue || !peutGererLEntretien ? null : () => _ = ConfirmerLEntretienEffectueAsync(entretien)))));
        return onglet;
    }

    private async Task ConfirmerLEntretienEffectueAsync(EntretienAffiche entretien)
    {
        MessageBoxResult reponse = MessageBox.Show(
            $"Confirmez-vous que l'entretien « {entretien.TypeDEntretien} » a été fait aujourd'hui ?",
            "MboaTrip · Entretien effectué", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (reponse != MessageBoxResult.Yes)
            return;
        await ApresUneModificationAsync(await ClientDeLaFlotte.MarquerLEntretienCommeEffectueAsync(entretien.Identifiant), "Entretien marqué comme effectué.");
    }

    private Border CarteDuFormulaire(string titre, UIElement ligneDeFormulaire)
    {
        var contenu = new StackPanel();
        TextBlock texteDuTitre = FabriqueDeControles.Texte(titre, 15, Theme.Texte, enGras: true);
        texteDuTitre.Margin = new Thickness(0, 0, 0, 10);
        contenu.Children.Add(texteDuTitre);
        contenu.Children.Add(ligneDeFormulaire);
        Border carte = FabriqueDeControles.Carte(contenu, Theme, 18);
        carte.Margin = new Thickness(0, 0, 0, 14);
        return carte;
    }
}
