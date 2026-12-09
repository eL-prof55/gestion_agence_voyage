using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MboaTrip.Commun.Caisses;
using MboaTrip.Commun.Clients;
using MboaTrip.Commun.Roles;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Ecrans.Clients;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;
using MboaTrip.Postes.Session;

namespace MboaTrip.Postes.Ecrans.Caisses;

public class PageDeLaSessionDeCaisse : PageDeLEspace
{
    private readonly int identifiantDeLaSession;
    private readonly StackPanel contenu = new();
    private readonly TextBlock messageDEtat;

    public PageDeLaSessionDeCaisse(int identifiantDeLaSession, ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base($"Session de caisse n° {identifiantDeLaSession}", theme, navigateur)
    {
        this.identifiantDeLaSession = identifiantDeLaSession;
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        var page = new StackPanel();
        page.Children.Add(messageDEtat);
        page.Children.Add(contenu);
        Content = page;
    }

    public override async Task ChargerAsync()
    {
        ReponseDuServeur<DetailDeLaSessionDeCaisse> reponse = await ClientDesCaisses.LireLeDetailDeLaSessionAsync(identifiantDeLaSession);
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }

        DetailDeLaSessionDeCaisse detail = reponse.Resultat!;
        SessionDeCaisseAffichee session = detail.Session;
        contenu.Children.Clear();
        contenu.Children.Add(CreerLeResume(detail));

        bool peutValiderLaRemise = session.Statut == StatutsDeLaSessionDeCaisse.Cloturee
            && AutorisationsDesCaisses.LeRoleEstDansLaListe(SessionDuPoste.Role, AutorisationsDesCaisses.RolesQuiSurveillentLesCaisses);
        if (peutValiderLaRemise)
            contenu.Children.Add(CreerLaCarteDeValidation(session));

        contenu.Children.Add(CreerUnTitreDeSection($"Ventes et remboursements ({detail.Mouvements.Count})"));
        contenu.Children.Add(FabriqueDeControles.Tableau(Theme,
            ["Heure", "Type", "Billet", "Mode", "Référence", "Montant"],
            [1, 1, 1.2, 1.2, 1.2, 1],
            detail.Mouvements.Select(mouvement => new LigneDuTableau(
                [FormatsDAffichage.DateEtHeure(mouvement.DateEtHeure), mouvement.TypeDeMouvement, mouvement.NumeroDuBillet,
                 mouvement.ModeDePaiement, mouvement.Reference, FormatsDAffichage.Montant(mouvement.Montant)],
                mouvement.Montant < 0 ? Theme.Attention : Theme.Succes))));

        contenu.Children.Add(CreerUnTitreDeSection($"Dépenses ({detail.Depenses.Count}) · cliquez pour voir le reçu"));
        contenu.Children.Add(FabriqueDeControles.Tableau(Theme,
            ["Heure", "Catégorie", "Motif", "Bénéficiaire", "Reçu", "Montant"],
            [1, 1.1, 1.8, 1.2, 0.6, 1],
            detail.Depenses.Select(depense => new LigneDuTableau(
                [FormatsDAffichage.DateEtHeure(depense.DateEtHeure), depense.Categorie, depense.Motif, depense.Beneficiaire,
                 depense.AUnePhotoDuRecu ? "Oui" : "Non", FormatsDAffichage.Montant(depense.Montant)],
                Theme.Attention,
                depense.AUnePhotoDuRecu ? (Action)(async () => await AfficherLeRecuAsync(depense.Identifiant)) : null))));
    }

    private UIElement CreerLeResume(DetailDeLaSessionDeCaisse detail)
    {
        SessionDeCaisseAffichee session = detail.Session;
        var resume = new StackPanel();
        resume.Children.Add(FabriqueDeControles.Texte($"{session.NomDeLaCaisse} · {session.NomDeLaCaissiere}", 22, Theme.Texte, enGras: true));
        string periode = session.Cloture is null
            ? $"Ouverte le {FormatsDAffichage.DateEtHeure(session.Ouverture)} · en cours"
            : $"Du {FormatsDAffichage.DateEtHeure(session.Ouverture)} au {FormatsDAffichage.DateEtHeure(session.Cloture.Value)}";
        TextBlock textePeriode = FabriqueDeControles.Texte($"{periode} · {session.Statut}", 14, Theme.TexteDiscret);
        textePeriode.Margin = new Thickness(0, 4, 0, 12);
        resume.Children.Add(textePeriode);

        var chiffres = new WrapPanel();
        chiffres.Children.Add(CreerUnChiffre("Total des ventes", FormatsDAffichage.Montant(session.TotalDesVentes), Theme.Texte));
        chiffres.Children.Add(CreerUnChiffre("Fond de caisse", FormatsDAffichage.Montant(session.FondDeCaisse), Theme.TexteDiscret));
        chiffres.Children.Add(CreerUnChiffre("Espèces attendues", FormatsDAffichage.Montant(session.EspecesTheoriques), Theme.Accent));
        chiffres.Children.Add(CreerUnChiffre("Espèces comptées",
            session.EspecesComptees is decimal comptees ? FormatsDAffichage.Montant(comptees) : "—", Theme.Texte));
        if (session.Ecart is decimal ecart)
        {
            Brush couleurDeLEcart = Math.Abs(ecart) <= detail.EcartTolere ? Theme.Succes : Theme.Danger;
            chiffres.Children.Add(CreerUnChiffre("Écart", FormatsDAffichage.Montant(ecart), couleurDeLEcart));
        }
        resume.Children.Add(chiffres);

        AjouterUneLigneSiRemplie(resume, "Comptage", detail.DetailDuComptage);
        AjouterUneLigneSiRemplie(resume, "Déposé sur", session.CompteDeDestination);
        AjouterUneLigneSiRemplie(resume, "Remise à", session.RemiseANom);
        if (session.MontantRecuALaRemise is decimal recu)
            AjouterUneLigneSiRemplie(resume, "Remise validée", $"{session.ValideeParNom} a reçu {FormatsDAffichage.Montant(recu)}");
        AjouterUneLigneSiRemplie(resume, "Commentaire", session.Commentaire);

        Border carte = FabriqueDeControles.Carte(resume, Theme, 22);
        carte.Margin = new Thickness(0, 0, 0, 16);
        return carte;
    }

