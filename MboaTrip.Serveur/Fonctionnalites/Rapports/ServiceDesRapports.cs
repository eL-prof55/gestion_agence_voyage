using MboaTrip.Commun.Billets;
using MboaTrip.Commun.Departs;
using MboaTrip.Commun.Flotte;
using MboaTrip.Commun.Rapports;
using MboaTrip.Commun.Reparations;
using MboaTrip.Serveur.BaseDeDonnees;
using MboaTrip.Serveur.Fonctionnalites.ActivityTrace;
using MboaTrip.Serveur.Fonctionnalites.Departs;
using MboaTrip.Serveur.Fonctionnalites.Emails;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using Microsoft.EntityFrameworkCore;

namespace MboaTrip.Serveur.Fonctionnalites.Rapports;

public class ServiceDesRapports
{
    private const int NombreMaximumDeJoursDansUnRapport = 366;

    private readonly BaseDeDonneesMboaTrip baseDeDonnees;
    private readonly ServiceDesDocumentsProteges serviceDesDocumentsProteges;
    private readonly ServiceDEnvoiDesEmails serviceDEnvoiDesEmails;
    private readonly ServiceActivityTrace serviceActivityTrace;
    private readonly ParametresDesRapports parametres;

    public ServiceDesRapports(BaseDeDonneesMboaTrip baseDeDonnees, ServiceDesDocumentsProteges serviceDesDocumentsProteges,
        ServiceDEnvoiDesEmails serviceDEnvoiDesEmails, ServiceActivityTrace serviceActivityTrace, ParametresDesRapports parametres)
    {
        this.baseDeDonnees = baseDeDonnees;
        this.serviceDesDocumentsProteges = serviceDesDocumentsProteges;
        this.serviceDEnvoiDesEmails = serviceDEnvoiDesEmails;
        this.serviceActivityTrace = serviceActivityTrace;
        this.parametres = parametres;
    }

    public static string? VerifierLaPeriode(string typeDeRapport, DateTime debut, DateTime fin)
    {
        if (!TypesDeRapport.EstUnTypeConnu(typeDeRapport))
            return "Type de rapport inconnu.";
        if (fin <= debut)
            return "La fin de la période doit être après le début.";
        if ((fin - debut).TotalDays > NombreMaximumDeJoursDansUnRapport)
            return $"Un rapport ne peut pas couvrir plus de {NombreMaximumDeJoursDansUnRapport} jours.";
        return null;
    }

    private class PaiementPourLeRapport
    {
        public decimal Montant { get; init; }
        public bool EstUnRemboursement { get; init; }
        public string ModeDePaiement { get; init; } = "";
        public string ParNom { get; init; } = "";
        public DateTime DateEtHeure { get; init; }
        public string VilleDeDepart { get; init; } = "";
        public string VilleDArrivee { get; init; } = "";
    }

