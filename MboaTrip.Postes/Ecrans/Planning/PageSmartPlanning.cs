using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.Planning;
using MboaTrip.Commun.Roles;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;
using MboaTrip.Postes.Session;

namespace MboaTrip.Postes.Ecrans.Planning;

public class PageSmartPlanning : PageDeLEspace
{
    private readonly TextBlock messageDEtat;
    private readonly TextBlock titreDeLaSemaine;
    private readonly StackPanel zoneDesConflits = new();
    private readonly StackPanel zoneDesJours = new();
    private DateTime lundiAffiche = DebutDeLaSemaine(DateTime.Today);

    public PageSmartPlanning(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base(MenuDeLEspace.LibelleSmartPlanning, theme, navigateur)
    {
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        titreDeLaSemaine = FabriqueDeControles.Texte("", 18, theme.Texte, enGras: true);
        titreDeLaSemaine.VerticalAlignment = VerticalAlignment.Center;
        titreDeLaSemaine.Margin = new Thickness(16, 0, 16, 0);

        var barre = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 16) };
        Button boutonSemainePrecedente = FabriqueDeControles.Bouton("‹  Semaine précédente", theme, estPrincipal: false);
        boutonSemainePrecedente.Height = 40;
        boutonSemainePrecedente.Click += async (expediteur, evenement) => await ChangerDeSemaineAsync(-7);
        Button boutonSemaineSuivante = FabriqueDeControles.Bouton("Semaine suivante  ›", theme, estPrincipal: false);
        boutonSemaineSuivante.Height = 40;
        boutonSemaineSuivante.Click += async (expediteur, evenement) => await ChangerDeSemaineAsync(7);
        barre.Children.Add(boutonSemainePrecedente);
        barre.Children.Add(titreDeLaSemaine);
        barre.Children.Add(boutonSemaineSuivante);

        if (AutorisationsDuPersonnel.LeRoleEstDansLaListe(SessionDuPoste.Role, AutorisationsDuPersonnel.RolesQuiPeuventProgrammerDesMissions))
        {
            Button boutonProgrammer = FabriqueDeControles.Bouton("+  Programmer une mission", theme, estPrincipal: true);
            boutonProgrammer.Height = 40;
            boutonProgrammer.Margin = new Thickness(24, 0, 0, 0);
            boutonProgrammer.Click += async (expediteur, evenement) => await Navigateur.OuvrirLaPageAsync(new PageDeProgrammationDUneMission(Theme, Navigateur));
            barre.Children.Add(boutonProgrammer);
        }

        var contenu = new StackPanel();
        contenu.Children.Add(barre);
        contenu.Children.Add(zoneDesConflits);
        contenu.Children.Add(messageDEtat);
        contenu.Children.Add(zoneDesJours);
        Content = contenu;
    }

    public static DateTime DebutDeLaSemaine(DateTime date) => date.Date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

    public override async Task ChargerAsync()
    {
        titreDeLaSemaine.Text = $"Semaine du {FormatsDAffichage.Date(lundiAffiche)} au {FormatsDAffichage.Date(lundiAffiche.AddDays(6))}";
        await AfficherLesConflitsAsync();

        ReponseDuServeur<List<MissionAffichee>> reponse = await ClientDuPlanning.LireLePlanningDeLaSemaineAsync(lundiAffiche);
        zoneDesJours.Children.Clear();
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }

        List<MissionAffichee> missions = reponse.Resultat!;
        messageDEtat.Foreground = Theme.TexteDiscret;
        messageDEtat.Text = missions.Count == 0 ? "Aucune mission cette semaine." : $"{missions.Count} mission(s) cette semaine. Cliquez sur une mission pour l'ouvrir.";

        for (int numeroDuJour = 0; numeroDuJour < 7; numeroDuJour++)
        {
            DateTime jour = lundiAffiche.AddDays(numeroDuJour);
            List<MissionAffichee> missionsDuJour = missions.Where(mission => mission.Debut.Date == jour).ToList();
            if (missionsDuJour.Count == 0)
                continue;

            TextBlock titreDuJour = FabriqueDeControles.Texte(FormatsDAffichage.JourComplet(jour), 16, jour == DateTime.Today ? Theme.Accent : Theme.Texte, enGras: true);
            titreDuJour.Margin = new Thickness(0, 14, 0, 8);
            zoneDesJours.Children.Add(titreDuJour);
            zoneDesJours.Children.Add(TableauDesMissions.Creer(Theme, missionsDuJour, OuvrirLaMission));
        }
    }

    private async Task AfficherLesConflitsAsync()
    {
        zoneDesConflits.Children.Clear();
        ReponseDuServeur<List<ConflitDePlanning>> reponse = await ClientDuPlanning.DetecterLesConflitsAsync();
        if (!reponse.EstReussie || reponse.Resultat!.Count == 0)
            return;

        var liste = new StackPanel();
        liste.Children.Add(FabriqueDeControles.Texte($"Smart Planning a détecté {reponse.Resultat.Count} conflit(s)", 16, Theme.Danger, enGras: true));
        foreach (ConflitDePlanning conflit in reponse.Resultat)
        {
            TextBlock ligne = FabriqueDeControles.Texte(
                $"• {FormatsDAffichage.DateEtHeure(conflit.Mission.Debut)} · {conflit.Mission.Trajet} : {conflit.Message}", 14, Theme.Texte);
            ligne.Margin = new Thickness(0, 6, 0, 0);
            ligne.Cursor = System.Windows.Input.Cursors.Hand;
            ligne.MouseLeftButtonUp += (expediteur, evenement) => OuvrirLaMission(conflit.Mission);
            liste.Children.Add(ligne);
        }

        Border carte = FabriqueDeControles.Carte(liste, Theme);
        carte.BorderBrush = Theme.Danger;
        carte.Margin = new Thickness(0, 0, 0, 12);
        zoneDesConflits.Children.Add(carte);
    }

    private async Task ChangerDeSemaineAsync(int nombreDeJours)
    {
        lundiAffiche = lundiAffiche.AddDays(nombreDeJours);
        await ChargerAsync();
    }

    private void OuvrirLaMission(MissionAffichee mission)
        => _ = Navigateur.OuvrirLaPageAsync(new PageDeLaMission(mission.Identifiant, Theme, Navigateur));
}
