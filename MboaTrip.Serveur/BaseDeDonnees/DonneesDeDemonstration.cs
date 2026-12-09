using MboaTrip.Commun.Gps;
using MboaTrip.Serveur.Fonctionnalites.Gps;
using MboaTrip.Commun.Comptes;
using MboaTrip.Commun.Departs;
using MboaTrip.Commun.Flotte;
using MboaTrip.Commun.Planning;
using MboaTrip.Commun.Roles;
using MboaTrip.Serveur.Fonctionnalites.Clients;
using MboaTrip.Serveur.Fonctionnalites.Comptes;
using MboaTrip.Serveur.Fonctionnalites.Departs;
using MboaTrip.Serveur.Fonctionnalites.Flotte;
using MboaTrip.Serveur.Fonctionnalites.Personnel;
using MboaTrip.Serveur.Fonctionnalites.Planning;
using MboaTrip.Serveur.Fonctionnalites.Securite;

namespace MboaTrip.Serveur.BaseDeDonnees;

public static class DonneesDeDemonstration
{
    private const string AuteurDesDonneesDeDemonstration = "Données de démonstration";
    private const string MotDePasseDuPersonnelDeDemonstration = "Mboa2026";

    private static bool LesDonneesDeDemonstrationSontActivees(IConfiguration configuration)
        => configuration.GetValue("DonneesDeDemonstration:AjouterLaFlotteDExemple", true);

    public static void AjouterLaFlotteDExempleSiAucunBus(BaseDeDonneesMboaTrip baseDeDonnees, IConfiguration configuration)
    {
        if (!LesDonneesDeDemonstrationSontActivees(configuration) || baseDeDonnees.Bus.Any())
            return;

        DateTime aujourdhui = DateTime.Today;

        var grandPorteur = CreerUnBus("TE-004", "LT 482 AB", TypesDeBus.GrandPorteur, "Yutong", "ZK6122", 2019, 182450, EtatsMecaniques.Bon, StatutsDuBus.Disponible);
        grandPorteur.Documents.Add(CreerUnDocument(TypesDeDocument.Assurance, "ASS-2026-0412", aujourdhui.AddMonths(-8), aujourdhui.AddDays(120)));
        grandPorteur.Documents.Add(CreerUnDocument(TypesDeDocument.VisiteTechnique, "VT-LT-88213", aujourdhui.AddMonths(-6), aujourdhui.AddDays(12)));
        grandPorteur.Documents.Add(CreerUnDocument(TypesDeDocument.CarteGrise, "CG-LT-482AB", new DateTime(2019, 3, 4), null));
        grandPorteur.Entretiens.Add(new EntretienPlanifie { TypeDEntretien = TypesDEntretien.Vidange, DatePrevue = aujourdhui.AddDays(20), KilometragePrevu = 185000 });
        foreach (int joursEnArriere in new[] { 150, 110, 75, 45 })
            grandPorteur.Depenses.Add(CreerUneDepense(CategoriesDeDepense.Carburant, 180000 + joursEnArriere * 100, aujourdhui.AddDays(-joursEnArriere), "Plein Douala – Yaoundé"));
        grandPorteur.Depenses.Add(CreerUneDepense(CategoriesDeDepense.Carburant, 650000, aujourdhui.AddDays(-3), "Plein à vérifier"));
        grandPorteur.Depenses.Add(CreerUneDepense(CategoriesDeDepense.Lavage, 15000, aujourdhui.AddDays(-2), "Lavage complet"));

        var coaster = CreerUnBus("TE-007", "CE 219 KL", TypesDeBus.Coaster, "Toyota", "Coaster", 2017, 241300, EtatsMecaniques.Moyen, StatutsDuBus.Disponible);
        coaster.Documents.Add(CreerUnDocument(TypesDeDocument.Assurance, "ASS-2025-1187", aujourdhui.AddYears(-1), aujourdhui.AddDays(-5)));
        coaster.Documents.Add(CreerUnDocument(TypesDeDocument.VisiteTechnique, "VT-CE-55102", aujourdhui.AddMonths(-2), aujourdhui.AddDays(200)));
        coaster.Entretiens.Add(new EntretienPlanifie { TypeDEntretien = TypesDEntretien.Freins, DatePrevue = aujourdhui.AddDays(-3), Remarque = "Plaquettes avant" });
        coaster.Depenses.Add(CreerUneDepense(CategoriesDeDepense.Carburant, 95000, aujourdhui.AddDays(-6), "Plein Yaoundé – Kribi"));
        coaster.Depenses.Add(CreerUneDepense(CategoriesDeDepense.Entretien, 45000, aujourdhui.AddDays(-20), "Vidange"));

        var moyenBus = CreerUnBus("TE-012", "OU 731 FD", TypesDeBus.MoyenBus, "Hyundai", "County", 2020, 98700, EtatsMecaniques.AControler, StatutsDuBus.EnReparation);
        moyenBus.MotifDuStatut = "Boîte de vitesses";
        moyenBus.DateDuDernierChangementDeStatut = aujourdhui.AddDays(-9);
        moyenBus.Documents.Add(CreerUnDocument(TypesDeDocument.Assurance, "ASS-2026-0950", aujourdhui.AddMonths(-3), aujourdhui.AddMonths(9)));
        moyenBus.Documents.Add(CreerUnDocument(TypesDeDocument.VisiteTechnique, "VT-OU-30417", aujourdhui.AddMonths(-1), aujourdhui.AddMonths(5)));
        moyenBus.Depenses.Add(CreerUneDepense(CategoriesDeDepense.Reparation, 320000, aujourdhui.AddDays(-8), "Démontage boîte de vitesses"));

        baseDeDonnees.Bus.AddRange(grandPorteur, coaster, moyenBus);
        baseDeDonnees.SaveChanges();
    }

