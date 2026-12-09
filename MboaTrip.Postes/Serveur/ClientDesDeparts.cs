using MboaTrip.Commun.Departs;

namespace MboaTrip.Postes.Serveur;

public static class ClientDesDeparts
{
    public static Task<ReponseDuServeur<List<TrajetAffiche>>> ListerLesTrajetsAsync(bool seulementActifs)
        => ClientDuServeur.LireAsync<List<TrajetAffiche>>($"api/trajets?seulementActifs={seulementActifs.ToString().ToLowerInvariant()}");

    public static Task<string?> AjouterUnTrajetAsync(DemandeDeTrajet demande)
        => ClientDuServeur.EnvoyerAsync("api/trajets", demande);

    public static Task<string?> ModifierUnTrajetAsync(int identifiantDuTrajet, DemandeDeTrajet demande)
        => ClientDuServeur.EnvoyerAsync($"api/trajets/{identifiantDuTrajet}", demande);

    public static Task<ReponseDuServeur<List<DepartAffiche>>> ListerLesDepartsDuJourAsync(DateTime jour)
        => ClientDuServeur.LireAsync<List<DepartAffiche>>($"api/departs/jour?jour={jour:yyyy-MM-dd}");

    public static Task<ReponseDuServeur<List<DepartAffiche>>> ListerLesDepartsAVenirAsync(int? trajetId)
        => ClientDuServeur.LireAsync<List<DepartAffiche>>(trajetId is null ? "api/departs/a-venir" : $"api/departs/a-venir?trajetId={trajetId}");

    public static Task<ReponseDuServeur<DetailDuDepart>> LireLeDetailDuDepartAsync(int identifiantDuDepart)
        => ClientDuServeur.LireAsync<DetailDuDepart>($"api/departs/{identifiantDuDepart}");

    public static Task<ReponseDuServeur<ResultatDeCreationDeDepart>> CreerUnDepartAsync(DemandeDeDepart demande)
        => ClientDuServeur.EnvoyerEtLireAsync<DemandeDeDepart, ResultatDeCreationDeDepart>("api/departs", demande);

    public static Task<string?> ChangerLEtatDuDepartAsync(int identifiantDuDepart, DemandeDeChangementDEtat demande)
        => ClientDuServeur.EnvoyerAsync($"api/departs/{identifiantDuDepart}/etat", demande);
}
