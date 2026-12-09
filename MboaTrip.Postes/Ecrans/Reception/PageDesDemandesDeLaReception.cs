using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.Reception;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;

namespace MboaTrip.Postes.Ecrans.Reception;

public class PageDesDemandesDeLaReception : PageDeLEspace
{
    private readonly ComboBox listeDesTypes;
    private readonly TextBox champNomDuClient;
    private readonly TextBox champTelephone;
    private readonly TextBox champNumeroDuBillet;
    private readonly TextBox champSujet;
    private readonly TextBox champDescription;
    private readonly ComboBox listeDesPriorites;
    private readonly ComboBox listeDesStatuts;
    private readonly TextBox champReponse;
    private readonly TextBlock titreDuFormulaire;
    private readonly TextBlock messageDEtat;
    private readonly ContentControl zoneDuTableau = new();
    private DemandeDeLaReceptionAffichee? demandeEnModification;

    public PageDesDemandesDeLaReception(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base(MenuDeLEspace.LibelleDemandes, theme, navigateur)
    {
        listeDesTypes = FabriqueDeControles.ListeDeChoix(ListesDeLaReception.TypesDeDemande, ListesDeLaReception.TypesDeDemande[0]);
        champNomDuClient = FabriqueDeControles.ChampDeSaisie(theme);
        champTelephone = FabriqueDeControles.ChampDeSaisie(theme);
        champNumeroDuBillet = FabriqueDeControles.ChampDeSaisie(theme);
        champSujet = FabriqueDeControles.ChampDeSaisie(theme);
        champDescription = FabriqueDeControles.ChampDeSaisie(theme);
        listeDesPriorites = FabriqueDeControles.ListeDeChoix(ListesDeLaReception.Priorites, ListesDeLaReception.Priorites[0]);
        listeDesStatuts = FabriqueDeControles.ListeDeChoix(ListesDeLaReception.Statuts, ListesDeLaReception.Statuts[0]);
        champReponse = FabriqueDeControles.ChampDeSaisie(theme);
        titreDuFormulaire = FabriqueDeControles.Texte("Nouvelle demande", 17, theme.Texte, enGras: true);
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);

        var formulaire = new StackPanel();
        formulaire.Children.Add(titreDuFormulaire);
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Type de demande", listeDesTypes, theme));
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Nom du client", champNomDuClient, theme));
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Téléphone", champTelephone, theme));
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("N° du billet (si besoin)", champNumeroDuBillet, theme));
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Sujet", champSujet, theme));
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Description", champDescription, theme));
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Priorité", listeDesPriorites, theme));
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Statut", listeDesStatuts, theme));
        formulaire.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Réponse donnée au client", champReponse, theme));

        var boutons = new WrapPanel();
        Button boutonEnregistrer = FabriqueDeControles.Bouton("Enregistrer", theme, estPrincipal: true);
        boutonEnregistrer.Margin = new Thickness(0, 0, 10, 8);
        boutonEnregistrer.Click += async (expediteur, evenement) => await EnregistrerAsync();
        Button boutonNouveau = FabriqueDeControles.Bouton("Nouvelle demande", theme, estPrincipal: false);
        boutonNouveau.Margin = new Thickness(0, 0, 10, 8);
        boutonNouveau.Click += (expediteur, evenement) => ViderLeFormulaire();
        Button boutonSupprimer = FabriqueDeControles.Bouton("Supprimer", theme, estPrincipal: false);
        boutonSupprimer.Margin = new Thickness(0, 0, 10, 8);
        boutonSupprimer.Click += async (expediteur, evenement) => await SupprimerAsync();
        boutons.Children.Add(boutonEnregistrer);
        boutons.Children.Add(boutonNouveau);
        boutons.Children.Add(boutonSupprimer);
        formulaire.Children.Add(boutons);
        formulaire.Children.Add(messageDEtat);

