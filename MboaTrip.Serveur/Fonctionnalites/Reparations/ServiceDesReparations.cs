using MboaTrip.Commun.Alertes;
using MboaTrip.Commun.BusHealth;
using MboaTrip.Commun.Flotte;
using MboaTrip.Commun.Reparations;
using MboaTrip.Commun.Roles;
using MboaTrip.Commun.Terrain;
using MboaTrip.Serveur.BaseDeDonnees;
using MboaTrip.Serveur.Fonctionnalites.ActivityTrace;
using MboaTrip.Serveur.Fonctionnalites.Alertes;
using MboaTrip.Serveur.Fonctionnalites.Flotte;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using MboaTrip.Serveur.Fonctionnalites.Terrain;
using Microsoft.EntityFrameworkCore;

namespace MboaTrip.Serveur.Fonctionnalites.Reparations;

public class ServiceDesReparations
{
    private readonly BaseDeDonneesMboaTrip baseDeDonnees;
    private readonly ServiceDesAlertes serviceDesAlertes;
    private readonly ServiceActivityTrace serviceActivityTrace;

    public ServiceDesReparations(BaseDeDonneesMboaTrip baseDeDonnees, ServiceDesAlertes serviceDesAlertes, ServiceActivityTrace serviceActivityTrace)
    {
        this.baseDeDonnees = baseDeDonnees;
        this.serviceDesAlertes = serviceDesAlertes;
        this.serviceActivityTrace = serviceActivityTrace;
    }

    public List<InterventionAffichee> ListerLesInterventions()
    {
        DateTime depuis = DateTime.Today.AddDays(-60);
        return RequeteDesInterventionsCompletes()
            .Where(intervention => intervention.Statut != StatutsDIntervention.Validee || intervention.DateDOuverture >= depuis)
            .OrderByDescending(intervention => intervention.DateDOuverture)
            .ToList()
            .Select(TransformerEnInterventionAffichee)
            .ToList();
    }

    public InterventionAffichee? LireUneIntervention(int identifiantDeLIntervention)
    {
        InterventionDeReparation? intervention = RequeteDesInterventionsCompletes().FirstOrDefault(i => i.Id == identifiantDeLIntervention);
        return intervention is null ? null : TransformerEnInterventionAffichee(intervention);
    }

    public (string? Erreur, int NumeroDeLIntervention) OuvrirUneIntervention(DemandeDOuvertureDIntervention demande, EmployeConnecte employe)
    {
        Bus? bus = baseDeDonnees.Bus.Find(demande.BusId);
        if (bus is null)
            return ("Bus introuvable.", 0);
        if (demande.Diagnostic.Trim().Length < 5)
            return ("Écrivez un premier diagnostic.", 0);
        int busId = bus.Id;
        bool interventionDejaOuverte = baseDeDonnees.InterventionsDeReparation
            .Any(intervention => intervention.BusId == busId && intervention.Statut != StatutsDIntervention.Validee);
        if (interventionDejaOuverte)
            return ($"Le bus {bus.NumeroInterne} a déjà une intervention en cours. Complétez-la.", 0);

        SignalementTerrain? signalement = demande.SignalementId is int signalementId ? baseDeDonnees.SignalementsTerrain.Find(signalementId) : null;
        if (demande.SignalementId is not null && signalement is null)
            return ("Signalement introuvable.", 0);

        var intervention = new InterventionDeReparation
        {
            BusId = bus.Id,
            SignalementId = signalement?.Id,
            Statut = StatutsDIntervention.Diagnostic,
            Diagnostic = demande.Diagnostic.Trim(),
            ReparateurId = employe.Identifiant,
            NomDuReparateur = employe.NomComplet,
            DateDOuverture = DateTime.Now
        };
        baseDeDonnees.InterventionsDeReparation.Add(intervention);

        if (!StatutsDuBus.StatutsQuiEmpechentLAffectation.Contains(bus.Statut))
        {
            bus.Statut = StatutsDuBus.EnReparation;
            bus.DateDuDernierChangementDeStatut = DateTime.Now;
        }
        bus.MotifDuStatut = $"Intervention mécanique : {intervention.Diagnostic}";
        baseDeDonnees.SaveChanges();

        if (signalement is not null)
        {
            signalement.Statut = StatutsDuSignalement.PrisEnCharge;
            signalement.PrisEnChargeParNom = employe.NomComplet;
            signalement.InterventionId = intervention.Id;
            baseDeDonnees.SaveChanges();
        }

        serviceActivityTrace.Enregistrer(employe, "Intervention ouverte", $"Bus {bus.NumeroInterne} · {intervention.Diagnostic}");
        return (null, intervention.Id);
    }

