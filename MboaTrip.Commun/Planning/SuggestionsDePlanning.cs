namespace MboaTrip.Commun.Planning;

public record SuggestionDEmploye(
    int Identifiant,
    string NomComplet,
    bool EstDisponible,
    string Explication,
    double HeuresDeMissionCetteSemaine);

public record SuggestionDeBus(
    int Identifiant,
    string NumeroInterne,
    string TypeDeBus,
    int CapaciteReelle,
    bool EstDisponible,
    string Explication);

public record SuggestionsDePlanning(
    List<SuggestionDEmploye> Chauffeurs,
    List<SuggestionDEmploye> Hotesses,
    List<SuggestionDeBus> Bus);
