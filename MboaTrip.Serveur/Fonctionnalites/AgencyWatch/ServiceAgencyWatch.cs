using MboaTrip.Commun.Alertes;
using MboaTrip.Commun.BusHealth;
using MboaTrip.Commun.Caisses;
using MboaTrip.Commun.Departs;
using MboaTrip.Commun.Planning;
using MboaTrip.Commun.Rapports;
using MboaTrip.Commun.Terrain;
using MboaTrip.Serveur.BaseDeDonnees;
using MboaTrip.Serveur.Fonctionnalites.Alertes;
using MboaTrip.Serveur.Fonctionnalites.BusHealth;
using MboaTrip.Serveur.Fonctionnalites.Gps;
using MboaTrip.Serveur.Fonctionnalites.Planning;
using MboaTrip.Serveur.Fonctionnalites.Sauvegardes;
using Microsoft.EntityFrameworkCore;

namespace MboaTrip.Serveur.Fonctionnalites.AgencyWatch;

public class ServiceAgencyWatch
{
    private const int HeuresMaximumDUneCaisseOuverte = 14;
    private const int HeuresMaximumAvantLaValidationDUneRemise = 12;
    private const int MinutesAvantLeDepartPourLeControle = 45;
    private const int MinutesDeRetardAuDepart = 30;
    private const int MinutesDeRetardALArrivee = 60;
    private const int MinutesSansReponseAUneUrgence = 15;
    private const int AnnulationsParJourJugeesSuspectes = 5;
    private const int ConnexionsEchoueesParHeureJugeesSuspectes = 10;
    private const int ReimpressionsJugeesSuspectes = 3;

    public static readonly IReadOnlyList<RegleDeSurveillance> ToutesLesRegles =
    [
        new("BUS-HEALTH", "Santé des bus", "Une alerte critique Bus Health (papiers expirés, entretien très en retard, dépenses anormales).", NiveauxDAlerte.Critique),
        new("CONFLITS", "Conflits de planning", "Un chauffeur, une hôtesse ou un bus a deux missions en même temps ou pas assez de repos.", NiveauxDAlerte.Attention),
        new("CAISSE-LONGUE", "Caisse ouverte trop longtemps", $"Une caisse est ouverte depuis plus de {HeuresMaximumDUneCaisseOuverte} h sans clôture.", NiveauxDAlerte.Attention),
        new("REMISE-EN-ATTENTE", "Remise de caisse non validée", $"Une caisse clôturée attend la validation de la remise depuis plus de {HeuresMaximumAvantLaValidationDUneRemise} h.", NiveauxDAlerte.Attention),
        new("CONTROLE-MANQUANT", "Contrôle avant départ manquant", $"Départ dans moins de {MinutesAvantLeDepartPourLeControle} min et l'hôtesse n'a pas contrôlé le bus.", NiveauxDAlerte.Attention),
        new("DEPART-EN-RETARD", "Départ en retard", $"Un départ est toujours « Programmé » {MinutesDeRetardAuDepart} min après son heure.", NiveauxDAlerte.Attention),
        new("ARRIVEE-EN-RETARD", "Bus non arrivé", $"Un bus « En route » n'est pas arrivé {MinutesDeRetardALArrivee} min après l'heure prévue.", NiveauxDAlerte.Critique),
        new("URGENCE-SANS-REPONSE", "Urgence sans réponse", $"Une alerte d'urgence n'est pas prise en charge après {MinutesSansReponseAUneUrgence} min.", NiveauxDAlerte.Critique),
        new("ANNULATIONS", "Annulations suspectes", $"Un même employé a annulé plus de {AnnulationsParJourJugeesSuspectes} billets aujourd'hui.", NiveauxDAlerte.Attention),
        new("REIMPRESSIONS", "Réimpressions suspectes", $"Un billet a été réimprimé {ReimpressionsJugeesSuspectes} fois ou plus.", NiveauxDAlerte.Attention),
        new("GPS-SILENCE", "Bus sans position GPS", "Un bus « En route » n'a envoyé aucune position depuis trop longtemps (simulateur arrêté ou poste sans réseau).", NiveauxDAlerte.Attention),
        new("SAUVEGARDE", "Sauvegarde manquante", "Aucune sauvegarde réussie de la base depuis plus de 26 h.", NiveauxDAlerte.Critique),
        new("CONNEXIONS", "Tentatives de connexion", $"Plus de {ConnexionsEchoueesParHeureJugeesSuspectes} connexions échouées en une heure sur le réseau de l'agence.", NiveauxDAlerte.Critique)
    ];

