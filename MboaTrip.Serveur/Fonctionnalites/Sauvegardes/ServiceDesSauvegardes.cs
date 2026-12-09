using System.Diagnostics;
using System.IO.Compression;
using MboaTrip.Commun.Alertes;
using MboaTrip.Commun.BusHealth;
using MboaTrip.Commun.Securite;
using MboaTrip.Serveur.BaseDeDonnees;
using MboaTrip.Serveur.Fonctionnalites.Alertes;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using MySqlConnector;

namespace MboaTrip.Serveur.Fonctionnalites.Sauvegardes;

public class ServiceDesSauvegardes
{
    public const string ExtensionDesSauvegardes = ".mbk";
    private const int MinutesMaximumPourLExport = 15;

    private readonly BaseDeDonneesMboaTrip baseDeDonnees;
    private readonly ParametresDesSauvegardes parametres;
    private readonly ServiceDesDocumentsProteges serviceDesDocumentsProteges;
    private readonly ServiceDesAlertes serviceDesAlertes;
    private readonly string chaineDeConnexion;

    public ServiceDesSauvegardes(BaseDeDonneesMboaTrip baseDeDonnees, ParametresDesSauvegardes parametres,
        ServiceDesDocumentsProteges serviceDesDocumentsProteges, ServiceDesAlertes serviceDesAlertes, IConfiguration configuration)
    {
        this.baseDeDonnees = baseDeDonnees;
        this.parametres = parametres;
        this.serviceDesDocumentsProteges = serviceDesDocumentsProteges;
        this.serviceDesAlertes = serviceDesAlertes;
        chaineDeConnexion = configuration["BaseDeDonnees:ChaineDeConnexion"] ?? "";
    }

    public bool UneSauvegardeAReussiDepuis(DateTime date)
        => baseDeDonnees.SauvegardesEffectuees.Any(sauvegarde => sauvegarde.EstReussie && sauvegarde.DateEtHeure >= date);

    public bool UneSauvegardeAutomatiqueAEteTenteeDepuis(DateTime date)
        => baseDeDonnees.SauvegardesEffectuees.Any(sauvegarde => sauvegarde.Declencheur == DeclencheurAutomatique && sauvegarde.DateEtHeure >= date);

    public const string DeclencheurAutomatique = "Sauvegarde automatique";

    public List<SauvegardeAffichee> ListerLesSauvegardes()
        => baseDeDonnees.SauvegardesEffectuees
            .OrderByDescending(sauvegarde => sauvegarde.DateEtHeure)
            .Take(60)
            .Select(sauvegarde => new SauvegardeAffichee(sauvegarde.Id, sauvegarde.DateEtHeure, sauvegarde.NomDuFichier, sauvegarde.TailleEnOctets,
                sauvegarde.Declencheur, sauvegarde.EstReussie, sauvegarde.Erreur))
            .ToList();

    public async Task<string?> FaireUneSauvegardeAsync(string declencheur)
    {
        Directory.CreateDirectory(parametres.DossierDesSauvegardes);
        string dossierTemporaire = Path.Combine(Path.GetTempPath(), $"MboaTrip_{Guid.NewGuid():N}");
        Directory.CreateDirectory(dossierTemporaire);
        string nomDuFichier = $"MboaTrip_Sauvegarde_{DateTime.Now:yyyy-MM-dd_HHmm}{ExtensionDesSauvegardes}";
        try
        {
            string fichierSql = Path.Combine(dossierTemporaire, "base.sql");
            string? erreur = await ExporterLaBaseAsync(fichierSql);
            if (erreur is not null)
                return EnregistrerLEchec(nomDuFichier, declencheur, erreur);

            string fichierZip = Path.Combine(dossierTemporaire, "sauvegarde.zip");
            using (ZipArchive archive = ZipFile.Open(fichierZip, ZipArchiveMode.Create))
            {
                archive.CreateEntryFromFile(fichierSql, "base.sql", CompressionLevel.Optimal);
                foreach (string document in Directory.EnumerateFiles(serviceDesDocumentsProteges.DossierDesDocuments))
                    archive.CreateEntryFromFile(document, $"DocumentsProteges/{Path.GetFileName(document)}", CompressionLevel.Fastest);
                ZipArchiveEntry lisezMoi = archive.CreateEntry("LISEZ-MOI.txt");
                await using (var ecrivain = new StreamWriter(lisezMoi.Open()))
                    await ecrivain.WriteAsync(
                        "Restauration : 1) Ouvrez MySQL Workbench. 2) Server > Data Import > Import from Self-Contained File > base.sql, schéma « mboatrip ». "
                        + "3) Copiez le dossier DocumentsProteges à la place de celui du serveur. 4) Relancez le serveur MboaTrip.");
            }

            string cheminFinal = Path.Combine(parametres.DossierDesSauvegardes, nomDuFichier);
            serviceDesDocumentsProteges.ChiffrerUnFichier(fichierZip, cheminFinal);
            baseDeDonnees.SauvegardesEffectuees.Add(new SauvegardeEffectuee
            {
                DateEtHeure = DateTime.Now,
                NomDuFichier = nomDuFichier,
                TailleEnOctets = new FileInfo(cheminFinal).Length,
                Declencheur = declencheur,
                EstReussie = true
            });
            baseDeDonnees.SaveChanges();
            SupprimerLesAnciennesSauvegardes();
            return null;
        }
        catch (Exception erreur) when (erreur is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return EnregistrerLEchec(nomDuFichier, declencheur, erreur.Message);
        }
        finally
        {
            try
            {
                Directory.Delete(dossierTemporaire, recursive: true);
            }
            catch (IOException)
            {
            }
        }
    }

