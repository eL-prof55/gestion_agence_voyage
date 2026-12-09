using MboaTrip.Commun.Gps;

namespace MboaTrip.Postes.Serveur;

public static class ClientDuGps
{
    public static Task<ReponseDuServeur<List<BusSurLaCarte>>> ListerLesBusSurLaCarteAsync()
        => ClientDuServeur.LireAsync<List<BusSurLaCarte>>("api/gps/carte");

    public static Task<ReponseDuServeur<List<PointDuTrajet>>> LireLeTrajetAsync(int identifiantDeLaMission)
        => ClientDuServeur.LireAsync<List<PointDuTrajet>>($"api/gps/missions/{identifiantDeLaMission}/trajet");

    public static Task<ReponseDuServeur<List<VoyageAVenir>>> ListerLesVoyagesAsync()
        => ClientDuServeur.LireAsync<List<VoyageAVenir>>("api/gps/voyages");

    public static Task<ReponseDuServeur<ItineraireDuVoyage>> LireLItineraireAsync(int identifiantDeLaMission)
        => ClientDuServeur.LireAsync<ItineraireDuVoyage>($"api/gps/voyages/{identifiantDeLaMission}/itineraire");

    public static Task<ReponseDuServeur<ReponseALEnvoiDesPositions>> EnvoyerDesPositionsAsync(LotDePositions lot)
        => ClientDuServeur.EnvoyerEtLireAsync<LotDePositions, ReponseALEnvoiDesPositions>("api/gps/positions", lot);

    public static Task<ReponseDuServeur<List<ZoneDeVitesseAffichee>>> ListerLesZonesAsync()
        => ClientDuServeur.LireAsync<List<ZoneDeVitesseAffichee>>("api/gps/zones");

    public static Task<string?> CreerUneZoneAsync(ZoneDeVitesseAffichee zone)
        => ClientDuServeur.EnvoyerAsync("api/gps/zones", zone);

    public static Task<string?> ModifierUneZoneAsync(int identifiant, ZoneDeVitesseAffichee zone)
        => ClientDuServeur.EnvoyerAsync($"api/gps/zones/{identifiant}", zone);

    public static Task<string?> SupprimerUneZoneAsync(int identifiant)
        => ClientDuServeur.EnvoyerAsync($"api/gps/zones/{identifiant}/supprimer", new { });
}