    public RapportDeLActivite ConstruireLeRapport(string typeDeRapport, DateTime debut, DateTime fin)
    {
        List<PaiementPourLeRapport> paiements = LireLesPaiements(debut, fin);
        List<PaiementPourLeRapport> encaissements = paiements.Where(paiement => !paiement.EstUnRemboursement).ToList();
        decimal totalEncaisse = encaissements.Sum(paiement => paiement.Montant);
        decimal totalRembourse = paiements.Where(paiement => paiement.EstUnRemboursement).Sum(paiement => paiement.Montant);

        List<Depart> departs = baseDeDonnees.Departs
            .Include(depart => depart.Trajet)
            .Include(depart => depart.Mission).ThenInclude(mission => mission!.Bus)
            .Where(depart => depart.Mission!.Debut >= debut && depart.Mission.Debut < fin)
            .ToList();
        List<Depart> departsMaintenus = departs.Where(depart => depart.Etat != EtatsDuDepart.Annule).ToList();
        List<int> identifiantsDesDeparts = departsMaintenus.Select(depart => depart.Id).ToList();
        Dictionary<int, int> placesOccupeesParDepart = baseDeDonnees.Billets
            .Where(billet => identifiantsDesDeparts.Contains(billet.DepartId)
                && (billet.Statut == StatutsDuBillet.Reserve || billet.Statut == StatutsDuBillet.Valide || billet.Statut == StatutsDuBillet.Utilise))
            .Select(billet => billet.DepartId)
            .ToList()
            .GroupBy(departId => departId)
            .ToDictionary(groupe => groupe.Key, groupe => groupe.Count());

        List<LigneDeRecetteParTrajet> recettesParTrajet = ConstruireLesRecettesParTrajet(encaissements, paiements, departsMaintenus, placesOccupeesParDepart);
        int placesOccupees = recettesParTrajet.Sum(ligne => ligne.PlacesOccupees);
        int placesProposees = recettesParTrajet.Sum(ligne => ligne.PlacesProposees);

        var billetsDeLaPeriode = baseDeDonnees.Billets
            .Where(billet => billet.DateDeVente >= debut && billet.DateDeVente < fin)
            .Select(billet => billet.Statut)
            .ToList();

        var depensesDesBus = baseDeDonnees.DepensesDesBus
            .Include(depense => depense.Bus)
            .Where(depense => depense.DateDeLaDepense >= debut && depense.DateDeLaDepense < fin)
            .ToList();
        var depensesDeCaisse = baseDeDonnees.DepensesDeCaisse
            .Where(depense => depense.DateEtHeure >= debut && depense.DateEtHeure < fin)
            .ToList();
        var sessionsDeCaisse = baseDeDonnees.SessionsDeCaisse
            .Where(session => session.Ouverture >= debut && session.Ouverture < fin)
            .ToList();
        var signalements = baseDeDonnees.SignalementsTerrain
            .Where(signalement => signalement.DateEtHeure >= debut && signalement.DateEtHeure < fin)
            .Select(signalement => signalement.EstUneUrgence)
            .ToList();
        var interventionsValidees = baseDeDonnees.InterventionsDeReparation
            .Include(intervention => intervention.Pieces)
            .Where(intervention => intervention.Statut == StatutsDIntervention.Validee
                && intervention.DateDeValidation >= debut && intervention.DateDeValidation < fin)
            .ToList();

        List<LigneDeMontant> depensesParCategorie = depensesDesBus
            .GroupBy(depense => depense.Categorie)
            .Select(groupe => new LigneDeMontant($"Bus · {groupe.Key}", groupe.Sum(depense => depense.Montant)))
            .Concat(depensesDeCaisse
                .GroupBy(depense => depense.Categorie)
                .Select(groupe => new LigneDeMontant($"Caisse · {groupe.Key}", groupe.Sum(depense => depense.Montant))))
            .OrderByDescending(ligne => ligne.Montant)
            .ToList();

        var rapport = new RapportDeLActivite(
            typeDeRapport, debut, fin, DateTime.Now,
            totalEncaisse, totalRembourse,
            depensesDesBus.Sum(depense => depense.Montant),
            depensesDeCaisse.Sum(depense => depense.Montant),
            billetsDeLaPeriode.Count(statut => statut is StatutsDuBillet.Valide or StatutsDuBillet.Utilise),
            billetsDeLaPeriode.Count(statut => statut is StatutsDuBillet.Annule or StatutsDuBillet.Rembourse),
            departs.Count,
            departs.Count - departsMaintenus.Count,
            placesProposees == 0 ? 0 : Math.Round(100.0 * placesOccupees / placesProposees, 1),
            sessionsDeCaisse.Count,
            sessionsDeCaisse.Sum(session => session.Ecart ?? 0),
            signalements.Count,
            signalements.Count(estUneUrgence => estUneUrgence),
            interventionsValidees.Count,
            interventionsValidees.Sum(intervention => intervention.MainDOeuvre + intervention.Pieces.Sum(piece => piece.Quantite * piece.PrixUnitaire)),
            baseDeDonnees.AlertesDeLAgence.Count(alerte => !alerte.EstTraitee),
            encaissements.GroupBy(paiement => paiement.ModeDePaiement)
                .Select(groupe => new LigneDeMontant(groupe.Key, groupe.Sum(paiement => paiement.Montant)))
                .OrderByDescending(ligne => ligne.Montant)
                .ToList(),
            recettesParTrajet,
            depensesParCategorie,
            encaissements.GroupBy(paiement => paiement.ParNom)
                .Select(groupe => new LigneDeVenteParEmploye(groupe.Key, groupe.Count(), groupe.Sum(paiement => paiement.Montant)))
                .OrderByDescending(ligne => ligne.Montant)
                .ToList(),
            [], []);

        var busLePlusCouteux = depensesDesBus
            .GroupBy(depense => depense.Bus?.NumeroInterne ?? "")
            .Select(groupe => new { NumeroInterne = groupe.Key, Total = groupe.Sum(depense => depense.Montant) })
            .OrderByDescending(ligne => ligne.Total)
            .FirstOrDefault();
        TimeSpan dureeDeLaPeriode = fin - debut;
        var donnees = new DonneesPourLAnalyse(
            LireLesPaiements(debut - dureeDeLaPeriode, debut).Where(paiement => !paiement.EstUnRemboursement).Sum(paiement => paiement.Montant),
            dureeDeLaPeriode.TotalDays <= 1 ? "la veille" : "la période précédente",
            encaissements.Count == 0 ? null : encaissements.GroupBy(paiement => paiement.DateEtHeure.Hour).OrderByDescending(groupe => groupe.Count()).First().Key,
            busLePlusCouteux?.NumeroInterne ?? "",
            busLePlusCouteux?.Total ?? 0,
            depensesDesBus.Where(depense => depense.Categorie == CategoriesDeDepense.Carburant).Sum(depense => depense.Montant));

        // Ventilation financière factuelle par bus. Les remboursements diminuent les recettes ;
        // seules les dépenses explicitement rattachées à un bus sont imputées à ce véhicule.
        var mouvementsParBus = (from paiement in baseDeDonnees.PaiementsDesBillets
                                 join billet in baseDeDonnees.Billets on paiement.BilletId equals billet.Id
                                 join depart in baseDeDonnees.Departs on billet.DepartId equals depart.Id
                                 join mission in baseDeDonnees.Missions on depart.MissionId equals mission.Id
                                 join bus in baseDeDonnees.Bus on mission.BusId equals bus.Id
                                 where paiement.DateEtHeure >= debut && paiement.DateEtHeure < fin
                                 select new
                                 {
                                     bus.Id,
                                     bus.NumeroInterne,
                                     Recette = paiement.EstUnRemboursement ? -paiement.Montant : paiement.Montant
                                 }).ToList();

        var recettesBus = mouvementsParBus.GroupBy(mouvement => mouvement.Id)
            .ToDictionary(groupe => groupe.Key, groupe => new
            {
                Nom = groupe.First().NumeroInterne,
                Recettes = groupe.Sum(mouvement => mouvement.Recette)
            });
        var depensesBus = depensesDesBus.GroupBy(depense => depense.BusId)
            .ToDictionary(groupe => groupe.Key, groupe => groupe.Sum(depense => depense.Montant));
        var identifiantsBus = recettesBus.Keys.Union(depensesBus.Keys).ToList();
        var nomsBus = baseDeDonnees.Bus.Where(bus => identifiantsBus.Contains(bus.Id))
            .Select(bus => new { bus.Id, bus.NumeroInterne, bus.Immatriculation }).ToList()
            .ToDictionary(bus => bus.Id, bus => string.IsNullOrWhiteSpace(bus.NumeroInterne) ? bus.Immatriculation : bus.NumeroInterne);
        List<LigneDeRentabiliteDuBus> rentabiliteParBus = identifiantsBus
            .Select(id =>
            {
                decimal recettes = recettesBus.TryGetValue(id, out var recette) ? recette.Recettes : 0m;
                decimal depenses = depensesBus.TryGetValue(id, out decimal depense) ? depense : 0m;
                return new LigneDeRentabiliteDuBus(nomsBus.GetValueOrDefault(id) ?? $"Bus #{id}",
                    recettes, depenses, recettes - depenses);
            })
            .OrderByDescending(ligne => ligne.Resultat)
            .ToList();

        return rapport with
        {
            PointsCles = AnalyseIntelligenteDuRapport.TrouverLesPointsCles(rapport, donnees),
            Recommandations = AnalyseIntelligenteDuRapport.ProposerDesRecommandations(rapport, donnees),
            RentabiliteParBus = rentabiliteParBus
        };
    }

