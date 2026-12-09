namespace MboaTrip.Commun.Flotte;

public static class CategoriesDeDepense
{
    public const string Carburant = "Carburant";
    public const string Lavage = "Lavage";
    public const string Entretien = "Entretien";
    public const string Reparation = "Réparation";
    public const string Pieces = "Pièces";
    public const string Assurance = "Assurance";
    public const string VisiteTechnique = "Visite technique";
    public const string Autre = "Autre";

    public static readonly IReadOnlyList<string> ToutesLesCategories =
        [Carburant, Lavage, Entretien, Reparation, Pieces, Assurance, VisiteTechnique, Autre];

    public static bool EstUneCategorieConnue(string categorie) => ToutesLesCategories.Contains(categorie);
}
