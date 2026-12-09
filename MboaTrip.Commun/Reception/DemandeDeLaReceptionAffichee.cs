namespace MboaTrip.Commun.Reception;

public class DemandeDeLaReceptionAffichee
{
    public int Id { get; set; }
    public string TypeDeDemande { get; set; } = "";
    public string NomDuClient { get; set; } = "";
    public string TelephoneDuClient { get; set; } = "";
    public string NumeroDuBillet { get; set; } = "";
    public string Sujet { get; set; } = "";
    public string Description { get; set; } = "";
    public string Priorite { get; set; } = "";
    public string Statut { get; set; } = "";
    public string Reponse { get; set; } = "";
    public string EnregistreeParNom { get; set; } = "";
    public string TraiteeParNom { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
