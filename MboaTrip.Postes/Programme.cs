using System.Windows;
using MboaTrip.Postes.Ecrans;
using MboaTrip.Postes.Session;

namespace MboaTrip.Postes;

public static class Programme
{
    [STAThread]
    public static void Main()
    {
        var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        application.Startup += (expediteur, evenement) =>
        {
            LancerLeParcoursDeLEmploye();
            application.Shutdown();
        };
        application.Run();
    }

    private static void LancerLeParcoursDeLEmploye()
    {
        while (true)
        {
            var fenetreDeConnexion = new FenetreDeConnexion();
            if (fenetreDeConnexion.ShowDialog() != true)
                return;

            if (fenetreDeConnexion.DoitChangerSonMotDePasse && new FenetreDeChangementDuMotDePasse(estObligatoire: true).ShowDialog() != true)
            {
                SessionDuPoste.Fermer();
                continue;
            }

            var fenetreDuChoixDeLEspace = new FenetreDuChoixDeLEspace();
            fenetreDuChoixDeLEspace.ShowDialog();
            SessionDuPoste.Fermer();

            if (!fenetreDuChoixDeLEspace.LEmployeVeutSeReconnecter)
                return;
        }
    }
}
