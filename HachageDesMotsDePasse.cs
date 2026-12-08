using System.Security.Cryptography;

namespace MboaTrip.Serveur.Fonctionnalites.Securite;

public static class HachageDesMotsDePasse
{
    private const int TailleDuSelEnOctets = 16;
    private const int TailleDeLEmpreinteEnOctets = 32;
    private const int NombreDIterations = 100_000;

    public static string CalculerLEmpreinte(string motDePasse)
    {
        byte[] sel = RandomNumberGenerator.GetBytes(TailleDuSelEnOctets);
        byte[] empreinte = Rfc2898DeriveBytes.Pbkdf2(motDePasse, sel, NombreDIterations, HashAlgorithmName.SHA256, TailleDeLEmpreinteEnOctets);
        return $"{Convert.ToBase64String(sel)}:{Convert.ToBase64String(empreinte)}";
    }

    public static bool LeMotDePasseEstCorrect(string motDePasseSaisi, string empreinteEnregistree)
    {
        string[] morceaux = empreinteEnregistree.Split(':');
        if (morceaux.Length != 2)
            return false;

        byte[] sel = Convert.FromBase64String(morceaux[0]);
        byte[] empreinteAttendue = Convert.FromBase64String(morceaux[1]);
        byte[] empreinteCalculee = Rfc2898DeriveBytes.Pbkdf2(motDePasseSaisi, sel, NombreDIterations, HashAlgorithmName.SHA256, empreinteAttendue.Length);
        return CryptographicOperations.FixedTimeEquals(empreinteCalculee, empreinteAttendue);
    }
}
