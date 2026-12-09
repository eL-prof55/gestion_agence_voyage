using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MboaTrip.Commun.Caisses;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Peripheriques;
using MboaTrip.Postes.Serveur;

namespace MboaTrip.Postes.Ecrans.Caisses;

public class PageDeMaCaisse : PageDeLEspace
{
    private readonly StackPanel contenu = new();
    private readonly TextBlock messageDEtat;
    private EtatDesCaisses? etatDesCaisses;
    private byte[]? photoDuRecu;

    public PageDeMaCaisse(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base(MenuDeLEspace.LibelleMaCaisse, theme, navigateur)
    {
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        var page = new StackPanel { MaxWidth = 1100, HorizontalAlignment = HorizontalAlignment.Left };
        page.Children.Add(messageDEtat);
        page.Children.Add(contenu);
        Content = page;
    }

    public override async Task ChargerAsync()
    {
        ReponseDuServeur<EtatDesCaisses> reponse = await ClientDesCaisses.LireLEtatDesCaissesAsync();
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }

        etatDesCaisses = reponse.Resultat!;
        contenu.Children.Clear();
        if (etatDesCaisses.MaSessionOuverte is null)
            contenu.Children.Add(CreerLaCarteDOuverture(etatDesCaisses));
        else
        {
            SessionDeCaisseAffichee session = etatDesCaisses.MaSessionOuverte;
            contenu.Children.Add(CreerLeResumeDeLaSession(session));
            contenu.Children.Add(await CreerLesCartesDeTravailAsync(session));
        }
    }

