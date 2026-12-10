using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.Comptes;
using MboaTrip.Commun.Roles;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Serveur;

namespace MboaTrip.Postes.Ecrans;

public class FenetreDeDemandeDeCompte : Window
{
    private readonly ThemeDeLApplication theme = ThemeDeLApplication.Clair;
    private readonly TextBox champNom;
    private readonly TextBox champPrenom;
    private readonly TextBox champTelephone;
    private readonly TextBox champNumeroDuPermis;
    private readonly PasswordBox champMotDePasse;
    private readonly PasswordBox champConfirmation;
    private readonly TextBlock texteDuMessage;
    private readonly Button boutonEnvoyer;

    public FenetreDeDemandeDeCompte()
    {
        Title = "MboaTrip · Demande de compte chauffeur";
        Width = 520;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = theme.Fond;

        champNom = FabriqueDeControles.ChampDeSaisie(theme);
        champPrenom = FabriqueDeControles.ChampDeSaisie(theme);
        champTelephone = FabriqueDeControles.ChampDeSaisie(theme);
        champNumeroDuPermis = FabriqueDeControles.ChampDeSaisie(theme);
        champMotDePasse = FabriqueDeControles.ChampDeMotDePasse(theme);
        champConfirmation = FabriqueDeControles.ChampDeMotDePasse(theme);
        texteDuMessage = FabriqueDeControles.Texte("", 14, theme.Danger);
        boutonEnvoyer = FabriqueDeControles.Bouton("Envoyer la demande", theme, estPrincipal: true);
        boutonEnvoyer.Click += async (expediteur, evenement) => await EnvoyerLaDemandeAsync();

        var contenu = new StackPanel { Margin = new Thickness(32) };
        contenu.Children.Add(FabriqueDeControles.Texte("Demander un compte chauffeur", 24, theme.Texte, enGras: true));
        TextBlock explication = FabriqueDeControles.Texte("Votre compte restera bloqué jusqu'à sa validation par l'administrateur.", 14, theme.TexteDiscret);
        explication.Margin = new Thickness(0, 4, 0, 20);
        contenu.Children.Add(explication);
        contenu.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Nom", champNom, theme));
        contenu.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Prénom", champPrenom, theme));
        contenu.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Téléphone (9 chiffres)", champTelephone, theme));
        contenu.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Numéro du permis de conduire", champNumeroDuPermis, theme));
        contenu.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Mot de passe (8 caractères, lettres et chiffres)", champMotDePasse, theme));
        contenu.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Confirmer le mot de passe", champConfirmation, theme));
        texteDuMessage.Margin = new Thickness(0, 0, 0, 12);
        contenu.Children.Add(texteDuMessage);
        contenu.Children.Add(boutonEnvoyer);
        Button boutonRetour = FabriqueDeControles.Bouton("←  Retour à la connexion", theme, estPrincipal: false);
        boutonRetour.Margin = new Thickness(0, 10, 0, 0);
        boutonRetour.Click += (expediteur, evenement) => Close();
        contenu.Children.Add(boutonRetour);
        Content = contenu;
    }

    private async Task EnvoyerLaDemandeAsync()
    {
        texteDuMessage.Foreground = theme.Danger;
        if (champMotDePasse.Password != champConfirmation.Password)
        {
            texteDuMessage.Text = "Les deux mots de passe ne sont pas identiques.";
            return;
        }

        var demande = new DemandeDeCompte(champNom.Text, champPrenom.Text, champTelephone.Text.Replace(" ", ""),
            NomsDesRoles.Chauffeur, champMotDePasse.Password, champNumeroDuPermis.Text);

        boutonEnvoyer.IsEnabled = false;
        string? erreur = await ClientDuServeur.DemanderUnCompteAsync(demande);
        boutonEnvoyer.IsEnabled = true;

        if (erreur is not null)
        {
            texteDuMessage.Text = erreur;
            return;
        }

        texteDuMessage.Foreground = theme.Succes;
        texteDuMessage.Text = "Demande envoyée. Vous pourrez vous connecter dès que l'administrateur l'aura validée.";
        boutonEnvoyer.IsEnabled = false;
    }
}
