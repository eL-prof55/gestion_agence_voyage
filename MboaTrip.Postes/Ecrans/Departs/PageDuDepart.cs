using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.Billets;
using MboaTrip.Commun.Departs;
using MboaTrip.Commun.Roles;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Ecrans.Billets;
using MboaTrip.Postes.Ecrans.Flotte;
using MboaTrip.Postes.Ecrans.Planning;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;
using MboaTrip.Postes.Session;

namespace MboaTrip.Postes.Ecrans.Departs;

public class PageDuDepart : PageDeLEspace
{
    private readonly int identifiantDuDepart;
    private readonly StackPanel contenu = new();
    private readonly TextBlock messageDEtat;

    public PageDuDepart(int identifiantDuDepart, string numeroDuDepart, ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base($"Départ {numeroDuDepart}", theme, navigateur)
    {
        this.identifiantDuDepart = identifiantDuDepart;
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        Content = contenu;
    }

    public override async Task ChargerAsync()
    {
        contenu.Children.Clear();
        ReponseDuServeur<DetailDuDepart> reponse = await ClientDesDeparts.LireLeDetailDuDepartAsync(identifiantDuDepart);
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            contenu.Children.Add(messageDEtat);
            return;
        }

        DetailDuDepart detail = reponse.Resultat!;
        contenu.Children.Add(CreerLeResume(detail));
        contenu.Children.Add(messageDEtat);
        contenu.Children.Add(CreerLesActions(detail.Depart));
        contenu.Children.Add(CreerLesSections(detail));
        await AjouterLaListeDesPassagersAsync(detail.Depart);
    }

    private async Task AjouterLaListeDesPassagersAsync(DepartAffiche depart)
    {
        if (!AutorisationsDesBillets.LeRoleEstDansLaListe(SessionDuPoste.Role, AutorisationsDesBillets.RolesQuiPeuventConsulter))
            return;

        var entete = new DockPanel { Margin = new Thickness(0, 18, 0, 8) };
        bool laVenteEstOuverte = (depart.Etat is EtatsDuDepart.Programme or EtatsDuDepart.Embarquement) && depart.HeureDeDepart > DateTime.Now;
        if (laVenteEstOuverte && AutorisationsDesBillets.LeRoleEstDansLaListe(SessionDuPoste.Role, AutorisationsDesBillets.RolesQuiPeuventPreReserver))
        {
            Button boutonVendre = FabriqueDeControles.Bouton("Vendre un billet pour ce départ", Theme, estPrincipal: true);
            boutonVendre.Height = 40;
            boutonVendre.Click += async (expediteur, evenement) => await Navigateur.OuvrirLaPageAsync(new PageDuGuichet(Theme, Navigateur, depart.Identifiant));
            DockPanel.SetDock(boutonVendre, Dock.Right);
            entete.Children.Add(boutonVendre);
        }
        entete.Children.Add(FabriqueDeControles.Texte("Passagers (liste d'embarquement)", 16, Theme.Texte, enGras: true));
        contenu.Children.Add(entete);

        ReponseDuServeur<List<BilletAffiche>> reponse = await ClientDesBillets.ListerLesBilletsDuDepartAsync(depart.Identifiant);
        if (!reponse.EstReussie)
        {
            contenu.Children.Add(FabriqueDeControles.Texte(reponse.Erreur ?? "", 14, Theme.Danger));
            return;
        }
        List<BilletAffiche> billetsActifs = reponse.Resultat!.Where(billet => billet.Statut is not (StatutsDuBillet.Annule or StatutsDuBillet.Rembourse)).ToList();
        contenu.Children.Add(FabriqueDeControles.Tableau(
            Theme,
            ["Siège", "Passager", "Téléphone", "Classe · repas", "N° du billet", "Paiement", "Statut"],
            [0.5, 1.6, 1, 1.5, 1.3, 1.2, 0.9],
            billetsActifs.Select(billet => new LigneDuTableau(
                [
                    billet.NumeroDeSiege.ToString(),
                    billet.NomDuClient,
                    billet.TelephoneDuClient,
                    billet.RepasVip.Length > 0 ? $"{billet.Classe} · {billet.RepasVip}" : billet.Classe,
                    billet.Numero,
                    billet.ResteAPayer > 0 ? $"Reste {FormatsDAffichage.Montant(billet.ResteAPayer)}" : billet.StatutDePaiement,
                    billet.Statut
                ],
                AffichageDesBillets.CouleurDuStatut(Theme, billet.Statut),
                () => _ = Navigateur.OuvrirLaPageAsync(new PageDuBillet(billet.Identifiant, Theme, Navigateur))))));
    }

