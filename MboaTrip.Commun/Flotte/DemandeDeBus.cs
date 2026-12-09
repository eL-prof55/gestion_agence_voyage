namespace MboaTrip.Commun.Flotte;

public record DemandeDeBus(
    string Immatriculation,
    string NumeroInterne,
    string TypeDeBus,
    int CapaciteReelle,
    string Marque,
    string Modele,
    int AnneeDeMiseEnService,
    int Kilometrage,
    string EtatMecanique);
