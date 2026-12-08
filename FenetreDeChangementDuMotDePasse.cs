using System.Windows;
using System.Windows.Controls;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Serveur;
using MboaTrip.Postes.Session;

namespace MboaTrip.Postes.Ecrans;

public class FenetreDeChangementDuMotDePasse : Window
{
    private readonly ThemeDeLApplication theme;
    private readonly PasswordBox champAncienMotDePasse;
    private readonly PasswordBox champNouveauMotDePasse;
    private readonly PasswordBox champConfirmation;
    private readonly TextBlock texteDErreur;
    private readonly Button boutonValider;

    public FenetreDeChangementDuMotDePasse(bool estObligatoire)
    {
        theme = ThemeDeLApplication.PourLeRole(SessionDuPoste.Role);
        Title = "MboaTrip · Changer le mot de passe";
        Width = 480;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = theme.Fond;

        champAncienMotDePasse = FabriqueDeControles.ChampDeMotDePasse(theme);
        champNouveauMotDePasse = FabriqueDeControles.ChampDeMotDePasse(theme);
        champConfirmation = FabriqueDeControles.ChampDeMotDePasse(theme);
        texteDErreur = FabriqueDeControles.Texte("", 14, theme.Danger);
        boutonValider = FabriqueDeControles.Bouton("Enregistrer le nouveau mot de passe", theme, estPrincipal: true);
        boutonValider.Click += async (expediteur, evenement) => await ChangerLeMotDePasseAsync();

        var contenu = new StackPanel { Margin = new Thickness(32) };
        contenu.Children.Add(FabriqueDeControles.Texte("Choisissez votre mot de passe", 24, theme.Texte, enGras: true));
        string raison = estObligatoire
            ? "C'est votre première connexion : remplacez le mot de passe temporaire donné par l'administrateur."
            : "Remplacez votre mot de passe actuel.";
        TextBlock explication = FabriqueDeControles.Texte(raison, 14, theme.TexteDiscret);
        explication.Margin = new Thickness(0, 4, 0, 20);
        contenu.Children.Add(explication);
        contenu.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Mot de passe actuel", champAncienMotDePasse, theme));
        contenu.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Nouveau mot de passe (8 caractères, lettres et chiffres)", champNouveauMotDePasse, theme));
        contenu.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Confirmer le nouveau mot de passe", champConfirmation, theme));
        texteDErreur.Margin = new Thickness(0, 0, 0, 12);
        contenu.Children.Add(texteDErreur);
        contenu.Children.Add(boutonValider);
        Button boutonRetour = FabriqueDeControles.Bouton(estObligatoire ? "←  Retour à la connexion" : "←  Retour", theme, estPrincipal: false);
        boutonRetour.Margin = new Thickness(0, 10, 0, 0);
        boutonRetour.Click += (expediteur, evenement) => DialogResult = false;
        contenu.Children.Add(boutonRetour);
        Content = contenu;
    }

    private async Task ChangerLeMotDePasseAsync()
    {
        if (champNouveauMotDePasse.Password != champConfirmation.Password)
        {
            texteDErreur.Text = "Les deux nouveaux mots de passe ne sont pas identiques.";
            return;
        }

        boutonValider.IsEnabled = false;
        string? erreur = await ClientDuServeur.ChangerLeMotDePasseAsync(champAncienMotDePasse.Password, champNouveauMotDePasse.Password);
        boutonValider.IsEnabled = true;

        if (erreur is not null)
        {
            texteDErreur.Text = erreur;
            return;
        }
        DialogResult = true;
    }
}
