namespace MboaTrip.Serveur.Fonctionnalites.Personnel;

public class FicheDuPersonnel
{
    public int Id { get; set; }
    public int EmployeId { get; set; }
    public string CategorieDuPermis { get; set; } = "";
    public DateTime? DateDExpirationDuPermis { get; set; }
}
