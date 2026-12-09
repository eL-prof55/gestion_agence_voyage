using MboaTrip.Postes.Ecrans.Reparations;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MboaTrip.Commun.Alertes;
using MboaTrip.Commun.Caisses;
using MboaTrip.Commun.Flotte;
using MboaTrip.Commun.Roles;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Ecrans.Alertes;
using MboaTrip.Postes.Ecrans.BusHealth;
using MboaTrip.Postes.Ecrans.Caisses;
using MboaTrip.Postes.Ecrans.Securite;
using MboaTrip.Postes.Ecrans.Flotte;
using MboaTrip.Postes.Ecrans.Personnel;
using MboaTrip.Postes.Ecrans.Planning;
using MboaTrip.Commun.Comptes;
using MboaTrip.Commun.Departs;
using MboaTrip.Postes.Ecrans.Departs;
using MboaTrip.Commun.Planning;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;
using MboaTrip.Postes.Session;

namespace MboaTrip.Postes.Ecrans.Accueil;

public class PageDAccueil : PageDeLEspace
{
    private static readonly Dictionary<string, string> EcransAVenirParEspace = new()
    {
        [NomsDesRoles.Administrateur] = "Tout est en place. Pensez à copier chaque semaine le dossier des sauvegardes sur une clé USB rangée hors de l'agence.",
        [NomsDesRoles.Caissiere] = "Votre caisse est dans « Ma caisse » : ouvrez-la avant de vendre, clôturez-la en fin de service.",
        [NomsDesRoles.Receptionniste] = "Vous programmez les voyages : « Smart Planning » (bus, chauffeur, hôtesse) et « Départs ». « Tableau des départs » pour orienter les voyageurs.",
        [NomsDesRoles.Hotesse] = "« Ma mission du jour » : contrôle du bus, passagers, repas VIP, embarquement. « Ma route » : l'itinéraire et les radars.",
        [NomsDesRoles.Chauffeur] = "« Ma route » : l'itinéraire de votre voyage, la durée, les radars, et le simulateur de conduite.",
        [NomsDesRoles.Comptable] = "« Carburant et dépenses » : chaque plein et chaque dépense des bus. « Rapports » : rapport du jour, du mois ou d'une période, en PDF et par e-mail.",
        [NomsDesRoles.Reparateur] = "« Pannes et signalements » : les appels des chauffeurs et les pannes arrivent ici. Puis « Interventions mécaniques » : diagnostic, pièces, entretien, puis validation par l'administrateur."
    };

    private readonly EspaceDeTravail espace;
    private readonly WrapPanel zoneDesChiffres = new();
    private readonly TextBlock messageDEtat;

    public PageDAccueil(EspaceDeTravail espace, ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base(MenuDeLEspace.LibelleAccueil, theme, navigateur)
    {
        this.espace = espace;
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);

        var contenu = new StackPanel { MaxWidth = 980, HorizontalAlignment = HorizontalAlignment.Left };
        contenu.Children.Add(FabriqueDeControles.Texte($"Bienvenue {SessionDuPoste.NomComplet}", 30, theme.Texte, enGras: true));
        TextBlock description = FabriqueDeControles.Texte($"Espace {espace.Titre} · {espace.Description}.", 16, theme.TexteDiscret);
        description.Margin = new Thickness(0, 6, 0, 24);
        contenu.Children.Add(description);
        contenu.Children.Add(zoneDesChiffres);
        contenu.Children.Add(messageDEtat);

        string ecransAVenir = EcransAVenirParEspace.TryGetValue(espace.RoleConcerne, out string? texte) ? texte : "";
        var carteAVenir = new StackPanel();
        carteAVenir.Children.Add(FabriqueDeControles.Texte("Bientôt dans cet espace", 16, theme.Texte, enGras: true));
        TextBlock texteAVenir = FabriqueDeControles.Texte(ecransAVenir, 14, theme.TexteDiscret);
        texteAVenir.Margin = new Thickness(0, 6, 0, 0);
        carteAVenir.Children.Add(texteAVenir);
        Border carte = FabriqueDeControles.Carte(carteAVenir, theme);
        carte.Margin = new Thickness(0, 16, 0, 0);
        contenu.Children.Add(carte);

        Content = contenu;
    }

