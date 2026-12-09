using System.Text;

namespace MboaTrip.Serveur.Fonctionnalites.Securite;

public static class Base32
{
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public static string Encoder(byte[] octets)
    {
        var resultat = new StringBuilder();
        int tampon = 0;
        int nombreDeBits = 0;
        foreach (byte octet in octets)
        {
            tampon = (tampon << 8) | octet;
            nombreDeBits += 8;
            while (nombreDeBits >= 5)
            {
                resultat.Append(Alphabet[(tampon >> (nombreDeBits - 5)) & 31]);
                nombreDeBits -= 5;
            }
        }
        if (nombreDeBits > 0)
            resultat.Append(Alphabet[(tampon << (5 - nombreDeBits)) & 31]);
        return resultat.ToString();
    }

    public static byte[] Decoder(string texte)
    {
        var octets = new List<byte>();
        int tampon = 0;
        int nombreDeBits = 0;
        foreach (char caractere in texte.ToUpperInvariant().Where(c => c != '=' && c != ' '))
        {
            int valeur = Alphabet.IndexOf(caractere);
            if (valeur < 0)
                throw new FormatException("Caractère Base32 invalide.");
            tampon = (tampon << 5) | valeur;
            nombreDeBits += 5;
            if (nombreDeBits >= 8)
            {
                octets.Add((byte)((tampon >> (nombreDeBits - 8)) & 0xFF));
                nombreDeBits -= 8;
            }
        }
        return octets.ToArray();
    }
}
