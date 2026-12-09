using MboaTrip.Serveur.Fonctionnalites.Comptes;
using MboaTrip.Serveur.Fonctionnalites.Flotte;

namespace MboaTrip.Serveur.Fonctionnalites.Planning;

public class Mission
{
    public int Id { get; set; }
    public string VilleDeDepart { get; set; } = "";
    public string VilleDArrivee { get; set; } = "";
    public DateTime Debut { get; set; }
    public DateTime FinPrevue { get; set; }
    public int BusId { get; set; }
    public Bus? Bus { get; set; }
    public int ChauffeurId { get; set; }
    public Employe? Chauffeur { get; set; }
    public int? HotesseId { get; set; }
    public Employe? Hotesse { get; set; }
    public string Statut { get; set; } = "";
    public int? Note { get; set; }
    public string Commentaire { get; set; } = "";
    public string MotifDAnnulation { get; set; } = "";
    public int ProgrammeeParId { get; set; }
    public DateTime DateDeProgrammation { get; set; }
    public DateTime? DateDeCloture { get; set; }

    public double DureeEnHeures => (FinPrevue - Debut).TotalHours;

    public bool ChevaucheLaPeriode(DateTime debutDeLaPeriode, DateTime finDeLaPeriode)
        => Debut < finDeLaPeriode && debutDeLaPeriode < FinPrevue;
}
