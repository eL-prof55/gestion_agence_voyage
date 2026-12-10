using MboaTrip.Commun.Flotte;
using System.Security.Cryptography;
using MboaTrip.Commun.Billets;
using MboaTrip.Commun.Departs;
using MboaTrip.Commun.Roles;
using MboaTrip.Serveur.BaseDeDonnees;
using MboaTrip.Serveur.Fonctionnalites.ActivityTrace;
using MboaTrip.Serveur.Fonctionnalites.Clients;
using MboaTrip.Serveur.Fonctionnalites.Departs;
using MboaTrip.Serveur.Fonctionnalites.Fidelite;
using MboaTrip.Commun.Fidelite;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using Microsoft.EntityFrameworkCore;

namespace MboaTrip.Serveur.Fonctionnalites.Billets;

public class ServiceDesBillets
{
    private const string CaracteresSansConfusion = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private const int NombreMaximumDeResultats = 60;

    private readonly BaseDeDonneesMboaTrip baseDeDonnees;
    private readonly ServiceDesDeparts serviceDesDeparts;
    private readonly ServiceDesSieges serviceDesSieges;
    private readonly ServiceActivityTrace serviceActivityTrace;
    private readonly ParametresDesBillets parametres;
    private readonly ServiceDeLaFidelite serviceDeLaFidelite;

    public ServiceDesBillets(BaseDeDonneesMboaTrip baseDeDonnees, ServiceDesDeparts serviceDesDeparts, ServiceDesSieges serviceDesSieges,
        ServiceActivityTrace serviceActivityTrace, ParametresDesBillets parametres, ServiceDeLaFidelite serviceDeLaFidelite)
    {
        this.baseDeDonnees = baseDeDonnees;
        this.serviceDesDeparts = serviceDesDeparts;
        this.serviceDesSieges = serviceDesSieges;
        this.serviceActivityTrace = serviceActivityTrace;
        this.parametres = parametres;
        this.serviceDeLaFidelite = serviceDeLaFidelite;
    }

