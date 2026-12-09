using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.Gps;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;

namespace MboaTrip.Postes.Ecrans.Gps;

public class PageDesZonesDeVitesse : PageDeLEspace
{
    private readonly TextBox champNom;
    private readonly ComboBox listeDesTypes;
    private readonly TextBox champLatitude;
    private readonly TextBox champLongitude;
    private readonly TextBox champRayon;
    private readonly TextBox champVitesse;
    private readonly TextBox champRemarque;
    private readonly TextBlock titreDuFormulaire;
    private readonly TextBlock messageDEtat;
    private readonly ContentControl zoneDuTableau = new();
    private ZoneDeVitesseAffichee? zoneEnModification;

    public PageDesZonesDeVitesse(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base(MenuDeLEspace.LibelleZonesDeVitesse, theme, navigateur)
    {
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        champNom = FabriqueDeControles.ChampDeSaisie(theme);
        listeDesTypes = FabriqueDeControles.ListeDeChoix(TypesDeZoneDeVitesse.TousLesTypes, TypesDeZoneDeVitesse.RadarFixe);
        champLatitude = FabriqueDeControles.ChampDeSaisie(theme);
        champLongitude = FabriqueDeControles.ChampDeSaisie(theme);
        champRayon = FabriqueDeControles.ChampDeSaisie(theme);
        champVitesse = FabriqueDeControles.ChampDeSaisie(theme);
        champRemarque = FabriqueDeControles.ChampDeSaisie(theme);
        titreDuFormulaire = FabriqueDeControles.Texte("Nouvelle zone", 17, theme.Texte, enGras: true);

        var formulaire = new StackPanel();
        formulaire.Children.Add(titreDuFormulaire);
        TextBlock aide = FabriqueDeControles.Texte(
            "Astuce : dans Google Maps ou OpenStreetMap, clic droit sur l'endroit → copiez les deux nombres (latitude, longitude). "
            + "Le téléphone du chauffeur annonce la zone 800 m avant et affiche la vitesse permise.",
            13, theme.TexteDiscret);
        aide.TextWrapping = TextWrapping.Wrap;
        aide.Margin = new Thickness(0, 4, 0, 8);
        formulaire.Children.Add(aide);
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Nom (ex. : Radar sortie Edéa)", champNom, theme));
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Type", listeDesTypes, theme));
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Latitude (ex. : 3.80612)", champLatitude, theme));
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Longitude (ex. : 10.13405)", champLongitude, theme));
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Rayon en mètres", champRayon, theme));
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Vitesse limite (km/h)", champVitesse, theme));
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Remarque", champRemarque, theme));

        var boutons = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        boutons.Children.Add(CreerUnBouton("Enregistrer", true, EnregistrerAsync));
        boutons.Children.Add(CreerUnBouton("Nouvelle zone", false, () => { ViderLeFormulaire(); return Task.CompletedTask; }));
        boutons.Children.Add(CreerUnBouton("Supprimer", false, SupprimerAsync));
        formulaire.Children.Add(boutons);
        formulaire.Children.Add(messageDEtat);

        var grille = new Grid();
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grille.Children.Add(zoneDuTableau);
        Border carte = FabriqueDeControles.Carte(formulaire, theme, 20);
        carte.VerticalAlignment = VerticalAlignment.Top;
        Grid.SetColumn(carte, 2);
        grille.Children.Add(carte);
        Content = grille;
        ViderLeFormulaire();
    }

    public override async Task ChargerAsync()
    {
        ReponseDuServeur<List<ZoneDeVitesseAffichee>> reponse = await ClientDuGps.ListerLesZonesAsync();
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }
        zoneDuTableau.Content = FabriqueDeControles.Tableau(Theme,
            ["Nom", "Type", "Position", "Rayon", "Limite"],
            [1.6, 1, 1.6, 0.6, 0.6],
            reponse.Resultat!.Select(zone => new LigneDuTableau(
                [zone.Nom, zone.TypeDeZone, $"{zone.Latitude:0.00000}, {zone.Longitude:0.00000}", $"{zone.RayonEnMetres} m", $"{zone.VitesseLimiteEnKmH} km/h"],
                Theme.Attention,
                () => RemplirLeFormulaire(zone))));
    }

    private void RemplirLeFormulaire(ZoneDeVitesseAffichee zone)
    {
        zoneEnModification = zone;
        titreDuFormulaire.Text = $"Modifier la zone n° {zone.Id}";
        champNom.Text = zone.Nom;
        listeDesTypes.SelectedItem = zone.TypeDeZone;
        champLatitude.Text = zone.Latitude.ToString(CultureInfo.InvariantCulture);
        champLongitude.Text = zone.Longitude.ToString(CultureInfo.InvariantCulture);
        champRayon.Text = zone.RayonEnMetres.ToString();
        champVitesse.Text = zone.VitesseLimiteEnKmH.ToString();
        champRemarque.Text = zone.Remarque;
    }

    private void ViderLeFormulaire()
    {
        zoneEnModification = null;
        titreDuFormulaire.Text = "Nouvelle zone";
        champNom.Text = "";
        listeDesTypes.SelectedItem = TypesDeZoneDeVitesse.RadarFixe;
        champLatitude.Text = "";
        champLongitude.Text = "";
        champRayon.Text = "300";
        champVitesse.Text = "60";
        champRemarque.Text = "";
    }

    private static bool LireUnNombreAVirgule(string texte, out double nombre)
        => double.TryParse(texte.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out nombre);

    private async Task EnregistrerAsync()
    {
        if (!LireUnNombreAVirgule(champLatitude.Text, out double latitude) || !LireUnNombreAVirgule(champLongitude.Text, out double longitude)
            || !FormatsDAffichage.LireUnEntier(champRayon.Text, out int rayon) || !FormatsDAffichage.LireUnEntier(champVitesse.Text, out int vitesse))
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, "Latitude, longitude, rayon et vitesse doivent être des nombres.", "", Theme);
            return;
        }
        var zone = new ZoneDeVitesseAffichee
        {
            Nom = champNom.Text,
            TypeDeZone = listeDesTypes.SelectedItem as string ?? "",
            Latitude = latitude,
            Longitude = longitude,
            RayonEnMetres = rayon,
            VitesseLimiteEnKmH = vitesse,
            Remarque = champRemarque.Text
        };
        string? erreur = zoneEnModification is null
            ? await ClientDuGps.CreerUneZoneAsync(zone)
            : await ClientDuGps.ModifierUneZoneAsync(zoneEnModification.Id, zone);
        if (erreur is null)
        {
            ViderLeFormulaire();
            await ChargerAsync();
        }
        FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, "Zone enregistrée.", Theme);
    }

    private async Task SupprimerAsync()
    {
        if (zoneEnModification is null)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, "Cliquez d'abord sur une zone dans le tableau.", "", Theme);
            return;
        }
        if (MessageBox.Show($"Supprimer la zone « {zoneEnModification.Nom} » ?", "Zones de vitesse", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;
        string? erreur = await ClientDuGps.SupprimerUneZoneAsync(zoneEnModification.Id);
        if (erreur is null)
        {
            ViderLeFormulaire();
            await ChargerAsync();
        }
        FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, "Zone supprimée.", Theme);
    }

    private Button CreerUnBouton(string libelle, bool estPrincipal, Func<Task> action)
    {
        Button bouton = FabriqueDeControles.Bouton(libelle, Theme, estPrincipal);
        bouton.Margin = new Thickness(0, 0, 10, 8);
        bouton.Click += async (expediteur, evenement) => await action();
        return bouton;
    }
}
