using MboaTrip.Commun.Billets;
using MboaTrip.Commun.Clients;
using MboaTrip.Serveur.BaseDeDonnees;
using MboaTrip.Serveur.Fonctionnalites.ActivityTrace;
using MboaTrip.Serveur.Fonctionnalites.Billets;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using Microsoft.EntityFrameworkCore;

namespace MboaTrip.Serveur.Fonctionnalites.Clients;

public class ServiceDesClients
{
    private const int NombreMaximumDeResultats = 50;
    private const string PrefixeDesCartesDeFidelite = "FID-";

    private readonly BaseDeDonneesMboaTrip baseDeDonnees;
    private readonly ServiceDesDocumentsProteges serviceDesDocumentsProteges;
    private readonly ServiceActivityTrace serviceActivityTrace;
    private readonly ParametresDesClients parametres;

    public ServiceDesClients(BaseDeDonneesMboaTrip baseDeDonnees, ServiceDesDocumentsProteges serviceDesDocumentsProteges,
        ServiceActivityTrace serviceActivityTrace, ParametresDesClients parametres)
    {
        this.baseDeDonnees = baseDeDonnees;
        this.serviceDesDocumentsProteges = serviceDesDocumentsProteges;
        this.serviceActivityTrace = serviceActivityTrace;
        this.parametres = parametres;
    }

    public List<ClientAffiche> RechercherDesClients(string texteRecherche)
    {
        string recherche = texteRecherche.Trim();
        string rechercheEnChiffres = ReglesDuClient.NormaliserLeTelephone(recherche);
        string rechercheCni = ReglesDuClient.NormaliserLeNumeroDeCni(recherche);

        IQueryable<Client> requete = baseDeDonnees.Clients;
        if (recherche.StartsWith(PrefixeDesCartesDeFidelite, StringComparison.OrdinalIgnoreCase))
        {
            string numeroDeLaCarte = recherche.ToUpperInvariant();
            List<int> clientsDeLaCarte = baseDeDonnees.CartesDeFidelite
                .Where(carte => carte.EstActive && carte.Numero == numeroDeLaCarte)
                .Select(carte => carte.ClientId)
                .ToList();
            requete = requete.Where(client => clientsDeLaCarte.Contains(client.Id));
        }
        else if (recherche.Length > 0)
            requete = requete.Where(client =>
                client.Nom.Contains(recherche)
                || client.Prenom.Contains(recherche)
                || (rechercheEnChiffres.Length >= 3 && client.Telephone.Contains(rechercheEnChiffres))
                || (rechercheCni.Length >= 3 && client.NumeroCni.Contains(rechercheCni)));

        return requete
            .OrderByDescending(client => client.DateDeDerniereModification ?? client.DateDeCreation)
            .Take(NombreMaximumDeResultats)
            .ToList()
            .Select(TransformerEnClientAffiche)
            .ToList();
    }

    public Client? TrouverLeClient(int identifiantDuClient) => baseDeDonnees.Clients.Find(identifiantDuClient);