    public ResultatDeVente VendreDesBillets(DemandeDeVente demande, EmployeConnecte employe)
    {
        AnnulerLesReservationsExpirees();
        if (employe.Role == NomsDesRoles.Receptionniste && (!demande.EstUneReservation || demande.MontantVerse > 0))
            return EchecDeVente("La réception fait des pré-réservations sans encaissement : le client paie ensuite à la caisse.");

        Client? client = baseDeDonnees.Clients.Find(demande.ClientId);
        if (client is null)
            return EchecDeVente("Choisissez d'abord le client.");
        if (!ClassesDeVoyage.ToutesLesClasses.Contains(demande.Classe))
            return EchecDeVente("Choisissez la classe : Normale ou VIP.");

        Depart? aller = serviceDesDeparts.TrouverLeDepart(demande.DepartAllerId);
        if (aller is null)
            return EchecDeVente("Choisissez le départ.");
        string? erreur = VerifierQueLaVenteEstPossible(aller, demande.SiegeAller, demande.EstUneReservation, employe);
        if (erreur is not null)
            return EchecDeVente($"Aller : {erreur}");

        Depart? retour = null;
        if (demande.DepartRetourId is int identifiantDuRetour)
        {
            retour = serviceDesDeparts.TrouverLeDepart(identifiantDuRetour);
            if (retour is null || demande.SiegeRetour is null)
                return EchecDeVente("Choisissez le départ et le siège du retour.");
            if (retour.Mission!.Debut <= aller.Mission!.FinPrevue)
                return EchecDeVente("Le retour doit partir après l'arrivée prévue de l'aller.");
            erreur = VerifierQueLaVenteEstPossible(retour, demande.SiegeRetour.Value, demande.EstUneReservation, employe);
            if (erreur is not null)
                return EchecDeVente($"Retour : {erreur}");
        }

        if (demande.Classe == ClassesDeVoyage.Vip)
        {
            string typeDuBusAller = aller.Mission?.Bus?.TypeDeBus ?? "";
            string typeDuBusRetour = retour?.Mission?.Bus?.TypeDeBus ?? TypesDeBus.GrandPorteur.Nom;
            if (!TypesDeBus.PeutAvoirDesPlacesVip(typeDuBusAller) || !TypesDeBus.PeutAvoirDesPlacesVip(typeDuBusRetour))
                return EchecDeVente($"La classe VIP n'existe que dans le {TypesDeBus.GrandPorteur.Nom}. Choisissez la classe Normale ou un départ en {TypesDeBus.GrandPorteur.Nom}.");
        }

        erreur = VerifierLesBagages(demande.Bagages);
        if (erreur is not null)
            return EchecDeVente(erreur);

        bool estVip = demande.Classe == ClassesDeVoyage.Vip;
        decimal prixAllerAvantReduction = estVip ? aller.TarifVip : aller.TarifNormal;
        decimal prixRetourAvantReduction = retour is null ? 0 : estVip ? retour.TarifVip : retour.TarifNormal;
        CarteDeFidelite? carteDeFidelite = serviceDeLaFidelite.TrouverLaCarteActive(client.Id);
        decimal prixAller = carteDeFidelite is null ? prixAllerAvantReduction : ReglesDeLaFidelite.AppliquerLaReduction(prixAllerAvantReduction);
        decimal prixRetour = carteDeFidelite is null ? prixRetourAvantReduction : ReglesDeLaFidelite.AppliquerLaReduction(prixRetourAvantReduction);
        decimal fraisDesBagages = demande.Bagages.Sum(bagage => bagage.Frais);
        decimal total = prixAller + prixRetour + fraisDesBagages;
        decimal montantVerse = Math.Min(Math.Max(0, demande.MontantVerse), total);

        if (!demande.EstUneReservation && montantVerse < total)
            return EchecDeVente($"Un billet se paie en entier ({total:N0} FCFA). Pour un acompte, faites plutôt une réservation.");
        if (montantVerse > 0)
        {
            erreur = VerifierLeModeDePaiement(demande.ModeDePaiement, demande.ReferenceDuPaiement);
            if (erreur is not null)
                return EchecDeVente(erreur);
        }

        using var transaction = baseDeDonnees.Database.BeginTransaction();
        Billet billetAller = CreerUnBillet(client, aller, demande.SiegeAller, demande, prixAller, fraisDesBagages, estUnRetour: false, employe);
        decimal payeSurLAller = Math.Min(montantVerse, billetAller.MontantDu);
        AppliquerLePaiementInitial(billetAller, payeSurLAller, demande.EstUneReservation);
        baseDeDonnees.Billets.Add(billetAller);

        Billet? billetRetour = null;
        if (retour is not null)
        {
            billetRetour = CreerUnBillet(client, retour, demande.SiegeRetour!.Value, demande, prixRetour, 0, estUnRetour: true, employe);
            AppliquerLePaiementInitial(billetRetour, montantVerse - payeSurLAller, demande.EstUneReservation);
            baseDeDonnees.Billets.Add(billetRetour);
        }

        serviceDesSieges.LibererApresLaVente(aller.Id, demande.SiegeAller);
        if (retour is not null)
            serviceDesSieges.LibererApresLaVente(retour.Id, demande.SiegeRetour!.Value);
        baseDeDonnees.SaveChanges();

        if (billetRetour is not null)
        {
            billetAller.BilletLieId = billetRetour.Id;
            billetRetour.BilletLieId = billetAller.Id;
        }
        int numeroDuBagage = 1;
        foreach (DemandeDeBagage bagage in demande.Bagages)
            billetAller.Bagages.Add(CreerUnBagage(billetAller, bagage, numeroDuBagage++, employe));

        if (carteDeFidelite is not null)
        {
            baseDeDonnees.ReductionsDeFidelite.Add(CreerUneReductionDeFidelite(billetAller, carteDeFidelite, prixAllerAvantReduction));
            if (billetRetour is not null)
                baseDeDonnees.ReductionsDeFidelite.Add(CreerUneReductionDeFidelite(billetRetour, carteDeFidelite, prixRetourAvantReduction));
        }

        foreach (Billet billet in new[] { billetAller, billetRetour }.OfType<Billet>())
        {
            if (carteDeFidelite is not null)
                AjouterUnEvenement(billet.Id, "Fidélité", $"Carte {carteDeFidelite.Numero} : -{ReglesDeLaFidelite.PourcentageDeReduction} % sur le prix du billet", employe);
            string action = billet.Statut == StatutsDuBillet.Reserve ? "Réservation" : "Vente";
            AjouterUnEvenement(billet.Id, action, $"Siège {billet.NumeroDeSiege}, classe {billet.Classe}, {billet.MontantPaye:N0} FCFA payés sur {billet.MontantDu:N0}", employe);
            if (billet.MontantPaye > 0)
                AjouterUnPaiement(billet.Id, billet.MontantPaye, demande.ModeDePaiement, demande.ReferenceDuPaiement, estUnRemboursement: false, employe);
        }
        baseDeDonnees.SaveChanges();
        transaction.Commit();

        string typeDeVente = demande.EstUneReservation ? "Réservation" : "Vente";
        serviceActivityTrace.Enregistrer(employe, typeDeVente,
            $"{billetAller.Numero}{(billetRetour is null ? "" : $" + {billetRetour.Numero}")} · {client.NomComplet} · {montantVerse:N0} / {total:N0} FCFA · {demande.ModeDePaiement}");

        string message = billetAller.Statut == StatutsDuBillet.Reserve
            ? $"Réservation enregistrée : bon {billetAller.Numero}. Reste à payer {total - montantVerse:N0} FCFA."
            : $"Billet {billetAller.Numero} vendu{(billetRetour is null ? "" : $" avec le retour {billetRetour.Numero}")}.";
        return new ResultatDeVente(true, message, new[] { billetAller, billetRetour }.OfType<Billet>().Select(billet => billet.Id).ToList());
    }

