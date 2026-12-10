using System.Security.Cryptography;

namespace MboaTrip.Serveur.Fonctionnalites.Securite;

public static class AlgorithmeTotp
{
    private const int DureeDUnPasEnSecondes = 30;
    private const int NombreDeChiffres = 6;
    private const int PasToleresAvantEtApres = 1;

    public static byte[] GenererUnSecret() => RandomNumberGenerator.GetBytes(20);

    public static long PasActuel(DateTimeOffset maintenant) => maintenant.ToUnixTimeSeconds() / DureeDUnPasEnSecondes;

    public static string CalculerLeCode(byte[] secret, long pas)
    {
        byte[] compteur = BitConverter.GetBytes(pas);
        if (BitConverter.IsLittleEndian)
            Array.Reverse(compteur);
        byte[] empreinte = HMACSHA1.HashData(secret, compteur);
        int decalage = empreinte[^1] & 0x0F;
        int nombre = ((empreinte[decalage] & 0x7F) << 24) | (empreinte[decalage + 1] << 16) | (empreinte[decalage + 2] << 8) | empreinte[decalage + 3];
        return (nombre % 1_000_000).ToString().PadLeft(NombreDeChiffres, '0');
    }

    public static long? TrouverLePasDuCode(byte[] secret, string codeSaisi, DateTimeOffset maintenant)
    {
        string code = codeSaisi.Trim().Replace(" ", "");
        if (code.Length != NombreDeChiffres || !code.All(char.IsDigit))
            return null;
        long pasActuel = PasActuel(maintenant);
        for (long pas = pasActuel - PasToleresAvantEtApres; pas <= pasActuel + PasToleresAvantEtApres; pas++)
            if (CryptographicOperations.FixedTimeEquals(System.Text.Encoding.ASCII.GetBytes(CalculerLeCode(secret, pas)), System.Text.Encoding.ASCII.GetBytes(code)))
                return pas;
        return null;
    }

    public static string CreerLeLienPourLApplication(string secretEnBase32, string nomDuCompte)
        => $"otpauth://totp/MboaTrip:{Uri.EscapeDataString(nomDuCompte)}?secret={secretEnBase32}&issuer=MboaTrip&digits={NombreDeChiffres}&period={DureeDUnPasEnSecondes}";
}
