using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MboaTrip.Commun.Caisses;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;

namespace MboaTrip.Postes.Ecrans.Caisses;

public class PageDesSessionsDeCaisse : PageDeLEspace
{
    private static readonly Dictionary<string, int> PeriodesProposees = new()
    {
        ["Aujourd'hui"] = 1,
        ["7 derniers jours"] = 7,
        ["30 derniers jours"] = 30,
        ["Cette année"] = 366
    };

    private readonly ComboBox listeDesPeriodes;
    private readonly WrapPanel zoneDesTotaux = new() { Margin = new Thickness(0, 14, 0, 8) };
    private readonly ContentControl zoneDuTableau = new();
    private readonly TextBlock messageDEtat;

    public PageDesSessionsDeCaisse(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base(MenuDeLEspace.LibelleCaisses, theme, navigateur)
    {
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        listeDesPeriodes = FabriqueDeControles.ListeDeChoix(PeriodesProposees.Keys, "7 derniers jours");
        listeDesPeriodes.Width = 240;
        listeDesPeriodes.HorizontalAlignment = HorizontalAlignment.Left;
        listeDesPeriodes.SelectionChanged += async (expediteur, evenement) => await ChargerAsync();

        var contenu = new StackPanel();
        contenu.Children.Add(FabriqueDeControles.Texte(
            "Chaque ligne est une journée de caisse. Cliquez dessus pour voir les ventes, les dépenses, le comptage et valider la remise.", 14, Theme.TexteDiscret));
        contenu.Children.Add(new Border { Height = 10 });
        contenu.Children.Add(listeDesPeriodes);
        contenu.Children.Add(zoneDesTotaux);
        contenu.Children.Add(messageDEtat);
        contenu.Children.Add(zoneDuTableau);
        Content = contenu;
    }

    public override async Task ChargerAsync()
    {
        int nombreDeJours = PeriodesProposees[listeDesPeriodes.SelectedItem as string ?? "7 derniers jours"];
        ReponseDuServeur<List<SessionDeCaisseAffichee>> reponse = await ClientDesCaisses.ListerLesSessionsAsync(nombreDeJours);
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }

        List<SessionDeCaisseAffichee> sessions = reponse.Resultat!;
        zoneDesTotaux.Children.Clear();
        zoneDesTotaux.Children.Add(CreerUnTotal("Ventes encaissées", FormatsDAffichage.Montant(sessions.Sum(session => session.TotalDesVentes)), Theme.Texte));
        zoneDesTotaux.Children.Add(CreerUnTotal("Dépenses de caisse", FormatsDAffichage.Montant(sessions.Sum(session => session.TotalDesDepenses)), Theme.Attention));
        zoneDesTotaux.Children.Add(CreerUnTotal("Somme des écarts", FormatsDAffichage.Montant(sessions.Sum(session => session.Ecart ?? 0)),
            sessions.Any(session => session.Ecart is decimal ecart && ecart != 0) ? Theme.Danger : Theme.Succes));
        zoneDesTotaux.Children.Add(CreerUnTotal("Remises à valider",
            sessions.Count(session => session.Statut == StatutsDeLaSessionDeCaisse.Cloturee).ToString(), Theme.Attention));

        zoneDuTableau.Content = FabriqueDeControles.Tableau(Theme,
            ["Ouverture", "Caisse", "Caissière", "Ventes", "Attendu", "Compté", "Écart", "Statut"],
            [1.1, 1.2, 1.3, 1, 1, 1, 0.9, 1.4],
            sessions.Select(session => new LigneDuTableau(
                [FormatsDAffichage.DateEtHeure(session.Ouverture), session.NomDeLaCaisse, session.NomDeLaCaissiere,
                 FormatsDAffichage.Montant(session.TotalDesVentes), FormatsDAffichage.Montant(session.EspecesTheoriques),
                 session.EspecesComptees is decimal comptees ? FormatsDAffichage.Montant(comptees) : "—",
                 session.Ecart is decimal ecart ? FormatsDAffichage.Montant(ecart) : "—", session.Statut],
                CouleurDuStatut(session),
                async () => await Navigateur.OuvrirLaPageAsync(new PageDeLaSessionDeCaisse(session.Identifiant, Theme, Navigateur)))));
    }

    private Brush CouleurDuStatut(SessionDeCaisseAffichee session)
        => session.Statut switch
        {
            StatutsDeLaSessionDeCaisse.Ouverte => Theme.Accent,
            StatutsDeLaSessionDeCaisse.Cloturee => Theme.Attention,
            _ => Theme.Succes
        };

    private Border CreerUnTotal(string libelle, string valeur, Brush couleur)
    {
        var bloc = new StackPanel();
        bloc.Children.Add(FabriqueDeControles.Texte(libelle, 12, Theme.TexteDiscret));
        TextBlock texteDeLaValeur = FabriqueDeControles.Texte(valeur, 22, couleur, enGras: true);
        texteDeLaValeur.Margin = new Thickness(0, 4, 0, 0);
        bloc.Children.Add(texteDeLaValeur);
        Border carte = FabriqueDeControles.Carte(bloc, Theme, 16);
        carte.Width = 220;
        carte.Margin = new Thickness(0, 0, 14, 10);
        return carte;
    }
}
