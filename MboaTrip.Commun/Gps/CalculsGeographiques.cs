namespace MboaTrip.Commun.Gps;

public static class CalculsGeographiques
{
    private const double RayonDeLaTerreEnMetres = 6_371_000;

    public static double DistanceEnMetres(double latitude1, double longitude1, double latitude2, double longitude2)
    {
        double ecartDeLatitude = EnRadians(latitude2 - latitude1);
        double ecartDeLongitude = EnRadians(longitude2 - longitude1);
        double a = Math.Sin(ecartDeLatitude / 2) * Math.Sin(ecartDeLatitude / 2)
                   + Math.Cos(EnRadians(latitude1)) * Math.Cos(EnRadians(latitude2)) * Math.Sin(ecartDeLongitude / 2) * Math.Sin(ecartDeLongitude / 2);
        return RayonDeLaTerreEnMetres * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    public static (int VitesseLimite, ZoneDeVitesseAffichee? Zone) TrouverLaVitesseLimite(
        double latitude, double longitude, IEnumerable<ZoneDeVitesseAffichee> zones, int vitesseHorsAgglomeration)
    {
        ZoneDeVitesseAffichee? zoneLaPlusStricte = zones
            .Where(zone => DistanceEnMetres(latitude, longitude, zone.Latitude, zone.Longitude) <= zone.RayonEnMetres)
            .OrderBy(zone => zone.VitesseLimiteEnKmH)
            .FirstOrDefault();
        return zoneLaPlusStricte is null
            ? (vitesseHorsAgglomeration, null)
            : (Math.Min(zoneLaPlusStricte.VitesseLimiteEnKmH, vitesseHorsAgglomeration), zoneLaPlusStricte);
    }

    public static (ZoneDeVitesseAffichee Zone, double DistanceEnMetres)? TrouverLaZoneQuiApproche(
        double latitude, double longitude, IEnumerable<ZoneDeVitesseAffichee> zones, double distanceDAvertissementEnMetres)
        => zones
            .Select(zone => (Zone: zone, Distance: DistanceEnMetres(latitude, longitude, zone.Latitude, zone.Longitude) - zone.RayonEnMetres))
            .Where(ligne => ligne.Distance > 0 && ligne.Distance <= distanceDAvertissementEnMetres)
            .OrderBy(ligne => ligne.Distance)
            .Select(ligne => ((ZoneDeVitesseAffichee, double)?)(ligne.Zone, ligne.Distance))
            .FirstOrDefault();

    public static List<double> CalculerLesKilometresCumules(IReadOnlyList<PointGps> trace)
    {
        var kilometres = new List<double> { 0 };
        for (int indice = 1; indice < trace.Count; indice++)
            kilometres.Add(kilometres[^1]
                + DistanceEnMetres(trace[indice - 1].Latitude, trace[indice - 1].Longitude, trace[indice].Latitude, trace[indice].Longitude) / 1000);
        return kilometres;
    }

    public static (double DistanceALaRouteEnMetres, double KilometreSurLaRoute) PositionerSurLaRoute(
        double latitude, double longitude, IReadOnlyList<PointGps> trace, IReadOnlyList<double> kilometresCumules)
    {
        double meilleureDistance = double.MaxValue;
        double meilleurKilometre = 0;
        for (int indice = 1; indice < trace.Count; indice++)
        {
            PointGps debut = trace[indice - 1];
            PointGps fin = trace[indice];
            double cosinusDeLaLatitude = Math.Cos(EnRadians(latitude));
            double xFin = (fin.Longitude - debut.Longitude) * cosinusDeLaLatitude;
            double yFin = fin.Latitude - debut.Latitude;
            double xPoint = (longitude - debut.Longitude) * cosinusDeLaLatitude;
            double yPoint = latitude - debut.Latitude;
            double longueurAuCarre = xFin * xFin + yFin * yFin;
            double proportion = longueurAuCarre == 0 ? 0 : Math.Clamp((xPoint * xFin + yPoint * yFin) / longueurAuCarre, 0, 1);
            double latitudeProjetee = debut.Latitude + proportion * (fin.Latitude - debut.Latitude);
            double longitudeProjetee = debut.Longitude + proportion * (fin.Longitude - debut.Longitude);
            double distance = DistanceEnMetres(latitude, longitude, latitudeProjetee, longitudeProjetee);
            if (distance < meilleureDistance)
            {
                meilleureDistance = distance;
                meilleurKilometre = kilometresCumules[indice - 1] + proportion * (kilometresCumules[indice] - kilometresCumules[indice - 1]);
            }
        }
        return (meilleureDistance, meilleurKilometre);
    }

    public static PointGps TrouverLePointAuKilometre(IReadOnlyList<PointGps> trace, IReadOnlyList<double> kilometresCumules, double kilometre)
    {
        if (kilometre <= 0)
            return trace[0];
        for (int indice = 1; indice < trace.Count; indice++)
        {
            if (kilometresCumules[indice] < kilometre)
                continue;
            double longueurDuMorceau = kilometresCumules[indice] - kilometresCumules[indice - 1];
            double proportion = longueurDuMorceau == 0 ? 0 : (kilometre - kilometresCumules[indice - 1]) / longueurDuMorceau;
            return new PointGps(trace[indice - 1].Latitude + proportion * (trace[indice].Latitude - trace[indice - 1].Latitude),
                trace[indice - 1].Longitude + proportion * (trace[indice].Longitude - trace[indice - 1].Longitude));
        }
        return trace[^1];
    }

    private static double EnRadians(double degres) => degres * Math.PI / 180;
}