    public ResultatDEnregistrementDuClient EnregistrerUnClient(DemandeDeClient demande, EmployeConnecte employe)
    {
        string? erreur = ReglesDuClient.VerifierLaDemande(demande) ?? VerifierLesPhotos(demande);
        if (erreur is not null)
            return Echec(erreur);

        string telephone = ReglesDuClient.NormaliserLeTelephone(demande.Telephone);
        string numeroCni = ReglesDuClient.NormaliserLeNumeroDeCni(demande.NumeroCni);
        Client? memeCni = numeroCni.Length == 0 ? null : baseDeDonnees.Clients.FirstOrDefault(client => client.NumeroCni == numeroCni);
        if (memeCni is not null)
            return new ResultatDEnregistrementDuClient(false,
                $"Ce numéro de CNI appartient déjà à {memeCni.NomComplet}. Ouvrez sa fiche au lieu de créer un doublon.",
                null, [TransformerEnClientAffiche(memeCni)]);

        if (!demande.ForcerLaCreationMalgreLesDoublons)
        {
            List<ClientAffiche> doublonsPossibles = TrouverLesDoublonsPossibles(demande, telephone);
            if (doublonsPossibles.Count > 0)
                return new ResultatDEnregistrementDuClient(false,
                    "Un client qui ressemble beaucoup existe déjà (même téléphone ou même nom). Vérifiez avant de créer.",
                    null, doublonsPossibles);
        }

        var client = new Client
        {
            DateDeCreation = DateTime.Now,
            CreeParNom = employe.NomComplet
        };
        RemplirLeClient(client, demande, telephone, numeroCni);
        baseDeDonnees.Clients.Add(client);
        baseDeDonnees.SaveChanges();

        serviceActivityTrace.Enregistrer(employe, "Nouveau client", $"{client.NomComplet} · {client.Telephone}{(client.EstVip ? " · VIP" : "")}");
        return new ResultatDEnregistrementDuClient(true, "Client enregistré.", client.Id, []);
    }

    public ResultatDEnregistrementDuClient ModifierUnClient(int identifiantDuClient, DemandeDeClient demande, EmployeConnecte employe)
    {
        Client? client = baseDeDonnees.Clients.Find(identifiantDuClient);
        if (client is null)
            return Echec("Client introuvable.");
        string? erreur = ReglesDuClient.VerifierLaDemande(demande) ?? VerifierLesPhotos(demande);
        if (erreur is not null)
            return Echec(erreur);

        string numeroCni = ReglesDuClient.NormaliserLeNumeroDeCni(demande.NumeroCni);
        Client? memeCni = numeroCni.Length == 0 ? null
            : baseDeDonnees.Clients.FirstOrDefault(autreClient => autreClient.Id != client.Id && autreClient.NumeroCni == numeroCni);
        if (memeCni is not null)
            return Echec($"Ce numéro de CNI appartient déjà à {memeCni.NomComplet}.");

        RemplirLeClient(client, demande, ReglesDuClient.NormaliserLeTelephone(demande.Telephone), numeroCni);
        client.DateDeDerniereModification = DateTime.Now;
        baseDeDonnees.SaveChanges();

        serviceActivityTrace.Enregistrer(employe, "Client modifié", client.NomComplet);
        return new ResultatDEnregistrementDuClient(true, "Fiche du client mise à jour.", client.Id, []);
    }