    private async Task ApresUneActionAsync(string? erreur, string messageDeReussite)
    {
        if (erreur is null)
            await ChargerAsync();
        FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, messageDeReussite, Theme);
    }

    private UIElement CreerLaCarteDOuverture(EtatDesCaisses etat)
    {
        var carte = new StackPanel();
        carte.Children.Add(FabriqueDeControles.Texte("Ouvrir ma caisse", 20, Theme.Texte, enGras: true));
        TextBlock aide = FabriqueDeControles.Texte(
            "Comptez le fond de caisse reçu en début de service. Tant que votre caisse n'est pas ouverte, vous ne pouvez ni vendre ni encaisser.",
            14, Theme.TexteDiscret);
        aide.Margin = new Thickness(0, 6, 0, 14);
        aide.TextWrapping = TextWrapping.Wrap;
        carte.Children.Add(aide);

        var etatDesTroisCaisses = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
        foreach (CaisseDeLAgenceAffichee caisse in etat.Caisses)
        {
            string texte = caisse.EstOuverte
                ? $"{caisse.NomDeLaCaisse} · ouverte par {caisse.OuverteParNom} à {FormatsDAffichage.Heure(caisse.OuverteDepuis!.Value)}"
                : $"{caisse.NomDeLaCaisse} · libre";
            Border badge = FabriqueDeControles.Badge(texte, caisse.EstOuverte ? Theme.Attention : Theme.Succes, Theme.Fond);
            badge.Margin = new Thickness(0, 0, 8, 6);
            etatDesTroisCaisses.Children.Add(badge);
        }
        carte.Children.Add(etatDesTroisCaisses);

        List<string> caissesLibres = etat.Caisses.Where(caisse => !caisse.EstOuverte).Select(caisse => caisse.NomDeLaCaisse).ToList();
        ComboBox listeDesCaisses = FabriqueDeControles.ListeDeChoix(caissesLibres, caissesLibres.FirstOrDefault());
        TextBox champFondDeCaisse = FabriqueDeControles.ChampDeSaisie(Theme);
        champFondDeCaisse.Text = "0";
        carte.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Caisse", listeDesCaisses, Theme));
        carte.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Fond de caisse compté (FCFA)", champFondDeCaisse, Theme));

        Button boutonOuvrir = FabriqueDeControles.Bouton("Ouvrir la caisse", Theme, estPrincipal: true);
        boutonOuvrir.HorizontalAlignment = HorizontalAlignment.Left;
        boutonOuvrir.Click += async (expediteur, evenement) =>
        {
            if (listeDesCaisses.SelectedItem is not string nomDeLaCaisse)
            {
                FabriqueDeControles.AfficherUnMessage(messageDEtat, "Toutes les caisses sont déjà ouvertes.", "", Theme);
                return;
            }
            if (!FormatsDAffichage.LireUnMontant(champFondDeCaisse.Text, out decimal fondDeCaisse))
            {
                FabriqueDeControles.AfficherUnMessage(messageDEtat, "Le fond de caisse doit être un montant.", "", Theme);
                return;
            }
            await ApresUneActionAsync(await ClientDesCaisses.OuvrirUneCaisseAsync(new DemandeDOuvertureDeCaisse(nomDeLaCaisse, fondDeCaisse)),
                $"{nomDeLaCaisse} ouverte. Bonne journée !");
        };
        carte.Children.Add(boutonOuvrir);

        Border carteDOuverture = FabriqueDeControles.Carte(carte, Theme, 24);
        carteDOuverture.MaxWidth = 640;
        carteDOuverture.HorizontalAlignment = HorizontalAlignment.Left;
        return carteDOuverture;
    }

    private UIElement CreerLeResumeDeLaSession(SessionDeCaisseAffichee session)
    {
        var resume = new StackPanel();
        var titre = new DockPanel();
        Button boutonMouvements = FabriqueDeControles.Bouton("Voir les mouvements", Theme, estPrincipal: false);
        boutonMouvements.Click += async (expediteur, evenement) =>
            await Navigateur.OuvrirLaPageAsync(new PageDeLaSessionDeCaisse(session.Identifiant, Theme, Navigateur));
        DockPanel.SetDock(boutonMouvements, Dock.Right);
        titre.Children.Add(boutonMouvements);
        titre.Children.Add(FabriqueDeControles.Texte(
            $"{session.NomDeLaCaisse} · ouverte à {FormatsDAffichage.Heure(session.Ouverture)}", 22, Theme.Texte, enGras: true));
        resume.Children.Add(titre);

        var chiffres = new WrapPanel { Margin = new Thickness(0, 14, 0, 0) };
        chiffres.Children.Add(CreerUnChiffre("Fond de caisse", session.FondDeCaisse, Theme.TexteDiscret));
        chiffres.Children.Add(CreerUnChiffre("Ventes en espèces", session.VentesEnEspeces, Theme.Texte));
        chiffres.Children.Add(CreerUnChiffre("Mobile Money", session.VentesParMobileMoney, Theme.Texte));
        chiffres.Children.Add(CreerUnChiffre("Virements", session.VentesParVirement, Theme.Texte));
        chiffres.Children.Add(CreerUnChiffre("Remboursements espèces", session.RemboursementsEnEspeces, Theme.Attention));
        chiffres.Children.Add(CreerUnChiffre("Dépenses", session.TotalDesDepenses, Theme.Attention));
        chiffres.Children.Add(CreerUnChiffre("Espèces attendues", session.EspecesTheoriques, Theme.Accent));
        resume.Children.Add(chiffres);

        Border carte = FabriqueDeControles.Carte(resume, Theme, 22);
        carte.Margin = new Thickness(0, 0, 0, 18);
        return carte;
    }

    private Border CreerUnChiffre(string libelle, decimal montant, Brush couleur)
    {
        var bloc = new StackPanel();
        bloc.Children.Add(FabriqueDeControles.Texte(libelle, 12, Theme.TexteDiscret));
        TextBlock valeur = FabriqueDeControles.Texte(FormatsDAffichage.Montant(montant), 19, couleur, enGras: true);
        valeur.Margin = new Thickness(0, 4, 0, 0);
        bloc.Children.Add(valeur);
        return new Border { Child = bloc, Width = 175, Margin = new Thickness(0, 0, 12, 10) };
    }

    private async Task<UIElement> CreerLesCartesDeTravailAsync(SessionDeCaisseAffichee session)
    {
        var grille = new Grid();
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.3, GridUnitType.Star) });

        UIElement carteDepense = CreerLaCarteDeDepense(session);
        grille.Children.Add(carteDepense);
        UIElement carteCloture = await CreerLaCarteDeClotureAsync(session);
        Grid.SetColumn(carteCloture, 2);
        grille.Children.Add(carteCloture);
        return grille;
    }

    private UIElement CreerLaCarteDeDepense(SessionDeCaisseAffichee session)
    {
        photoDuRecu = null;
        ComboBox listeDesCategories = FabriqueDeControles.ListeDeChoix(CategoriesDeDepenseDeCaisse.ToutesLesCategories, CategoriesDeDepenseDeCaisse.ToutesLesCategories[0]);
        TextBox champMontant = FabriqueDeControles.ChampDeSaisie(Theme);
        TextBox champMotif = FabriqueDeControles.ChampDeSaisie(Theme);
        TextBox champBeneficiaire = FabriqueDeControles.ChampDeSaisie(Theme);
        TextBlock etatDeLaPhoto = FabriqueDeControles.Texte("Aucune photo du reçu.", 13, Theme.TexteDiscret);

        var carte = new StackPanel();
        carte.Children.Add(FabriqueDeControles.Texte("Sortie d'argent (dépense)", 17, Theme.Texte, enGras: true));
        TextBlock aide = FabriqueDeControles.Texte(
            $"Reçu photographié obligatoire à partir de {FormatsDAffichage.Montant(etatDesCaisses!.MontantAPartirDuquelLeRecuEstObligatoire)}.", 13, Theme.TexteDiscret);
        aide.Margin = new Thickness(0, 4, 0, 8);
        carte.Children.Add(aide);
        carte.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Catégorie", listeDesCategories, Theme));
        carte.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Montant (FCFA)", champMontant, Theme));
        carte.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Motif", champMotif, Theme));
        carte.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Bénéficiaire", champBeneficiaire, Theme));

        var boutonsDeLaPhoto = new WrapPanel { Margin = new Thickness(0, 4, 0, 6) };
        Button boutonImporter = FabriqueDeControles.Bouton("Importer le reçu", Theme, estPrincipal: false);
        boutonImporter.Margin = new Thickness(0, 0, 8, 6);
        boutonImporter.Click += (expediteur, evenement) =>
        {
            byte[]? image = ImportDUneImage.ChoisirUneImage("Choisir la photo du reçu");
            if (image is not null)
                GarderLaPhoto(image, etatDeLaPhoto);
        };
        Button boutonWebcam = FabriqueDeControles.Bouton("Photographier (webcam)", Theme, estPrincipal: false);
        boutonWebcam.Margin = new Thickness(0, 0, 8, 6);
        boutonWebcam.Click += (expediteur, evenement) =>
        {
            var fenetre = new FenetreDeCaptureParWebcam("Photo du reçu", "Placez le reçu bien à plat devant la caméra.") { Owner = Window.GetWindow(this) };
            if (fenetre.ShowDialog() == true && fenetre.PhotoPrise is byte[] image)
                GarderLaPhoto(image, etatDeLaPhoto);
        };
        boutonsDeLaPhoto.Children.Add(boutonImporter);
        boutonsDeLaPhoto.Children.Add(boutonWebcam);
        carte.Children.Add(boutonsDeLaPhoto);
        carte.Children.Add(etatDeLaPhoto);

        Button boutonEnregistrer = FabriqueDeControles.Bouton("Enregistrer la dépense", Theme, estPrincipal: true);
        boutonEnregistrer.Margin = new Thickness(0, 12, 0, 0);
        boutonEnregistrer.HorizontalAlignment = HorizontalAlignment.Left;
        boutonEnregistrer.Click += async (expediteur, evenement) =>
        {
            if (!FormatsDAffichage.LireUnMontant(champMontant.Text, out decimal montant))
            {
                FabriqueDeControles.AfficherUnMessage(messageDEtat, "Le montant doit être un nombre.", "", Theme);
                return;
            }
            var demande = new DemandeDeDepenseDeCaisse(listeDesCategories.SelectedItem as string ?? "", montant, champMotif.Text,
                champBeneficiaire.Text, photoDuRecu is null ? null : Convert.ToBase64String(photoDuRecu));
            await ApresUneActionAsync(await ClientDesCaisses.AjouterUneDepenseAsync(session.Identifiant, demande), "Dépense enregistrée.");
        };
        carte.Children.Add(boutonEnregistrer);
        return FabriqueDeControles.Carte(carte, Theme, 22);
    }

    private void GarderLaPhoto(byte[] image, TextBlock etatDeLaPhoto)
    {
        photoDuRecu = TraitementDesImages.PreparerPourLEnvoi(image);
        etatDeLaPhoto.Foreground = Theme.Succes;
        etatDeLaPhoto.Text = $"Photo du reçu prête ({photoDuRecu.Length / 1024} Ko).";
    }

    private async Task<UIElement> CreerLaCarteDeClotureAsync(SessionDeCaisseAffichee session)
    {
        var comptage = new ComptageParCoupures(Theme);
        ComboBox listeDesComptes = FabriqueDeControles.ListeDeChoix(ComptesDeDestination.TousLesComptes, ComptesDeDestination.CoffreDeLAgence);
        var listeDesPersonnes = new ComboBox { Height = 46, FontSize = 15, VerticalContentAlignment = VerticalAlignment.Center };
        ReponseDuServeur<List<PersonneQuiPeutRecevoirLaRemise>> personnes = await ClientDesCaisses.ListerLesPersonnesDeRemiseAsync();
        if (personnes.EstReussie)
        {
            listeDesPersonnes.ItemsSource = personnes.Resultat!.Select(personne => new ChoixSimple(personne.Identifiant, $"{personne.NomComplet} · {personne.Role}")).ToList();
            listeDesPersonnes.SelectedIndex = 0;
        }
        TextBox champCommentaire = FabriqueDeControles.ChampDeSaisie(Theme);

        var carte = new StackPanel();
        carte.Children.Add(FabriqueDeControles.Texte("Clôturer ma caisse", 17, Theme.Texte, enGras: true));
        TextBlock aide = FabriqueDeControles.Texte(
            $"Comptez les espèces par coupure. Un écart de plus de {FormatsDAffichage.Montant(etatDesCaisses!.EcartTolere)} est signalé à l'administrateur et au comptable.",
            13, Theme.TexteDiscret);
        aide.TextWrapping = TextWrapping.Wrap;
        aide.Margin = new Thickness(0, 4, 0, 10);
        carte.Children.Add(aide);
        carte.Children.Add(comptage);
        carte.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Argent déposé sur", listeDesComptes, Theme));
        carte.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Caisse remise à", listeDesPersonnes, Theme));
        carte.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Explication (obligatoire s'il y a un écart)", champCommentaire, Theme));

        Button boutonCloturer = FabriqueDeControles.Bouton("Clôturer et remettre la caisse", Theme, estPrincipal: true);
        boutonCloturer.Margin = new Thickness(0, 12, 0, 0);
        boutonCloturer.HorizontalAlignment = HorizontalAlignment.Left;
        boutonCloturer.Click += async (expediteur, evenement) =>
        {
            if (listeDesPersonnes.SelectedItem is not ChoixSimple personneChoisie)
            {
                FabriqueDeControles.AfficherUnMessage(messageDEtat, "Choisissez à qui vous remettez la caisse.", "", Theme);
                return;
            }
            decimal montantCompte = comptage.TotalCompte;
            decimal ecart = montantCompte - session.EspecesTheoriques;
            if (ecart != 0 && champCommentaire.Text.Trim().Length < 5)
            {
                FabriqueDeControles.AfficherUnMessage(messageDEtat,
                    $"Il y a un écart de {FormatsDAffichage.Montant(ecart)}. Expliquez-le avant de clôturer.", "", Theme);
                return;
            }
            MessageBoxResult confirmation = MessageBox.Show(
                $"Espèces comptées : {FormatsDAffichage.Montant(montantCompte)}\nEspèces attendues : {FormatsDAffichage.Montant(session.EspecesTheoriques)}\n"
                + $"Écart : {FormatsDAffichage.Montant(ecart)}\n\nRemise à {personneChoisie.Texte}. Clôturer la caisse ?",
                "Clôture de caisse", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirmation != MessageBoxResult.Yes)
                return;

            var demande = new DemandeDeClotureDeCaisse(montantCompte, comptage.DetailDuComptage, listeDesComptes.SelectedItem as string ?? "",
                personneChoisie.Identifiant, champCommentaire.Text);
            await ApresUneActionAsync(await ClientDesCaisses.CloturerUneCaisseAsync(session.Identifiant, demande),
                $"Caisse clôturée. Remettez l'argent à {personneChoisie.Texte} : il ou elle doit valider la remise.");
        };
        carte.Children.Add(boutonCloturer);
        return FabriqueDeControles.Carte(carte, Theme, 22);
    }
}