    public string? EncaisserUnPaiement(int identifiantDuBillet, DemandeDePaiement demande, EmployeConnecte employe)
    {
        Billet? billet = RequeteDesBilletsComplets().FirstOrDefault(billetCherche => billetCherche.Id == identifiantDuBillet);
        if (billet is null)
            return "Billet introuvable.";
        if (billet.Statut != StatutsDuBillet.Reserve && billet.Statut != StatutsDuBillet.Valide)
            return $"Ce billet est « {billet.Statut} » : il ne peut plus être payé.";
        if (billet.Depart!.Etat is EtatsDuDepart.EnRoute or EtatsDuDepart.Arrive or EtatsDuDepart.Annule)
            return "Le départ est déjà parti ou annulé.";
        decimal resteAPayer = billet.MontantDu - billet.MontantPaye;
        if (demande.Montant <= 0 || demande.Montant > resteAPayer)
            return $"Le montant doit être compris entre 1 et {resteAPayer:N0} FCFA (reste à payer).";
        string? erreur = VerifierLeModeDePaiement(demande.ModeDePaiement, demande.Reference);
        if (erreur is not null)
            return erreur;

        billet.MontantPaye += demande.Montant;
        billet.ModeDePaiement = demande.ModeDePaiement;
        billet.StatutDePaiement = StatutsDePaiement.CalculerLeStatut(billet.MontantDu, billet.MontantPaye, billet.MontantRembourse);
        bool laReservationEstConfirmee = billet.Statut == StatutsDuBillet.Reserve && billet.MontantPaye >= billet.MontantDu;
        if (laReservationEstConfirmee)
            billet.Statut = StatutsDuBillet.Valide;

        AjouterUnPaiement(billet.Id, demande.Montant, demande.ModeDePaiement, demande.Reference, estUnRemboursement: false, employe);
        AjouterUnEvenement(billet.Id, laReservationEstConfirmee ? "Réservation confirmée" : "Paiement",
            $"{demande.Montant:N0} FCFA en {demande.ModeDePaiement}{(demande.Reference.Length > 0 ? $" (réf. {demande.Reference})" : "")}", employe);
        baseDeDonnees.SaveChanges();

        serviceActivityTrace.Enregistrer(employe, laReservationEstConfirmee ? "Réservation confirmée" : "Paiement d'un billet",
            $"{billet.Numero} · {demande.Montant:N0} FCFA · {demande.ModeDePaiement}");
        return null;
    }

    public string? AnnulerUnBillet(int identifiantDuBillet, DemandeDAnnulationDuBillet demande, EmployeConnecte employe)
    {
        Billet? billet = baseDeDonnees.Billets.Find(identifiantDuBillet);
        if (billet is null)
            return "Billet introuvable.";
        if (billet.Statut is StatutsDuBillet.Annule or StatutsDuBillet.Rembourse or StatutsDuBillet.Utilise)
            return $"Ce billet est déjà « {billet.Statut} ».";
        if (demande.Motif.Trim().Length < 3)
            return "Le motif de l'annulation est obligatoire.";

        billet.Statut = StatutsDuBillet.Annule;
        billet.MotifDAnnulation = demande.Motif.Trim();
        AjouterUnEvenement(billet.Id, "Annulation", billet.MotifDAnnulation, employe);
        baseDeDonnees.SaveChanges();

        serviceActivityTrace.Enregistrer(employe, "Annulation d'un billet", $"{billet.Numero} · {billet.MotifDAnnulation}");
        return null;
    }

