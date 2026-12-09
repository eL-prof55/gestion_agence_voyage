using MboaTrip.Serveur.Fonctionnalites.Crud;

namespace MboaTrip.Serveur.Fonctionnalites.Flotte;

public class Bus : BaseEntity
{
public string Immatriculation { get; set; } = "";
public string NumeroInterne { get; set; } = "";
public string TypeDeBus { get; set; } = "";
public string Marque { get; set; } = "";
public string Modele { get; set; } = "";
public string EtatMecanique { get; set; } = "Bon";
public string Statut { get; set; } = "Disponible";
public string MotifDuStatut { get; set; } = "";
}