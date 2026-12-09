using MboaTrip.Commun.BusHealth;
using MboaTrip.Commun.Flotte;
using MboaTrip.Commun.Roles;
using MboaTrip.Serveur.BaseDeDonnees;
using MboaTrip.Serveur.Fonctionnalites.ActivityTrace;
using MboaTrip.Serveur.Fonctionnalites.BusHealth;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using Microsoft.EntityFrameworkCore;

namespace MboaTrip.Serveur.Fonctionnalites.Flotte;

public class ServiceDesBus
{
    private readonly BaseDeDonneesMboaTrip baseDeDonnees;
    private readonly ServiceBusHealth serviceBusHealth;
    private readonly ServiceActivityTrace serviceActivityTrace;

    public ServiceDesBus(BaseDeDonneesMboaTrip baseDeDonnees, ServiceBusHealth serviceBusHealth, ServiceActivityTrace serviceActivityTrace)
    {
        this.baseDeDonnees = baseDeDonnees;
        this.serviceBusHealth = serviceBusHealth;
        this.serviceActivityTrace = serviceActivityTrace;
    }

    public List<BusAffiche> ListerLesBus()
    {
        List<Bus> tousLesBus = serviceBusHealth.ChargerLesBusAvecLeurDossier();
        return tousLesBus
            .OrderBy(bus => bus.NumeroInterne)
            .Select(bus => TransformerEnBusAffiche(bus, serviceBusHealth.CalculerLesAlertesDuBus(bus, tousLesBus)))
            .ToList();
    }

    public List<BusAffiche> ListerLesBusQuiPeuventEtreAffectes(string typeDeBus)
        => ListerLesBus()
            .Where(bus => bus.PeutEtreAffecte && (string.IsNullOrEmpty(typeDeBus) || bus.TypeDeBus == typeDeBus))
            .ToList();

    public DossierDuBus? LireLeDossierDuBus(int identifiantDuBus)
    {
        List<Bus> tousLesBus = serviceBusHealth.ChargerLesBusAvecLeurDossier();
        Bus? bus = tousLesBus.FirstOrDefault(busCherche => busCherche.Id == identifiantDuBus);
        if (bus is null)
            return null;

        List<AlerteBusHealth> alertes = serviceBusHealth.CalculerLesAlertesDuBus(bus, tousLesBus);
        DateTime debutDuMois = new(DateTime.Today.Year, DateTime.Today.Month, 1);

        return new DossierDuBus(
            TransformerEnBusAffiche(bus, alertes),
            bus.Marque,
            bus.Modele,
            bus.AnneeDeMiseEnService,
            bus.MotifDuStatut,
            bus.DateDuDernierChangementDeStatut,
            bus.Depenses.Where(depense => depense.DateDeLaDepense >= debutDuMois).Sum(depense => depense.Montant),
            bus.Depenses.Sum(depense => depense.Montant),
            bus.Depenses
                .OrderByDescending(depense => depense.DateDeLaDepense)
                .Select(depense => new DepenseAffichee(depense.Id, depense.DateDeLaDepense, depense.Categorie,
                    depense.Montant, depense.Description, depense.EnregistreeParNom))
                .ToList(),
            bus.Documents
                .OrderBy(document => document.TypeDeDocument)
                .ThenByDescending(document => document.DateDExpiration)
                .Select(document => new DocumentAffiche(document.Id, document.TypeDeDocument, document.Numero,
                    document.DateDeDelivrance, document.DateDExpiration,
                    document.DateDExpiration is null ? null : (document.DateDExpiration.Value.Date - DateTime.Today).Days))
                .ToList(),
            bus.Entretiens
                .OrderBy(entretien => entretien.EstEffectue)
                .ThenBy(entretien => entretien.DatePrevue)
                .Select(entretien => new EntretienAffiche(entretien.Id, entretien.TypeDEntretien, entretien.DatePrevue,
                    entretien.KilometragePrevu, entretien.EstEffectue, entretien.DateEffectuee, entretien.Remarque))
                .ToList(),
            alertes);
    }

