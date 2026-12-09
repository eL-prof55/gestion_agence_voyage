using MboaTrip.Commun.Roles;
using MboaTrip.Commun.Terrain;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MboaTrip.Serveur.Fonctionnalites.Terrain;

[ApiController]
[Route("api/terrain")]
public class ControleurDuTerrain : ControllerBase
{
    private readonly ServiceDuTerrain serviceDuTerrain;

    public ControleurDuTerrain(ServiceDuTerrain serviceDuTerrain) => this.serviceDuTerrain = serviceDuTerrain;

    private EmployeConnecte EmployeConnecte => EmployeConnecte.LireDepuisLaRequete(HttpContext);

    [HttpGet("bus")]
    [Authorize(Roles = AutorisationsDuTerrain.RolesQuiVoientLesSignalements)]
    public ActionResult<List<BusSimple>> ListerLesBus() => serviceDuTerrain.ListerLesBusSimples();

    [HttpPost("signalements")]
    [Authorize(Roles = AutorisationsDuTerrain.RolesQuiSignalent)]
    public IActionResult Signaler(DemandeDeSignalement demande)
    {
        (string? erreur, int numero) = serviceDuTerrain.Signaler(demande, EmployeConnecte);
        return erreur is null ? Ok($"Signalement n° {numero} envoyé. L'agence est prévenue.") : BadRequest(erreur);
    }

    [HttpGet("signalements")]
    [Authorize(Roles = AutorisationsDuTerrain.RolesQuiVoientLesSignalements)]
    public ActionResult<List<SignalementAffiche>> ListerLesSignalements() => serviceDuTerrain.ListerLesSignalements(EmployeConnecte);

    [HttpPost("signalements/{identifiant:int}/prendre-en-charge")]
    [Authorize(Roles = AutorisationsDuTerrain.RolesQuiResolventLesSignalements)]
    public IActionResult PrendreEnCharge(int identifiant)
        => Repondre(serviceDuTerrain.PrendreEnCharge(identifiant, EmployeConnecte), "Signalement pris en charge.");

    [HttpPost("signalements/{identifiant:int}/resoudre")]
    [Authorize(Roles = AutorisationsDuTerrain.RolesQuiResolventLesSignalements)]
    public IActionResult Resoudre(int identifiant, DemandeDeResolution demande)
        => Repondre(serviceDuTerrain.Resoudre(identifiant, demande, EmployeConnecte), "Signalement résolu.");

    [HttpGet("reparateurs")]
    [Authorize(Roles = AutorisationsDuTerrain.RolesQuiAppellentLeReparateur)]
    public ActionResult<List<ReparateurJoignable>> ListerLesReparateursJoignables() => serviceDuTerrain.ListerLesReparateursJoignables();

    [HttpGet("mes-missions-du-jour")]
    [Authorize(Roles = AutorisationsDuTerrain.RolesQuiOntDesMissions)]
    public ActionResult<List<MissionDuJour>> ListerMesMissionsDuJour() => serviceDuTerrain.ListerMesMissionsDuJour(EmployeConnecte);

    [HttpPost("controles")]
    [Authorize(Roles = AutorisationsDuTerrain.RolesQuiControlentLesBus)]
    public IActionResult EnregistrerUnControle(DemandeDeControleAvantDepart demande)
        => Repondre(serviceDuTerrain.EnregistrerUnControle(demande, EmployeConnecte), "Contrôle enregistré. Bon voyage !");

    [HttpGet("controles")]
    [Authorize(Roles = AutorisationsDuTerrain.RolesQuiSuiventLesSignalements)]
    public ActionResult<List<ControleAvantDepartAffiche>> ListerLesDerniersControles() => serviceDuTerrain.ListerLesDerniersControles();

    private IActionResult Repondre(string? erreur, string messageDeSucces) => erreur is null ? Ok(messageDeSucces) : BadRequest(erreur);
}
