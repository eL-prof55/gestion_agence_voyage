using System.Globalization;
using System.Text;

namespace MboaTrip.Commun.Gps;

public static class CoordonneesDesVilles
{
    private static readonly Dictionary<string, (double Latitude, double Longitude)> coordonneesParVille = CreerLaTable(
    [
        ("Douala", 4.0511, 9.7679), ("Yaoundé", 3.8480, 11.5021), ("Kribi", 2.9395, 9.9100), ("Bafoussam", 5.4778, 10.4176),
        ("Limbé", 4.0242, 9.2149), ("Buea", 4.1527, 9.2410), ("Édéa", 3.7980, 10.1350), ("Ebolowa", 2.9000, 11.1500),
        ("Bamenda", 5.9631, 10.1591), ("Dschang", 5.4440, 10.0530), ("Kumba", 4.6363, 9.4469), ("Bertoua", 4.5772, 13.6846),
        ("Ngaoundéré", 7.3214, 13.5843), ("Garoua", 9.3011, 13.3980), ("Maroua", 10.5910, 14.3159), ("Bafia", 4.7500, 11.2333),
        ("Nkongsamba", 4.9547, 9.9404), ("Melong", 5.1214, 9.9606), ("Mbanga", 4.5017, 9.5671), ("Loum", 4.7182, 9.7351),
        ("Pouma", 3.8500, 10.5167), ("Mbalmayo", 3.5167, 11.5000), ("Sangmélima", 2.9333, 11.9833), ("Foumban", 5.7269, 10.9000),
        ("Tiko", 4.0750, 9.3600), ("Bafang", 5.1564, 10.1820), ("Mbouda", 5.6260, 10.2540)
    ]);

    private static Dictionary<string, (double, double)> CreerLaTable(IEnumerable<(string Nom, double Latitude, double Longitude)> villes)
        => villes.ToDictionary(ville => NormaliserLeNom(ville.Nom), ville => (ville.Latitude, ville.Longitude));

    public static (double Latitude, double Longitude)? TrouverLaVille(string nomDeLaVille)
        => coordonneesParVille.TryGetValue(NormaliserLeNom(nomDeLaVille), out var coordonnees) ? coordonnees : null;

    private static string NormaliserLeNom(string nom)
    {
        var texteSansAccent = new StringBuilder();
        foreach (char caractere in nom.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(caractere) != UnicodeCategory.NonSpacingMark)
                texteSansAccent.Append(caractere);
        return texteSansAccent.ToString();
    }
}
