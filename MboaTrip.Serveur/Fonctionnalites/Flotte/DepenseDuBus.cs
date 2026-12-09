namespace MboaTrip.Serveur.Fonctionnalites.Flotte;

public class DepenseDuBus
{
    public int Id { get; set; }
    public int BusId { get; set; }
    public Bus? Bus { get; set; }
    public string Categorie { get; set; } = "";
    public decimal Montant { get; set; }
    public DateTime DateDeLaDepense { get; set; }
    public string Description { get; set; } = "";
    public int? KilometrageAuCompteur { get; set; }
    public int EnregistreeParId { get; set; }
    public string EnregistreeParNom { get; set; } = "";
    public DateTime DateDEnregistrement { get; set; }
}
