using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.Planning;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;

namespace MboaTrip.Postes.Ecrans.Planning;

public class PageMonPlanning : PageDeLEspace
{
    private readonly StackPanel contenu = new();
    private readonly TextBlock messageDEtat;

    public PageMonPlanning(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base(MenuDeLEspace.LibelleMonPlanning, theme, navigateur)
    {
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        Content = contenu;
    }

    public override async Task ChargerAsync()
    {
        contenu.Children.Clear();
        contenu.Children.Add(messageDEtat);
        ReponseDuServeur<List<MissionAffichee>> reponse = await ClientDuPlanning.LireMesMissionsAsync();
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }

        List<MissionAffichee> missionsAVenir = reponse.Resultat!.Where(mission => mission.FinPrevue >= DateTime.Now).ToList();
        List<MissionAffichee> missionsPassees = reponse.Resultat!.Where(mission => mission.FinPrevue < DateTime.Now).ToList();
        messageDEtat.Foreground = Theme.TexteDiscret;
        messageDEtat.Text = missionsAVenir.Count == 0
            ? "Aucune mission prévue pour le moment. Votre planning est préparé par l'administrateur."
            : $"Prochain départ : {missionsAVenir[0].Trajet}, {FormatsDAffichage.DateEtHeure(missionsAVenir[0].Debut)}, bus {missionsAVenir[0].NumeroInterneDuBus}.";

        AjouterUneSection("Mes prochaines missions", missionsAVenir);
        AjouterUneSection("Mes dernières missions", missionsPassees);
    }

    private void AjouterUneSection(string titre, List<MissionAffichee> missions)
    {
        TextBlock texteDuTitre = FabriqueDeControles.Texte(titre, 17, Theme.Texte, enGras: true);
        texteDuTitre.Margin = new Thickness(0, 16, 0, 8);
        contenu.Children.Add(texteDuTitre);
        contenu.Children.Add(TableauDesMissions.Creer(Theme, missions, null));
    }
}
