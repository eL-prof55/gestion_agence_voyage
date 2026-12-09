using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using MboaTrip.Commun.Gps;
using MboaTrip.Serveur.BaseDeDonnees;

namespace MboaTrip.Serveur.Fonctionnalites.Gps;

public class CalculateurDeRoute
{
    public const string SourceOpenStreetMap = "Route réelle OpenStreetMap (OSRM)";
    public const string SourceLigneDroite = "Tracé approximatif entre les villes (serveur sans Internet)";
    private const int NombreMaximumDePointsGardes = 1500;
    private const int JoursAvantDeRecalculerUneRoute = 90;

    private readonly BaseDeDonneesMboaTrip baseDeDonnees;
    private readonly IHttpClientFactory fabriqueDeClientsHttp;
    private readonly ILogger<CalculateurDeRoute> journal;
    private readonly string adresseDuServiceDeRoute;

    public CalculateurDeRoute(BaseDeDonneesMboaTrip baseDeDonnees, IHttpClientFactory fabriqueDeClientsHttp, ILogger<CalculateurDeRoute> journal, IConfiguration configuration)
    {
        this.baseDeDonnees = baseDeDonnees;
        this.fabriqueDeClientsHttp = fabriqueDeClientsHttp;
        this.journal = journal;
        adresseDuServiceDeRoute = (configuration["Gps:AdresseDuServiceDeRoute"] ?? "https://router.project-osrm.org").TrimEnd('/');
    }

    public async Task<(List<PointGps> Trace, double DistanceEnMetres, string Source)> CalculerLaRouteAsync(List<VilleSurLaRoute> villes)
    {
        string villesDuTrace = string.Join(" > ", villes.Select(ville => ville.Nom));
        DateTime limiteDeFraicheur = DateTime.Now.AddDays(-JoursAvantDeRecalculerUneRoute);
        TraceDUnTrajet? traceConnu = baseDeDonnees.TracesDesTrajets
            .FirstOrDefault(trace => trace.VillesDuTrace == villesDuTrace && trace.Source == SourceOpenStreetMap && trace.DateDeCalcul >= limiteDeFraicheur);
        if (traceConnu is not null)
            return (JsonSerializer.Deserialize<List<PointGps>>(traceConnu.PointsEnJson) ?? [], traceConnu.DistanceEnMetres, traceConnu.Source);

        (List<PointGps> Points, double Distance, double Duree)? routeReelle = await DemanderLaRouteAOsrmAsync(villes);
        if (routeReelle is null)
        {
            List<PointGps> ligneDroite = villes.Select(ville => new PointGps(ville.Latitude, ville.Longitude)).ToList();
            double distanceEnLigneDroite = CalculsGeographiques.CalculerLesKilometresCumules(ligneDroite)[^1] * 1000;
            return (ligneDroite, distanceEnLigneDroite, SourceLigneDroite);
        }

        List<PointGps> pointsGardes = AllegerLeTrace(routeReelle.Value.Points);
        TraceDUnTrajet? ancienTrace = baseDeDonnees.TracesDesTrajets.FirstOrDefault(trace => trace.VillesDuTrace == villesDuTrace);
        if (ancienTrace is not null)
            baseDeDonnees.TracesDesTrajets.Remove(ancienTrace);
        baseDeDonnees.TracesDesTrajets.Add(new TraceDUnTrajet
        {
            VillesDuTrace = villesDuTrace,
            PointsEnJson = JsonSerializer.Serialize(pointsGardes),
            DistanceEnMetres = routeReelle.Value.Distance,
            DureeEnSecondes = routeReelle.Value.Duree,
            Source = SourceOpenStreetMap,
            DateDeCalcul = DateTime.Now
        });
        baseDeDonnees.SaveChanges();
        return (pointsGardes, routeReelle.Value.Distance, SourceOpenStreetMap);
    }

    private async Task<(List<PointGps> Points, double Distance, double Duree)?> DemanderLaRouteAOsrmAsync(List<VilleSurLaRoute> villes)
    {
        string coordonnees = string.Join(";", villes.Select(ville =>
            $"{ville.Longitude.ToString(CultureInfo.InvariantCulture)},{ville.Latitude.ToString(CultureInfo.InvariantCulture)}"));
        string adresse = $"{adresseDuServiceDeRoute}/route/v1/driving/{coordonnees}?overview=full&geometries=geojson";
        try
        {
            HttpClient clientHttp = fabriqueDeClientsHttp.CreateClient("CalculDeRoute");
            clientHttp.Timeout = TimeSpan.FromSeconds(20);
            using var requete = new HttpRequestMessage(HttpMethod.Get, adresse);
            requete.Headers.UserAgent.ParseAdd("MboaTrip-TouristiqueExpress/1.0 (projet KEYCE)");
            using HttpResponseMessage reponse = await clientHttp.SendAsync(requete);
            if (!reponse.IsSuccessStatusCode)
            {
                journal.LogWarning("Le calcul de route a répondu {Code}.", (int)reponse.StatusCode);
                return null;
            }
            JsonNode? route = JsonNode.Parse(await reponse.Content.ReadAsStringAsync())?["routes"]?[0];
            JsonArray? points = route?["geometry"]?["coordinates"]?.AsArray();
            if (route is null || points is null || points.Count < 2)
                return null;
            List<PointGps> trace = points
                .Select(point => new PointGps(point![1]!.GetValue<double>(), point[0]!.GetValue<double>()))
                .ToList();
            return (trace, route["distance"]!.GetValue<double>(), route["duration"]!.GetValue<double>());
        }
        catch (Exception erreur) when (erreur is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException)
        {
            journal.LogWarning(erreur, "Calcul de route impossible : tracé approximatif utilisé.");
            return null;
        }
    }

    private static List<PointGps> AllegerLeTrace(List<PointGps> trace)
    {
        if (trace.Count <= NombreMaximumDePointsGardes)
            return trace;
        int pas = (int)Math.Ceiling(trace.Count / (double)NombreMaximumDePointsGardes);
        List<PointGps> pointsGardes = trace.Where((point, indice) => indice % pas == 0).ToList();
        if (pointsGardes[^1] != trace[^1])
            pointsGardes.Add(trace[^1]);
        return pointsGardes;
    }
}
