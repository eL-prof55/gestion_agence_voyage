using System.Security.Claims;

namespace MboaTrip.Serveur.Fonctionnalites.Securite;

public record EmployeConnecte(int Identifiant, string NomComplet, string Role, string NomDuPoste)
{
    public const string EnTeteDuNomDuPoste = "X-Nom-Du-Poste";

    public static EmployeConnecte LireDepuisLaRequete(HttpContext contexte)
    {
        ClaimsPrincipal utilisateur = contexte.User;
        int.TryParse(utilisateur.FindFirstValue(ClaimTypes.NameIdentifier), out int identifiant);
        string nomComplet = utilisateur.FindFirstValue(ClaimTypes.Name) ?? "Inconnu";
        string role = utilisateur.FindFirstValue(ClaimTypes.Role) ?? "Aucun";
        string nomDuPoste = contexte.Request.Headers[EnTeteDuNomDuPoste].FirstOrDefault() ?? "Poste inconnu";
        return new EmployeConnecte(identifiant, nomComplet, role, nomDuPoste);
    }
}
