using MboaTrip.Serveur.Fonctionnalites.Fidelite;
using MboaTrip.Serveur.Fonctionnalites.ActivityTrace;
using MboaTrip.Serveur.Fonctionnalites.Alertes;
using MboaTrip.Serveur.Fonctionnalites.Billets;
using MboaTrip.Serveur.Fonctionnalites.Caisses;
using MboaTrip.Serveur.Fonctionnalites.Clients;
using MboaTrip.Serveur.Fonctionnalites.Comptes;
using MboaTrip.Serveur.Fonctionnalites.Connexion;
using MboaTrip.Serveur.Fonctionnalites.Crud;
using MboaTrip.Serveur.Fonctionnalites.Departs;
using MboaTrip.Serveur.Fonctionnalites.Flotte;
using MboaTrip.Serveur.Fonctionnalites.Gps;
using MboaTrip.Serveur.Fonctionnalites.Personnel;
using MboaTrip.Serveur.Fonctionnalites.Planning;
using MboaTrip.Serveur.Fonctionnalites.Rapports;
using MboaTrip.Serveur.Fonctionnalites.Reception;
using MboaTrip.Serveur.Fonctionnalites.Reparations;
using MboaTrip.Serveur.Fonctionnalites.Sauvegardes;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using MboaTrip.Serveur.Fonctionnalites.Terrain;
using Microsoft.EntityFrameworkCore;

namespace MboaTrip.Serveur.BaseDeDonnees;

public class BaseDeDonneesMboaTrip : DbContext
{
    public BaseDeDonneesMboaTrip(DbContextOptions<BaseDeDonneesMboaTrip> options) : base(options) { }

    public DbSet<Employe> Employes => Set<Employe>();
    public DbSet<TentativeDeConnexion> TentativesDeConnexion => Set<TentativeDeConnexion>();
    public DbSet<OperationTracee> OperationsTracees => Set<OperationTracee>();

    public DbSet<Bus> Bus => Set<Bus>();
    public DbSet<DepenseDuBus> DepensesDesBus => Set<DepenseDuBus>();
    public DbSet<DocumentDuBus> DocumentsDesBus => Set<DocumentDuBus>();
    public DbSet<EntretienPlanifie> EntretiensPlanifies => Set<EntretienPlanifie>();

    public DbSet<FicheDuPersonnel> FichesDuPersonnel => Set<FicheDuPersonnel>();
    public DbSet<IncidentDuPersonnel> IncidentsDuPersonnel => Set<IncidentDuPersonnel>();
    public DbSet<Mission> Missions => Set<Mission>();

    public DbSet<Trajet> Trajets => Set<Trajet>();
    public DbSet<Depart> Departs => Set<Depart>();
    public DbSet<ChangementDEtatDuDepart> ChangementsDEtatDesDeparts => Set<ChangementDEtatDuDepart>();

    public DbSet<Client> Clients => Set<Client>();

    public DbSet<Billet> Billets => Set<Billet>();
    public DbSet<PaiementDuBillet> PaiementsDesBillets => Set<PaiementDuBillet>();
    public DbSet<EvenementDuBilletEnregistre> EvenementsDesBillets => Set<EvenementDuBilletEnregistre>();
    public DbSet<Bagage> Bagages => Set<Bagage>();
    public DbSet<BlocageDeSiege> BlocagesDeSieges => Set<BlocageDeSiege>();

    public DbSet<DemandeDeLaReception> DemandesDeLaReception => Set<DemandeDeLaReception>();

    public DbSet<SessionDeCaisse> SessionsDeCaisse => Set<SessionDeCaisse>();
    public DbSet<DepenseDeCaisse> DepensesDeCaisse => Set<DepenseDeCaisse>();
    public DbSet<AlerteDeLAgence> AlertesDeLAgence => Set<AlerteDeLAgence>();

