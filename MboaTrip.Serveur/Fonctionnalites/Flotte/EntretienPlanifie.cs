namespace MboaTrip.Serveur.Fonctionnalites.Flotte;

public class EntretienPlanifie
{
    public int Id { get; set; }
    public int BusId { get; set; }
    public Bus? Bus { get; set; }
    public string TypeDEntretien { get; set; } = "";
    public DateTime DatePrevue { get; set; }
    public int? KilometragePrevu { get; set; }
    public bool EstEffectue { get; set; }
    public DateTime? DateEffectuee { get; set; }
    public string Remarque { get; set; } = "";
}
