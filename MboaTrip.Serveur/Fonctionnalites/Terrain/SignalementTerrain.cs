namespace MboaTrip.Serveur.Fonctionnalites.Terrain;

public class SignalementTerrain
{
    public int Id { get; set; }
    public DateTime DateEtHeure { get; set; }
    public string TypeDeSignalement { get; set; } = "";
    public bool EstUneUrgence { get; set; }
    public int? BusId { get; set; }
    public string NumeroInterneDuBus { get; set; } = "";
    public int? MissionId { get; set; }
    public string Trajet { get; set; } = "";
    public string Lieu { get; set; } = "";
    public string Description { get; set; } = "";
    public int SignaleParId { get; set; }
    public string SignaleParNom { get; set; } = "";
    public string RoleDuSignaleur { get; set; } = "";
    public string Statut { get; set; } = "";
    public string PrisEnChargeParNom { get; set; } = "";
    public string Resolution { get; set; } = "";
    public DateTime? DateDeResolution { get; set; }
    public int? InterventionId { get; set; }
}
