using System.Text;
using MboaTrip.Commun.BusHealth;
using MboaTrip.Commun.Caisses;
using MboaTrip.Commun.Departs;
using MboaTrip.Commun.Rapports;
using MboaTrip.Commun.Reparations;
using MboaTrip.Commun.Roles;
using MboaTrip.Commun.Terrain;
using MboaTrip.Serveur.Fonctionnalites.Alertes;
using MboaTrip.Serveur.Fonctionnalites.BusHealth;
using MboaTrip.Serveur.Fonctionnalites.Caisses;
using MboaTrip.Serveur.Fonctionnalites.Departs;
using MboaTrip.Serveur.Fonctionnalites.Gps;
using MboaTrip.Serveur.Fonctionnalites.Planning;
using MboaTrip.Serveur.Fonctionnalites.Rapports;
using MboaTrip.Serveur.Fonctionnalites.Reparations;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using MboaTrip.Serveur.Fonctionnalites.Terrain;

namespace MboaTrip.Serveur.Fonctionnalites.Assistant;

public class ConstructeurDuContexte
{
    private const int LongueurMaximumDuContexte = 7000;

    private readonly ServiceDesDeparts serviceDesDeparts;
    private readonly ServiceDesCaisses serviceDesCaisses;
    private readonly ServiceDesRapports serviceDesRapports;
    private readonly ServiceDesAlertes serviceDesAlertes;
    private readonly ServiceDesReparations serviceDesReparations;
    private readonly ServiceBusHealth serviceBusHealth;
    private readonly ServiceDuTerrain serviceDuTerrain;
    private readonly ParametresDuPlanning parametresDuPlanning;
    private readonly ParametresDuGps parametresDuGps;

    public ConstructeurDuContexte(ServiceDesDeparts serviceDesDeparts, ServiceDesCaisses serviceDesCaisses, ServiceDesRapports serviceDesRapports,
        ServiceDesAlertes serviceDesAlertes, ServiceDesReparations serviceDesReparations, ServiceBusHealth serviceBusHealth,
        ServiceDuTerrain serviceDuTerrain, ParametresDuPlanning parametresDuPlanning, ParametresDuGps parametresDuGps)
    {
        this.serviceDesDeparts = serviceDesDeparts;
        this.serviceDesCaisses = serviceDesCaisses;
        this.serviceDesRapports = serviceDesRapports;
        this.serviceDesAlertes = serviceDesAlertes;
        this.serviceDesReparations = serviceDesReparations;
        this.serviceBusHealth = serviceBusHealth;
        this.serviceDuTerrain = serviceDuTerrain;
        this.parametresDuPlanning = parametresDuPlanning;
        this.parametresDuGps = parametresDuGps;
    }

    public string ConstruirePourLEmploye(EmployeConnecte employe)
    {
        var contexte = new StringBuilder();
        string role = employe.Role;

        if (role is NomsDesRoles.Administrateur or NomsDesRoles.Caissiere or NomsDesRoles.Receptionniste or NomsDesRoles.Hotesse)
            AjouterLesDeparts(contexte);
        if (role == NomsDesRoles.Caissiere)
            AjouterMaCaisse(contexte, employe);
        if (role is NomsDesRoles.Administrateur or NomsDesRoles.Comptable)
        {
            AjouterLeRapportDuJour(contexte);
            AjouterLesAlertes(contexte);
        }
        if (role is NomsDesRoles.Administrateur or NomsDesRoles.Reparateur)
        {
            AjouterLaSanteDesBus(contexte);
            AjouterLesInterventions(contexte);
        }
        if (role is NomsDesRoles.Chauffeur or NomsDesRoles.Hotesse)
            AjouterMesMissions(contexte, employe);
        if (role == NomsDesRoles.Chauffeur)
            contexte.AppendLine($"Règles de conduite : repos minimum de {parametresDuPlanning.HeuresDeReposMinimum} h entre deux missions ; "
                + $"vitesse hors agglomération {parametresDuGps.VitesseHorsAgglomerationEnKmH} km/h sauf panneau ou zone plus stricte.");

        string texte = contexte.ToString();
        return texte.Length > LongueurMaximumDuContexte ? texte[..LongueurMaximumDuContexte] + "\n[données coupées]" : texte;
    }

    private void AjouterLesDeparts(StringBuilder contexte)
    {
        List<DepartAffiche> departs = serviceDesDeparts.ListerLesDepartsDuJour(DateTime.Today)
            .Concat(serviceDesDeparts.ListerLesDepartsDuJour(DateTime.Today.AddDays(1)))
            .OrderBy(depart => depart.HeureDeDepart)
            .ToList();
        contexte.AppendLine("Départs d'aujourd'hui et de demain (heure, trajet, bus, état, places libres, tarifs) :");
        foreach (DepartAffiche depart in departs)
            contexte.AppendLine($"- {depart.HeureDeDepart:dd/MM HH:mm} {depart.VilleDeDepart} → {depart.VilleDArrivee}, bus {depart.NumeroInterneDuBus} ({depart.TypeDeBus}), "
                + $"{depart.Etat}, {depart.PlacesLibres} place(s) libre(s), normal {depart.TarifNormal:N0} FCFA, VIP {depart.TarifVip:N0} FCFA"
                + (depart.LesReservationsSontOuvertes ? "" : ", réservations fermées"));
        if (departs.Count == 0)
            contexte.AppendLine("- aucun départ programmé.");
    }

