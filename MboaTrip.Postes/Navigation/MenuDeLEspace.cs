using MboaTrip.Postes.Ecrans.Exports;
using MboaTrip.Postes.Ecrans.Profil;
using MboaTrip.Commun.Roles;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Session;
using MboaTrip.Postes.Ecrans.Accueil;
using MboaTrip.Postes.Ecrans.Alertes;
using MboaTrip.Postes.Ecrans.Assistant;
using MboaTrip.Postes.Ecrans.Billets;
using MboaTrip.Postes.Ecrans.BusHealth;
using MboaTrip.Postes.Ecrans.Caisses;
using MboaTrip.Postes.Ecrans.Clients;
using MboaTrip.Postes.Ecrans.Departs;
using MboaTrip.Postes.Ecrans.Flotte;
using MboaTrip.Postes.Ecrans.Gps;
using MboaTrip.Postes.Ecrans.Information;
using MboaTrip.Postes.Ecrans.Personnel;
using MboaTrip.Postes.Ecrans.Planning;
using MboaTrip.Postes.Ecrans.Rapports;
using MboaTrip.Postes.Ecrans.Reception;
using MboaTrip.Postes.Ecrans.Reparations;
using MboaTrip.Postes.Ecrans.Securite;
using MboaTrip.Postes.Ecrans.Terrain;

namespace MboaTrip.Postes.Navigation;

public record EntreeDuMenu(string Libelle, Func<ThemeDeLApplication, NavigateurDeLEspace, PageDeLEspace> CreerLaPage);

public static class MenuDeLEspace
{
    public const string LibelleAccueil = "Accueil";
    public const string LibellePersonnel = "Personnel";
    public const string LibelleSmartPlanning = "Smart Planning";
    public const string LibelleMonPlanning = "Mon planning";
    public const string LibelleGuichet = "Vendre un billet";
    public const string LibellePreReservation = "Pré-réserver";
    public const string LibelleBillets = "Billets";
    public const string LibelleVerification = "Vérifier un billet";
    public const string LibelleBagages = "Bagages";
    public const string LibelleClients = "Clients";
    public const string LibelleDemandes = "Demandes et réclamations";
    public const string LibelleDeparts = "Départs";
    public const string LibelleTrajets = "Trajets et tarifs";
    public const string LibelleFlotte = "Flotte des bus";
    public const string LibelleBusHealth = "Bus Health";
    public const string LibelleEntretien = "Entretien des bus";
    public const string LibelleCarburantEtDepenses = "Carburant et dépenses";
    public const string LibelleMaCaisse = "Ma caisse";
    public const string LibelleCaisses = "Caisses et écarts";
    public const string LibelleAlertes = "Alertes";
    public const string LibelleMissionDuJour = "Ma mission du jour";
    public const string LibelleSignaler = "Signaler un problème";
    public const string LibelleAppelerLeReparateur = "Appeler le réparateur";
    public const string LibelleSignalements = "Pannes et signalements";
    public const string LibelleInterventions = "Interventions mécaniques";
    public const string LibelleTableauDInformation = "Tableau des départs";
    public const string LibelleRapports = "Rapports";
    public const string LibelleAgencyWatch = "Agency Watch";
    public const string LibelleSuiviDesBus = "Suivi GPS des bus";
    public const string LibelleZonesDeVitesse = "Radars et zones de vitesse";
    public const string LibelleMaRoute = "Ma route";
    public const string LibelleItineraires = "Itinéraires des voyages";
    public const string LibelleAssistant = "Assistant IA";
    public const string LibelleMaSecurite = "Ma sécurité";
    public const string LibelleMonProfil = "Mon profil";
    public const string LibelleExportDesVentes = "Export des ventes (Excel)";
    public const string LibelleSecuriteDeLAgence = "Sécurité de l'agence";