    public string? RembourserUnBillet(int identifiantDuBillet, DemandeDeRemboursement demande, EmployeConnecte employe)
    {
        Billet? billet = RequeteDesBilletsComplets().FirstOrDefault(billetCherche => billetCherche.Id == identifiantDuBillet);
        if (billet is null)
            return "Billet introuvable.";
        if (billet.Statut != StatutsDuBillet.Annule && billet.Depart!.Etat != EtatsDuDepart.Annule)
            return "Annulez d'abord le billet (avec son motif) avant de le rembourser.";
        decimal montantRemboursable = billet.MontantPaye - billet.MontantRembourse;
        if (demande.Montant <= 0 || demande.Montant > montantRemboursable)
            return $"Le remboursement doit être compris entre 1 et {montantRemboursable:N0} FCFA.";
        if (demande.Motif.Trim().Length < 3)
            return "Le motif du remboursement est obligatoire.";

        billet.MontantRembourse += demande.Montant;
        billet.StatutDePaiement = StatutsDePaiement.CalculerLeStatut(billet.MontantDu, billet.MontantPaye, billet.MontantRembourse);
        if (billet.MontantRembourse >= billet.MontantPaye)
            billet.Statut = StatutsDuBillet.Rembourse;
        AjouterUnPaiement(billet.Id, demande.Montant, ModesDePaiement.Especes, "", estUnRemboursement: true, employe);
        AjouterUnEvenement(billet.Id, "Remboursement", $"{demande.Montant:N0} FCFA · {demande.Motif.Trim()}", employe);
        baseDeDonnees.SaveChanges();

        serviceActivityTrace.Enregistrer(employe, "Remboursement", $"{billet.Numero} · {demande.Montant:N0} FCFA · {demande.Motif.Trim()}");
        return null;
    }

    public string? ChangerDeSiege(int identifiantDuBillet, DemandeDeChangementDeSiege demande, EmployeConnecte employe)
    {
        Billet? billet = RequeteDesBilletsComplets().FirstOrDefault(billetCherche => billetCherche.Id == identifiantDuBillet);
        if (billet is null)
            return "Billet introuvable.";
        if (billet.Statut != StatutsDuBillet.Reserve && billet.Statut != StatutsDuBillet.Valide)
            return $"Ce billet est « {billet.Statut} » : le siège ne peut plus changer.";
        if (billet.Depart!.Etat is not (EtatsDuDepart.Programme or EtatsDuDepart.Embarquement))
            return "Le bus est déjà parti.";
        if (serviceDesSieges.LeSiegeEstOccupe(billet.DepartId, demande.NouveauSiege, billet.Id))
            return $"Le siège {demande.NouveauSiege} est déjà occupé.";
        if (!serviceDesSieges.LePosteABloqueLeSiege(billet.DepartId, demande.NouveauSiege, employe))
            return "Choisissez d'abord le nouveau siège sur le plan (il doit être bloqué par votre poste).";

        int ancienSiege = billet.NumeroDeSiege;
        billet.NumeroDeSiege = demande.NouveauSiege;
        serviceDesSieges.LibererApresLaVente(billet.DepartId, demande.NouveauSiege);
        AjouterUnEvenement(billet.Id, "Changement de siège", $"Siège {ancienSiege} → {demande.NouveauSiege}", employe);
        baseDeDonnees.SaveChanges();

        serviceActivityTrace.Enregistrer(employe, "Changement de siège", $"{billet.Numero} · {ancienSiege} → {demande.NouveauSiege}");
        return null;
    }

    public string? EnregistrerUneReimpression(int identifiantDuBillet, EmployeConnecte employe)
    {
        Billet? billet = baseDeDonnees.Billets.Find(identifiantDuBillet);
        if (billet is null)
            return "Billet introuvable.";
        billet.NombreDeReimpressions++;
        AjouterUnEvenement(billet.Id, "Réimpression", $"Réédition n° {billet.NombreDeReimpressions}, sans nouvelle vente", employe);
        baseDeDonnees.SaveChanges();
        serviceActivityTrace.Enregistrer(employe, "Réimpression d'un billet", $"{billet.Numero} · réédition n° {billet.NombreDeReimpressions}");
        return null;
    }