    private void AjouterMaCaisse(StringBuilder contexte, EmployeConnecte employe)
    {
        EtatDesCaisses etat = serviceDesCaisses.LireLEtatDesCaisses(employe);
        if (etat.MaSessionOuverte is not SessionDeCaisseAffichee session)
        {
            contexte.AppendLine("Caisse de l'employée : fermée (elle doit l'ouvrir dans « Ma caisse » avant de vendre).");
            return;
        }
        contexte.AppendLine($"Caisse de l'employée : {session.NomDeLaCaisse} ouverte à {session.Ouverture:HH:mm}, fond {session.FondDeCaisse:N0}, "
            + $"ventes espèces {session.VentesEnEspeces:N0}, Mobile Money {session.VentesParMobileMoney:N0}, dépenses {session.TotalDesDepenses:N0}, "
            + $"espèces attendues {session.EspecesTheoriques:N0} FCFA. Écart toléré à la clôture : {etat.EcartTolere:N0} FCFA.");
    }

    private void AjouterLeRapportDuJour(StringBuilder contexte)
    {
        RapportDeLActivite rapport = serviceDesRapports.ConstruireLeRapport(TypesDeRapport.Journalier, DateTime.Today, DateTime.Today.AddDays(1));
        contexte.AppendLine($"Chiffres du jour : encaissé {rapport.TotalEncaisse:N0}, remboursé {rapport.TotalRembourse:N0}, dépenses bus {rapport.DepensesDesBus:N0}, "
            + $"dépenses caisse {rapport.DepensesDeCaisse:N0}, résultat {rapport.Resultat:N0} FCFA, {rapport.BilletsVendus} billets, remplissage {rapport.TauxDeRemplissageMoyen:0.#} %, "
            + $"écarts de caisse {rapport.SommeDesEcartsDeCaisse:N0} FCFA.");
        foreach (var trajet in rapport.RecettesParTrajet.Take(8))
            contexte.AppendLine($"- {trajet.Trajet} : {trajet.Recette:N0} FCFA, {trajet.NombreDeDeparts} départ(s), remplissage {trajet.TauxDeRemplissage:0.#} %");
        contexte.AppendLine($"Points clés calculés : {string.Join(" | ", rapport.PointsCles)}");
        contexte.AppendLine($"Recommandations calculées : {string.Join(" | ", rapport.Recommandations)}");
    }

    private void AjouterLesAlertes(StringBuilder contexte)
    {
        var alertes = serviceDesAlertes.ListerLesAlertes(seulementLesNonTraitees: true, nombreMaximum: 12);
        contexte.AppendLine($"Alertes non traitées ({serviceDesAlertes.CompterLesAlertesNonTraitees()}) :");
        foreach (var alerte in alertes)
            contexte.AppendLine($"- [{alerte.Niveau}] {alerte.DateEtHeure:dd/MM HH:mm} {alerte.Categorie} : {alerte.Titre}");
    }

    private void AjouterLaSanteDesBus(StringBuilder contexte)
    {
        List<AlerteBusHealth> alertes = serviceBusHealth.CalculerLesAlertesDeTouteLaFlotte()
            .OrderBy(alerte => alerte.Niveau == NiveauxDAlerte.Critique ? 0 : 1)
            .Take(15)
            .ToList();
        contexte.AppendLine("Bus Health (alertes sur les bus) :");
        foreach (AlerteBusHealth alerte in alertes)
            contexte.AppendLine($"- [{alerte.Niveau}] bus {alerte.NumeroInterne} : {alerte.TypeDAlerte} — {alerte.Message}");
        if (alertes.Count == 0)
            contexte.AppendLine("- aucune alerte.");
    }

    private void AjouterLesInterventions(StringBuilder contexte)
    {
        List<InterventionAffichee> interventions = serviceDesReparations.ListerLesInterventions()
            .Where(intervention => intervention.Statut != StatutsDIntervention.Validee)
            .ToList();
        contexte.AppendLine($"Interventions mécaniques en cours ({interventions.Count}) :");
        foreach (InterventionAffichee intervention in interventions.Take(10))
            contexte.AppendLine($"- n° {intervention.Identifiant} bus {intervention.NumeroInterneDuBus} : {intervention.Statut}, {intervention.Diagnostic}, coût {intervention.CoutTotal:N0} FCFA");
    }

    private void AjouterMesMissions(StringBuilder contexte, EmployeConnecte employe)
    {
        List<MissionDuJour> missions = serviceDuTerrain.ListerMesMissionsDuJour(employe);
        contexte.AppendLine("Missions du jour de cet employé :");
        foreach (MissionDuJour mission in missions)
            contexte.AppendLine($"- {mission.Trajet} {mission.Debut:HH:mm} → {mission.FinPrevue:HH:mm}, bus {mission.NumeroInterneDuBus}, chauffeur {mission.NomDuChauffeur}, "
                + $"{mission.NombreDePassagers} passagers dont {mission.NombreDEmbarques} embarqués, {mission.NombreDeRepasVip} repas VIP, "
                + $"contrôle avant départ {(mission.ControleDejaFait ? "fait" : "à faire")}, état {mission.EtatDuDepart}");
        if (missions.Count == 0)
            contexte.AppendLine("- aucune mission aujourd'hui.");
    }
}
