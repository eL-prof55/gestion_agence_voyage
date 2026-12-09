using MboaTrip.Serveur.Fonctionnalites.Planning;

namespace MboaTrip.Serveur.Fonctionnalites.Departs;

public class Depart
{
    public int Id { get; set; }
    public string NumeroDuDepart { get; set; } = "";
    public int TrajetId { get; set; }
    public Trajet? Trajet { get; set; }
    public int MissionId { get; set; }
    public Mission? Mission { get; set; }
    public decimal TarifNormal { get; set; }
    public decimal TarifVip { get; set; }
    public string Etat { get; set; } = "";
    public string MotifDAnnulation { get; set; } = "";
    public int MinutesDeFermetureDesReservations { get; set; }
    public int CreeParId { get; set; }
    public DateTime DateDeCreation { get; set; }

    public DateTime HeureDeFermetureDesReservations
        => (Mission?.Debut ?? DateTime.MinValue).AddMinutes(-MinutesDeFermetureDesReservations);
}
