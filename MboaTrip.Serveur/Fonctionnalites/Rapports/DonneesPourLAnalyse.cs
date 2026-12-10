namespace MboaTrip.Serveur.Fonctionnalites.Rapports;

public record DonneesPourLAnalyse(
    decimal TotalEncaisseDeLaPeriodePrecedente,
    string LibelleDeLaPeriodePrecedente,
    int? HeureDePointeDesVentes,
    string BusAvecLePlusDeDepenses,
    decimal DepensesDuBusLePlusCouteux,
    decimal DepensesDeCarburant);
