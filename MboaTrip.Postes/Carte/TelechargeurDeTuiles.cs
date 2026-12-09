using System.IO;
using System.Net.Http;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MboaTrip.Postes.Carte;

public static class TelechargeurDeTuiles
{
    private const string AdresseDesTuiles = "https://tile.openstreetmap.org/{0}/{1}/{2}.png";
    private static readonly HttpClient clientHttp = CreerLeClientHttp();
    private static readonly Dictionary<string, ImageSource> tuilesEnMemoire = [];
    private static readonly string dossierDuCache =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MboaTrip", "TuilesDeLaCarte");

    private static HttpClient CreerLeClientHttp()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("MboaTrip-TouristiqueExpress/1.0 (application de gestion d'agence, projet KEYCE)");
        return client;
    }

    public static async Task<ImageSource?> LireLaTuileAsync(int niveauDeZoom, int colonne, int ligne)
    {
        string cle = $"{niveauDeZoom}/{colonne}/{ligne}";
        if (tuilesEnMemoire.TryGetValue(cle, out ImageSource? tuileConnue))
            return tuileConnue;

        string cheminDuFichier = Path.Combine(dossierDuCache, niveauDeZoom.ToString(), colonne.ToString(), $"{ligne}.png");
        byte[]? contenu = null;
        if (File.Exists(cheminDuFichier) && File.GetLastWriteTime(cheminDuFichier) > DateTime.Now.AddDays(-30))
            contenu = await File.ReadAllBytesAsync(cheminDuFichier);
        else
        {
            try
            {
                contenu = await clientHttp.GetByteArrayAsync(string.Format(AdresseDesTuiles, niveauDeZoom, colonne, ligne));
                Directory.CreateDirectory(Path.GetDirectoryName(cheminDuFichier)!);
                await File.WriteAllBytesAsync(cheminDuFichier, contenu);
            }
            catch (Exception erreur) when (erreur is HttpRequestException or TaskCanceledException or IOException)
            {
                if (File.Exists(cheminDuFichier))
                    contenu = await File.ReadAllBytesAsync(cheminDuFichier);
            }
        }
        if (contenu is null)
            return null;

        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = new MemoryStream(contenu);
        image.EndInit();
        image.Freeze();
        tuilesEnMemoire[cle] = image;
        return image;
    }
}
