using System.Security.Cryptography;
using System.Text;

namespace MboaTrip.Serveur.Fonctionnalites.Securite;

public class ServiceDesDocumentsProteges
{
    private const int TailleDuVecteurDInitialisation = 16;
    private static readonly byte[] DebutDUnJpeg = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] DebutDUnPng = [0x89, 0x50, 0x4E, 0x47];

    private readonly string dossierDesDocuments;
    private readonly byte[] cleDeChiffrement;

    public ServiceDesDocumentsProteges(IConfiguration configuration, IWebHostEnvironment environnement)
    {
        dossierDesDocuments = configuration["Securite:DossierDesDocumentsProteges"]
            ?? Path.Combine(environnement.ContentRootPath, "DocumentsProteges");
        Directory.CreateDirectory(dossierDesDocuments);

        string secret = configuration["Securite:CleDesDocuments"] ?? configuration["Jeton:CleSecrete"] ?? "MboaTrip";
        cleDeChiffrement = SHA256.HashData(Encoding.UTF8.GetBytes($"MboaTrip-Documents-{secret}"));
    }

    public static bool EstUneImageAcceptee(byte[] contenu)
        => contenu.AsSpan().StartsWith(DebutDUnJpeg) || contenu.AsSpan().StartsWith(DebutDUnPng);

    public string EnregistrerUneImage(byte[] contenuDeLImage)
    {
        string nomDuFichier = $"{Guid.NewGuid():N}.protege";
        using Aes aes = Aes.Create();
        aes.Key = cleDeChiffrement;
        aes.GenerateIV();
        byte[] contenuChiffre = aes.EncryptCbc(contenuDeLImage, aes.IV);

        using FileStream fichier = File.Create(Path.Combine(dossierDesDocuments, nomDuFichier));
        fichier.Write(aes.IV);
        fichier.Write(contenuChiffre);
        return nomDuFichier;
    }

    public byte[]? LireUneImage(string nomDuFichier)
    {
        string chemin = CheminSur(nomDuFichier);
        if (!File.Exists(chemin))
            return null;

        byte[] contenu = File.ReadAllBytes(chemin);
        using Aes aes = Aes.Create();
        aes.Key = cleDeChiffrement;
        return aes.DecryptCbc(contenu.AsSpan(TailleDuVecteurDInitialisation), contenu.AsSpan(0, TailleDuVecteurDInitialisation));
    }

    public string DossierDesDocuments => dossierDesDocuments;

    public string ChiffrerUnTexte(string texte)
    {
        using Aes aes = Aes.Create();
        aes.Key = cleDeChiffrement;
        aes.GenerateIV();
        byte[] contenuChiffre = aes.EncryptCbc(Encoding.UTF8.GetBytes(texte), aes.IV);
        return Convert.ToBase64String([.. aes.IV, .. contenuChiffre]);
    }

    public string DechiffrerUnTexte(string texteChiffre)
    {
        byte[] contenu = Convert.FromBase64String(texteChiffre);
        using Aes aes = Aes.Create();
        aes.Key = cleDeChiffrement;
        return Encoding.UTF8.GetString(aes.DecryptCbc(contenu.AsSpan(TailleDuVecteurDInitialisation), contenu.AsSpan(0, TailleDuVecteurDInitialisation)));
    }

    public void ChiffrerUnFichier(string cheminDeLaSource, string cheminDeLaDestination)
    {
        using Aes aes = Aes.Create();
        aes.Key = cleDeChiffrement;
        aes.GenerateIV();
        using FileStream destination = File.Create(cheminDeLaDestination);
        destination.Write(aes.IV);
        using var fluxChiffre = new CryptoStream(destination, aes.CreateEncryptor(), CryptoStreamMode.Write);
        using FileStream source = File.OpenRead(cheminDeLaSource);
        source.CopyTo(fluxChiffre);
    }

    public void DechiffrerUnFichier(string cheminDeLaSource, string cheminDeLaDestination)
    {
        using FileStream source = File.OpenRead(cheminDeLaSource);
        byte[] vecteurDInitialisation = new byte[TailleDuVecteurDInitialisation];
        source.ReadExactly(vecteurDInitialisation);
        using Aes aes = Aes.Create();
        aes.Key = cleDeChiffrement;
        aes.IV = vecteurDInitialisation;
        using var fluxDechiffre = new CryptoStream(source, aes.CreateDecryptor(), CryptoStreamMode.Read);
        using FileStream destination = File.Create(cheminDeLaDestination);
        fluxDechiffre.CopyTo(destination);
    }

    public string EnregistrerUnDocument(byte[] contenuDuDocument) => EnregistrerUneImage(contenuDuDocument);

    public byte[]? LireUnDocument(string nomDuFichier) => LireUneImage(nomDuFichier);

    public void SupprimerUneImage(string nomDuFichier)
    {
        string chemin = CheminSur(nomDuFichier);
        if (File.Exists(chemin))
            File.Delete(chemin);
    }

    private string CheminSur(string nomDuFichier)
        => Path.Combine(dossierDesDocuments, Path.GetFileName(nomDuFichier));
}
