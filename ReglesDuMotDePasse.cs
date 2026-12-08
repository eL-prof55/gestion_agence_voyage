namespace MboaTrip.Commun.Connexion;

public static class ReglesDuMotDePasse
{
    public const int LongueurMinimale = 8;

    public static string? TrouverLErreur(string motDePasse)
    {
        if (motDePasse.Length < LongueurMinimale)
            return $"Le mot de passe doit contenir au moins {LongueurMinimale} caractères.";
        if (!motDePasse.Any(char.IsDigit))
            return "Le mot de passe doit contenir au moins un chiffre.";
        if (!motDePasse.Any(char.IsLetter))
            return "Le mot de passe doit contenir au moins une lettre.";
        return null;
    }
}