    private readonly BaseDeDonneesMboaTrip baseDeDonnees;
    private readonly ServiceDesAlertes serviceDesAlertes;
    private readonly ServiceBusHealth serviceBusHealth;
    private readonly ServiceSmartPlanning serviceSmartPlanning;
    private readonly ServiceDuSuiviGps serviceDuSuiviGps;
    private readonly ParametresDuGps parametresDuGps;
    private readonly ServiceDesSauvegardes serviceDesSauvegardes;

    public ServiceAgencyWatch(BaseDeDonneesMboaTrip baseDeDonnees, ServiceDesAlertes serviceDesAlertes,
        ServiceBusHealth serviceBusHealth, ServiceSmartPlanning serviceSmartPlanning, ServiceDuSuiviGps serviceDuSuiviGps, ParametresDuGps parametresDuGps,
        ServiceDesSauvegardes serviceDesSauvegardes)
    {
        this.serviceDesSauvegardes = serviceDesSauvegardes;
        this.serviceDuSuiviGps = serviceDuSuiviGps;
        this.parametresDuGps = parametresDuGps;
        this.baseDeDonnees = baseDeDonnees;
        this.serviceDesAlertes = serviceDesAlertes;
        this.serviceBusHealth = serviceBusHealth;
        this.serviceSmartPlanning = serviceSmartPlanning;
    }

    public ResultatDeLaSurveillance Surveiller()
    {
        var details = new List<string>();
        DateTime maintenant = DateTime.Now;

        VerifierLaSanteDesBus(details);
        VerifierLesConflitsDePlanning(details);
        VerifierLesCaisses(details, maintenant);
        VerifierLesDeparts(details, maintenant);
        VerifierLesUrgences(details, maintenant);
        VerifierLesBillets(details, maintenant);
        VerifierLesConnexions(details, maintenant);
        VerifierLesSauvegardes(details, maintenant);

        return new ResultatDeLaSurveillance(maintenant, ToutesLesRegles.Count, details.Count, details);
    }

    private void Lever(List<string> details, string niveau, string categorie, string titre, string message, string cleDUnicite)
    {
        if (serviceDesAlertes.LeverUneAlerte(niveau, categorie, titre, message, $"watch-{cleDUnicite}"))
            details.Add(titre);
    }

    private void VerifierLaSanteDesBus(List<string> details)
    {
        foreach (AlerteBusHealth alerte in serviceBusHealth.CalculerLesAlertesDeTouteLaFlotte().Where(alerte => alerte.Niveau == NiveauxDAlerte.Critique))
            Lever(details, NiveauxDAlerte.Critique, CategoriesDAlerte.Flotte, $"Bus {alerte.NumeroInterne} : {alerte.TypeDAlerte}", alerte.Message,
                $"bushealth-{alerte.IdentifiantDuBus}-{alerte.TypeDAlerte}-{DateTime.Today:yyyyMMdd}");
    }

    private void VerifierLesConflitsDePlanning(List<string> details)
    {
        foreach (ConflitDePlanning conflit in serviceSmartPlanning.DetecterLesConflits())
            Lever(details, NiveauxDAlerte.Attention, CategoriesDAlerte.Planning,
                $"Conflit de planning : {conflit.Mission.Trajet} du {conflit.Mission.Debut:dd/MM HH:mm}", conflit.Message,
                $"conflit-{conflit.Mission.Identifiant}");
    }