    public FicheClient360? LireLaFiche360(int identifiantDuClient)
    {
        Client? client = baseDeDonnees.Clients.Find(identifiantDuClient);
        if (client is null)
            return null;

        List<Billet> billets = baseDeDonnees.Billets
            .Include(billet => billet.Depart).ThenInclude(depart => depart!.Trajet)
            .Include(billet => billet.Depart).ThenInclude(depart => depart!.Mission)
            .Where(billet => billet.ClientId == client.Id)
            .OrderByDescending(billet => billet.DateDeVente)
            .ToList();
        Dictionary<int, Billet> billetsParIdentifiant = billets.ToDictionary(billet => billet.Id);
        List<int> identifiantsDesBillets = billetsParIdentifiant.Keys.ToList();
        List<PaiementDuBillet> paiements = baseDeDonnees.PaiementsDesBillets
            .Where(paiement => identifiantsDesBillets.Contains(paiement.BilletId))
            .OrderByDescending(paiement => paiement.DateEtHeure)
            .ToList();

        string Trajet(Billet billet) => $"{billet.Depart?.Trajet?.VilleDeDepart} → {billet.Depart?.Trajet?.VilleDArrivee}";
        DateTime HeureDeDepart(Billet billet) => billet.Depart?.Mission?.Debut ?? billet.DateDeVente;

        List<LigneDuClient360> voyages = billets
            .Where(billet => billet.Statut is StatutsDuBillet.Valide or StatutsDuBillet.Utilise or StatutsDuBillet.Reserve)
            .Select(billet => new LigneDuClient360(HeureDeDepart(billet), Trajet(billet),
                $"{billet.Numero} · siège {billet.NumeroDeSiege} · {billet.Classe}{(billet.RepasVip.Length > 0 ? $" · repas : {billet.RepasVip}" : "")}",
                billet.MontantDu, billet.Statut, billet.Id))
            .ToList();
        List<LigneDuClient360> lignesDePaiement = paiements
            .Select(paiement => new LigneDuClient360(paiement.DateEtHeure,
                paiement.EstUnRemboursement ? "Remboursement" : $"Paiement en {paiement.ModeDePaiement}",
                $"{billetsParIdentifiant[paiement.BilletId].Numero}{(paiement.Reference.Length > 0 ? $" · réf. {paiement.Reference}" : "")} · par {paiement.ParNom}",
                paiement.EstUnRemboursement ? -paiement.Montant : paiement.Montant, paiement.EstUnRemboursement ? "Remboursé" : "Encaissé", paiement.BilletId))
            .ToList();
        List<LigneDuClient360> annulations = billets
            .Where(billet => billet.Statut is StatutsDuBillet.Annule or StatutsDuBillet.Rembourse)
            .Select(billet => new LigneDuClient360(HeureDeDepart(billet), Trajet(billet),
                $"{billet.Numero} · {billet.MotifDAnnulation}", billet.MontantRembourse,
                billet.MontantRembourse > 0 ? $"Remboursé {billet.MontantRembourse:N0}" : billet.MontantPaye > 0 ? "À rembourser" : "Annulé", billet.Id))
            .ToList();
        List<LigneDuClient360> reservationsNonPayees = billets
            .Where(billet => billet.Statut == StatutsDuBillet.Reserve)
            .Select(billet => new LigneDuClient360(HeureDeDepart(billet), Trajet(billet),
                $"{billet.Numero} · siège {billet.NumeroDeSiege} · à payer avant {billet.Depart!.HeureDeFermetureDesReservations:dd/MM HH:mm}",
                billet.MontantDu - billet.MontantPaye, billet.StatutDePaiement, billet.Id))
            .ToList();

        decimal totalPaye = paiements.Sum(paiement => paiement.EstUnRemboursement ? -paiement.Montant : paiement.Montant);
        int nombreDeVoyages = billets.Count(billet => billet.Statut is StatutsDuBillet.Valide or StatutsDuBillet.Utilise);
        return new FicheClient360(TransformerEnClientAffiche(client), nombreDeVoyages, totalPaye, voyages, lignesDePaiement, annulations, reservationsNonPayees);
    }

    public ImageProtegee? LireUneImageDuClient(int identifiantDuClient, bool laCni, EmployeConnecte employe)
    {
        Client? client = baseDeDonnees.Clients.Find(identifiantDuClient);
        string nomDuFichier = client is null ? "" : laCni ? client.FichierDeLaCni : client.FichierDeLaPhotoVip;
        if (client is null || nomDuFichier.Length == 0)
            return null;

        byte[]? contenu = serviceDesDocumentsProteges.LireUneImage(nomDuFichier);
        if (contenu is null)
            return null;

        serviceActivityTrace.Enregistrer(employe, laCni ? "Consultation d'une CNI" : "Consultation d'une photo VIP", client.NomComplet);
        return new ImageProtegee(Convert.ToBase64String(contenu), client.DateDeSuppressionDesPhotos);
    }

    public int SupprimerLesPhotosExpirees()
    {
        List<Client> clientsConcernes = baseDeDonnees.Clients
            .Where(client => client.DateDeSuppressionDesPhotos != null && client.DateDeSuppressionDesPhotos < DateTime.Now)
            .ToList();
        foreach (Client client in clientsConcernes)
        {
            SupprimerLesPhotos(client);
            client.DateDeSuppressionDesPhotos = null;
        }
        baseDeDonnees.SaveChanges();
        return clientsConcernes.Count;
    }

