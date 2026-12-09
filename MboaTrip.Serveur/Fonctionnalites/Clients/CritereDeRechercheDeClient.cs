namespace MboaTrip.Serveur.Fonctionnalites.Clients;

public class CritereDeRechercheDeClient
{
public string? Recherche { get; set; }
public string? Telephone { get; set; }
public string? Email { get; set; }
public bool? EstActif { get; set; }
public int NumeroDePage { get; set; } = 1;
public int ElementsParPage { get; set; } = 20;
}
