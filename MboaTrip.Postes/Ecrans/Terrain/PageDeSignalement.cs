using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.Roles;
using MboaTrip.Commun.Terrain;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;
using MboaTrip.Postes.Session;

namespace MboaTrip.Postes.Ecrans.Terrain;

public class PageDeSignalement : PageDeLEspace
{
    private const int AucuneMission = 0;
    private const int AucunBus = 0;

    private readonly ComboBox listeDesTypes;
    private readonly ComboBox listeDesMissions = new() { Height = 46, FontSize = 15 };
    private readonly ComboBox listeDesBus = new() { Height = 46, FontSize = 15 };
    private readonly TextBox champLieu;
    private readonly TextBox champDescription;
    private readonly CheckBox caseUrgence;
    private readonly TextBlock messageDEtat;
    private readonly ContentControl zoneDeMesSignalements = new();
    private List<MissionDuJour> missionsDuJour = [];

    public PageDeSignalement(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base(MenuDeLEspace.LibelleSignaler, theme, navigateur)
    {
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        listeDesTypes = FabriqueDeControles.ListeDeChoix(TypesDeSignalement.TypesProposes, TypesDeSignalement.Panne);
        champLieu = FabriqueDeControles.ChampDeSaisie(theme);
        champDescription = FabriqueDeControles.ChampDeSaisie(theme);
        champDescription.Height = 90;
        champDescription.TextWrapping = TextWrapping.Wrap;
        champDescription.AcceptsReturn = true;
        caseUrgence = new CheckBox { Content = FabriqueDeControles.Texte("C'est une urgence (prévenir tout de suite l'administrateur)", 14, theme.Texte), Margin = new Thickness(0, 6, 0, 0) };

        Button boutonUrgence = FabriqueDeControles.Bouton("🚨  ALERTE URGENCE", theme, estPrincipal: true);
        boutonUrgence.Background = ThemeDeLApplication.RougeDuDrapeau;
        boutonUrgence.Foreground = System.Windows.Media.Brushes.White;
        boutonUrgence.FontSize = 22;
        boutonUrgence.Height = 80;
        boutonUrgence.Click += async (expediteur, evenement) => await EnvoyerLAlerteDUrgenceAsync();

        var formulaire = new StackPanel();
        formulaire.Children.Add(FabriqueDeControles.Texte("Signaler un problème", 18, theme.Texte, enGras: true));
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Type de problème", listeDesTypes, theme));
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Mission concernée", listeDesMissions, theme));
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Bus concerné (si aucune mission)", listeDesBus, theme));
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Où êtes-vous ? (ville, carrefour, borne…)", champLieu, theme));
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Que se passe-t-il ?", champDescription, theme));
        formulaire.Children.Add(caseUrgence);
        Button boutonEnvoyer = FabriqueDeControles.Bouton("Envoyer le signalement", theme, estPrincipal: true);
        boutonEnvoyer.Margin = new Thickness(0, 14, 0, 0);
        boutonEnvoyer.HorizontalAlignment = HorizontalAlignment.Left;
        boutonEnvoyer.Click += async (expediteur, evenement) => await EnvoyerLeSignalementAsync();
        formulaire.Children.Add(boutonEnvoyer);

        var colonneUrgence = new StackPanel();
        colonneUrgence.Children.Add(boutonUrgence);
        TextBlock aideUrgence = FabriqueDeControles.Texte(
            "Accident, malaise, agression : appuyez ici. L'administrateur reçoit une alerte critique immédiatement. Si des vies sont en danger, appelez aussi le 117 (police), le 118 (pompiers) ou le 119 (urgence médicale).",
            14, theme.TexteDiscret);
        aideUrgence.TextWrapping = TextWrapping.Wrap;
        aideUrgence.Margin = new Thickness(0, 12, 0, 0);
        colonneUrgence.Children.Add(aideUrgence);

        var grille = new Grid();
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.4, GridUnitType.Star) });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grille.Children.Add(FabriqueDeControles.Carte(formulaire, theme, 22));
        Border carteUrgence = FabriqueDeControles.Carte(colonneUrgence, theme, 22);
        Grid.SetColumn(carteUrgence, 2);
        grille.Children.Add(carteUrgence);

        TextBlock titreDeMesSignalements = FabriqueDeControles.Texte("Signalements récents", 16, theme.Texte, enGras: true);
        titreDeMesSignalements.Margin = new Thickness(0, 22, 0, 8);

        var contenu = new StackPanel();
        contenu.Children.Add(messageDEtat);
        contenu.Children.Add(grille);
        contenu.Children.Add(titreDeMesSignalements);
        contenu.Children.Add(zoneDeMesSignalements);
        Content = contenu;
    }

    public override async Task ChargerAsync()
    {
        var choixDesMissions = new List<ChoixSimple> { new(AucuneMission, "Aucune mission") };
        if (AutorisationsDuTerrain.LeRoleEstDansLaListe(SessionDuPoste.Role, AutorisationsDuTerrain.RolesQuiOntDesMissions))
        {
            ReponseDuServeur<List<MissionDuJour>> missions = await ClientDuTerrain.ListerMesMissionsDuJourAsync();
            if (missions.EstReussie)
            {
                missionsDuJour = missions.Resultat!;
                choixDesMissions.AddRange(missionsDuJour.Select(mission =>
                    new ChoixSimple(mission.MissionId, $"{mission.Trajet} · {FormatsDAffichage.Heure(mission.Debut)} · bus {mission.NumeroInterneDuBus}")));
            }
        }
        listeDesMissions.ItemsSource = choixDesMissions;
        listeDesMissions.SelectedIndex = MissionEnCours() is MissionDuJour enCours ? choixDesMissions.FindIndex(choix => choix.Identifiant == enCours.MissionId) : 0;

        var choixDesBus = new List<ChoixSimple> { new(AucunBus, "Aucun bus") };
        ReponseDuServeur<List<BusSimple>> bus = await ClientDuTerrain.ListerLesBusAsync();
        if (bus.EstReussie)
            choixDesBus.AddRange(bus.Resultat!.Select(unBus => new ChoixSimple(unBus.Identifiant, $"{unBus.NumeroInterne} · {unBus.TypeDeBus}")));
        listeDesBus.ItemsSource = choixDesBus;
        listeDesBus.SelectedIndex = 0;

        ReponseDuServeur<List<SignalementAffiche>> signalements = await ClientDuTerrain.ListerLesSignalementsAsync();
        if (signalements.EstReussie)
            zoneDeMesSignalements.Content = AffichageDesSignalements.CreerLeTableau(signalements.Resultat!.Take(15), Theme, null);
    }

    private MissionDuJour? MissionEnCours()
        => missionsDuJour.FirstOrDefault(mission => mission.Debut <= DateTime.Now.AddHours(1) && mission.FinPrevue >= DateTime.Now);

    private async Task EnvoyerLeSignalementAsync()
    {
        int identifiantDeLaMission = (listeDesMissions.SelectedItem as ChoixSimple)?.Identifiant ?? AucuneMission;
        int identifiantDuBus = (listeDesBus.SelectedItem as ChoixSimple)?.Identifiant ?? AucunBus;
        var demande = new DemandeDeSignalement(listeDesTypes.SelectedItem as string ?? "",
            identifiantDeLaMission == AucuneMission ? null : identifiantDeLaMission,
            identifiantDuBus == AucunBus ? null : identifiantDuBus,
            champLieu.Text, champDescription.Text, caseUrgence.IsChecked == true);
        await EnvoyerAsync(demande);
    }

    private async Task EnvoyerLAlerteDUrgenceAsync()
    {
        MessageBoxResult confirmation = MessageBox.Show(
            "Envoyer une ALERTE D'URGENCE à l'agence maintenant ?", "Alerte urgence", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirmation != MessageBoxResult.Yes)
            return;

        string type = listeDesTypes.SelectedItem as string ?? TypesDeSignalement.Autre;
        MissionDuJour? missionEnCours = MissionEnCours();
        string description = champDescription.Text.Trim() == "" ? "Alerte d'urgence envoyée avec le bouton rouge." : champDescription.Text;
        await EnvoyerAsync(new DemandeDeSignalement(type, missionEnCours?.MissionId, missionEnCours?.BusId, champLieu.Text, description, EstUneUrgence: true));
    }

    private async Task EnvoyerAsync(DemandeDeSignalement demande)
    {
        string? erreur = await ClientDuTerrain.SignalerAsync(demande);
        if (erreur is null)
        {
            champDescription.Text = "";
            caseUrgence.IsChecked = false;
            await ChargerAsync();
        }
        FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, "Signalement envoyé. L'agence est prévenue.", Theme);
    }
}
