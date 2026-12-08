namespace MboaTrip.Serveur.Fonctionnalites.Securite;

public class DoubleAuthentification
{
    public int Id { get; set; }
    public int EmployeId { get; set; }
    public string SecretChiffre { get; set; } = "";
    public bool EstActivee { get; set; }
    public DateTime? DateDActivation { get; set; }
    public long DernierPasUtilise { get; set; }
}
