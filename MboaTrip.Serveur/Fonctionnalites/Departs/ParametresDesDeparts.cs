namespace MboaTrip.Serveur.Fonctionnalites.Departs;

public class ParametresDesDeparts
{
    public ParametresDesDeparts(IConfiguration configuration)
    {
        MinutesDeFermetureDesReservations = configuration.GetValue("Departs:MinutesDeFermetureDesReservations", 30);
    }

    public int MinutesDeFermetureDesReservations { get; }
}
