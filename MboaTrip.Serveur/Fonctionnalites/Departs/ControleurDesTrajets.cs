using MboaTrip.Commun.Departs;
using MboaTrip.Commun.Roles;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MboaTrip.Serveur.Fonctionnalites.Departs;

[ApiController]
[Route("api/trajets")]
public class ControleurDesTrajets : ControllerBase
{
    private readonly ServiceDesTrajets serviceDesTrajets;

    public ControleurDesTrajets(ServiceDesTrajets serviceDesTrajets) => this.serviceDesTrajets = serviceDesTrajets;

    [HttpGet]
    [Authorize]
    public ActionResult<List<TrajetAffiche>> ListerLesTrajets([FromQuery] bool seulementActifs = true)
        => serviceDesTrajets.ListerLesTrajets(seulementActifs);

    [HttpPost]
    [Authorize(Roles = AutorisationsDesDeparts.RolesQuiGerentLesTrajets)]
    public IActionResult AjouterUnTrajet(DemandeDeTrajet demande)
    {
        string? erreur = serviceDesTrajets.AjouterUnTrajet(demande, EmployeConnecte.LireDepuisLaRequete(HttpContext));
        return erreur is null ? Ok("Trajet ajouté.") : BadRequest(erreur);
    }

    [HttpPost("{identifiantDuTrajet:int}")]
    [Authorize(Roles = AutorisationsDesDeparts.RolesQuiGerentLesTrajets)]
    public IActionResult ModifierUnTrajet(int identifiantDuTrajet, DemandeDeTrajet demande)
    {
        string? erreur = serviceDesTrajets.ModifierUnTrajet(identifiantDuTrajet, demande, EmployeConnecte.LireDepuisLaRequete(HttpContext));
        return erreur is null ? Ok("Trajet modifié.") : BadRequest(erreur);
    }
}
