namespace MboaTrip.Serveur.Fonctionnalites.Sauvegardes;

public class SauvegardeEffectuee
{
    public int Id { get; set; }
    public DateTime DateEtHeure { get; set; }
    public string NomDuFichier { get; set; } = "";
    public long TailleEnOctets { get; set; }
    public string Declencheur { get; set; } = "";
    public bool EstReussie { get; set; }
    public string Erreur { get; set; } = "";
}
