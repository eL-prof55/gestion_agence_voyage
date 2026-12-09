namespace MboaTrip.Commun.Terrain;

public record MissionDuJour(
    int MissionId,
    int? DepartId,
    string NumeroDuDepart,
    string Trajet,
    DateTime Debut,
    DateTime FinPrevue,
    int BusId,
    string NumeroInterneDuBus,
    string NomDuChauffeur,
    string NomDeLHotesse,
    string EtatDuDepart,
    int NombreDePassagers,
    int NombreDEmbarques,
    int NombreDeRepasVip,
    bool ControleDejaFait);

public record ControleAvantDepartAffiche(
    int Identifiant,
    DateTime DateEtHeure,
    int MissionId,
    string NumeroInterneDuBus,
    string NomDeLHotesse,
    int NombreDePointsNonConformes,
    string PointsNonConformes,
    string Remarque);

public record BusSimple(int Identifiant, string NumeroInterne, string TypeDeBus);
