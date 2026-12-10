namespace MboaTrip.Serveur.Fonctionnalites.Clients;

public static class StatutsDuClient
{
public const string Actif = "Actif";
public const string Inactif = "Inactif";
public const string Suspendu = "Suspendu";
public const string Archive = "Archivé";

public static bool EstConnu(string? statut)
{
return statut == Actif
|| statut == Inactif
|| statut == Suspendu
|| statut == Archive;
}
}
