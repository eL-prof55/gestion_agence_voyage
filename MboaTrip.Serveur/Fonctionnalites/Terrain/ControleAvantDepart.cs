namespace MboaTrip.Serveur.Fonctionnalites.Terrain;

public class ControleAvantDepart
{
    public int Id { get; set; }
    public DateTime DateEtHeure { get; set; }
    public int MissionId { get; set; }
    public int BusId { get; set; }
    public string NumeroInterneDuBus { get; set; } = "";
    public int HotesseId { get; set; }
    public string NomDeLHotesse { get; set; } = "";
    public int NombreDePointsNonConformes { get; set; }
    public string PointsNonConformes { get; set; } = "";
    public decimal CoutDuLavage { get; set; }
    public string Remarque { get; set; } = "";
}
