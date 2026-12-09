namespace MboaTrip.Serveur.Fonctionnalites.Billets;

public class ResultatDeVerificationDeBillet
{
public bool EstValide { get; set; }
public string Message { get; set; } = "";
public string NumeroDeBillet { get; set; } = "";
public string NomDuPassager { get; set; } = "";
public string NumeroDeSiege { get; set; } = "";
public DateTime? DateDeVerification { get; set; }
}