    private Border CreerLeResume(DetailDuDepart detail)
    {
        DepartAffiche depart = detail.Depart;
        var bloc = new StackPanel();
        bloc.Children.Add(FabriqueDeControles.Texte(depart.Trajet, 28, Theme.Texte, enGras: true));
        TextBlock horaires = FabriqueDeControles.Texte(
            $"Départ {FormatsDAffichage.DateEtHeure(depart.HeureDeDepart)} · arrivée prévue {FormatsDAffichage.Heure(depart.HeureDArriveePrevue)} · durée {detail.DureeEstimeeEnMinutes / 60} h {detail.DureeEstimeeEnMinutes % 60:00}",
            15, Theme.TexteDiscret);
        horaires.Margin = new Thickness(0, 4, 0, 12);
        bloc.Children.Add(horaires);

        var badges = new WrapPanel();
        Border badgeDeLEtat = FabriqueDeControles.Badge(depart.Etat, AffichageDesDeparts.CouleurDeLEtat(Theme, depart.Etat), Theme.Fond);
        badgeDeLEtat.Margin = new Thickness(0, 0, 8, 0);
        badges.Children.Add(badgeDeLEtat);
        string texteDuGuichet = depart.LesReservationsSontOuvertes
            ? $"Guichet ouvert jusqu'à {FormatsDAffichage.Heure(depart.FermetureDesReservations)}"
            : "Guichet fermé pour ce départ";
        badges.Children.Add(FabriqueDeControles.Badge(texteDuGuichet, depart.LesReservationsSontOuvertes ? Theme.Succes : Theme.FondDuMenu,
            depart.LesReservationsSontOuvertes ? Theme.Fond : Theme.Texte));
        bloc.Children.Add(badges);

        if (!string.IsNullOrWhiteSpace(detail.MotifDAnnulation))
        {
            TextBlock motif = FabriqueDeControles.Texte($"Motif de l'annulation : {detail.MotifDAnnulation}", 14, Theme.Danger);
            motif.Margin = new Thickness(0, 10, 0, 0);
            bloc.Children.Add(motif);
        }
        return FabriqueDeControles.Carte(bloc, Theme, 24);
    }

