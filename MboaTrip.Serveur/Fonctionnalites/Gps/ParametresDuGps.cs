namespace MboaTrip.Serveur.Fonctionnalites.Gps;

public class ParametresDuGps
{
    public ParametresDuGps(IConfiguration configuration)
    {
        VitesseHorsAgglomerationEnKmH = configuration.GetValue("Gps:VitesseHorsAgglomerationEnKmH", 90);
        ToleranceEnKmH = configuration.GetValue("Gps:ToleranceEnKmH", 10);
        IntervalleDEnvoiEnSecondes = configuration.GetValue("Gps:IntervalleDEnvoiEnSecondes", 15);
        MinutesSansPositionAvantAlerte = configuration.GetValue("Gps:MinutesSansPositionAvantAlerte", 20);
        JoursDeConservationDesPositions = configuration.GetValue("Gps:JoursDeConservationDesPositions", 60);
    }

    public int VitesseHorsAgglomerationEnKmH { get; }
    public int ToleranceEnKmH { get; }
    public int IntervalleDEnvoiEnSecondes { get; }
    public int MinutesSansPositionAvantAlerte { get; }
    public int JoursDeConservationDesPositions { get; }
}
