using MboaTrip.Commun.Exports;

namespace MboaTrip.Postes.Serveur;

public static class ClientDesExports
{
    public static Task<ReponseDuServeur<List<LigneDeVente>>> ListerLesVentesDuJourAsync(DateTime jour)
        => ClientDuServeur.LireAsync<List<LigneDeVente>>($"api/exports/ventes?jour={jour:yyyy-MM-dd}");
}
