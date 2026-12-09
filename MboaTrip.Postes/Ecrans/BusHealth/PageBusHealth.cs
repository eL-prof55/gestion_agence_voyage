using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.BusHealth;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Ecrans.Flotte;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;

namespace MboaTrip.Postes.Ecrans.BusHealth;

public class PageBusHealth : PageDeLEspace
{
    private const string FiltreToutes = "Toutes";

    private readonly TextBlock messageDEtat;
    private readonly StackPanel barreDesFiltres = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 16) };
    private readonly StackPanel listeDesAlertes = new();
    private List<AlerteBusHealth> toutesLesAlertes = [];
    private string filtreActif = FiltreToutes;

    public PageBusHealth(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base(MenuDeLEspace.LibelleBusHealth, theme, navigateur)
    {
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);

        var contenu = new StackPanel();
        TextBlock explication = FabriqueDeControles.Texte(
            "Bus Health surveille chaque bus : assurance et visite technique (manquantes, expirées ou à moins de 30 jours), entretiens en retard ou proches, bus immobilisés et dépenses anormales. Un bus sans assurance ou visite technique valable ne peut pas être affecté.",
            14, Theme.TexteDiscret);
        explication.MaxWidth = 900;
        explication.HorizontalAlignment = HorizontalAlignment.Left;
        explication.Margin = new Thickness(0, 0, 0, 16);
        contenu.Children.Add(explication);
        contenu.Children.Add(barreDesFiltres);
        contenu.Children.Add(messageDEtat);
        contenu.Children.Add(listeDesAlertes);
        Content = contenu;
    }

    public override async Task ChargerAsync()
    {
        messageDEtat.Foreground = Theme.TexteDiscret;
        messageDEtat.Text = "Analyse de la flotte…";
        ReponseDuServeur<List<AlerteBusHealth>> reponse = await ClientDeLaFlotte.LireLesAlertesBusHealthAsync();
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }

        toutesLesAlertes = reponse.Resultat!;
        int nombreDeBusConcernes = toutesLesAlertes.Select(alerte => alerte.IdentifiantDuBus).Distinct().Count();
        messageDEtat.Text = toutesLesAlertes.Count == 0
            ? "Toute la flotte est en bonne santé."
            : $"{toutesLesAlertes.Count} alerte(s) sur {nombreDeBusConcernes} bus. Cliquez sur une alerte pour ouvrir le dossier du bus.";
        AfficherLesAlertes();
    }

    private void AfficherLesAlertes()
    {
        barreDesFiltres.Children.Clear();
        AjouterUnFiltre(FiltreToutes, toutesLesAlertes.Count);
        AjouterUnFiltre(NiveauxDAlerte.Critique, toutesLesAlertes.Count(alerte => alerte.Niveau == NiveauxDAlerte.Critique));
        AjouterUnFiltre(NiveauxDAlerte.Attention, toutesLesAlertes.Count(alerte => alerte.Niveau == NiveauxDAlerte.Attention));

        listeDesAlertes.Children.Clear();
        foreach (AlerteBusHealth alerte in toutesLesAlertes.Where(alerte => filtreActif == FiltreToutes || alerte.Niveau == filtreActif))
            listeDesAlertes.Children.Add(PageDuDossierDuBus.CarteDUneAlerte(alerte, Theme,
                () => _ = Navigateur.OuvrirLaPageAsync(new PageDuDossierDuBus(alerte.IdentifiantDuBus, alerte.NumeroInterne, Theme, Navigateur))));
    }

    private void AjouterUnFiltre(string filtre, int nombre)
    {
        Button bouton = FabriqueDeControles.Bouton($"{filtre} ({nombre})", Theme, estPrincipal: filtre == filtreActif);
        bouton.Height = 40;
        bouton.Margin = new Thickness(0, 0, 8, 0);
        bouton.Click += (expediteur, evenement) =>
        {
            filtreActif = filtre;
            AfficherLesAlertes();
        };
        barreDesFiltres.Children.Add(bouton);
    }
}