    public static void AjouterLePersonnelDExempleSiAucunChauffeur(BaseDeDonneesMboaTrip baseDeDonnees, IConfiguration configuration)
    {
        if (!LesDonneesDeDemonstrationSontActivees(configuration) || baseDeDonnees.Employes.Any(employe => employe.Role == NomsDesRoles.Chauffeur))
            return;

        DateTime aujourdhui = DateTime.Today;
        Employe chauffeurMbarga = CreerUnEmploye("MBARGA", "Paul", "690000101", NomsDesRoles.Chauffeur, "CM-PC-458812");
        Employe chauffeurNjoya = CreerUnEmploye("NJOYA", "Ibrahim", "690000102", NomsDesRoles.Chauffeur, "CM-PC-512930");
        Employe chauffeurEkane = CreerUnEmploye("EKANE", "Thomas", "690000103", NomsDesRoles.Chauffeur, "CM-PC-377104");
        Employe hotesseNgono = CreerUnEmploye("NGONO", "Carine", "690000201", NomsDesRoles.Hotesse, "");
        Employe hotesseTchoupo = CreerUnEmploye("TCHOUPO", "Linda", "690000202", NomsDesRoles.Hotesse, "");
        baseDeDonnees.Employes.AddRange(chauffeurMbarga, chauffeurNjoya, chauffeurEkane, hotesseNgono, hotesseTchoupo);
        baseDeDonnees.SaveChanges();

        baseDeDonnees.FichesDuPersonnel.AddRange(
            new FicheDuPersonnel { EmployeId = chauffeurMbarga.Id, CategorieDuPermis = "D", DateDExpirationDuPermis = aujourdhui.AddYears(3) },
            new FicheDuPersonnel { EmployeId = chauffeurNjoya.Id, CategorieDuPermis = "D", DateDExpirationDuPermis = aujourdhui.AddDays(20) },
            new FicheDuPersonnel { EmployeId = chauffeurEkane.Id, CategorieDuPermis = "D", DateDExpirationDuPermis = aujourdhui.AddYears(2) });

        Bus? grandPorteur = baseDeDonnees.Bus.FirstOrDefault(bus => bus.NumeroInterne == "TE-004");
        if (grandPorteur is not null)
        {
            baseDeDonnees.Missions.AddRange(
                CreerUneMission("Douala", "Yaoundé", aujourdhui.AddDays(-1).AddHours(7), aujourdhui.AddDays(-1).AddHours(11.5), grandPorteur.Id, chauffeurEkane.Id, hotesseTchoupo.Id),
                CreerUneMission("Douala", "Yaoundé", aujourdhui.AddDays(1).AddHours(7), aujourdhui.AddDays(1).AddHours(11.5), grandPorteur.Id, chauffeurMbarga.Id, hotesseNgono.Id),
                CreerUneMission("Yaoundé", "Douala", aujourdhui.AddDays(1).AddHours(14), aujourdhui.AddDays(1).AddHours(18.5), grandPorteur.Id, chauffeurNjoya.Id, hotesseTchoupo.Id));
        }
        baseDeDonnees.IncidentsDuPersonnel.Add(new IncidentDuPersonnel
        {
            EmployeId = chauffeurEkane.Id,
            DateDeLIncident = aujourdhui.AddDays(-12),
            TypeDIncident = "Retard",
            Gravite = "Faible",
            Description = "Arrivé 25 minutes après l'heure d'embarquement.",
            EnregistreParNom = AuteurDesDonneesDeDemonstration,
            DateDEnregistrement = DateTime.Now
        });
        baseDeDonnees.SaveChanges();
    }

