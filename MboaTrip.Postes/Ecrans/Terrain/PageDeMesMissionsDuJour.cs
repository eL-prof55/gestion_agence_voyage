using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.Roles;
using MboaTrip.Commun.Terrain;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Ecrans.Billets;
using MboaTrip.Postes.Ecrans.Gps;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;
using MboaTrip.Postes.Session;

namespace MboaTrip.Postes.Ecrans.Terrain;

public class PageDeMesMissionsDuJour : PageDeLEspace
{
    private readonly StackPanel contenu = new();
    private readonly TextBlock messageDEtat;

    public PageDeMesMissionsDuJour(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base(MenuDeLEspace.LibelleMissionDuJour, theme, navigateur)
    {
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        var page = new StackPanel();
        page.Children.Add(messageDEtat);
        page.Children.Add(contenu);
        Content = page;
    }

    public override async Task ChargerAsync()
    {
        contenu.Children.Clear();
        ReponseDuServeur<List<MissionDuJour>> reponse = await ClientDuTerrain.ListerMesMissionsDuJourAsync();
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }
        if (reponse.Resultat!.Count == 0)
        {
            messageDEtat.Foreground = Theme.TexteDiscret;
            messageDEtat.Text = "Aucune mission aujourd'hui. Consultez « Mon planning » pour les prochains jours.";
            return;
        }
        foreach (MissionDuJour mission in reponse.Resultat)
            contenu.Children.Add(CreerLaCarteDeLaMission(mission));
    }

    private Border CreerLaCarteDeLaMission(MissionDuJour mission)
    {
        var carte = new StackPanel();
        carte.Children.Add(FabriqueDeControles.Texte($"{mission.Trajet} · {FormatsDAffichage.Heure(mission.Debut)} → {FormatsDAffichage.Heure(mission.FinPrevue)}",
            22, Theme.Texte, enGras: true));
        TextBlock equipage = FabriqueDeControles.Texte(
            $"Bus {mission.NumeroInterneDuBus} · chauffeur {mission.NomDuChauffeur} · hôtesse {(mission.NomDeLHotesse == "" ? "aucune" : mission.NomDeLHotesse)} · départ {mission.NumeroDuDepart} ({mission.EtatDuDepart})",
            14, Theme.TexteDiscret);
        equipage.TextWrapping = TextWrapping.Wrap;
        equipage.Margin = new Thickness(0, 4, 0, 12);
        carte.Children.Add(equipage);

        var chiffres = new WrapPanel();
        chiffres.Children.Add(CreerUnChiffre("Passagers", mission.NombreDePassagers.ToString()));
        chiffres.Children.Add(CreerUnChiffre("Embarqués", $"{mission.NombreDEmbarques} / {mission.NombreDePassagers}"));
        chiffres.Children.Add(CreerUnChiffre("Repas VIP", mission.NombreDeRepasVip.ToString()));
        chiffres.Children.Add(CreerUnChiffre("Contrôle du bus", mission.ControleDejaFait ? "Fait ✓" : "À faire"));
        carte.Children.Add(chiffres);

        var boutons = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) };
        string role = SessionDuPoste.Role;
        if (!mission.ControleDejaFait && AutorisationsDuTerrain.LeRoleEstDansLaListe(role, AutorisationsDuTerrain.RolesQuiControlentLesBus))
            boutons.Children.Add(CreerUnBouton("Contrôle avant départ", true,
                () => Navigateur.OuvrirLaPageAsync(new PageDuControleAvantDepart(mission, Theme, Navigateur))));
        if (mission.DepartId is int departId && AutorisationsDesBillets.LeRoleEstDansLaListe(role, AutorisationsDesBillets.RolesQuiPeuventConsulter))
            boutons.Children.Add(CreerUnBouton("Liste des passagers", false,
                () => Navigateur.OuvrirLaPageAsync(new PageDeLaListeDesPassagers(departId, $"{mission.Trajet} · {FormatsDAffichage.Heure(mission.Debut)}", Theme, Navigateur))));
        if (AutorisationsDesBillets.LeRoleEstDansLaListe(role, AutorisationsDesBillets.RolesQuiPeuventVerifier))
            boutons.Children.Add(CreerUnBouton("Faire embarquer (scanner les billets)", false,
                () => Navigateur.OuvrirLaPageAsync(new PageDeVerificationDesBillets(Theme, Navigateur))));
        boutons.Children.Add(CreerUnBouton("Voir ma route et les radars", false,
            () => Navigateur.OuvrirLaPageAsync(new PageDeMaRoute(MenuDeLEspace.LibelleMaRoute, Theme, Navigateur, mission.MissionId))));
        boutons.Children.Add(CreerUnBouton("Signaler un problème", false,
            () => Navigateur.OuvrirLaPageAsync(new PageDeSignalement(Theme, Navigateur))));
        carte.Children.Add(boutons);

        Border bordure = FabriqueDeControles.Carte(carte, Theme, 22);
        bordure.Margin = new Thickness(0, 0, 0, 16);
        return bordure;
    }

    private Border CreerUnChiffre(string libelle, string valeur)
    {
        var bloc = new StackPanel();
        bloc.Children.Add(FabriqueDeControles.Texte(libelle, 12, Theme.TexteDiscret));
        TextBlock texteDeLaValeur = FabriqueDeControles.Texte(valeur, 20, Theme.Texte, enGras: true);
        texteDeLaValeur.Margin = new Thickness(0, 4, 0, 0);
        bloc.Children.Add(texteDeLaValeur);
        return new Border { Child = bloc, Width = 170, Margin = new Thickness(0, 0, 12, 6) };
    }

    private Button CreerUnBouton(string libelle, bool estPrincipal, Func<Task> action)
    {
        Button bouton = FabriqueDeControles.Bouton(libelle, Theme, estPrincipal);
        bouton.Margin = new Thickness(0, 0, 10, 8);
        bouton.Click += async (expediteur, evenement) => await action();
        return bouton;
    }
}
