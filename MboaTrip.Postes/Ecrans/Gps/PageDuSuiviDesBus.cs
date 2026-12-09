using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using MboaTrip.Commun.Gps;
using MboaTrip.Commun.Roles;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Carte;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;
using MboaTrip.Postes.Session;

namespace MboaTrip.Postes.Ecrans.Gps;

public class PageDuSuiviDesBus : PageDeLEspace
{
    private const int SecondesEntreDeuxActualisations = 20;

    private readonly CarteOpenStreetMap carte;
    private readonly ContentControl zoneDeLaListe = new();
    private readonly TextBlock messageDEtat;
    private readonly DispatcherTimer minuterieDActualisation = new() { Interval = TimeSpan.FromSeconds(SecondesEntreDeuxActualisations) };
    private bool laCarteADejaEteCentree;

    public PageDuSuiviDesBus(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base(MenuDeLEspace.LibelleSuiviDesBus, theme, navigateur)
    {
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        carte = new CarteOpenStreetMap(theme) { Height = 560 };
        minuterieDActualisation.Tick += async (expediteur, evenement) => await ChargerAsync();
        Loaded += (expediteur, evenement) => minuterieDActualisation.Start();
        Unloaded += (expediteur, evenement) => minuterieDActualisation.Stop();

        var grille = new Grid();
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2.2, GridUnitType.Star) });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grille.Children.Add(FabriqueDeControles.Carte(carte, theme, 6));
        Grid.SetColumn(zoneDeLaListe, 2);
        grille.Children.Add(zoneDeLaListe);

        var contenu = new StackPanel();
        TextBlock aide = FabriqueDeControles.Texte(
            $"Position envoyée par le simulateur de conduite (page « Ma route » du chauffeur). Rouge = excès de vitesse. Actualisation toutes les {SecondesEntreDeuxActualisations} s. "
            + "Cliquez sur un bus pour voir son trajet.",
            14, theme.TexteDiscret);
        aide.TextWrapping = TextWrapping.Wrap;
        aide.Margin = new Thickness(0, 0, 0, 10);
        contenu.Children.Add(aide);
        contenu.Children.Add(messageDEtat);
        contenu.Children.Add(grille);
        Content = contenu;
    }

    public override async Task ChargerAsync()
    {
        ReponseDuServeur<List<BusSurLaCarte>> reponse = await ClientDuGps.ListerLesBusSurLaCarteAsync();
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }

        List<BusSurLaCarte> bus = reponse.Resultat!;
        messageDEtat.Foreground = Theme.TexteDiscret;
        messageDEtat.Text = bus.Count == 0 ? "Aucun bus en route n'envoie sa position pour le moment." : $"{bus.Count} bus suivi(s) · {DateTime.Now:HH:mm:ss}";
        carte.AfficherLesMarqueurs(bus.Select(unBus => new MarqueurDeLaCarte(unBus.Latitude, unBus.Longitude,
            $"{unBus.NumeroInterneDuBus} · {unBus.VitesseEnKmH:0} km/h",
            unBus.EstEnExcesDeVitesse ? Theme.Danger : (DateTime.Now - unBus.DerniereMiseAJour).TotalMinutes > 10 ? Theme.Attention : Theme.Succes,
            async () => await AfficherLeTrajetAsync(unBus))));

        if (!laCarteADejaEteCentree && bus.Count > 0)
        {
            carte.Centrer(bus.Average(unBus => unBus.Latitude), bus.Average(unBus => unBus.Longitude), bus.Count == 1 ? 12 : 8);
            laCarteADejaEteCentree = true;
        }

        zoneDeLaListe.Content = FabriqueDeControles.Tableau(Theme,
            ["Bus", "Trajet", "Vitesse", "Mise à jour"],
            [0.7, 1.6, 0.9, 0.9],
            bus.Select(unBus => new LigneDuTableau(
                [unBus.NumeroInterneDuBus, unBus.Trajet, $"{unBus.VitesseEnKmH:0}/{unBus.VitesseLimiteEnKmH}", FormatsDAffichage.Heure(unBus.DerniereMiseAJour)],
                unBus.EstEnExcesDeVitesse ? Theme.Danger : Theme.Succes,
                () => carte.Centrer(unBus.Latitude, unBus.Longitude, 13))));
    }

    private async Task AfficherLeTrajetAsync(BusSurLaCarte bus)
    {
        if (!AutorisationsDuGps.LeRoleEstDansLaListe(SessionDuPoste.Role, AutorisationsDuGps.RolesQuiSuiventLesBus))
            return;
        ReponseDuServeur<List<PointDuTrajet>> trajet = await ClientDuGps.LireLeTrajetAsync(bus.MissionId);
        if (trajet.EstReussie)
            carte.AfficherUnTrajet(trajet.Resultat!.Select(point => (point.Latitude, point.Longitude)));
        messageDEtat.Text = $"Bus {bus.NumeroInterneDuBus} · {bus.Trajet} · chauffeur {bus.NomDuChauffeur} · {bus.EtatDuDepart}";
    }
}
