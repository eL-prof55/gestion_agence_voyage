using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.Comptes;
using MboaTrip.Commun.Roles;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Ecrans.Securite;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;

namespace MboaTrip.Postes.Ecrans.Profil;

public class PageDeMonProfil : PageDeLEspace
{
    private readonly StackPanel zoneDeLIdentite = new();
    private readonly StackPanel zoneDeLaSecurite = new();
    private readonly TextBox champDuTelephone;
    private readonly TextBlock messageDEtat;

    public PageDeMonProfil(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base(MenuDeLEspace.LibelleMonProfil, theme, navigateur)
    {
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        champDuTelephone = FabriqueDeControles.ChampDeSaisie(theme);
        champDuTelephone.Width = 260;
        champDuTelephone.HorizontalAlignment = HorizontalAlignment.Left;

        Button boutonEnregistrer = FabriqueDeControles.Bouton("Enregistrer le téléphone", theme, estPrincipal: true);
        boutonEnregistrer.HorizontalAlignment = HorizontalAlignment.Left;
        boutonEnregistrer.Margin = new Thickness(0, 10, 0, 0);
        boutonEnregistrer.Click += async (expediteur, evenement) => await EnregistrerLeTelephoneAsync();

        var zoneDuTelephone = new StackPanel();
        zoneDuTelephone.Children.Add(FabriqueDeControles.Texte("Mon téléphone", 17, theme.Texte, enGras: true));
        TextBlock aideDuTelephone = FabriqueDeControles.Texte("L'agence vous appelle sur ce numéro (missions, urgences). 9 chiffres, par exemple 690000000.", 13, theme.TexteDiscret);
        aideDuTelephone.TextWrapping = TextWrapping.Wrap;
        aideDuTelephone.Margin = new Thickness(0, 4, 0, 10);
        zoneDuTelephone.Children.Add(aideDuTelephone);
        zoneDuTelephone.Children.Add(champDuTelephone);
        zoneDuTelephone.Children.Add(boutonEnregistrer);

        var contenu = new StackPanel { MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left };
        contenu.Children.Add(CarteAvecMarge(zoneDeLIdentite));
        contenu.Children.Add(CarteAvecMarge(zoneDuTelephone));
        contenu.Children.Add(CarteAvecMarge(zoneDeLaSecurite));
        contenu.Children.Add(messageDEtat);
        Content = contenu;
    }

    public override async Task ChargerAsync()
    {
        ReponseDuServeur<MonProfil> reponse = await ClientDeMonProfil.LireMonProfilAsync();
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }
        AfficherLeProfil(reponse.Resultat!);
    }

    private void AfficherLeProfil(MonProfil profil)
    {
        zoneDeLIdentite.Children.Clear();
        zoneDeLIdentite.Children.Add(FabriqueDeControles.Texte(profil.NomComplet, 24, Theme.Texte, enGras: true));
        Border badgeDuRole = FabriqueDeControles.Badge(profil.Role, Theme.Accent, Theme.TexteSurAccent);
        badgeDuRole.HorizontalAlignment = HorizontalAlignment.Left;
        badgeDuRole.Margin = new Thickness(0, 6, 0, 12);
        zoneDeLIdentite.Children.Add(badgeDuRole);
        zoneDeLIdentite.Children.Add(LigneDInformation("Identifiant de connexion", profil.Identifiant));
        zoneDeLIdentite.Children.Add(LigneDInformation("Dans l'agence depuis le", FormatsDAffichage.Date(profil.DateDeCreation)));
        zoneDeLIdentite.Children.Add(LigneDInformation("Dernière connexion",
            profil.DateDeDerniereConnexion is DateTime derniereConnexion ? FormatsDAffichage.DateEtHeure(derniereConnexion) : "Première connexion"));
        if (profil.Role == NomsDesRoles.Chauffeur)
            zoneDeLIdentite.Children.Add(LigneDInformation("Numéro du permis", profil.NumeroDuPermis == "" ? "Non renseigné (voir l'administrateur)" : profil.NumeroDuPermis));

        champDuTelephone.Text = profil.Telephone;

        zoneDeLaSecurite.Children.Clear();
        zoneDeLaSecurite.Children.Add(FabriqueDeControles.Texte("Sécurité de mon compte", 17, Theme.Texte, enGras: true));
        Border badgeDeLaSecurite = profil.LaDoubleAuthentificationEstActivee
            ? FabriqueDeControles.Badge("Code à 6 chiffres activé ✓", Theme.Succes, Theme.Fond)
            : FabriqueDeControles.Badge("Code à 6 chiffres non activé", Theme.Attention, Theme.Fond);
        badgeDeLaSecurite.HorizontalAlignment = HorizontalAlignment.Left;
        badgeDeLaSecurite.Margin = new Thickness(0, 8, 0, 10);
        zoneDeLaSecurite.Children.Add(badgeDeLaSecurite);
        Button boutonMaSecurite = FabriqueDeControles.Bouton("Ouvrir « Ma sécurité »", Theme, estPrincipal: false);
        boutonMaSecurite.HorizontalAlignment = HorizontalAlignment.Left;
        boutonMaSecurite.Click += async (expediteur, evenement) => await Navigateur.OuvrirLaPageAsync(new PageDeMaSecurite(Theme, Navigateur));
        zoneDeLaSecurite.Children.Add(boutonMaSecurite);
    }

    private StackPanel LigneDInformation(string libelle, string valeur)
    {
        var ligne = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        TextBlock texteDuLibelle = FabriqueDeControles.Texte(libelle + " :", 14, Theme.TexteDiscret);
        texteDuLibelle.Width = 220;
        ligne.Children.Add(texteDuLibelle);
        ligne.Children.Add(FabriqueDeControles.Texte(valeur, 14, Theme.Texte, enGras: true));
        return ligne;
    }

    private Border CarteAvecMarge(UIElement contenu)
    {
        Border carte = FabriqueDeControles.Carte(contenu, Theme, 22);
        carte.Margin = new Thickness(0, 0, 0, 16);
        return carte;
    }

    private async Task EnregistrerLeTelephoneAsync()
    {
        string? erreur = ReglesDuTelephone.VerifierLeTelephone(champDuTelephone.Text)
            ?? await ClientDeMonProfil.ModifierMonTelephoneAsync(champDuTelephone.Text);
        FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, "Téléphone enregistré.", Theme);
    }
}