    public string? AjouterUnBus(DemandeDeBus demande, EmployeConnecte administrateur)
    {
        string? erreur = ReglesDuBus.VerifierLaDemande(demande);
        if (erreur is not null)
            return erreur;

        string immatriculation = ReglesDuBus.NormaliserLImmatriculation(demande.Immatriculation);
        string numeroInterne = demande.NumeroInterne.Trim().ToUpperInvariant();
        if (baseDeDonnees.Bus.Any(bus => bus.Immatriculation == immatriculation))
            return $"Un bus avec l'immatriculation {immatriculation} existe déjà.";
        if (baseDeDonnees.Bus.Any(bus => bus.NumeroInterne == numeroInterne))
            return $"Le numéro interne {numeroInterne} est déjà utilisé.";

        baseDeDonnees.Bus.Add(new Bus
        {
            Immatriculation = immatriculation,
            NumeroInterne = numeroInterne,
            TypeDeBus = demande.TypeDeBus,
            CapaciteReelle = demande.CapaciteReelle,
            Marque = demande.Marque.Trim(),
            Modele = demande.Modele.Trim(),
            AnneeDeMiseEnService = demande.AnneeDeMiseEnService,
            Kilometrage = demande.Kilometrage,
            EtatMecanique = demande.EtatMecanique,
            Statut = StatutsDuBus.Disponible,
            DateDuDernierChangementDeStatut = DateTime.Now,
            DateDAjout = DateTime.Now
        });
        baseDeDonnees.SaveChanges();
        serviceActivityTrace.Enregistrer(administrateur, "Ajout d'un bus", $"{numeroInterne} · {immatriculation} · {demande.TypeDeBus} {demande.CapaciteReelle} places");
        return null;
    }

    public string? MettreAJourLeBus(int identifiantDuBus, DemandeDeMiseAJourDuBus demande, EmployeConnecte employe)
    {
        Bus? bus = baseDeDonnees.Bus.Find(identifiantDuBus);
        if (bus is null)
            return "Bus introuvable.";
        if (!StatutsDuBus.EstUnStatutConnu(demande.Statut))
            return "Statut inconnu.";
        if (!EtatsMecaniques.EstUnEtatConnu(demande.EtatMecanique))
            return "État mécanique inconnu.";
        if (demande.Kilometrage < bus.Kilometrage)
            return $"Le kilométrage ne peut pas baisser (actuellement {bus.Kilometrage:N0} km).";

        bool leStatutChange = demande.Statut != bus.Statut;
        if (leStatutChange && StatutsDuBus.StatutsQuiEmpechentLAffectation.Contains(demande.Statut) && string.IsNullOrWhiteSpace(demande.Motif))
            return $"Indiquez le motif : pourquoi le bus passe-t-il « {demande.Statut} » ?";

        bool remiseEnService = leStatutChange
            && StatutsDuBus.StatutsQuiEmpechentLAffectation.Contains(bus.Statut)
            && !StatutsDuBus.StatutsQuiEmpechentLAffectation.Contains(demande.Statut);
        if (remiseEnService && employe.Role != NomsDesRoles.Administrateur)
            return "La remise en service d'un bus doit être validée par l'administrateur.";

        string ancienStatut = bus.Statut;
        bus.Kilometrage = demande.Kilometrage;
        bus.EtatMecanique = demande.EtatMecanique;
        if (leStatutChange)
        {
            bus.Statut = demande.Statut;
            bus.MotifDuStatut = demande.Motif.Trim();
            bus.DateDuDernierChangementDeStatut = DateTime.Now;
        }
        baseDeDonnees.SaveChanges();

        string detail = leStatutChange
            ? $"{bus.NumeroInterne} : {ancienStatut} → {bus.Statut}. {demande.Motif}".Trim()
            : $"{bus.NumeroInterne} : {bus.Kilometrage:N0} km, état {bus.EtatMecanique}";
        serviceActivityTrace.Enregistrer(employe, "Mise à jour d'un bus", detail);
        return null;
    }

