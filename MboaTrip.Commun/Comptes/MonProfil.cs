namespace MboaTrip.Commun.Comptes;

public record MonProfil(
    string Identifiant,
    string NomComplet,
    string Role,
    string Telephone,
    string NumeroDuPermis,
    DateTime DateDeCreation,
    DateTime? DateDeDerniereConnexion,
    bool LaDoubleAuthentificationEstActivee);

public record DemandeDeModificationDuTelephone(string NouveauTelephone);

public static class ReglesDuTelephone
{
    public const int NombreDeChiffresDUnNumeroCamerounais = 9;

    public static string? VerifierLeTelephone(string telephone)
    {
        string chiffres = new(telephone.Where(char.IsDigit).ToArray());
        if (chiffres.Length != NombreDeChiffresDUnNumeroCamerounais)
            return $"Le numéro doit avoir {NombreDeChiffresDUnNumeroCamerounais} chiffres (exemple : 690000000).";
        if (chiffres[0] != '6' && chiffres[0] != '2')
            return "Un numéro camerounais commence par 6 (mobile) ou 2 (fixe).";
        return null;
    }

    public static string GarderLesChiffres(string telephone) => new(telephone.Where(char.IsDigit).ToArray());
}
