using MboaTrip.Commun.BusHealth;
using MboaTrip.Commun.Flotte;
using MboaTrip.Serveur.BaseDeDonnees;
using MboaTrip.Serveur.Fonctionnalites.Flotte;
using Microsoft.EntityFrameworkCore;

namespace MboaTrip.Serveur.Fonctionnalites.BusHealth;

public class ServiceBusHealth
{
    private readonly BaseDeDonneesMboaTrip baseDeDonnees;

    public ServiceBusHealth(BaseDeDonneesMboaTrip baseDeDonnees) => this.baseDeDonnees = baseDeDonnees;

    public List<AlerteBusHealth> CalculerLesAlertesDeTouteLaFlotte()
    {
        List<Bus> tousLesBus = ChargerLesBusAvecLeurDossier();
        return tousLesBus
            .SelectMany(bus => CalculerLesAlertesDuBus(bus, tousLesBus))
            .OrderBy(alerte => alerte.Niveau == NiveauxDAlerte.Critique ? 0 : 1)
            .ThenBy(alerte => alerte.NumeroInterne)
            .ToList();
    }

    public List<Bus> ChargerLesBusAvecLeurDossier()
        => baseDeDonnees.Bus
            .Include(bus => bus.Documents)
            .Include(bus => bus.Entretiens)
            .Include(bus => bus.Depenses)
            .AsSplitQuery()
            .AsNoTracking()
            .ToList();

    public List<AlerteBusHealth> CalculerLesAlertesDuBus(Bus bus, List<Bus> tousLesBus)
    {
        var alertes = new List<AlerteBusHealth>();
        AjouterLesAlertesDesDocuments(bus, alertes);
        AjouterLesAlertesDEntretien(bus, alertes);
        AjouterLAlerteDImmobilisation(bus, alertes);
        AjouterLesAlertesDeDepenseAnormale(bus, tousLesBus, alertes);
        return alertes;
    }

    public static bool LeBusPeutEtreAffecte(Bus bus, List<AlerteBusHealth> alertesDuBus)
    {
        if (StatutsDuBus.StatutsQuiEmpechentLAffectation.Contains(bus.Statut))
            return false;
        bool unDocumentObligatoirePoseProbleme = alertesDuBus.Any(alerte =>
            alerte.Niveau == NiveauxDAlerte.Critique
            && (alerte.TypeDAlerte == TypesDAlerte.DocumentExpire || alerte.TypeDAlerte == TypesDAlerte.DocumentManquant));
        return !unDocumentObligatoirePoseProbleme;
    }

    private static void AjouterLesAlertesDesDocuments(Bus bus, List<AlerteBusHealth> alertes)
    {
        DateTime aujourdhui = DateTime.Today;

        foreach (string typeObligatoire in TypesDeDocument.DocumentsObligatoiresPourRouler)
        {
            if (!bus.Documents.Any(document => document.TypeDeDocument == typeObligatoire))
                alertes.Add(CreerLAlerte(bus, NiveauxDAlerte.Critique, TypesDAlerte.DocumentManquant,
                    $"Aucune {typeObligatoire.ToLowerInvariant()} enregistrée : le bus ne peut pas partir."));
        }

        IEnumerable<DocumentDuBus> documentsLesPlusRecentsParType = bus.Documents
            .Where(document => document.DateDExpiration is not null)
            .GroupBy(document => document.TypeDeDocument)
            .Select(groupe => groupe.OrderByDescending(document => document.DateDExpiration).First());

        foreach (DocumentDuBus document in documentsLesPlusRecentsParType)
        {
            int joursRestants = (document.DateDExpiration!.Value.Date - aujourdhui).Days;
            if (joursRestants < 0)
                alertes.Add(CreerLAlerte(bus, NiveauxDAlerte.Critique, TypesDAlerte.DocumentExpire,
                    $"{document.TypeDeDocument} expirée depuis {-joursRestants} jour(s) (n° {document.Numero})."));
            else if (joursRestants <= ReglesBusHealth.JoursAvantExpirationPourAlerter)
                alertes.Add(CreerLAlerte(bus, NiveauxDAlerte.Attention, TypesDAlerte.DocumentBientotExpire,
                    $"{document.TypeDeDocument} expire dans {joursRestants} jour(s), le {document.DateDExpiration:dd/MM/yyyy}."));
        }
    }

