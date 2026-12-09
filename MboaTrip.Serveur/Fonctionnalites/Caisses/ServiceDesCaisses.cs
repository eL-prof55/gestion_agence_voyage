using MboaTrip.Commun.Alertes;
using MboaTrip.Commun.Billets;
using MboaTrip.Commun.BusHealth;
using MboaTrip.Commun.Caisses;
using MboaTrip.Commun.Clients;
using MboaTrip.Commun.Comptes;
using MboaTrip.Commun.Roles;
using MboaTrip.Serveur.BaseDeDonnees;
using MboaTrip.Serveur.Fonctionnalites.ActivityTrace;
using MboaTrip.Serveur.Fonctionnalites.Alertes;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using Microsoft.EntityFrameworkCore;

namespace MboaTrip.Serveur.Fonctionnalites.Caisses;

public record TotauxDeLaSession(decimal VentesEnEspeces, decimal VentesParMobileMoney, decimal VentesParVirement,
    decimal RemboursementsEnEspeces, decimal TotalDesDepenses, decimal EspecesTheoriques);

public class ServiceDesCaisses
{
    private readonly BaseDeDonneesMboaTrip baseDeDonnees;
    private readonly ParametresDesCaisses parametres;
    private readonly ServiceDesDocumentsProteges serviceDesDocumentsProteges;
    private readonly ServiceDesAlertes serviceDesAlertes;
    private readonly ServiceActivityTrace serviceActivityTrace;

    public ServiceDesCaisses(BaseDeDonneesMboaTrip baseDeDonnees, ParametresDesCaisses parametres,
        ServiceDesDocumentsProteges serviceDesDocumentsProteges, ServiceDesAlertes serviceDesAlertes, ServiceActivityTrace serviceActivityTrace)
    {
        this.baseDeDonnees = baseDeDonnees;
        this.parametres = parametres;
        this.serviceDesDocumentsProteges = serviceDesDocumentsProteges;
        this.serviceDesAlertes = serviceDesAlertes;
        this.serviceActivityTrace = serviceActivityTrace;
    }

    public bool LEmployeAUneCaisseOuverte(int identifiantDeLEmploye)
        => baseDeDonnees.SessionsDeCaisse.Any(session => session.CaissiereId == identifiantDeLEmploye && session.Statut == StatutsDeLaSessionDeCaisse.Ouverte);

    public EtatDesCaisses LireLEtatDesCaisses(EmployeConnecte employe)
    {
        List<SessionDeCaisse> sessionsOuvertes = baseDeDonnees.SessionsDeCaisse
            .Where(session => session.Statut == StatutsDeLaSessionDeCaisse.Ouverte)
            .ToList();

        SessionDeCaisse? maSession = sessionsOuvertes.FirstOrDefault(session => session.CaissiereId == employe.Identifiant);
        List<CaisseDeLAgenceAffichee> caisses = CaissesDeLAgence.NomsDesCaisses
            .Select(nomDeLaCaisse =>
            {
                SessionDeCaisse? sessionOuverte = sessionsOuvertes.FirstOrDefault(session => session.NomDeLaCaisse == nomDeLaCaisse);
                return new CaisseDeLAgenceAffichee(nomDeLaCaisse, sessionOuverte is not null,
                    sessionOuverte?.NomDeLaCaissiere ?? "", sessionOuverte?.Ouverture);
            })
            .ToList();

        return new EtatDesCaisses(maSession is null ? null : TransformerEnSessionAffichee(maSession, CalculerLesTotaux(maSession)),
            caisses, parametres.EcartTolere, parametres.MontantAPartirDuquelLeRecuEstObligatoire);
    }

