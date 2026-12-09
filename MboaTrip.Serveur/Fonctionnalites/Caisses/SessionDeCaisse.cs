namespace MboaTrip.Serveur.Fonctionnalites.Caisses;

public class SessionDeCaisse
{
    public int Id { get; set; }
    public string NomDeLaCaisse { get; set; } = "";
    public int CaissiereId { get; set; }
    public string NomDeLaCaissiere { get; set; } = "";
    public string NomDuPoste { get; set; } = "";
    public DateTime Ouverture { get; set; }
    public decimal FondDeCaisse { get; set; }
    public string Statut { get; set; } = "";

    public DateTime? Cloture { get; set; }
    public decimal VentesEnEspeces { get; set; }
    public decimal VentesParMobileMoney { get; set; }
    public decimal VentesParVirement { get; set; }
    public decimal RemboursementsEnEspeces { get; set; }
    public decimal TotalDesDepenses { get; set; }
    public decimal EspecesTheoriques { get; set; }
    public decimal? EspecesComptees { get; set; }
    public decimal? Ecart { get; set; }
    public string DetailDuComptage { get; set; } = "";
    public string CompteDeDestination { get; set; } = "";
    public int? RemiseALEmployeId { get; set; }
    public string RemiseANom { get; set; } = "";
    public string Commentaire { get; set; } = "";

    public decimal? MontantRecuALaRemise { get; set; }
    public string ValideeParNom { get; set; } = "";
    public DateTime? DateDeValidation { get; set; }

    public List<DepenseDeCaisse> Depenses { get; set; } = [];
}
