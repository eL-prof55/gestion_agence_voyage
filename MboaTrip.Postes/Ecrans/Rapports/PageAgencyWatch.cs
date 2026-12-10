using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.BusHealth;
using MboaTrip.Commun.Rapports;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Ecrans.Alertes;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;

namespace MboaTrip.Postes.Ecrans.Rapports;

public class PageAgencyWatch : PageDeLEspace
{
    private readonly ContentControl zoneDesRegles = new();
    private readonly StackPanel zoneDuResultat = new() { Margin = new Thickness(0, 10, 0, 10) };
    private readonly TextBlock messageDEtat;

    public PageAgencyWatch(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base(MenuDeLEspace.LibelleAgencyWatch, theme, navigateur)
    {
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        TextBlock explication = FabriqueDeControles.Texte(
            "Agency Watch surveille l'agence toute seule, toutes les 5 minutes, même quand personne n'est connecté. Chaque règle qui se déclenche crée une alerte (une seule fois tant qu'elle n'est pas traitée).",
            14, theme.TexteDiscret);
        explication.TextWrapping = TextWrapping.Wrap;

        var boutons = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) };
        Button boutonLancer = FabriqueDeControles.Bouton("Lancer la surveillance maintenant", theme, estPrincipal: true);
        boutonLancer.Margin = new Thickness(0, 0, 10, 0);
        boutonLancer.Click += async (expediteur, evenement) => await LancerAsync();
        Button boutonAlertes = FabriqueDeControles.Bouton("Voir les alertes", theme, estPrincipal: false);
        boutonAlertes.Click += async (expediteur, evenement) => await Navigateur.OuvrirLaPageAsync(new PageDesAlertes(Theme, Navigateur));
        boutons.Children.Add(boutonLancer);
        boutons.Children.Add(boutonAlertes);

        var contenu = new StackPanel();
        contenu.Children.Add(explication);
        contenu.Children.Add(boutons);
        contenu.Children.Add(messageDEtat);
        contenu.Children.Add(zoneDuResultat);
        TextBlock titreDesRegles = FabriqueDeControles.Texte("Règles surveillées", 16, theme.Texte, enGras: true);
        titreDesRegles.Margin = new Thickness(0, 8, 0, 8);
        contenu.Children.Add(titreDesRegles);
        contenu.Children.Add(zoneDesRegles);
        Content = contenu;
    }

    public override async Task ChargerAsync()
    {
        ReponseDuServeur<List<RegleDeSurveillance>> regles = await ClientDesRapports.ListerLesReglesAgencyWatchAsync();
        if (!regles.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, regles.Erreur, "", Theme);
            return;
        }
        zoneDesRegles.Content = FabriqueDeControles.Tableau(Theme,
            ["Code", "Règle", "Ce qui déclenche l'alerte", "Niveau"],
            [0.9, 1.3, 3, 0.7],
            regles.Resultat!.Select(regle => new LigneDuTableau(
                [regle.Code, regle.Nom, regle.Description, regle.Niveau],
                regle.Niveau == NiveauxDAlerte.Critique ? Theme.Danger : Theme.Attention)));
    }

    private async Task LancerAsync()
    {
        ReponseDuServeur<ResultatDeLaSurveillance> reponse = await ClientDesRapports.LancerAgencyWatchAsync();
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }

        ResultatDeLaSurveillance resultat = reponse.Resultat!;
        FabriqueDeControles.AfficherUnMessage(messageDEtat, null,
            $"{resultat.NombreDeReglesVerifiees} règles vérifiées à {FormatsDAffichage.Heure(resultat.DateEtHeure)} · {resultat.NouvellesAlertes} nouvelle(s) alerte(s).", Theme);
        zoneDuResultat.Children.Clear();
        foreach (string detail in resultat.Details)
            zoneDuResultat.Children.Add(FabriqueDeControles.Texte($"•  {detail}", 14, Theme.Attention));
    }
}