    public string? PreparerLaRestauration(int identifiantDeLaSauvegarde, out string dossierDeRestauration)
    {
        dossierDeRestauration = "";
        SauvegardeEffectuee? sauvegarde = baseDeDonnees.SauvegardesEffectuees.Find(identifiantDeLaSauvegarde);
        if (sauvegarde is null || !sauvegarde.EstReussie)
            return "Sauvegarde introuvable.";
        string cheminDeLaSauvegarde = Path.Combine(parametres.DossierDesSauvegardes, sauvegarde.NomDuFichier);
        if (!File.Exists(cheminDeLaSauvegarde))
            return $"Le fichier {sauvegarde.NomDuFichier} n'existe plus dans {parametres.DossierDesSauvegardes}.";

        dossierDeRestauration = Path.Combine(parametres.DossierDesSauvegardes, "Restauration", Path.GetFileNameWithoutExtension(sauvegarde.NomDuFichier));
        string fichierZip = Path.Combine(Path.GetTempPath(), $"MboaTrip_{Guid.NewGuid():N}.zip");
        try
        {
            serviceDesDocumentsProteges.DechiffrerUnFichier(cheminDeLaSauvegarde, fichierZip);
            if (Directory.Exists(dossierDeRestauration))
                Directory.Delete(dossierDeRestauration, recursive: true);
            ZipFile.ExtractToDirectory(fichierZip, dossierDeRestauration);
            return null;
        }
        catch (Exception erreur) when (erreur is IOException or InvalidDataException or System.Security.Cryptography.CryptographicException)
        {
            return $"Impossible d'ouvrir cette sauvegarde (la clé de chiffrement a-t-elle changé ?) : {erreur.Message}";
        }
        finally
        {
            File.Delete(fichierZip);
        }
    }

    private async Task<string?> ExporterLaBaseAsync(string fichierSql)
    {
        string? cheminDeMysqldump = TrouverMysqldump();
        if (cheminDeMysqldump is null)
            return "mysqldump.exe introuvable. Indiquez son chemin dans appsettings.json (« Sauvegardes:CheminDeMysqldump »).";

        var lecteur = new MySqlConnectionStringBuilder(chaineDeConnexion);
        var demarrage = new ProcessStartInfo(cheminDeMysqldump)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true
        };
        demarrage.ArgumentList.Add($"--host={lecteur.Server}");
        demarrage.ArgumentList.Add($"--port={lecteur.Port}");
        demarrage.ArgumentList.Add($"--user={lecteur.UserID}");
        demarrage.ArgumentList.Add("--single-transaction");
        demarrage.ArgumentList.Add("--no-tablespaces");
        demarrage.ArgumentList.Add("--default-character-set=utf8mb4");
        demarrage.ArgumentList.Add($"--result-file={fichierSql}");
        demarrage.ArgumentList.Add(lecteur.Database);
        demarrage.Environment["MYSQL_PWD"] = lecteur.Password;

        using Process export = Process.Start(demarrage) ?? throw new InvalidOperationException("mysqldump n'a pas démarré.");
        using var delai = new CancellationTokenSource(TimeSpan.FromMinutes(MinutesMaximumPourLExport));
        Task<string> lectureDesErreurs = export.StandardError.ReadToEndAsync();
        try
        {
            await export.WaitForExitAsync(delai.Token);
        }
        catch (OperationCanceledException)
        {
            export.Kill(entireProcessTree: true);
            return $"L'export a dépassé {MinutesMaximumPourLExport} minutes.";
        }
        string erreurs = await lectureDesErreurs;
        if (export.ExitCode != 0 || !File.Exists(fichierSql))
            return $"mysqldump a échoué : {erreurs.Trim()}";
        return null;
    }

    private string? TrouverMysqldump()
    {
        if (parametres.CheminDeMysqldump != "")
            return File.Exists(parametres.CheminDeMysqldump) ? parametres.CheminDeMysqldump : null;
        string dossierDeMySql = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "MySQL");
        if (!Directory.Exists(dossierDeMySql))
            return null;
        return Directory.EnumerateFiles(dossierDeMySql, "mysqldump.exe", SearchOption.AllDirectories)
            .OrderByDescending(chemin => chemin)
            .FirstOrDefault();
    }

    private string EnregistrerLEchec(string nomDuFichier, string declencheur, string erreur)
    {
        string erreurCourte = erreur.Length > 480 ? erreur[..480] : erreur;
        baseDeDonnees.SauvegardesEffectuees.Add(new SauvegardeEffectuee
        {
            DateEtHeure = DateTime.Now,
            NomDuFichier = nomDuFichier,
            Declencheur = declencheur,
            EstReussie = false,
            Erreur = erreurCourte
        });
        baseDeDonnees.SaveChanges();
        serviceDesAlertes.LeverUneAlerte(NiveauxDAlerte.Critique, CategoriesDAlerte.Securite, "La sauvegarde de la base a échoué",
            erreurCourte, $"sauvegarde-echec-{DateTime.Now:yyyyMMddHH}");
        return erreurCourte;
    }

    private void SupprimerLesAnciennesSauvegardes()
    {
        DateTime limite = DateTime.Now.AddDays(-parametres.JoursDeConservation);
        foreach (string fichier in Directory.EnumerateFiles(parametres.DossierDesSauvegardes, $"*{ExtensionDesSauvegardes}"))
            if (File.GetCreationTime(fichier) < limite)
                File.Delete(fichier);
    }
}
