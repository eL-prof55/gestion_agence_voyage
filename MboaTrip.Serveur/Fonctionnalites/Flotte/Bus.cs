namespace MboaTrip.Serveur.Fonctionnalites.Flotte;

public class Bus
{
    public int Id { get; set; }
    public string Immatriculation { get; set; } = "";
    public string NumeroInterne { get; set; } = "";
    public string TypeDeBus { get; set; } = "";
    public int CapaciteReelle { get; set; }
    public string Marque { get; set; } = "";
    public string Modele { get; set; } = "";
    public int AnneeDeMiseEnService { get; set; }
    public int Kilometrage { get; set; }
    public string EtatMecanique { get; set; } = "";
    public string Statut { get; set; } = "";
    public string MotifDuStatut { get; set; } = "";
    public DateTime DateDuDernierChangementDeStatut { get; set; }
    public DateTime DateDAjout { get; set; }

    public List<DepenseDuBus> Depenses { get; set; } = [];
    public List<DocumentDuBus> Documents { get; set; } = [];
    public List<EntretienPlanifie> Entretiens { get; set; } = [];
}
