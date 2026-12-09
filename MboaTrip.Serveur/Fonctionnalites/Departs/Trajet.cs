namespace MboaTrip.Serveur.Fonctionnalites.Departs;

public class Trajet
{
    public const char SeparateurDesEscales = ';';

    public int Id { get; set; }
    public string VilleDeDepart { get; set; } = "";
    public string VilleDArrivee { get; set; } = "";
    public int DureeEstimeeEnMinutes { get; set; }
    public int DistanceEnKilometres { get; set; }
    public decimal TarifNormal { get; set; }
    public decimal TarifVip { get; set; }
    public string EscalesSepareesParDesPointsVirgules { get; set; } = "";
    public bool EstActif { get; set; } = true;

    public List<string> ListeDesEscales()
        => EscalesSepareesParDesPointsVirgules
            .Split(SeparateurDesEscales, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();
}
