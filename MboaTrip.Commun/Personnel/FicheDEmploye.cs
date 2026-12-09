using MboaTrip.Commun.Comptes;
using MboaTrip.Commun.Planning;

namespace MboaTrip.Commun.Personnel;

public record FicheDEmploye(
    CompteAffiche Compte,
    string NumeroDuPermis,
    string CategorieDuPermis,
    DateTime? DateDExpirationDuPermis,
    int? JoursAvantExpirationDuPermis,
    DateTime? DateDeDerniereConnexion,
    DateTime? DisponibleAPartirDe,
    double HeuresDeMissionCetteSemaine,
    int NombreDeMissionsTerminees,
    double? NoteMoyenne,
    List<MissionAffichee> MissionsAVenir,
    List<MissionAffichee> HistoriqueDesMissions,
    List<IncidentAffiche> Incidents);
