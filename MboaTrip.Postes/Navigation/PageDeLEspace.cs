using System.Windows.Controls;
using MboaTrip.Postes.Apparence;

namespace MboaTrip.Postes.Navigation;

public abstract class PageDeLEspace : ContentControl
{
    protected PageDeLEspace(string titre, ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
    {
        Titre = titre;
        Theme = theme;
        Navigateur = navigateur;
    }

    public string Titre { get; }

    protected ThemeDeLApplication Theme { get; }

    protected NavigateurDeLEspace Navigateur { get; }

    public virtual Task ChargerAsync() => Task.CompletedTask;
}
