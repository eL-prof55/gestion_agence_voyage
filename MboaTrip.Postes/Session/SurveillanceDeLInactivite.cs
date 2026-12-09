using System.Windows.Input;
using System.Windows.Threading;

namespace MboaTrip.Postes.Session;

public class SurveillanceDeLInactivite
{
    private readonly TimeSpan delaiAutorise;
    private readonly DispatcherTimer minuterieDeVerification = new() { Interval = TimeSpan.FromSeconds(15) };
    private DateTime derniereActivite = DateTime.Now;

    public event Action? QuandLeDelaiEstDepasse;

    public SurveillanceDeLInactivite(int minutesAutorisees)
    {
        delaiAutorise = TimeSpan.FromMinutes(minutesAutorisees);
        minuterieDeVerification.Tick += (expediteur, evenement) => VerifierLInactivite();
    }

    public void Demarrer()
    {
        derniereActivite = DateTime.Now;
        InputManager.Current.PreProcessInput += QuandLUtilisateurAgit;
        minuterieDeVerification.Start();
    }

    public void Arreter()
    {
        InputManager.Current.PreProcessInput -= QuandLUtilisateurAgit;
        minuterieDeVerification.Stop();
    }

    private void QuandLUtilisateurAgit(object expediteur, PreProcessInputEventArgs evenement)
    {
        if (evenement.StagingItem.Input is MouseButtonEventArgs or KeyboardEventArgs or MouseWheelEventArgs)
            derniereActivite = DateTime.Now;
    }

    private void VerifierLInactivite()
    {
        if (DateTime.Now - derniereActivite < delaiAutorise)
            return;
        Arreter();
        QuandLeDelaiEstDepasse?.Invoke();
    }
}
