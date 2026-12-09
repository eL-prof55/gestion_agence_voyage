using MboaTrip.Commun.ActivityTrace;
using MboaTrip.Commun.Roles;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MboaTrip.Serveur.Fonctionnalites.ActivityTrace;

[ApiController]
[Route("api/activity-trace")]
[Authorize]
public class ControleurActivityTrace : ControllerBase
{
    private readonly ServiceActivityTrace serviceActivityTrace;

    public ControleurActivityTrace(ServiceActivityTrace serviceActivityTrace) => this.serviceActivityTrace = serviceActivityTrace;

    [HttpGet]
    [Authorize(Roles = NomsDesRoles.Administrateur)]
    public ActionResult<List<LigneDeTrace>> LireLesDernieresOperations([FromQuery] int nombre = 200)
        => serviceActivityTrace.LireLesDernieresOperations(Math.Clamp(nombre, 1, 1000));

    [HttpPost]
    public IActionResult EnregistrerUneOperationDuPoste(DemandeDeTrace demande)
    {
        serviceActivityTrace.Enregistrer(EmployeConnecte.LireDepuisLaRequete(HttpContext), demande.Action, demande.Detail);
        return Ok();
    }
}
