namespace MboaTrip.Serveur.Fonctionnalites.Clients;

public class ReponseDeRechercheDeClient
{
public int Id { get; set; }
public string Nom { get; set; } = "";
public string Prenom { get; set; } = "";
public string Telephone { get; set; } = "";
public string? Email { get; set; }
public bool EstActif { get; set; }
public DateTime DateDeCreation { get; set; }
}
