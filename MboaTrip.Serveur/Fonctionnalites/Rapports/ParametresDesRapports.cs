namespace MboaTrip.Serveur.Fonctionnalites.Rapports;

public class ParametresDesRapports
{
    public ParametresDesRapports(IConfiguration configuration)
    {
        string heure = configuration["Rapports:HeureDuRapportJournalier"] ?? "21:30";
        HeureDuRapportJournalier = TimeSpan.TryParse(heure, out TimeSpan heureLue) ? heureLue : new TimeSpan(21, 30, 0);
        EnvoiAutomatiqueActive = configuration.GetValue("Rapports:EnvoiAutomatiqueActive", true);
        AgencyWatchAutomatique = configuration.GetValue("AgencyWatch:ActiveAutomatiquement", true);
        MinutesEntreDeuxVerifications = Math.Max(1, configuration.GetValue("AgencyWatch:MinutesEntreDeuxVerifications", 5));
        NomDeLAgence = configuration["Agence:Nom"] ?? "Touristique Express";
    }

    public TimeSpan HeureDuRapportJournalier { get; }
    public bool EnvoiAutomatiqueActive { get; }
    public bool AgencyWatchAutomatique { get; }
    public int MinutesEntreDeuxVerifications { get; }
    public string NomDeLAgence { get; }
}
