using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.Rapports;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;

namespace MboaTrip.Postes.Ecrans.Rapports;

public class PageDesRapports : PageDeLEspace
{
    private const string PeriodeAujourdhui = "Aujourd'hui";
    private const string PeriodeHier = "Hier";
    private const string PeriodeCeMois = "Ce mois-ci";
    private const string PeriodeMoisDernier = "Le mois dernier";
    private const string PeriodePersonnalisee = "Période au choix";

    private readonly ComboBox listeDesPeriodes;
    private readonly DatePicker champDebut;
    private readonly DatePicker champFin;
    private readonly TextBlock etatDesEmails;
    private readonly TextBlock messageDEtat;
    private readonly ContentControl zoneDuRapport = new();
    private readonly ContentControl zoneDeLHistorique = new();

    public PageDesRapports(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base(MenuDeLEspace.LibelleRapports, theme, navigateur)
    {
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        etatDesEmails = FabriqueDeControles.Texte("", 13, theme.TexteDiscret);
        listeDesPeriodes = FabriqueDeControles.ListeDeChoix(
            [PeriodeAujourdhui, PeriodeHier, PeriodeCeMois, PeriodeMoisDernier, PeriodePersonnalisee], PeriodeAujourdhui);
        listeDesPeriodes.Width = 220;
        champDebut = FabriqueDeControles.ChampDeDate(DateTime.Today.AddDays(-7));
        champFin = FabriqueDeControles.ChampDeDate(DateTime.Today);
        champDebut.Width = 170;
        champFin.Width = 170;

        var barre = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
        barre.Children.Add(AvecUneMarge(FabriqueDeControles.ChampAvecEtiquette("Période", listeDesPeriodes, theme)));
        barre.Children.Add(AvecUneMarge(FabriqueDeControles.ChampAvecEtiquette("Du (période au choix)", champDebut, theme)));
        barre.Children.Add(AvecUneMarge(FabriqueDeControles.ChampAvecEtiquette("Au (inclus)", champFin, theme)));

        var boutons = new WrapPanel { Margin = new Thickness(0, 4, 0, 4) };
        boutons.Children.Add(CreerUnBouton("Afficher", true, AfficherLApercuAsync));
        boutons.Children.Add(CreerUnBouton("Télécharger le PDF", false, () => GenererAsync(envoyerParEmail: false)));
        boutons.Children.Add(CreerUnBouton("Générer et envoyer par e-mail", false, () => GenererAsync(envoyerParEmail: true)));

        var contenu = new StackPanel();
        contenu.Children.Add(barre);
        contenu.Children.Add(boutons);
        contenu.Children.Add(etatDesEmails);
        contenu.Children.Add(messageDEtat);
        contenu.Children.Add(zoneDuRapport);
        TextBlock titreDeLHistorique = FabriqueDeControles.Texte("Rapports déjà générés (cliquez pour ouvrir le PDF)", 16, theme.Texte, enGras: true);
        titreDeLHistorique.Margin = new Thickness(0, 22, 0, 8);
        contenu.Children.Add(titreDeLHistorique);
        contenu.Children.Add(zoneDeLHistorique);
        Content = contenu;
    }

    public override async Task ChargerAsync()
    {
        ReponseDuServeur<EtatDeLEnvoiDesEmails> etat = await ClientDesRapports.LireLEtatDesEmailsAsync();
        if (etat.EstReussie)
            etatDesEmails.Text = etat.Resultat!.EstConfigure
                ? $"E-mail configuré · {etat.Resultat.NombreDeDestinataires} destinataire(s) · rapport du jour envoyé automatiquement à {etat.Resultat.HeureDuRapportJournalier}."
                : "E-mail pas encore configuré sur le serveur : les rapports restent disponibles ici, dans l'application.";
        await ChargerLHistoriqueAsync();
        await AfficherLApercuAsync();
    }

    private (string Type, DateTime Debut, DateTime Fin) LireLaPeriodeChoisie()
    {
        DateTime aujourdhui = DateTime.Today;
        DateTime debutDuMois = new(aujourdhui.Year, aujourdhui.Month, 1);
        return (listeDesPeriodes.SelectedItem as string) switch
        {
            PeriodeHier => (TypesDeRapport.Journalier, aujourdhui.AddDays(-1), aujourdhui),
            PeriodeCeMois => (TypesDeRapport.Mensuel, debutDuMois, debutDuMois.AddMonths(1)),
            PeriodeMoisDernier => (TypesDeRapport.Mensuel, debutDuMois.AddMonths(-1), debutDuMois),
            PeriodePersonnalisee => (TypesDeRapport.Personnalise, (champDebut.SelectedDate ?? aujourdhui).Date, (champFin.SelectedDate ?? aujourdhui).Date.AddDays(1)),
            _ => (TypesDeRapport.Journalier, aujourdhui, aujourdhui.AddDays(1))
        };
    }

    private async Task AfficherLApercuAsync()
    {
        (string type, DateTime debut, DateTime fin) = LireLaPeriodeChoisie();
        messageDEtat.Text = "Calcul du rapport…";
        ReponseDuServeur<RapportDeLActivite> reponse = await ClientDesRapports.LireUnApercuAsync(type, debut, fin);
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }
        messageDEtat.Text = "";
        zoneDuRapport.Content = AffichageDuRapport.Creer(reponse.Resultat!, Theme);
    }

