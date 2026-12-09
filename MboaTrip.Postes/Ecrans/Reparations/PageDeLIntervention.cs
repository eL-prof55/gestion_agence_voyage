using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.Flotte;
using MboaTrip.Commun.Reparations;
using MboaTrip.Commun.Roles;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;
using MboaTrip.Postes.Session;

namespace MboaTrip.Postes.Ecrans.Reparations;

public class PageDeLIntervention : PageDeLEspace
{
    private readonly int identifiantDeLIntervention;
    private readonly StackPanel contenu = new();
    private readonly TextBlock messageDEtat;

    public PageDeLIntervention(int identifiantDeLIntervention, ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base($"Intervention n° {identifiantDeLIntervention}", theme, navigateur)
    {
        this.identifiantDeLIntervention = identifiantDeLIntervention;
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        var page = new StackPanel();
        page.Children.Add(messageDEtat);
        page.Children.Add(contenu);
        Content = page;
    }

    public override async Task ChargerAsync()
    {
        ReponseDuServeur<InterventionAffichee> reponse = await ClientDesReparations.LireUneInterventionAsync(identifiantDeLIntervention);
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }

        InterventionAffichee intervention = reponse.Resultat!;
        contenu.Children.Clear();
        contenu.Children.Add(CreerLeResume(intervention));

        bool estValidee = intervention.Statut == StatutsDIntervention.Validee;
        bool estAdministrateur = AutorisationsDuTerrain.LeRoleEstDansLaListe(SessionDuPoste.Role, AutorisationsDuTerrain.RolesQuiValidentLesReparations);
        if (intervention.Statut == StatutsDIntervention.AValider && estAdministrateur)
            contenu.Children.Add(CreerLaCarteDeDecision());

        var grille = new Grid { Margin = new Thickness(0, 16, 0, 0) };
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        if (!estValidee)
            grille.Children.Add(CreerLaCarteDeMiseAJour(intervention));
        UIElement pieces = CreerLaCarteDesPieces(intervention, peutAjouter: !estValidee);
        Grid.SetColumn(pieces, estValidee ? 0 : 2);
        if (estValidee)
            Grid.SetColumnSpan(pieces, 3);
        grille.Children.Add(pieces);
        contenu.Children.Add(grille);
    }