    public string? OuvrirUneCaisse(DemandeDOuvertureDeCaisse demande, EmployeConnecte employe)
    {
        if (!CaissesDeLAgence.EstUneCaisseConnue(demande.NomDeLaCaisse))
            return "Choisissez une des caisses de l'agence.";
        if (demande.FondDeCaisse < 0)
            return "Le fond de caisse ne peut pas être négatif.";
        if (demande.FondDeCaisse > parametres.FondDeCaisseMaximum)
            return $"Le fond de caisse ne peut pas dépasser {parametres.FondDeCaisseMaximum:N0} FCFA.";
        if (LEmployeAUneCaisseOuverte(employe.Identifiant))
            return "Vous avez déjà une caisse ouverte. Clôturez-la avant d'en ouvrir une autre.";

        SessionDeCaisse? sessionDejaOuverte = baseDeDonnees.SessionsDeCaisse
            .FirstOrDefault(session => session.NomDeLaCaisse == demande.NomDeLaCaisse && session.Statut == StatutsDeLaSessionDeCaisse.Ouverte);
        if (sessionDejaOuverte is not null)
            return $"La {demande.NomDeLaCaisse} est déjà ouverte par {sessionDejaOuverte.NomDeLaCaissiere}.";

        baseDeDonnees.SessionsDeCaisse.Add(new SessionDeCaisse
        {
            NomDeLaCaisse = demande.NomDeLaCaisse,
            CaissiereId = employe.Identifiant,
            NomDeLaCaissiere = employe.NomComplet,
            NomDuPoste = employe.NomDuPoste,
            Ouverture = DateTime.Now,
            FondDeCaisse = demande.FondDeCaisse,
            Statut = StatutsDeLaSessionDeCaisse.Ouverte
        });
        baseDeDonnees.SaveChanges();
        serviceActivityTrace.Enregistrer(employe, "Ouverture de caisse", $"{demande.NomDeLaCaisse} · fond {demande.FondDeCaisse:N0} FCFA");
        return null;
    }

    public string? AjouterUneDepense(int identifiantDeLaSession, DemandeDeDepenseDeCaisse demande, EmployeConnecte employe)
    {
        SessionDeCaisse? session = baseDeDonnees.SessionsDeCaisse.Find(identifiantDeLaSession);
        if (session is null)
            return "Session de caisse introuvable.";
        if (session.CaissiereId != employe.Identifiant)
            return "Seule la personne qui a ouvert cette caisse peut y enregistrer une dépense.";
        if (session.Statut != StatutsDeLaSessionDeCaisse.Ouverte)
            return "Cette caisse est déjà clôturée.";
        if (!CategoriesDeDepenseDeCaisse.EstUneCategorieConnue(demande.Categorie))
            return "Choisissez une catégorie de dépense.";
        if (demande.Montant <= 0)
            return "Le montant doit être supérieur à 0 FCFA.";
        if (demande.Motif.Trim().Length < 3)
            return "Écrivez le motif de la dépense.";

        byte[]? photoDuRecu = string.IsNullOrWhiteSpace(demande.PhotoDuRecuEnBase64) ? null : Convert.FromBase64String(demande.PhotoDuRecuEnBase64);
        if (photoDuRecu is null && demande.Montant >= parametres.MontantAPartirDuquelLeRecuEstObligatoire)
            return $"La photo du reçu est obligatoire à partir de {parametres.MontantAPartirDuquelLeRecuEstObligatoire:N0} FCFA.";
        if (photoDuRecu is not null && !ServiceDesDocumentsProteges.EstUneImageAcceptee(photoDuRecu))
            return "La photo du reçu doit être une image JPEG ou PNG.";

        TotauxDeLaSession totaux = CalculerLesTotaux(session);
        if (demande.Montant > totaux.EspecesTheoriques)
            return $"Il n'y a que {totaux.EspecesTheoriques:N0} FCFA en espèces dans cette caisse.";

        baseDeDonnees.DepensesDeCaisse.Add(new DepenseDeCaisse
        {
            SessionDeCaisseId = session.Id,
            DateEtHeure = DateTime.Now,
            Categorie = demande.Categorie,
            Montant = demande.Montant,
            Motif = demande.Motif.Trim(),
            Beneficiaire = demande.Beneficiaire.Trim(),
            FichierDuRecu = photoDuRecu is null ? "" : serviceDesDocumentsProteges.EnregistrerUneImage(photoDuRecu),
            EnregistreeParNom = employe.NomComplet
        });
        baseDeDonnees.SaveChanges();
        serviceActivityTrace.Enregistrer(employe, "Dépense de caisse", $"{session.NomDeLaCaisse} · {demande.Categorie} · {demande.Montant:N0} FCFA");
        return null;
    }

    public ImageProtegee? LireLeRecuDUneDepense(int identifiantDeLaDepense, EmployeConnecte employe)
    {
        DepenseDeCaisse? depense = baseDeDonnees.DepensesDeCaisse.Include(d => d.SessionDeCaisse).FirstOrDefault(d => d.Id == identifiantDeLaDepense);
        if (depense is null || depense.FichierDuRecu == "" || !LEmployePeutVoirLaSession(depense.SessionDeCaisse!, employe))
            return null;

        byte[]? contenu = serviceDesDocumentsProteges.LireUneImage(depense.FichierDuRecu);
        if (contenu is null)
            return null;
        serviceActivityTrace.Enregistrer(employe, "Consultation d'un reçu", $"Dépense n° {depense.Id}");
        return new ImageProtegee(Convert.ToBase64String(contenu), null);
    }

