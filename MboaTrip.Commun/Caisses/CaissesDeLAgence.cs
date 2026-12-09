using MboaTrip.Commun.Flotte;

namespace MboaTrip.Commun.Caisses;

public static class CaissesDeLAgence
{
    public static readonly IReadOnlyList<string> NomsDesCaisses =
        TypesDeBus.TousLesTypes.Select(type => NomDeLaCaisseDuType(type.Nom)).ToList();

    public static string NomDeLaCaisseDuType(string typeDeBus) => $"Caisse {typeDeBus}";

    public static bool EstUneCaisseConnue(string nomDeLaCaisse) => NomsDesCaisses.Contains(nomDeLaCaisse);
}
