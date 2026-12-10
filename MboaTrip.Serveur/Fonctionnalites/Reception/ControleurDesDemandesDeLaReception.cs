using MboaTrip.Commun.Reception;
using MboaTrip.Commun.Roles;
using MboaTrip.Serveur.Fonctionnalites.ActivityTrace;
using MboaTrip.Serveur.Fonctionnalites.Crud;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MboaTrip.Serveur.Fonctionnalites.Reception;

[ApiController]
[Route("api/reception/demandes")]
[Authorize(Roles = AutorisationsDeLaReception.RolesQuiGerentLesDemandes)]
public class ControleurDesDemandesDeLaReception : ControllerBase
{
    private readonly CrudService<DemandeDeLaReception> crudDesDemandes;
    private readonly ServiceActivityTrace serviceActivityTrace;

    public ControleurDesDemandesDeLaReception(CrudService<DemandeDeLaReception> crudDesDemandes, ServiceActivityTrace serviceActivityTrace)
    {
        this.crudDesDemandes = crudDesDemandes;
        this.serviceActivityTrace = serviceActivityTrace;
    }

    [HttpGet]
    public ActionResult<List<DemandeDeLaReceptionAffichee>> ListerLesDemandes()
        => crudDesDemandes.GetAll().Select(TransformerEnDemandeAffichee).ToList();

    [HttpGet("{identifiant:int}")]
    public ActionResult<DemandeDeLaReceptionAffichee> LireUneDemande(int identifiant)
    {
        DemandeDeLaReception? demande = crudDesDemandes.GetById(identifiant);
        return demande is null ? NotFound("Demande introuvable.") : TransformerEnDemandeAffichee(demande);
    }

    [HttpPost]
    public IActionResult CreerUneDemande(DemandeDeLaReceptionAffichee demandeRecue)
    {
        string? erreur = ReglesDesDemandes.VerifierLaDemande(demandeRecue);
        if (erreur is not null)
            return BadRequest(erreur);

        EmployeConnecte employe = EmployeConnecte.LireDepuisLaRequete(HttpContext);
        var demande = new DemandeDeLaReception { EnregistreeParNom = employe.NomComplet };
        CopierLesChamps(demandeRecue, demande);
        crudDesDemandes.Create(demande);
        serviceActivityTrace.Enregistrer(employe, "Demande à la réception", $"{demande.TypeDeDemande} · {demande.NomDuClient} · {demande.Sujet}");
        return Ok("Demande enregistrée.");
    }

    [HttpPost("{identifiant:int}")]
    public IActionResult ModifierUneDemande(int identifiant, DemandeDeLaReceptionAffichee demandeRecue)
    {
        string? erreur = ReglesDesDemandes.VerifierLaDemande(demandeRecue);
        if (erreur is not null)
            return BadRequest(erreur);
        DemandeDeLaReception? demande = crudDesDemandes.GetById(identifiant);
        if (demande is null)
            return NotFound("Demande introuvable.");

        EmployeConnecte employe = EmployeConnecte.LireDepuisLaRequete(HttpContext);
        CopierLesChamps(demandeRecue, demande);
        demande.TraiteeParNom = employe.NomComplet;
        try
        {
            crudDesDemandes.Update(demande);
        }
        catch (BusinessException erreurMetier)
        {
            return BadRequest(erreurMetier.Message);
        }
        serviceActivityTrace.Enregistrer(employe, "Demande mise à jour", $"n° {identifiant} · {demande.Statut}");
        return Ok("Demande mise à jour.");
    }

    [HttpPost("{identifiant:int}/supprimer")]
    [Authorize(Roles = AutorisationsDeLaReception.RolesQuiPeuventSupprimer)]
    public IActionResult SupprimerUneDemande(int identifiant)
    {
        try
        {
            crudDesDemandes.Delete(identifiant);
        }
        catch (BusinessException erreurMetier)
        {
            return BadRequest(erreurMetier.Message);
        }
        serviceActivityTrace.Enregistrer(EmployeConnecte.LireDepuisLaRequete(HttpContext), "Demande supprimée", $"n° {identifiant}");
        return Ok("Demande supprimée.");
    }

    private static void CopierLesChamps(DemandeDeLaReceptionAffichee source, DemandeDeLaReception destination)
    {
        destination.TypeDeDemande = source.TypeDeDemande;
        destination.NomDuClient = source.NomDuClient.Trim();
        destination.TelephoneDuClient = source.TelephoneDuClient.Trim();
        destination.NumeroDuBillet = source.NumeroDuBillet.Trim().ToUpperInvariant();
        destination.Sujet = source.Sujet.Trim();
        destination.Description = source.Description.Trim();
        destination.Priorite = source.Priorite;
        destination.Statut = source.Statut;
        destination.Reponse = source.Reponse.Trim();
    }

    private static DemandeDeLaReceptionAffichee TransformerEnDemandeAffichee(DemandeDeLaReception demande)
        => new()
        {
            Id = demande.Id,
            TypeDeDemande = demande.TypeDeDemande,
            NomDuClient = demande.NomDuClient,
            TelephoneDuClient = demande.TelephoneDuClient,
            NumeroDuBillet = demande.NumeroDuBillet,
            Sujet = demande.Sujet,
            Description = demande.Description,
            Priorite = demande.Priorite,
            Statut = demande.Statut,
            Reponse = demande.Reponse,
            EnregistreeParNom = demande.EnregistreeParNom,
            TraiteeParNom = demande.TraiteeParNom,
            CreatedAt = demande.CreatedAt,
            UpdatedAt = demande.UpdatedAt
        };
}