    public DbSet<SignalementTerrain> SignalementsTerrain => Set<SignalementTerrain>();
    public DbSet<ControleAvantDepart> ControlesAvantDepart => Set<ControleAvantDepart>();
    public DbSet<InterventionDeReparation> InterventionsDeReparation => Set<InterventionDeReparation>();
    public DbSet<PieceDIntervention> PiecesDesInterventions => Set<PieceDIntervention>();

    public DbSet<RapportGenere> RapportsGeneres => Set<RapportGenere>();

    public DbSet<PositionDuBus> PositionsDesBus => Set<PositionDuBus>();
    public DbSet<ZoneDeVitesse> ZonesDeVitesse => Set<ZoneDeVitesse>();
    public DbSet<TraceDUnTrajet> TracesDesTrajets => Set<TraceDUnTrajet>();

    public DbSet<DoubleAuthentification> DoublesAuthentifications => Set<DoubleAuthentification>();
    public DbSet<SauvegardeEffectuee> SauvegardesEffectuees => Set<SauvegardeEffectuee>();
    public DbSet<CarteDeFidelite> CartesDeFidelite => Set<CarteDeFidelite>();
    public DbSet<ReductionDeFidelite> ReductionsDeFidelite => Set<ReductionDeFidelite>();

    public override int SaveChanges()
    {
        DateTime maintenant = DateTime.Now;
        foreach (var entree in ChangeTracker.Entries<BaseEntity>())
        {
            if (entree.State == EntityState.Added)
                entree.Entity.CreatedAt = maintenant;
            else if (entree.State == EntityState.Modified)
                entree.Entity.UpdatedAt = maintenant;
        }
        return base.SaveChanges();
    }