    public static void AjouterLesZonesDeVitesseDExempleSiAucuneZone(BaseDeDonneesMboaTrip baseDeDonnees, IConfiguration configuration)
    {
        if (!LesDonneesDeDemonstrationSontActivees(configuration) || baseDeDonnees.ZonesDeVitesse.Any())
            return;

        const string RemarqueDeDemonstration = "Donnée d'exemple : à remplacer par les vrais radars relevés par l'agence.";
        baseDeDonnees.ZonesDeVitesse.AddRange(
            CreerUneZone("Exemple : sortie de Douala (Yassa)", TypesDeZoneDeVitesse.RadarFixe, 4.0256, 9.8270, 1200, 60, RemarqueDeDemonstration),
            CreerUneZone("Exemple : traversée d'Édéa", TypesDeZoneDeVitesse.Agglomeration, 3.7980, 10.1350, 2500, 60, RemarqueDeDemonstration),
            CreerUneZone("Exemple : Pouma", TypesDeZoneDeVitesse.Agglomeration, 3.8500, 10.5167, 1500, 60, RemarqueDeDemonstration),
            CreerUneZone("Exemple : virages de Boumnyébel", TypesDeZoneDeVitesse.ZoneDangereuse, 3.8845, 10.8460, 1200, 50, RemarqueDeDemonstration),
            CreerUneZone("Exemple : poste de contrôle à l'entrée de Yaoundé", TypesDeZoneDeVitesse.PosteDeControle, 3.8700, 11.4300, 1000, 40, RemarqueDeDemonstration));
        baseDeDonnees.SaveChanges();
    }

    private static ZoneDeVitesse CreerUneZone(string nom, string typeDeZone, double latitude, double longitude, int rayonEnMetres, int vitesseLimite, string remarque)
        => new()
        {
            Nom = nom,
            TypeDeZone = typeDeZone,
            Latitude = latitude,
            Longitude = longitude,
            RayonEnMetres = rayonEnMetres,
            VitesseLimiteEnKmH = vitesseLimite,
            Remarque = remarque
        };

