using System.Diagnostics;
using System.Reflection;
using MboaTrip.Commun.Connexion;
using MboaTrip.Serveur.BaseDeDonnees;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MboaTrip.Serveur.Fonctionnalites.Connexion;

[ApiController]
[Route("api/etat")]
[AllowAnonymous]
public class ControleurDeLEtatDuServeur : ControllerBase
{
    private static readonly DateTime HeureDeDemarrageDuServeur = Process.GetCurrentProcess().StartTime;

    private readonly BaseDeDonneesMboaTrip baseDeDonnees;

    public ControleurDeLEtatDuServeur(BaseDeDonneesMboaTrip baseDeDonnees) => this.baseDeDonnees = baseDeDonnees;

    [HttpGet]
    public ActionResult<EtatDuServeur> LireLEtatDuServeur()
    {
        bool laBaseDeDonneesRepond;
        try
        {
            laBaseDeDonneesRepond = baseDeDonnees.Database.CanConnect();
        }
        catch (Exception)
        {
            laBaseDeDonneesRepond = false;
        }

        string versionDuServeur = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0";
        int minutesDeFonctionnement = (int)(DateTime.Now - HeureDeDemarrageDuServeur).TotalMinutes;
        return new EtatDuServeur(laBaseDeDonneesRepond, DateTime.Now, versionDuServeur, minutesDeFonctionnement);
    }
}
