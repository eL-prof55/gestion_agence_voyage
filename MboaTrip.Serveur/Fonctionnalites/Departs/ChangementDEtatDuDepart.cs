namespace MboaTrip.Serveur.Fonctionnalites.Departs;

public class ChangementDEtatDuDepart
{
    public int Id { get; set; }
    public int DepartId { get; set; }
    public DateTime DateEtHeure { get; set; }
    public string AncienEtat { get; set; } = "";
    public string NouvelEtat { get; set; } = "";
    public string ParNom { get; set; } = "";
    public string Commentaire { get; set; } = "";
}