    public ResultatDeVerificationDuBillet VerifierUnBillet(DemandeDeVerification demande, EmployeConnecte employe)
    {
        string texteLu = demande.CodeOuNumero.Trim().ToUpperInvariant();
        string[] morceauxDuQrCode = texteLu.Split('|');
        bool cEstUnQrCodeMboaTrip = morceauxDuQrCode.Length >= 3 && morceauxDuQrCode[0] == "MBOATRIP";
        string code = cEstUnQrCodeMboaTrip ? morceauxDuQrCode[2] : texteLu;
        string numero = cEstUnQrCodeMboaTrip ? morceauxDuQrCode[1] : texteLu;

        Billet? billet = RequeteDesBilletsComplets().FirstOrDefault(billetCherche => billetCherche.CodeDeVerification == code || billetCherche.Numero == numero);
        if (billet is null)
            return new ResultatDeVerificationDuBillet(VerdictsDeVerification.Inconnu, "Ce code ne correspond à aucun billet MboaTrip : billet faux ou mal lu.", null);

        BilletAffiche billetAffiche = TransformerEnBilletsAffiches([billet])[0];
        if (billet.Statut is StatutsDuBillet.Annule or StatutsDuBillet.Rembourse)
            return new ResultatDeVerificationDuBillet(VerdictsDeVerification.Annule, $"Billet {billet.Statut.ToLowerInvariant()} : {billet.MotifDAnnulation}", billetAffiche);
        if (demande.DepartId is int departAttendu && billet.DepartId != departAttendu)
            return new ResultatDeVerificationDuBillet(VerdictsDeVerification.AutreDepart,
                $"Ce billet est pour {billetAffiche.Trajet} le {billetAffiche.HeureDeDepart:dd/MM à HH:mm}, pas pour ce départ.", billetAffiche);
        if (billet.Statut == StatutsDuBillet.Utilise)
            return new ResultatDeVerificationDuBillet(VerdictsDeVerification.DejaUtilise,
                $"Billet DÉJÀ UTILISÉ : embarquement enregistré le {billet.DateDEmbarquement:dd/MM à HH:mm}.", billetAffiche);
        if (billet.Statut == StatutsDuBillet.Reserve)
            return new ResultatDeVerificationDuBillet(VerdictsDeVerification.BonDeReservation,
                $"C'est un bon de réservation, pas un billet : reste à payer {billetAffiche.ResteAPayer:N0} FCFA à la caisse.", billetAffiche);

        if (demande.MarquerCommeEmbarque)
        {
            billet.Statut = StatutsDuBillet.Utilise;
            billet.DateDEmbarquement = DateTime.Now;
            AjouterUnEvenement(billet.Id, "Embarquement", $"Contrôlé et embarqué, siège {billet.NumeroDeSiege}", employe);
            baseDeDonnees.SaveChanges();
            serviceActivityTrace.Enregistrer(employe, "Embarquement", $"{billet.Numero} · siège {billet.NumeroDeSiege}");
            billetAffiche = TransformerEnBilletsAffiches([billet])[0];
        }
        return new ResultatDeVerificationDuBillet(VerdictsDeVerification.Valide,
            $"Billet valide · {billetAffiche.NomDuClient} · siège {billet.NumeroDeSiege}{(billet.Classe == ClassesDeVoyage.Vip ? " · VIP" : "")}"
            + (demande.MarquerCommeEmbarque ? " · embarquement enregistré." : "."), billetAffiche);
    }

    public string? AjouterUnBagage(int identifiantDuBillet, DemandeDeBagage demande, EmployeConnecte employe)
    {
        Billet? billet = baseDeDonnees.Billets.Include(billetCherche => billetCherche.Bagages).FirstOrDefault(billetCherche => billetCherche.Id == identifiantDuBillet);
        if (billet is null)
            return "Billet introuvable.";
        if (billet.Statut is StatutsDuBillet.Annule or StatutsDuBillet.Rembourse)
            return "Ce billet est annulé.";
        string? erreur = VerifierLesBagages([demande]);
        if (erreur is not null)
            return erreur;

        Bagage bagage = CreerUnBagage(billet, demande, billet.Bagages.Count + 1, employe);
        billet.Bagages.Add(bagage);
        billet.FraisDesBagages += demande.Frais;
        billet.StatutDePaiement = StatutsDePaiement.CalculerLeStatut(billet.MontantDu, billet.MontantPaye, billet.MontantRembourse);
        AjouterUnEvenement(billet.Id, "Bagage", $"{bagage.NumeroDEtiquette} · {demande.Description} · {demande.PoidsEnKilos:0.#} kg · {demande.Frais:N0} FCFA", employe);
        baseDeDonnees.SaveChanges();

        serviceActivityTrace.Enregistrer(employe, "Bagage enregistré", $"{billet.Numero} · {bagage.NumeroDEtiquette}");
        return null;
    }

    public List<BagageAffiche> ListerLesBagagesDuDepart(int identifiantDuDepart)
        => baseDeDonnees.Bagages
            .Include(bagage => bagage.Billet).ThenInclude(billet => billet!.Client)
            .Where(bagage => bagage.Billet!.DepartId == identifiantDuDepart
                && bagage.Billet.Statut != StatutsDuBillet.Annule && bagage.Billet.Statut != StatutsDuBillet.Rembourse)
            .OrderBy(bagage => bagage.NumeroDEtiquette)
            .ToList()
            .Select(bagage => TransformerEnBagageAffiche(bagage, bagage.Billet!))
            .ToList();