    private List<PaiementPourLeRapport> LireLesPaiements(DateTime debut, DateTime fin)
        => (from paiement in baseDeDonnees.PaiementsDesBillets
            join billet in baseDeDonnees.Billets on paiement.BilletId equals billet.Id
            join depart in baseDeDonnees.Departs on billet.DepartId equals depart.Id
            join trajet in baseDeDonnees.Trajets on depart.TrajetId equals trajet.Id
            where paiement.DateEtHeure >= debut && paiement.DateEtHeure < fin
            select new PaiementPourLeRapport
            {
                Montant = paiement.Montant,
                EstUnRemboursement = paiement.EstUnRemboursement,
                ModeDePaiement = paiement.ModeDePaiement,
                ParNom = paiement.ParNom,
                DateEtHeure = paiement.DateEtHeure,
                VilleDeDepart = trajet.VilleDeDepart,
                VilleDArrivee = trajet.VilleDArrivee
            }).ToList();

    private static List<LigneDeRecetteParTrajet> ConstruireLesRecettesParTrajet(List<PaiementPourLeRapport> encaissements,
        List<PaiementPourLeRapport> tousLesPaiements, List<Depart> departsMaintenus, Dictionary<int, int> placesOccupeesParDepart)
    {
        IEnumerable<string> tousLesTrajets = departsMaintenus.Select(depart => NomDuTrajet(depart.Trajet!.VilleDeDepart, depart.Trajet.VilleDArrivee))
            .Concat(encaissements.Select(paiement => NomDuTrajet(paiement.VilleDeDepart, paiement.VilleDArrivee)))
            .Distinct();

        return tousLesTrajets.Select(trajet =>
            {
                List<Depart> departsDuTrajet = departsMaintenus
                    .Where(depart => NomDuTrajet(depart.Trajet!.VilleDeDepart, depart.Trajet.VilleDArrivee) == trajet)
                    .ToList();
                decimal recette = tousLesPaiements
                    .Where(paiement => NomDuTrajet(paiement.VilleDeDepart, paiement.VilleDArrivee) == trajet)
                    .Sum(paiement => paiement.EstUnRemboursement ? -paiement.Montant : paiement.Montant);
                return new LigneDeRecetteParTrajet(trajet, departsDuTrajet.Count,
                    departsDuTrajet.Sum(depart => placesOccupeesParDepart.TryGetValue(depart.Id, out int places) ? places : 0),
                    departsDuTrajet.Sum(depart => depart.Mission?.Bus?.CapaciteReelle ?? 0),
                    recette);
            })
            .OrderByDescending(ligne => ligne.Recette)
            .ToList();
    }