    private static void AjouterLesAlertesDEntretien(Bus bus, List<AlerteBusHealth> alertes)
    {
        DateTime aujourdhui = DateTime.Today;

        foreach (EntretienPlanifie entretien in bus.Entretiens.Where(entretien => !entretien.EstEffectue))
        {
            bool dateDepassee = entretien.DatePrevue.Date < aujourdhui;
            bool kilometrageDepasse = entretien.KilometragePrevu is not null && bus.Kilometrage >= entretien.KilometragePrevu;
            bool dateProche = entretien.DatePrevue.Date <= aujourdhui.AddDays(ReglesBusHealth.JoursAvantEntretienPourAlerter);
            bool kilometrageProche = entretien.KilometragePrevu is not null
                && bus.Kilometrage >= entretien.KilometragePrevu - ReglesBusHealth.KilometresAvantEntretienPourAlerter;

            if (dateDepassee || kilometrageDepasse)
                alertes.Add(CreerLAlerte(bus, NiveauxDAlerte.Critique, TypesDAlerte.EntretienDu,
                    $"{entretien.TypeDEntretien} en retard (prévu le {entretien.DatePrevue:dd/MM/yyyy}{TexteDuKilometragePrevu(entretien)})."));
            else if (dateProche || kilometrageProche)
                alertes.Add(CreerLAlerte(bus, NiveauxDAlerte.Attention, TypesDAlerte.EntretienDu,
                    $"{entretien.TypeDEntretien} à faire bientôt (prévu le {entretien.DatePrevue:dd/MM/yyyy}{TexteDuKilometragePrevu(entretien)})."));
        }
    }

    private static void AjouterLAlerteDImmobilisation(Bus bus, List<AlerteBusHealth> alertes)
    {
        if (bus.Statut != StatutsDuBus.Immobilise && bus.Statut != StatutsDuBus.EnReparation)
            return;

        int joursDImmobilisation = (DateTime.Today - bus.DateDuDernierChangementDeStatut.Date).Days;
        string niveau = joursDImmobilisation >= ReglesBusHealth.JoursDImmobilisationAvantAlerteCritique
            ? NiveauxDAlerte.Critique
            : NiveauxDAlerte.Attention;
        string motif = string.IsNullOrWhiteSpace(bus.MotifDuStatut) ? "" : $" Motif : {bus.MotifDuStatut}.";
        alertes.Add(CreerLAlerte(bus, niveau, TypesDAlerte.BusImmobilise,
            $"{bus.Statut} depuis {joursDImmobilisation} jour(s).{motif}"));
    }

    private static void AjouterLesAlertesDeDepenseAnormale(Bus bus, List<Bus> tousLesBus, List<AlerteBusHealth> alertes)
    {
        DateTime debutDesDepensesRecentes = DateTime.Today.AddDays(-ReglesBusHealth.JoursDeDepensesRecentesAControler);
        DateTime debutDeLHistorique = DateTime.Today.AddDays(-ReglesBusHealth.JoursDHistoriquePourComparer);

        foreach (DepenseDuBus depense in bus.Depenses.Where(depense => depense.DateDeLaDepense >= debutDesDepensesRecentes))
        {
            List<decimal> montantsComparables = tousLesBus
                .Where(autreBus => autreBus.TypeDeBus == bus.TypeDeBus)
                .SelectMany(autreBus => autreBus.Depenses)
                .Where(autreDepense => autreDepense.Id != depense.Id
                    && autreDepense.Categorie == depense.Categorie
                    && autreDepense.DateDeLaDepense >= debutDeLHistorique)
                .Select(autreDepense => autreDepense.Montant)
                .ToList();

            if (montantsComparables.Count < ReglesBusHealth.NombreMinimumDeDepensesPourComparer)
                continue;

            decimal moyenne = montantsComparables.Average();
            if (depense.Montant > moyenne * ReglesBusHealth.MultiplicateurDeDepenseAnormale)
                alertes.Add(CreerLAlerte(bus, NiveauxDAlerte.Attention, TypesDAlerte.DepenseAnormale,
                    $"{depense.Categorie} de {depense.Montant:N0} FCFA le {depense.DateDeLaDepense:dd/MM/yyyy} : bien plus que la moyenne habituelle ({moyenne:N0} FCFA)."));
        }
    }

    private static string TexteDuKilometragePrevu(EntretienPlanifie entretien)
        => entretien.KilometragePrevu is null ? "" : $" ou à {entretien.KilometragePrevu:N0} km";

    private static AlerteBusHealth CreerLAlerte(Bus bus, string niveau, string typeDAlerte, string message)
        => new(bus.Id, bus.NumeroInterne, bus.Immatriculation, niveau, typeDAlerte, message);
}
