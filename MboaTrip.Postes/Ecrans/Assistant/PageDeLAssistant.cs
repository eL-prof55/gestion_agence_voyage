using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MboaTrip.Commun.Assistant;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;
using MboaTrip.Postes.Session;

namespace MboaTrip.Postes.Ecrans.Assistant;

public class PageDeLAssistant : PageDeLEspace
{
    private readonly List<MessageDeLAssistant> historique = [];
    private readonly StackPanel zoneDesMessages = new();
    private readonly ScrollViewer defilementDesMessages;
    private readonly WrapPanel zoneDesSuggestions = new() { Margin = new Thickness(0, 0, 0, 10) };
    private readonly TextBox champQuestion;
    private readonly Button boutonEnvoyer;
    private readonly TextBlock messageDEtat;
    private bool lEtatADejaEteCharge;

    public PageDeLAssistant(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base(MenuDeLEspace.LibelleAssistant, theme, navigateur)
    {
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        defilementDesMessages = new ScrollViewer { Content = zoneDesMessages, Height = 460, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        champQuestion = FabriqueDeControles.ChampDeSaisie(theme);
        champQuestion.KeyDown += async (expediteur, evenement) =>
        {
            if (evenement.Key == Key.Enter)
                await EnvoyerLaQuestionAsync(champQuestion.Text);
        };
        boutonEnvoyer = FabriqueDeControles.Bouton("Envoyer", theme, estPrincipal: true);
        boutonEnvoyer.Margin = new Thickness(10, 0, 0, 0);
        boutonEnvoyer.Click += async (expediteur, evenement) => await EnvoyerLaQuestionAsync(champQuestion.Text);

        var barreDeSaisie = new DockPanel { Margin = new Thickness(0, 12, 0, 0) };
        DockPanel.SetDock(boutonEnvoyer, Dock.Right);
        barreDeSaisie.Children.Add(boutonEnvoyer);
        barreDeSaisie.Children.Add(champQuestion);

        TextBlock avertissement = FabriqueDeControles.Texte(
            "L'assistant lit les chiffres de l'agence pour votre rôle et vous explique où cliquer. Il ne modifie rien. "
            + "N'écrivez jamais de mot de passe, de code Mobile Money ni de numéro de carte d'identité.",
            13, theme.TexteDiscret);
        avertissement.TextWrapping = TextWrapping.Wrap;
        avertissement.Margin = new Thickness(0, 0, 0, 10);

        var contenu = new StackPanel { MaxWidth = 980, HorizontalAlignment = HorizontalAlignment.Left };
        contenu.Children.Add(avertissement);
        contenu.Children.Add(zoneDesSuggestions);
        contenu.Children.Add(FabriqueDeControles.Carte(defilementDesMessages, theme, 16));
        contenu.Children.Add(barreDeSaisie);
        contenu.Children.Add(messageDEtat);
        Content = contenu;
    }

    public override async Task ChargerAsync()
    {
        if (lEtatADejaEteCharge)
            return;
        ReponseDuServeur<EtatDeLAssistant> etat = await ClientDeLAssistant.LireLEtatAsync();
        if (!etat.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, etat.Erreur, "", Theme);
            return;
        }
        lEtatADejaEteCharge = true;
        if (!etat.Resultat!.EstConfigure)
            FabriqueDeControles.AfficherUnMessage(messageDEtat,
                "L'assistant n'est pas encore activé : l'administrateur doit ajouter la clé API dans appsettings.json du serveur.", "", Theme);

        foreach (string suggestion in etat.Resultat.QuestionsSuggerees)
        {
            Button boutonSuggestion = FabriqueDeControles.Bouton(suggestion, Theme, estPrincipal: false);
            boutonSuggestion.Margin = new Thickness(0, 0, 8, 8);
            boutonSuggestion.FontSize = 13;
            boutonSuggestion.Click += async (expediteur, evenement) => await EnvoyerLaQuestionAsync(suggestion);
            zoneDesSuggestions.Children.Add(boutonSuggestion);
        }
        AjouterUneBulle(false, $"Bonjour {SessionDuPoste.NomComplet} ! Posez-moi une question sur votre travail du jour.");
    }

    private async Task EnvoyerLaQuestionAsync(string question)
    {
        question = question.Trim();
        if (question == "" || !boutonEnvoyer.IsEnabled)
            return;

        champQuestion.Text = "";
        AjouterUneBulle(true, question);
        boutonEnvoyer.IsEnabled = false;
        messageDEtat.Foreground = Theme.TexteDiscret;
        messageDEtat.Text = "L'assistant réfléchit…";

        ReponseDuServeur<ReponseDeLAssistant> reponse =
            await ClientDeLAssistant.PoserUneQuestionAsync(new DemandeALAssistant(question, historique.ToList()));
        boutonEnvoyer.IsEnabled = true;
        messageDEtat.Text = "";
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }

        historique.Add(new MessageDeLAssistant(true, question));
        historique.Add(new MessageDeLAssistant(false, reponse.Resultat!.Texte));
        AjouterUneBulle(false, reponse.Resultat.Texte);
    }

    private void AjouterUneBulle(bool estDeLEmploye, string texte)
    {
        TextBlock texteDeLaBulle = FabriqueDeControles.Texte(texte, 15, estDeLEmploye ? Theme.Fond : Theme.Texte);
        texteDeLaBulle.TextWrapping = TextWrapping.Wrap;
        var bulle = new Border
        {
            Child = texteDeLaBulle,
            Background = estDeLEmploye ? Theme.Accent : Theme.Fond,
            BorderBrush = Theme.Accent,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(14, 10, 14, 10),
            Margin = new Thickness(estDeLEmploye ? 120 : 0, 0, estDeLEmploye ? 0 : 120, 10),
            HorizontalAlignment = estDeLEmploye ? HorizontalAlignment.Right : HorizontalAlignment.Left
        };
        zoneDesMessages.Children.Add(bulle);
        defilementDesMessages.ScrollToEnd();
    }
}
