using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.Departs;
using MboaTrip.Commun.Planning;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;

namespace MboaTrip.Postes.Ecrans.Departs;

public class PageDesTrajets : PageDeLEspace
{
    private readonly ComboBox listeVilleDeDepart;
    private readonly ComboBox listeVilleDArrivee;
    private readonly TextBox champDuree;
    private readonly TextBox champDistance;
    private readonly TextBox champTarifNormal;
    private readonly TextBox champTarifVip;
    private readonly TextBox champEscales;
    private readonly CheckBox caseActif;
    private readonly TextBlock titreDuFormulaire;
    private readonly TextBlock messageDEtat;
    private readonly ContentControl zoneDuTableau = new();
    private int? trajetEnModification;

    public PageDesTrajets(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base(MenuDeLEspace.LibelleTrajets, theme, navigateur)
    {
        listeVilleDeDepart = ListeDeVillesModifiable();
        listeVilleDArrivee = ListeDeVillesModifiable();
        champDuree = FabriqueDeControles.ChampDeSaisie(theme);
        champDistance = FabriqueDeControles.ChampDeSaisie(theme);
        champTarifNormal = FabriqueDeControles.ChampDeSaisie(theme);
        champTarifVip = FabriqueDeControles.ChampDeSaisie(theme);
        champEscales = FabriqueDeControles.ChampDeSaisie(theme);
        caseActif = new CheckBox { Content = "Trajet actif (proposé au guichet)", IsChecked = true, Foreground = theme.Texte, FontSize = 14, Margin = new Thickness(0, 4, 0, 12) };
        titreDuFormulaire = FabriqueDeControles.Texte("", 17, theme.Texte, enGras: true);
        titreDuFormulaire.Margin = new Thickness(0, 0, 0, 12);
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);

        var formulaire = new StackPanel();
        formulaire.Children.Add(titreDuFormulaire);
        formulaire.Children.Add(LigneDeChamps(("Ville de départ", listeVilleDeDepart), ("Ville d'arrivée", listeVilleDArrivee), ("Durée (ex. 4:30)", champDuree), ("Distance (km)", champDistance)));
        formulaire.Children.Add(LigneDeChamps(("Tarif normal (FCFA)", champTarifNormal), ("Tarif VIP (FCFA)", champTarifVip), ("Escales (séparées par ;)", champEscales)));
        formulaire.Children.Add(caseActif);
        var boutons = new StackPanel { Orientation = Orientation.Horizontal };
        Button boutonEnregistrer = FabriqueDeControles.Bouton("Enregistrer le trajet", theme, estPrincipal: true);
        boutonEnregistrer.Click += async (expediteur, evenement) => await EnregistrerLeTrajetAsync();
        Button boutonNouveau = FabriqueDeControles.Bouton("Nouveau trajet", theme, estPrincipal: false);
        boutonNouveau.Margin = new Thickness(12, 0, 0, 0);
        boutonNouveau.Click += (expediteur, evenement) => ViderLeFormulaire();
        boutons.Children.Add(boutonEnregistrer);
        boutons.Children.Add(boutonNouveau);
        formulaire.Children.Add(boutons);

        var contenu = new StackPanel();
        contenu.Children.Add(FabriqueDeControles.Carte(formulaire, theme, 22));
        contenu.Children.Add(messageDEtat);
        TextBlock aide = FabriqueDeControles.Texte("Cliquez sur un trajet pour le modifier (tarifs, escales, durée) ou le désactiver.", 13, theme.TexteDiscret);
        aide.Margin = new Thickness(0, 0, 0, 8);
        contenu.Children.Add(aide);
        contenu.Children.Add(zoneDuTableau);
        Content = contenu;
        ViderLeFormulaire();
    }

    private static ComboBox ListeDeVillesModifiable()
    {
        ComboBox liste = FabriqueDeControles.ListeDeChoix(VillesDesTrajets.ToutesLesVilles);
        liste.IsEditable = true;
        return liste;
    }

    public override async Task ChargerAsync()
    {
        ReponseDuServeur<List<TrajetAffiche>> reponse = await ClientDesDeparts.ListerLesTrajetsAsync(seulementActifs: false);
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }

