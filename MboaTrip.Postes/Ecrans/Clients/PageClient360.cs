using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MboaTrip.Commun.Clients;
using MboaTrip.Commun.Fidelite;
using MboaTrip.Commun.Roles;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Ecrans.Billets;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Peripheriques;
using MboaTrip.Postes.Serveur;
using MboaTrip.Postes.Session;

namespace MboaTrip.Postes.Ecrans.Clients;

public class PageClient360 : PageDeLEspace
{
    private const string OngletVoyages = "Voyages";
    private const string OngletPaiements = "Paiements";
    private const string OngletAnnulations = "Annulations et remboursements";
    private const string OngletReservations = "Réservations non payées";

    private readonly int identifiantDuClient;
    private readonly StackPanel contenu = new();
    private readonly TextBlock messageDEtat;
    private readonly StackPanel barreDesOnglets = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 20, 0, 12) };
    private readonly ContentControl zoneDeLOnglet = new();
    private readonly ContentControl zoneDeLaFidelite = new();
    private FicheClient360? fiche;
    private string ongletActif = OngletVoyages;

    public PageClient360(int identifiantDuClient, string nomComplet, ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base($"Client 360° · {nomComplet}", theme, navigateur)
    {
        this.identifiantDuClient = identifiantDuClient;
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        Content = contenu;
    }

    public override async Task ChargerAsync()
    {
        contenu.Children.Clear();
        ReponseDuServeur<FicheClient360> reponse = await ClientDesClients.LireLaFiche360Async(identifiantDuClient);
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            contenu.Children.Add(messageDEtat);
            return;
        }

        fiche = reponse.Resultat!;
        contenu.Children.Add(await CreerLEnTeteAsync(fiche.Client));
        contenu.Children.Add(messageDEtat);
        contenu.Children.Add(CreerLesChiffres(fiche));
        contenu.Children.Add(zoneDeLaFidelite);
        contenu.Children.Add(barreDesOnglets);
        contenu.Children.Add(zoneDeLOnglet);
        AfficherLesOnglets();
        await AfficherLaCarteDeFideliteAsync();
    }

    private async Task AfficherLaCarteDeFideliteAsync(bool ouvrirLaCarteApresLeChargement = false)
    {
        zoneDeLaFidelite.Content = null;
        if (!AutorisationsDesClients.LeRoleEstDansLaListe(SessionDuPoste.Role, AutorisationsDesClients.RolesQuiPeuventGererLesClients))
            return;

        ReponseDuServeur<FideliteDuClient> reponse = await ClientDeLaFidelite.LireLaFideliteDuClientAsync(identifiantDuClient);
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }

        FideliteDuClient fideliteDuClient = reponse.Resultat!;
        bool estAdministrateur = SessionDuPoste.Role == NomsDesRoles.Administrateur;
        var ligneDeLaCarte = new DockPanel();
        var boutons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

        string titreDeLaCarte;
        string detailDeLaCarte;
        Brush couleurDuTitre;
        if (fideliteDuClient.ALaCarteDeFidelite)
        {
            titreDeLaCarte = $"💳 Carte de fidélité n° {fideliteDuClient.NumeroDeLaCarte}";
            string dateDeDelivrance = fideliteDuClient.DateDeDelivrance is DateTime date ? $" · délivrée le {FormatsDAffichage.Date(date)}" : "";
            detailDeLaCarte = $"-{ReglesDeLaFidelite.PourcentageDeReduction} % sur chaque billet{dateDeDelivrance}";
            couleurDuTitre = Theme.Succes;
            Button boutonVoirLaCarte = FabriqueDeControles.Bouton("Voir la carte", Theme, estPrincipal: true);
            boutonVoirLaCarte.Margin = new Thickness(12, 0, 0, 0);
            boutonVoirLaCarte.Click += (expediteur, evenement) => OuvrirLaCarteDeFidelite(fideliteDuClient);
            boutons.Children.Add(boutonVoirLaCarte);
            if (estAdministrateur)
                boutons.Children.Add(CreerLeBoutonDeLaCarte("Retirer la carte", estPrincipal: false, ClientDeLaFidelite.RetirerLaCarteAsync, "Carte de fidélité retirée."));
        }
        else if (fideliteDuClient.PeutRecevoirLaCarte)
        {
            titreDeLaCarte = "💳 Ce client peut recevoir la carte de fidélité";
            detailDeLaCarte = $"{fideliteDuClient.NombreDeVoyages} voyages · -{ReglesDeLaFidelite.PourcentageDeReduction} % sur chaque billet après la délivrance";
            couleurDuTitre = Theme.Accent;
            boutons.Children.Add(CreerLeBoutonDeLaCarte("Délivrer la carte", estPrincipal: true, ClientDeLaFidelite.DelivrerLaCarteAsync, "Carte de fidélité délivrée."));
        }
        else
        {
            titreDeLaCarte = "💳 Pas encore de carte de fidélité";
            detailDeLaCarte = $"{fideliteDuClient.NombreDeVoyages} voyage(s) · carte après {ReglesDeLaFidelite.NombreDeVoyagesPourDevenirFidele} voyages (encore {fideliteDuClient.VoyagesManquantsPourLaCarte})";
            couleurDuTitre = Theme.TexteDiscret;
            if (estAdministrateur)
                boutons.Children.Add(CreerLeBoutonDeLaCarte("Délivrer quand même", estPrincipal: false, ClientDeLaFidelite.DelivrerLaCarteAsync, "Carte de fidélité délivrée."));
        }

        DockPanel.SetDock(boutons, Dock.Right);
        ligneDeLaCarte.Children.Add(boutons);
        var textes = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        textes.Children.Add(FabriqueDeControles.Texte(titreDeLaCarte, 17, couleurDuTitre, enGras: true));
        TextBlock texteDuDetail = FabriqueDeControles.Texte(detailDeLaCarte, 14, Theme.TexteDiscret);
        texteDuDetail.Margin = new Thickness(0, 4, 0, 0);
        textes.Children.Add(texteDuDetail);
        ligneDeLaCarte.Children.Add(textes);

        Border carteDeFidelite = FabriqueDeControles.Carte(ligneDeLaCarte, Theme, 18);
        carteDeFidelite.Margin = new Thickness(0, 4, 0, 0);
        zoneDeLaFidelite.Content = carteDeFidelite;

        if (ouvrirLaCarteApresLeChargement && fideliteDuClient.ALaCarteDeFidelite)
            OuvrirLaCarteDeFidelite(fideliteDuClient);
    }

    private void OuvrirLaCarteDeFidelite(FideliteDuClient fideliteDuClient)
    {
        string nomDuClient = fiche?.Client.NomComplet ?? "";
        new FenetreDeLaCarteDeFidelite(nomDuClient, fideliteDuClient) { Owner = Window.GetWindow(this) }.ShowDialog();
    }

    private Button CreerLeBoutonDeLaCarte(string texteDuBouton, bool estPrincipal, Func<int, Task<string?>> actionSurLaCarte, string messageDeReussite)
    {
        Button bouton = FabriqueDeControles.Bouton(texteDuBouton, Theme, estPrincipal);
        bouton.Margin = new Thickness(12, 0, 0, 0);
        bouton.Click += async (expediteur, evenement) =>
        {
            bouton.IsEnabled = false;
            string? erreur = await actionSurLaCarte(identifiantDuClient);
            FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, messageDeReussite, Theme);
            await AfficherLaCarteDeFideliteAsync(ouvrirLaCarteApresLeChargement: erreur is null);
        };
        return bouton;
    }

    private async Task<Border> CreerLEnTeteAsync(ClientAffiche client)
    {
        var entete = new DockPanel();

        if (client.ALaPhotoVip)
        {
            ReponseDuServeur<ImageProtegee> photo = await ClientDesClients.LireLaPhotoVipAsync(client.Identifiant);
            if (photo.EstReussie)
            {
                var imageVip = new Image
                {
                    Source = TraitementDesImages.CreerUneImageAffichable(Convert.FromBase64String(photo.Resultat!.ContenuEnBase64)),
                    Width = 110,
                    Height = 130,
                    Stretch = Stretch.UniformToFill
                };
                var cadre = new Border { Child = imageVip, CornerRadius = new CornerRadius(12), ClipToBounds = true, Margin = new Thickness(0, 0, 20, 0) };
                DockPanel.SetDock(cadre, Dock.Left);
                entete.Children.Add(cadre);
            }
        }

        var actions = new StackPanel { VerticalAlignment = VerticalAlignment.Top };
        Button boutonModifier = FabriqueDeControles.Bouton("Modifier la fiche", Theme, estPrincipal: false);
        boutonModifier.Margin = new Thickness(0, 0, 0, 8);
        boutonModifier.Click += async (expediteur, evenement) =>
            await Navigateur.OuvrirLaPageAsync(new PageDEnregistrementDUnClient(client, Theme, Navigateur, null));
        actions.Children.Add(boutonModifier);
        if (AutorisationsDesBillets.LeRoleEstDansLaListe(SessionDuPoste.Role, AutorisationsDesBillets.RolesQuiPeuventPreReserver))
        {
            Button boutonVendre = FabriqueDeControles.Bouton("Vendre un billet", Theme, estPrincipal: true);
            boutonVendre.Margin = new Thickness(0, 0, 0, 8);
            boutonVendre.Click += async (expediteur, evenement) => await Navigateur.OuvrirLaPageAsync(new PageDuGuichet(Theme, Navigateur, null, client));
            actions.Children.Add(boutonVendre);
        }
        if (client.ALaPhotoDeLaCni && AutorisationsDesClients.LeRoleEstDansLaListe(SessionDuPoste.Role, AutorisationsDesClients.RolesQuiPeuventVoirLaCni))
        {
            Button boutonCni = FabriqueDeControles.Bouton("Voir la CNI", Theme, estPrincipal: false);
            boutonCni.Click += async (expediteur, evenement) => await AfficherLaCniAsync(client);
            actions.Children.Add(boutonCni);
        }
        DockPanel.SetDock(actions, Dock.Right);
        entete.Children.Add(actions);

        var identite = new StackPanel();
        var ligneDuNom = new WrapPanel();
        ligneDuNom.Children.Add(FabriqueDeControles.Texte(client.NomComplet, 28, Theme.Texte, enGras: true));
        if (client.EstVip)
        {
            Border badgeVip = FabriqueDeControles.Badge("VIP", Theme.Accent, Theme.TexteSurAccent);
            badgeVip.Margin = new Thickness(12, 0, 0, 0);
            ligneDuNom.Children.Add(badgeVip);
        }
        identite.Children.Add(ligneDuNom);
        string naissance = client.DateDeNaissance is DateTime date ? $" · né(e) le {FormatsDAffichage.Date(date)}" : "";
        TextBlock details = FabriqueDeControles.Texte(
            $"Téléphone {client.Telephone} · CNI {(client.NumeroCni.Length == 0 ? "non renseignée" : client.NumeroCni)}{naissance} · client depuis le {FormatsDAffichage.Date(client.DateDeCreation)}",
            14, Theme.TexteDiscret);
        details.Margin = new Thickness(0, 6, 0, 0);
        identite.Children.Add(details);
        if (client.BesoinsParticuliers.Length > 0)
        {
            TextBlock besoins = FabriqueDeControles.Texte($"Besoins particuliers : {client.BesoinsParticuliers}", 14, Theme.Attention);
            besoins.Margin = new Thickness(0, 8, 0, 0);
            identite.Children.Add(besoins);
        }
        entete.Children.Add(identite);
        return FabriqueDeControles.Carte(entete, Theme, 24);
    }

    private async Task AfficherLaCniAsync(ClientAffiche client)
    {
        ReponseDuServeur<ImageProtegee> reponse = await ClientDesClients.LireLaCniAsync(client.Identifiant);
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }
        new FenetreDeLImageProtegee($"CNI de {client.NomComplet}", Convert.FromBase64String(reponse.Resultat!.ContenuEnBase64),
            reponse.Resultat.DateDeSuppressionPrevue) { Owner = Window.GetWindow(this) }.ShowDialog();
    }

    private WrapPanel CreerLesChiffres(FicheClient360 ficheDuClient)
    {
        var chiffres = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
        chiffres.Children.Add(CreerUnChiffre("Voyages", ficheDuClient.NombreDeVoyages.ToString(), Theme.Texte));
        chiffres.Children.Add(CreerUnChiffre("Total payé", FormatsDAffichage.Montant(ficheDuClient.MontantTotalPaye), Theme.Accent));
        chiffres.Children.Add(CreerUnChiffre("Réservations non payées", ficheDuClient.ReservationsNonPayees.Count.ToString(),
            ficheDuClient.ReservationsNonPayees.Count > 0 ? Theme.Attention : Theme.Texte));
        chiffres.Children.Add(CreerUnChiffre("Annulations", ficheDuClient.AnnulationsEtRemboursements.Count.ToString(), Theme.Texte));
        return chiffres;
    }

    private Border CreerUnChiffre(string libelle, string valeur, Brush couleur)
    {
        var bloc = new StackPanel();
        bloc.Children.Add(FabriqueDeControles.Texte(libelle, 12, Theme.TexteDiscret));
        bloc.Children.Add(FabriqueDeControles.Texte(valeur, 20, couleur, enGras: true));
        Border carte = FabriqueDeControles.Carte(bloc, Theme, 14);
        carte.Width = 210;
        carte.Margin = new Thickness(0, 0, 12, 8);
        return carte;
    }

    private void AfficherLesOnglets()
    {
        if (fiche is null)
            return;

        barreDesOnglets.Children.Clear();
        AjouterUnOnglet(OngletVoyages, fiche.Voyages.Count);
        AjouterUnOnglet(OngletPaiements, fiche.Paiements.Count);
        AjouterUnOnglet(OngletAnnulations, fiche.AnnulationsEtRemboursements.Count);
        AjouterUnOnglet(OngletReservations, fiche.ReservationsNonPayees.Count);

        List<LigneDuClient360> lignes = ongletActif switch
        {
            OngletPaiements => fiche.Paiements,
            OngletAnnulations => fiche.AnnulationsEtRemboursements,
            OngletReservations => fiche.ReservationsNonPayees,
            _ => fiche.Voyages
        };
        zoneDeLOnglet.Content = FabriqueDeControles.Tableau(
            Theme,
            ["Date", "Quoi", "Détail", "Montant", "Statut"],
            [1, 1.6, 2.4, 1, 1.2],
            lignes.Select(ligne => new LigneDuTableau(
                [FormatsDAffichage.DateEtHeure(ligne.Date), ligne.Libelle, ligne.Detail, FormatsDAffichage.Montant(ligne.Montant), ligne.Statut],
                Theme.Accent,
                QuandOnCliqueSurUneLigne(ligne))));
    }

    private Action? QuandOnCliqueSurUneLigne(LigneDuClient360 ligne)
        => ligne.IdentifiantDuBillet is int identifiantDuBillet
            ? () => _ = Navigateur.OuvrirLaPageAsync(new PageDuBillet(identifiantDuBillet, Theme, Navigateur))
            : null;

    private void AjouterUnOnglet(string nomDeLOnglet, int nombre)
    {
        Button bouton = FabriqueDeControles.Bouton($"{nomDeLOnglet} ({nombre})", Theme, estPrincipal: nomDeLOnglet == ongletActif);
        bouton.Height = 40;
        bouton.Margin = new Thickness(0, 0, 8, 0);
        bouton.Click += (expediteur, evenement) =>
        {
            ongletActif = nomDeLOnglet;
            AfficherLesOnglets();
        };
        barreDesOnglets.Children.Add(bouton);
    }
}
