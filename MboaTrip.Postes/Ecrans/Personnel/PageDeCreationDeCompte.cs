using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.Comptes;
using MboaTrip.Commun.Roles;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;

namespace MboaTrip.Postes.Ecrans.Personnel;

public class PageDeCreationDeCompte : PageDeLEspace
{
    private readonly TextBox champNom;
    private readonly TextBox champPrenom;
    private readonly TextBox champTelephone;
    private readonly ComboBox listeDesRoles;
    private readonly TextBox champNumeroDuPermis;
    private readonly StackPanel blocDuPermis;
    private readonly TextBox champMotDePasseTemporaire;
    private readonly TextBlock messageDEtat;
    private readonly Button boutonCreer;

    public PageDeCreationDeCompte(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base("Créer un compte employé", theme, navigateur)
    {
        champNom = FabriqueDeControles.ChampDeSaisie(theme);
        champPrenom = FabriqueDeControles.ChampDeSaisie(theme);
        champTelephone = FabriqueDeControles.ChampDeSaisie(theme);
        listeDesRoles = FabriqueDeControles.ListeDeChoix(NomsDesRoles.TousLesRoles, NomsDesRoles.Caissiere);
        champNumeroDuPermis = FabriqueDeControles.ChampDeSaisie(theme);
        blocDuPermis = FabriqueDeControles.ChampAvecEtiquette("Numéro du permis de conduire", champNumeroDuPermis, theme);
        blocDuPermis.Visibility = Visibility.Collapsed;
        champMotDePasseTemporaire = FabriqueDeControles.ChampDeSaisie(theme);
        champMotDePasseTemporaire.Text = GenerateurDeMotDePasseTemporaire.Generer();
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        listeDesRoles.SelectionChanged += (expediteur, evenement) =>
            blocDuPermis.Visibility = listeDesRoles.SelectedItem as string == NomsDesRoles.Chauffeur ? Visibility.Visible : Visibility.Collapsed;

        var formulaire = new StackPanel();
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Nom", champNom, theme));
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Prénom", champPrenom, theme));
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Téléphone (9 chiffres, sert d'identifiant)", champTelephone, theme));
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Rôle", listeDesRoles, theme));
        formulaire.Children.Add(blocDuPermis);
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Mot de passe temporaire (à donner à l'employé)", champMotDePasseTemporaire, theme));

        boutonCreer = FabriqueDeControles.Bouton("Créer le compte", theme, estPrincipal: true);
        boutonCreer.Click += async (expediteur, evenement) => await CreerLeCompteAsync();
        Button boutonAnnuler = FabriqueDeControles.Bouton("Annuler", theme, estPrincipal: false);
        boutonAnnuler.Margin = new Thickness(12, 0, 0, 0);
        boutonAnnuler.Click += async (expediteur, evenement) => await Navigateur.RevenirALaPagePrecedenteAsync();
        var boutons = new StackPanel { Orientation = Orientation.Horizontal };
        boutons.Children.Add(boutonCreer);
        boutons.Children.Add(boutonAnnuler);

        var contenu = new StackPanel { MaxWidth = 560, HorizontalAlignment = HorizontalAlignment.Left };
        TextBlock explication = FabriqueDeControles.Texte(
            "L'employé se connecte avec son téléphone et ce mot de passe temporaire. L'application l'oblige à choisir son propre mot de passe à la première connexion.",
            14, theme.TexteDiscret);
        explication.Margin = new Thickness(0, 0, 0, 16);
        contenu.Children.Add(explication);
        contenu.Children.Add(FabriqueDeControles.Carte(formulaire, theme, 24));
        contenu.Children.Add(messageDEtat);
        contenu.Children.Add(boutons);
        Content = contenu;
    }

    private async Task CreerLeCompteAsync()
    {
        string role = listeDesRoles.SelectedItem as string ?? "";
        var demande = new DemandeDeCompte(champNom.Text, champPrenom.Text, champTelephone.Text.Replace(" ", ""), role,
            champMotDePasseTemporaire.Text, role == NomsDesRoles.Chauffeur ? champNumeroDuPermis.Text : "");

        boutonCreer.IsEnabled = false;
        string? erreur = await ClientDuPersonnel.CreerUnCompteAsync(demande);
        boutonCreer.IsEnabled = true;
        FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, "", Theme);
        if (erreur is not null)
            return;

        MessageBox.Show(
            $"Compte créé.\n\nIdentifiant : {demande.Telephone}\nMot de passe temporaire : {demande.MotDePasse}\n\nDonnez ces informations à {demande.Prenom} {demande.Nom.ToUpperInvariant()} en main propre.",
            "MboaTrip · Nouveau compte", MessageBoxButton.OK, MessageBoxImage.Information);
        await Navigateur.RevenirALaPagePrecedenteAsync();
    }
}
