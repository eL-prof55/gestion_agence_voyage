namespace MboaTrip.Serveur.Fonctionnalites.Comptes;

public class Employe
{
    public int Id { get; set; }
    public string Identifiant { get; set; } = "";
    public string Nom { get; set; } = "";
    public string Prenom { get; set; } = "";
    public string Telephone { get; set; } = "";
    public string Role { get; set; } = "";
    public string Statut { get; set; } = "";
    public string EmpreinteDuMotDePasse { get; set; } = "";
    public bool DoitChangerSonMotDePasse { get; set; }
    public string NumeroDuPermis { get; set; } = "";
    public int NombreDEchecsConsecutifs { get; set; }
    public DateTime? BloqueJusquA { get; set; }
    public DateTime DateDeCreation { get; set; }
    public DateTime? DateDeDerniereConnexion { get; set; }
    public int? ValideParLAdministrateurId { get; set; }

    public string NomComplet => $"{Prenom} {Nom}".Trim();
}
