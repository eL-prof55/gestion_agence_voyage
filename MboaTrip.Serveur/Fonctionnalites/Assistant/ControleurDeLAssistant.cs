using MboaTrip.Commun.Assistant;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MboaTrip.Serveur.Fonctionnalites.Assistant;

[ApiController]
[Route("api/assistant")]
[Authorize]
public class ControleurDeLAssistant : ControllerBase
{
    private readonly ServiceDeLAssistantIA serviceDeLAssistantIA;

    public ControleurDeLAssistant(ServiceDeLAssistantIA serviceDeLAssistantIA) => this.serviceDeLAssistantIA = serviceDeLAssistantIA;

    [HttpGet("etat")]
    public ActionResult<EtatDeLAssistant> LireLEtat() => serviceDeLAssistantIA.LireLEtat(EmployeConnecte.LireDepuisLaRequete(HttpContext).Role);

    [HttpPost("question")]
    public async Task<ActionResult<ReponseDeLAssistant>> PoserUneQuestion(DemandeALAssistant demande)
    {
        (string? erreur, ReponseDeLAssistant? reponse) = await serviceDeLAssistantIA.PoserUneQuestionAsync(demande, EmployeConnecte.LireDepuisLaRequete(HttpContext));
        return erreur is null ? reponse! : BadRequest(erreur);
    }
}
