namespace MboaTrip.Commun.Exports;

public record LigneDeVente(
    string NumeroDuBillet,
    DateTime DateDeVente,
    string NomDuClient,
    string Trajet,
    DateTime HeureDuDepart,
    string NumeroDuBus,
    string Classe,
    int NumeroDeSiege,
    decimal PrixDuBillet,
    decimal FraisDesBagages,
    decimal MontantPaye,
    string ModeDePaiement,
    string StatutDuBillet,
    string VenduPar);