    public List<PersonneQuiPeutRecevoirLaRemise> ListerLesPersonnesQuiPeuventRecevoirLaRemise()
        => baseDeDonnees.Employes
            .Where(employe => employe.Statut == StatutsDuCompte.Actif
                && employe.Role == NomsDesRoles.Administrateur)
            .OrderBy(employe => employe.Nom)
            .ToList()
            .Select(employe => new PersonneQuiPeutRecevoirLaRemise(employe.Id, employe.NomComplet, employe.Role))
            .ToList();

    public string? CloturerUneCaisse(int identifiantDeLaSession, DemandeDeClotureDeCaisse demande, EmployeConnecte employe)
    {
        SessionDeCaisse? session = baseDeDonnees.SessionsDeCaisse.Find(identifiantDeLaSession);
        if (session is null)
            return "Session de caisse introuvable.";
        if (session.CaissiereId != employe.Identifiant && employe.Role != NomsDesRoles.Administrateur)
            return "Seule la personne qui a ouvert cette caisse peut la clôturer.";
        if (session.Statut != StatutsDeLaSessionDeCaisse.Ouverte)
            return "Cette caisse est déjà clôturée.";
        if (demande.MontantCompteEnEspeces < 0)
            return "Le montant compté ne peut pas être négatif.";
        if (!ComptesDeDestination.EstUnCompteConnu(demande.CompteDeDestination))
            return "Choisissez le compte où l'argent sera déposé.";

        var personneDeLaRemise = baseDeDonnees.Employes.Find(demande.RemiseALEmployeId);
        if (personneDeLaRemise is null || personneDeLaRemise.Statut != StatutsDuCompte.Actif
            || personneDeLaRemise.Role != NomsDesRoles.Administrateur)
            return "L'argent de la caisse doit être remis à un administrateur actif.";
        if (personneDeLaRemise.Id == session.CaissiereId)
            return "Vous ne pouvez pas vous remettre la caisse à vous-même.";

        session.Cloture = DateTime.Now;
        TotauxDeLaSession totaux = CalculerLesTotaux(session);
        session.VentesEnEspeces = totaux.VentesEnEspeces;
        session.VentesParMobileMoney = totaux.VentesParMobileMoney;
        session.VentesParVirement = totaux.VentesParVirement;
        session.RemboursementsEnEspeces = totaux.RemboursementsEnEspeces;
        session.TotalDesDepenses = totaux.TotalDesDepenses;
        session.EspecesTheoriques = totaux.EspecesTheoriques;
        session.EspecesComptees = demande.MontantCompteEnEspeces;
        session.Ecart = demande.MontantCompteEnEspeces - totaux.EspecesTheoriques;
        session.DetailDuComptage = demande.DetailDuComptage.Length > 500 ? demande.DetailDuComptage[..500] : demande.DetailDuComptage;
        session.CompteDeDestination = demande.CompteDeDestination;
        session.RemiseALEmployeId = personneDeLaRemise.Id;
        session.RemiseANom = personneDeLaRemise.NomComplet;
        session.Commentaire = demande.Commentaire.Trim();
        session.Statut = StatutsDeLaSessionDeCaisse.Cloturee;
        baseDeDonnees.SaveChanges();

        decimal ecart = session.Ecart.Value;
        serviceActivityTrace.Enregistrer(employe, "Clôture de caisse",
            $"{session.NomDeLaCaisse} · théorique {totaux.EspecesTheoriques:N0} · compté {demande.MontantCompteEnEspeces:N0} · écart {ecart:N0} FCFA");

        if (Math.Abs(ecart) > parametres.EcartTolere)
        {
            string sens = ecart < 0 ? "manque" : "surplus";
            serviceDesAlertes.LeverUneAlerte(
                Math.Abs(ecart) >= parametres.EcartCritique ? NiveauxDAlerte.Critique : NiveauxDAlerte.Attention,
                CategoriesDAlerte.Caisse,
                $"Écart de caisse : {sens} de {Math.Abs(ecart):N0} FCFA",
                $"{session.NomDeLaCaisse} tenue par {session.NomDeLaCaissiere} le {session.Ouverture:dd/MM/yyyy}. "
                + $"Espèces théoriques {totaux.EspecesTheoriques:N0} FCFA, comptées {demande.MontantCompteEnEspeces:N0} FCFA. "
                + (session.Commentaire == "" ? "Aucune explication donnée." : $"Explication : {session.Commentaire}"),
                $"ecart-caisse-{session.Id}");
        }
        return null;
    }

