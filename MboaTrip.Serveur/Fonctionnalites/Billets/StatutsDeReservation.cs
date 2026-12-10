namespace MboaTrip.Serveur.Fonctionnalites.Billets;

public static class StatutsDeReservation
{
public const string EnAttente = "En attente";
public const string Confirmee = "Confirmée";
public const string Payee = "Payée";
public const string Annulee = "Annulée";
public const string Expiree = "Expirée";

public static bool EstConnu(string? statut)
{
return statut == EnAttente
|| statut == Confirmee
|| statut == Payee
|| statut == Annulee
|| statut == Expiree;
}
}