    public DbSet<ReservationBillet> ReservationsDeBillets => Set<ReservationBillet>();
public DbSet<PaiementDeBillet> PaiementsDeBillets => Set<PaiementDeBillet>();
public DbSet<BilletEmis> BilletsEmis => Set<BilletEmis>();
public DbSet<TraceDeFidelite> TracesDeFidelite => Set<TraceDeFidelite>();
public DbSet<HistoriqueDesReservationsClient> HistoriquesDesReservationsClients => Set<HistoriqueDesReservationsClient>();
protected override void OnModelCreating(ModelBuilder constructeurDuModele)
    {
constructeurDuModele.Entity<TraceDeFidelite>(trace =>
{
trace.Property(t => t.TypeOperation).HasMaxLength(40);
trace.Property(t => t.Description).HasMaxLength(300);
trace.HasIndex(t => t.ClientId);
trace.HasIndex(t => t.CarteDeFideliteId);
});

constructeurDuModele.Entity<HistoriqueDesReservationsClient>(historique =>
{
historique.Property(h => h.MontantPaye).HasColumnType("decimal(12,2)");
historique.Property(h => h.Statut).HasMaxLength(40);
historique.HasIndex(h => h.ClientId);
historique.HasIndex(h => h.ReservationBilletId);
});

constructeurDuModele.Entity<ReservationBillet>(reservation =>
{
reservation.Property(r => r.Reference).HasMaxLength(100);
reservation.Property(r => r.MontantTotal).HasColumnType("decimal(12,2)");
reservation.Property(r => r.Statut).HasMaxLength(40);
reservation.HasIndex(r => r.Reference).IsUnique();
reservation.HasIndex(r => r.ClientId);
reservation.HasIndex(r => r.DepartId);
});

constructeurDuModele.Entity<PaiementDeBillet>(paiement =>
{
paiement.Property(p => p.Montant).HasColumnType("decimal(12,2)");
paiement.Property(p => p.ModeDePaiement).HasMaxLength(40);
paiement.Property(p => p.Statut).HasMaxLength(40);
paiement.Property(p => p.ReferenceTransaction).HasMaxLength(100);
paiement.HasIndex(p => p.ReservationBilletId);
});

constructeurDuModele.Entity<BilletEmis>(billet =>
{
billet.Property(b => b.NumeroDeBillet).HasMaxLength(100);
billet.Property(b => b.Statut).HasMaxLength(40);
billet.HasIndex(b => b.NumeroDeBillet).IsUnique();
billet.HasIndex(b => b.ReservationBilletId);
});

        constructeurDuModele.Entity<CarteDeFidelite>(carte =>
        {
            carte.Property(c => c.Numero).HasMaxLength(30);
            carte.Property(c => c.DelivreeParNom).HasMaxLength(120);
            carte.HasIndex(c => c.ClientId);
            carte.HasIndex(c => c.Numero).IsUnique();
        });
        constructeurDuModele.Entity<ReductionDeFidelite>(reduction =>
        {
            reduction.Property(r => r.NumeroDeLaCarte).HasMaxLength(30);
            reduction.Property(r => r.PrixAvantReduction).HasColumnType("decimal(12,2)");
            reduction.Property(r => r.MontantDeLaReduction).HasColumnType("decimal(12,2)");
            reduction.HasIndex(r => r.BilletId).IsUnique();
        });

        constructeurDuModele.Entity<Employe>(employe =>
        {
            employe.HasIndex(e => e.Identifiant).IsUnique();
            employe.Property(e => e.Identifiant).HasMaxLength(30);
            employe.Property(e => e.Nom).HasMaxLength(80);
            employe.Property(e => e.Prenom).HasMaxLength(80);
            employe.Property(e => e.Role).HasMaxLength(30);
            employe.Property(e => e.Statut).HasMaxLength(40);
            employe.Property(e => e.EmpreinteDuMotDePasse).HasMaxLength(200);
        });

        constructeurDuModele.Entity<TentativeDeConnexion>(tentative =>
        {
            tentative.Property(t => t.IdentifiantSaisi).HasMaxLength(30);
            tentative.Property(t => t.NomDuPoste).HasMaxLength(60);
            tentative.Property(t => t.AdresseIp).HasMaxLength(60);
            tentative.HasIndex(t => t.DateEtHeure);
        });

        constructeurDuModele.Entity<OperationTracee>(operation =>
        {
            operation.Property(o => o.NomDeLEmploye).HasMaxLength(170);
            operation.Property(o => o.Role).HasMaxLength(30);
            operation.Property(o => o.NomDuPoste).HasMaxLength(60);
            operation.Property(o => o.Action).HasMaxLength(80);
            operation.Property(o => o.Detail).HasMaxLength(500);
            operation.HasIndex(o => o.DateEtHeure);
        });

        constructeurDuModele.Entity<Bus>(bus =>
        {
            bus.ToTable("Bus");
            bus.HasIndex(b => b.Immatriculation).IsUnique();
            bus.HasIndex(b => b.NumeroInterne).IsUnique();
            bus.Property(b => b.Immatriculation).HasMaxLength(20);
            bus.Property(b => b.NumeroInterne).HasMaxLength(20);
            bus.Property(b => b.TypeDeBus).HasMaxLength(30);
            bus.Property(b => b.Marque).HasMaxLength(60);
            bus.Property(b => b.Modele).HasMaxLength(60);
            bus.Property(b => b.EtatMecanique).HasMaxLength(30);
            bus.Property(b => b.Statut).HasMaxLength(30);
            bus.Property(b => b.MotifDuStatut).HasMaxLength(300);
            bus.HasMany(b => b.Depenses).WithOne(d => d.Bus).HasForeignKey(d => d.BusId).OnDelete(DeleteBehavior.Restrict);
            bus.HasMany(b => b.Documents).WithOne(d => d.Bus).HasForeignKey(d => d.BusId).OnDelete(DeleteBehavior.Restrict);
            bus.HasMany(b => b.Entretiens).WithOne(e => e.Bus).HasForeignKey(e => e.BusId).OnDelete(DeleteBehavior.Restrict);
        });

        constructeurDuModele.Entity<DepenseDuBus>(depense =>
        {
            depense.ToTable("DepensesDesBus");
            depense.Property(d => d.Categorie).HasMaxLength(40);
            depense.Property(d => d.Montant).HasPrecision(14, 2);
            depense.Property(d => d.Description).HasMaxLength(300);
            depense.Property(d => d.EnregistreeParNom).HasMaxLength(170);
            depense.HasIndex(d => d.DateDeLaDepense);
        });

        constructeurDuModele.Entity<DocumentDuBus>(document =>
        {
            document.ToTable("DocumentsDesBus");
            document.Property(d => d.TypeDeDocument).HasMaxLength(40);
            document.Property(d => d.Numero).HasMaxLength(60);
        });

        constructeurDuModele.Entity<EntretienPlanifie>(entretien =>
        {
            entretien.ToTable("EntretiensPlanifies");
            entretien.Property(e => e.TypeDEntretien).HasMaxLength(40);
            entretien.Property(e => e.Remarque).HasMaxLength(300);
        });

        constructeurDuModele.Entity<FicheDuPersonnel>(fiche =>
        {
            fiche.ToTable("FichesDuPersonnel");
            fiche.HasIndex(f => f.EmployeId).IsUnique();
            fiche.Property(f => f.CategorieDuPermis).HasMaxLength(5);
        });

        constructeurDuModele.Entity<IncidentDuPersonnel>(incident =>
        {
            incident.ToTable("IncidentsDuPersonnel");
            incident.HasIndex(i => i.EmployeId);
            incident.Property(i => i.TypeDIncident).HasMaxLength(40);
            incident.Property(i => i.Gravite).HasMaxLength(20);
            incident.Property(i => i.Description).HasMaxLength(500);
            incident.Property(i => i.EnregistreParNom).HasMaxLength(170);
        });

        constructeurDuModele.Entity<Mission>(mission =>
        {
            mission.ToTable("Missions");
            mission.Property(m => m.VilleDeDepart).HasMaxLength(60);
            mission.Property(m => m.VilleDArrivee).HasMaxLength(60);
            mission.Property(m => m.Statut).HasMaxLength(30);
            mission.Property(m => m.Commentaire).HasMaxLength(500);
            mission.Property(m => m.MotifDAnnulation).HasMaxLength(300);
            mission.HasIndex(m => m.Debut);
            mission.HasOne(m => m.Bus).WithMany().HasForeignKey(m => m.BusId).OnDelete(DeleteBehavior.Restrict);
            mission.HasOne(m => m.Chauffeur).WithMany().HasForeignKey(m => m.ChauffeurId).OnDelete(DeleteBehavior.Restrict);
            mission.HasOne(m => m.Hotesse).WithMany().HasForeignKey(m => m.HotesseId).OnDelete(DeleteBehavior.Restrict);
        });

        constructeurDuModele.Entity<Trajet>(trajet =>
        {
            trajet.ToTable("Trajets");
            trajet.Property(t => t.VilleDeDepart).HasMaxLength(60);
            trajet.Property(t => t.VilleDArrivee).HasMaxLength(60);
            trajet.Property(t => t.TarifNormal).HasPrecision(12, 2);
            trajet.Property(t => t.TarifVip).HasPrecision(12, 2);
            trajet.Property(t => t.EscalesSepareesParDesPointsVirgules).HasMaxLength(300);
        });

        constructeurDuModele.Entity<Depart>(depart =>
        {
            depart.ToTable("Departs");
            depart.HasIndex(d => d.NumeroDuDepart).IsUnique();
            depart.HasIndex(d => d.MissionId).IsUnique();
            depart.Property(d => d.NumeroDuDepart).HasMaxLength(30);
            depart.Property(d => d.Etat).HasMaxLength(30);
            depart.Property(d => d.MotifDAnnulation).HasMaxLength(300);
            depart.Property(d => d.TarifNormal).HasPrecision(12, 2);
            depart.Property(d => d.TarifVip).HasPrecision(12, 2);
            depart.HasOne(d => d.Trajet).WithMany().HasForeignKey(d => d.TrajetId).OnDelete(DeleteBehavior.Restrict);
            depart.HasOne(d => d.Mission).WithMany().HasForeignKey(d => d.MissionId).OnDelete(DeleteBehavior.Restrict);
        });

        constructeurDuModele.Entity<ChangementDEtatDuDepart>(changement =>
        {
            changement.ToTable("ChangementsDEtatDesDeparts");
            changement.HasIndex(c => c.DepartId);
            changement.Property(c => c.AncienEtat).HasMaxLength(30);
            changement.Property(c => c.NouvelEtat).HasMaxLength(30);
            changement.Property(c => c.ParNom).HasMaxLength(170);
            changement.Property(c => c.Commentaire).HasMaxLength(300);
        });

        constructeurDuModele.Entity<Client>(client =>
        {
            client.ToTable("Clients");
            client.HasIndex(c => c.Telephone);
            client.HasIndex(c => c.NumeroCni);
            client.HasIndex(c => c.Nom);
            client.Property(c => c.Nom).HasMaxLength(80);
            client.Property(c => c.Prenom).HasMaxLength(80);
            client.Property(c => c.Telephone).HasMaxLength(20);
            client.Property(c => c.NumeroCni).HasMaxLength(30);
            client.Property(c => c.BesoinsParticuliers).HasMaxLength(500);
            client.Property(c => c.FichierDeLaCni).HasMaxLength(80);
            client.Property(c => c.FichierDeLaPhotoVip).HasMaxLength(80);
            client.Property(c => c.CreeParNom).HasMaxLength(170);
        });

        constructeurDuModele.Entity<Billet>(billet =>
        {
            billet.ToTable("Billets");
            billet.HasIndex(b => b.Numero).IsUnique();
            billet.HasIndex(b => b.CodeDeVerification).IsUnique();
            billet.HasIndex(b => new { b.DepartId, b.NumeroDeSiege });
            billet.Property(b => b.Numero).HasMaxLength(30);
            billet.Property(b => b.CodeDeVerification).HasMaxLength(20);
            billet.Property(b => b.Classe).HasMaxLength(20);
            billet.Property(b => b.StatutDePaiement).HasMaxLength(30);
            billet.Property(b => b.ModeDePaiement).HasMaxLength(30);
            billet.Property(b => b.Statut).HasMaxLength(20);
            billet.Property(b => b.RepasVip).HasMaxLength(120);
            billet.Property(b => b.VenduParNom).HasMaxLength(170);
            billet.Property(b => b.NomDuPoste).HasMaxLength(60);
            billet.Property(b => b.MotifDAnnulation).HasMaxLength(300);
            billet.Property(b => b.Prix).HasPrecision(12, 2);
            billet.Property(b => b.FraisDesBagages).HasPrecision(12, 2);
            billet.Property(b => b.MontantPaye).HasPrecision(12, 2);
            billet.Property(b => b.MontantRembourse).HasPrecision(12, 2);
            billet.HasOne(b => b.Client).WithMany().HasForeignKey(b => b.ClientId).OnDelete(DeleteBehavior.Restrict);
            billet.HasOne(b => b.Depart).WithMany().HasForeignKey(b => b.DepartId).OnDelete(DeleteBehavior.Restrict);
            billet.HasMany(b => b.Bagages).WithOne(bagage => bagage.Billet).HasForeignKey(bagage => bagage.BilletId).OnDelete(DeleteBehavior.Restrict);
        });

        constructeurDuModele.Entity<PaiementDuBillet>(paiement =>
        {
            paiement.ToTable("PaiementsDesBillets");
            paiement.HasIndex(p => p.BilletId);
            paiement.HasIndex(p => p.DateEtHeure);
            paiement.Property(p => p.Montant).HasPrecision(12, 2);
            paiement.Property(p => p.ModeDePaiement).HasMaxLength(30);
            paiement.Property(p => p.Reference).HasMaxLength(80);
            paiement.Property(p => p.ParNom).HasMaxLength(170);
            paiement.Property(p => p.NomDuPoste).HasMaxLength(60);
        });

        constructeurDuModele.Entity<EvenementDuBilletEnregistre>(evenement =>
        {
            evenement.ToTable("EvenementsDesBillets");
            evenement.HasIndex(e => e.BilletId);
            evenement.Property(e => e.Action).HasMaxLength(60);
            evenement.Property(e => e.Detail).HasMaxLength(300);
            evenement.Property(e => e.ParNom).HasMaxLength(170);
            evenement.Property(e => e.NomDuPoste).HasMaxLength(60);
        });

        constructeurDuModele.Entity<Bagage>(bagage =>
        {
            bagage.ToTable("Bagages");
            bagage.Property(b => b.NumeroDEtiquette).HasMaxLength(40);
            bagage.Property(b => b.Description).HasMaxLength(120);
            bagage.Property(b => b.Remarque).HasMaxLength(200);
            bagage.Property(b => b.EnregistreParNom).HasMaxLength(170);
            bagage.Property(b => b.PoidsEnKilos).HasPrecision(8, 2);
            bagage.Property(b => b.Frais).HasPrecision(12, 2);
        });

        constructeurDuModele.Entity<BlocageDeSiege>(blocage =>
        {
            blocage.ToTable("BlocagesDeSieges");
            blocage.HasIndex(b => new { b.DepartId, b.NumeroDeSiege }).IsUnique();
            blocage.Property(b => b.NomDuPoste).HasMaxLength(60);
        });

        constructeurDuModele.Entity<DemandeDeLaReception>(demande =>
        {
            demande.ToTable("DemandesDeLaReception");
            demande.HasIndex(d => d.Statut);
            demande.Property(d => d.TypeDeDemande).HasMaxLength(40);
            demande.Property(d => d.NomDuClient).HasMaxLength(120);
            demande.Property(d => d.TelephoneDuClient).HasMaxLength(20);
            demande.Property(d => d.NumeroDuBillet).HasMaxLength(30);
            demande.Property(d => d.Sujet).HasMaxLength(150);
            demande.Property(d => d.Description).HasMaxLength(1000);
            demande.Property(d => d.Priorite).HasMaxLength(20);
            demande.Property(d => d.Statut).HasMaxLength(20);
            demande.Property(d => d.Reponse).HasMaxLength(1000);
            demande.Property(d => d.EnregistreeParNom).HasMaxLength(170);
            demande.Property(d => d.TraiteeParNom).HasMaxLength(170);
        });

        constructeurDuModele.Entity<SessionDeCaisse>(session =>
        {
            session.ToTable("SessionsDeCaisse");
            session.HasIndex(s => s.Statut);
            session.HasIndex(s => s.Ouverture);
            session.Property(s => s.NomDeLaCaisse).HasMaxLength(60);
            session.Property(s => s.NomDeLaCaissiere).HasMaxLength(170);
            session.Property(s => s.NomDuPoste).HasMaxLength(60);
            session.Property(s => s.Statut).HasMaxLength(40);
            session.Property(s => s.CompteDeDestination).HasMaxLength(60);
            session.Property(s => s.RemiseANom).HasMaxLength(170);
            session.Property(s => s.ValideeParNom).HasMaxLength(170);
            session.Property(s => s.DetailDuComptage).HasMaxLength(500);
            session.Property(s => s.Commentaire).HasMaxLength(1000);
            session.Property(s => s.FondDeCaisse).HasPrecision(12, 2);
            session.Property(s => s.VentesEnEspeces).HasPrecision(12, 2);
            session.Property(s => s.VentesParMobileMoney).HasPrecision(12, 2);
            session.Property(s => s.VentesParVirement).HasPrecision(12, 2);
            session.Property(s => s.RemboursementsEnEspeces).HasPrecision(12, 2);
            session.Property(s => s.TotalDesDepenses).HasPrecision(12, 2);
            session.Property(s => s.EspecesTheoriques).HasPrecision(12, 2);
            session.Property(s => s.EspecesComptees).HasPrecision(12, 2);
            session.Property(s => s.Ecart).HasPrecision(12, 2);
            session.Property(s => s.MontantRecuALaRemise).HasPrecision(12, 2);
            session.HasMany(s => s.Depenses).WithOne(d => d.SessionDeCaisse!).HasForeignKey(d => d.SessionDeCaisseId).OnDelete(DeleteBehavior.Restrict);
        });

        constructeurDuModele.Entity<DepenseDeCaisse>(depense =>
        {
            depense.ToTable("DepensesDeCaisse");
            depense.Property(d => d.Categorie).HasMaxLength(40);
            depense.Property(d => d.Montant).HasPrecision(12, 2);
            depense.Property(d => d.Motif).HasMaxLength(300);
            depense.Property(d => d.Beneficiaire).HasMaxLength(120);
            depense.Property(d => d.FichierDuRecu).HasMaxLength(80);
            depense.Property(d => d.EnregistreeParNom).HasMaxLength(170);
        });

        constructeurDuModele.Entity<AlerteDeLAgence>(alerte =>
        {
            alerte.ToTable("AlertesDeLAgence");
            alerte.HasIndex(a => a.EstTraitee);
            alerte.HasIndex(a => a.CleDUnicite);
            alerte.Property(a => a.Niveau).HasMaxLength(20);
            alerte.Property(a => a.Categorie).HasMaxLength(30);
            alerte.Property(a => a.Titre).HasMaxLength(150);
            alerte.Property(a => a.Message).HasMaxLength(1000);
            alerte.Property(a => a.CleDUnicite).HasMaxLength(120);
            alerte.Property(a => a.TraiteeParNom).HasMaxLength(170);
        });

        constructeurDuModele.Entity<SignalementTerrain>(signalement =>
        {
            signalement.ToTable("SignalementsTerrain");
            signalement.HasIndex(s => s.Statut);
            signalement.HasIndex(s => s.DateEtHeure);
            signalement.Property(s => s.TypeDeSignalement).HasMaxLength(60);
            signalement.Property(s => s.NumeroInterneDuBus).HasMaxLength(30);
            signalement.Property(s => s.Trajet).HasMaxLength(100);
            signalement.Property(s => s.Lieu).HasMaxLength(150);
            signalement.Property(s => s.Description).HasMaxLength(1000);
            signalement.Property(s => s.SignaleParNom).HasMaxLength(170);
            signalement.Property(s => s.RoleDuSignaleur).HasMaxLength(30);
            signalement.Property(s => s.Statut).HasMaxLength(30);
            signalement.Property(s => s.PrisEnChargeParNom).HasMaxLength(170);
            signalement.Property(s => s.Resolution).HasMaxLength(500);
        });

        constructeurDuModele.Entity<ControleAvantDepart>(controle =>
        {
            controle.ToTable("ControlesAvantDepart");
            controle.HasIndex(c => c.MissionId);
            controle.Property(c => c.NumeroInterneDuBus).HasMaxLength(30);
            controle.Property(c => c.NomDeLHotesse).HasMaxLength(170);
            controle.Property(c => c.PointsNonConformes).HasMaxLength(1000);
            controle.Property(c => c.CoutDuLavage).HasPrecision(12, 2);
            controle.Property(c => c.Remarque).HasMaxLength(500);
        });

        constructeurDuModele.Entity<InterventionDeReparation>(intervention =>
        {
            intervention.ToTable("InterventionsDeReparation");
            intervention.HasIndex(i => i.Statut);
            intervention.HasOne(i => i.Bus).WithMany().HasForeignKey(i => i.BusId).OnDelete(DeleteBehavior.Restrict);
            intervention.Property(i => i.Statut).HasMaxLength(40);
            intervention.Property(i => i.Diagnostic).HasMaxLength(1000);
            intervention.Property(i => i.TravauxEffectues).HasMaxLength(1000);
            intervention.Property(i => i.MainDOeuvre).HasPrecision(12, 2);
            intervention.Property(i => i.NomDuReparateur).HasMaxLength(170);
            intervention.Property(i => i.ValideeParNom).HasMaxLength(170);
            intervention.Property(i => i.CommentaireDeValidation).HasMaxLength(500);
            intervention.HasMany(i => i.Pieces).WithOne().HasForeignKey(p => p.InterventionDeReparationId).OnDelete(DeleteBehavior.Cascade);
        });

        constructeurDuModele.Entity<PieceDIntervention>(piece =>
        {
            piece.ToTable("PiecesDesInterventions");
            piece.Property(p => p.NomDeLaPiece).HasMaxLength(120);
            piece.Property(p => p.PrixUnitaire).HasPrecision(12, 2);
            piece.Property(p => p.Fournisseur).HasMaxLength(120);
            piece.Property(p => p.AjouteeParNom).HasMaxLength(170);
        });

        constructeurDuModele.Entity<RapportGenere>(rapport =>
        {
            rapport.ToTable("RapportsGeneres");
            rapport.HasIndex(r => new { r.TypeDeRapport, r.Debut });
            rapport.Property(r => r.TypeDeRapport).HasMaxLength(20);
            rapport.Property(r => r.GenerePar).HasMaxLength(170);
            rapport.Property(r => r.NomDuFichier).HasMaxLength(120);
            rapport.Property(r => r.FichierProtege).HasMaxLength(80);
            rapport.Property(r => r.ErreurDEnvoi).HasMaxLength(500);
            rapport.Property(r => r.Resume).HasMaxLength(300);
        });

        constructeurDuModele.Entity<PositionDuBus>(position =>
        {
            position.ToTable("PositionsDesBus");
            position.HasIndex(p => new { p.MissionId, p.DateEtHeure });
            position.HasIndex(p => p.DateEtHeure);
        });

        constructeurDuModele.Entity<ZoneDeVitesse>(zone =>
        {
            zone.ToTable("ZonesDeVitesse");
            zone.Property(z => z.Nom).HasMaxLength(120);
            zone.Property(z => z.TypeDeZone).HasMaxLength(40);
            zone.Property(z => z.Remarque).HasMaxLength(300);
        });

        constructeurDuModele.Entity<DoubleAuthentification>(reglage =>
        {
            reglage.ToTable("DoublesAuthentifications");
            reglage.HasIndex(r => r.EmployeId).IsUnique();
            reglage.Property(r => r.SecretChiffre).HasMaxLength(200);
        });

        constructeurDuModele.Entity<SauvegardeEffectuee>(sauvegarde =>
        {
            sauvegarde.ToTable("SauvegardesEffectuees");
            sauvegarde.HasIndex(s => s.DateEtHeure);
            sauvegarde.Property(s => s.NomDuFichier).HasMaxLength(120);
            sauvegarde.Property(s => s.Declencheur).HasMaxLength(200);
            sauvegarde.Property(s => s.Erreur).HasMaxLength(500);
        });

        constructeurDuModele.Entity<TraceDUnTrajet>(trace =>
        {
            trace.ToTable("TracesDesTrajets");
            trace.HasIndex(t => t.VillesDuTrace);
            trace.Property(t => t.VillesDuTrace).HasMaxLength(300);
            trace.Property(t => t.PointsEnJson).HasColumnType("longtext");
            trace.Property(t => t.Source).HasMaxLength(100);
        });
    }
}



