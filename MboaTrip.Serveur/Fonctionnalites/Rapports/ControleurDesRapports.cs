using MboaTrip.Commun.Rapports;
using MboaTrip.Commun.Roles;
using MboaTrip.Serveur.Fonctionnalites.Emails;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MboaTrip.Serveur.Fonctionnalites.Rapports;

[ApiController]
[Route("api/rapports")]
[Authorize(Roles = AutorisationsDesRapports.RolesQuiConsultentLesRapports)]
public class ControleurDesRapports : ControllerBase
{
    private readonly ServiceDesRapports serviceDesRapports;
    private readonly ServiceDEnvoiDesEmails serviceDEnvoiDesEmails;
    private readonly ParametresDesRapports parametres;

    public ControleurDesRapports(ServiceDesRapports serviceDesRapports, ServiceDEnvoiDesEmails serviceDEnvoiDesEmails, ParametresDesRapports parametres)
    {
        this.serviceDesRapports = serviceDesRapports;
        this.serviceDEnvoiDesEmails = serviceDEnvoiDesEmails;
        this.parametres = parametres;
    }

    [HttpGet("apercu")]
    public ActionResult<RapportDeLActivite> LireUnApercu([FromQuery] string type, [FromQuery] DateTime debut, [FromQuery] DateTime fin)
    {
        string? erreur = ServiceDesRapports.VerifierLaPeriode(type, debut, fin);
        return erreur is null ? serviceDesRapports.ConstruireLeRapport(type, debut, fin) : BadRequest(erreur);
    }

    [HttpPost("generer")]
    public async Task<ActionResult<RapportGenereAffiche>> GenererUnRapport(DemandeDeRapport demande)
    {
        EmployeConnecte employe = EmployeConnecte.LireDepuisLaRequete(HttpContext);
        (string? erreur, RapportGenereAffiche? rapport) = await serviceDesRapports.GenererEtEnregistrerAsync(demande, employe.NomComplet, employe);
        return erreur is null ? rapport! : BadRequest(erreur);
    }

    [HttpGet("historique")]
    public ActionResult<List<RapportGenereAffiche>> ListerLesRapportsGeneres() => serviceDesRapports.ListerLesRapportsGeneres();

    [HttpGet("{identifiantDuRapport:int}/pdf")]
    public ActionResult<DocumentPdf> LireLePdf(int identifiantDuRapport)
    {
        DocumentPdf? document = serviceDesRapports.LireLePdf(identifiantDuRapport, EmployeConnecte.LireDepuisLaRequete(HttpContext));
        return document is null ? NotFound("Rapport introuvable.") : document;
    }

    [HttpGet("etat-des-emails")]
    public ActionResult<EtatDeLEnvoiDesEmails> LireLEtatDesEmails()
        => new EtatDeLEnvoiDesEmails(serviceDEnvoiDesEmails.EstConfigure, serviceDEnvoiDesEmails.NombreDeDestinataires,
            parametres.HeureDuRapportJournalier.ToString(@"hh\:mm"));
}