    public DetailDuBillet? LireLeDetailDuBillet(int identifiantDuBillet)
    {
        AnnulerLesReservationsExpirees();
        Billet? billet = RequeteDesBilletsComplets().FirstOrDefault(billetCherche => billetCherche.Id == identifiantDuBillet);
        if (billet is null)
            return null;

        List<EvenementDuBillet> historique = baseDeDonnees.EvenementsDesBillets
            .Where(evenement => evenement.BilletId == billet.Id)
            .OrderBy(evenement => evenement.DateEtHeure)
            .Select(evenement => new EvenementDuBillet(evenement.DateEtHeure, evenement.Action, evenement.Detail, evenement.ParNom, evenement.NomDuPoste))
            .ToList();
        List<PaiementAffiche> paiements = baseDeDonnees.PaiementsDesBillets
            .Where(paiement => paiement.BilletId == billet.Id)
            .OrderBy(paiement => paiement.DateEtHeure)
            .Select(paiement => new PaiementAffiche(paiement.DateEtHeure, paiement.Montant, paiement.ModeDePaiement, paiement.Reference, paiement.ParNom, paiement.EstUnRemboursement))
            .ToList();
        return new DetailDuBillet(TransformerEnBilletsAffiches([billet])[0], historique, paiements);
    }

    public List<BilletAffiche> RechercherDesBillets(string texteRecherche)
    {
        AnnulerLesReservationsExpirees();
        string recherche = texteRecherche.Trim();
        IQueryable<Billet> requete = RequeteDesBilletsComplets();
        if (recherche.Length > 0)
            requete = requete.Where(billet => billet.Numero.Contains(recherche)
                || billet.Client!.Nom.Contains(recherche)
                || billet.Client.Prenom.Contains(recherche)
                || billet.Client.Telephone.Contains(recherche));
        return TransformerEnBilletsAffiches(requete.OrderByDescending(billet => billet.DateDeVente).Take(NombreMaximumDeResultats).ToList());
    }

    public List<BilletAffiche> ListerLesBilletsDuDepart(int identifiantDuDepart)
    {
        AnnulerLesReservationsExpirees();
        return TransformerEnBilletsAffiches(RequeteDesBilletsComplets()
            .Where(billet => billet.DepartId == identifiantDuDepart)
            .OrderBy(billet => billet.NumeroDeSiege)
            .ToList());
    }

    public int AnnulerLesReservationsExpirees()
    {
        List<Billet> reservationsNonPayees = baseDeDonnees.Billets
            .Include(billet => billet.Depart).ThenInclude(depart => depart!.Mission)
            .Where(billet => billet.Statut == StatutsDuBillet.Reserve && billet.MontantPaye == 0)
            .ToList();
        List<Billet> reservationsExpirees = reservationsNonPayees
            .Where(billet => DateTime.Now >= billet.Depart!.HeureDeFermetureDesReservations)
            .ToList();
        foreach (Billet billet in reservationsExpirees)
        {
            billet.Statut = StatutsDuBillet.Annule;
            billet.MotifDAnnulation = "Réservation non payée avant la fermeture du guichet : siège libéré automatiquement.";
            baseDeDonnees.EvenementsDesBillets.Add(new EvenementDuBilletEnregistre
            {
                BilletId = billet.Id,
                DateEtHeure = DateTime.Now,
                Action = "Annulation automatique",
                Detail = billet.MotifDAnnulation,
                ParNom = "MboaTrip",
                NomDuPoste = "Serveur"
            });
        }
        if (reservationsExpirees.Count > 0)
            baseDeDonnees.SaveChanges();
        return reservationsExpirees.Count;
    }

    public IQueryable<Billet> RequeteDesBilletsComplets()
        => baseDeDonnees.Billets
            .Include(billet => billet.Client)
            .Include(billet => billet.Bagages)
            .Include(billet => billet.Depart).ThenInclude(depart => depart!.Trajet)
            .Include(billet => billet.Depart).ThenInclude(depart => depart!.Mission).ThenInclude(mission => mission!.Bus);

