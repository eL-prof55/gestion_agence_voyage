using MboaTrip.Commun.Exports;
using MboaTrip.Commun.Roles;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MboaTrip.Serveur.Fonctionnalites.Exports;

[ApiController]
[Route("api/exports")]
[Authorize(Roles = AutorisationsDesExports.RolesQuiExportentLesVentes)]
public class ControleurDesExports : ControllerBase
{
    private readonly ServiceDesExports serviceDesExports;

    public ControleurDesExports(ServiceDesExports serviceDesExports) => this.serviceDesExports = serviceDesExports;

    [HttpGet("ventes")]
    public ActionResult<List<LigneDeVente>> ListerLesVentesDuJour([FromQuery] DateTime? jour)
        => serviceDesExports.ListerLesVentesDuJour(jour ?? DateTime.Today, EmployeConnecte.LireDepuisLaRequete(HttpContext));
}
