using System.Globalization;

namespace MboaTrip.Postes.Apparence;

public static class FormatsDAffichage
{
    private static readonly CultureInfo CultureFrancaise = new("fr-FR");

    public static string Montant(decimal montant) => $"{montant.ToString("N0", CultureFrancaise)} FCFA";

    public static string Kilometrage(int kilometrage) => $"{kilometrage.ToString("N0", CultureFrancaise)} km";

    public static string Date(DateTime date) => date.ToString("dd/MM/yyyy", CultureFrancaise);

    public static string DateOuTiret(DateTime? date) => date is null ? "—" : Date(date.Value);

    public static bool LireUnMontant(string texte, out decimal montant)
        => decimal.TryParse(texte.Replace(" ", "").Replace("\u00A0", "").Replace("\u202F", "").Replace("FCFA", "", StringComparison.OrdinalIgnoreCase),
            NumberStyles.Number, CultureFrancaise, out montant);

    public static bool LireUnEntier(string texte, out int nombre)
        => int.TryParse(texte.Replace(" ", "").Replace("\u00A0", "").Replace("\u202F", "").Replace(".", "").Replace("km", "", StringComparison.OrdinalIgnoreCase),
            NumberStyles.Integer, CultureFrancaise, out nombre);

    public static string DateEtHeure(DateTime date) => date.ToString("ddd dd/MM · HH:mm", CultureFrancaise);

    public static string Heure(DateTime date) => date.ToString("HH:mm", CultureFrancaise);

    public static string JourComplet(DateTime date) => date.ToString("dddd dd MMMM", CultureFrancaise);

    public static bool LireUneHeure(string texte, out TimeSpan heure)
        => TimeSpan.TryParseExact(texte.Trim().Replace('h', ':').Replace('H', ':'), [@"h\:mm", @"hh\:mm"], CultureFrancaise, out heure);
}