    public override async Task ChargerAsync()
    {
        zoneDesChiffres.Children.Clear();
        messageDEtat.Text = "";
        await AjouterLeRappelDeLaDoubleAuthentificationAsync();
        if (AutorisationsDesCaisses.LeRoleEstDansLaListe(espace.RoleConcerne, AutorisationsDesCaisses.RolesQuiRecoiventLesAlertes))
            await AjouterLesChiffresDesAlertesEtDesCaissesAsync();
        if (espace.RoleConcerne == NomsDesRoles.Caissiere)
            await AjouterLEtatDeMaCaisseAsync();
        if (AutorisationsDesDeparts.LeRoleEstDansLaListe(espace.RoleConcerne, AutorisationsDesDeparts.RolesQuiPeuventConsulter))
            await AjouterLesChiffresDesDepartsAsync();
        if (AutorisationsDuPersonnel.LeRoleEstDansLaListe(espace.RoleConcerne, AutorisationsDuPersonnel.RolesQuiPeuventGererLePersonnel))
            await AjouterLesChiffresDuPersonnelAsync();
        if (AutorisationsDeLaFlotte.LeRoleEstDansLaListe(espace.RoleConcerne, AutorisationsDeLaFlotte.RolesQuiVoientLeMenuDeLaFlotte))
            await AjouterLesChiffresDeLaFlotteAsync();
        if (AutorisationsDeLaFlotte.LeRoleEstDansLaListe(espace.RoleConcerne, AutorisationsDeLaFlotte.RolesQuiSuiventLeCarburantEtLesDepenses))
            await AjouterLesChiffresDesDepensesAsync();
        if (AutorisationsDeLaFlotte.LeRoleEstDansLaListe(espace.RoleConcerne, AutorisationsDeLaFlotte.RolesQuiPeuventGererLEntretien))
            await AjouterLesChiffresDeLEntretienAsync();
    }

    private async Task AjouterLeRappelDeLaDoubleAuthentificationAsync()
    {
        ReponseDuServeur<MboaTrip.Commun.Securite.EtatDeMaDoubleAuthentification> etat = await ClientDeLaSecurite.LireMaDoubleAuthentificationAsync();
        if (etat.EstReussie && etat.Resultat!.EstObligatoirePourMonRole && !etat.Resultat.EstActivee)
            zoneDesChiffres.Children.Add(CreerUnChiffre("Sécurité : code à 6 chiffres", "À activer", Theme.Danger,
                () => Navigateur.OuvrirLaPageAsync(new PageDeMaSecurite(Theme, Navigateur))));
    }

    private async Task AjouterLesChiffresDesAlertesEtDesCaissesAsync()
    {
        ReponseDuServeur<List<AlerteDeLAgenceAffichee>> alertes = await ClientDesAlertes.ListerLesAlertesAsync(seulementLesNonTraitees: true);
        if (alertes.EstReussie)
            zoneDesChiffres.Children.Add(CreerUnChiffre("Alertes à traiter", alertes.Resultat!.Count.ToString(),
                alertes.Resultat.Count > 0 ? Theme.Danger : Theme.Succes,
                () => Navigateur.OuvrirLaPageAsync(new PageDesAlertes(Theme, Navigateur))));

        ReponseDuServeur<List<SessionDeCaisseAffichee>> sessions = await ClientDesCaisses.ListerLesSessionsAsync(1);
        if (sessions.EstReussie)
        {
            zoneDesChiffres.Children.Add(CreerUnChiffre("Encaissé aujourd'hui",
                FormatsDAffichage.Montant(sessions.Resultat!.Sum(session => session.TotalDesVentes)), Theme.Succes,
                () => Navigateur.OuvrirLaPageAsync(new PageDesSessionsDeCaisse(Theme, Navigateur))));
            zoneDesChiffres.Children.Add(CreerUnChiffre("Caisses ouvertes",
                sessions.Resultat.Count(session => session.Statut == StatutsDeLaSessionDeCaisse.Ouverte).ToString(), Theme.Texte,
                () => Navigateur.OuvrirLaPageAsync(new PageDesSessionsDeCaisse(Theme, Navigateur))));
        }
    }

