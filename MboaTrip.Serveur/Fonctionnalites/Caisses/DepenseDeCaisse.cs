namespace MboaTrip.Serveur.Fonctionnalites.Caisses;

public class DepenseDeCaisse
{
    public int Id { get; set; }
    public int SessionDeCaisseId { get; set; }
    public SessionDeCaisse? SessionDeCaisse { get; set; }
    public DateTime DateEtHeure { get; set; }
    public string Categorie { get; set; } = "";
    public decimal Montant { get; set; }
    public string Motif { get; set; } = "";
    public string Beneficiaire { get; set; } = "";
    public string FichierDuRecu { get; set; } = "";
    public string EnregistreeParNom { get; set; } = "";
}
