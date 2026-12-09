using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.Planning;
using MboaTrip.Commun.Roles;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Ecrans.Flotte;
using MboaTrip.Postes.Ecrans.Personnel;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;
using MboaTrip.Postes.Session;

namespace MboaTrip.Postes.Ecrans.Planning;

public class PageDeLaMission : PageDeLEspace
{
    private readonly int identifiantDeLaMission;
    private readonly StackPanel contenu = new();
    private readonly TextBlock messageDEtat;

    public PageDeLaMission(int identifiantDeLaMission, ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base($"Mission n° {identifiantDeLaMission}", theme, navigateur)
    {
        this.identifiantDeLaMission = identifiantDeLaMission;
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        Content = contenu;
    }

    public override async Task ChargerAsync()
    {
        contenu.Children.Clear();
        ReponseDuServeur<MissionAffichee> reponse = await ClientDuPlanning.LireUneMissionAsync(identifiantDeLaMission);
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            contenu.Children.Add(messageDEtat);
            return;
        }

        MissionAffichee mission = reponse.Resultat!;
        contenu.Children.Add(CreerLeResume(mission));
        contenu.Children.Add(messageDEtat);

        bool peutGerer = AutorisationsDuPersonnel.LeRoleEstDansLaListe(SessionDuPoste.Role, AutorisationsDuPersonnel.RolesQuiPeuventProgrammerDesMissions);
        if (!peutGerer || mission.Statut != StatutsDeMission.Programmee)
            return;

        bool peutEvaluer = AutorisationsDuPersonnel.LeRoleEstDansLaListe(SessionDuPoste.Role, AutorisationsDuPersonnel.RolesQuiEvaluentLesMissions);
        if (peutEvaluer && mission.Debut <= DateTime.Now)
            contenu.Children.Add(CreerLaCarteDeFin(mission));
        contenu.Children.Add(CreerLaCarteDAnnulation(mission));
    }

    private Border CreerLeResume(MissionAffichee mission)
    {
        var bloc = new StackPanel();
        bloc.Children.Add(FabriqueDeControles.Texte(mission.Trajet, 26, Theme.Texte, enGras: true));
        TextBlock horaires = FabriqueDeControles.Texte(
            $"Départ {FormatsDAffichage.DateEtHeure(mission.Debut)} · retour prévu {FormatsDAffichage.DateEtHeure(mission.FinPrevue)}", 15, Theme.TexteDiscret);
        horaires.Margin = new Thickness(0, 4, 0, 12);
        bloc.Children.Add(horaires);

        Border badge = FabriqueDeControles.Badge(mission.Note is int note ? $"{mission.Statut} · {note}/5" : mission.Statut,
            TableauDesMissions.CouleurDuStatut(Theme, mission.Statut), Theme.Fond);
        badge.Margin = new Thickness(0, 0, 0, 12);
        bloc.Children.Add(badge);

        bool estAdministrateur = SessionDuPoste.Role == NomsDesRoles.Administrateur;
        bloc.Children.Add(LigneCliquable($"Bus : {mission.NumeroInterneDuBus} ({mission.TypeDeBus})",
            () => Navigateur.OuvrirLaPageAsync(new PageDuDossierDuBus(mission.BusId, mission.NumeroInterneDuBus, Theme, Navigateur))));
        bloc.Children.Add(LigneCliquable($"Chauffeur : {mission.NomDuChauffeur}",
            estAdministrateur ? () => Navigateur.OuvrirLaPageAsync(new PageDeLaFicheDEmploye(mission.ChauffeurId, mission.NomDuChauffeur, Theme, Navigateur)) : null));
        bloc.Children.Add(LigneCliquable($"Hôtesse : {(string.IsNullOrEmpty(mission.NomDeLHotesse) ? "aucune" : mission.NomDeLHotesse)}",
            estAdministrateur && mission.HotesseId is int hotesseId
                ? () => Navigateur.OuvrirLaPageAsync(new PageDeLaFicheDEmploye(hotesseId, mission.NomDeLHotesse, Theme, Navigateur))
                : null));
        if (!string.IsNullOrWhiteSpace(mission.Commentaire))
        {
            TextBlock commentaire = FabriqueDeControles.Texte(mission.Commentaire, 14, Theme.TexteDiscret);
            commentaire.Margin = new Thickness(0, 10, 0, 0);
            bloc.Children.Add(commentaire);
        }
        return FabriqueDeControles.Carte(bloc, Theme, 24);
    }

