using MboaTrip.Commun.Reception;

namespace MboaTrip.Postes.Serveur;

public static class ClientDesDemandesDeLaReception
{
    public static Task<ReponseDuServeur<List<DemandeDeLaReceptionAffichee>>> ListerLesDemandesAsync()
        => ClientDuServeur.LireAsync<List<DemandeDeLaReceptionAffichee>>("api/reception/demandes");

    public static Task<string?> CreerUneDemandeAsync(DemandeDeLaReceptionAffichee demande)
        => ClientDuServeur.EnvoyerAsync("api/reception/demandes", demande);

    public static Task<string?> ModifierUneDemandeAsync(int identifiant, DemandeDeLaReceptionAffichee demande)
        => ClientDuServeur.EnvoyerAsync($"api/reception/demandes/{identifiant}", demande);

    public static Task<string?> SupprimerUneDemandeAsync(int identifiant)
        => ClientDuServeur.EnvoyerAsync($"api/reception/demandes/{identifiant}/supprimer", new { });
}