    public string? MettreAJourUneIntervention(int identifiantDeLIntervention, DemandeDeMiseAJourDIntervention demande, EmployeConnecte employe)
    {
        InterventionDeReparation? intervention = baseDeDonnees.InterventionsDeReparation.Include(i => i.Bus).FirstOrDefault(i => i.Id == identifiantDeLIntervention);
        if (intervention is null)
            return "Intervention introuvable.";
        if (intervention.Statut == StatutsDIntervention.Validee)
            return "Cette intervention est déjà validée.";
        if (!StatutsDIntervention.LeReparateurPeutChoisir(demande.Statut))
            return "Statut inconnu.";
        if (demande.MainDOeuvre < 0)
            return "La main-d'œuvre ne peut pas être négative.";
        if (demande.KilometrageAuCompteur is int kilometrage && kilometrage < intervention.Bus!.Kilometrage)
            return $"Le kilométrage ne peut pas baisser (actuellement {intervention.Bus.Kilometrage:N0} km).";
        if (demande.Statut == StatutsDIntervention.AValider && demande.TravauxEffectues.Trim().Length < 5)
            return "Décrivez les travaux effectués avant de demander la validation.";

        bool passeAValider = demande.Statut == StatutsDIntervention.AValider && intervention.Statut != StatutsDIntervention.AValider;
        intervention.Statut = demande.Statut;
        intervention.Diagnostic = demande.Diagnostic.Trim();
        intervention.TravauxEffectues = demande.TravauxEffectues.Trim();
        intervention.MainDOeuvre = demande.MainDOeuvre;
        intervention.KilometrageAuCompteur = demande.KilometrageAuCompteur;
        intervention.DateDeFin = demande.Statut == StatutsDIntervention.AValider ? DateTime.Now : null;
        baseDeDonnees.SaveChanges();

        serviceActivityTrace.Enregistrer(employe, "Intervention mise à jour", $"n° {intervention.Id} · bus {intervention.Bus!.NumeroInterne} · {intervention.Statut}");
        if (passeAValider)
            serviceDesAlertes.LeverUneAlerte(NiveauxDAlerte.Attention, CategoriesDAlerte.Flotte,
                $"Réparation du bus {intervention.Bus.NumeroInterne} à valider",
                $"{employe.NomComplet} a terminé l'intervention n° {intervention.Id} : {intervention.TravauxEffectues}. Le bus reste bloqué tant que l'administrateur n'a pas validé.",
                $"intervention-a-valider-{intervention.Id}-{DateTime.Now:yyyyMMddHHmm}");
        return null;
    }

    public string? AjouterUnePiece(int identifiantDeLIntervention, DemandeDePiece demande, EmployeConnecte employe)
    {
        InterventionDeReparation? intervention = baseDeDonnees.InterventionsDeReparation.Find(identifiantDeLIntervention);
        if (intervention is null)
            return "Intervention introuvable.";
        if (intervention.Statut == StatutsDIntervention.Validee)
            return "Cette intervention est déjà validée.";
        if (demande.NomDeLaPiece.Trim().Length < 2)
            return "Écrivez le nom de la pièce.";
        if (demande.Quantite <= 0)
            return "La quantité doit être supérieure à 0.";
        if (demande.PrixUnitaire < 0)
            return "Le prix ne peut pas être négatif.";

        baseDeDonnees.PiecesDesInterventions.Add(new PieceDIntervention
        {
            InterventionDeReparationId = intervention.Id,
            NomDeLaPiece = demande.NomDeLaPiece.Trim(),
            Quantite = demande.Quantite,
            PrixUnitaire = demande.PrixUnitaire,
            Fournisseur = demande.Fournisseur.Trim(),
            AjouteeParNom = employe.NomComplet,
            DateDAjout = DateTime.Now
        });
        baseDeDonnees.SaveChanges();
        serviceActivityTrace.Enregistrer(employe, "Pièce ajoutée", $"Intervention n° {intervention.Id} · {demande.Quantite} × {demande.NomDeLaPiece}");
        return null;
    }