    public static ClientAffiche TransformerEnClientAffiche(Client client)
        => new(client.Id, client.Nom, client.Prenom, client.Telephone, client.NumeroCni, client.DateDeNaissance, client.EstVip,
            client.BesoinsParticuliers, client.FichierDeLaCni.Length > 0, client.FichierDeLaPhotoVip.Length > 0, client.DateDeCreation);

    private List<ClientAffiche> TrouverLesDoublonsPossibles(DemandeDeClient demande, string telephone)
    {
        string nom = demande.Nom.Trim().ToUpperInvariant();
        string prenom = demande.Prenom.Trim();
        return baseDeDonnees.Clients
            .Where(client => client.Telephone == telephone
                || (client.Nom == nom && client.Prenom == prenom)
                || (demande.DateDeNaissance != null && client.Nom == nom && client.DateDeNaissance == demande.DateDeNaissance))
            .Take(5)
            .ToList()
            .Select(TransformerEnClientAffiche)
            .ToList();
    }

    private void RemplirLeClient(Client client, DemandeDeClient demande, string telephone, string numeroCni)
    {
        client.Nom = demande.Nom.Trim().ToUpperInvariant();
        client.Prenom = demande.Prenom.Trim();
        client.Telephone = telephone;
        client.NumeroCni = numeroCni;
        client.DateDeNaissance = demande.DateDeNaissance?.Date;
        client.EstVip = demande.EstVip;
        client.BesoinsParticuliers = demande.BesoinsParticuliers.Trim();

        if (!string.IsNullOrEmpty(demande.PhotoDeLaCniEnBase64))
        {
            if (client.FichierDeLaCni.Length > 0)
                serviceDesDocumentsProteges.SupprimerUneImage(client.FichierDeLaCni);
            client.FichierDeLaCni = serviceDesDocumentsProteges.EnregistrerUneImage(Convert.FromBase64String(demande.PhotoDeLaCniEnBase64));
            client.DateDeSuppressionDesPhotos = DateTime.Today.AddDays(parametres.JoursDeConservationDesPhotos);
        }
        if (!string.IsNullOrEmpty(demande.PhotoVipEnBase64))
        {
            if (client.FichierDeLaPhotoVip.Length > 0)
                serviceDesDocumentsProteges.SupprimerUneImage(client.FichierDeLaPhotoVip);
            client.FichierDeLaPhotoVip = serviceDesDocumentsProteges.EnregistrerUneImage(Convert.FromBase64String(demande.PhotoVipEnBase64));
            client.DateDeSuppressionDesPhotos = DateTime.Today.AddDays(parametres.JoursDeConservationDesPhotos);
        }
    }

    private void SupprimerLesPhotos(Client client)
    {
        if (client.FichierDeLaCni.Length > 0)
            serviceDesDocumentsProteges.SupprimerUneImage(client.FichierDeLaCni);
        if (client.FichierDeLaPhotoVip.Length > 0)
            serviceDesDocumentsProteges.SupprimerUneImage(client.FichierDeLaPhotoVip);
        client.FichierDeLaCni = "";
        client.FichierDeLaPhotoVip = "";
    }

    private static string? VerifierLesPhotos(DemandeDeClient demande)
    {
        foreach (string? photoEnBase64 in new[] { demande.PhotoDeLaCniEnBase64, demande.PhotoVipEnBase64 })
        {
            if (string.IsNullOrEmpty(photoEnBase64))
                continue;
            byte[] contenu;
            try { contenu = Convert.FromBase64String(photoEnBase64); }
            catch (FormatException) { return "Une photo envoyée est illisible."; }
            if (contenu.Length > ReglesDuClient.TailleMaximaleDUnePhotoEnOctets)
                return "Une photo est trop lourde (4 Mo au maximum).";
            if (!ServiceDesDocumentsProteges.EstUneImageAcceptee(contenu))
                return "Seules les photos JPEG ou PNG sont acceptées.";
        }
        return null;
    }

    private static ResultatDEnregistrementDuClient Echec(string message) => new(false, message, null, []);
}
