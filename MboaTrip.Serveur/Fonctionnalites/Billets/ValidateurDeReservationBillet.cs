namespace MboaTrip.Serveur.Fonctionnalites.Billets;

public static class ValidateurDeReservationBillet
{
public static bool EstValide(ReservationBillet reservation, out string erreur)
{
erreur = string.Empty;

if (reservation.ClientId <= 0)
erreur = "Le client est invalide.";
else if (reservation.DepartId <= 0)
erreur = "Le départ est invalide.";
else if (reservation.NombreDePlaces <= 0)
erreur = "Le nombre de places doit être positif.";
else if (reservation.MontantTotal < 0)
erreur = "Le montant total ne peut pas être négatif.";
else if (string.IsNullOrWhiteSpace(reservation.Reference))
erreur = "La référence de réservation est obligatoire.";

return erreur.Length == 0;
}
}
