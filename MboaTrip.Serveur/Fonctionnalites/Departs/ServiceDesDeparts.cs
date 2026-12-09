using System.Globalization;
using System.Text;
using MboaTrip.Commun.Billets;
using MboaTrip.Commun.Departs;
using MboaTrip.Commun.Planning;
using MboaTrip.Commun.Roles;
using MboaTrip.Serveur.BaseDeDonnees;
using MboaTrip.Serveur.Fonctionnalites.ActivityTrace;
using MboaTrip.Serveur.Fonctionnalites.Billets;
using MboaTrip.Serveur.Fonctionnalites.Planning;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using Microsoft.EntityFrameworkCore;

namespace MboaTrip.Serveur.Fonctionnalites.Departs;

public class ServiceDesDeparts
{
    private readonly BaseDeDonneesMboaTrip baseDeDonnees;
    private readonly ServiceSmartPlanning serviceSmartPlanning;
    private readonly ServiceActivityTrace serviceActivityTrace;
    private readonly ParametresDesDeparts parametres;

    public ServiceDesDeparts(BaseDeDonneesMboaTrip baseDeDonnees, ServiceSmartPlanning serviceSmartPlanning,
        ServiceActivityTrace serviceActivityTrace, ParametresDesDeparts parametres)
    {
        this.baseDeDonnees = baseDeDonnees;
        this.serviceSmartPlanning = serviceSmartPlanning;
        this.serviceActivityTrace = serviceActivityTrace;
        this.parametres = parametres;
    }

    public List<DepartAffiche> ListerLesDepartsDuJour(DateTime jour)
    {
        DateTime debutDuJour = jour.Date;
        DateTime debutDuLendemain = debutDuJour.AddDays(1);
        return TransformerEnDepartsAffiches(RequeteDesDepartsComplets()
            .Where(depart => depart.Mission!.Debut >= debutDuJour && depart.Mission.Debut < debutDuLendemain)
            .OrderBy(depart => depart.Mission!.Debut)
            .ToList());
    }

    public List<DepartAffiche> ListerLesDepartsAVenir(int? trajetId, int nombreDeJours)
    {
        DateTime maintenant = DateTime.Now;
        DateTime limite = DateTime.Today.AddDays(nombreDeJours + 1);
        return TransformerEnDepartsAffiches(RequeteDesDepartsComplets()
            .Where(depart => depart.Etat == EtatsDuDepart.Programme || depart.Etat == EtatsDuDepart.Embarquement)
            .Where(depart => depart.Mission!.Debut >= maintenant.AddHours(-1) && depart.Mission.Debut < limite)
            .Where(depart => trajetId == null || depart.TrajetId == trajetId)
            .OrderBy(depart => depart.Mission!.Debut)
            .ToList());
    }

    public DetailDuDepart? LireLeDetailDuDepart(int identifiantDuDepart)
    {
        Depart? depart = RequeteDesDepartsComplets().FirstOrDefault(departCherche => departCherche.Id == identifiantDuDepart);
        if (depart is null)
            return null;

        List<ChangementDEtatAffiche> historique = baseDeDonnees.ChangementsDEtatDesDeparts
            .Where(changement => changement.DepartId == depart.Id)
            .OrderBy(changement => changement.DateEtHeure)
            .Select(changement => new ChangementDEtatAffiche(changement.DateEtHeure, changement.AncienEtat, changement.NouvelEtat,
                changement.ParNom, changement.Commentaire))
            .ToList();

        return new DetailDuDepart(TransformerEnDepartsAffiches([depart])[0], depart.Trajet!.ListeDesEscales(),
            depart.Trajet.DureeEstimeeEnMinutes, historique, depart.MotifDAnnulation);
    }

