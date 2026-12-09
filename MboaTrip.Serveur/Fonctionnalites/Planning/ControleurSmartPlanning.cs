using MboaTrip.Commun.Planning;
using MboaTrip.Commun.Roles;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MboaTrip.Serveur.Fonctionnalites.Planning;

[ApiController]
[Route("api/planning")]
public class ControleurSmartPlanning : ControllerBase
{
    private readonly ServiceSmartPlanning serviceSmartPlanning;

    public ControleurSmartPlanning(ServiceSmartPlanning serviceSmartPlanning) => this.serviceSmartPlanning = serviceSmartPlanning;

    [HttpGet("semaine")]
    [Authorize(Roles = AutorisationsDuPersonnel.RolesQuiPeuventConsulterLePlanning)]
    public ActionResult<List<MissionAffichee>> LireLePlanningDeLaSemaine([FromQuery] DateTime jour)
        => serviceSmartPlanning.LireLePlanningDeLaSemaine(jour);

    [HttpGet("conflits")]
    [Authorize(Roles = AutorisationsDuPersonnel.RolesQuiPeuventConsulterLePlanning)]
    public ActionResult<List<ConflitDePlanning>> DetecterLesConflits() => serviceSmartPlanning.DetecterLesConflits();

    [HttpGet("missions/{identifiantDeLaMission:int}")]
    [Authorize(Roles = AutorisationsDuPersonnel.RolesQuiPeuventConsulterLePlanning)]
    public ActionResult<MissionAffichee> LireUneMission(int identifiantDeLaMission)
    {
        MissionAffichee? mission = serviceSmartPlanning.LireUneMission(identifiantDeLaMission);
        return mission is null ? NotFound("Mission introuvable.") : mission;
    }

    [HttpGet("suggestions")]
    [Authorize(Roles = AutorisationsDuPersonnel.RolesQuiPeuventProgrammerDesMissions)]
    public ActionResult<SuggestionsDePlanning> ProposerDesSuggestions([FromQuery] DateTime debut, [FromQuery] DateTime fin, [FromQuery] string? typeDeBus)
        => serviceSmartPlanning.ProposerDesSuggestions(debut, fin, typeDeBus ?? "");

    [HttpPost("verifier")]
    [Authorize(Roles = AutorisationsDuPersonnel.RolesQuiPeuventProgrammerDesMissions)]
    public ActionResult<List<ProblemeDePlanning>> VerifierUneMission(DemandeDeMission demande)
        => serviceSmartPlanning.VerifierUneMission(demande);

    [HttpPost("missions")]
    [Authorize(Roles = AutorisationsDuPersonnel.RolesQuiPeuventProgrammerDesMissions)]
    public IActionResult ProgrammerUneMission(DemandeDeMission demande)
    {
        string? erreur = serviceSmartPlanning.ProgrammerUneMission(demande, EmployeConnecte.LireDepuisLaRequete(HttpContext));
        return erreur is null ? Ok("Mission programmée.") : BadRequest(erreur);
    }

    [HttpPost("missions/{identifiantDeLaMission:int}/terminer")]
    [Authorize(Roles = AutorisationsDuPersonnel.RolesQuiEvaluentLesMissions)]
    public IActionResult TerminerUneMission(int identifiantDeLaMission, DemandeDeFinDeMission demande)
    {
        string? erreur = serviceSmartPlanning.TerminerUneMission(identifiantDeLaMission, demande, EmployeConnecte.LireDepuisLaRequete(HttpContext));
        return erreur is null ? Ok("Mission terminée.") : BadRequest(erreur);
    }

    [HttpPost("missions/{identifiantDeLaMission:int}/annuler")]
    [Authorize(Roles = AutorisationsDuPersonnel.RolesQuiPeuventProgrammerDesMissions)]
    public IActionResult AnnulerUneMission(int identifiantDeLaMission, DemandeDAnnulation demande)
    {
        string? erreur = serviceSmartPlanning.AnnulerUneMission(identifiantDeLaMission, demande, EmployeConnecte.LireDepuisLaRequete(HttpContext));
        return erreur is null ? Ok("Mission annulée.") : BadRequest(erreur);
    }

    [HttpGet("mes-missions")]
    [Authorize]
    public ActionResult<List<MissionAffichee>> LireMesMissions()
        => serviceSmartPlanning.LireLesMissionsDeLEmploye(EmployeConnecte.LireDepuisLaRequete(HttpContext).Identifiant);
}
