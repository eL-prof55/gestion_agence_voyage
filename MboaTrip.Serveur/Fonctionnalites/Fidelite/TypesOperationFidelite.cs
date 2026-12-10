namespace MboaTrip.Serveur.Fonctionnalites.Fidelite;

public static class TypesOperationFidelite
{
public const string Acquisition = "Acquisition";
public const string Utilisation = "Utilisation";
public const string Annulation = "Annulation";
public const string Expiration = "Expiration";
public const string Correction = "Correction";

public static bool EstConnu(string? type)
{
return type == Acquisition
|| type == Utilisation
|| type == Annulation
|| type == Expiration
|| type == Correction;
}
}