    public List<BilletAffiche> TransformerEnBilletsAffiches(List<Billet> billets)
    {
        List<int> identifiantsDesBilletsLies = billets.Where(billet => billet.BilletLieId != null).Select(billet => billet.BilletLieId!.Value).ToList();
        Dictionary<int, string> numerosDesBilletsLies = baseDeDonnees.Billets
            .Where(billet => identifiantsDesBilletsLies.Contains(billet.Id))
            .ToDictionary(billet => billet.Id, billet => billet.Numero);

        List<int> billetsAvecReduction = serviceDeLaFidelite.ListerLesBilletsAvecReduction(billets.Select(billet => billet.Id).ToList());
        Dictionary<int, int> voyagesParClient = serviceDeLaFidelite.CompterLesVoyagesDesClients(billets.Select(billet => billet.ClientId).Distinct().ToList());

        return billets.Select(billet =>
        {
            Depart depart = billet.Depart!;
            string typeDeVoyage = billet.BilletLieId is null ? "Aller simple" : billet.EstUnRetour ? "Aller-retour · retour" : "Aller-retour · aller";
            return new BilletAffiche(
                billet.Id,
                billet.Numero,
                billet.CodeDeVerification,
                billet.ClientId,
                billet.Client?.NomComplet ?? "",
                billet.Client?.Telephone ?? "",
                billet.Client?.EstVip ?? false,
                (billet.Client?.FichierDeLaPhotoVip.Length ?? 0) > 0,
                depart.Id,
                depart.NumeroDuDepart,
                depart.Trajet?.VilleDeDepart ?? "",
                depart.Trajet?.VilleDArrivee ?? "",
                depart.Mission?.Debut ?? DateTime.MinValue,
                depart.Mission?.FinPrevue ?? DateTime.MinValue,
                depart.Mission?.Bus?.NumeroInterne ?? "",
                depart.Mission?.Bus?.TypeDeBus ?? "",
                billet.NumeroDeSiege,
                billet.Classe,
                billet.Prix,
                billet.FraisDesBagages,
                billet.MontantPaye,
                billet.MontantRembourse,
                billet.StatutDePaiement,
                billet.ModeDePaiement,
                billet.Statut,
                typeDeVoyage,
                billet.BilletLieId,
                billet.BilletLieId is int lie && numerosDesBilletsLies.TryGetValue(lie, out string? numeroLie) ? numeroLie : "",
                billet.RepasVip,
                billet.DateDeVente,
                billet.VenduParNom,
                billet.NomDuPoste,
                billet.NombreDeReimpressions,
                billet.MotifDAnnulation,
                depart.HeureDeFermetureDesReservations,
                billet.Bagages.OrderBy(bagage => bagage.NumeroDEtiquette).Select(bagage => TransformerEnBagageAffiche(bagage, billet)).ToList(),
                billetsAvecReduction.Contains(billet.Id),
                voyagesParClient.GetValueOrDefault(billet.ClientId));
        }).ToList();
    }

    private string? VerifierQueLaVenteEstPossible(Depart depart, int numeroDeSiege, bool estUneReservation, EmployeConnecte employe)
    {
        if (depart.Etat is not (EtatsDuDepart.Programme or EtatsDuDepart.Embarquement) || DateTime.Now >= depart.Mission!.Debut)
            return $"la vente est fermée pour le départ {depart.NumeroDuDepart} ({depart.Etat}).";
        if (estUneReservation && !ServiceDesDeparts.LesReservationsSontOuvertes(depart))
            return $"les réservations sont fermées depuis {depart.HeureDeFermetureDesReservations:HH:mm} : vendez un billet payé.";
        if (serviceDesSieges.LeSiegeEstOccupe(depart.Id, numeroDeSiege, billetAIgnorer: null))
            return $"le siège {numeroDeSiege} vient d'être vendu.";
        if (!serviceDesSieges.LePosteABloqueLeSiege(depart.Id, numeroDeSiege, employe))
            return $"le siège {numeroDeSiege} n'est plus bloqué pour votre poste (délai dépassé) : choisissez-le à nouveau.";
        return null;
    }

    private static string? VerifierLeModeDePaiement(string modeDePaiement, string reference)
    {
        if (!ModesDePaiement.EstUnModeConnu(modeDePaiement))
            return "Choisissez le mode de paiement.";
        if (ModesDePaiement.DemandeUneReference(modeDePaiement) && reference.Trim().Length < 4)
            return $"Indiquez la référence de la transaction {modeDePaiement} (numéro reçu par SMS ou sur le reçu de la banque).";
        return null;
    }

    private static string? VerifierLesBagages(List<DemandeDeBagage> bagages)
    {
        foreach (DemandeDeBagage bagage in bagages)
        {
            if (bagage.Description.Trim().Length < 2)
                return "Décrivez chaque bagage (valise, sac, carton…).";
            if (bagage.PoidsEnKilos < 0 || bagage.NombreDeColis < 1 || bagage.Frais < 0)
                return "Le poids, le nombre de colis et les frais d'un bagage doivent être positifs.";
        }
        return null;
    }