    public List<DepenseDeLaFlotte> ListerLesDepensesDeLaFlotte(DateTime depuis)
        => baseDeDonnees.DepensesDesBus
            .Where(depense => depense.DateDeLaDepense >= depuis)
            .OrderByDescending(depense => depense.DateDeLaDepense)
            .Select(depense => new DepenseDeLaFlotte(depense.Id, depense.DateDeLaDepense, depense.BusId,
                depense.Bus == null ? "" : depense.Bus.NumeroInterne,
                depense.Categorie, depense.Montant, depense.Description, depense.KilometrageAuCompteur, depense.EnregistreeParNom))
            .Take(500)
            .ToList();

    public List<EntretienDeLaFlotte> ListerLesEntretiensDeLaFlotte()
    {
        DateTime depuis = DateTime.Today.AddDays(-60);
        return baseDeDonnees.EntretiensPlanifies
            .Where(entretien => !entretien.EstEffectue || entretien.DatePrevue >= depuis)
            .OrderBy(entretien => entretien.EstEffectue).ThenBy(entretien => entretien.DatePrevue)
            .Select(entretien => new EntretienDeLaFlotte(entretien.Id, entretien.BusId,
                entretien.Bus == null ? "" : entretien.Bus.NumeroInterne,
                entretien.Bus == null ? "" : entretien.Bus.TypeDeBus,
                entretien.Bus == null ? 0 : entretien.Bus.Kilometrage,
                entretien.TypeDEntretien, entretien.DatePrevue, entretien.KilometragePrevu,
                entretien.EstEffectue, entretien.DateEffectuee, entretien.Remarque))
            .ToList();
    }

    public string? AjouterUneDepense(int identifiantDuBus, DemandeDeDepense demande, EmployeConnecte employe)
    {
        Bus? bus = baseDeDonnees.Bus.Find(identifiantDuBus);
        if (bus is null)
            return "Bus introuvable.";
        if (!CategoriesDeDepense.EstUneCategorieConnue(demande.Categorie))
            return "Choisissez une catégorie de dépense.";
        if (demande.Montant <= 0)
            return "Le montant doit être supérieur à 0 FCFA.";
        if (demande.DateDeLaDepense.Date > DateTime.Today)
            return "La date de la dépense ne peut pas être dans le futur.";

        baseDeDonnees.DepensesDesBus.Add(new DepenseDuBus
        {
            BusId = bus.Id,
            Categorie = demande.Categorie,
            Montant = demande.Montant,
            DateDeLaDepense = demande.DateDeLaDepense.Date,
            Description = demande.Description.Trim(),
            KilometrageAuCompteur = demande.KilometrageAuCompteur,
            EnregistreeParId = employe.Identifiant,
            EnregistreeParNom = employe.NomComplet,
            DateDEnregistrement = DateTime.Now
        });
        if (demande.KilometrageAuCompteur is int kilometrage && kilometrage > bus.Kilometrage)
            bus.Kilometrage = kilometrage;
        baseDeDonnees.SaveChanges();

        serviceActivityTrace.Enregistrer(employe, "Dépense sur un bus", $"{bus.NumeroInterne} · {demande.Categorie} · {demande.Montant:N0} FCFA");
        return null;
    }

