using MboaTrip.Commun.Caisses;
using MboaTrip.Commun.Clients;
using MboaTrip.Commun.Roles;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MboaTrip.Serveur.Fonctionnalites.Caisses;

[ApiController]
[Route("api/caisses")]
[Authorize(Roles = AutorisationsDesCaisses.RolesQuiConsultentLesCaisses)]
public class ControleurDesCaisses : ControllerBase
{
    private readonly ServiceDesCaisses serviceDesCaisses;

    public ControleurDesCaisses(ServiceDesCaisses serviceDesCaisses) => this.serviceDesCaisses = serviceDesCaisses;

    private EmployeConnecte EmployeConnecte => EmployeConnecte.LireDepuisLaRequete(HttpContext);

    [HttpGet("etat")]
    public ActionResult<EtatDesCaisses> LireLEtatDesCaisses() => serviceDesCaisses.LireLEtatDesCaisses(EmployeConnecte);

    [HttpPost("ouvrir")]
    [Authorize(Roles = AutorisationsDesCaisses.RolesQuiTiennentUneCaisse)]
    public IActionResult OuvrirUneCaisse(DemandeDOuvertureDeCaisse demande)
        => Repondre(serviceDesCaisses.OuvrirUneCaisse(demande, EmployeConnecte), "Caisse ouverte.");

    [HttpGet("sessions")]
    public ActionResult<List<SessionDeCaisseAffichee>> ListerLesSessions([FromQuery] int jours = 7)
        => serviceDesCaisses.ListerLesSessions(jours, EmployeConnecte);

    [HttpGet("sessions/{identifiantDeLaSession:int}")]
    public ActionResult<DetailDeLaSessionDeCaisse> LireLeDetailDeLaSession(int identifiantDeLaSession)
    {
        DetailDeLaSessionDeCaisse? detail = serviceDesCaisses.LireLeDetailDeLaSession(identifiantDeLaSession, EmployeConnecte);
        return detail is null ? NotFound("Session de caisse introuvable.") : detail;
    }

    [HttpPost("sessions/{identifiantDeLaSession:int}/depenses")]
    [Authorize(Roles = AutorisationsDesCaisses.RolesQuiTiennentUneCaisse)]
    public IActionResult AjouterUneDepense(int identifiantDeLaSession, DemandeDeDepenseDeCaisse demande)
        => Repondre(serviceDesCaisses.AjouterUneDepense(identifiantDeLaSession, demande, EmployeConnecte), "Dépense enregistrée.");

    [HttpGet("depenses/{identifiantDeLaDepense:int}/recu")]
    public ActionResult<ImageProtegee> LireLeRecuDUneDepense(int identifiantDeLaDepense)
    {
        ImageProtegee? recu = serviceDesCaisses.LireLeRecuDUneDepense(identifiantDeLaDepense, EmployeConnecte);
        return recu is null ? NotFound("Aucun reçu pour cette dépense.") : recu;
    }

    [HttpGet("personnes-de-remise")]
    public ActionResult<List<PersonneQuiPeutRecevoirLaRemise>> ListerLesPersonnesDeRemise()
        => serviceDesCaisses.ListerLesPersonnesQuiPeuventRecevoirLaRemise();

    [HttpPost("sessions/{identifiantDeLaSession:int}/cloturer")]
    [Authorize(Roles = AutorisationsDesCaisses.RolesQuiTiennentUneCaisse)]
    public IActionResult CloturerUneCaisse(int identifiantDeLaSession, DemandeDeClotureDeCaisse demande)
        => Repondre(serviceDesCaisses.CloturerUneCaisse(identifiantDeLaSession, demande, EmployeConnecte), "Caisse clôturée.");

    [HttpPost("sessions/{identifiantDeLaSession:int}/valider-la-remise")]
    [Authorize(Roles = AutorisationsDesCaisses.RolesQuiSurveillentLesCaisses)]
    public IActionResult ValiderLaRemise(int identifiantDeLaSession, DemandeDeValidationDeLaRemise demande)
        => Repondre(serviceDesCaisses.ValiderLaRemise(identifiantDeLaSession, demande, EmployeConnecte), "Remise validée.");

    private IActionResult Repondre(string? erreur, string messageDeSucces) => erreur is null ? Ok(messageDeSucces) : BadRequest(erreur);
}