    public static void AjouterLesTrajetsEtLesDepartsDExempleSiAucunTrajet(BaseDeDonneesMboaTrip baseDeDonnees, IConfiguration configuration)
    {
        if (!LesDonneesDeDemonstrationSontActivees(configuration) || baseDeDonnees.Trajets.Any())
            return;

        baseDeDonnees.Trajets.AddRange(
            CreerUnTrajet("Douala", "Yaoundé", 270, 240, 6000, 10000, "Édéa"),
            CreerUnTrajet("Yaoundé", "Douala", 270, 240, 6000, 10000, "Édéa"),
            CreerUnTrajet("Douala", "Kribi", 180, 160, 5000, 8000, "Édéa"),
            CreerUnTrajet("Kribi", "Douala", 180, 160, 5000, 8000, "Édéa"),
            CreerUnTrajet("Yaoundé", "Bafoussam", 300, 300, 6500, 11000, "Bafia"),
            CreerUnTrajet("Douala", "Bafoussam", 330, 280, 6500, 11000, "Nkongsamba;Melong"),
            CreerUnTrajet("Douala", "Limbé", 90, 75, 2500, 4000, ""),
            CreerUnTrajet("Douala", "Buea", 75, 70, 2500, 4000, ""));
        baseDeDonnees.SaveChanges();

        List<Trajet> trajets = baseDeDonnees.Trajets.ToList();
        List<Mission> missionsAVenir = baseDeDonnees.Missions
            .Where(mission => mission.Statut == StatutsDeMission.Programmee && mission.Debut > DateTime.Now)
            .ToList();
        foreach (Mission mission in missionsAVenir)
        {
            Trajet? trajet = trajets.FirstOrDefault(trajetCherche => trajetCherche.VilleDeDepart == mission.VilleDeDepart && trajetCherche.VilleDArrivee == mission.VilleDArrivee);
            if (trajet is null || baseDeDonnees.Departs.Any(depart => depart.MissionId == mission.Id))
                continue;

            baseDeDonnees.Departs.Add(new Depart
            {
                NumeroDuDepart = $"{(trajet.VilleDeDepart == "Douala" ? "DOU" : "YAO")}-{(trajet.VilleDArrivee == "Douala" ? "DOU" : "YAO")}-{mission.Debut:ddMM-HHmm}",
                TrajetId = trajet.Id,
                MissionId = mission.Id,
                TarifNormal = trajet.TarifNormal,
                TarifVip = trajet.TarifVip,
                Etat = EtatsDuDepart.Programme,
                MinutesDeFermetureDesReservations = 30,
                DateDeCreation = DateTime.Now
            });
        }
        baseDeDonnees.SaveChanges();
    }

    private record DepartDeLaSemaineDeDemonstration(string VilleDeDepart, string VilleDArrivee, double HeureDeDepart, string NumeroInterneDuBus, bool AvecHotesse);

    private static readonly DepartDeLaSemaineDeDemonstration[] DepartsDeChaqueJour =
    [
        new("Douala", "Yaoundé", 7, "TE-004", true),
        new("Yaoundé", "Douala", 14, "TE-004", true),
        new("Douala", "Yaoundé", 9, "TE-007", false),
        new("Yaoundé", "Douala", 15.5, "TE-007", false),
        new("Douala", "Yaoundé", 10, "TE-015", false),
        new("Yaoundé", "Douala", 16, "TE-015", false),
        new("Douala", "Kribi", 8, "TE-009", true),
        new("Kribi", "Douala", 14, "TE-009", true)
    ];

    private const int NombreDeJoursDeDepartsDeDemonstration = 7;