    public string? AjouterUnDocument(int identifiantDuBus, DemandeDeDocument demande, EmployeConnecte administrateur)
    {
        Bus? bus = baseDeDonnees.Bus.Find(identifiantDuBus);
        if (bus is null)
            return "Bus introuvable.";
        if (!TypesDeDocument.EstUnTypeConnu(demande.TypeDeDocument))
            return "Choisissez le type de document.";
        if (string.IsNullOrWhiteSpace(demande.Numero))
            return "Le numéro du document est obligatoire.";
        if (TypesDeDocument.DocumentsObligatoiresPourRouler.Contains(demande.TypeDeDocument) && demande.DateDExpiration is null)
            return $"La date d'expiration est obligatoire pour : {demande.TypeDeDocument}.";
        if (demande.DateDExpiration is not null && demande.DateDExpiration.Value.Date <= demande.DateDeDelivrance.Date)
            return "La date d'expiration doit être après la date de délivrance.";

        baseDeDonnees.DocumentsDesBus.Add(new DocumentDuBus
        {
            BusId = bus.Id,
            TypeDeDocument = demande.TypeDeDocument,
            Numero = demande.Numero.Trim(),
            DateDeDelivrance = demande.DateDeDelivrance.Date,
            DateDExpiration = demande.DateDExpiration?.Date,
            DateDEnregistrement = DateTime.Now
        });
        baseDeDonnees.SaveChanges();

        serviceActivityTrace.Enregistrer(administrateur, "Document de bus", $"{bus.NumeroInterne} · {demande.TypeDeDocument} n° {demande.Numero}");
        return null;
    }

    public string? PlanifierUnEntretien(int identifiantDuBus, DemandeDEntretien demande, EmployeConnecte employe)
    {
        Bus? bus = baseDeDonnees.Bus.Find(identifiantDuBus);
        if (bus is null)
            return "Bus introuvable.";
        if (!TypesDEntretien.EstUnTypeConnu(demande.TypeDEntretien))
            return "Choisissez le type d'entretien.";
        if (demande.KilometragePrevu is int kilometragePrevu && kilometragePrevu <= 0)
            return "Le kilométrage prévu doit être positif.";

        baseDeDonnees.EntretiensPlanifies.Add(new EntretienPlanifie
        {
            BusId = bus.Id,
            TypeDEntretien = demande.TypeDEntretien,
            DatePrevue = demande.DatePrevue.Date,
            KilometragePrevu = demande.KilometragePrevu,
            Remarque = demande.Remarque.Trim()
        });
        baseDeDonnees.SaveChanges();

        serviceActivityTrace.Enregistrer(employe, "Entretien planifié", $"{bus.NumeroInterne} · {demande.TypeDEntretien} le {demande.DatePrevue:dd/MM/yyyy}");
        return null;
    }

    public string? MarquerLEntretienCommeEffectue(int identifiantDeLEntretien, EmployeConnecte employe)
    {
        EntretienPlanifie? entretien = baseDeDonnees.EntretiensPlanifies
            .Include(entretienCherche => entretienCherche.Bus)
            .FirstOrDefault(entretienCherche => entretienCherche.Id == identifiantDeLEntretien);
        if (entretien is null)
            return "Entretien introuvable.";
        if (entretien.EstEffectue)
            return "Cet entretien est déjà marqué comme effectué.";

        entretien.EstEffectue = true;
        entretien.DateEffectuee = DateTime.Now;
        baseDeDonnees.SaveChanges();

        serviceActivityTrace.Enregistrer(employe, "Entretien effectué", $"{entretien.Bus?.NumeroInterne} · {entretien.TypeDEntretien}");
        return null;
    }

    private static BusAffiche TransformerEnBusAffiche(Bus bus, List<AlerteBusHealth> alertes)
        => new(
            bus.Id,
            bus.Immatriculation,
            bus.NumeroInterne,
            bus.TypeDeBus,
            bus.CapaciteReelle,
            bus.Kilometrage,
            bus.EtatMecanique,
            bus.Statut,
            alertes.Count(alerte => alerte.Niveau == NiveauxDAlerte.Critique),
            alertes.Count(alerte => alerte.Niveau == NiveauxDAlerte.Attention),
            ServiceBusHealth.LeBusPeutEtreAffecte(bus, alertes));
}
