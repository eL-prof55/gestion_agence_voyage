namespace MboaTrip.Commun.Caisses;

public record DemandeDOuvertureDeCaisse(string NomDeLaCaisse, decimal FondDeCaisse);

public record DemandeDeDepenseDeCaisse(string Categorie, decimal Montant, string Motif, string Beneficiaire, string? PhotoDuRecuEnBase64);

public record DemandeDeClotureDeCaisse(decimal MontantCompteEnEspeces, string DetailDuComptage, string CompteDeDestination, int RemiseALEmployeId, string Commentaire);

public record DemandeDeValidationDeLaRemise(decimal MontantRecu, string Commentaire);