    public string? DeciderSurLIntervention(int identifiantDeLIntervention, DemandeDeDecisionSurLIntervention demande, EmployeConnecte administrateur)
    {
        InterventionDeReparation? intervention = baseDeDonnees.InterventionsDeReparation
            .Include(i => i.Bus)
            .Include(i => i.Pieces)
            .FirstOrDefault(i => i.Id == identifiantDeLIntervention);
        if (intervention is null)
            return "Intervention introuvable.";
        if (intervention.Statut != StatutsDIntervention.AValider)
            return "Le réparateur n'a pas encore terminé cette intervention.";
        if (!demande.EstAcceptee && demande.Commentaire.Trim().Length < 5)
            return "Expliquez au réparateur pourquoi la réparation est refusée.";
        if (demande.EstAcceptee && !EtatsMecaniques.EstUnEtatConnu(demande.EtatMecaniqueApresReparation))
            return "Choisissez l'état mécanique du bus après la réparation.";

        Bus bus = intervention.Bus!;
        intervention.CommentaireDeValidation = demande.Commentaire.Trim();
        if (!demande.EstAcceptee)
        {
            intervention.Statut = StatutsDIntervention.EnCours;
            intervention.DateDeFin = null;
            baseDeDonnees.SaveChanges();
            serviceActivityTrace.Enregistrer(administrateur, "Réparation refusée", $"n° {intervention.Id} · bus {bus.NumeroInterne} · {intervention.CommentaireDeValidation}");
            return null;
        }

        intervention.Statut = StatutsDIntervention.Validee;
        intervention.ValideeParNom = administrateur.NomComplet;
        intervention.DateDeValidation = DateTime.Now;

        bus.Statut = StatutsDuBus.Disponible;
        bus.EtatMecanique = demande.EtatMecaniqueApresReparation;
        bus.MotifDuStatut = "";
        bus.DateDuDernierChangementDeStatut = DateTime.Now;
        if (intervention.KilometrageAuCompteur is int kilometrage && kilometrage > bus.Kilometrage)
            bus.Kilometrage = kilometrage;

        decimal coutDesPieces = intervention.Pieces.Sum(piece => piece.Quantite * piece.PrixUnitaire);
        AjouterUneDepenseAuBusSiPositive(bus, CategoriesDeDepense.Pieces, coutDesPieces, intervention, administrateur);
        AjouterUneDepenseAuBusSiPositive(bus, CategoriesDeDepense.Reparation, intervention.MainDOeuvre, intervention, administrateur);

        if (intervention.SignalementId is int signalementId && baseDeDonnees.SignalementsTerrain.Find(signalementId) is SignalementTerrain signalement)
            ServiceDuTerrain.MarquerCommeResolu(signalement, $"Réparé (intervention n° {intervention.Id}) : {intervention.TravauxEffectues}", intervention.NomDuReparateur);

        baseDeDonnees.SaveChanges();
        serviceActivityTrace.Enregistrer(administrateur, "Réparation validée",
            $"n° {intervention.Id} · bus {bus.NumeroInterne} remis en service · coût {coutDesPieces + intervention.MainDOeuvre:N0} FCFA");
        return null;
    }

    private void AjouterUneDepenseAuBusSiPositive(Bus bus, string categorie, decimal montant, InterventionDeReparation intervention, EmployeConnecte administrateur)
    {
        if (montant <= 0)
            return;
        baseDeDonnees.DepensesDesBus.Add(new DepenseDuBus
        {
            BusId = bus.Id,
            Categorie = categorie,
            Montant = montant,
            DateDeLaDepense = DateTime.Today,
            Description = $"Intervention n° {intervention.Id} ({intervention.NomDuReparateur}) : {intervention.TravauxEffectues}",
            KilometrageAuCompteur = intervention.KilometrageAuCompteur,
            EnregistreeParId = administrateur.Identifiant,
            EnregistreeParNom = administrateur.NomComplet,
            DateDEnregistrement = DateTime.Now
        });
    }

    private IQueryable<InterventionDeReparation> RequeteDesInterventionsCompletes()
        => baseDeDonnees.InterventionsDeReparation.Include(intervention => intervention.Bus).Include(intervention => intervention.Pieces);

    private static InterventionAffichee TransformerEnInterventionAffichee(InterventionDeReparation intervention)
        => new(intervention.Id, intervention.BusId, intervention.Bus?.NumeroInterne ?? "", intervention.Bus?.Immatriculation ?? "",
            intervention.Statut, intervention.Diagnostic, intervention.TravauxEffectues, intervention.NomDuReparateur,
            intervention.DateDOuverture, intervention.DateDeFin, intervention.MainDOeuvre, intervention.KilometrageAuCompteur,
            intervention.SignalementId, intervention.ValideeParNom, intervention.CommentaireDeValidation,
            intervention.Pieces.OrderBy(piece => piece.DateDAjout)
                .Select(piece => new PieceAffichee(piece.Id, piece.NomDeLaPiece, piece.Quantite, piece.PrixUnitaire, piece.Fournisseur))
                .ToList());
}
