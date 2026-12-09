using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.Departs;
using MboaTrip.Commun.Roles;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;
using MboaTrip.Postes.Session;

namespace MboaTrip.Postes.Ecrans.Departs;

public class PageDesDeparts : PageDeLEspace
{
    private readonly TextBlock titreDuJour;
    private readonly TextBlock messageDEtat;
    private readonly ContentControl zoneDuTableau = new();
    private readonly WrapPanel zoneDesChiffres = new() { Margin = new Thickness(0, 0, 0, 8) };
    private DateTime jourAffiche = DateTime.Today;

    public PageDesDeparts(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base(MenuDeLEspace.LibelleDeparts, theme, navigateur)
    {
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        titreDuJour = FabriqueDeControles.Texte("", 18, theme.Texte, enGras: true);
        titreDuJour.VerticalAlignment = VerticalAlignment.Center;
        titreDuJour.Margin = new Thickness(16, 0, 16, 0);
        titreDuJour.MinWidth = 260;
        titreDuJour.TextAlignment = TextAlignment.Center;

        var barre = new WrapPanel { Margin = new Thickness(0, 0, 0, 16) };
        barre.Children.Add(PetitBouton("‹  Jour précédent", async () => await ChangerDeJourAsync(-1)));
        barre.Children.Add(titreDuJour);
        barre.Children.Add(PetitBouton("Jour suivant  ›", async () => await ChangerDeJourAsync(1)));
        barre.Children.Add(PetitBouton("Aujourd'hui", async () => { jourAffiche = DateTime.Today; await ChargerAsync(); }));
        if (AutorisationsDesDeparts.LeRoleEstDansLaListe(SessionDuPoste.Role, AutorisationsDesDeparts.RolesQuiPeuventProgrammer))
        {
            Button boutonCreer = FabriqueDeControles.Bouton("+  Programmer un départ", theme, estPrincipal: true);
            boutonCreer.Height = 40;
            boutonCreer.Margin = new Thickness(16, 0, 0, 0);
            boutonCreer.Click += async (expediteur, evenement) => await Navigateur.OuvrirLaPageAsync(new PageDeCreationDUnDepart(jourAffiche, Theme, Navigateur));
            barre.Children.Add(boutonCreer);
        }

        var contenu = new StackPanel();
        contenu.Children.Add(barre);
        contenu.Children.Add(zoneDesChiffres);
        contenu.Children.Add(messageDEtat);
        contenu.Children.Add(zoneDuTableau);
        Content = contenu;
    }

    private Button PetitBouton(string libelle, Func<Task> action)
    {
        Button bouton = FabriqueDeControles.Bouton(libelle, Theme, estPrincipal: false);
        bouton.Height = 40;
        bouton.Margin = new Thickness(0, 0, 8, 0);
        bouton.Click += async (expediteur, evenement) => await action();
        return bouton;
    }

    public override async Task ChargerAsync()
    {
        titreDuJour.Text = jourAffiche == DateTime.Today ? $"Aujourd'hui · {FormatsDAffichage.JourComplet(jourAffiche)}" : FormatsDAffichage.JourComplet(jourAffiche);
        zoneDesChiffres.Children.Clear();
        ReponseDuServeur<List<DepartAffiche>> reponse = await ClientDesDeparts.ListerLesDepartsDuJourAsync(jourAffiche);
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }

        List<DepartAffiche> departs = reponse.Resultat!;
        messageDEtat.Foreground = Theme.TexteDiscret;
        messageDEtat.Text = departs.Count == 0 ? "Aucun départ ce jour-là." : "Cliquez sur un départ pour voir le détail, l'équipage et changer son état.";
        AjouterUnChiffre("Départs", departs.Count.ToString());
        AjouterUnChiffre("Places vendues", departs.Sum(depart => depart.PlacesVendues).ToString());
        AjouterUnChiffre("Places réservées", departs.Sum(depart => depart.PlacesReservees).ToString());
        AjouterUnChiffre("Places libres", departs.Where(depart => depart.Etat != EtatsDuDepart.Annule).Sum(depart => depart.PlacesLibres).ToString());
        zoneDuTableau.Content = AffichageDesDeparts.TableauDesDeparts(Theme, departs,
            depart => _ = Navigateur.OuvrirLaPageAsync(new PageDuDepart(depart.Identifiant, depart.NumeroDuDepart, Theme, Navigateur)));
    }

    private void AjouterUnChiffre(string libelle, string valeur)
    {
        var bloc = new StackPanel();
        bloc.Children.Add(FabriqueDeControles.Texte(libelle, 12, Theme.TexteDiscret));
        bloc.Children.Add(FabriqueDeControles.Texte(valeur, 22, Theme.Texte, enGras: true));
        Border carte = FabriqueDeControles.Carte(bloc, Theme, 14);
        carte.Width = 170;
        carte.Margin = new Thickness(0, 0, 12, 8);
        zoneDesChiffres.Children.Add(carte);
    }

    private async Task ChangerDeJourAsync(int nombreDeJours)
    {
        jourAffiche = jourAffiche.AddDays(nombreDeJours);
        await ChargerAsync();
    }
}
