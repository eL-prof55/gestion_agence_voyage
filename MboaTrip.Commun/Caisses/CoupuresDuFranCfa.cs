namespace MboaTrip.Commun.Caisses;

public static class CoupuresDuFranCfa
{
    public static readonly IReadOnlyList<int> Billets = [10000, 5000, 2000, 1000, 500];

    public static readonly IReadOnlyList<int> Pieces = [500, 100, 50, 25, 10, 5];

    public static decimal CalculerLeTotal(IEnumerable<(int Coupure, int Quantite)> comptage)
        => comptage.Sum(ligne => (decimal)ligne.Coupure * ligne.Quantite);
}
