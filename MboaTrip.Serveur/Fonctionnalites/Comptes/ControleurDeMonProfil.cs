using MboaTrip.Commun.Comptes;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MboaTrip.Serveur.Fonctionnalites.Comptes;

[ApiController]
[Route("api/mon-profil")]
[Authorize]
public class ControleurDeMonProfil : ControllerBase
{
    private readonly ServiceDeMonProfil serviceDeMonProfil;

    public ControleurDeMonProfil(ServiceDeMonProfil serviceDeMonProfil) => this.serviceDeMonProfil = serviceDeMonProfil;

    [HttpGet]
    public ActionResult<MonProfil> LireMonProfil()
    {
        EmployeConnecte employe = EmployeConnecte.LireDepuisLaRequete(HttpContext);
        MonProfil? profil = serviceDeMonProfil.LireMonProfil(employe.Identifiant);
        return profil is null ? NotFound("Compte introuvable.") : profil;
    }

    [HttpPost("telephone")]
    public IActionResult ModifierMonTelephone(DemandeDeModificationDuTelephone demande)
    {
        string? erreur = serviceDeMonProfil.ModifierMonTelephone(EmployeConnecte.LireDepuisLaRequete(HttpContext), demande.NouveauTelephone);
        return erreur is null ? Ok("Téléphone modifié.") : BadRequest(erreur);
    }
}
