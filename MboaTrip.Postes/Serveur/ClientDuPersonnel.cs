using MboaTrip.Commun.Comptes;
using MboaTrip.Commun.Personnel;

namespace MboaTrip.Postes.Serveur;

public static class ClientDuPersonnel
{
    public static Task<ReponseDuServeur<List<CompteAffiche>>> ListerLesComptesAsync()
        => ClientDuServeur.LireAsync<List<CompteAffiche>>("api/comptes");

    public static Task<ReponseDuServeur<FicheDEmploye>> LireLaFicheDeLEmployeAsync(int identifiantDeLEmploye)
        => ClientDuServeur.LireAsync<FicheDEmploye>($"api/personnel/{identifiantDeLEmploye}");

    public static Task<string?> CreerUnCompteAsync(DemandeDeCompte demande)
        => ClientDuServeur.EnvoyerAsync("api/comptes", demande);

    public static Task<string?> ValiderUnCompteAsync(int identifiantDuCompte)
        => ClientDuServeur.EnvoyerAsync($"api/comptes/{identifiantDuCompte}/valider", new { });

    public static Task<string?> DesactiverUnCompteAsync(int identifiantDuCompte)
        => ClientDuServeur.EnvoyerAsync($"api/comptes/{identifiantDuCompte}/desactiver", new { });

    public static Task<string?> ReactiverUnCompteAsync(int identifiantDuCompte)
        => ClientDuServeur.EnvoyerAsync($"api/comptes/{identifiantDuCompte}/reactiver", new { });

    public static Task<string?> ReinitialiserLeMotDePasseAsync(int identifiantDuCompte, string motDePasseTemporaire)
        => ClientDuServeur.EnvoyerAsync($"api/comptes/{identifiantDuCompte}/reinitialiser-mot-de-passe", new DemandeDeReinitialisation(motDePasseTemporaire));

    public static Task<string?> MettreAJourLePermisAsync(int identifiantDeLEmploye, DemandeDePermis demande)
        => ClientDuServeur.EnvoyerAsync($"api/personnel/{identifiantDeLEmploye}/permis", demande);

    public static Task<string?> AjouterUnIncidentAsync(int identifiantDeLEmploye, DemandeDIncident demande)
        => ClientDuServeur.EnvoyerAsync($"api/personnel/{identifiantDeLEmploye}/incidents", demande);
}
