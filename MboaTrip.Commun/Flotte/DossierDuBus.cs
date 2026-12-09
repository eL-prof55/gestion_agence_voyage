using MboaTrip.Commun.BusHealth;

namespace MboaTrip.Commun.Flotte;

public record DossierDuBus(
    BusAffiche Bus,
    string Marque,
    string Modele,
    int AnneeDeMiseEnService,
    string MotifDuStatut,
    DateTime DateDuDernierChangementDeStatut,
    decimal TotalDesDepensesDuMois,
    decimal TotalDesDepenses,
    List<DepenseAffichee> Depenses,
    List<DocumentAffiche> Documents,
    List<EntretienAffiche> Entretiens,
    List<AlerteBusHealth> Alertes);