    private async Task GenererAsync(bool envoyerParEmail)
    {
        (string type, DateTime debut, DateTime fin) = LireLaPeriodeChoisie();
        messageDEtat.Text = envoyerParEmail ? "Génération et envoi en cours…" : "Génération du PDF…";
        ReponseDuServeur<RapportGenereAffiche> reponse = await ClientDesRapports.GenererUnRapportAsync(new DemandeDeRapport(type, debut, fin, envoyerParEmail));
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }

        RapportGenereAffiche rapport = reponse.Resultat!;
        await ChargerLHistoriqueAsync();
        string? erreurDOuverture = await OuvrirLePdfAsync(rapport.Identifiant);
        string message = envoyerParEmail
            ? rapport.EnvoyeParEmail ? "Rapport envoyé par e-mail et enregistré." : $"PDF enregistré, mais e-mail non envoyé : {rapport.ErreurDEnvoi}"
            : $"PDF enregistré dans {EnregistrementDesRapports.DossierDesRapports}.";
        FabriqueDeControles.AfficherUnMessage(messageDEtat,
            erreurDOuverture ?? (envoyerParEmail && !rapport.EnvoyeParEmail ? message : null), message, Theme);
    }

    private async Task<string?> OuvrirLePdfAsync(int identifiantDuRapport)
    {
        ReponseDuServeur<DocumentPdf> document = await ClientDesRapports.LireLePdfAsync(identifiantDuRapport);
        if (!document.EstReussie)
            return document.Erreur;
        EnregistrementDesRapports.EnregistrerEtOuvrir(document.Resultat!);
        return null;
    }

    private async Task ChargerLHistoriqueAsync()
    {
        ReponseDuServeur<List<RapportGenereAffiche>> historique = await ClientDesRapports.ListerLesRapportsGeneresAsync();
        if (!historique.EstReussie)
            return;
        zoneDeLHistorique.Content = FabriqueDeControles.Tableau(Theme,
            ["Généré le", "Type", "Période", "Par", "Résumé", "E-mail"],
            [1, 0.8, 1.2, 1.1, 2.6, 0.8],
            historique.Resultat!.Select(rapport => new LigneDuTableau(
                [FormatsDAffichage.DateEtHeure(rapport.DateDeGeneration), rapport.TypeDeRapport,
                 $"{FormatsDAffichage.Date(rapport.Debut)} → {FormatsDAffichage.Date(rapport.Fin.AddDays(-1))}", rapport.GenerePar, rapport.Resume,
                 rapport.EnvoyeParEmail ? "Envoyé" : rapport.ErreurDEnvoi == "" ? "—" : "Échec"],
                rapport.EnvoyeParEmail ? Theme.Succes : rapport.ErreurDEnvoi == "" ? Theme.TexteDiscret : Theme.Danger,
                async () =>
                {
                    string? erreur = await OuvrirLePdfAsync(rapport.Identifiant);
                    if (erreur is not null)
                        FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, "", Theme);
                })));
    }

    private static FrameworkElement AvecUneMarge(FrameworkElement element)
    {
        element.Margin = new Thickness(0, 0, 14, 0);
        return element;
    }

    private Button CreerUnBouton(string libelle, bool estPrincipal, Func<Task> action)
    {
        Button bouton = FabriqueDeControles.Bouton(libelle, Theme, estPrincipal);
        bouton.Margin = new Thickness(0, 0, 10, 8);
        bouton.Click += async (expediteur, evenement) => await action();
        return bouton;
    }
}
