namespace MboaTrip.Commun.Caisses;

public record SessionDeCaisseAffichee(
    int Identifiant,
    string NomDeLaCaisse,
    string NomDeLaCaissiere,
    DateTime Ouverture,
    DateTime? Cloture,
    decimal FondDeCaisse,
    decimal VentesEnEspeces,
    decimal VentesParMobileMoney,
    decimal VentesParVirement,
    decimal RemboursementsEnEspeces,
    decimal TotalDesDepenses,
    decimal EspecesTheoriques,
    decimal? EspecesComptees,
    decimal? Ecart,
    string Statut,
    string CompteDeDestination,
    string RemiseANom,
    string ValideeParNom,
    decimal? MontantRecuALaRemise,
    string Commentaire)
{
    public decimal TotalDesVentes => VentesEnEspeces + VentesParMobileMoney + VentesParVirement;
}
