using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.Terrain;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;

namespace MboaTrip.Postes.Ecrans.Terrain;

public class PageDAppelDuReparateur : PageDeLEspace
{
    private const string DescriptionParDefaut = "Le chauffeur demande le réparateur.";

    private readonly TextBox champLieu;
    private readonly TextBox champDescription;
    private readonly CheckBox caseBusImmobilise;
    private readonly TextBlock missionConcerneeAffichee;
    private readonly StackPanel zoneDesReparateurs = new();
    private readonly ContentControl zoneDesAppelsRecents = new();
    private readonly TextBlock messageDEtat;
    private MissionDuJour? missionEnCours;

    public PageDAppelDuReparateur(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base(MenuDeLEspace.LibelleAppelerLeReparateur, theme, navigateur)
    {
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        champLieu = FabriqueDeControles.ChampDeSaisie(theme);
        champDescription = FabriqueDeControles.ChampDeSaisie(theme);
        champDescription.Height = 80;
        champDescription.TextWrapping = TextWrapping.Wrap;
        champDescription.AcceptsReturn = true;
        caseBusImmobilise = new CheckBox
        {
            Content = FabriqueDeControles.Texte("Le bus ne peut plus rouler (urgence)", 14, theme.Texte),
            Margin = new Thickness(0, 6, 0, 0)
        };
        missionConcerneeAffichee = FabriqueDeControles.Texte("", 14, theme.TexteDiscret);
        missionConcerneeAffichee.TextWrapping = TextWrapping.Wrap;
        missionConcerneeAffichee.Margin = new Thickness(0, 0, 0, 10);

        Button boutonAppeler = FabriqueDeControles.Bouton("📞  APPELER LE RÉPARATEUR", theme, estPrincipal: true);
        boutonAppeler.FontSize = 22;
        boutonAppeler.Height = 80;
        boutonAppeler.Margin = new Thickness(0, 14, 0, 0);
        boutonAppeler.Click += async (expediteur, evenement) => await AppelerLeReparateurAsync();

        var formulaire = new StackPanel();
        formulaire.Children.Add(FabriqueDeControles.Texte("Demander le réparateur", 18, theme.Texte, enGras: true));
        formulaire.Children.Add(missionConcerneeAffichee);
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Où êtes-vous ? (ville, carrefour, borne…)", champLieu, theme));
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Quel est le problème ? (bruit, fumée, pneu, frein…)", champDescription, theme));
        formulaire.Children.Add(caseBusImmobilise);
        formulaire.Children.Add(boutonAppeler);

        var colonneDesNumeros = new StackPanel();
        colonneDesNumeros.Children.Add(FabriqueDeControles.Texte("Numéros des réparateurs", 18, theme.Texte, enGras: true));
        TextBlock aideDesNumeros = FabriqueDeControles.Texte(
            "Le bouton prévient le réparateur dans « Pannes et signalements ». Appelez-le aussi avec votre téléphone si c'est pressé.",
            14, theme.TexteDiscret);
        aideDesNumeros.TextWrapping = TextWrapping.Wrap;
        aideDesNumeros.Margin = new Thickness(0, 6, 0, 12);
        colonneDesNumeros.Children.Add(aideDesNumeros);
        colonneDesNumeros.Children.Add(zoneDesReparateurs);

        var grille = new Grid();
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.4, GridUnitType.Star) });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grille.Children.Add(FabriqueDeControles.Carte(formulaire, theme, 22));
        Border carteDesNumeros = FabriqueDeControles.Carte(colonneDesNumeros, theme, 22);
        Grid.SetColumn(carteDesNumeros, 2);
        grille.Children.Add(carteDesNumeros);

        TextBlock titreDesAppels = FabriqueDeControles.Texte("Mes appels récents", 16, theme.Texte, enGras: true);
        titreDesAppels.Margin = new Thickness(0, 22, 0, 8);

        var contenu = new StackPanel();
        contenu.Children.Add(messageDEtat);
        contenu.Children.Add(grille);
        contenu.Children.Add(titreDesAppels);
        contenu.Children.Add(zoneDesAppelsRecents);
        Content = contenu;
    }

    public override async Task ChargerAsync()
    {
        ReponseDuServeur<List<MissionDuJour>> missions = await ClientDuTerrain.ListerMesMissionsDuJourAsync();
        missionEnCours = missions.EstReussie
            ? missions.Resultat!.FirstOrDefault(mission => mission.Debut <= DateTime.Now.AddHours(1) && mission.FinPrevue >= DateTime.Now)
            : null;
        missionConcerneeAffichee.Text = missionEnCours is null
            ? "Aucune mission en cours : l'appel sera envoyé sans bus précis."
            : $"Mission en cours : {missionEnCours.Trajet} · bus {missionEnCours.NumeroInterneDuBus}";

        zoneDesReparateurs.Children.Clear();
        ReponseDuServeur<List<ReparateurJoignable>> reparateurs = await ClientDuTerrain.ListerLesReparateursJoignablesAsync();
        if (!reparateurs.EstReussie || reparateurs.Resultat!.Count == 0)
            zoneDesReparateurs.Children.Add(FabriqueDeControles.Texte("Aucun réparateur actif. Prévenez l'administrateur.", 15, Theme.Attention));
        else
            foreach (ReparateurJoignable reparateur in reparateurs.Resultat)
            {
                var ligne = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                ligne.Children.Add(FabriqueDeControles.Texte(reparateur.NomComplet, 15, Theme.Texte, enGras: true));
                ligne.Children.Add(FabriqueDeControles.Texte(reparateur.Telephone == "" ? "Pas de numéro enregistré" : $"📞 {reparateur.Telephone}", 22, Theme.Accent, enGras: true));
                zoneDesReparateurs.Children.Add(ligne);
            }

        ReponseDuServeur<List<SignalementAffiche>> signalements = await ClientDuTerrain.ListerLesSignalementsAsync();
        if (signalements.EstReussie)
            zoneDesAppelsRecents.Content = AffichageDesSignalements.CreerLeTableau(
                signalements.Resultat!.Where(signalement => signalement.TypeDeSignalement == TypesDeSignalement.AppelAuReparateur).Take(10), Theme, null);
    }

    private async Task AppelerLeReparateurAsync()
    {
        string description = champDescription.Text.Trim() == "" ? DescriptionParDefaut : champDescription.Text;
        var demande = new DemandeDeSignalement(
            TypesDeSignalement.AppelAuReparateur,
            missionEnCours?.MissionId,
            missionEnCours?.BusId,
            champLieu.Text,
            description,
            caseBusImmobilise.IsChecked == true);

        string? erreur = await ClientDuTerrain.SignalerAsync(demande);
        if (erreur is null)
        {
            champDescription.Text = "";
            caseBusImmobilise.IsChecked = false;
            await ChargerAsync();
        }
        FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, "Le réparateur est prévenu. Restez joignable et en sécurité.", Theme);
    }
}
