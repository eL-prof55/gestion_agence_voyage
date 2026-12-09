namespace MboaTrip.Serveur.Fonctionnalites.BusHealth;

public static class ReglesBusHealth
{
    public const int JoursAvantExpirationPourAlerter = 30;
    public const int JoursAvantEntretienPourAlerter = 7;
    public const int KilometresAvantEntretienPourAlerter = 500;
    public const int JoursDImmobilisationAvantAlerteCritique = 7;
    public const int JoursDeDepensesRecentesAControler = 30;
    public const int JoursDHistoriquePourComparer = 180;
    public const int NombreMinimumDeDepensesPourComparer = 3;
    public const decimal MultiplicateurDeDepenseAnormale = 2.5m;
}
