using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.Securite;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Impression;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;

namespace MboaTrip.Postes.Ecrans.Securite;

public class PageDeMaSecurite : PageDeLEspace
{
    private readonly StackPanel zoneDeLaDoubleAuthentification = new();
    private readonly TextBlock messageDEtat;

    public PageDeMaSecurite(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base(MenuDeLEspace.LibelleMaSecurite, theme, navigateur)
    {
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);

        var carteDuMotDePasse = new StackPanel();
        carteDuMotDePasse.Children.Add(FabriqueDeControles.Texte("Mot de passe", 17, theme.Texte, enGras: true));
        carteDuMotDePasse.Children.Add(CreerUnTexteDAide("Changez-le si quelqu'un a pu le voir. Il ne doit jamais être écrit sur un papier près du poste."));
        Button boutonChanger = FabriqueDeControles.Bouton("Changer mon mot de passe", theme, estPrincipal: false);
        boutonChanger.HorizontalAlignment = HorizontalAlignment.Left;
        boutonChanger.Click += (expediteur, evenement) => new FenetreDeChangementDuMotDePasse(false) { Owner = Window.GetWindow(this) }.ShowDialog();
        carteDuMotDePasse.Children.Add(boutonChanger);

        var contenu = new StackPanel { MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left };
        Border carte1 = FabriqueDeControles.Carte(carteDuMotDePasse, theme, 22);
        carte1.Margin = new Thickness(0, 0, 0, 16);
        contenu.Children.Add(carte1);
        contenu.Children.Add(FabriqueDeControles.Carte(zoneDeLaDoubleAuthentification, theme, 22));
        contenu.Children.Add(messageDEtat);
        Content = contenu;
    }

    public override async Task ChargerAsync()
    {
        ReponseDuServeur<EtatDeMaDoubleAuthentification> etat = await ClientDeLaSecurite.LireMaDoubleAuthentificationAsync();
        if (!etat.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, etat.Erreur, "", Theme);
            return;
        }
        AfficherLEtat(etat.Resultat!);
    }

    private void AfficherLEtat(EtatDeMaDoubleAuthentification etat)
    {
        zoneDeLaDoubleAuthentification.Children.Clear();
        zoneDeLaDoubleAuthentification.Children.Add(FabriqueDeControles.Texte("Code à 6 chiffres (double authentification)", 17, Theme.Texte, enGras: true));
        zoneDeLaDoubleAuthentification.Children.Add(CreerUnTexteDAide(
            "Même si quelqu'un vole votre mot de passe, il ne peut pas entrer sans le code qui change toutes les 30 secondes sur votre téléphone "
            + "(applications gratuites : Google Authenticator, Microsoft Authenticator)."
            + (etat.EstObligatoirePourMonRole ? " Pour votre rôle, il est obligatoire." : "")));

        if (etat.EstActivee)
        {
            zoneDeLaDoubleAuthentification.Children.Add(FabriqueDeControles.Badge("Activée ✓", Theme.Succes, Theme.Fond));
            if (!etat.EstObligatoirePourMonRole)
                AjouterLaDesactivation();
            return;
        }

        zoneDeLaDoubleAuthentification.Children.Add(FabriqueDeControles.Badge(etat.EstObligatoirePourMonRole ? "À activer maintenant" : "Désactivée",
            etat.EstObligatoirePourMonRole ? Theme.Danger : Theme.Attention, Theme.Fond));
        Button boutonActiver = FabriqueDeControles.Bouton("Activer avec mon téléphone", Theme, estPrincipal: true);
        boutonActiver.HorizontalAlignment = HorizontalAlignment.Left;
        boutonActiver.Margin = new Thickness(0, 12, 0, 0);
        boutonActiver.Click += async (expediteur, evenement) => await AfficherLeQrCodeAsync();
        zoneDeLaDoubleAuthentification.Children.Add(boutonActiver);
    }

    private async Task AfficherLeQrCodeAsync()
    {
        ReponseDuServeur<PreparationDeLaDoubleAuthentification> preparation = await ClientDeLaSecurite.PreparerMaDoubleAuthentificationAsync();
        if (!preparation.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, preparation.Erreur, "", Theme);
            return;
        }

        zoneDeLaDoubleAuthentification.Children.Add(CreerUnTexteDAide("1. Dans l'application d'authentification, touchez « + » puis « Scanner un QR code »."));
        zoneDeLaDoubleAuthentification.Children.Add(new Image
        {
            Source = GenerateurDeQrCode.CreerLImageDuQrCode(preparation.Resultat!.LienPourLApplication),
            Width = 220,
            Height = 220,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 6, 0, 6)
        });
        zoneDeLaDoubleAuthentification.Children.Add(CreerUnTexteDAide($"Sans appareil photo, tapez cette clé : {preparation.Resultat.SecretEnBase32}"));
        zoneDeLaDoubleAuthentification.Children.Add(CreerUnTexteDAide("2. Tapez le code à 6 chiffres affiché par l'application :"));
        TextBox champCode = FabriqueDeControles.ChampDeSaisie(Theme);
        champCode.Width = 200;
        champCode.HorizontalAlignment = HorizontalAlignment.Left;
        zoneDeLaDoubleAuthentification.Children.Add(champCode);
        Button boutonConfirmer = FabriqueDeControles.Bouton("Confirmer l'activation", Theme, estPrincipal: true);
        boutonConfirmer.HorizontalAlignment = HorizontalAlignment.Left;
        boutonConfirmer.Margin = new Thickness(0, 10, 0, 0);
        boutonConfirmer.Click += async (expediteur, evenement) =>
        {
            string? erreur = await ClientDeLaSecurite.ActiverMaDoubleAuthentificationAsync(champCode.Text);
            if (erreur is null)
                await ChargerAsync();
            FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, "Activée : le code vous sera demandé à chaque connexion.", Theme);
        };
        zoneDeLaDoubleAuthentification.Children.Add(boutonConfirmer);
    }

    private void AjouterLaDesactivation()
    {
        PasswordBox champMotDePasse = FabriqueDeControles.ChampDeMotDePasse(Theme);
        TextBox champCode = FabriqueDeControles.ChampDeSaisie(Theme);
        zoneDeLaDoubleAuthentification.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Mot de passe", champMotDePasse, Theme));
        zoneDeLaDoubleAuthentification.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Code à 6 chiffres", champCode, Theme));
        Button boutonDesactiver = FabriqueDeControles.Bouton("Désactiver", Theme, estPrincipal: false);
        boutonDesactiver.HorizontalAlignment = HorizontalAlignment.Left;
        boutonDesactiver.Click += async (expediteur, evenement) =>
        {
            string? erreur = await ClientDeLaSecurite.DesactiverMaDoubleAuthentificationAsync(champMotDePasse.Password, champCode.Text);
            champMotDePasse.Clear();
            if (erreur is null)
                await ChargerAsync();
            FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, "Double authentification désactivée.", Theme);
        };
        zoneDeLaDoubleAuthentification.Children.Add(boutonDesactiver);
    }

    private TextBlock CreerUnTexteDAide(string texte)
    {
        TextBlock aide = FabriqueDeControles.Texte(texte, 14, Theme.TexteDiscret);
        aide.TextWrapping = TextWrapping.Wrap;
        aide.Margin = new Thickness(0, 6, 0, 8);
        return aide;
    }
}
