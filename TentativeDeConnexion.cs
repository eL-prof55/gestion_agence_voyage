namespace MboaTrip.Serveur.Fonctionnalites.Connexion;

public class TentativeDeConnexion
{
    public int Id { get; set; }
    public DateTime DateEtHeure { get; set; }
    public string IdentifiantSaisi { get; set; } = "";
    public bool Reussie { get; set; }
    public string NomDuPoste { get; set; } = "";
    public string AdresseIp { get; set; } = "";
}
