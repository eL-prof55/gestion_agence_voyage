namespace MboaTrip.Serveur.Fonctionnalites.Flotte;

public class DocumentDuBus
{
    public int Id { get; set; }
    public int BusId { get; set; }
    public Bus? Bus { get; set; }
    public string TypeDeDocument { get; set; } = "";
    public string Numero { get; set; } = "";
    public DateTime DateDeDelivrance { get; set; }
    public DateTime? DateDExpiration { get; set; }
    public DateTime DateDEnregistrement { get; set; }
}
