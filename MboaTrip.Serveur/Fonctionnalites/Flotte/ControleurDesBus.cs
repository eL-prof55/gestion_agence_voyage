using MboaTrip.Commun.Flotte;
using MboaTrip.Commun.Roles;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MboaTrip.Serveur.Fonctionnalites.Flotte;

[ApiController]
[Route("api/bus")]
public class ControleurDesBus : ControllerBase
{
    private readonly ServiceDesBus serviceDesBus;

    public ControleurDesBus(ServiceDesBus serviceDesBus) => this.serviceDesBus = serviceDesBus;

    [HttpGet]
    [Authorize(Roles = AutorisationsDeLaFlotte.RolesQuiPeuventConsulter)]
    public ActionResult<List<BusAffiche>> ListerLesBus() => serviceDesBus.ListerLesBus();

    [HttpGet("affectables")]
    [Authorize(Roles = AutorisationsDeLaFlotte.RolesQuiPeuventConsulter)]
    public ActionResult<List<BusAffiche>> ListerLesBusAffectables([FromQuery] string? typeDeBus)
        => serviceDesBus.ListerLesBusQuiPeuventEtreAffectes(typeDeBus ?? "");

    [HttpGet("depenses")]
    [Authorize(Roles = AutorisationsDeLaFlotte.RolesQuiSuiventLeCarburantEtLesDepenses)]
    public ActionResult<List<DepenseDeLaFlotte>> ListerLesDepensesDeLaFlotte([FromQuery] DateTime? depuis)
        => serviceDesBus.ListerLesDepensesDeLaFlotte(depuis ?? DateTime.Today.AddDays(-30));

    [HttpGet("entretiens")]
    [Authorize(Roles = AutorisationsDeLaFlotte.RolesQuiPeuventGererLEntretien)]
    public ActionResult<List<EntretienDeLaFlotte>> ListerLesEntretiensDeLaFlotte() => serviceDesBus.ListerLesEntretiensDeLaFlotte();

    [HttpGet("{identifiantDuBus:int}")]
    [Authorize(Roles = AutorisationsDeLaFlotte.RolesQuiPeuventConsulter)]
    public ActionResult<DossierDuBus> LireLeDossierDuBus(int identifiantDuBus)
    {
        DossierDuBus? dossier = serviceDesBus.LireLeDossierDuBus(identifiantDuBus);
        return dossier is null ? NotFound("Bus introuvable.") : dossier;
    }

    [HttpPost]
    [Authorize(Roles = AutorisationsDeLaFlotte.RolesQuiPeuventGererLesBus)]
    public IActionResult AjouterUnBus(DemandeDeBus demande)
        => Repondre(serviceDesBus.AjouterUnBus(demande, EmployeConnecte.LireDepuisLaRequete(HttpContext)), "Bus ajouté à la flotte.");

    [HttpPost("{identifiantDuBus:int}/mise-a-jour")]
    [Authorize(Roles = AutorisationsDeLaFlotte.RolesQuiPeuventGererLEntretien)]
    public IActionResult MettreAJourLeBus(int identifiantDuBus, DemandeDeMiseAJourDuBus demande)
        => Repondre(serviceDesBus.MettreAJourLeBus(identifiantDuBus, demande, EmployeConnecte.LireDepuisLaRequete(HttpContext)), "Bus mis à jour.");

    [HttpPost("{identifiantDuBus:int}/depenses")]
    [Authorize(Roles = AutorisationsDeLaFlotte.RolesQuiPeuventAjouterUneDepense)]
    public IActionResult AjouterUneDepense(int identifiantDuBus, DemandeDeDepense demande)
        => Repondre(serviceDesBus.AjouterUneDepense(identifiantDuBus, demande, EmployeConnecte.LireDepuisLaRequete(HttpContext)), "Dépense enregistrée.");

    [HttpPost("{identifiantDuBus:int}/documents")]
    [Authorize(Roles = AutorisationsDeLaFlotte.RolesQuiPeuventGererLesBus)]
    public IActionResult AjouterUnDocument(int identifiantDuBus, DemandeDeDocument demande)
        => Repondre(serviceDesBus.AjouterUnDocument(identifiantDuBus, demande, EmployeConnecte.LireDepuisLaRequete(HttpContext)), "Document enregistré.");

    [HttpPost("{identifiantDuBus:int}/entretiens")]
    [Authorize(Roles = AutorisationsDeLaFlotte.RolesQuiPeuventGererLEntretien)]
    public IActionResult PlanifierUnEntretien(int identifiantDuBus, DemandeDEntretien demande)
        => Repondre(serviceDesBus.PlanifierUnEntretien(identifiantDuBus, demande, EmployeConnecte.LireDepuisLaRequete(HttpContext)), "Entretien planifié.");

    [HttpPost("entretiens/{identifiantDeLEntretien:int}/effectue")]
    [Authorize(Roles = AutorisationsDeLaFlotte.RolesQuiPeuventGererLEntretien)]
    public IActionResult MarquerLEntretienCommeEffectue(int identifiantDeLEntretien)
        => Repondre(serviceDesBus.MarquerLEntretienCommeEffectue(identifiantDeLEntretien, EmployeConnecte.LireDepuisLaRequete(HttpContext)), "Entretien marqué comme effectué.");

    private IActionResult Repondre(string? erreur, string messageDeSucces)
        => erreur is null ? Ok(messageDeSucces) : BadRequest(erreur);
}
