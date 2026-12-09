namespace MboaTrip.Serveur.Fonctionnalites.Personnel;

public class IncidentDuPersonnel
{
    public int Id { get; set; }
    public int EmployeId { get; set; }
    public DateTime DateDeLIncident { get; set; }
    public string TypeDIncident { get; set; } = "";
    public string Gravite { get; set; } = "";
    public string Description { get; set; } = "";
    public string EnregistreParNom { get; set; } = "";
    public DateTime DateDEnregistrement { get; set; }
}