    private void AjouterUneLigneSiRemplie(StackPanel resume, string libelle, string valeur)
    {
        if (string.IsNullOrWhiteSpace(valeur))
            return;
        TextBlock ligne = FabriqueDeControles.Texte($"{libelle} : {valeur}", 14, Theme.Texte);
        ligne.TextWrapping = TextWrapping.Wrap;
        ligne.Margin = new Thickness(0, 6, 0, 0);
        resume.Children.Add(ligne);
    }

    private UIElement CreerLaCarteDeValidation(SessionDeCaisseAffichee session)
    {
        TextBox champMontantRecu = FabriqueDeControles.ChampDeSaisie(Theme);
        champMontantRecu.Text = (session.EspecesComptees ?? 0).ToString("0");
        TextBox champCommentaire = FabriqueDeControles.ChampDeSaisie(Theme);

        var carte = new StackPanel();
        carte.Children.Add(FabriqueDeControles.Texte("Valider la remise de cette caisse", 17, Theme.Texte, enGras: true));
        TextBlock aide = FabriqueDeControles.Texte(
            "Recomptez l'argent reçu. Si le montant est différent du comptage de la caissière, une alerte critique est créée.", 13, Theme.TexteDiscret);
        aide.Margin = new Thickness(0, 4, 0, 8);
        carte.Children.Add(aide);
        carte.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Montant réellement reçu (FCFA)", champMontantRecu, Theme));
        carte.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Commentaire", champCommentaire, Theme));
        Button boutonValider = FabriqueDeControles.Bouton("Valider la remise", Theme, estPrincipal: true);
        boutonValider.HorizontalAlignment = HorizontalAlignment.Left;
        boutonValider.Margin = new Thickness(0, 10, 0, 0);
        boutonValider.Click += async (expediteur, evenement) =>
        {
            if (!FormatsDAffichage.LireUnMontant(champMontantRecu.Text, out decimal montantRecu))
            {
                FabriqueDeControles.AfficherUnMessage(messageDEtat, "Le montant reçu doit être un nombre.", "", Theme);
                return;
            }
            string? erreur = await ClientDesCaisses.ValiderLaRemiseAsync(identifiantDeLaSession, new DemandeDeValidationDeLaRemise(montantRecu, champCommentaire.Text));
            if (erreur is null)
                await ChargerAsync();
            FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, "Remise validée.", Theme);
        };
        carte.Children.Add(boutonValider);

        Border bordure = FabriqueDeControles.Carte(carte, Theme, 22);
        bordure.Margin = new Thickness(0, 0, 0, 16);
        bordure.MaxWidth = 640;
        bordure.HorizontalAlignment = HorizontalAlignment.Left;
        return bordure;
    }

    private async Task AfficherLeRecuAsync(int identifiantDeLaDepense)
    {
        ReponseDuServeur<ImageProtegee> reponse = await ClientDesCaisses.LireLeRecuAsync(identifiantDeLaDepense);
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }
        new FenetreDeLImageProtegee($"Reçu de la dépense n° {identifiantDeLaDepense}", Convert.FromBase64String(reponse.Resultat!.ContenuEnBase64), null)
        {
            Owner = Window.GetWindow(this)
        }.ShowDialog();
    }

    private TextBlock CreerUnTitreDeSection(string titre)
    {
        TextBlock texte = FabriqueDeControles.Texte(titre, 16, Theme.Texte, enGras: true);
        texte.Margin = new Thickness(0, 18, 0, 8);
        return texte;
    }

    private Border CreerUnChiffre(string libelle, string valeur, Brush couleur)
    {
        var bloc = new StackPanel();
        bloc.Children.Add(FabriqueDeControles.Texte(libelle, 12, Theme.TexteDiscret));
        TextBlock texteDeLaValeur = FabriqueDeControles.Texte(valeur, 19, couleur, enGras: true);
        texteDeLaValeur.Margin = new Thickness(0, 4, 0, 0);
        bloc.Children.Add(texteDeLaValeur);
        return new Border { Child = bloc, Width = 180, Margin = new Thickness(0, 0, 12, 6) };
    }
}
