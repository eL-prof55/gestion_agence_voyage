namespace MboaTrip.Commun.Flotte;

public record DemandeDeDepense(
    string Categorie,
    decimal Montant,
    DateTime DateDeLaDepense,
    string Description,
    int? KilometrageAuCompteur);
