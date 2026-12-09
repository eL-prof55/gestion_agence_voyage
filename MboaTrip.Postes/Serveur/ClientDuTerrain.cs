using MboaTrip.Commun.Terrain;

namespace MboaTrip.Postes.Serveur;

public static class ClientDuTerrain
{
    public static Task<ReponseDuServeur<List<BusSimple>>> ListerLesBusAsync()
        => ClientDuServeur.LireAsync<List<BusSimple>>("api/terrain/bus");

    public static Task<string?> SignalerAsync(DemandeDeSignalement demande)
        => ClientDuServeur.EnvoyerAsync("api/terrain/signalements", demande);

    public static Task<ReponseDuServeur<List<SignalementAffiche>>> ListerLesSignalementsAsync()
        => ClientDuServeur.LireAsync<List<SignalementAffiche>>("api/terrain/signalements");

    public static Task<string?> PrendreEnChargeAsync(int identifiantDuSignalement)
        => ClientDuServeur.EnvoyerAsync($"api/terrain/signalements/{identifiantDuSignalement}/prendre-en-charge", new { });

    public static Task<string?> ResoudreAsync(int identifiantDuSignalement, DemandeDeResolution demande)
        => ClientDuServeur.EnvoyerAsync($"api/terrain/signalements/{identifiantDuSignalement}/resoudre", demande);

    public static Task<ReponseDuServeur<List<ReparateurJoignable>>> ListerLesReparateursJoignablesAsync()
        => ClientDuServeur.LireAsync<List<ReparateurJoignable>>("api/terrain/reparateurs");

    public static Task<ReponseDuServeur<List<MissionDuJour>>> ListerMesMissionsDuJourAsync()
        => ClientDuServeur.LireAsync<List<MissionDuJour>>("api/terrain/mes-missions-du-jour");

    public static Task<string?> EnregistrerUnControleAsync(DemandeDeControleAvantDepart demande)
        => ClientDuServeur.EnvoyerAsync("api/terrain/controles", demande);
}
