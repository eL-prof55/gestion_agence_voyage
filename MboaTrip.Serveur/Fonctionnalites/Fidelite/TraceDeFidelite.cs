using MboaTrip.Serveur.Fonctionnalites.Crud;

namespace MboaTrip.Serveur.Fonctionnalites.Fidelite;

public class TraceDeFidelite : BaseEntity
{
public int ClientId { get; set; }
public int CarteDeFideliteId { get; set; }
public string TypeOperation { get; set; } = "";
public int Points { get; set; }
public string Description { get; set; } = "";
public DateTime DateOperation { get; set; } = DateTime.UtcNow;
}
