using MboaTrip.Commun.Connexion;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace MboaTrip.Serveur.Fonctionnalites.Connexion;

[ApiController]
[Route("api/connexion")]
public class ControleurDeConnexion : ControllerBase
{
    private readonly ServiceDeConnexion serviceDeConnexion;

    public ControleurDeConnexion(ServiceDeConnexion serviceDeConnexion) => this.serviceDeConnexion = serviceDeConnexion;

    public const string PolitiqueDeLimiteDesConnexions = "limite-des-connexions";

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(PolitiqueDeLimiteDesConnexions)]
    public ActionResult<ReponseDeConnexion> SeConnecter(DemandeDeConnexion demande)
    {
        string adresseIp = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "inconnue";
        return serviceDeConnexion.SeConnecter(demande, adresseIp);
    }

    [HttpPost("changer-mot-de-passe")]
    [Authorize]
    public IActionResult ChangerLeMotDePasse(DemandeDeChangementDuMotDePasse demande)
    {
        string? erreur = serviceDeConnexion.ChangerLeMotDePasse(EmployeConnecte.LireDepuisLaRequete(HttpContext), demande);
        return erreur is null ? Ok("Mot de passe changé.") : BadRequest(erreur);
    }
}
