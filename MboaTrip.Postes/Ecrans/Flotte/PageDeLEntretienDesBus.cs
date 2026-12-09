using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.Flotte;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;

namespace MboaTrip.Postes.Ecrans.Flotte;

public class PageDeLEntretienDesBus : PageDeLEspace
{
    private readonly ComboBox listeDesBus = new() { Height = 46, FontSize = 15 };
    private readonly ComboBox listeDesTypes;
    private readonly DatePicker champDatePrevue;
    private readonly TextBox champKilometragePrevu;
    private readonly TextBox champRemarque;
    private readonly ContentControl zoneAFaire = new();
    private readonly ContentControl zoneEffectues = new();
    private readonly TextBlock messageDEtat;

    public PageDeLEntretienDesBus(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base(MenuDeLEspace.LibelleEntretien, theme, navigateur)
    {
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        listeDesTypes = FabriqueDeControles.ListeDeChoix(TypesDEntretien.TousLesTypes, TypesDEntretien.Vidange);
        champDatePrevue = FabriqueDeControles.ChampDeDate(DateTime.Today.AddDays(7));
        champKilometragePrevu = FabriqueDeControles.ChampDeSaisie(theme);
        champRemarque = FabriqueDeControles.ChampDeSaisie(theme);

        Button boutonPlanifier = FabriqueDeControles.Bouton("Planifier", theme, estPrincipal: true);
        boutonPlanifier.Click += async (expediteur, evenement) => await PlanifierAsync();

        var formulaire = new StackPanel();
        formulaire.Children.Add(FabriqueDeControles.Texte("Planifier un entretien", 17, theme.Texte, enGras: true));
        formulaire.Children.Add(LigneDeFormulaireDeLaFlotte.Creer(theme,
            ("Bus", listeDesBus, 1.3),
            ("Type d'entretien", listeDesTypes, 1.2),
            ("Date prévue", champDatePrevue, 1),
            ("Ou au kilométrage (facultatif)", champKilometragePrevu, 1.1)));
        formulaire.Children.Add(LigneDeFormulaireDeLaFlotte.Creer(theme,
            ("Remarque (pièces à prévoir…)", champRemarque, 3),
            ("", boutonPlanifier, 0.8)));

        TextBlock titreAFaire = FabriqueDeControles.Texte("À faire (les retards en rouge, cliquez une ligne quand c'est fait)", 16, theme.Texte, enGras: true);
        titreAFaire.Margin = new Thickness(0, 18, 0, 8);
        TextBlock titreEffectues = FabriqueDeControles.Texte("Effectués ces 60 derniers jours", 16, theme.Texte, enGras: true);
        titreEffectues.Margin = new Thickness(0, 18, 0, 8);

        var contenu = new StackPanel();
        contenu.Children.Add(messageDEtat);
        contenu.Children.Add(FabriqueDeControles.Carte(formulaire, theme));
        contenu.Children.Add(titreAFaire);
        contenu.Children.Add(zoneAFaire);
        contenu.Children.Add(titreEffectues);
        contenu.Children.Add(zoneEffectues);
        Content = contenu;
    }

    public override async Task ChargerAsync()
    {
        ReponseDuServeur<List<BusAffiche>> bus = await ClientDeLaFlotte.ListerLesBusAsync();
        if (bus.EstReussie)
        {
            listeDesBus.ItemsSource = bus.Resultat!
                .OrderBy(unBus => unBus.NumeroInterne)
                .Select(unBus => new ChoixSimple(unBus.Identifiant, $"{unBus.NumeroInterne} · {unBus.TypeDeBus} · {FormatsDAffichage.Kilometrage(unBus.Kilometrage)}"))
                .ToList();
            if (bus.Resultat.Count > 0)
                listeDesBus.SelectedIndex = 0;
        }

        ReponseDuServeur<List<EntretienDeLaFlotte>> entretiens = await ClientDeLaFlotte.ListerLesEntretiensDeLaFlotteAsync();
        if (!entretiens.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, entretiens.Erreur, "", Theme);
            return;
        }

        List<EntretienDeLaFlotte> aFaire = entretiens.Resultat!.Where(entretien => !entretien.EstEffectue)
            .OrderByDescending(entretien => entretien.EstEnRetard).ThenBy(entretien => entretien.DatePrevue).ToList();
        zoneAFaire.Content = aFaire.Count == 0
            ? FabriqueDeControles.Texte("Aucun entretien en attente.", 14, Theme.Succes)
            : FabriqueDeControles.Tableau(
                Theme,
                ["Bus", "Entretien", "Prévu le", "Ou à", "Compteur actuel", "Remarque", "État"],
                [1.2, 1.1, 0.9, 0.9, 1, 1.8, 0.9],
                aFaire.Select(entretien => new LigneDuTableau(
                    [
                        $"{entretien.NumeroInterneDuBus} · {entretien.TypeDeBus}",
                        entretien.TypeDEntretien,
                        FormatsDAffichage.Date(entretien.DatePrevue),
                        entretien.KilometragePrevu is int kilometrage ? FormatsDAffichage.Kilometrage(kilometrage) : "—",
                        FormatsDAffichage.Kilometrage(entretien.KilometrageActuelDuBus),
                        entretien.Remarque == "" ? "—" : entretien.Remarque,
                        entretien.EstEnRetard ? "EN RETARD" : "À faire"
                    ],
                    entretien.EstEnRetard ? Theme.Danger : Theme.Attention,
                    () => _ = MarquerCommeEffectueAsync(entretien))));

        List<EntretienDeLaFlotte> effectues = entretiens.Resultat.Where(entretien => entretien.EstEffectue)
            .OrderByDescending(entretien => entretien.DateEffectuee).ToList();
        zoneEffectues.Content = effectues.Count == 0
            ? FabriqueDeControles.Texte("Aucun entretien effectué récemment.", 14, Theme.TexteDiscret)
            : FabriqueDeControles.Tableau(
                Theme,
                ["Bus", "Entretien", "Prévu le", "Remarque", "Effectué le"],
                [1.2, 1.1, 0.9, 2.2, 1],
                effectues.Select(entretien => new LigneDuTableau(
                    [
                        $"{entretien.NumeroInterneDuBus} · {entretien.TypeDeBus}",
                        entretien.TypeDEntretien,
                        FormatsDAffichage.Date(entretien.DatePrevue),
                        entretien.Remarque == "" ? "—" : entretien.Remarque,
                        FormatsDAffichage.DateOuTiret(entretien.DateEffectuee)
                    ],
                    Theme.Succes)));
    }

