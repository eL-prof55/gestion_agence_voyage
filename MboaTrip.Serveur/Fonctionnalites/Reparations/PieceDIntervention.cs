namespace MboaTrip.Serveur.Fonctionnalites.Reparations;

public class PieceDIntervention
{
    public int Id { get; set; }
    public int InterventionDeReparationId { get; set; }
    public string NomDeLaPiece { get; set; } = "";
    public int Quantite { get; set; }
    public decimal PrixUnitaire { get; set; }
    public string Fournisseur { get; set; } = "";
    public string AjouteeParNom { get; set; } = "";
    public DateTime DateDAjout { get; set; }
}
