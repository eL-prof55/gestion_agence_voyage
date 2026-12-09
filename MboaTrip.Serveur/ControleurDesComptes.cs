using MboaTrip.Commun.Comptes;
using MboaTrip.Commun.Personnel;
using MboaTrip.Commun.Roles;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MboaTrip.Serveur.Fonctionnalites.Comptes;

[ApiController]
[Route("api/comptes")]
public class ControleurDesComptes : ControllerBase
{
    private readonly ServiceDesComptes serviceDesComptes;

    public ControleurDesComptes(ServiceDesComptes serviceDesComptes) => this.serviceDesComptes = serviceDesComptes;

    [HttpPost("demande")]
    [AllowAnonymous]
    public IActionResult DemanderUnCompte(DemandeDeCompte demande)
    {
        if (demande.RoleDemande != NomsDesRoles.Chauffeur)
            return BadRequest("Seuls les chauffeurs peuvent demander un compte eux-mêmes.");

        string nomDuPoste = Request.Headers[EmployeConnecte.EnTeteDuNomDuPoste].FirstOrDefault() ?? "Poste inconnu";
        string? erreur = serviceDesComptes.EnregistrerUneDemandeDeCompte(demande, nomDuPoste);
        return erreur is null ? Ok("Demande envoyée. L'administrateur doit valider votre compte.") : BadRequest(erreur);
    }

    [HttpPost]
    [Authorize(Roles = NomsDesRoles.Administrateur)]
    public IActionResult CreerUnCompte(DemandeDeCompte demande)
    {
        string? erreur = serviceDesComptes.CreerUnCompteParLAdministrateur(demande, EmployeConnecte.LireDepuisLaRequete(HttpContext));
        return erreur is null ? Ok("Compte créé.") : BadRequest(erreur);
    }

    [HttpGet]
    [Authorize(Roles = NomsDesRoles.Administrateur)]
    public ActionResult<List<CompteAffiche>> ListerLesComptes([FromQuery] string? statut)
        => serviceDesComptes.ListerLesComptes(statut);

    [HttpPost("{identifiantDuCompte:int}/valider")]
    [Authorize(Roles = NomsDesRoles.Administrateur)]
    public IActionResult ValiderUnCompte(int identifiantDuCompte)
    {
        string? erreur = serviceDesComptes.ValiderUnCompte(identifiantDuCompte, EmployeConnecte.LireDepuisLaRequete(HttpContext));
        return erreur is null ? Ok("Compte validé.") : BadRequest(erreur);
    }

    [HttpPost("{identifiantDuCompte:int}/desactiver")]
    [Authorize(Roles = NomsDesRoles.Administrateur)]
    public IActionResult DesactiverUnCompte(int identifiantDuCompte)
    {
        string? erreur = serviceDesComptes.DesactiverUnCompte(identifiantDuCompte, EmployeConnecte.LireDepuisLaRequete(HttpContext));
        return erreur is null ? Ok("Compte désactivé.") : BadRequest(erreur);
    }

    [HttpPost("{identifiantDuCompte:int}/reactiver")]
    [Authorize(Roles = NomsDesRoles.Administrateur)]
    public IActionResult ReactiverUnCompte(int identifiantDuCompte)
    {
        string? erreur = serviceDesComptes.ReactiverUnCompte(identifiantDuCompte, EmployeConnecte.LireDepuisLaRequete(HttpContext));
        return erreur is null ? Ok("Compte réactivé.") : BadRequest(erreur);
    }

    [HttpPost("{identifiantDuCompte:int}/reinitialiser-mot-de-passe")]
    [Authorize(Roles = NomsDesRoles.Administrateur)]
    public IActionResult ReinitialiserLeMotDePasse(int identifiantDuCompte, DemandeDeReinitialisation demande)
    {
        string? erreur = serviceDesComptes.ReinitialiserLeMotDePasse(identifiantDuCompte, demande.MotDePasseTemporaire, EmployeConnecte.LireDepuisLaRequete(HttpContext));
        return erreur is null ? Ok("Mot de passe réinitialisé.") : BadRequest(erreur);
    }
}
