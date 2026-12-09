using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.Flotte;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;

namespace MboaTrip.Postes.Ecrans.Flotte;

public class PageDAjoutDUnBus : PageDeLEspace
{
    private readonly TextBox champNumeroInterne;
    private readonly TextBox champImmatriculation;
    private readonly ComboBox listeDesTypes;
    private readonly TextBox champCapaciteReelle;
    private readonly TextBox champMarque;
    private readonly TextBox champModele;
    private readonly TextBox champAnneeDeMiseEnService;
    private readonly TextBox champKilometrage;
    private readonly ComboBox listeDesEtatsMecaniques;
    private readonly TextBlock messageDEtat;
    private readonly Button boutonEnregistrer;

    public PageDAjoutDUnBus(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base("Ajouter un bus", theme, navigateur)
    {
        champNumeroInterne = FabriqueDeControles.ChampDeSaisie(theme);
        champImmatriculation = FabriqueDeControles.ChampDeSaisie(theme);
        listeDesTypes = FabriqueDeControles.ListeDeChoix(TypesDeBus.NomsDesTypes, TypesDeBus.GrandPorteur.Nom);
        champCapaciteReelle = FabriqueDeControles.ChampDeSaisie(theme);
        champCapaciteReelle.Text = TypesDeBus.GrandPorteur.CapaciteParDefaut.ToString();
        champMarque = FabriqueDeControles.ChampDeSaisie(theme);
        champModele = FabriqueDeControles.ChampDeSaisie(theme);
        champAnneeDeMiseEnService = FabriqueDeControles.ChampDeSaisie(theme);
        champAnneeDeMiseEnService.Text = DateTime.Today.Year.ToString();
        champKilometrage = FabriqueDeControles.ChampDeSaisie(theme);
        champKilometrage.Text = "0";
        listeDesEtatsMecaniques = FabriqueDeControles.ListeDeChoix(EtatsMecaniques.TousLesEtats, EtatsMecaniques.Bon);
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);

        listeDesTypes.SelectionChanged += (expediteur, evenement) =>
        {
            if (listeDesTypes.SelectedItem is string typeChoisi)
                champCapaciteReelle.Text = TypesDeBus.CapaciteParDefautDuType(typeChoisi).ToString();
        };

        var formulaire = new Grid { MaxWidth = 860, HorizontalAlignment = HorizontalAlignment.Left };
        formulaire.ColumnDefinitions.Add(new ColumnDefinition());
        formulaire.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
        formulaire.ColumnDefinitions.Add(new ColumnDefinition());
        AjouterUnChamp(formulaire, "Numéro interne (ex. TE-015)", champNumeroInterne, 0, 0);
        AjouterUnChamp(formulaire, "Immatriculation (ex. LT 482 AB)", champImmatriculation, 0, 2);
        AjouterUnChamp(formulaire, "Type de bus", listeDesTypes, 1, 0);
        AjouterUnChamp(formulaire, "Capacité réelle (places)", champCapaciteReelle, 1, 2);
        AjouterUnChamp(formulaire, "Marque", champMarque, 2, 0);
        AjouterUnChamp(formulaire, "Modèle", champModele, 2, 2);
        AjouterUnChamp(formulaire, "Année de mise en service", champAnneeDeMiseEnService, 3, 0);
        AjouterUnChamp(formulaire, "Kilométrage actuel", champKilometrage, 3, 2);
        AjouterUnChamp(formulaire, "État mécanique", listeDesEtatsMecaniques, 4, 0);

        boutonEnregistrer = FabriqueDeControles.Bouton("Enregistrer le bus", theme, estPrincipal: true);
        boutonEnregistrer.Click += async (expediteur, evenement) => await EnregistrerLeBusAsync();
        Button boutonAnnuler = FabriqueDeControles.Bouton("Annuler", theme, estPrincipal: false);
        boutonAnnuler.Margin = new Thickness(12, 0, 0, 0);
        boutonAnnuler.Click += async (expediteur, evenement) => await Navigateur.RevenirALaPagePrecedenteAsync();
        var boutons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
        boutons.Children.Add(boutonEnregistrer);
        boutons.Children.Add(boutonAnnuler);

        var contenu = new StackPanel();
        TextBlock explication = FabriqueDeControles.Texte(
            "Le bus est ajouté avec le statut « Disponible ». Pensez ensuite à enregistrer son assurance et sa visite technique dans son dossier : sans elles, il ne peut pas être affecté à un départ.",
            14, theme.TexteDiscret);
        explication.Margin = new Thickness(0, 0, 0, 18);
        explication.MaxWidth = 860;
        explication.HorizontalAlignment = HorizontalAlignment.Left;
        contenu.Children.Add(explication);
        contenu.Children.Add(FabriqueDeControles.Carte(formulaire, theme, 24));
        contenu.Children.Add(messageDEtat);
        contenu.Children.Add(boutons);
        Content = contenu;
    }

    private void AjouterUnChamp(Grid formulaire, string etiquette, Control champ, int ligne, int colonne)
    {
        while (formulaire.RowDefinitions.Count <= ligne)
            formulaire.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        StackPanel bloc = FabriqueDeControles.ChampAvecEtiquette(etiquette, champ, Theme);
        Grid.SetRow(bloc, ligne);
        Grid.SetColumn(bloc, colonne);
        formulaire.Children.Add(bloc);
    }

    private async Task EnregistrerLeBusAsync()
    {
        if (!FormatsDAffichage.LireUnEntier(champCapaciteReelle.Text, out int capacite)
            || !FormatsDAffichage.LireUnEntier(champAnneeDeMiseEnService.Text, out int annee)
            || !FormatsDAffichage.LireUnEntier(champKilometrage.Text, out int kilometrage))
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, "La capacité, l'année et le kilométrage doivent être des nombres.", "", Theme);
            return;
        }

        var demande = new DemandeDeBus(
            champImmatriculation.Text,
            champNumeroInterne.Text,
            listeDesTypes.SelectedItem as string ?? "",
            capacite,
            champMarque.Text,
            champModele.Text,
            annee,
            kilometrage,
            listeDesEtatsMecaniques.SelectedItem as string ?? "");

        string? erreur = ReglesDuBus.VerifierLaDemande(demande);
        if (erreur is not null)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, "", Theme);
            return;
        }

        boutonEnregistrer.IsEnabled = false;
        erreur = await ClientDeLaFlotte.AjouterUnBusAsync(demande);
        boutonEnregistrer.IsEnabled = true;
        FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, "Bus ajouté à la flotte.", Theme);
        if (erreur is null)
            await Navigateur.RevenirALaPagePrecedenteAsync();
    }
}
