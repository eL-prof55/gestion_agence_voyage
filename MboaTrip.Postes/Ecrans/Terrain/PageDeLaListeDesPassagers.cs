using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.Billets;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;

namespace MboaTrip.Postes.Ecrans.Terrain;

public class PageDeLaListeDesPassagers : PageDeLEspace
{
    private readonly int identifiantDuDepart;
    private readonly TextBlock resume;
    private readonly ContentControl zoneDuTableau = new();
    private readonly TextBlock messageDEtat;

    public PageDeLaListeDesPassagers(int identifiantDuDepart, string titreDuDepart, ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base($"Passagers · {titreDuDepart}", theme, navigateur)
    {
        this.identifiantDuDepart = identifiantDuDepart;
        messageDEtat = FabriqueDeControles.MessageDEtat(theme);
        resume = FabriqueDeControles.Texte("", 16, theme.Texte, enGras: true);
        resume.Margin = new Thickness(0, 0, 0, 12);
        var contenu = new StackPanel();
        contenu.Children.Add(resume);
        contenu.Children.Add(messageDEtat);
        contenu.Children.Add(zoneDuTableau);
        Content = contenu;
    }

    public override async Task ChargerAsync()
    {
        ReponseDuServeur<List<BilletAffiche>> reponse = await ClientDesBillets.ListerLesBilletsDuDepartAsync(identifiantDuDepart);
        if (!reponse.EstReussie)
        {
            FabriqueDeControles.AfficherUnMessage(messageDEtat, reponse.Erreur, "", Theme);
            return;
        }

        List<BilletAffiche> passagers = reponse.Resultat!
            .Where(billet => StatutsDuBillet.StatutsQuiOccupentUnSiege.Contains(billet.Statut))
            .OrderBy(billet => billet.NumeroDeSiege)
            .ToList();
        int embarques = passagers.Count(billet => billet.Statut == StatutsDuBillet.Utilise);
        resume.Text = $"{embarques} embarqué(s) sur {passagers.Count} · {passagers.Count(billet => billet.RepasVip != "")} repas VIP à servir";

        zoneDuTableau.Content = FabriqueDeControles.Tableau(Theme,
            ["Siège", "Passager", "Téléphone", "Classe", "Repas VIP", "Bagages", "Embarquement"],
            [0.5, 1.6, 1.1, 0.7, 1.2, 0.7, 1],
            passagers.Select(billet => new LigneDuTableau(
                [billet.NumeroDeSiege.ToString(), billet.NomDuClient, billet.TelephoneDuClient, billet.Classe,
                 billet.RepasVip == "" ? "—" : billet.RepasVip, billet.Bagages.Count.ToString(),
                 billet.Statut == StatutsDuBillet.Utilise ? "Embarqué ✓" : billet.Statut == StatutsDuBillet.Reserve ? "Réservé (non payé)" : "Attendu"],
                billet.Statut == StatutsDuBillet.Utilise ? Theme.Succes : Theme.Attention)));
    }
}