    public static void AjouterUneSemaineDeDepartsSiAucunDepartAVenir(BaseDeDonneesMboaTrip baseDeDonnees, IConfiguration configuration)
    {
        if (!LesDonneesDeDemonstrationSontActivees(configuration))
            return;
        DateTime maintenant = DateTime.Now;
        bool ilExisteUnDepartAVenir = baseDeDonnees.Departs.Any(depart => depart.Mission != null && depart.Mission.Debut > maintenant);
        if (ilExisteUnDepartAVenir)
            return;

        AjouterLesBusManquantsPourLesTroisTypes(baseDeDonnees);
        AjouterLesEmployesManquantsDeChaqueRole(baseDeDonnees);

        List<Employe> chauffeurs = baseDeDonnees.Employes
            .Where(employe => employe.Role == NomsDesRoles.Chauffeur && employe.Statut == StatutsDuCompte.Actif)
            .OrderBy(employe => employe.Identifiant).ToList();
        List<Employe> hotesses = baseDeDonnees.Employes
            .Where(employe => employe.Role == NomsDesRoles.Hotesse && employe.Statut == StatutsDuCompte.Actif)
            .OrderBy(employe => employe.Identifiant).ToList();
        List<Trajet> trajets = baseDeDonnees.Trajets.Where(trajet => trajet.EstActif).ToList();
        Dictionary<string, Bus> busParNumero = baseDeDonnees.Bus.ToList().ToDictionary(bus => bus.NumeroInterne);
        if (chauffeurs.Count < DepartsDeChaqueJour.Length || trajets.Count == 0)
            return;

        for (int jour = 0; jour < NombreDeJoursDeDepartsDeDemonstration; jour++)
        {
            int numeroDeLaHotesse = 0;
            for (int position = 0; position < DepartsDeChaqueJour.Length; position++)
            {
                DepartDeLaSemaineDeDemonstration modele = DepartsDeChaqueJour[position];
                DateTime debut = DateTime.Today.AddDays(jour).AddHours(modele.HeureDeDepart);
                Trajet? trajet = trajets.FirstOrDefault(trajetCherche => trajetCherche.VilleDeDepart == modele.VilleDeDepart && trajetCherche.VilleDArrivee == modele.VilleDArrivee);
                if (debut < maintenant.AddHours(1) || trajet is null || !busParNumero.TryGetValue(modele.NumeroInterneDuBus, out Bus? bus))
                    continue;

                int? hotesseId = null;
                if (modele.AvecHotesse && hotesses.Count > 0)
                    hotesseId = hotesses[numeroDeLaHotesse++ % hotesses.Count].Id;

                Mission mission = CreerUneMission(trajet.VilleDeDepart, trajet.VilleDArrivee, debut, debut.AddMinutes(trajet.DureeEstimeeEnMinutes),
                    bus.Id, chauffeurs[position].Id, hotesseId ?? 0);
                mission.HotesseId = hotesseId;
                baseDeDonnees.Missions.Add(mission);
                baseDeDonnees.SaveChanges();

                baseDeDonnees.Departs.Add(new Depart
                {
                    NumeroDuDepart = $"{CodeDeVille(trajet.VilleDeDepart)}-{CodeDeVille(trajet.VilleDArrivee)}-{debut:ddMM-HHmm}-{bus.NumeroInterne}",
                    TrajetId = trajet.Id,
                    MissionId = mission.Id,
                    TarifNormal = trajet.TarifNormal,
                    TarifVip = TypesDeBus.PeutAvoirDesPlacesVip(bus.TypeDeBus) ? trajet.TarifVip : trajet.TarifNormal,
                    Etat = EtatsDuDepart.Programme,
                    MinutesDeFermetureDesReservations = 30,
                    DateDeCreation = DateTime.Now
                });
            }
        }
        baseDeDonnees.SaveChanges();
    }

    private static string CodeDeVille(string ville)
        => new string(ville.Normalize(System.Text.NormalizationForm.FormD)
            .Where(lettre => char.IsLetter(lettre) && lettre < 128).Take(3).ToArray()).ToUpperInvariant();

    private static void AjouterLesBusManquantsPourLesTroisTypes(BaseDeDonneesMboaTrip baseDeDonnees)
    {
        if (!baseDeDonnees.Bus.Any(bus => bus.NumeroInterne == "TE-009"))
            baseDeDonnees.Bus.Add(CreerUnBus("TE-009", "LT 615 CM", TypesDeBus.GrandPorteur, "Yutong", "ZK6122", 2021, 96400, EtatsMecaniques.Bon, StatutsDuBus.Disponible));
        if (!baseDeDonnees.Bus.Any(bus => bus.NumeroInterne == "TE-015"))
            baseDeDonnees.Bus.Add(CreerUnBus("TE-015", "CE 904 TE", TypesDeBus.MoyenBus, "Hyundai", "County", 2022, 61200, EtatsMecaniques.Bon, StatutsDuBus.Disponible));
        baseDeDonnees.SaveChanges();
    }

