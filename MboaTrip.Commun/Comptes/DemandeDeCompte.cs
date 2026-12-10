namespace MboaTrip.Commun.Comptes;

public record DemandeDeCompte(
    string Nom,
    string Prenom,
    string Telephone,
    string RoleDemande,
    string MotDePasse,
    string NumeroDuPermis);
