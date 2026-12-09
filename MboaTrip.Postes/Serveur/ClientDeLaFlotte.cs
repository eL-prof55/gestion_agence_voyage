using MboaTrip.Commun.BusHealth;
using MboaTrip.Commun.Flotte;

namespace MboaTrip.Postes.Serveur;

public static class ClientDeLaFlotte
{
    public static Task<ReponseDuServeur<List<BusAffiche>>> ListerLesBusAsync()
        => ClientDuServeur.LireAsync<List<BusAffiche>>("api/bus");

    public static Task<ReponseDuServeur<DossierDuBus>> LireLeDossierDuBusAsync(int identifiantDuBus)
        => ClientDuServeur.LireAsync<DossierDuBus>($"api/bus/{identifiantDuBus}");

    public static Task<ReponseDuServeur<List<AlerteBusHealth>>> LireLesAlertesBusHealthAsync()
        => ClientDuServeur.LireAsync<List<AlerteBusHealth>>("api/bus-health");

    public static Task<string?> AjouterUnBusAsync(DemandeDeBus demande)
        => ClientDuServeur.EnvoyerAsync("api/bus", demande);

    public static Task<string?> MettreAJourLeBusAsync(int identifiantDuBus, DemandeDeMiseAJourDuBus demande)
        => ClientDuServeur.EnvoyerAsync($"api/bus/{identifiantDuBus}/mise-a-jour", demande);

    public static Task<string?> AjouterUneDepenseAsync(int identifiantDuBus, DemandeDeDepense demande)
        => ClientDuServeur.EnvoyerAsync($"api/bus/{identifiantDuBus}/depenses", demande);

    public static Task<string?> AjouterUnDocumentAsync(int identifiantDuBus, DemandeDeDocument demande)
        => ClientDuServeur.EnvoyerAsync($"api/bus/{identifiantDuBus}/documents", demande);

    public static Task<string?> PlanifierUnEntretienAsync(int identifiantDuBus, DemandeDEntretien demande)
        => ClientDuServeur.EnvoyerAsync($"api/bus/{identifiantDuBus}/entretiens", demande);

    public static Task<ReponseDuServeur<List<DepenseDeLaFlotte>>> ListerLesDepensesDeLaFlotteAsync(DateTime depuis)
        => ClientDuServeur.LireAsync<List<DepenseDeLaFlotte>>($"api/bus/depenses?depuis={depuis:yyyy-MM-dd}");

    public static Task<ReponseDuServeur<List<EntretienDeLaFlotte>>> ListerLesEntretiensDeLaFlotteAsync()
        => ClientDuServeur.LireAsync<List<EntretienDeLaFlotte>>("api/bus/entretiens");

    public static Task<string?> MarquerLEntretienCommeEffectueAsync(int identifiantDeLEntretien)
        => ClientDuServeur.EnvoyerAsync($"api/bus/entretiens/{identifiantDeLEntretien}/effectue", new { });
}
