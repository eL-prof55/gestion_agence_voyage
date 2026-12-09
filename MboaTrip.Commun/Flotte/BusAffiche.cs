namespace MboaTrip.Commun.Flotte;

public record BusAffiche(
    int Identifiant,
    string Immatriculation,
    string NumeroInterne,
    string TypeDeBus,
    int CapaciteReelle,
    int Kilometrage,
    string EtatMecanique,
    string Statut,
    int NombreDAlertesCritiques,
    int NombreDAlertesAttention,
    bool PeutEtreAffecte);
