using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.Reparations;
using MboaTrip.Commun.Roles;
using MboaTrip.Commun.Terrain;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Ecrans.Reparations;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;
using MboaTrip.Postes.Session;

namespace MboaTrip.Postes.Ecrans.Terrain;

public class PageDesSignalements : PageDeLEspace
{
    private readonly ContentControl zoneDuTableau = new();
    private readonly ContentControl zoneDuDetail = new();
    private readonly TextBlock messageDEtat;

    public PageDesSignalements(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base(MenuDeLEspace.LibelleSignalements, theme, navigateur)
    {
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        var grille = new Grid();
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grille.Children.Add(zoneDuTableau);
        Grid.SetColumn(zoneDuDetail, 2);
        grille.Children.Add(zoneDuDetail);

        var contenu = new StackPanel();
        contenu.Children.Add(messageDEtat);
        contenu.Children.Add(grille);
        Content = contenu;
    }

    public override async Task ChargerAsync()
    {
        ReponseDuServeur<List<SignalementAffiche>> reponse = await ClientDuTerrain.ListerLesSignalementsAsync();
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }
        zoneDuDetail.Content = null;
        zoneDuTableau.Content = AffichageDesSignalements.CreerLeTableau(reponse.Resultat!, Theme,
            signalement => zoneDuDetail.Content = CreerLeDetail(signalement));
    }

    private UIElement CreerLeDetail(SignalementAffiche signalement)
    {
        var detail = new StackPanel();
        detail.Children.Add(FabriqueDeControles.Badge(signalement.Statut,
            signalement.Statut == StatutsDuSignalement.Resolu ? Theme.Succes : signalement.EstUneUrgence ? Theme.Danger : Theme.Attention, Theme.Fond));
        TextBlock titre = FabriqueDeControles.Texte($"{(signalement.EstUneUrgence ? "🚨 " : "")}{signalement.TypeDeSignalement}", 17, Theme.Texte, enGras: true);
        titre.Margin = new Thickness(0, 10, 0, 4);
        detail.Children.Add(titre);
        AjouterUneLigne(detail, $"{FormatsDAffichage.DateEtHeure(signalement.DateEtHeure)} · {signalement.SignaleParNom} ({signalement.RoleDuSignaleur})");
        AjouterUneLigne(detail, $"Bus : {(signalement.NumeroInterneDuBus == "" ? "non précisé" : signalement.NumeroInterneDuBus)} {signalement.Trajet}");
        AjouterUneLigne(detail, $"Lieu : {(signalement.Lieu == "" ? "non précisé" : signalement.Lieu)}");
        AjouterUneLigne(detail, signalement.Description);
        if (signalement.PrisEnChargeParNom != "")
            AjouterUneLigne(detail, $"Pris en charge par {signalement.PrisEnChargeParNom}");
        if (signalement.Resolution != "")
            AjouterUneLigne(detail, $"Résolution : {signalement.Resolution}");

        bool peutResoudre = AutorisationsDuTerrain.LeRoleEstDansLaListe(SessionDuPoste.Role, AutorisationsDuTerrain.RolesQuiResolventLesSignalements);
        if (!peutResoudre || signalement.Statut == StatutsDuSignalement.Resolu)
            return FabriqueDeControles.Carte(detail, Theme, 20);

        var boutons = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) };
        if (signalement.Statut == StatutsDuSignalement.Ouvert)
            boutons.Children.Add(CreerUnBouton("Je prends en charge", async () =>
                await ApresUneActionAsync(await ClientDuTerrain.PrendreEnChargeAsync(signalement.Identifiant), "Signalement pris en charge.")));
        if (signalement.BusId is int busId && signalement.InterventionId is null)
            boutons.Children.Add(CreerUnBouton("Ouvrir une intervention", async () =>
            {
                string? erreur = await ClientDesReparations.OuvrirUneInterventionAsync(
                    new DemandeDOuvertureDIntervention(busId, signalement.Identifiant, $"{signalement.TypeDeSignalement} : {signalement.Description}"));
                if (erreur is null)
                    await Navigateur.OuvrirLaPageAsync(new PageDesInterventions(Theme, Navigateur));
                else
                    FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, "", Theme);
            }));
        detail.Children.Add(boutons);

        TextBox champResolution = FabriqueDeControles.ChampDeSaisie(Theme);
        detail.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Comment le problème a été résolu", champResolution, Theme));
        Button boutonResoudre = CreerUnBouton("Marquer comme résolu", async () =>
            await ApresUneActionAsync(await ClientDuTerrain.ResoudreAsync(signalement.Identifiant, new DemandeDeResolution(champResolution.Text)), "Signalement résolu."));
        boutonResoudre.Margin = new Thickness(0, 10, 0, 0);
        detail.Children.Add(boutonResoudre);
        return FabriqueDeControles.Carte(detail, Theme, 20);
    }

    private void AjouterUneLigne(StackPanel detail, string texte)
    {
        TextBlock ligne = FabriqueDeControles.Texte(texte, 14, Theme.Texte);
        ligne.TextWrapping = TextWrapping.Wrap;
        ligne.Margin = new Thickness(0, 4, 0, 0);
        detail.Children.Add(ligne);
    }

    private Button CreerUnBouton(string libelle, Func<Task> action)
    {
        Button bouton = FabriqueDeControles.Bouton(libelle, Theme, estPrincipal: false);
        bouton.Margin = new Thickness(0, 0, 8, 6);
        bouton.HorizontalAlignment = HorizontalAlignment.Left;
        bouton.Click += async (expediteur, evenement) => await action();
        return bouton;
    }

    private async Task ApresUneActionAsync(string? erreur, string messageDeReussite)
    {
        if (erreur is null)
            await ChargerAsync();
        FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, messageDeReussite, Theme);
    }
}
