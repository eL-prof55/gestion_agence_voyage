using MboaTrip.Commun.Gps;
using MboaTrip.Commun.Roles;
using MboaTrip.Serveur.Fonctionnalites.ActivityTrace;
using MboaTrip.Serveur.Fonctionnalites.Crud;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MboaTrip.Serveur.Fonctionnalites.Gps;

[ApiController]
[Route("api/gps")]
[Authorize]
public class ControleurDuGps : ControllerBase
{
    private readonly ServiceDuSuiviGps serviceDuSuiviGps;
    private readonly CrudService<ZoneDeVitesse> crudDesZones;
    private readonly ServiceActivityTrace serviceActivityTrace;
    private readonly ServiceDesItineraires serviceDesItineraires;

    public ControleurDuGps(ServiceDuSuiviGps serviceDuSuiviGps, CrudService<ZoneDeVitesse> crudDesZones, ServiceActivityTrace serviceActivityTrace,
        ServiceDesItineraires serviceDesItineraires)
    {
        this.serviceDesItineraires = serviceDesItineraires;
        this.serviceDuSuiviGps = serviceDuSuiviGps;
        this.crudDesZones = crudDesZones;
        this.serviceActivityTrace = serviceActivityTrace;
    }

    private EmployeConnecte EmployeConnecte => EmployeConnecte.LireDepuisLaRequete(HttpContext);

    [HttpGet("parametres-de-conduite")]
    public ActionResult<ParametresDeConduite> LireLesParametresDeConduite() => serviceDuSuiviGps.LireLesParametresDeConduite();

    [HttpPost("positions")]
    [Authorize(Roles = AutorisationsDuGps.RolesQuiEnvoientLeurPosition)]
    public ActionResult<ReponseALEnvoiDesPositions> EnvoyerDesPositions(LotDePositions lot)
    {
        (string? erreur, ReponseALEnvoiDesPositions? reponse) = serviceDuSuiviGps.EnregistrerDesPositions(lot, EmployeConnecte);
        return erreur is null ? reponse! : BadRequest(erreur);
    }

    [HttpGet("carte")]
    [Authorize(Roles = AutorisationsDuGps.RolesQuiSuiventLesBus)]
    public ActionResult<List<BusSurLaCarte>> ListerLesBusSurLaCarte() => serviceDuSuiviGps.ListerLesBusSurLaCarte();

    [HttpGet("missions/{identifiantDeLaMission:int}/trajet")]
    [Authorize(Roles = AutorisationsDuGps.RolesQuiSuiventLesBus)]
    public ActionResult<List<PointDuTrajet>> LireLeTrajet(int identifiantDeLaMission) => serviceDuSuiviGps.LireLeTrajetDUneMission(identifiantDeLaMission);

    [HttpGet("voyages")]
    [Authorize(Roles = AutorisationsDuGps.RolesQuiVoientLesItineraires)]
    public ActionResult<List<VoyageAVenir>> ListerLesVoyages() => serviceDesItineraires.ListerLesVoyages(EmployeConnecte);

    [HttpGet("voyages/{identifiantDeLaMission:int}/itineraire")]
    [Authorize(Roles = AutorisationsDuGps.RolesQuiVoientLesItineraires)]
    public async Task<ActionResult<ItineraireDuVoyage>> LireLItineraire(int identifiantDeLaMission)
    {
        (string? erreur, ItineraireDuVoyage? itineraire) = await serviceDesItineraires.LireLItineraireAsync(identifiantDeLaMission, EmployeConnecte);
        return erreur is null ? itineraire! : BadRequest(erreur);
    }

    [HttpGet("zones")]
    public ActionResult<List<ZoneDeVitesseAffichee>> ListerLesZones() => serviceDuSuiviGps.ListerLesZones();

    [HttpPost("zones")]
    [Authorize(Roles = AutorisationsDuGps.RolesQuiGerentLesZones)]
    public IActionResult CreerUneZone(ZoneDeVitesseAffichee zoneRecue)
    {
        if (ServiceDuSuiviGps.VerifierLaZone(zoneRecue) is string erreur)
            return BadRequest(erreur);
        var zone = new ZoneDeVitesse();
        ServiceDuSuiviGps.CopierLaZone(zoneRecue, zone);
        crudDesZones.Create(zone);
        serviceActivityTrace.Enregistrer(EmployeConnecte, "Zone de vitesse ajoutée", $"{zone.TypeDeZone} « {zone.Nom} » · {zone.VitesseLimiteEnKmH} km/h");
        return Ok("Zone ajoutée.");
    }

    [HttpPost("zones/{identifiant:int}")]
    [Authorize(Roles = AutorisationsDuGps.RolesQuiGerentLesZones)]
    public IActionResult ModifierUneZone(int identifiant, ZoneDeVitesseAffichee zoneRecue)
    {
        if (ServiceDuSuiviGps.VerifierLaZone(zoneRecue) is string erreur)
            return BadRequest(erreur);
        ZoneDeVitesse? zone = crudDesZones.GetById(identifiant);
        if (zone is null)
            return NotFound("Zone introuvable.");
        ServiceDuSuiviGps.CopierLaZone(zoneRecue, zone);
        try
        {
            crudDesZones.Update(zone);
        }
        catch (BusinessException erreurMetier)
        {
            return BadRequest(erreurMetier.Message);
        }
        serviceActivityTrace.Enregistrer(EmployeConnecte, "Zone de vitesse modifiée", $"n° {identifiant} · {zone.Nom}");
        return Ok("Zone modifiée.");
    }

    [HttpPost("zones/{identifiant:int}/supprimer")]
    [Authorize(Roles = AutorisationsDuGps.RolesQuiGerentLesZones)]
    public IActionResult SupprimerUneZone(int identifiant)
    {
        try
        {
            crudDesZones.Delete(identifiant);
        }
        catch (BusinessException erreurMetier)
        {
            return BadRequest(erreurMetier.Message);
        }
        serviceActivityTrace.Enregistrer(EmployeConnecte, "Zone de vitesse supprimée", $"n° {identifiant}");
        return Ok("Zone supprimée.");
    }
}
