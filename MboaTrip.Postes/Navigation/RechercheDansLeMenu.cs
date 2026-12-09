using System.Globalization;
using System.Text;

namespace MboaTrip.Postes.Navigation;

public static class RechercheDansLeMenu
{
    public static string Normaliser(string texte)
    {
        string texteDecompose = texte.Normalize(NormalizationForm.FormD);
        var texteSansAccents = new StringBuilder();
        foreach (char caractere in texteDecompose)
            if (CharUnicodeInfo.GetUnicodeCategory(caractere) != UnicodeCategory.NonSpacingMark)
                texteSansAccents.Append(caractere);
        return texteSansAccents.ToString().ToLowerInvariant().Trim();
    }

    public static bool LeLibelleCorrespond(string libelleDeLaPage, string recherche)
    {
        string libelleNormalise = Normaliser(libelleDeLaPage);
        string[] motsRecherches = Normaliser(recherche).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return motsRecherches.All(mot => libelleNormalise.Contains(mot));
    }
}