    private async Task PlanifierAsync()
    {
        if (listeDesBus.SelectedItem is not ChoixSimple busChoisi)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, "Choisissez le bus.", "", Theme);
            return;
        }
        int? kilometragePrevu = FormatsDAffichage.LireUnEntier(champKilometragePrevu.Text, out int kilometrage) ? kilometrage : null;
        var demande = new DemandeDEntretien(listeDesTypes.SelectedItem as string ?? "", champDatePrevue.SelectedDate ?? DateTime.Today, kilometragePrevu, champRemarque.Text);
        string? erreur = await ClientDeLaFlotte.PlanifierUnEntretienAsync(busChoisi.Identifiant, demande);
        if (erreur is null)
        {
            champKilometragePrevu.Text = "";
            champRemarque.Text = "";
            await ChargerAsync();
        }
        FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, "Entretien planifié.", Theme);
    }

    private async Task MarquerCommeEffectueAsync(EntretienDeLaFlotte entretien)
    {
        MessageBoxResult confirmation = MessageBox.Show(
            $"Marquer « {entretien.TypeDEntretien} » du bus {entretien.NumeroInterneDuBus} comme effectué aujourd'hui ?",
            "Entretien effectué", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (confirmation != MessageBoxResult.Yes)
            return;
        string? erreur = await ClientDeLaFlotte.MarquerLEntretienCommeEffectueAsync(entretien.Identifiant);
        if (erreur is null)
            await ChargerAsync();
        FabriqueDeControles.AfficherUnMessage(messageDEtat, erreur, "Entretien marqué comme effectué.", Theme);
    }
}
