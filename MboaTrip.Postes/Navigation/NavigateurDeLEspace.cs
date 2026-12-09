using System.Windows.Controls;

namespace MboaTrip.Postes.Navigation;

public class NavigateurDeLEspace
{
    private readonly ContentControl zoneDAffichage;
    private readonly Stack<PageDeLEspace> pagesPrecedentes = new();

    public NavigateurDeLEspace(ContentControl zoneDAffichage) => this.zoneDAffichage = zoneDAffichage;

    public PageDeLEspace? PageActuelle { get; private set; }

    public bool PeutRevenirALaPagePrecedente => pagesPrecedentes.Count > 0;

    public event Action? QuandLaPageChange;

    public async Task OuvrirLaPageAsync(PageDeLEspace nouvellePage)
    {
        if (PageActuelle is not null)
            pagesPrecedentes.Push(PageActuelle);
        await AfficherAsync(nouvellePage);
    }

    public async Task<bool> RevenirALaPagePrecedenteAsync()
    {
        if (!PeutRevenirALaPagePrecedente)
            return false;
        await AfficherAsync(pagesPrecedentes.Pop());
        return true;
    }

    private async Task AfficherAsync(PageDeLEspace page)
    {
        PageActuelle = page;
        zoneDAffichage.Content = page;
        QuandLaPageChange?.Invoke();
        await page.ChargerAsync();
    }
}
