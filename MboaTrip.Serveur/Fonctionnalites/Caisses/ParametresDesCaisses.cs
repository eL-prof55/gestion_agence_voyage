namespace MboaTrip.Serveur.Fonctionnalites.Caisses;

public class ParametresDesCaisses
{
    public ParametresDesCaisses(IConfiguration configuration)
    {
        EcartTolere = configuration.GetValue("Caisses:EcartTolereEnFcfa", 500m);
        EcartCritique = configuration.GetValue("Caisses:EcartCritiqueEnFcfa", 5000m);
        FondDeCaisseMaximum = configuration.GetValue("Caisses:FondDeCaisseMaximumEnFcfa", 200000m);
        MontantAPartirDuquelLeRecuEstObligatoire = configuration.GetValue("Caisses:RecuObligatoireAPartirDeFcfa", 2000m);
    }

    public decimal EcartTolere { get; }
    public decimal EcartCritique { get; }
    public decimal FondDeCaisseMaximum { get; }
    public decimal MontantAPartirDuquelLeRecuEstObligatoire { get; }
}
