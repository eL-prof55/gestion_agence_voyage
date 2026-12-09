using MboaTrip.Commun.Departs;
using MboaTrip.Commun.Roles;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MboaTrip.Serveur.Fonctionnalites.Departs;

[ApiController]
[Route("api/departs")]
public class ControleurDesDeparts : ControllerBase
{
    private readonly ServiceDesDeparts serviceDesDeparts;

    public ControleurDesDeparts(ServiceDesDeparts serviceDesDeparts) => this.serviceDesDeparts = serviceDesDeparts;

    [HttpGet("jour")]
    [Authorize(Roles = AutorisationsDesDeparts.RolesQuiPeuventConsulter)]
    public ActionResult<List<DepartAffiche>> ListerLesDepartsDuJour([FromQuery] DateTime jour)
        => serviceDesDeparts.ListerLesDepartsDuJour(jour);

    [HttpGet("a-venir")]
    [Authorize(Roles = AutorisationsDesDeparts.RolesQuiPeuventConsulter)]
    public ActionResult<List<DepartAffiche>> ListerLesDepartsAVenir([FromQuery] int? trajetId, [FromQuery] int nombreDeJours = 14)
        => serviceDesDeparts.ListerLesDepartsAVenir(trajetId, nombreDeJours);

    [HttpGet("{identifiantDuDepart:int}")]
    [Authorize(Roles = AutorisationsDesDeparts.RolesQuiPeuventConsulter)]
    public ActionResult<DetailDuDepart> LireLeDetailDuDepart(int identifiantDuDepart)
    {
        DetailDuDepart? detail = serviceDesDeparts.LireLeDetailDuDepart(identifiantDuDepart);
        return detail is null ? NotFound("Départ introuvable.") : detail;
    }

    [HttpPost]
    [Authorize(Roles = AutorisationsDesDeparts.RolesQuiPeuventProgrammer)]
    public ActionResult<ResultatDeCreationDeDepart> CreerUnDepart(DemandeDeDepart demande)
        => serviceDesDeparts.CreerUnDepart(demande, EmployeConnecte.LireDepuisLaRequete(HttpContext));

    [HttpPost("{identifiantDuDepart:int}/etat")]
    [Authorize(Roles = AutorisationsDesDeparts.RolesQuiPeuventChangerLEtat)]
    public IActionResult ChangerLEtatDuDepart(int identifiantDuDepart, DemandeDeChangementDEtat demande)
    {
        string? erreur = serviceDesDeparts.ChangerLEtatDuDepart(identifiantDuDepart, demande, EmployeConnecte.LireDepuisLaRequete(HttpContext));
        return erreur is null ? Ok("État du départ mis à jour.") : BadRequest(erreur);
    }
}