    private TextBlock LigneCliquable(string texte, Func<Task>? quandOnClique)
    {
        TextBlock ligne = FabriqueDeControles.Texte(quandOnClique is null ? texte : $"{texte}  ›", 15, quandOnClique is null ? Theme.Texte : Theme.Accent);
        ligne.Margin = new Thickness(0, 0, 0, 6);
        if (quandOnClique is not null)
        {
            ligne.Cursor = System.Windows.Input.Cursors.Hand;
            ligne.MouseLeftButtonUp += async (expediteur, evenement) => await quandOnClique();
        }
        return ligne;
    }

    private Border CreerLaCarteDeFin(MissionAffichee mission)
    {
        ComboBox listeDesNotes = FabriqueDeControles.ListeDeChoix(["5", "4", "3", "2", "1"], "5");
        TextBox champCommentaire = FabriqueDeControles.ChampDeSaisie(Theme);
        Button boutonTerminer = FabriqueDeControles.Bouton("Terminer la mission", Theme, estPrincipal: true);
        boutonTerminer.HorizontalAlignment = HorizontalAlignment.Left;
        boutonTerminer.Click += async (expediteur, evenement) =>
        {
            int note = int.Parse(listeDesNotes.SelectedItem as string ?? "5");
            string? erreur = await ClientDuPlanning.TerminerUneMissionAsync(mission.Identifiant, new DemandeDeFinDeMission(note, champCommentaire.Text));
            await ApresUneActionAsync(erreur, "Mission terminée et évaluée.");
        };

        var bloc = new StackPanel();
        bloc.Children.Add(FabriqueDeControles.Texte("Évaluer et terminer la mission", 16, Theme.Texte, enGras: true));
        TextBlock aide = FabriqueDeControles.Texte("La note (1 à 5) apparaît dans la fiche du chauffeur et de l'hôtesse.", 13, Theme.TexteDiscret);
        aide.Margin = new Thickness(0, 4, 0, 12);
        bloc.Children.Add(aide);
        bloc.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Note de la mission", listeDesNotes, Theme));
        bloc.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Commentaire (ponctualité, propreté, clients…)", champCommentaire, Theme));
        bloc.Children.Add(boutonTerminer);
        Border carte = FabriqueDeControles.Carte(bloc, Theme);
        carte.Margin = new Thickness(0, 12, 0, 0);
        carte.MaxWidth = 640;
        carte.HorizontalAlignment = HorizontalAlignment.Left;
        return carte;
    }

    private Border CreerLaCarteDAnnulation(MissionAffichee mission)
    {
        TextBox champMotif = FabriqueDeControles.ChampDeSaisie(Theme);
        Button boutonAnnuler = FabriqueDeControles.Bouton("Annuler la mission", Theme, estPrincipal: false);
        boutonAnnuler.HorizontalAlignment = HorizontalAlignment.Left;
        boutonAnnuler.Foreground = Theme.Danger;
        boutonAnnuler.BorderBrush = Theme.Danger;
        boutonAnnuler.Click += async (expediteur, evenement) =>
        {
            MessageBoxResult confirmation = MessageBox.Show($"Annuler la mission {mission.Trajet} du {FormatsDAffichage.DateEtHeure(mission.Debut)} ?",
                "MboaTrip · Annulation", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (confirmation != MessageBoxResult.Yes)
                return;
            string? erreur = await ClientDuPlanning.AnnulerUneMissionAsync(mission.Identifiant, new DemandeDAnnulation(champMotif.Text));
            await ApresUneActionAsync(erreur, "Mission annulée.");
        };

        var bloc = new StackPanel();
        bloc.Children.Add(FabriqueDeControles.Texte("Annuler la mission", 16, Theme.Texte, enGras: true));
        TextBlock espace = FabriqueDeControles.Texte("", 6, Theme.Texte);
        bloc.Children.Add(espace);
        bloc.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Motif de l'annulation (obligatoire)", champMotif, Theme));
        bloc.Children.Add(boutonAnnuler);
        Border carte = FabriqueDeControles.Carte(bloc, Theme);
        carte.Margin = new Thickness(0, 12, 0, 0);
        carte.MaxWidth = 640;
        carte.HorizontalAlignment = HorizontalAlignment.Left;
        return carte;
    }

    private async Task ApresUneActionAsync(string? erreur, string messageDeReussite)
    {
        if (erreur is null)
            await ChargerAsync();
        FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, messageDeReussite, Theme);
    }
}