    public string? ValiderLaRemise(int identifiantDeLaSession, DemandeDeValidationDeLaRemise demande, EmployeConnecte employe)
    {
        SessionDeCaisse? session = baseDeDonnees.SessionsDeCaisse.Find(identifiantDeLaSession);
        if (session is null)
            return "Session de caisse introuvable.";
        if (session.Statut != StatutsDeLaSessionDeCaisse.Cloturee)
            return "Cette caisse n'attend pas de validation de remise.";
        if (session.RemiseALEmployeId != employe.Identifiant && employe.Role != NomsDesRoles.Administrateur)
            return $"Cette remise est destinée à {session.RemiseANom}.";
        if (session.CaissiereId == employe.Identifiant)
            return "Vous ne pouvez pas valider la remise de votre propre caisse.";
        if (demande.MontantRecu < 0)
            return "Le montant reçu ne peut pas être négatif.";

        session.MontantRecuALaRemise = demande.MontantRecu;
        session.ValideeParNom = employe.NomComplet;
        session.DateDeValidation = DateTime.Now;
        session.Statut = StatutsDeLaSessionDeCaisse.RemiseValidee;
        if (demande.Commentaire.Trim() != "")
            session.Commentaire = $"{session.Commentaire} | Remise : {demande.Commentaire.Trim()}".Trim(' ', '|');
        baseDeDonnees.SaveChanges();

        serviceActivityTrace.Enregistrer(employe, "Remise de caisse validée",
            $"{session.NomDeLaCaisse} · {session.NomDeLaCaissiere} · reçu {demande.MontantRecu:N0} FCFA → {session.CompteDeDestination}");

        if (demande.MontantRecu != session.EspecesComptees)
            serviceDesAlertes.LeverUneAlerte(NiveauxDAlerte.Critique, CategoriesDAlerte.Caisse,
                "Remise de caisse différente du comptage",
                $"{session.NomDeLaCaissiere} a compté {session.EspecesComptees:N0} FCFA mais {employe.NomComplet} a reçu {demande.MontantRecu:N0} FCFA ({session.NomDeLaCaisse}).",
                $"remise-caisse-{session.Id}");
        return null;
    }

    public List<SessionDeCaisseAffichee> ListerLesSessions(int nombreDeJours, EmployeConnecte employe)
    {
        DateTime depuis = DateTime.Today.AddDays(-Math.Clamp(nombreDeJours, 1, 366));
        bool voitToutesLesCaisses = AutorisationsDesCaisses.LeRoleEstDansLaListe(employe.Role, AutorisationsDesCaisses.RolesQuiSurveillentLesCaisses);
        List<SessionDeCaisse> sessions = baseDeDonnees.SessionsDeCaisse
            .Where(session => session.Ouverture >= depuis && (voitToutesLesCaisses || session.CaissiereId == employe.Identifiant))
            .OrderByDescending(session => session.Ouverture)
            .ToList();
        return sessions.Select(session => TransformerEnSessionAffichee(session, LireOuCalculerLesTotaux(session))).ToList();
    }

    public DetailDeLaSessionDeCaisse? LireLeDetailDeLaSession(int identifiantDeLaSession, EmployeConnecte employe)
    {
        SessionDeCaisse? session = baseDeDonnees.SessionsDeCaisse.Include(s => s.Depenses).FirstOrDefault(s => s.Id == identifiantDeLaSession);
        if (session is null || !LEmployePeutVoirLaSession(session, employe))
            return null;

        List<MouvementDeCaisseAffiche> mouvements = RequeteDesPaiementsDeLaSession(session)
            .OrderByDescending(ligne => ligne.Paiement.DateEtHeure)
            .ToList()
            .Select(ligne => new MouvementDeCaisseAffiche(ligne.Paiement.DateEtHeure,
                ligne.Paiement.EstUnRemboursement ? "Remboursement" : "Vente",
                ligne.NumeroDuBillet, ligne.Paiement.ModeDePaiement,
                ligne.Paiement.EstUnRemboursement ? -ligne.Paiement.Montant : ligne.Paiement.Montant,
                ligne.Paiement.Reference))
            .ToList();
        List<DepenseDeCaisseAffichee> depenses = session.Depenses
            .OrderByDescending(depense => depense.DateEtHeure)
            .Select(depense => new DepenseDeCaisseAffichee(depense.Id, depense.DateEtHeure, depense.Categorie, depense.Montant,
                depense.Motif, depense.Beneficiaire, depense.FichierDuRecu != ""))
            .ToList();

        return new DetailDeLaSessionDeCaisse(TransformerEnSessionAffichee(session, LireOuCalculerLesTotaux(session)),
            mouvements, depenses, session.DetailDuComptage, parametres.EcartTolere);
    }