    private static void AjouterLesEmployesManquantsDeChaqueRole(BaseDeDonneesMboaTrip baseDeDonnees)
    {
        var employesAttendus = new[]
        {
            CreerUnEmploye("MBARGA", "Paul", "690000101", NomsDesRoles.Chauffeur, "CM-PC-458812"),
            CreerUnEmploye("NJOYA", "Ibrahim", "690000102", NomsDesRoles.Chauffeur, "CM-PC-512930"),
            CreerUnEmploye("EKANE", "Thomas", "690000103", NomsDesRoles.Chauffeur, "CM-PC-377104"),
            CreerUnEmploye("ATANGANA", "Roger", "690000104", NomsDesRoles.Chauffeur, "CM-PC-610245"),
            CreerUnEmploye("FOKOU", "Serge", "690000105", NomsDesRoles.Chauffeur, "CM-PC-702318"),
            CreerUnEmploye("ESSOMBA", "Hervé", "690000106", NomsDesRoles.Chauffeur, "CM-PC-815562"),
            CreerUnEmploye("TCHAMBA", "Michel", "690000107", NomsDesRoles.Chauffeur, "CM-PC-927140"),
            CreerUnEmploye("NDJOCK", "Martin", "690000108", NomsDesRoles.Chauffeur, "CM-PC-438906"),
            CreerUnEmploye("NGONO", "Carine", "690000201", NomsDesRoles.Hotesse, ""),
            CreerUnEmploye("TCHOUPO", "Linda", "690000202", NomsDesRoles.Hotesse, ""),
            CreerUnEmploye("BELLA", "Sandrine", "690000203", NomsDesRoles.Hotesse, ""),
            CreerUnEmploye("MOUAFO", "Grâce", "690000204", NomsDesRoles.Hotesse, ""),
            CreerUnEmploye("NANA", "Estelle", "690000301", NomsDesRoles.Caissiere, ""),
            CreerUnEmploye("KAMGA", "Brigitte", "690000302", NomsDesRoles.Caissiere, ""),
            CreerUnEmploye("ONANA", "Sylvie", "690000401", NomsDesRoles.Receptionniste, ""),
            CreerUnEmploye("DJOMO", "Patrick", "690000501", NomsDesRoles.Comptable, ""),
            CreerUnEmploye("ABENA", "Jacques", "690000601", NomsDesRoles.Reparateur, "")
        };

        List<string> identifiantsExistants = baseDeDonnees.Employes.Select(employe => employe.Identifiant).ToList();
        List<Employe> nouveauxEmployes = employesAttendus.Where(employe => !identifiantsExistants.Contains(employe.Identifiant)).ToList();
        if (nouveauxEmployes.Count == 0)
            return;
        baseDeDonnees.Employes.AddRange(nouveauxEmployes.ToArray());
        baseDeDonnees.SaveChanges();

        List<int> chauffeursSansFiche = nouveauxEmployes.Where(employe => employe.Role == NomsDesRoles.Chauffeur).Select(employe => employe.Id).ToList();
        foreach (int identifiantDuChauffeur in chauffeursSansFiche)
            if (!baseDeDonnees.FichesDuPersonnel.Any(fiche => fiche.EmployeId == identifiantDuChauffeur))
                baseDeDonnees.FichesDuPersonnel.Add(new FicheDuPersonnel { EmployeId = identifiantDuChauffeur, CategorieDuPermis = "D", DateDExpirationDuPermis = DateTime.Today.AddYears(3) });
        baseDeDonnees.SaveChanges();
    }

    private static Trajet CreerUnTrajet(string villeDeDepart, string villeDArrivee, int dureeEnMinutes, int distanceEnKilometres,
        decimal tarifNormal, decimal tarifVip, string escales)
        => new()
        {
            VilleDeDepart = villeDeDepart,
            VilleDArrivee = villeDArrivee,
            DureeEstimeeEnMinutes = dureeEnMinutes,
            DistanceEnKilometres = distanceEnKilometres,
            TarifNormal = tarifNormal,
            TarifVip = tarifVip,
            EscalesSepareesParDesPointsVirgules = escales,
            EstActif = true
        };

