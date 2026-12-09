namespace MboaTrip.Commun.Comptes;

public record CompteAffiche(
    int Identifiant,
    string NomComplet,
    string Telephone,
    string Role,
    string Statut,
    DateTime DateDeCreation);
