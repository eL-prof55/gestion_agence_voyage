using MboaTrip.Commun.Reparations;

namespace MboaTrip.Postes.Serveur;

public static class ClientDesReparations
{
    public static Task<ReponseDuServeur<List<InterventionAffichee>>> ListerLesInterventionsAsync()
        => ClientDuServeur.LireAsync<List<InterventionAffichee>>("api/reparations");

    public static Task<ReponseDuServeur<InterventionAffichee>> LireUneInterventionAsync(int identifiant)
        => ClientDuServeur.LireAsync<InterventionAffichee>($"api/reparations/{identifiant}");

    public static Task<string?> OuvrirUneInterventionAsync(DemandeDOuvertureDIntervention demande)
        => ClientDuServeur.EnvoyerAsync("api/reparations", demande);

    public static Task<string?> MettreAJourUneInterventionAsync(int identifiant, DemandeDeMiseAJourDIntervention demande)
        => ClientDuServeur.EnvoyerAsync($"api/reparations/{identifiant}", demande);

    public static Task<string?> AjouterUnePieceAsync(int identifiant, DemandeDePiece demande)
        => ClientDuServeur.EnvoyerAsync($"api/reparations/{identifiant}/pieces", demande);

    public static Task<string?> DeciderAsync(int identifiant, DemandeDeDecisionSurLIntervention demande)
        => ClientDuServeur.EnvoyerAsync($"api/reparations/{identifiant}/decision", demande);
}
