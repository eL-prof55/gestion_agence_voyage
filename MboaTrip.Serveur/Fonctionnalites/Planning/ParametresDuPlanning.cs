namespace MboaTrip.Serveur.Fonctionnalites.Planning;

public class ParametresDuPlanning
{
    public ParametresDuPlanning(IConfiguration configuration)
    {
        HeuresDeReposMinimum = configuration.GetValue("Planning:HeuresDeReposMinimum", 10);
        HeuresDeMissionMaximumParSemaine = configuration.GetValue("Planning:HeuresDeMissionMaximumParSemaine", 56);
        JoursAvantExpirationDuPermisPourAlerter = configuration.GetValue("Planning:JoursAvantExpirationDuPermisPourAlerter", 30);
        DureeMaximumDUneMissionEnHeures = configuration.GetValue("Planning:DureeMaximumDUneMissionEnHeures", 20);
    }

    public int HeuresDeReposMinimum { get; }
    public int HeuresDeMissionMaximumParSemaine { get; }
    public int JoursAvantExpirationDuPermisPourAlerter { get; }
    public int DureeMaximumDUneMissionEnHeures { get; }

    public static DateTime DebutDeLaSemaine(DateTime date)
        => date.Date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
}
