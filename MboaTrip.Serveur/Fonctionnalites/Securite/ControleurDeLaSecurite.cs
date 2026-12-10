using MboaTrip.Commun.Comptes;
using MboaTrip.Commun.Roles;
using MboaTrip.Commun.Securite;
using MboaTrip.Serveur.BaseDeDonnees;
using MboaTrip.Serveur.Fonctionnalites.ActivityTrace;
using MboaTrip.Serveur.Fonctionnalites.Sauvegardes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MboaTrip.Serveur.Fonctionnalites.Securite;

[ApiController]
[Route("api/securite")]
[Authorize]
public class ControleurDeLaSecurite : ControllerBase
{
    private readonly ServiceDeLaDoubleAuthentification serviceDeLaDoubleAuthentification;
    private readonly ServiceDesSauvegardes serviceDesSauvegardes;
    private readonly ParametresDesSauvegardes parametresDesSauvegardes;
    private readonly BaseDeDonneesMboaTrip baseDeDonnees;
    private readonly ServiceActivityTrace serviceActivityTrace;

    public ControleurDeLaSecurite(ServiceDeLaDoubleAuthentification serviceDeLaDoubleAuthentification, ServiceDesSauvegardes serviceDesSauvegardes,
        ParametresDesSauvegardes parametresDesSauvegardes, BaseDeDonneesMboaTrip baseDeDonnees, ServiceActivityTrace serviceActivityTrace)
    {
        this.serviceDeLaDoubleAuthentification = serviceDeLaDoubleAuthentification;
        this.serviceDesSauvegardes = serviceDesSauvegardes;
        this.parametresDesSauvegardes = parametresDesSauvegardes;
        this.baseDeDonnees = baseDeDonnees;
        this.serviceActivityTrace = serviceActivityTrace;
    }

    private EmployeConnecte EmployeConnecte => EmployeConnecte.LireDepuisLaRequete(HttpContext);

    [HttpGet("ma-double-authentification")]
    public ActionResult<EtatDeMaDoubleAuthentification> LireMaDoubleAuthentification() => serviceDeLaDoubleAuthentification.LireLEtat(EmployeConnecte);

    [HttpPost("ma-double-authentification/preparer")]
    public ActionResult<PreparationDeLaDoubleAuthentification> PreparerMaDoubleAuthentification()
    {
        try
        {
            return serviceDeLaDoubleAuthentification.Preparer(EmployeConnecte);
        }
        catch (InvalidOperationException erreur)
        {
            return BadRequest(erreur.Message);
        }
    }

    [HttpPost("ma-double-authentification/activer")]
    public IActionResult ActiverMaDoubleAuthentification(DemandeDeCode demande)
        => Repondre(serviceDeLaDoubleAuthentification.Activer(EmployeConnecte, demande.Code), "Double authentification activée.");

    [HttpPost("ma-double-authentification/desactiver")]
    public IActionResult DesactiverMaDoubleAuthentification(DemandeDeDesactivation demande)
        => Repondre(serviceDeLaDoubleAuthentification.Desactiver(EmployeConnecte, demande), "Double authentification désactivée.");

    [HttpGet("tableau")]
    [Authorize(Roles = AutorisationsDeLaSecurite.RolesQuiGerentLaSecuriteDeLAgence)]
    public ActionResult<TableauDeLaSecurite> LireLeTableau()
    {
        List<int> comptesAvecDoubleAuthentification = baseDeDonnees.DoublesAuthentifications
            .Where(reglage => reglage.EstActivee)
            .Select(reglage => reglage.EmployeId)
            .ToList();
        DateTime maintenant = DateTime.Now;
        List<CompteEtSaSecurite> comptes = baseDeDonnees.Employes
            .Where(employe => employe.Statut == StatutsDuCompte.Actif)
            .OrderBy(employe => employe.Role).ThenBy(employe => employe.Nom)
            .ToList()
            .Select(employe => new CompteEtSaSecurite(employe.Id, employe.NomComplet, employe.Role, comptesAvecDoubleAuthentification.Contains(employe.Id),
                employe.DateDeDerniereConnexion, employe.BloqueJusquA > maintenant))
            .ToList();
        DateTime depuis = maintenant.AddDays(-7);
        List<TentativeEchoueeAffichee> tentatives = baseDeDonnees.TentativesDeConnexion
            .Where(tentative => !tentative.Reussie && tentative.DateEtHeure >= depuis)
            .OrderByDescending(tentative => tentative.DateEtHeure)
            .Take(50)
            .Select(tentative => new TentativeEchoueeAffichee(tentative.DateEtHeure, tentative.IdentifiantSaisi, tentative.NomDuPoste, tentative.AdresseIp))
            .ToList();
        return new TableauDeLaSecurite(serviceDesSauvegardes.ListerLesSauvegardes(), comptes, tentatives,
            parametresDesSauvegardes.DossierDesSauvegardes, parametresDesSauvegardes.HeureDeLaSauvegarde.ToString(@"hh\:mm"), parametresDesSauvegardes.JoursDeConservation);
    }

    [HttpPost("comptes/{identifiantDeLEmploye:int}/reinitialiser-double-authentification")]
    [Authorize(Roles = AutorisationsDeLaSecurite.RolesQuiGerentLaSecuriteDeLAgence)]
    public IActionResult ReinitialiserLaDoubleAuthentification(int identifiantDeLEmploye)
        => Repondre(serviceDeLaDoubleAuthentification.ReinitialiserPourUnEmploye(identifiantDeLEmploye, EmployeConnecte),
            "Double authentification réinitialisée : l'employé devra la réactiver avec son nouveau téléphone.");

    [HttpPost("sauvegardes")]
    [Authorize(Roles = AutorisationsDeLaSecurite.RolesQuiGerentLaSecuriteDeLAgence)]
    public async Task<IActionResult> SauvegarderMaintenant()
    {
        string? erreur = await serviceDesSauvegardes.FaireUneSauvegardeAsync($"Manuelle · {EmployeConnecte.NomComplet}");
        serviceActivityTrace.Enregistrer(EmployeConnecte, "Sauvegarde manuelle", erreur ?? "réussie");
        return Repondre(erreur, $"Sauvegarde chiffrée enregistrée dans {parametresDesSauvegardes.DossierDesSauvegardes}.");
    }

    [HttpPost("sauvegardes/{identifiantDeLaSauvegarde:int}/preparer-la-restauration")]
    [Authorize(Roles = AutorisationsDeLaSecurite.RolesQuiGerentLaSecuriteDeLAgence)]
    public IActionResult PreparerLaRestauration(int identifiantDeLaSauvegarde)
    {
        string? erreur = serviceDesSauvegardes.PreparerLaRestauration(identifiantDeLaSauvegarde, out string dossierDeRestauration);
        serviceActivityTrace.Enregistrer(EmployeConnecte, "Restauration préparée", erreur ?? dossierDeRestauration);
        return Repondre(erreur,
            $"Sauvegarde déchiffrée sur le PC serveur dans {dossierDeRestauration}. Suivez le fichier LISEZ-MOI.txt qui s'y trouve, puis supprimez ce dossier.");
    }

    private IActionResult Repondre(string? erreur, string messageDeSucces) => erreur is null ? Ok(messageDeSucces) : BadRequest(erreur);
}
