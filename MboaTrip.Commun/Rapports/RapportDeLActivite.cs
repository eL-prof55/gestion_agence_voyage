namespace MboaTrip.Commun.Rapports;

public record LigneDeMontant(string Libelle, decimal Montant);

public record LigneDeRecetteParTrajet(string Trajet, int NombreDeDeparts, int PlacesOccupees, int PlacesProposees, decimal Recette)
{
    public double TauxDeRemplissage => PlacesProposees == 0 ? 0 : Math.Round(100.0 * PlacesOccupees / PlacesProposees, 1);
}

public record LigneDeVenteParEmploye(string NomDeLEmploye, int NombreDePaiements, decimal Montant);

/// <summary>Résultat financier calculé à partir des paiements et dépenses réellement enregistrés pour un bus.</summary>
public record LigneDeRentabiliteDuBus(string Bus, decimal RecettesNettes, decimal Depenses, decimal Resultat);

public record RapportDeLActivite(
    string TypeDeRapport,
    DateTime Debut,
    DateTime Fin,
    DateTime DateDeGeneration,
    decimal TotalEncaisse,
    decimal TotalRembourse,
    decimal DepensesDesBus,
    decimal DepensesDeCaisse,
    int BilletsVendus,
    int BilletsAnnules,
    int NombreDeDeparts,
    int DepartsAnnules,
    double TauxDeRemplissageMoyen,
    int NombreDeSessionsDeCaisse,
    decimal SommeDesEcartsDeCaisse,
    int SignalementsTerrain,
    int Urgences,
    int InterventionsValidees,
    decimal CoutDesReparations,
    int AlertesNonTraitees,
    List<LigneDeMontant> EncaissementsParMode,
    List<LigneDeRecetteParTrajet> RecettesParTrajet,
    List<LigneDeMontant> DepensesParCategorie,
    List<LigneDeVenteParEmploye> VentesParEmploye,
    List<string> PointsCles,
    List<string> Recommandations)
{
    public decimal Resultat => TotalEncaisse - TotalRembourse - DepensesDesBus - DepensesDeCaisse;

    /// <summary>Ventilation non prédictive : uniquement les recettes et dépenses saisies sur la période.</summary>
    public List<LigneDeRentabiliteDuBus> RentabiliteParBus { get; init; } = [];

    public string Periode => Fin <= Debut.AddDays(1)
        ? $"{Debut:dd/MM/yyyy}"
        : $"du {Debut:dd/MM/yyyy} au {Fin.AddDays(-1):dd/MM/yyyy}";
}