    private void VerifierLesCaisses(List<string> details, DateTime maintenant)
    {
        DateTime ouvertureLimite = maintenant.AddHours(-HeuresMaximumDUneCaisseOuverte);
        foreach (var session in baseDeDonnees.SessionsDeCaisse
                     .Where(session => session.Statut == StatutsDeLaSessionDeCaisse.Ouverte && session.Ouverture < ouvertureLimite).ToList())
            Lever(details, NiveauxDAlerte.Attention, CategoriesDAlerte.Caisse, $"{session.NomDeLaCaisse} ouverte depuis plus de {HeuresMaximumDUneCaisseOuverte} h",
                $"{session.NomDeLaCaissiere} a ouvert la caisse le {session.Ouverture:dd/MM à HH:mm} et ne l'a pas clôturée.", $"caisse-longue-{session.Id}");

        DateTime clotureLimite = maintenant.AddHours(-HeuresMaximumAvantLaValidationDUneRemise);
        foreach (var session in baseDeDonnees.SessionsDeCaisse
                     .Where(session => session.Statut == StatutsDeLaSessionDeCaisse.Cloturee && session.Cloture < clotureLimite).ToList())
            Lever(details, NiveauxDAlerte.Attention, CategoriesDAlerte.Caisse, $"Remise de la {session.NomDeLaCaisse} non validée",
                $"{session.RemiseANom} n'a pas encore validé l'argent remis par {session.NomDeLaCaissiere} le {session.Cloture:dd/MM à HH:mm}.",
                $"remise-en-attente-{session.Id}");
    }

    private void VerifierLesDeparts(List<string> details, DateTime maintenant)
    {
        DateTime debutDeLaFenetre = maintenant.AddHours(-24);
        DateTime finDeLaFenetre = maintenant.AddMinutes(MinutesAvantLeDepartPourLeControle);
        var departsSurveilles = baseDeDonnees.Departs
            .Include(depart => depart.Trajet)
            .Include(depart => depart.Mission).ThenInclude(mission => mission!.Bus)
            .Where(depart => depart.Etat != EtatsDuDepart.Annule && depart.Etat != EtatsDuDepart.Arrive)
            .Where(depart => depart.Mission!.Debut >= debutDeLaFenetre && depart.Mission.Debut <= finDeLaFenetre)
            .ToList();
        List<int> missionsControlees = baseDeDonnees.ControlesAvantDepart
            .Where(controle => controle.DateEtHeure >= debutDeLaFenetre)
            .Select(controle => controle.MissionId)
            .ToList();

        foreach (var depart in departsSurveilles)
        {
            var mission = depart.Mission!;
            string trajet = $"{depart.Trajet!.VilleDeDepart} → {depart.Trajet.VilleDArrivee}";
            string description = $"{trajet} de {mission.Debut:HH:mm} (bus {mission.Bus?.NumeroInterne})";

            if (mission.HotesseId is not null && depart.Etat == EtatsDuDepart.Programme && !missionsControlees.Contains(mission.Id) && mission.Debut > maintenant)
                Lever(details, NiveauxDAlerte.Attention, CategoriesDAlerte.Terrain, $"Bus non contrôlé : {description}",
                    "L'hôtesse n'a pas encore fait le contrôle avant départ.", $"controle-manquant-{mission.Id}");

            if (depart.Etat == EtatsDuDepart.Programme && mission.Debut < maintenant.AddMinutes(-MinutesDeRetardAuDepart))
                Lever(details, NiveauxDAlerte.Attention, CategoriesDAlerte.Planning, $"Départ en retard : {description}",
                    $"Le départ est toujours « Programmé » plus de {MinutesDeRetardAuDepart} min après son heure.", $"depart-en-retard-{depart.Id}");

            if (depart.Etat == EtatsDuDepart.EnRoute)
            {
                DateTime derniereNouvelle = serviceDuSuiviGps.LireLaDernierePositionDeLaMission(mission.Id) ?? mission.Debut;
                int minutesSansPosition = (int)(maintenant - derniereNouvelle).TotalMinutes;
                if (minutesSansPosition >= parametresDuGps.MinutesSansPositionAvantAlerte)
                    Lever(details, NiveauxDAlerte.Attention, CategoriesDAlerte.Terrain, $"Aucune position GPS : {description}",
                        $"Dernière position reçue il y a {minutesSansPosition} min. Appelez l'équipage pour vérifier que tout va bien.",
                        $"gps-silence-{mission.Id}-{maintenant:yyyyMMddHH}");
            }

            if (depart.Etat == EtatsDuDepart.EnRoute && mission.FinPrevue < maintenant.AddMinutes(-MinutesDeRetardALArrivee))
                Lever(details, NiveauxDAlerte.Critique, CategoriesDAlerte.Terrain, $"Bus non arrivé : {description}",
                    $"Arrivée prévue à {mission.FinPrevue:HH:mm}. Appelez l'équipage pour vérifier que tout va bien.", $"arrivee-en-retard-{depart.Id}");
        }
    }