    private static string NomDuTrajet(string villeDeDepart, string villeDArrivee) => $"{villeDeDepart} → {villeDArrivee}";

    public async Task<(string? Erreur, RapportGenereAffiche? Rapport)> GenererEtEnregistrerAsync(DemandeDeRapport demande, string generePar, EmployeConnecte? employe)
    {
        string? erreur = VerifierLaPeriode(demande.TypeDeRapport, demande.Debut, demande.Fin);
        if (erreur is not null)
            return (erreur, null);

        RapportDeLActivite rapport = ConstruireLeRapport(demande.TypeDeRapport, demande.Debut, demande.Fin);
        byte[] contenuDuPdf = GenerateurDuRapportPdf.Generer(rapport, parametres.NomDeLAgence);
        string nomDuFichier = $"MboaTrip_Rapport_{demande.TypeDeRapport}_{demande.Debut:yyyy-MM-dd}.pdf"
            .Replace("é", "e");
        string resume = $"Encaissé {rapport.TotalEncaisse:N0} FCFA · résultat {rapport.Resultat:N0} FCFA · {rapport.BilletsVendus} billets · remplissage {rapport.TauxDeRemplissageMoyen:0.#} %";

        var rapportGenere = new RapportGenere
        {
            TypeDeRapport = demande.TypeDeRapport,
            Debut = demande.Debut,
            Fin = demande.Fin,
            DateDeGeneration = DateTime.Now,
            GenerePar = generePar,
            NomDuFichier = nomDuFichier,
            FichierProtege = serviceDesDocumentsProteges.EnregistrerUnDocument(contenuDuPdf),
            Resume = resume
        };

        if (demande.EnvoyerParEmail)
        {
            string? erreurDEnvoi = await serviceDEnvoiDesEmails.EnvoyerAuxResponsablesAsync(
                $"MboaTrip · Rapport {demande.TypeDeRapport.ToLowerInvariant()} {rapport.Periode}",
                ConstruireLeCorpsDeLEmail(rapport),
                contenuDuPdf, nomDuFichier);
            rapportGenere.EnvoyeParEmail = erreurDEnvoi is null;
            rapportGenere.ErreurDEnvoi = erreurDEnvoi ?? "";
        }

        baseDeDonnees.RapportsGeneres.Add(rapportGenere);
        baseDeDonnees.SaveChanges();
        if (employe is not null)
            serviceActivityTrace.Enregistrer(employe, "Rapport généré", $"{demande.TypeDeRapport} {rapport.Periode}{(rapportGenere.EnvoyeParEmail ? " · envoyé par e-mail" : "")}");
        return (null, TransformerEnRapportAffiche(rapportGenere));
    }

