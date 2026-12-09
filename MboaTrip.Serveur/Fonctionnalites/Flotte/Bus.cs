using MboaTrip.Serveur.Fonctionnalites.Crud;

namespace MboaTrip.Serveur.Fonctionnalites.Flotte;

public class Bus : BaseEntity
{
public string Immatriculation { get; set; } = string.Empty;
public string Marque { get; set; } = string.Empty;
public string Modele { get; set; } = string.Empty;
public int NombreDePlaces { get; set; }
public int Annee { get; set; }
public string Etat { get; set; } = "Disponible";
public string? Description { get; set; }
}
