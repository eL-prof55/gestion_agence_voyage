namespace MboaTrip.Commun.Flotte;

public record DepenseAffichee(
    int Identifiant,
    DateTime DateDeLaDepense,
    string Categorie,
    decimal Montant,
    string Description,
    string EnregistreePar);