    private UIElement CreerLesActions(DepartAffiche depart)
    {
        var actions = new StackPanel { Margin = new Thickness(0, 4, 0, 8) };
        if (!AutorisationsDesDeparts.LeRoleEstDansLaListe(SessionDuPoste.Role, AutorisationsDesDeparts.RolesQuiPeuventChangerLEtat))
            return actions;

        IReadOnlyList<string> etatsSuivants = EtatsDuDepart.EtatsSuivants(depart.Etat);
        if (etatsSuivants.Count == 0)
            return actions;

        TextBox champDuCommentaire = FabriqueDeControles.ChampDeSaisie(Theme);
        actions.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Commentaire (obligatoire pour une annulation)", champDuCommentaire, Theme));
        var boutons = new WrapPanel();
        foreach (string etatSuivant in etatsSuivants)
        {
            bool estUneAnnulation = etatSuivant == EtatsDuDepart.Annule;
            if (estUneAnnulation && !AutorisationsDesDeparts.LeRoleEstDansLaListe(SessionDuPoste.Role, AutorisationsDesDeparts.RolesQuiPeuventAnnuler))
                continue;

            Button bouton = FabriqueDeControles.Bouton(LibelleDuPassageA(etatSuivant), Theme, estPrincipal: !estUneAnnulation);
            bouton.Margin = new Thickness(0, 0, 10, 0);
            if (estUneAnnulation)
            {
                bouton.Foreground = Theme.Danger;
                bouton.BorderBrush = Theme.Danger;
            }
            bouton.Click += async (expediteur, evenement) =>
            {
                if (estUneAnnulation && MessageBox.Show($"Annuler le départ {depart.NumeroDuDepart} ? La mission de l'équipage sera aussi annulée.",
                        "MboaTrip · Annulation du départ", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                    return;
                string? erreur = await ClientDesDeparts.ChangerLEtatDuDepartAsync(depart.Identifiant, new DemandeDeChangementDEtat(etatSuivant, champDuCommentaire.Text));
                if (erreur is null)
                    await ChargerAsync();
                FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, $"Le départ est maintenant « {etatSuivant} ».", Theme);
            };
            boutons.Children.Add(bouton);
        }
        actions.Children.Add(boutons);

        Border carte = FabriqueDeControles.Carte(actions, Theme);
        carte.Margin = new Thickness(0, 8, 0, 0);
        return carte;
    }

    private static string LibelleDuPassageA(string etat) => etat switch
    {
        EtatsDuDepart.Embarquement => "Ouvrir l'embarquement",
        EtatsDuDepart.EnRoute => "Le bus est parti (en route)",
        EtatsDuDepart.Arrive => "Le bus est arrivé",
        EtatsDuDepart.Annule => "Annuler le départ",
        _ => etat
    };

    private UIElement CreerLesSections(DetailDuDepart detail)
    {
        DepartAffiche depart = detail.Depart;
        var grille = new Grid { Margin = new Thickness(0, 12, 0, 0) };
        grille.ColumnDefinitions.Add(new ColumnDefinition());
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
        grille.ColumnDefinitions.Add(new ColumnDefinition());

        var equipage = new StackPanel();
        equipage.Children.Add(FabriqueDeControles.Texte("Bus et équipage", 16, Theme.Texte, enGras: true));
        equipage.Children.Add(LigneCliquable($"Bus {depart.NumeroInterneDuBus} · {depart.TypeDeBus} · {depart.PlacesTotales} places",
            () => Navigateur.OuvrirLaPageAsync(new PageDuDossierDuBus(depart.BusId, depart.NumeroInterneDuBus, Theme, Navigateur)),
            AutorisationsDeLaFlotte.LeRoleEstDansLaListe(SessionDuPoste.Role, AutorisationsDeLaFlotte.RolesQuiPeuventConsulter)));
        equipage.Children.Add(LigneCliquable($"Chauffeur : {depart.NomDuChauffeur}", null, false));
        equipage.Children.Add(LigneCliquable($"Hôtesse : {(string.IsNullOrEmpty(depart.NomDeLHotesse) ? "aucune" : depart.NomDeLHotesse)}", null, false));
        equipage.Children.Add(LigneCliquable($"Mission n° {depart.MissionId} dans Smart Planning",
            () => Navigateur.OuvrirLaPageAsync(new PageDeLaMission(depart.MissionId, Theme, Navigateur)),
            AutorisationsDuPersonnel.LeRoleEstDansLaListe(SessionDuPoste.Role, AutorisationsDuPersonnel.RolesQuiPeuventConsulterLePlanning)));
        Border carteEquipage = FabriqueDeControles.Carte(equipage, Theme);
        Grid.SetColumn(carteEquipage, 0);
        grille.Children.Add(carteEquipage);

        var places = new StackPanel();
        places.Children.Add(FabriqueDeControles.Texte("Places et tarifs", 16, Theme.Texte, enGras: true));
        places.Children.Add(LigneCliquable($"{depart.PlacesLibres} libres · {depart.PlacesVendues} vendues · {depart.PlacesReservees} réservées (sur {depart.PlacesTotales})", null, false));
        places.Children.Add(LigneCliquable($"Tarif normal : {FormatsDAffichage.Montant(depart.TarifNormal)} · Tarif VIP : {FormatsDAffichage.Montant(depart.TarifVip)}", null, false));
        string itineraire = string.Join("  →  ", new[] { depart.VilleDeDepart }.Concat(detail.Escales).Append(depart.VilleDArrivee));
        places.Children.Add(LigneCliquable($"Itinéraire : {itineraire}", null, false));
        places.Children.Add(LigneCliquable($"Fermeture automatique des réservations : {FormatsDAffichage.DateEtHeure(depart.FermetureDesReservations)}", null, false));
        Border cartePlaces = FabriqueDeControles.Carte(places, Theme);
        Grid.SetColumn(cartePlaces, 2);
        grille.Children.Add(cartePlaces);

        var sections = new StackPanel();
        sections.Children.Add(grille);
        TextBlock titreHistorique = FabriqueDeControles.Texte("Historique des états", 16, Theme.Texte, enGras: true);
        titreHistorique.Margin = new Thickness(0, 18, 0, 8);
        sections.Children.Add(titreHistorique);
        sections.Children.Add(FabriqueDeControles.Tableau(
            Theme,
            ["Date et heure", "Changement", "Par", "Commentaire"],
            [1.2, 1.6, 1.4, 2.4],
            detail.HistoriqueDesEtats.Select(changement => new LigneDuTableau(
                [
                    FormatsDAffichage.DateEtHeure(changement.DateEtHeure),
                    string.IsNullOrEmpty(changement.AncienEtat) ? changement.NouvelEtat : $"{changement.AncienEtat} → {changement.NouvelEtat}",
                    changement.Par,
                    changement.Commentaire
                ]))));
        return sections;
    }

    private TextBlock LigneCliquable(string texte, Func<Task>? quandOnClique, bool estCliquable)
    {
        bool lienActif = estCliquable && quandOnClique is not null;
        TextBlock ligne = FabriqueDeControles.Texte(lienActif ? $"{texte}  ›" : texte, 14, lienActif ? Theme.Accent : Theme.Texte);
        ligne.Margin = new Thickness(0, 8, 0, 0);
        if (lienActif)
        {
            ligne.Cursor = System.Windows.Input.Cursors.Hand;
            ligne.MouseLeftButtonUp += async (expediteur, evenement) => await quandOnClique!();
        }
        return ligne;
    }
}
