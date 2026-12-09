namespace MboaTrip.Commun.ActivityTrace;

public record LigneDeTrace(
    DateTime DateEtHeure,
    string NomDeLEmploye,
    string Role,
    string NomDuPoste,
    string Action,
    string Detail);