    private void VerifierLesUrgences(List<string> details, DateTime maintenant)
    {
        DateTime limite = maintenant.AddMinutes(-MinutesSansReponseAUneUrgence);
        foreach (var signalement in baseDeDonnees.SignalementsTerrain
                     .Where(signalement => signalement.EstUneUrgence && signalement.Statut == StatutsDuSignalement.Ouvert && signalement.DateEtHeure < limite)
                     .ToList())
            Lever(details, NiveauxDAlerte.Critique, CategoriesDAlerte.Terrain, $"URGENCE SANS RÉPONSE : {signalement.TypeDeSignalement}",
                $"Signalée par {signalement.SignaleParNom} à {signalement.DateEtHeure:HH:mm} ({signalement.Lieu}). Personne ne l'a prise en charge.",
                $"urgence-sans-reponse-{signalement.Id}");
    }

    private void VerifierLesBillets(List<string> details, DateTime maintenant)
    {
        DateTime debutDuJour = maintenant.Date;
        var annulationsParEmploye = baseDeDonnees.EvenementsDesBillets
            .Where(evenement => evenement.DateEtHeure >= debutDuJour && evenement.Action == "Annulation")
            .Select(evenement => evenement.ParNom)
            .ToList()
            .GroupBy(nom => nom)
            .Where(groupe => groupe.Count() > AnnulationsParJourJugeesSuspectes);
        foreach (var groupe in annulationsParEmploye)
            Lever(details, NiveauxDAlerte.Attention, CategoriesDAlerte.Securite, $"{groupe.Key} a annulé {groupe.Count()} billets aujourd'hui",
                "Vérifiez les motifs d'annulation dans la liste des billets.", $"annulations-{groupe.Key}-{debutDuJour:yyyyMMdd}");

        DateTime depuis = maintenant.AddDays(-7);
        foreach (var billet in baseDeDonnees.Billets
                     .Where(billet => billet.NombreDeReimpressions >= ReimpressionsJugeesSuspectes && billet.DateDeVente >= depuis)
                     .Select(billet => new { billet.Id, billet.Numero, billet.NombreDeReimpressions, billet.VenduParNom })
                     .ToList())
            Lever(details, NiveauxDAlerte.Attention, CategoriesDAlerte.Billets, $"Billet {billet.Numero} réimprimé {billet.NombreDeReimpressions} fois",
                $"Vendu par {billet.VenduParNom}. Une réimpression répétée peut cacher une revente du même billet.", $"reimpressions-{billet.Id}-{billet.NombreDeReimpressions}");
    }

    private void VerifierLesSauvegardes(List<string> details, DateTime maintenant)
    {
        bool aucuneSauvegardeNAEncoreEteTentee = !baseDeDonnees.SauvegardesEffectuees.Any();
        if (aucuneSauvegardeNAEncoreEteTentee || serviceDesSauvegardes.UneSauvegardeAReussiDepuis(maintenant.AddHours(-26)))
            return;
        Lever(details, NiveauxDAlerte.Critique, CategoriesDAlerte.Securite, "Aucune sauvegarde réussie depuis plus de 26 h",
            "Ouvrez « Sécurité de l'agence » et cliquez sur « Sauvegarder maintenant » pour voir l'erreur.", $"sauvegarde-manquante-{maintenant:yyyyMMdd}");
    }

    private void VerifierLesConnexions(List<string> details, DateTime maintenant)
    {
        DateTime depuis = maintenant.AddHours(-1);
        int connexionsEchouees = baseDeDonnees.TentativesDeConnexion.Count(tentative => !tentative.Reussie && tentative.DateEtHeure >= depuis);
        if (connexionsEchouees > ConnexionsEchoueesParHeureJugeesSuspectes)
            Lever(details, NiveauxDAlerte.Critique, CategoriesDAlerte.Securite, $"{connexionsEchouees} connexions échouées en une heure",
                "Quelqu'un essaie peut-être de deviner des mots de passe. Consultez l'Activity Trace et les postes concernés.",
                $"connexions-{maintenant:yyyyMMddHH}");
    }
}