    private static string ConstruireLeCorpsDeLEmail(RapportDeLActivite rapport)
    {
        string pointsCles = string.Join("", rapport.PointsCles.Select(point => $"<li>{System.Net.WebUtility.HtmlEncode(point)}</li>"));
        string recommandations = string.Join("", rapport.Recommandations.Select(recommandation => $"<li>{System.Net.WebUtility.HtmlEncode(recommandation)}</li>"));
        return $"""
            <div style="font-family:Segoe UI,Arial,sans-serif;color:#13261D">
              <div style="background:#0F2A20;color:#E9D8B4;padding:16px 20px;font-size:20px"><b>MboaTrip</b> · Daily Intelligence Report</div>
              <div style="height:5px;background:linear-gradient(90deg,#007A5E 33%,#CE1126 33% 66%,#FCD116 66%)"></div>
              <p>Rapport {System.Net.WebUtility.HtmlEncode(rapport.TypeDeRapport.ToLowerInvariant())} {rapport.Periode}.</p>
              <p><b>Encaissé :</b> {rapport.TotalEncaisse:N0} FCFA · <b>Résultat :</b> {rapport.Resultat:N0} FCFA · <b>Billets :</b> {rapport.BilletsVendus}</p>
              <h3>Points clés</h3><ul>{pointsCles}</ul>
              <h3>Recommandations</h3><ul>{recommandations}</ul>
              <p style="color:#4E6358">Le rapport complet est en pièce jointe (PDF). Il est aussi disponible dans l'application, menu « Rapports ».</p>
            </div>
            """;
    }

    public List<RapportGenereAffiche> ListerLesRapportsGeneres()
        => baseDeDonnees.RapportsGeneres
            .OrderByDescending(rapport => rapport.DateDeGeneration)
            .Take(100)
            .ToList()
            .Select(TransformerEnRapportAffiche)
            .ToList();

    public DocumentPdf? LireLePdf(int identifiantDuRapport, EmployeConnecte employe)
    {
        RapportGenere? rapport = baseDeDonnees.RapportsGeneres.Find(identifiantDuRapport);
        byte[]? contenu = rapport is null ? null : serviceDesDocumentsProteges.LireUnDocument(rapport.FichierProtege);
        if (rapport is null || contenu is null)
            return null;
        serviceActivityTrace.Enregistrer(employe, "Rapport téléchargé", rapport.NomDuFichier);
        return new DocumentPdf(rapport.NomDuFichier, Convert.ToBase64String(contenu));
    }

    public bool LeRapportExisteDeja(string typeDeRapport, DateTime debut)
        => baseDeDonnees.RapportsGeneres.Any(rapport => rapport.TypeDeRapport == typeDeRapport && rapport.Debut == debut && rapport.GenerePar == GenerePourLeProgrammeAutomatique);

    public const string GenerePourLeProgrammeAutomatique = "Envoi automatique";

    private static RapportGenereAffiche TransformerEnRapportAffiche(RapportGenere rapport)
        => new(rapport.Id, rapport.TypeDeRapport, rapport.Debut, rapport.Fin, rapport.DateDeGeneration, rapport.GenerePar,
            rapport.NomDuFichier, rapport.EnvoyeParEmail, rapport.ErreurDEnvoi, rapport.Resume);
}
