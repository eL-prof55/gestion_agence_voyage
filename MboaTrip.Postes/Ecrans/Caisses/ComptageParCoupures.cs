using System.Windows;
using System.Windows.Controls;
using MboaTrip.Commun.Caisses;
using MboaTrip.Postes.Apparence;

namespace MboaTrip.Postes.Ecrans.Caisses;

public class ComptageParCoupures : StackPanel
{
    private readonly List<(int Coupure, string Nature, TextBox ChampDeQuantite)> lignesDuComptage = [];
    private readonly TextBlock texteDuTotal;

    public ComptageParCoupures(ThemeDeLApplication theme)
    {
        var grille = new WrapPanel();
        foreach (int coupure in CoupuresDuFranCfa.Billets)
            grille.Children.Add(CreerUneCase(coupure, "billet", theme));
        foreach (int coupure in CoupuresDuFranCfa.Pieces)
            grille.Children.Add(CreerUneCase(coupure, "pièce", theme));
        Children.Add(grille);

        texteDuTotal = FabriqueDeControles.Texte("Total compté : 0 FCFA", 18, theme.Accent, enGras: true);
        texteDuTotal.Margin = new Thickness(0, 8, 0, 0);
        Children.Add(texteDuTotal);
    }

    public decimal TotalCompte => CoupuresDuFranCfa.CalculerLeTotal(lignesDuComptage.Select(ligne => (ligne.Coupure, LireLaQuantite(ligne.ChampDeQuantite))));

    public string DetailDuComptage => string.Join(" ; ", lignesDuComptage
        .Where(ligne => LireLaQuantite(ligne.ChampDeQuantite) > 0)
        .Select(ligne => $"{LireLaQuantite(ligne.ChampDeQuantite)} × {ligne.Coupure} ({ligne.Nature})"));

    private StackPanel CreerUneCase(int coupure, string nature, ThemeDeLApplication theme)
    {
        TextBox champDeQuantite = FabriqueDeControles.ChampDeSaisie(theme);
        champDeQuantite.Width = 92;
        champDeQuantite.Text = "0";
        champDeQuantite.TextChanged += (expediteur, evenement) => texteDuTotal.Text = $"Total compté : {FormatsDAffichage.Montant(TotalCompte)}";
        lignesDuComptage.Add((coupure, nature, champDeQuantite));

        var caseDeLaCoupure = new StackPanel { Margin = new Thickness(0, 0, 12, 10) };
        caseDeLaCoupure.Children.Add(FabriqueDeControles.Texte($"{coupure:N0} ({nature})", 12, theme.TexteDiscret));
        caseDeLaCoupure.Children.Add(champDeQuantite);
        return caseDeLaCoupure;
    }

    private static int LireLaQuantite(TextBox champ) => FormatsDAffichage.LireUnEntier(champ.Text, out int quantite) && quantite > 0 ? quantite : 0;
}
