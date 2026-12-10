namespace MboaTrip.Commun.Billets;

public record BilletAffiche(
    int Identifiant,
    string Numero,
    string CodeDeVerification,
    int ClientId,
    string NomDuClient,
    string TelephoneDuClient,
    bool ClientEstVip,
    bool ClientALaPhotoVip,
    int DepartId,
    string NumeroDuDepart,
    string VilleDeDepart,
    string VilleDArrivee,
    DateTime HeureDeDepart,
    DateTime HeureDArriveePrevue,
    string NumeroInterneDuBus,
    string TypeDeBus,
    int NumeroDeSiege,
    string Classe,
    decimal Prix,
    decimal FraisDesBagages,
    decimal MontantPaye,
    decimal MontantRembourse,
    string StatutDePaiement,
    string ModeDePaiement,
    string Statut,
    string TypeDeVoyage,
    int? BilletLieId,
    string NumeroDuBilletLie,
    string RepasVip,
    DateTime DateDeVente,
    string VenduPar,
    string NomDuPoste,
    int NombreDeReimpressions,
    string MotifDAnnulation,
    DateTime FinDeValiditeDeLaReservation,
    List<BagageAffiche> Bagages,
    bool AvecReductionDeFidelite = false,
    int NombreDeVoyagesDuClient = 0)
{
    public decimal MontantDu => Prix + FraisDesBagages;

    public decimal ResteAPayer => Math.Max(0, MontantDu - MontantPaye);

    public string Trajet => $"{VilleDeDepart} → {VilleDArrivee}";

    public bool EstUnBonDeReservation => Statut == StatutsDuBillet.Reserve;

    public string ContenuDuQrCode => $"MBOATRIP|{Numero}|{CodeDeVerification}|{NomDuClient} : {NombreDeVoyagesDuClient} voyage(s) effectué(s)";
}
