namespace MboaTrip.Commun.BusHealth;

public record AlerteBusHealth(
    int IdentifiantDuBus,
    string NumeroInterne,
    string Immatriculation,
    string Niveau,
    string TypeDAlerte,
    string Message);
