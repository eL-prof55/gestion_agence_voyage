namespace MboaTrip.Serveur.Fonctionnalites.Fidelite;

public class ReponseDeConsultationDeFidelite
{
public int ClientId { get; set; }
public string NumeroDeCarte { get; set; } = "";
public int NombreDePoints { get; set; }
public string Niveau { get; set; } = "Standard";
public bool EstActive { get; set; }
public decimal ValeurTotaleDesReductions { get; set; }
public DateTime DateDeCreation { get; set; }
}