    public static IReadOnlyList<EntreeDuMenu> EntreesPourLEspace(EspaceDeTravail espace)
    {
        string role = espace.RoleConcerne;
        var entrees = new List<EntreeDuMenu>
        {
            new(LibelleAccueil, (theme, navigateur) => new PageDAccueil(espace, theme, navigateur))
        };

        if (AutorisationsDuPersonnel.LeRoleEstDansLaListe(role, AutorisationsDuPersonnel.RolesQuiPeuventGererLePersonnel))
            entrees.Add(new(LibellePersonnel, (theme, navigateur) => new PageDuPersonnel(theme, navigateur)));

        if (AutorisationsDuPersonnel.LeRoleEstDansLaListe(role, AutorisationsDuPersonnel.RolesQuiPeuventConsulterLePlanning))
            entrees.Add(new(LibelleSmartPlanning, (theme, navigateur) => new PageSmartPlanning(theme, navigateur)));

        if (role is NomsDesRoles.Chauffeur or NomsDesRoles.Hotesse)
            entrees.Add(new(LibelleMaRoute, (theme, navigateur) => new PageDeMaRoute(LibelleMaRoute, theme, navigateur)));
        else if (AutorisationsDuGps.LeRoleEstDansLaListe(role, AutorisationsDuGps.RolesQuiVoientLesItineraires))
            entrees.Add(new(LibelleItineraires, (theme, navigateur) => new PageDeMaRoute(LibelleItineraires, theme, navigateur)));

        if (AutorisationsDuGps.LeRoleEstDansLaListe(role, AutorisationsDuGps.RolesQuiSuiventLesBus))
            entrees.Add(new(LibelleSuiviDesBus, (theme, navigateur) => new PageDuSuiviDesBus(theme, navigateur)));

        if (AutorisationsDuGps.LeRoleEstDansLaListe(role, AutorisationsDuGps.RolesQuiGerentLesZones))
            entrees.Add(new(LibelleZonesDeVitesse, (theme, navigateur) => new PageDesZonesDeVitesse(theme, navigateur)));

        if (AutorisationsDesRapports.LeRoleEstDansLaListe(role, AutorisationsDesRapports.RolesQuiConsultentLesRapports))
            entrees.Add(new(LibelleRapports, (theme, navigateur) => new PageDesRapports(theme, navigateur)));

        if (AutorisationsDesRapports.LeRoleEstDansLaListe(role, AutorisationsDesRapports.RolesQuiGerentAgencyWatch))
            entrees.Add(new(LibelleAgencyWatch, (theme, navigateur) => new PageAgencyWatch(theme, navigateur)));

        if (AutorisationsDesCaisses.LeRoleEstDansLaListe(role, AutorisationsDesCaisses.RolesQuiRecoiventLesAlertes))
            entrees.Add(new(LibelleAlertes, (theme, navigateur) => new PageDesAlertes(theme, navigateur)));

        if (role is NomsDesRoles.Hotesse or NomsDesRoles.Chauffeur)
            entrees.Add(new(LibelleMissionDuJour, (theme, navigateur) => new PageDeMesMissionsDuJour(theme, navigateur)));

        if (role is NomsDesRoles.Chauffeur or NomsDesRoles.Hotesse)
            entrees.Add(new(LibelleAppelerLeReparateur, (theme, navigateur) => new PageDAppelDuReparateur(theme, navigateur)));

        if (role != NomsDesRoles.Administrateur && AutorisationsDuTerrain.LeRoleEstDansLaListe(role, AutorisationsDuTerrain.RolesQuiSignalent))
            entrees.Add(new(LibelleSignaler, (theme, navigateur) => new PageDeSignalement(theme, navigateur)));

        if (AutorisationsDuTerrain.LeRoleEstDansLaListe(role, AutorisationsDuTerrain.RolesQuiSuiventLesSignalements))
            entrees.Add(new(LibelleSignalements, (theme, navigateur) => new PageDesSignalements(theme, navigateur)));

        if (AutorisationsDuTerrain.LeRoleEstDansLaListe(role, AutorisationsDuTerrain.RolesQuiReparent))
            entrees.Add(new(LibelleInterventions, (theme, navigateur) => new PageDesInterventions(theme, navigateur)));

        if (AutorisationsDuTerrain.LeRoleEstDansLaListe(role, AutorisationsDuTerrain.RolesQuiAffichentLeTableauDInformation))
            entrees.Add(new(LibelleTableauDInformation, (theme, navigateur) => new PageDuTableauDInformation(theme, navigateur)));

        if (role == NomsDesRoles.Caissiere)
            entrees.Add(new(LibelleMaCaisse, (theme, navigateur) => new PageDeMaCaisse(theme, navigateur)));

        if (AutorisationsDesCaisses.LeRoleEstDansLaListe(role, AutorisationsDesCaisses.RolesQuiConsultentLesCaisses))
            entrees.Add(new(LibelleCaisses, (theme, navigateur) => new PageDesSessionsDeCaisse(theme, navigateur)));

        if (AutorisationsDesBillets.LeRoleEstDansLaListe(role, AutorisationsDesBillets.RolesQuiPeuventPreReserver))
            entrees.Add(new(SessionDuPoste.Role == NomsDesRoles.Receptionniste ? LibellePreReservation : LibelleGuichet,
                (theme, navigateur) => new PageDuGuichet(theme, navigateur)));

        if (AutorisationsDesBillets.LeRoleEstDansLaListe(role, AutorisationsDesBillets.RolesQuiPeuventConsulter))
            entrees.Add(new(LibelleBillets, (theme, navigateur) => new PageDesBillets(theme, navigateur)));

        if (AutorisationsDesBillets.LeRoleEstDansLaListe(role, AutorisationsDesBillets.RolesQuiPeuventVerifier))
            entrees.Add(new(LibelleVerification, (theme, navigateur) => new PageDeVerificationDesBillets(theme, navigateur)));

        if (AutorisationsDesBillets.LeRoleEstDansLaListe(role, AutorisationsDesBillets.RolesQuiGerentLesBagages))
            entrees.Add(new(LibelleBagages, (theme, navigateur) => new PageDesBagages(theme, navigateur)));

        if (AutorisationsDesClients.LeRoleEstDansLaListe(role, AutorisationsDesClients.RolesQuiPeuventGererLesClients))
            entrees.Add(new(LibelleClients, (theme, navigateur) => new PageDesClients(theme, navigateur)));

        if (AutorisationsDeLaReception.LeRoleEstDansLaListe(role, AutorisationsDeLaReception.RolesQuiGerentLesDemandes))
            entrees.Add(new(LibelleDemandes, (theme, navigateur) => new PageDesDemandesDeLaReception(theme, navigateur)));

        if (AutorisationsDesDeparts.LeRoleEstDansLaListe(role, AutorisationsDesDeparts.RolesQuiPeuventConsulter))
            entrees.Add(new(LibelleDeparts, (theme, navigateur) => new PageDesDeparts(theme, navigateur)));

        if (AutorisationsDesDeparts.LeRoleEstDansLaListe(role, AutorisationsDesDeparts.RolesQuiGerentLesTrajets))
            entrees.Add(new(LibelleTrajets, (theme, navigateur) => new PageDesTrajets(theme, navigateur)));

        if (AutorisationsDuPersonnel.LeRoleEstDansLaListe(role, AutorisationsDuPersonnel.RolesQuiPartentEnMission))
            entrees.Add(new(LibelleMonPlanning, (theme, navigateur) => new PageMonPlanning(theme, navigateur)));

        if (AutorisationsDeLaFlotte.LeRoleEstDansLaListe(role, AutorisationsDeLaFlotte.RolesQuiVoientLeMenuDeLaFlotte))
            entrees.Add(new(LibelleFlotte, (theme, navigateur) => new PageDeLaFlotte(theme, navigateur)));

        if (AutorisationsDeLaFlotte.LeRoleEstDansLaListe(role, AutorisationsDeLaFlotte.RolesQuiPeuventGererLEntretien))
            entrees.Add(new(LibelleEntretien, (theme, navigateur) => new PageDeLEntretienDesBus(theme, navigateur)));

        if (AutorisationsDeLaFlotte.LeRoleEstDansLaListe(role, AutorisationsDeLaFlotte.RolesQuiSuiventLeCarburantEtLesDepenses))
            entrees.Add(new(LibelleCarburantEtDepenses, (theme, navigateur) => new PageDuCarburantEtDesDepenses(theme, navigateur)));

        if (AutorisationsDeLaFlotte.LeRoleEstDansLaListe(role, AutorisationsDeLaFlotte.RolesQuiConsultentBusHealth))
            entrees.Add(new(LibelleBusHealth, (theme, navigateur) => new PageBusHealth(theme, navigateur)));

        if (AutorisationsDeLaSecurite.LeRoleEstDansLaListe(role, AutorisationsDeLaSecurite.RolesQuiGerentLaSecuriteDeLAgence))
            entrees.Add(new(LibelleSecuriteDeLAgence, (theme, navigateur) => new PageDeLaSecuriteDeLAgence(theme, navigateur)));

        entrees.Add(new(LibelleAssistant, (theme, navigateur) => new PageDeLAssistant(theme, navigateur)));
        if (AutorisationsDesExports.LeRoleEstDansLaListe(role, AutorisationsDesExports.RolesQuiExportentLesVentes))
            entrees.Add(new(LibelleExportDesVentes, (theme, navigateur) => new PageDeLExportDesVentes(theme, navigateur)));

        entrees.Add(new(LibelleMonProfil, (theme, navigateur) => new PageDeMonProfil(theme, navigateur)));
        entrees.Add(new(LibelleMaSecurite, (theme, navigateur) => new PageDeMaSecurite(theme, navigateur)));

        return entrees;
    }
}
