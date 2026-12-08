namespace MboaTrip.Commun.Connexion;

public record DemandeDeConnexion(string Identifiant, string MotDePasse, string NomDuPoste, string CodeDeDoubleAuthentification = "");