    private async Task ApresUneActionAsync(string? erreur, string messageDeReussite)
    {
        if (erreur is null)
            await ChargerAsync();
        FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, messageDeReussite, Theme);
    }

    private UIElement CreerLeResume(InterventionAffichee intervention)
    {
        var resume = new StackPanel();
        resume.Children.Add(FabriqueDeControles.Texte($"Bus {intervention.NumeroInterneDuBus} · {intervention.Immatriculation}", 22, Theme.Texte, enGras: true));
        resume.Children.Add(FabriqueDeControles.Texte(
            $"{intervention.Statut} · ouverte le {FormatsDAffichage.DateEtHeure(intervention.DateDOuverture)} par {intervention.NomDuReparateur}", 14, Theme.TexteDiscret));
        AjouterUneLigne(resume, $"Diagnostic : {intervention.Diagnostic}");
        if (intervention.TravauxEffectues != "")
            AjouterUneLigne(resume, $"Travaux effectués : {intervention.TravauxEffectues}");
        AjouterUneLigne(resume,
            $"Pièces {FormatsDAffichage.Montant(intervention.CoutDesPieces)} + main-d'œuvre {FormatsDAffichage.Montant(intervention.MainDOeuvre)} = {FormatsDAffichage.Montant(intervention.CoutTotal)}");
        if (intervention.CommentaireDeValidation != "")
            AjouterUneLigne(resume, $"Commentaire de l'administrateur : {intervention.CommentaireDeValidation}");
        if (intervention.ValideeParNom != "")
            AjouterUneLigne(resume, $"Validée par {intervention.ValideeParNom} : le bus est remis en service.");
        return FabriqueDeControles.Carte(resume, Theme, 22);
    }

    private void AjouterUneLigne(StackPanel panneau, string texte)
    {
        TextBlock ligne = FabriqueDeControles.Texte(texte, 14, Theme.Texte);
        ligne.TextWrapping = TextWrapping.Wrap;
        ligne.Margin = new Thickness(0, 6, 0, 0);
        panneau.Children.Add(ligne);
    }

    private UIElement CreerLaCarteDeMiseAJour(InterventionAffichee intervention)
    {
        ComboBox listeDesStatuts = FabriqueDeControles.ListeDeChoix(StatutsDIntervention.StatutsChoisisParLeReparateur, intervention.Statut);
        TextBox champDiagnostic = FabriqueDeControles.ChampDeSaisie(Theme);
        champDiagnostic.Text = intervention.Diagnostic;
        TextBox champTravaux = FabriqueDeControles.ChampDeSaisie(Theme);
        champTravaux.Text = intervention.TravauxEffectues;
        TextBox champMainDOeuvre = FabriqueDeControles.ChampDeSaisie(Theme);
        champMainDOeuvre.Text = intervention.MainDOeuvre.ToString("0");
        TextBox champKilometrage = FabriqueDeControles.ChampDeSaisie(Theme);
        champKilometrage.Text = intervention.KilometrageAuCompteur?.ToString() ?? "";

        var carte = new StackPanel();
        carte.Children.Add(FabriqueDeControles.Texte("Suivi de la réparation", 17, Theme.Texte, enGras: true));
        carte.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Étape", listeDesStatuts, Theme));
        carte.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Diagnostic", champDiagnostic, Theme));
        carte.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Travaux effectués", champTravaux, Theme));
        carte.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Main-d'œuvre (FCFA)", champMainDOeuvre, Theme));
        carte.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Kilométrage au compteur", champKilometrage, Theme));
        Button boutonEnregistrer = FabriqueDeControles.Bouton("Enregistrer", Theme, estPrincipal: true);
        boutonEnregistrer.Margin = new Thickness(0, 10, 0, 0);
        boutonEnregistrer.HorizontalAlignment = HorizontalAlignment.Left;
        boutonEnregistrer.Click += async (expediteur, evenement) =>
        {
            if (!FormatsDAffichage.LireUnMontant(champMainDOeuvre.Text, out decimal mainDOeuvre))
            {
                FabriqueDeControles.AfficherUnMessage(messageDEtat, "La main-d'œuvre doit être un montant.", "", Theme);
                return;
            }
            int? kilometrage = FormatsDAffichage.LireUnEntier(champKilometrage.Text, out int valeur) ? valeur : null;
            var demande = new DemandeDeMiseAJourDIntervention(listeDesStatuts.SelectedItem as string ?? "", champDiagnostic.Text, champTravaux.Text, mainDOeuvre, kilometrage);
            await ApresUneActionAsync(await ClientDesReparations.MettreAJourUneInterventionAsync(identifiantDeLIntervention, demande), "Intervention mise à jour.");
        };
        carte.Children.Add(boutonEnregistrer);
        return FabriqueDeControles.Carte(carte, Theme, 20);
    }

    private UIElement CreerLaCarteDesPieces(InterventionAffichee intervention, bool peutAjouter)
    {
        var carte = new StackPanel();
        carte.Children.Add(FabriqueDeControles.Texte($"Pièces utilisées ({FormatsDAffichage.Montant(intervention.CoutDesPieces)})", 17, Theme.Texte, enGras: true));
        UIElement tableau = FabriqueDeControles.Tableau(Theme,
            ["Pièce", "Qté", "Prix unitaire", "Fournisseur", "Total"],
            [1.6, 0.5, 1, 1.2, 1],
            intervention.Pieces.Select(piece => new LigneDuTableau(
                [piece.NomDeLaPiece, piece.Quantite.ToString(), FormatsDAffichage.Montant(piece.PrixUnitaire), piece.Fournisseur, FormatsDAffichage.Montant(piece.Total)])));
        ((FrameworkElement)tableau).Margin = new Thickness(0, 8, 0, 12);
        carte.Children.Add(tableau);

        if (peutAjouter)
        {
            TextBox champNom = FabriqueDeControles.ChampDeSaisie(Theme);
            TextBox champQuantite = FabriqueDeControles.ChampDeSaisie(Theme);
            champQuantite.Text = "1";
            TextBox champPrix = FabriqueDeControles.ChampDeSaisie(Theme);
            TextBox champFournisseur = FabriqueDeControles.ChampDeSaisie(Theme);
            carte.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Nom de la pièce", champNom, Theme));
            carte.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Quantité", champQuantite, Theme));
            carte.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Prix unitaire (FCFA)", champPrix, Theme));
            carte.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Fournisseur", champFournisseur, Theme));
            Button boutonAjouter = FabriqueDeControles.Bouton("Ajouter la pièce", Theme, estPrincipal: false);
            boutonAjouter.Margin = new Thickness(0, 10, 0, 0);
            boutonAjouter.HorizontalAlignment = HorizontalAlignment.Left;
            boutonAjouter.Click += async (expediteur, evenement) =>
            {
                if (!FormatsDAffichage.LireUnEntier(champQuantite.Text, out int quantite) || !FormatsDAffichage.LireUnMontant(champPrix.Text, out decimal prix))
                {
                    FabriqueDeControles.AfficherUnMessage(messageDEtat, "Quantité et prix doivent être des nombres.", "", Theme);
                    return;
                }
                await ApresUneActionAsync(await ClientDesReparations.AjouterUnePieceAsync(identifiantDeLIntervention,
                    new DemandeDePiece(champNom.Text, quantite, prix, champFournisseur.Text)), "Pièce ajoutée.");
            };
            carte.Children.Add(boutonAjouter);
        }
        return FabriqueDeControles.Carte(carte, Theme, 20);
    }

    private UIElement CreerLaCarteDeDecision()
    {
        ComboBox listeDesEtats = FabriqueDeControles.ListeDeChoix(EtatsMecaniques.TousLesEtats, EtatsMecaniques.Bon);
        TextBox champCommentaire = FabriqueDeControles.ChampDeSaisie(Theme);

        var carte = new StackPanel();
        carte.Children.Add(FabriqueDeControles.Texte("Décision de l'administrateur", 17, Theme.Texte, enGras: true));
        TextBlock aide = FabriqueDeControles.Texte(
            "Valider remet le bus « Disponible » et enregistre les pièces et la main-d'œuvre dans les dépenses du bus. Refuser renvoie le travail au réparateur.",
            13, Theme.TexteDiscret);
        aide.TextWrapping = TextWrapping.Wrap;
        aide.Margin = new Thickness(0, 4, 0, 8);
        carte.Children.Add(aide);
        carte.Children.Add(FabriqueDeControles.ChampAvecEtiquette("État mécanique après réparation", listeDesEtats, Theme));
        carte.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Commentaire (obligatoire si refus)", champCommentaire, Theme));

        var boutons = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        Button boutonValider = FabriqueDeControles.Bouton("Valider et remettre en service", Theme, estPrincipal: true);
        boutonValider.Margin = new Thickness(0, 0, 10, 0);
        boutonValider.Click += async (expediteur, evenement) => await ApresUneActionAsync(
            await ClientDesReparations.DeciderAsync(identifiantDeLIntervention,
                new DemandeDeDecisionSurLIntervention(true, champCommentaire.Text, listeDesEtats.SelectedItem as string ?? "")),
            "Réparation validée : le bus est remis en service.");
        Button boutonRefuser = FabriqueDeControles.Bouton("Refuser", Theme, estPrincipal: false);
        boutonRefuser.Click += async (expediteur, evenement) => await ApresUneActionAsync(
            await ClientDesReparations.DeciderAsync(identifiantDeLIntervention,
                new DemandeDeDecisionSurLIntervention(false, champCommentaire.Text, listeDesEtats.SelectedItem as string ?? "")),
            "Réparation renvoyée au réparateur.");
        boutons.Children.Add(boutonValider);
        boutons.Children.Add(boutonRefuser);
        carte.Children.Add(boutons);

        Border bordure = FabriqueDeControles.Carte(carte, Theme, 20);
        bordure.Margin = new Thickness(0, 16, 0, 0);
        return bordure;
    }
}