        var grille = new Grid();
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grille.Children.Add(zoneDuTableau);
        Border carteDuFormulaire = FabriqueDeControles.Carte(formulaire, theme, 20);
        Grid.SetColumn(carteDuFormulaire, 2);
        grille.Children.Add(carteDuFormulaire);
        Content = grille;
    }

    public override async Task ChargerAsync()
    {
        ReponseDuServeur<List<DemandeDeLaReceptionAffichee>> reponse = await ClientDesDemandesDeLaReception.ListerLesDemandesAsync();
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }

        zoneDuTableau.Content = FabriqueDeControles.Tableau(
            Theme,
            ["Date", "Type", "Client", "Sujet", "Priorité", "Statut"],
            [1.1, 1, 1.4, 2, 0.8, 0.9],
            reponse.Resultat!.Select(demande => new LigneDuTableau(
                [FormatsDAffichage.DateEtHeure(demande.CreatedAt), demande.TypeDeDemande, demande.NomDuClient, demande.Sujet, demande.Priorite, demande.Statut],
                demande.Statut is "Résolue" or "Fermée" ? Theme.Succes : Theme.Attention,
                () => RemplirLeFormulaire(demande))));
    }

    private void RemplirLeFormulaire(DemandeDeLaReceptionAffichee demande)
    {
        demandeEnModification = demande;
        titreDuFormulaire.Text = $"Modifier la demande n° {demande.Id}";
        listeDesTypes.SelectedItem = demande.TypeDeDemande;
        champNomDuClient.Text = demande.NomDuClient;
        champTelephone.Text = demande.TelephoneDuClient;
        champNumeroDuBillet.Text = demande.NumeroDuBillet;
        champSujet.Text = demande.Sujet;
        champDescription.Text = demande.Description;
        listeDesPriorites.SelectedItem = demande.Priorite;
        listeDesStatuts.SelectedItem = demande.Statut;
        champReponse.Text = demande.Reponse;
        FabriqueDeControles.AfficherUnMessage(messageDEtat, null, "", Theme);
    }

    private void ViderLeFormulaire()
    {
        demandeEnModification = null;
        titreDuFormulaire.Text = "Nouvelle demande";
        listeDesTypes.SelectedItem = ListesDeLaReception.TypesDeDemande[0];
        champNomDuClient.Text = "";
        champTelephone.Text = "";
        champNumeroDuBillet.Text = "";
        champSujet.Text = "";
        champDescription.Text = "";
        listeDesPriorites.SelectedItem = ListesDeLaReception.Priorites[0];
        listeDesStatuts.SelectedItem = ListesDeLaReception.Statuts[0];
        champReponse.Text = "";
    }

    private async Task EnregistrerAsync()
    {
        // 1. Construire la demande avec les valeurs saisies
        var demande = new DemandeDeLaReceptionAffichee
        {
            TypeDeDemande = listeDesTypes.SelectedItem as string ?? "",
            NomDuClient = champNomDuClient.Text.Trim(),
            TelephoneDuClient = champTelephone.Text.Trim(),
            NumeroDuBillet = champNumeroDuBillet.Text.Trim(),
            Sujet = champSujet.Text.Trim(),
            Description = champDescription.Text.Trim(),
            Priorite = listeDesPriorites.SelectedItem as string ?? "",
            Statut = listeDesStatuts.SelectedItem as string ?? "",
            Reponse = champReponse.Text.Trim()
        };

        // 2. Vérifier les règles communes (client ET serveur utilisent les mêmes)
        string? erreurDeSaisie = ReglesDesDemandes.VerifierLaDemande(demande);
        if (erreurDeSaisie is not null)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, erreurDeSaisie, "", Theme);
            return;
        }

        // 3. CREATE si aucune demande n'est choisie, sinon UPDATE
        string? erreur = demandeEnModification is null
            ? await ClientDesDemandesDeLaReception.CreerUneDemandeAsync(demande)
            : await ClientDesDemandesDeLaReception.ModifierUneDemandeAsync(demandeEnModification.Id, demande);

        // 4. Si tout va bien : on vide le formulaire et on recharge le tableau
        if (erreur is null)
        {
            ViderLeFormulaire();
            await ChargerAsync();
        }
        FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, "Demande enregistrée.", Theme);
    }

    private async Task SupprimerAsync()
    {
        if (demandeEnModification is null)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, "Cliquez d'abord sur une demande dans le tableau.", "", Theme);
            return;
        }
        if (MessageBox.Show($"Supprimer la demande n° {demandeEnModification.Id} ({demandeEnModification.Sujet}) ?", "Demandes de la réception",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        // DELETE : seul l'administrateur peut supprimer, le serveur renvoie une erreur aux autres
        string? erreur = await ClientDesDemandesDeLaReception.SupprimerUneDemandeAsync(demandeEnModification.Id);
        if (erreur is null)
        {
            ViderLeFormulaire();
            await ChargerAsync();
        }
        FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, "Demande supprimée.", Theme);
    }
}