    private static bool LEmployePeutVoirLaSession(SessionDeCaisse session, EmployeConnecte employe)
        => session.CaissiereId == employe.Identifiant
           || AutorisationsDesCaisses.LeRoleEstDansLaListe(employe.Role, AutorisationsDesCaisses.RolesQuiSurveillentLesCaisses);

    private class PaiementAvecSonBillet
    {
        public Billets.PaiementDuBillet Paiement { get; init; } = null!;
        public string NumeroDuBillet { get; init; } = "";
    }

    private IQueryable<PaiementAvecSonBillet> RequeteDesPaiementsDeLaSession(SessionDeCaisse session)
    {
        DateTime fin = session.Cloture ?? DateTime.Now;
        int caissiereId = session.CaissiereId;
        DateTime debut = session.Ouverture;
        return from paiement in baseDeDonnees.PaiementsDesBillets
               join billet in baseDeDonnees.Billets on paiement.BilletId equals billet.Id
               where paiement.ParId == caissiereId && paiement.DateEtHeure >= debut && paiement.DateEtHeure <= fin
               select new PaiementAvecSonBillet { Paiement = paiement, NumeroDuBillet = billet.Numero };
    }

    private TotauxDeLaSession LireOuCalculerLesTotaux(SessionDeCaisse session)
        => session.Statut == StatutsDeLaSessionDeCaisse.Ouverte
            ? CalculerLesTotaux(session)
            : new TotauxDeLaSession(session.VentesEnEspeces, session.VentesParMobileMoney, session.VentesParVirement,
                session.RemboursementsEnEspeces, session.TotalDesDepenses, session.EspecesTheoriques);

    public TotauxDeLaSession CalculerLesTotaux(SessionDeCaisse session)
    {
        List<Billets.PaiementDuBillet> paiements = RequeteDesPaiementsDeLaSession(session).Select(ligne => ligne.Paiement).ToList();
        decimal ventesEnEspeces = paiements.Where(p => !p.EstUnRemboursement && p.ModeDePaiement == ModesDePaiement.Especes).Sum(p => p.Montant);
        decimal ventesParMobileMoney = paiements
            .Where(p => !p.EstUnRemboursement && (p.ModeDePaiement == ModesDePaiement.OrangeMoney || p.ModeDePaiement == ModesDePaiement.MtnMobileMoney))
            .Sum(p => p.Montant);
        decimal ventesParVirement = paiements.Where(p => !p.EstUnRemboursement && p.ModeDePaiement == ModesDePaiement.VirementBancaire).Sum(p => p.Montant);
        decimal remboursementsEnEspeces = paiements.Where(p => p.EstUnRemboursement && p.ModeDePaiement == ModesDePaiement.Especes).Sum(p => p.Montant);
        int identifiantDeLaSession = session.Id;
        decimal totalDesDepenses = baseDeDonnees.DepensesDeCaisse
            .Where(depense => depense.SessionDeCaisseId == identifiantDeLaSession)
            .Select(depense => depense.Montant)
            .ToList()
            .Sum();

        decimal especesTheoriques = session.FondDeCaisse + ventesEnEspeces - remboursementsEnEspeces - totalDesDepenses;
        return new TotauxDeLaSession(ventesEnEspeces, ventesParMobileMoney, ventesParVirement, remboursementsEnEspeces, totalDesDepenses, especesTheoriques);
    }

    private static SessionDeCaisseAffichee TransformerEnSessionAffichee(SessionDeCaisse session, TotauxDeLaSession totaux)
        => new(session.Id, session.NomDeLaCaisse, session.NomDeLaCaissiere, session.Ouverture, session.Cloture, session.FondDeCaisse,
            totaux.VentesEnEspeces, totaux.VentesParMobileMoney, totaux.VentesParVirement, totaux.RemboursementsEnEspeces,
            totaux.TotalDesDepenses, totaux.EspecesTheoriques, session.EspecesComptees, session.Ecart, session.Statut,
            session.CompteDeDestination, session.RemiseANom, session.ValideeParNom, session.MontantRecuALaRemise, session.Commentaire);
}
