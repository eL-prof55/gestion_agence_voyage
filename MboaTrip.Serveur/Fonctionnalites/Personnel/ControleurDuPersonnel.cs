using MboaTrip.Commun.Personnel;
using MboaTrip.Commun.Roles;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MboaTrip.Serveur.Fonctionnalites.Personnel;

[ApiController]
[Route("api/personnel")]
[Authorize(Roles = AutorisationsDuPersonnel.RolesQuiPeuventGererLePersonnel)]
public class ControleurDuPersonnel : ControllerBase
{
    private readonly ServiceDuPersonnel serviceDuPersonnel;

    public ControleurDuPersonnel(ServiceDuPersonnel serviceDuPersonnel) => this.serviceDuPersonnel = serviceDuPersonnel;

    [HttpGet("{identifiantDeLEmploye:int}")]
    public ActionResult<FicheDEmploye> LireLaFicheDeLEmploye(int identifiantDeLEmploye)
    {
        FicheDEmploye? fiche = serviceDuPersonnel.LireLaFicheDeLEmploye(identifiantDeLEmploye);
        return fiche is null ? NotFound("Employé introuvable.") : fiche;
    }

    [HttpPost("{identifiantDeLEmploye:int}/permis")]
    public IActionResult MettreAJourLePermis(int identifiantDeLEmploye, DemandeDePermis demande)
    {
        string? erreur = serviceDuPersonnel.MettreAJourLePermis(identifiantDeLEmploye, demande, EmployeConnecte.LireDepuisLaRequete(HttpContext));
        return erreur is null ? Ok("Permis enregistré.") : BadRequest(erreur);
    }

    [HttpPost("{identifiantDeLEmploye:int}/incidents")]
    public IActionResult AjouterUnIncident(int identifiantDeLEmploye, DemandeDIncident demande)
    {
        string? erreur = serviceDuPersonnel.AjouterUnIncident(identifiantDeLEmploye, demande, EmployeConnecte.LireDepuisLaRequete(HttpContext));
        return erreur is null ? Ok("Incident enregistré.") : BadRequest(erreur);
    }
}
