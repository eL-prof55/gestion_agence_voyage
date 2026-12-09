namespace MboaTrip.Serveur.Fonctionnalites.ActivityTrace;

public class OperationTracee
{
    public int Id { get; set; }
    public DateTime DateEtHeure { get; set; }
    public int IdentifiantDeLEmploye { get; set; }
    public string NomDeLEmploye { get; set; } = "";
    public string Role { get; set; } = "";
    public string NomDuPoste { get; set; } = "";
    public string Action { get; set; } = "";
    public string Detail { get; set; } = "";
}
