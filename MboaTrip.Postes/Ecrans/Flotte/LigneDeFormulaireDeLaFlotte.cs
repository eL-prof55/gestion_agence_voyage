using System.Windows;
using System.Windows.Controls;
using MboaTrip.Postes.Apparence;

namespace MboaTrip.Postes.Ecrans.Flotte;

public static class LigneDeFormulaireDeLaFlotte
{
    public static Grid Creer(ThemeDeLApplication theme, params (string Etiquette, Control Champ, double Proportion)[] champs)
    {
        var ligne = new Grid();
        for (int position = 0; position < champs.Length; position++)
        {
            ligne.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(champs[position].Proportion, GridUnitType.Star) });
            StackPanel blocDuChamp = FabriqueDeControles.ChampAvecEtiquette(champs[position].Etiquette, champs[position].Champ, theme);
            blocDuChamp.Margin = new Thickness(0, 0, position < champs.Length - 1 ? 10 : 0, 0);
            blocDuChamp.VerticalAlignment = VerticalAlignment.Bottom;
            Grid.SetColumn(blocDuChamp, position);
            ligne.Children.Add(blocDuChamp);
        }
        return ligne;
    }
}
