namespace MboaTrip.Commun.Caisses;

public static class CategoriesDeDepenseDeCaisse
{
    public const string CarburantDUrgence = "Carburant d'urgence";
    public const string Fournitures = "Fournitures de bureau";
    public const string Transport = "Transport et courses";
    public const string PetiteReparation = "Petite réparation";
    public const string Nettoyage = "Nettoyage";
    public const string Autre = "Autre";

    public static readonly IReadOnlyList<string> ToutesLesCategories =
        [CarburantDUrgence, Fournitures, Transport, PetiteReparation, Nettoyage, Autre];

    public static bool EstUneCategorieConnue(string categorie) => ToutesLesCategories.Contains(categorie);
}
