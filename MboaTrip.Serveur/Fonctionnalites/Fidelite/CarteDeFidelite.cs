using MboaTrip.Serveur.Fonctionnalites.Crud;

namespace MboaTrip.Serveur.Fonctionnalites.Fidelite;

public class CarteDeFidelite : BaseEntity
{
public int ClientId { get; set; }
public string Numero { get; set; } = "";
public string DelivreeParNom { get; set; } = "";
public int NombreDePoints { get; set; }
public string Niveau { get; set; } = "Standard";
public DateTime DateDeCreation { get; set; } = DateTime.UtcNow;
public bool EstActive { get; set; } = true;
}
