using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MboaTrip.Commun.Comptes;
using MboaTrip.Commun.Personnel;
using MboaTrip.Commun.Planning;
using MboaTrip.Commun.Roles;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Ecrans.Planning;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;

namespace MboaTrip.Postes.Ecrans.Personnel;

public class PageDeLaFicheDEmploye : PageDeLEspace
{
    private const string OngletMissionsAVenir = "Missions à venir";
    private const string OngletHistorique = "Historique des missions";
    private const string OngletIncidents = "Incidents";

    private readonly int identifiantDeLEmploye;
    private readonly StackPanel contenu = new();
    private readonly TextBlock messageDEtat;
    private readonly StackPanel barreDesOnglets = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 20, 0, 12) };
    private readonly ContentControl zoneDeLOnglet = new();
    private FicheDEmploye? fiche;
    private string ongletActif = OngletMissionsAVenir;

    public PageDeLaFicheDEmploye(int identifiantDeLEmploye, string nomComplet, ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base($"Fiche de {nomComplet}", theme, navigateur)
    {
        this.identifiantDeLEmploye = identifiantDeLEmploye;
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        Content = contenu;
    }

    private bool PartEnMission => fiche is not null
        && AutorisationsDuPersonnel.LeRoleEstDansLaListe(fiche.Compte.Role, AutorisationsDuPersonnel.RolesQuiPartentEnMission);

    public override async Task ChargerAsync()
    {
        ReponseDuServeur<FicheDEmploye> reponse = await ClientDuPersonnel.LireLaFicheDeLEmployeAsync(identifiantDeLEmploye);
        contenu.Children.Clear();
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            contenu.Children.Add(messageDEtat);
            return;
        }

        fiche = reponse.Resultat!;
        contenu.Children.Add(CreerLEnTete(fiche));
        contenu.Children.Add(CreerLesActionsSurLeCompte(fiche.Compte));
        contenu.Children.Add(messageDEtat);
        if (PartEnMission)
            contenu.Children.Add(CreerLesChiffres(fiche));
        if (fiche.Compte.Role == NomsDesRoles.Chauffeur)
            contenu.Children.Add(CreerLaCarteDuPermis(fiche));
        contenu.Children.Add(barreDesOnglets);
        contenu.Children.Add(zoneDeLOnglet);
        AfficherLesOnglets();
    }

    private async Task ApresUneActionAsync(string? erreur, string messageDeReussite)
    {
        if (erreur is null)
            await ChargerAsync();
        FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, messageDeReussite, Theme);
    }

    private Border CreerLEnTete(FicheDEmploye ficheDeLEmploye)
    {
        CompteAffiche compte = ficheDeLEmploye.Compte;
        var bloc = new StackPanel();
        bloc.Children.Add(FabriqueDeControles.Texte(compte.NomComplet, 26, Theme.Texte, enGras: true));
        string derniereConnexion = ficheDeLEmploye.DateDeDerniereConnexion is DateTime date ? FormatsDAffichage.DateEtHeure(date) : "jamais";
        TextBlock details = FabriqueDeControles.Texte(
            $"{compte.Role} · téléphone {compte.Telephone} · compte créé le {FormatsDAffichage.Date(compte.DateDeCreation)} · dernière connexion : {derniereConnexion}",
            14, Theme.TexteDiscret);
        details.Margin = new Thickness(0, 4, 0, 10);
        bloc.Children.Add(details);
        Brush couleurDuStatut = compte.Statut switch
        {
            StatutsDuCompte.Actif => Theme.Succes,
            StatutsDuCompte.EnAttenteDeValidation => Theme.Attention,
            _ => Theme.Danger
        };
        bloc.Children.Add(FabriqueDeControles.Badge(compte.Statut, couleurDuStatut, Theme.Fond));
        return FabriqueDeControles.Carte(bloc, Theme, 24);
    }

    private UIElement CreerLesActionsSurLeCompte(CompteAffiche compte)
    {
        var actions = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) };

        void AjouterUneAction(string libelle, bool estPrincipale, Func<Task> action)
        {
            Button bouton = FabriqueDeControles.Bouton(libelle, Theme, estPrincipale);
            bouton.Height = 42;
            bouton.Margin = new Thickness(0, 0, 10, 8);
            bouton.Click += async (expediteur, evenement) => await action();
            actions.Children.Add(bouton);
        }

        if (compte.Statut == StatutsDuCompte.EnAttenteDeValidation)
            AjouterUneAction("Valider ce compte", true, async () =>
                await ApresUneActionAsync(await ClientDuPersonnel.ValiderUnCompteAsync(compte.Identifiant), "Compte validé : l'employé peut se connecter."));
        if (compte.Statut == StatutsDuCompte.Actif)
            AjouterUneAction("Désactiver le compte", false, async () =>
            {
                if (MessageBox.Show($"Désactiver le compte de {compte.NomComplet} ? Il ne pourra plus se connecter.", "MboaTrip · Désactivation",
                        MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                    await ApresUneActionAsync(await ClientDuPersonnel.DesactiverUnCompteAsync(compte.Identifiant), "Compte désactivé.");
            });
        if (compte.Statut == StatutsDuCompte.Desactive)
            AjouterUneAction("Réactiver le compte", true, async () =>
                await ApresUneActionAsync(await ClientDuPersonnel.ReactiverUnCompteAsync(compte.Identifiant), "Compte réactivé."));
        AjouterUneAction("Réinitialiser le mot de passe", false, async () => await ReinitialiserLeMotDePasseAsync(compte));
        return actions;
    }

    private async Task ReinitialiserLeMotDePasseAsync(CompteAffiche compte)
    {
        string motDePasseTemporaire = GenerateurDeMotDePasseTemporaire.Generer();
        if (MessageBox.Show($"Donner un nouveau mot de passe temporaire à {compte.NomComplet} ?", "MboaTrip · Mot de passe oublié",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        string? erreur = await ClientDuPersonnel.ReinitialiserLeMotDePasseAsync(compte.Identifiant, motDePasseTemporaire);
        FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, "Mot de passe réinitialisé.", Theme);
        if (erreur is null)
            MessageBox.Show($"Nouveau mot de passe temporaire de {compte.NomComplet} :\n\n{motDePasseTemporaire}\n\nIl devra le changer à sa prochaine connexion.",
                "MboaTrip · Mot de passe temporaire", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private UIElement CreerLesChiffres(FicheDEmploye ficheDeLEmploye)
    {
        var chiffres = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
        string disponibilite = ficheDeLEmploye.DisponibleAPartirDe is DateTime finDuRepos
            ? $"En repos jusqu'au {FormatsDAffichage.DateEtHeure(finDuRepos)}"
            : "Disponible maintenant";
        chiffres.Children.Add(CreerUnChiffre("Disponibilité", disponibilite, ficheDeLEmploye.DisponibleAPartirDe is null ? Theme.Succes : Theme.Attention));
        chiffres.Children.Add(CreerUnChiffre("Heures de mission cette semaine", $"{ficheDeLEmploye.HeuresDeMissionCetteSemaine:0.#} h", Theme.Texte));
        chiffres.Children.Add(CreerUnChiffre("Missions terminées", ficheDeLEmploye.NombreDeMissionsTerminees.ToString(), Theme.Texte));
        chiffres.Children.Add(CreerUnChiffre("Note moyenne", ficheDeLEmploye.NoteMoyenne is double note ? $"{note:0.0} / 5" : "—", Theme.Accent));
        return chiffres;
    }

    private Border CreerUnChiffre(string libelle, string valeur, Brush couleur)
    {
        var bloc = new StackPanel();
        bloc.Children.Add(FabriqueDeControles.Texte(libelle, 12, Theme.TexteDiscret));
        TextBlock texteDeLaValeur = FabriqueDeControles.Texte(valeur, 18, couleur, enGras: true);
        texteDeLaValeur.Margin = new Thickness(0, 4, 0, 0);
        bloc.Children.Add(texteDeLaValeur);
        Border carte = FabriqueDeControles.Carte(bloc, Theme, 16);
        carte.Width = 230;
        carte.Margin = new Thickness(0, 0, 12, 12);
        return carte;
    }

    private Border CreerLaCarteDuPermis(FicheDEmploye ficheDeLEmploye)
    {
        TextBox champNumero = FabriqueDeControles.ChampDeSaisie(Theme);
        champNumero.Text = ficheDeLEmploye.NumeroDuPermis;
        ComboBox listeDesCategories = FabriqueDeControles.ListeDeChoix(CategoriesDePermis.ToutesLesCategories,
            string.IsNullOrEmpty(ficheDeLEmploye.CategorieDuPermis) ? CategoriesDePermis.CategoriePourTransporterDesPassagers : ficheDeLEmploye.CategorieDuPermis);
        DatePicker champExpiration = FabriqueDeControles.ChampDeDate(ficheDeLEmploye.DateDExpirationDuPermis);
        Button boutonEnregistrer = FabriqueDeControles.Bouton("Enregistrer le permis", Theme, estPrincipal: true);
        boutonEnregistrer.VerticalAlignment = VerticalAlignment.Bottom;
        boutonEnregistrer.Margin = new Thickness(0, 0, 0, 14);
        boutonEnregistrer.Click += async (expediteur, evenement) =>
        {
            if (champExpiration.SelectedDate is not DateTime dateDExpiration)
            {
                FabriqueDeControles.AfficherUnMessage(messageDEtat, "Choisissez la date d'expiration du permis.", "", Theme);
                return;
            }
            var demande = new DemandeDePermis(champNumero.Text, listeDesCategories.SelectedItem as string ?? "", dateDExpiration);
            await ApresUneActionAsync(await ClientDuPersonnel.MettreAJourLePermisAsync(identifiantDeLEmploye, demande), "Permis enregistré.");
        };

        string etatDuPermis = ficheDeLEmploye.JoursAvantExpirationDuPermis switch
        {
            null => "Date d'expiration non renseignée : Smart Planning le signalera à chaque mission.",
            < 0 => $"Permis expiré depuis {-ficheDeLEmploye.JoursAvantExpirationDuPermis} jour(s) : ce chauffeur ne peut pas être programmé.",
            <= 30 => $"Le permis expire dans {ficheDeLEmploye.JoursAvantExpirationDuPermis} jour(s).",
            _ => $"Permis valable jusqu'au {FormatsDAffichage.DateOuTiret(ficheDeLEmploye.DateDExpirationDuPermis)}."
        };
        Brush couleurDeLEtat = ficheDeLEmploye.JoursAvantExpirationDuPermis switch
        {
            null => Theme.Attention,
            < 0 => Theme.Danger,
            <= 30 => Theme.Attention,
            _ => Theme.Succes
        };

        var ligne = new Grid();
        double[] proportions = [1.4, 0.7, 1.1, 1];
        UIElement[] elements =
        [
            FabriqueDeControles.ChampAvecEtiquette("Numéro du permis", champNumero, Theme),
            FabriqueDeControles.ChampAvecEtiquette("Catégorie", listeDesCategories, Theme),
            FabriqueDeControles.ChampAvecEtiquette("Date d'expiration", champExpiration, Theme),
            boutonEnregistrer
        ];
        for (int position = 0; position < elements.Length; position++)
        {
            ligne.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(proportions[position], GridUnitType.Star) });
            if (elements[position] is StackPanel bloc)
                bloc.Margin = new Thickness(0, 0, 12, 0);
            Grid.SetColumn(elements[position], position);
            ligne.Children.Add(elements[position]);
        }

        var contenuDeLaCarte = new StackPanel();
        contenuDeLaCarte.Children.Add(FabriqueDeControles.Texte("Permis de conduire", 16, Theme.Texte, enGras: true));
        TextBlock texteDeLEtat = FabriqueDeControles.Texte(etatDuPermis, 14, couleurDeLEtat);
        texteDeLEtat.Margin = new Thickness(0, 4, 0, 12);
        contenuDeLaCarte.Children.Add(texteDeLEtat);
        contenuDeLaCarte.Children.Add(ligne);
        Border carte = FabriqueDeControles.Carte(contenuDeLaCarte, Theme);
        carte.Margin = new Thickness(0, 4, 0, 0);
        return carte;
    }

    private void AfficherLesOnglets()
    {
        if (fiche is null)
            return;

        barreDesOnglets.Children.Clear();
        if (PartEnMission)
        {
            AjouterUnOnglet(OngletMissionsAVenir, $"{OngletMissionsAVenir} ({fiche.MissionsAVenir.Count})");
            AjouterUnOnglet(OngletHistorique, OngletHistorique);
        }
        else if (ongletActif != OngletIncidents)
            ongletActif = OngletIncidents;
        AjouterUnOnglet(OngletIncidents, $"{OngletIncidents} ({fiche.Incidents.Count})");

        zoneDeLOnglet.Content = ongletActif switch
        {
            OngletHistorique => TableauDesMissions.Creer(Theme, fiche.HistoriqueDesMissions, OuvrirLaMission),
            OngletIncidents => CreerLOngletDesIncidents(fiche),
            _ => TableauDesMissions.Creer(Theme, fiche.MissionsAVenir, OuvrirLaMission)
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

    private void OuvrirLaMission(MissionAffichee mission)
        => _ = Navigateur.OuvrirLaPageAsync(new PageDeLaMission(mission.Identifiant, Theme, Navigateur));

    private UIElement CreerLOngletDesIncidents(FicheDEmploye ficheDeLEmploye)
    {
        ComboBox listeDesTypes = FabriqueDeControles.ListeDeChoix(TypesDIncident.TousLesTypes, TypesDIncident.Retard);
        ComboBox listeDesGravites = FabriqueDeControles.ListeDeChoix(GravitesDIncident.ToutesLesGravites, GravitesDIncident.Faible);
        DatePicker champDate = FabriqueDeControles.ChampDeDate(DateTime.Today);
        TextBox champDescription = FabriqueDeControles.ChampDeSaisie(Theme);
        Button boutonAjouter = FabriqueDeControles.Bouton("Enregistrer l'incident", Theme, estPrincipal: true);
        boutonAjouter.HorizontalAlignment = HorizontalAlignment.Left;
        boutonAjouter.Click += async (expediteur, evenement) =>
        {
            var demande = new DemandeDIncident(listeDesTypes.SelectedItem as string ?? "", listeDesGravites.SelectedItem as string ?? "",
                champDate.SelectedDate ?? DateTime.Today, champDescription.Text);
            await ApresUneActionAsync(await ClientDuPersonnel.AjouterUnIncidentAsync(identifiantDeLEmploye, demande), "Incident enregistré.");
        };

        var formulaire = new StackPanel();
        formulaire.Children.Add(FabriqueDeControles.Texte("Nouvel incident", 15, Theme.Texte, enGras: true));
        var ligne = new Grid { Margin = new Thickness(0, 10, 0, 0) };
        double[] proportions = [1.3, 1, 1.1];
        UIElement[] champs =
        [
            FabriqueDeControles.ChampAvecEtiquette("Type", listeDesTypes, Theme),
            FabriqueDeControles.ChampAvecEtiquette("Gravité", listeDesGravites, Theme),
            FabriqueDeControles.ChampAvecEtiquette("Date", champDate, Theme)
        ];
        for (int position = 0; position < champs.Length; position++)
        {
            ligne.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(proportions[position], GridUnitType.Star) });
            ((FrameworkElement)champs[position]).Margin = new Thickness(0, 0, position < champs.Length - 1 ? 12 : 0, 0);
            Grid.SetColumn(champs[position], position);
            ligne.Children.Add(champs[position]);
        }
        formulaire.Children.Add(ligne);
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Ce qui s'est passé", champDescription, Theme));
        formulaire.Children.Add(boutonAjouter);
        Border carte = FabriqueDeControles.Carte(formulaire, Theme, 18);
        carte.Margin = new Thickness(0, 0, 0, 14);

        var onglet = new StackPanel();
        onglet.Children.Add(carte);
        onglet.Children.Add(FabriqueDeControles.Tableau(
            Theme,
            ["Date", "Type", "Ce qui s'est passé", "Saisi par", "Gravité"],
            [1, 1.3, 3, 1.4, 0.9],
            ficheDeLEmploye.Incidents.Select(incident => new LigneDuTableau(
                [FormatsDAffichage.Date(incident.DateDeLIncident), incident.TypeDIncident, incident.Description, incident.EnregistrePar, incident.Gravite],
                incident.Gravite switch
                {
                    GravitesDIncident.Grave => Theme.Danger,
                    GravitesDIncident.Moyenne => Theme.Attention,
                    _ => Theme.TexteDiscret
                }))));
        return onglet;
    }
}
