using System.Globalization;
using System.IO;
using System.Text;
using MboaTrip.Commun.Exports;

namespace MboaTrip.Postes.Exports;

public static class FichierCsvPourExcel
{
    private const char SeparateurDExcelEnFrancais = ';';
    private static readonly CultureInfo CultureFrancaise = CultureInfo.GetCultureInfo("fr-FR");

    private static readonly string[] EntetesDesColonnes =
    [
        "N° billet", "Date de vente", "Client", "Trajet", "Départ", "Bus", "Classe", "Siège",
        "Prix du billet", "Bagages", "Montant payé", "Mode de paiement", "Statut", "Vendu par"
    ];

    public static void EnregistrerLesVentes(string cheminDuFichier, IEnumerable<LigneDeVente> ventes)
    {
        var contenu = new StringBuilder();
        contenu.AppendLine(string.Join(SeparateurDExcelEnFrancais, EntetesDesColonnes));
        foreach (LigneDeVente vente in ventes)
        {
            string[] cellules =
            [
                vente.NumeroDuBillet,
                vente.DateDeVente.ToString("dd/MM/yyyy HH:mm", CultureFrancaise),
                vente.NomDuClient,
                vente.Trajet,
                vente.HeureDuDepart == DateTime.MinValue ? "" : vente.HeureDuDepart.ToString("dd/MM/yyyy HH:mm", CultureFrancaise),
                vente.NumeroDuBus,
                vente.Classe,
                vente.NumeroDeSiege.ToString(CultureFrancaise),
                vente.PrixDuBillet.ToString("0", CultureFrancaise),
                vente.FraisDesBagages.ToString("0", CultureFrancaise),
                vente.MontantPaye.ToString("0", CultureFrancaise),
                vente.ModeDePaiement,
                vente.StatutDuBillet,
                vente.VenduPar
            ];
            contenu.AppendLine(string.Join(SeparateurDExcelEnFrancais, cellules.Select(ProtegerLaCellule)));
        }
        File.WriteAllText(cheminDuFichier, contenu.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    private static string ProtegerLaCellule(string valeur)
    {
        string valeurSansFormule = valeur.Length > 0 && "=+-@".Contains(valeur[0]) ? "'" + valeur : valeur;
        bool ilFautDesGuillemets = valeurSansFormule.Contains(SeparateurDExcelEnFrancais) || valeurSansFormule.Contains('"') || valeurSansFormule.Contains('\n');
        return ilFautDesGuillemets ? $"\"{valeurSansFormule.Replace("\"", "\"\"")}\"" : valeurSansFormule;
    }
}
