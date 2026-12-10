namespace MboaTrip.Serveur.Fonctionnalites.Fidelite;

public class ReponseHistoriqueFidelite
{
public bool Succes { get; set; }
public string Message { get; set; } = string.Empty;
public int ClientId { get; set; }
public int NombreTotal { get; set; }
public int Page { get; set; }
public int TaillePage { get; set; }
public List<TraceDeFidelite> Operations { get; set; } = new();
}
