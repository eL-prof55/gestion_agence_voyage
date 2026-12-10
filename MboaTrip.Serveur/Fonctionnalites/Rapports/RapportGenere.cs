namespace MboaTrip.Serveur.Fonctionnalites.Rapports;

public class RapportGenere
{
    public int Id { get; set; }
    public string TypeDeRapport { get; set; } = "";
    public DateTime Debut { get; set; }
    public DateTime Fin { get; set; }
    public DateTime DateDeGeneration { get; set; }
    public string GenerePar { get; set; } = "";
    public string NomDuFichier { get; set; } = "";
    public string FichierProtege { get; set; } = "";
    public bool EnvoyeParEmail { get; set; }
    public string ErreurDEnvoi { get; set; } = "";
    public string Resume { get; set; } = "";
}
