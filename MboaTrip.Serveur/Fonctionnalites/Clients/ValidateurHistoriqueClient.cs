namespace MboaTrip.Serveur.Fonctionnalites.Clients;

public static class ValidateurHistoriqueClient
{
public static bool EstValide(
HistoriqueDesReservationsClient historique,
out string erreur)
{
erreur = string.Empty;

if (historique.ClientId <= 0)
erreur = "Le client associé est invalide.";
else if (historique.ReservationBilletId <= 0)
erreur = "La réservation associée est invalide.";
else if (historique.MontantPaye < 0)
erreur = "Le montant payé ne peut pas être négatif.";
else if (historique.DateDeReservation == default)
erreur = "La date de réservation est obligatoire.";

return erreur.Length == 0;
}
}