    public static void AjouterDesClientsDExempleSiAucunClient(BaseDeDonneesMboaTrip baseDeDonnees, IConfiguration configuration)
    {
        if (!LesDonneesDeDemonstrationSontActivees(configuration) || baseDeDonnees.Clients.Any())
            return;

        baseDeDonnees.Clients.AddRange(
            CreerUnClient("MBALLA", "Jean Pierre", "677112233", "112345678", new DateTime(1990, 4, 12), estVip: true, "Repas sans piment"),
            CreerUnClient("NGO BIKOK", "Marie", "699445566", "114567890", new DateTime(1985, 9, 3), estVip: false, ""),
            CreerUnClient("FOTSO", "Armand", "655778899", "", null, estVip: false, "Voyage avec un enfant de 4 ans"));
        baseDeDonnees.SaveChanges();
    }

    private static Client CreerUnClient(string nom, string prenom, string telephone, string numeroCni, DateTime? dateDeNaissance, bool estVip, string besoins)
        => new()
        {
            Nom = nom,
            Prenom = prenom,
            Telephone = telephone,
            NumeroCni = numeroCni,
            DateDeNaissance = dateDeNaissance,
            EstVip = estVip,
            BesoinsParticuliers = besoins,
            DateDeCreation = DateTime.Now,
            CreeParNom = AuteurDesDonneesDeDemonstration
        };

    private static Employe CreerUnEmploye(string nom, string prenom, string telephone, string role, string numeroDuPermis)
        => new()
        {
            Identifiant = telephone,
            Nom = nom,
            Prenom = prenom,
            Telephone = telephone,
            Role = role,
            Statut = StatutsDuCompte.Actif,
            NumeroDuPermis = numeroDuPermis,
            EmpreinteDuMotDePasse = HachageDesMotsDePasse.CalculerLEmpreinte(MotDePasseDuPersonnelDeDemonstration),
            DoitChangerSonMotDePasse = true,
            DateDeCreation = DateTime.Now
        };

    private static Mission CreerUneMission(string villeDeDepart, string villeDArrivee, DateTime debut, DateTime finPrevue, int busId, int chauffeurId, int hotesseId)
        => new()
        {
            VilleDeDepart = villeDeDepart,
            VilleDArrivee = villeDArrivee,
            Debut = debut,
            FinPrevue = finPrevue,
            BusId = busId,
            ChauffeurId = chauffeurId,
            HotesseId = hotesseId,
            Statut = StatutsDeMission.Programmee,
            DateDeProgrammation = DateTime.Now
        };

    private static Bus CreerUnBus(string numeroInterne, string immatriculation, TypeDeBus type, string marque, string modele,
        int anneeDeMiseEnService, int kilometrage, string etatMecanique, string statut)
        => new()
        {
            NumeroInterne = numeroInterne,
            Immatriculation = immatriculation,
            TypeDeBus = type.Nom,
            CapaciteReelle = type.CapaciteParDefaut,
            Marque = marque,
            Modele = modele,
            AnneeDeMiseEnService = anneeDeMiseEnService,
            Kilometrage = kilometrage,
            EtatMecanique = etatMecanique,
            Statut = statut,
            DateDuDernierChangementDeStatut = DateTime.Now,
            DateDAjout = DateTime.Now
        };

    private static DocumentDuBus CreerUnDocument(string typeDeDocument, string numero, DateTime dateDeDelivrance, DateTime? dateDExpiration)
        => new()
        {
            TypeDeDocument = typeDeDocument,
            Numero = numero,
            DateDeDelivrance = dateDeDelivrance,
            DateDExpiration = dateDExpiration,
            DateDEnregistrement = DateTime.Now
        };

    private static DepenseDuBus CreerUneDepense(string categorie, decimal montant, DateTime dateDeLaDepense, string description)
        => new()
        {
            Categorie = categorie,
            Montant = montant,
            DateDeLaDepense = dateDeLaDepense,
            Description = description,
            EnregistreeParNom = AuteurDesDonneesDeDemonstration,
            DateDEnregistrement = DateTime.Now
        };
}
