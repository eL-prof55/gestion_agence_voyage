using System.Diagnostics;
using System.IO;
using MboaTrip.Commun.Rapports;

namespace MboaTrip.Postes.Ecrans.Rapports;

public static class EnregistrementDesRapports
{
    public static readonly string DossierDesRapports =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "MboaTrip", "Rapports");

    public static string EnregistrerEtOuvrir(DocumentPdf document)
    {
        Directory.CreateDirectory(DossierDesRapports);
        string cheminDuFichier = Path.Combine(DossierDesRapports, Path.GetFileName(document.NomDuFichier));
        File.WriteAllBytes(cheminDuFichier, Convert.FromBase64String(document.ContenuEnBase64));
        Process.Start(new ProcessStartInfo(cheminDuFichier) { UseShellExecute = true });
        return cheminDuFichier;
    }
}