    private async Task AjouterLEtatDeMaCaisseAsync()
    {
        ReponseDuServeur<EtatDesCaisses> etat = await ClientDesCaisses.LireLEtatDesCaissesAsync();
        if (!etat.EstReussie)
            return;
        SessionDeCaisseAffichee? maSession = etat.Resultat!.MaSessionOuverte;
        zoneDesChiffres.Children.Add(CreerUnChiffre("Ma caisse", maSession is null ? "Fermée" : "Ouverte",
            maSession is null ? Theme.Attention : Theme.Succes,
            () => Navigateur.OuvrirLaPageAsync(new PageDeMaCaisse(Theme, Navigateur))));
        if (maSession is not null)
            zoneDesChiffres.Children.Add(CreerUnChiffre("Espèces attendues", FormatsDAffichage.Montant(maSession.EspecesTheoriques), Theme.Accent,
                () => Navigateur.OuvrirLaPageAsync(new PageDeMaCaisse(Theme, Navigateur))));
    }

    private async Task AjouterLesChiffresDesDepartsAsync()
    {
        ReponseDuServeur<List<DepartAffiche>> reponse = await ClientDesDeparts.ListerLesDepartsDuJourAsync(DateTime.Today);
        if (!reponse.EstReussie)
            return;
        List<DepartAffiche> departsDuJour = reponse.Resultat!.Where(depart => depart.Etat != EtatsDuDepart.Annule).ToList();
        zoneDesChiffres.Children.Add(CreerUnChiffre("Départs aujourd'hui", departsDuJour.Count.ToString(), Theme.Texte,
            () => Navigateur.OuvrirLaPageAsync(new PageDesDeparts(Theme, Navigateur))));
        zoneDesChiffres.Children.Add(CreerUnChiffre("Places libres aujourd'hui", departsDuJour.Sum(depart => depart.PlacesLibres).ToString(), Theme.Succes,
            () => Navigateur.OuvrirLaPageAsync(new PageDesDeparts(Theme, Navigateur))));
    }

    private async Task AjouterLesChiffresDuPersonnelAsync()
    {
        ReponseDuServeur<List<CompteAffiche>> comptes = await ClientDuPersonnel.ListerLesComptesAsync();
        if (comptes.EstReussie)
            zoneDesChiffres.Children.Add(CreerUnChiffre("Comptes à valider",
                comptes.Resultat!.Count(compte => compte.Statut == StatutsDuCompte.EnAttenteDeValidation).ToString(), Theme.Attention,
                () => Navigateur.OuvrirLaPageAsync(new PageDuPersonnel(Theme, Navigateur))));

        ReponseDuServeur<List<ConflitDePlanning>> conflits = await ClientDuPlanning.DetecterLesConflitsAsync();
        if (conflits.EstReussie)
            zoneDesChiffres.Children.Add(CreerUnChiffre("Conflits de planning", conflits.Resultat!.Count.ToString(),
                conflits.Resultat.Count > 0 ? Theme.Danger : Theme.Succes,
                () => Navigateur.OuvrirLaPageAsync(new PageSmartPlanning(Theme, Navigateur))));
    }

    private async Task AjouterLesChiffresDeLaFlotteAsync()
    {
        ReponseDuServeur<List<BusAffiche>> reponse = await ClientDeLaFlotte.ListerLesBusAsync();
        if (!reponse.EstReussie)
        {
            messageDEtat.Foreground = Theme.Danger;
            messageDEtat.Text = reponse.Erreur;
            return;
        }

        List<BusAffiche> flotte = reponse.Resultat!;
        zoneDesChiffres.Children.Add(CreerUnChiffre("Bus dans la flotte", flotte.Count.ToString(), Theme.Texte,
            () => Navigateur.OuvrirLaPageAsync(new PageDeLaFlotte(Theme, Navigateur))));
        zoneDesChiffres.Children.Add(CreerUnChiffre("Bus affectables", flotte.Count(bus => bus.PeutEtreAffecte).ToString(), Theme.Succes,
            () => Navigateur.OuvrirLaPageAsync(new PageDeLaFlotte(Theme, Navigateur))));
        zoneDesChiffres.Children.Add(CreerUnChiffre("Immobilisés ou en réparation",
            flotte.Count(bus => StatutsDuBus.StatutsQuiEmpechentLAffectation.Contains(bus.Statut)).ToString(), Theme.Attention,
            () => Navigateur.OuvrirLaPageAsync(new PageDeLaFlotte(Theme, Navigateur))));
        bool leRoleVoitBusHealth = AutorisationsDeLaFlotte.LeRoleEstDansLaListe(SessionDuPoste.Role, AutorisationsDeLaFlotte.RolesQuiConsultentBusHealth);
        zoneDesChiffres.Children.Add(CreerUnChiffre(leRoleVoitBusHealth ? "Alertes critiques" : "Bus à réparer", flotte.Sum(bus => bus.NombreDAlertesCritiques).ToString(), Theme.Danger,
            () => leRoleVoitBusHealth
                ? Navigateur.OuvrirLaPageAsync(new PageBusHealth(Theme, Navigateur))
                : Navigateur.OuvrirLaPageAsync(new PageDesInterventions(Theme, Navigateur))));
    }