    public ResultatDeCreationDeDepart CreerUnDepart(DemandeDeDepart demande, EmployeConnecte administrateur)
    {
        Trajet? trajet = baseDeDonnees.Trajets.Find(demande.TrajetId);
        if (trajet is null || !trajet.EstActif)
            return Echec("Choisissez un trajet actif.");
        if (demande.HeureDeDepart < DateTime.Now)
            return Echec("L'heure de départ est déjà passée.");

        DateTime debut = demande.HeureDeDepart;
        DateTime arriveePrevue = debut.AddMinutes(trajet.DureeEstimeeEnMinutes);
        SuggestionsDePlanning suggestions = serviceSmartPlanning.ProposerDesSuggestions(debut, arriveePrevue, demande.TypeDeBusSouhaite);

        int? busChoisi = demande.BusId ?? suggestions.Bus.FirstOrDefault(bus => bus.EstDisponible)?.Identifiant;
        if (busChoisi is null)
            return Echec("Smart Planning ne trouve aucun bus disponible pour ce créneau (voir Bus Health et le planning).");
        int? chauffeurChoisi = demande.ChauffeurId ?? suggestions.Chauffeurs.FirstOrDefault(chauffeur => chauffeur.EstDisponible)?.Identifiant;
        if (chauffeurChoisi is null)
            return Echec("Smart Planning ne trouve aucun chauffeur disponible (repos obligatoire, missions en cours, permis).");
        int? hotesseChoisie = demande.SansHotesse
            ? null
            : demande.HotesseId ?? suggestions.Hotesses.FirstOrDefault(hotesse => hotesse.EstDisponible)?.Identifiant;

        var demandeDeMission = new DemandeDeMission(trajet.VilleDeDepart, trajet.VilleDArrivee, debut, arriveePrevue,
            busChoisi.Value, chauffeurChoisi.Value, hotesseChoisie);
        (string? erreur, int numeroDeLaMission) = serviceSmartPlanning.ProgrammerUneMissionEtRenvoyerSonNumero(demandeDeMission, administrateur);
        if (erreur is not null)
            return Echec(erreur);

        var depart = new Depart
        {
            NumeroDuDepart = CreerUnNumeroDeDepartUnique(trajet, debut),
            TrajetId = trajet.Id,
            MissionId = numeroDeLaMission,
            TarifNormal = demande.TarifNormal ?? trajet.TarifNormal,
            TarifVip = demande.TarifVip ?? trajet.TarifVip,
            Etat = EtatsDuDepart.Programme,
            MinutesDeFermetureDesReservations = parametres.MinutesDeFermetureDesReservations,
            CreeParId = administrateur.Identifiant,
            DateDeCreation = DateTime.Now
        };
        baseDeDonnees.Departs.Add(depart);
        baseDeDonnees.SaveChanges();
        EnregistrerLeChangementDEtat(depart.Id, "", EtatsDuDepart.Programme, administrateur.NomComplet, "Création du départ");

        MissionAffichee? mission = serviceSmartPlanning.LireUneMission(numeroDeLaMission);
        string equipage = mission is null ? "" : $" Bus {mission.NumeroInterneDuBus}, chauffeur {mission.NomDuChauffeur}"
            + (string.IsNullOrEmpty(mission.NomDeLHotesse) ? ", sans hôtesse." : $", hôtesse {mission.NomDeLHotesse}.");
        serviceActivityTrace.Enregistrer(administrateur, "Départ programmé", $"{depart.NumeroDuDepart} ·{equipage}");
        return new ResultatDeCreationDeDepart(true, $"Départ {depart.NumeroDuDepart} programmé.{equipage}", depart.Id, depart.NumeroDuDepart);
    }

    public string? ChangerLEtatDuDepart(int identifiantDuDepart, DemandeDeChangementDEtat demande, EmployeConnecte employe)
    {
        Depart? depart = baseDeDonnees.Departs.Include(departCherche => departCherche.Mission)
            .FirstOrDefault(departCherche => departCherche.Id == identifiantDuDepart);
        if (depart is null)
            return "Départ introuvable.";
        if (!EtatsDuDepart.LeChangementEstAutorise(depart.Etat, demande.NouvelEtat))
            return $"Impossible de passer de « {depart.Etat} » à « {demande.NouvelEtat} ».";

        if (demande.NouvelEtat == EtatsDuDepart.Annule)
        {
            if (!AutorisationsDesDeparts.LeRoleEstDansLaListe(employe.Role, AutorisationsDesDeparts.RolesQuiPeuventAnnuler))
                return "Seul l'administrateur peut annuler un départ.";
            if (string.IsNullOrWhiteSpace(demande.Commentaire))
                return "Le motif de l'annulation est obligatoire.";
            depart.MotifDAnnulation = demande.Commentaire.Trim();
            serviceSmartPlanning.AnnulerUneMission(depart.MissionId, new DemandeDAnnulation($"Départ {depart.NumeroDuDepart} annulé : {demande.Commentaire.Trim()}"), employe);
            AnnulerLesBilletsDuDepart(depart, demande.Commentaire.Trim(), employe);
        }

        string ancienEtat = depart.Etat;
        depart.Etat = demande.NouvelEtat;
        baseDeDonnees.SaveChanges();
        EnregistrerLeChangementDEtat(depart.Id, ancienEtat, demande.NouvelEtat, employe.NomComplet, demande.Commentaire.Trim());

        serviceActivityTrace.Enregistrer(employe, "État d'un départ", $"{depart.NumeroDuDepart} : {ancienEtat} → {demande.NouvelEtat}");
        return null;
    }

    private void AnnulerLesBilletsDuDepart(Depart depart, string motif, EmployeConnecte employe)
    {
        List<Billet> billetsActifs = baseDeDonnees.Billets
            .Where(billet => billet.DepartId == depart.Id && (billet.Statut == StatutsDuBillet.Reserve || billet.Statut == StatutsDuBillet.Valide))
            .ToList();
        foreach (Billet billet in billetsActifs)
        {
            billet.Statut = StatutsDuBillet.Annule;
            billet.MotifDAnnulation = $"Départ {depart.NumeroDuDepart} annulé par l'agence : {motif}";
            baseDeDonnees.EvenementsDesBillets.Add(new EvenementDuBilletEnregistre
            {
                BilletId = billet.Id,
                DateEtHeure = DateTime.Now,
                Action = "Annulation du départ",
                Detail = billet.MotifDAnnulation.Length > 300 ? billet.MotifDAnnulation[..300] : billet.MotifDAnnulation,
                ParNom = employe.NomComplet,
                NomDuPoste = employe.NomDuPoste
            });
        }
        baseDeDonnees.SaveChanges();
    }

