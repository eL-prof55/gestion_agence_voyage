namespace MboaTrip.Serveur.Fonctionnalites.Fidelite;

public static class ValidateurTraceDeFidelite
{
public static bool EstValide(TraceDeFidelite trace, out string erreur)
{
erreur = string.Empty;

if (trace.ClientId <= 0)
erreur = "Le client associé est invalide.";
else if (trace.CarteDeFideliteId <= 0)
erreur = "La carte de fidélité est invalide.";
else if (trace.Points == 0)
erreur = "Le nombre de points ne peut pas être nul.";
else if (string.IsNullOrWhiteSpace(trace.TypeOperation))
erreur = "Le type d'opération est obligatoire.";
else if (trace.DateOperation == default)
erreur = "La date de l'opération est obligatoire.";

return erreur.Length == 0;
}
}
