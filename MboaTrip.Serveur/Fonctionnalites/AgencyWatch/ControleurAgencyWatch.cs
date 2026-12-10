using MboaTrip.Commun.Rapports;
using MboaTrip.Commun.Roles;
using MboaTrip.Serveur.Fonctionnalites.ActivityTrace;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MboaTrip.Serveur.Fonctionnalites.AgencyWatch;

[ApiController]
[Route("api/agency-watch")]
[Authorize(Roles = AutorisationsDesRapports.RolesQuiGerentAgencyWatch)]
public class ControleurAgencyWatch : ControllerBase
{
    private readonly ServiceAgencyWatch serviceAgencyWatch;
    private readonly ServiceActivityTrace serviceActivityTrace;

    public ControleurAgencyWatch(ServiceAgencyWatch serviceAgencyWatch, ServiceActivityTrace serviceActivityTrace)
    {
        this.serviceAgencyWatch = serviceAgencyWatch;
        this.serviceActivityTrace = serviceActivityTrace;
    }

    [HttpGet("regles")]
    public ActionResult<List<RegleDeSurveillance>> ListerLesRegles() => ServiceAgencyWatch.ToutesLesRegles.ToList();

    [HttpPost("lancer")]
    public ActionResult<ResultatDeLaSurveillance> LancerLaSurveillance()
    {
        ResultatDeLaSurveillance resultat = serviceAgencyWatch.Surveiller();
        serviceActivityTrace.Enregistrer(EmployeConnecte.LireDepuisLaRequete(HttpContext), "Agency Watch lancé à la main",
            $"{resultat.NouvellesAlertes} nouvelle(s) alerte(s)");
        return resultat;
    }
}
