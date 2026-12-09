using MboaTrip.Commun.BusHealth;
using MboaTrip.Commun.Roles;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MboaTrip.Serveur.Fonctionnalites.BusHealth;

[ApiController]
[Route("api/bus-health")]
[Authorize(Roles = AutorisationsDeLaFlotte.RolesQuiConsultentBusHealth)]
public class ControleurBusHealth : ControllerBase
{
    private readonly ServiceBusHealth serviceBusHealth;

    public ControleurBusHealth(ServiceBusHealth serviceBusHealth) => this.serviceBusHealth = serviceBusHealth;

    [HttpGet]
    public ActionResult<List<AlerteBusHealth>> LireLesAlertesDeLaFlotte()
        => serviceBusHealth.CalculerLesAlertesDeTouteLaFlotte();
}