    private Billet CreerUnBillet(Client client, Depart depart, int numeroDeSiege, DemandeDeVente demande, decimal prix, decimal fraisDesBagages,
        bool estUnRetour, EmployeConnecte employe)
        => new()
        {
            Numero = CreerUnNumeroDeBilletUnique(),
            CodeDeVerification = CreerUnCodeDeVerificationUnique(),
            ClientId = client.Id,
            DepartId = depart.Id,
            NumeroDeSiege = numeroDeSiege,
            Classe = demande.Classe,
            Prix = prix,
            FraisDesBagages = fraisDesBagages,
            ModeDePaiement = demande.MontantVerse > 0 ? demande.ModeDePaiement : "",
            EstUnRetour = estUnRetour,
            RepasVip = demande.Classe == ClassesDeVoyage.Vip ? demande.RepasVip.Trim() : "",
            DateDeVente = DateTime.Now,
            VenduParId = employe.Identifiant,
            VenduParNom = employe.NomComplet,
            NomDuPoste = employe.NomDuPoste
        };

    private static void AppliquerLePaiementInitial(Billet billet, decimal montantPaye, bool estUneReservation)
    {
        billet.MontantPaye = montantPaye;
        billet.StatutDePaiement = StatutsDePaiement.CalculerLeStatut(billet.MontantDu, billet.MontantPaye, 0);
        billet.Statut = estUneReservation && montantPaye < billet.MontantDu ? StatutsDuBillet.Reserve : StatutsDuBillet.Valide;
    }

    private static Bagage CreerUnBagage(Billet billet, DemandeDeBagage demande, int numeroDuBagage, EmployeConnecte employe)
        => new()
        {
            NumeroDEtiquette = $"{billet.Numero}-B{numeroDuBagage}",
            Description = demande.Description.Trim(),
            PoidsEnKilos = demande.PoidsEnKilos,
            NombreDeColis = demande.NombreDeColis,
            Frais = demande.Frais,
            EstSpecial = demande.EstSpecial,
            Remarque = demande.Remarque.Trim(),
            DateDEnregistrement = DateTime.Now,
            EnregistreParNom = employe.NomComplet
        };

    private static BagageAffiche TransformerEnBagageAffiche(Bagage bagage, Billet billet)
        => new(bagage.Id, billet.Id, billet.Numero, billet.Client?.NomComplet ?? "", bagage.NumeroDEtiquette, bagage.Description,
            bagage.PoidsEnKilos, bagage.NombreDeColis, bagage.Frais, bagage.EstSpecial, bagage.Remarque);

    private void AjouterUnEvenement(int identifiantDuBillet, string action, string detail, EmployeConnecte employe)
        => baseDeDonnees.EvenementsDesBillets.Add(new EvenementDuBilletEnregistre
        {
            BilletId = identifiantDuBillet,
            DateEtHeure = DateTime.Now,
            Action = action,
            Detail = detail.Length > 300 ? detail[..300] : detail,
            ParNom = employe.NomComplet,
            NomDuPoste = employe.NomDuPoste
        });

    private void AjouterUnPaiement(int identifiantDuBillet, decimal montant, string modeDePaiement, string reference, bool estUnRemboursement, EmployeConnecte employe)
        => baseDeDonnees.PaiementsDesBillets.Add(new PaiementDuBillet
        {
            BilletId = identifiantDuBillet,
            DateEtHeure = DateTime.Now,
            Montant = montant,
            ModeDePaiement = modeDePaiement,
            Reference = reference.Trim(),
            EstUnRemboursement = estUnRemboursement,
            ParId = employe.Identifiant,
            ParNom = employe.NomComplet,
            NomDuPoste = employe.NomDuPoste
        });

    private string CreerUnNumeroDeBilletUnique()
    {
        string numero;
        do
            numero = $"{parametres.PrefixeDesNumerosDeBillet}{DateTime.Now:yyMMdd}-{CodeAuHasard(4)}";
        while (baseDeDonnees.Billets.Any(billet => billet.Numero == numero));
        return numero;
    }

    private string CreerUnCodeDeVerificationUnique()
    {
        string code;
        do
            code = CodeAuHasard(10);
        while (baseDeDonnees.Billets.Any(billet => billet.CodeDeVerification == code));
        return code;
    }

    private static string CodeAuHasard(int longueur)
        => new(Enumerable.Range(0, longueur).Select(_ => CaracteresSansConfusion[RandomNumberGenerator.GetInt32(CaracteresSansConfusion.Length)]).ToArray());

    private static ResultatDeVente EchecDeVente(string message) => new(false, message, []);

    private static ReductionDeFidelite CreerUneReductionDeFidelite(Billet billet, CarteDeFidelite carte, decimal prixAvantReduction)
        => new()
        {
            BilletId = billet.Id,
            NumeroDeLaCarte = carte.Numero,
            PrixAvantReduction = prixAvantReduction,
            MontantDeLaReduction = prixAvantReduction - billet.Prix
        };
}