    private async Task AjouterLesChiffresDesDepensesAsync()
    {
        DateTime debutDuMois = new(DateTime.Today.Year, DateTime.Today.Month, 1);
        ReponseDuServeur<List<DepenseDeLaFlotte>> depenses = await ClientDeLaFlotte.ListerLesDepensesDeLaFlotteAsync(debutDuMois);
        if (!depenses.EstReussie)
            return;
        decimal carburantDuMois = depenses.Resultat!.Where(depense => depense.Categorie == CategoriesDeDepense.Carburant).Sum(depense => depense.Montant);
        zoneDesChiffres.Children.Add(CreerUnChiffre("Carburant ce mois", FormatsDAffichage.Montant(carburantDuMois), Theme.Accent,
            () => Navigateur.OuvrirLaPageAsync(new PageDuCarburantEtDesDepenses(Theme, Navigateur))));
        zoneDesChiffres.Children.Add(CreerUnChiffre("Dépenses des bus ce mois", FormatsDAffichage.Montant(depenses.Resultat.Sum(depense => depense.Montant)), Theme.Texte,
            () => Navigateur.OuvrirLaPageAsync(new PageDuCarburantEtDesDepenses(Theme, Navigateur))));
    }

    private async Task AjouterLesChiffresDeLEntretienAsync()
    {
        ReponseDuServeur<List<EntretienDeLaFlotte>> entretiens = await ClientDeLaFlotte.ListerLesEntretiensDeLaFlotteAsync();
        if (!entretiens.EstReussie)
            return;
        zoneDesChiffres.Children.Add(CreerUnChiffre("Entretiens en retard", entretiens.Resultat!.Count(entretien => entretien.EstEnRetard).ToString(), Theme.Danger,
            () => Navigateur.OuvrirLaPageAsync(new PageDeLEntretienDesBus(Theme, Navigateur))));
        zoneDesChiffres.Children.Add(CreerUnChiffre("Entretiens à faire (7 jours)",
            entretiens.Resultat.Count(entretien => !entretien.EstEffectue && entretien.DatePrevue <= DateTime.Today.AddDays(7)).ToString(), Theme.Attention,
            () => Navigateur.OuvrirLaPageAsync(new PageDeLEntretienDesBus(Theme, Navigateur))));
    }

    private Border CreerUnChiffre(string libelle, string valeur, Brush couleurDeLaValeur, Func<Task> quandOnClique)
    {
        var contenu = new StackPanel();
        contenu.Children.Add(FabriqueDeControles.Texte(libelle, 13, Theme.TexteDiscret));
        TextBlock texteDeLaValeur = FabriqueDeControles.Texte(valeur, 34, couleurDeLaValeur, enGras: true);
        texteDeLaValeur.Margin = new Thickness(0, 6, 0, 0);
        contenu.Children.Add(texteDeLaValeur);

        Border carte = FabriqueDeControles.Carte(contenu, Theme);
        carte.Width = 220;
        carte.Margin = new Thickness(0, 0, 16, 16);
        carte.Cursor = System.Windows.Input.Cursors.Hand;
        carte.MouseLeftButtonUp += async (expediteur, evenement) => await quandOnClique();
        return carte;
    }
}
