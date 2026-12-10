using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.Securite;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;

namespace MboaTrip.Postes.Ecrans.Securite;

public class PageDeLaSecuriteDeLAgence : PageDeLEspace
{
    private readonly TextBlock texteDesSauvegardes;
    private readonly ContentControl zoneDesSauvegardes = new();
    private readonly ContentControl zoneDesComptes = new();
    private readonly ContentControl zoneDesTentatives = new();
    private readonly TextBlock messageDEtat;
    private readonly Button boutonSauvegarder;

    public PageDeLaSecuriteDeLAgence(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base(MenuDeLEspace.LibelleSecuriteDeLAgence, theme, navigateur)
    {
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        texteDesSauvegardes = FabriqueDeControles.Texte("", 14, theme.TexteDiscret);
        texteDesSauvegardes.TextWrapping = TextWrapping.Wrap;
        boutonSauvegarder = FabriqueDeControles.Bouton("Sauvegarder maintenant", theme, estPrincipal: true);
        boutonSauvegarder.HorizontalAlignment = HorizontalAlignment.Left;
        boutonSauvegarder.Margin = new Thickness(0, 8, 0, 10);
        boutonSauvegarder.Click += async (expediteur, evenement) => await SauvegarderAsync();

        var contenu = new StackPanel();
        contenu.Children.Add(messageDEtat);
        contenu.Children.Add(CreerUnTitre("Sauvegardes chiffrées de la base (cliquez sur une sauvegarde pour la préparer à la restauration)"));
        contenu.Children.Add(texteDesSauvegardes);
        contenu.Children.Add(boutonSauvegarder);
        contenu.Children.Add(zoneDesSauvegardes);
        contenu.Children.Add(CreerUnTitre("Comptes actifs (cliquez pour réinitialiser le code à 6 chiffres d'un téléphone perdu)"));
        contenu.Children.Add(zoneDesComptes);
        contenu.Children.Add(CreerUnTitre("Connexions échouées des 7 derniers jours"));
        contenu.Children.Add(zoneDesTentatives);
        Content = contenu;
    }

    public override async Task ChargerAsync()
    {
        ReponseDuServeur<TableauDeLaSecurite> reponse = await ClientDeLaSecurite.LireLeTableauAsync();
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }

        TableauDeLaSecurite tableau = reponse.Resultat!;
        texteDesSauvegardes.Text = $"Sauvegarde automatique chaque jour à {tableau.HeureDeLaSauvegarde}, gardée {tableau.JoursDeConservation} jours, dans {tableau.DossierDesSauvegardes} (sur le PC serveur). "
            + "Copiez régulièrement ce dossier sur une clé USB ou un disque externe rangé hors de l'agence, avec une copie de appsettings.json : sans la clé qu'il contient, les sauvegardes ne peuvent pas être ouvertes.";

        zoneDesSauvegardes.Content = FabriqueDeControles.Tableau(Theme,
            ["Date", "Fichier", "Taille", "Déclenchée par", "Résultat"],
            [1, 2, 0.7, 1.4, 2],
            tableau.Sauvegardes.Select(sauvegarde => new LigneDuTableau(
                [FormatsDAffichage.DateEtHeure(sauvegarde.DateEtHeure), sauvegarde.NomDuFichier, $"{sauvegarde.TailleEnOctets / 1024.0 / 1024.0:0.0} Mo",
                 sauvegarde.Declencheur, sauvegarde.EstReussie ? "Réussie" : $"Échec : {sauvegarde.Erreur}"],
                sauvegarde.EstReussie ? Theme.Succes : Theme.Danger,
                sauvegarde.EstReussie ? (Action)(async () => await PreparerLaRestaurationAsync(sauvegarde)) : null)));

        zoneDesComptes.Content = FabriqueDeControles.Tableau(Theme,
            ["Employé", "Rôle", "Code à 6 chiffres", "Dernière connexion", "État"],
            [1.6, 1, 1, 1.2, 0.8],
            tableau.Comptes.Select(compte => new LigneDuTableau(
                [compte.NomComplet, compte.Role, compte.DoubleAuthentificationActivee ? "Activé ✓" : "Non",
                 compte.DerniereConnexion is DateTime derniere ? FormatsDAffichage.DateEtHeure(derniere) : "jamais", compte.EstBloque ? "Bloqué" : "OK"],
                compte.EstBloque ? Theme.Danger : compte.DoubleAuthentificationActivee ? Theme.Succes : Theme.Attention,
                compte.DoubleAuthentificationActivee ? (Action)(async () => await ReinitialiserAsync(compte)) : null)));

        zoneDesTentatives.Content = FabriqueDeControles.Tableau(Theme,
            ["Date", "Identifiant tapé", "Poste", "Adresse IP"],
            [1, 1.2, 1.2, 1],
            tableau.TentativesEchouees.Select(tentative => new LigneDuTableau(
                [FormatsDAffichage.DateEtHeure(tentative.DateEtHeure), tentative.IdentifiantSaisi, tentative.NomDuPoste, tentative.AdresseIp],
                Theme.Attention)));
    }

    private async Task SauvegarderAsync()
    {
        boutonSauvegarder.IsEnabled = false;
        messageDEtat.Foreground = Theme.TexteDiscret;
        messageDEtat.Text = "Sauvegarde en cours…";
        string? erreur = await ClientDeLaSecurite.SauvegarderMaintenantAsync();
        boutonSauvegarder.IsEnabled = true;
        await ChargerAsync();
        FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, "Sauvegarde chiffrée réussie.", Theme);
    }

    private async Task PreparerLaRestaurationAsync(SauvegardeAffichee sauvegarde)
    {
        if (MessageBox.Show(
                $"Déchiffrer la sauvegarde du {FormatsDAffichage.DateEtHeure(sauvegarde.DateEtHeure)} sur le PC serveur pour pouvoir la restaurer ?\n\n"
                + "Rien n'est remplacé automatiquement : vous suivrez ensuite le fichier LISEZ-MOI.txt.",
                "Restauration", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;
        string? erreur = await ClientDeLaSecurite.PreparerLaRestaurationAsync(sauvegarde.Identifiant);
        FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur,
            "Sauvegarde déchiffrée dans le dossier « Restauration » des sauvegardes, sur le PC serveur. Suivez son LISEZ-MOI.txt puis supprimez ce dossier.", Theme);
    }

    private async Task ReinitialiserAsync(CompteEtSaSecurite compte)
    {
        if (MessageBox.Show($"{compte.NomComplet} a perdu ou changé de téléphone ?\nSon code à 6 chiffres sera supprimé : il devra le réactiver.",
                "Réinitialiser", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;
        string? erreur = await ClientDeLaSecurite.ReinitialiserLaDoubleAuthentificationAsync(compte.IdentifiantDeLEmploye);
        if (erreur is null)
            await ChargerAsync();
        FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, "Code réinitialisé.", Theme);
    }

    private TextBlock CreerUnTitre(string titre)
    {
        TextBlock texte = FabriqueDeControles.Texte(titre, 16, Theme.Texte, enGras: true);
        texte.Margin = new Thickness(0, 18, 0, 8);
        return texte;
    }
}
