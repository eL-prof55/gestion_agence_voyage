using MboaTrip.Commun.Caisses;
using MboaTrip.Commun.Clients;

namespace MboaTrip.Postes.Serveur;

public static class ClientDesCaisses
{
    public static Task<ReponseDuServeur<EtatDesCaisses>> LireLEtatDesCaissesAsync()
        => ClientDuServeur.LireAsync<EtatDesCaisses>("api/caisses/etat");

    public static Task<string?> OuvrirUneCaisseAsync(DemandeDOuvertureDeCaisse demande)
        => ClientDuServeur.EnvoyerAsync("api/caisses/ouvrir", demande);

    public static Task<ReponseDuServeur<List<SessionDeCaisseAffichee>>> ListerLesSessionsAsync(int nombreDeJours)
        => ClientDuServeur.LireAsync<List<SessionDeCaisseAffichee>>($"api/caisses/sessions?jours={nombreDeJours}");

    public static Task<ReponseDuServeur<DetailDeLaSessionDeCaisse>> LireLeDetailDeLaSessionAsync(int identifiantDeLaSession)
        => ClientDuServeur.LireAsync<DetailDeLaSessionDeCaisse>($"api/caisses/sessions/{identifiantDeLaSession}");

    public static Task<string?> AjouterUneDepenseAsync(int identifiantDeLaSession, DemandeDeDepenseDeCaisse demande)
        => ClientDuServeur.EnvoyerAsync($"api/caisses/sessions/{identifiantDeLaSession}/depenses", demande);

    public static Task<ReponseDuServeur<ImageProtegee>> LireLeRecuAsync(int identifiantDeLaDepense)
        => ClientDuServeur.LireAsync<ImageProtegee>($"api/caisses/depenses/{identifiantDeLaDepense}/recu");

    public static Task<ReponseDuServeur<List<PersonneQuiPeutRecevoirLaRemise>>> ListerLesPersonnesDeRemiseAsync()
        => ClientDuServeur.LireAsync<List<PersonneQuiPeutRecevoirLaRemise>>("api/caisses/personnes-de-remise");

    public static Task<string?> CloturerUneCaisseAsync(int identifiantDeLaSession, DemandeDeClotureDeCaisse demande)
        => ClientDuServeur.EnvoyerAsync($"api/caisses/sessions/{identifiantDeLaSession}/cloturer", demande);

    public static Task<string?> ValiderLaRemiseAsync(int identifiantDeLaSession, DemandeDeValidationDeLaRemise demande)
        => ClientDuServeur.EnvoyerAsync($"api/caisses/sessions/{identifiantDeLaSession}/valider-la-remise", demande);
}