    public Depart? TrouverLeDepart(int identifiantDuDepart)
        => RequeteDesDepartsComplets().FirstOrDefault(depart => depart.Id == identifiantDuDepart);

    public static bool LesReservationsSontOuvertes(Depart depart)
        => depart.Etat == EtatsDuDepart.Programme && DateTime.Now < depart.HeureDeFermetureDesReservations;

    public IQueryable<Depart> RequeteDesDepartsComplets()
        => baseDeDonnees.Departs
            .Include(depart => depart.Trajet)
            .Include(depart => depart.Mission).ThenInclude(mission => mission!.Bus)
            .Include(depart => depart.Mission).ThenInclude(mission => mission!.Chauffeur)
            .Include(depart => depart.Mission).ThenInclude(mission => mission!.Hotesse);

    public List<DepartAffiche> TransformerEnDepartsAffiches(List<Depart> departs)
    {
        Dictionary<int, (int Vendues, int Reservees)> placesOccupees = CompterLesPlacesOccupees(departs.Select(depart => depart.Id).ToList());
        return departs.Select(depart =>
        {
            Mission mission = depart.Mission!;
            (int vendues, int reservees) = placesOccupees.TryGetValue(depart.Id, out var places) ? places : (0, 0);
            return new DepartAffiche(
                depart.Id,
                depart.NumeroDuDepart,
                depart.TrajetId,
                depart.Trajet!.VilleDeDepart,
                depart.Trajet.VilleDArrivee,
                mission.Debut,
                mission.FinPrevue,
                mission.Id,
                mission.BusId,
                mission.Bus?.NumeroInterne ?? "",
                mission.Bus?.TypeDeBus ?? "",
                mission.Chauffeur?.NomComplet ?? "",
                mission.Hotesse?.NomComplet ?? "",
                depart.TarifNormal,
                depart.TarifVip,
                depart.Etat,
                mission.Bus?.CapaciteReelle ?? 0,
                vendues,
                reservees,
                LesReservationsSontOuvertes(depart),
                depart.HeureDeFermetureDesReservations);
        }).ToList();
    }

    private Dictionary<int, (int Vendues, int Reservees)> CompterLesPlacesOccupees(List<int> identifiantsDesDeparts)
        => baseDeDonnees.Billets
            .Where(billet => identifiantsDesDeparts.Contains(billet.DepartId)
                && (billet.Statut == StatutsDuBillet.Reserve || billet.Statut == StatutsDuBillet.Valide || billet.Statut == StatutsDuBillet.Utilise))
            .GroupBy(billet => billet.DepartId)
            .Select(groupe => new
            {
                DepartId = groupe.Key,
                Vendues = groupe.Count(billet => billet.Statut != StatutsDuBillet.Reserve),
                Reservees = groupe.Count(billet => billet.Statut == StatutsDuBillet.Reserve)
            })
            .ToList()
            .ToDictionary(ligne => ligne.DepartId, ligne => (ligne.Vendues, ligne.Reservees));

    private void EnregistrerLeChangementDEtat(int identifiantDuDepart, string ancienEtat, string nouvelEtat, string parNom, string commentaire)
    {
        baseDeDonnees.ChangementsDEtatDesDeparts.Add(new ChangementDEtatDuDepart
        {
            DepartId = identifiantDuDepart,
            DateEtHeure = DateTime.Now,
            AncienEtat = ancienEtat,
            NouvelEtat = nouvelEtat,
            ParNom = parNom,
            Commentaire = commentaire
        });
        baseDeDonnees.SaveChanges();
    }

    private string CreerUnNumeroDeDepartUnique(Trajet trajet, DateTime debut)
    {
        string numeroDeBase = $"{CodeDeLaVille(trajet.VilleDeDepart)}-{CodeDeLaVille(trajet.VilleDArrivee)}-{debut:ddMM-HHmm}";
        string numero = numeroDeBase;
        for (int suffixe = 2; baseDeDonnees.Departs.Any(depart => depart.NumeroDuDepart == numero); suffixe++)
            numero = $"{numeroDeBase}-{suffixe}";
        return numero;
    }

    private static string CodeDeLaVille(string ville)
    {
        string sansAccents = new(ville.Normalize(NormalizationForm.FormD)
            .Where(caractere => CharUnicodeInfo.GetUnicodeCategory(caractere) != UnicodeCategory.NonSpacingMark && char.IsLetter(caractere))
            .ToArray());
        return sansAccents.ToUpperInvariant()[..Math.Min(3, sansAccents.Length)];
    }

    private static ResultatDeCreationDeDepart Echec(string message) => new(false, message, null, "");
}
