using MboaTrip.Commun.Reparations;
using MboaTrip.Commun.Roles;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MboaTrip.Serveur.Fonctionnalites.Reparations;

[ApiController]
[Route("api/reparations")]
[Authorize(Roles = AutorisationsDuTerrain.RolesQuiReparent)]
public class ControleurDesReparations : ControllerBase
{
    private readonly ServiceDesReparations serviceDesReparations;

    public ControleurDesReparations(ServiceDesReparations serviceDesReparations) => this.serviceDesReparations = serviceDesReparations;

    private EmployeConnecte EmployeConnecte => EmployeConnecte.LireDepuisLaRequete(HttpContext);

    [HttpGet]
    public ActionResult<List<InterventionAffichee>> ListerLesInterventions() => serviceDesReparations.ListerLesInterventions();

    [HttpGet("{identifiant:int}")]
    public ActionResult<InterventionAffichee> LireUneIntervention(int identifiant)
    {
        InterventionAffichee? intervention = serviceDesReparations.LireUneIntervention(identifiant);
        return intervention is null ? NotFound("Intervention introuvable.") : intervention;
    }

    [HttpPost]
    public IActionResult OuvrirUneIntervention(DemandeDOuvertureDIntervention demande)
    {
        (string? erreur, int numero) = serviceDesReparations.OuvrirUneIntervention(demande, EmployeConnecte);
        return erreur is null ? Ok($"Intervention n° {numero} ouverte. Le bus est bloqué pour les départs.") : BadRequest(erreur);
    }

    [HttpPost("{identifiant:int}")]
    public IActionResult MettreAJourUneIntervention(int identifiant, DemandeDeMiseAJourDIntervention demande)
        => Repondre(serviceDesReparations.MettreAJourUneIntervention(identifiant, demande, EmployeConnecte), "Intervention mise à jour.");

    [HttpPost("{identifiant:int}/pieces")]
    public IActionResult AjouterUnePiece(int identifiant, DemandeDePiece demande)
        => Repondre(serviceDesReparations.AjouterUnePiece(identifiant, demande, EmployeConnecte), "Pièce ajoutée.");

    [HttpPost("{identifiant:int}/decision")]
    [Authorize(Roles = AutorisationsDuTerrain.RolesQuiValidentLesReparations)]
    public IActionResult DeciderSurLIntervention(int identifiant, DemandeDeDecisionSurLIntervention demande)
        => Repondre(serviceDesReparations.DeciderSurLIntervention(identifiant, demande, EmployeConnecte),
            demande.EstAcceptee ? "Réparation validée : le bus est remis en service." : "Réparation renvoyée au réparateur.");

    private IActionResult Repondre(string? erreur, string messageDeSucces) => erreur is null ? Ok(messageDeSucces) : BadRequest(erreur);
}
