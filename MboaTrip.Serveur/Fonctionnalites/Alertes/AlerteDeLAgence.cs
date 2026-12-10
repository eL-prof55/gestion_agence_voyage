namespace MboaTrip.Serveur.Fonctionnalites.Alertes;

public class AlerteDeLAgence
{
    public int Id { get; set; }
    public DateTime DateEtHeure { get; set; }
    public string Niveau { get; set; } = "";
    public string Categorie { get; set; } = "";
    public string Titre { get; set; } = "";
    public string Message { get; set; } = "";
    public string CleDUnicite { get; set; } = "";
    public bool EstTraitee { get; set; }
    public string TraiteeParNom { get; set; } = "";
    public DateTime? DateDeTraitement { get; set; }
}