        zoneDuTableau.Content = FabriqueDeControles.Tableau(
            Theme,
            ["Trajet", "Durée", "Distance", "Escales", "Tarif normal", "Tarif VIP", "État"],
            [1.8, 0.8, 0.8, 1.5, 1, 1, 0.8],
            reponse.Resultat!.Select(trajet => new LigneDuTableau(
                [
                    trajet.Nom,
                    trajet.DureeAffichee,
                    $"{trajet.DistanceEnKilometres} km",
                    trajet.Escales.Count == 0 ? "—" : string.Join(", ", trajet.Escales),
                    FormatsDAffichage.Montant(trajet.TarifNormal),
                    FormatsDAffichage.Montant(trajet.TarifVip),
                    trajet.EstActif ? "Actif" : "Désactivé"
                ],
                trajet.EstActif ? Theme.Succes : Theme.Danger,
                () => RemplirLeFormulaire(trajet))));
    }

    private void ViderLeFormulaire()
    {
        trajetEnModification = null;
        titreDuFormulaire.Text = "Nouveau trajet";
        listeVilleDeDepart.Text = "Douala";
        listeVilleDArrivee.Text = "";
        champDuree.Text = "";
        champDistance.Text = "";
        champTarifNormal.Text = "";
        champTarifVip.Text = "";
        champEscales.Text = "";
        caseActif.IsChecked = true;
    }

    private void RemplirLeFormulaire(TrajetAffiche trajet)
    {
        trajetEnModification = trajet.Identifiant;
        titreDuFormulaire.Text = $"Modifier le trajet {trajet.Nom}";
        listeVilleDeDepart.Text = trajet.VilleDeDepart;
        listeVilleDArrivee.Text = trajet.VilleDArrivee;
        champDuree.Text = $"{trajet.DureeEstimeeEnMinutes / 60}:{trajet.DureeEstimeeEnMinutes % 60:00}";
        champDistance.Text = trajet.DistanceEnKilometres.ToString();
        champTarifNormal.Text = trajet.TarifNormal.ToString("0");
        champTarifVip.Text = trajet.TarifVip.ToString("0");
        champEscales.Text = string.Join("; ", trajet.Escales);
        caseActif.IsChecked = trajet.EstActif;
    }

    private async Task EnregistrerLeTrajetAsync()
    {
        if (!FormatsDAffichage.LireUneHeure(champDuree.Text, out TimeSpan duree)
            || !FormatsDAffichage.LireUnEntier(champDistance.Text, out int distance)
            || !FormatsDAffichage.LireUnMontant(champTarifNormal.Text, out decimal tarifNormal)
            || !FormatsDAffichage.LireUnMontant(champTarifVip.Text, out decimal tarifVip))
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, "Vérifiez la durée (4:30), la distance et les tarifs (des nombres).", "", Theme);
            return;
        }

        var demande = new DemandeDeTrajet(listeVilleDeDepart.Text, listeVilleDArrivee.Text, (int)duree.TotalMinutes, distance,
            tarifNormal, tarifVip, champEscales.Text.Split(';').Select(escale => escale.Trim()).Where(escale => escale.Length > 0).ToList(),
            caseActif.IsChecked == true);
        string? erreur = trajetEnModification is int identifiant
            ? await ClientDesDeparts.ModifierUnTrajetAsync(identifiant, demande)
            : await ClientDesDeparts.AjouterUnTrajetAsync(demande);
        FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, "Trajet enregistré.", Theme);
        if (erreur is null)
        {
            ViderLeFormulaire();
            await ChargerAsync();
        }
    }

    private Grid LigneDeChamps(params (string Etiquette, Control Champ)[] champs)
    {
        var ligne = new Grid();
        for (int position = 0; position < champs.Length; position++)
        {
            ligne.ColumnDefinitions.Add(new ColumnDefinition());
            StackPanel bloc = FabriqueDeControles.ChampAvecEtiquette(champs[position].Etiquette, champs[position].Champ, Theme);
            bloc.Margin = new Thickness(0, 0, position < champs.Length - 1 ? 14 : 0, 0);
            Grid.SetColumn(bloc, position);
            ligne.Children.Add(bloc);
        }
        return ligne;
    }
}
