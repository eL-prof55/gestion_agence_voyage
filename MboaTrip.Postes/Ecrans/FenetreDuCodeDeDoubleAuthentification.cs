using System.Windows;
using System.Windows.Controls;
using MboaTrip.Postes.Apparence;

namespace MboaTrip.Postes.Ecrans;

public class FenetreDuCodeDeDoubleAuthentification : Window
{
    private readonly ThemeDeLApplication theme = ThemeDeLApplication.VertForet;
    private readonly TextBox champDuCode;

    public string CodeSaisi => champDuCode.Text.Trim();

    private FenetreDuCodeDeDoubleAuthentification(string message)
    {
        Title = "MboaTrip · Double authentification";
        Width = 460;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = theme.FondDuMenu;

        champDuCode = FabriqueDeControles.ChampDeSaisie(theme);
        champDuCode.MaxLength = 6;

        var contenu = new StackPanel { Margin = new Thickness(28) };
        contenu.Children.Add(FabriqueDeControles.Texte("Code de sécurité", 22, theme.Texte, enGras: true));
        TextBlock explication = FabriqueDeControles.Texte(
            message.Length > 0 ? message : "Saisissez le code à 6 chiffres affiché dans votre application d'authentification.",
            14, theme.TexteDiscret);
        explication.TextWrapping = TextWrapping.Wrap;
        explication.Margin = new Thickness(0, 6, 0, 16);
        contenu.Children.Add(explication);
        contenu.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Code à 6 chiffres", champDuCode, theme));

        var boutons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        Button boutonAnnuler = FabriqueDeControles.Bouton("Annuler", theme, estPrincipal: false);
        boutonAnnuler.IsCancel = true;
        boutons.Children.Add(boutonAnnuler);
        Button boutonValider = FabriqueDeControles.Bouton("Valider", theme, estPrincipal: true);
        boutonValider.IsDefault = true;
        boutonValider.Margin = new Thickness(10, 0, 0, 0);
        boutonValider.Click += (expediteur, evenement) =>
        {
            if (CodeSaisi.Length > 0)
                DialogResult = true;
        };
        boutons.Children.Add(boutonValider);
        contenu.Children.Add(boutons);

        Content = contenu;
        Loaded += (expediteur, evenement) => champDuCode.Focus();
    }

    public static string? Demander(Window proprietaire, string message)
    {
        var fenetre = new FenetreDuCodeDeDoubleAuthentification(message) { Owner = proprietaire };
        return fenetre.ShowDialog() == true ? fenetre.CodeSaisi : null;
    }
}
