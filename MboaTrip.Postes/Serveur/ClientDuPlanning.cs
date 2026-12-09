using MboaTrip.Commun.Planning;

namespace MboaTrip.Postes.Serveur;

public static class ClientDuPlanning
{
    private const string FormatDeDatePourLAdresse = "yyyy-MM-ddTHH:mm:ss";

    public static Task<ReponseDuServeur<List<MissionAffichee>>> LireLePlanningDeLaSemaineAsync(DateTime unJourDeLaSemaine)
        => ClientDuServeur.LireAsync<List<MissionAffichee>>($"api/planning/semaine?jour={unJourDeLaSemaine.ToString(FormatDeDatePourLAdresse)}");

    public static Task<ReponseDuServeur<List<ConflitDePlanning>>> DetecterLesConflitsAsync()
        => ClientDuServeur.LireAsync<List<ConflitDePlanning>>("api/planning/conflits");

    public static Task<ReponseDuServeur<MissionAffichee>> LireUneMissionAsync(int identifiantDeLaMission)
        => ClientDuServeur.LireAsync<MissionAffichee>($"api/planning/missions/{identifiantDeLaMission}");

    public static Task<ReponseDuServeur<List<MissionAffichee>>> LireMesMissionsAsync()
        => ClientDuServeur.LireAsync<List<MissionAffichee>>("api/planning/mes-missions");

    public static Task<ReponseDuServeur<SuggestionsDePlanning>> ProposerDesSuggestionsAsync(DateTime debut, DateTime fin, string typeDeBus)
        => ClientDuServeur.LireAsync<SuggestionsDePlanning>(
            $"api/planning/suggestions?debut={debut.ToString(FormatDeDatePourLAdresse)}&fin={fin.ToString(FormatDeDatePourLAdresse)}&typeDeBus={Uri.EscapeDataString(typeDeBus)}");

    public static Task<ReponseDuServeur<List<ProblemeDePlanning>>> VerifierUneMissionAsync(DemandeDeMission demande)
        => ClientDuServeur.EnvoyerEtLireAsync<DemandeDeMission, List<ProblemeDePlanning>>("api/planning/verifier", demande);

    public static Task<string?> ProgrammerUneMissionAsync(DemandeDeMission demande)
        => ClientDuServeur.EnvoyerAsync("api/planning/missions", demande);

    public static Task<string?> TerminerUneMissionAsync(int identifiantDeLaMission, DemandeDeFinDeMission demande)
        => ClientDuServeur.EnvoyerAsync($"api/planning/missions/{identifiantDeLaMission}/terminer", demande);

    public static Task<string?> AnnulerUneMissionAsync(int identifiantDeLaMission, DemandeDAnnulation demande)
        => ClientDuServeur.EnvoyerAsync($"api/planning/missions/{identifiantDeLaMission}/annuler", demande);
}
