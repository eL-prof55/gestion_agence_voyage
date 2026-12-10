using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MboaTrip.Commun.Roles;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Configuration;
using MboaTrip.Postes.Serveur;
using MboaTrip.Postes.Session;

namespace MboaTrip.Postes.Ecrans;

public class FenetreDuChoixDeLEspace : Window
{
    private readonly ThemeDeLApplication theme = ThemeDeLApplication.VertForet;
    private readonly SurveillanceDeLInactivite surveillanceDeLInactivite;
    private readonly TextBlock texteDuMessage;

    private bool laFenetreEstFermee;

    public bool LEmployeVeutSeReconnecter { get; private set; }

    public FenetreDuChoixDeLEspace()
    {
        Title = "MboaTrip · Choix de l'espace de travail";
        Width = 1280;
        Height = 820;
        MinWidth = 960;
        MinHeight = 640;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = theme.Fond;

        texteDuMessage = FabriqueDeControles.Texte("", 14, theme.TexteDiscret);

        var page = new DockPanel { Margin = new Thickness(56, 36, 56, 36) };
        UIElement enTete = CreerLEnTete();
        DockPanel.SetDock(enTete, Dock.Top);
        page.Children.Add(enTete);
        DockPanel.SetDock(texteDuMessage, Dock.Bottom);
        page.Children.Add(texteDuMessage);
        page.Children.Add(new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = CreerLaGrilleDesEspaces() });
        Content = page;

        surveillanceDeLInactivite = new SurveillanceDeLInactivite(ParametresDuPoste.Actuels.MinutesDInactiviteAvantDeconnexion);
        surveillanceDeLInactivite.QuandLeDelaiEstDepasse += DeconnecterPourInactivite;
        Loaded += (expediteur, evenement) => surveillanceDeLInactivite.Demarrer();
        Closed += (expediteur, evenement) =>
        {
            laFenetreEstFermee = true;
            surveillanceDeLInactivite.Arreter();
        };
    }

    private UIElement CreerLEnTete()
    {
        var enTete = new DockPanel { Margin = new Thickness(0, 0, 0, 28) };

        var blocDeLEmploye = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var identite = new StackPanel { Margin = new Thickness(0, 0, 16, 0) };
        TextBlock nom = FabriqueDeControles.Texte(SessionDuPoste.NomComplet, 15, theme.Texte, enGras: true);
        nom.TextAlignment = TextAlignment.Right;
        TextBlock role = FabriqueDeControles.Texte(SessionDuPoste.Role, 13, theme.TexteDiscret);
        role.TextAlignment = TextAlignment.Right;
        identite.Children.Add(nom);
        identite.Children.Add(role);
        blocDeLEmploye.Children.Add(identite);
        Button boutonSeDeconnecter = FabriqueDeControles.Bouton("Se déconnecter", theme, estPrincipal: false);
        boutonSeDeconnecter.Click += (expediteur, evenement) => SeDeconnecter();
        blocDeLEmploye.Children.Add(boutonSeDeconnecter);
        DockPanel.SetDock(blocDeLEmploye, Dock.Right);
        enTete.Children.Add(blocDeLEmploye);

        var titres = new StackPanel();
        titres.Children.Add(FabriqueDeControles.Logo(theme, 22));
        TextBlock titre = FabriqueDeControles.Texte("Choisissez votre espace de travail", 34, theme.Texte, enGras: true);
        titre.Margin = new Thickness(0, 22, 0, 4);
        titres.Children.Add(titre);
        string phrase = SessionDuPoste.Role == NomsDesRoles.Administrateur
            ? "Vous êtes administrateur : tous les espaces vous sont ouverts."
            : $"Vous avez accès à l'espace {SessionDuPoste.Role}. Les autres espaces sont verrouillés.";
        titres.Children.Add(FabriqueDeControles.Texte(phrase, 16, theme.TexteDiscret));
        enTete.Children.Add(titres);
        return enTete;
    }

    private UIElement CreerLaGrilleDesEspaces()
    {
        var grille = new WrapPanel();
        foreach (EspaceDeTravail espace in EspacesAutorisesParRole.TousLesEspaces)
            grille.Children.Add(CreerLaCarteDeLEspace(espace));
        return grille;
    }

    private UIElement CreerLaCarteDeLEspace(EspaceDeTravail espace)
    {
        bool estAutorise = SessionDuPoste.EspacesAutorises.Contains(espace.RoleConcerne);

        var contenu = new StackPanel();
        var ligneDuHaut = new DockPanel { Margin = new Thickness(0, 0, 0, 26) };
        var badge = new Border
        {
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(10, 4, 10, 4),
            Background = estAutorise ? theme.Accent : theme.FondDuMenu,
            Child = FabriqueDeControles.Texte(estAutorise ? "Ouvrir" : "Verrouillé", 12, estAutorise ? theme.TexteSurAccent : theme.TexteDiscret, enGras: true)
        };
        DockPanel.SetDock(badge, Dock.Right);
        ligneDuHaut.Children.Add(badge);
        ligneDuHaut.Children.Add(new Border());
        contenu.Children.Add(ligneDuHaut);
        contenu.Children.Add(FabriqueDeControles.Texte(espace.Titre, 22, theme.Texte, enGras: true));
        TextBlock description = FabriqueDeControles.Texte(espace.Description, 14, theme.TexteDiscret);
        description.Margin = new Thickness(0, 6, 0, 0);
        contenu.Children.Add(description);

        Border carte = FabriqueDeControles.Carte(contenu, theme, 24);
        carte.Width = 270;
        carte.Height = 200;
        carte.Margin = new Thickness(0, 0, 20, 20);
        carte.Opacity = estAutorise ? 1 : 0.45;
        carte.Cursor = Cursors.Hand;
        carte.MouseLeftButtonUp += async (expediteur, evenement) => await OuvrirLEspaceAsync(espace, estAutorise);
        return carte;
    }

    private async Task OuvrirLEspaceAsync(EspaceDeTravail espace, bool estAutorise)
    {
        if (!estAutorise)
        {
            texteDuMessage.Foreground = theme.Danger;
            texteDuMessage.Text = $"Accès refusé : votre compte {SessionDuPoste.Role} ne peut pas ouvrir l'espace {espace.Titre}. Tentative enregistrée.";
            await ClientDuServeur.TracerUneOperationAsync("Accès refusé", $"Tentative d'ouverture de l'espace {espace.Titre}.");
            return;
        }

        texteDuMessage.Text = "";
        await ClientDuServeur.TracerUneOperationAsync("Ouverture d'espace", espace.Titre);
        var fenetreDeLEspace = new FenetreDeLEspace(espace) { Owner = this };
        Hide();
        fenetreDeLEspace.ShowDialog();

        if (laFenetreEstFermee)
            return;
        if (fenetreDeLEspace.LEmployeSEstDeconnecte)
        {
            LEmployeVeutSeReconnecter = true;
            Close();
            return;
        }
        Show();
        Activate();
    }

    private void SeDeconnecter()
    {
        _ = ClientDuServeur.TracerUneOperationAsync("Déconnexion", "");
        LEmployeVeutSeReconnecter = true;
        Close();
    }

    private void DeconnecterPourInactivite()
    {
        _ = ClientDuServeur.TracerUneOperationAsync("Déconnexion automatique", $"{ParametresDuPoste.Actuels.MinutesDInactiviteAvantDeconnexion} minutes sans activité.");
        foreach (Window fenetre in OwnedWindows)
            fenetre.Close();
        LEmployeVeutSeReconnecter = true;
        Close();
    }
}
