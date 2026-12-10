using MboaTrip.Commun.Alertes;

namespace MboaTrip.Postes.Serveur;

public static class ClientDesAlertes
{
    public static Task<ReponseDuServeur<List<AlerteDeLAgenceAffichee>>> ListerLesAlertesAsync(bool seulementLesNonTraitees)
        => ClientDuServeur.LireAsync<List<AlerteDeLAgenceAffichee>>($"api/alertes?seulementLesNonTraitees={seulementLesNonTraitees}");

    public static Task<string?> MarquerCommeTraiteeAsync(int identifiantDeLAlerte)
        => ClientDuServeur.EnvoyerAsync($"api/alertes/{identifiantDeLAlerte}/traitee", new { });
}
