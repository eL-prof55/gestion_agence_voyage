using System.Security.Cryptography;

namespace MboaTrip.Postes.Ecrans.Personnel;

public static class GenerateurDeMotDePasseTemporaire
{
    private const string LettresSansConfusion = "abcdefghjkmnpqrstuvwxyz";
    private const string ChiffresSansConfusion = "23456789";

    public static string Generer()
    {
        char[] lettres = Enumerable.Range(0, 5).Select(_ => LettresSansConfusion[RandomNumberGenerator.GetInt32(LettresSansConfusion.Length)]).ToArray();
        char[] chiffres = Enumerable.Range(0, 4).Select(_ => ChiffresSansConfusion[RandomNumberGenerator.GetInt32(ChiffresSansConfusion.Length)]).ToArray();
        return $"Mboa-{new string(lettres)}{new string(chiffres)}";
    }
}
