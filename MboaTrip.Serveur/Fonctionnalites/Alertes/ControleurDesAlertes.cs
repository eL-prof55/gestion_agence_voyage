using MboaTrip.Commun.Alertes;
using MboaTrip.Commun.Roles;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MboaTrip.Serveur.Fonctionnalites.Alertes;

[ApiController]
[Route("api/alertes")]
[Authorize(Roles = AutorisationsDesCaisses.RolesQuiRecoiventLesAlertes)]
public class ControleurDesAlertes : ControllerBase
{
    private readonly ServiceDesAlertes serviceDesAlertes;

    public ControleurDesAlertes(ServiceDesAlertes serviceDesAlertes) => this.serviceDesAlertes = serviceDesAlertes;

    [HttpGet]
    public ActionResult<List<AlerteDeLAgenceAffichee>> ListerLesAlertes([FromQuery] bool seulementLesNonTraitees = false)
        => serviceDesAlertes.ListerLesAlertes(seulementLesNonTraitees, 300);

    [HttpPost("{identifiantDeLAlerte:int}/traitee")]
    public IActionResult MarquerCommeTraitee(int identifiantDeLAlerte)
    {
        string? erreur = serviceDesAlertes.MarquerCommeTraitee(identifiantDeLAlerte, EmployeConnecte.LireDepuisLaRequete(HttpContext));
        return erreur is null ? Ok("Alerte marquée comme traitée.") : BadRequest(erreur);
    }
}
