using MboaTrip.Commun.Billets;
using MboaTrip.Commun.Fidelite;
using MboaTrip.Commun.Roles;
using MboaTrip.Serveur.BaseDeDonnees;
using MboaTrip.Serveur.Fonctionnalites.ActivityTrace;
using MboaTrip.Serveur.Fonctionnalites.Clients;
using MboaTrip.Serveur.Fonctionnalites.Securite;

namespace MboaTrip.Serveur.Fonctionnalites.Fidelite;

public class ServiceDeLaFidelite
{
    private readonly BaseDeDonneesMboaTrip baseDeDonnees;
    private readonly ServiceActivityTrace serviceActivityTrace;

    public ServiceDeLaFidelite(BaseDeDonneesMboaTrip baseDeDonnees, ServiceActivityTrace serviceActivityTrace)
    {
        this.baseDeDonnees = baseDeDonnees;
        this.serviceActivityTrace = serviceActivityTrace;
    }

    public int CompterLesVoyagesDuClient(int identifiantDuClient)
        => baseDeDonnees.Billets.Count(billet => billet.ClientId == identifiantDuClient
            && (billet.Statut == StatutsDuBillet.Valide || billet.Statut == StatutsDuBillet.Utilise));

    public Dictionary<int, int> CompterLesVoyagesDesClients(List<int> identifiantsDesClients)
        => baseDeDonnees.Billets
            .Where(billet => identifiantsDesClients.Contains(billet.ClientId)
                && (billet.Statut == StatutsDuBillet.Valide || billet.Statut == StatutsDuBillet.Utilise))
            .GroupBy(billet => billet.ClientId)
            .Select(groupe => new { ClientId = groupe.Key, NombreDeVoyages = groupe.Count() })
            .ToList()
            .ToDictionary(ligne => ligne.ClientId, ligne => ligne.NombreDeVoyages);

    public CarteDeFidelite? TrouverLaCarteActive(int identifiantDuClient)
        => baseDeDonnees.CartesDeFidelite.FirstOrDefault(carte => carte.ClientId == identifiantDuClient && carte.EstActive);

    public FideliteDuClient? LireLaFideliteDuClient(int identifiantDuClient)
    {
        if (baseDeDonnees.Clients.Find(identifiantDuClient) is null)
            return null;
        CarteDeFidelite? carte = TrouverLaCarteActive(identifiantDuClient);
        int nombreDeVoyages = CompterLesVoyagesDuClient(identifiantDuClient);
        return new FideliteDuClient(identifiantDuClient, carte is not null, carte?.Numero ?? "", carte?.DateDeDelivrance,
            nombreDeVoyages, carte is null && nombreDeVoyages >= ReglesDeLaFidelite.NombreDeVoyagesPourDevenirFidele);
    }

    public string? DelivrerLaCarte(int identifiantDuClient, EmployeConnecte employe)
    {
        Client? client = baseDeDonnees.Clients.Find(identifiantDuClient);
        if (client is null)
            return "Client introuvable.";
        if (TrouverLaCarteActive(identifiantDuClient) is not null)
            return "Ce client a déjà une carte de fidélité.";

        int nombreDeVoyages = CompterLesVoyagesDuClient(identifiantDuClient);
        if (nombreDeVoyages < ReglesDeLaFidelite.NombreDeVoyagesPourDevenirFidele && employe.Role != NomsDesRoles.Administrateur)
            return $"La carte se donne à partir de {ReglesDeLaFidelite.NombreDeVoyagesPourDevenirFidele} voyages. Ce client en a {nombreDeVoyages}. Seul l'administrateur peut faire une exception.";

        var carte = new CarteDeFidelite
        {
            ClientId = identifiantDuClient,
            Numero = $"FID-{DateTime.Now:yyyy}-{identifiantDuClient:00000}",
            DateDeDelivrance = DateTime.Now,
            DelivreeParNom = employe.NomComplet,
            EstActive = true
        };
        baseDeDonnees.CartesDeFidelite.Add(carte);
        baseDeDonnees.SaveChanges();
        serviceActivityTrace.Enregistrer(employe, "Carte de fidélité", $"{carte.Numero} · {client.NomComplet}");
        return null;
    }

    public string? RetirerLaCarte(int identifiantDuClient, EmployeConnecte employe)
    {
        CarteDeFidelite? carte = TrouverLaCarteActive(identifiantDuClient);
        if (carte is null)
            return "Ce client n'a pas de carte de fidélité active.";
        carte.EstActive = false;
        baseDeDonnees.SaveChanges();
        serviceActivityTrace.Enregistrer(employe, "Carte de fidélité retirée", carte.Numero);
        return null;
    }

    public List<int> ListerLesBilletsAvecReduction(List<int> identifiantsDesBillets)
        => baseDeDonnees.ReductionsDeFidelite
            .Where(reduction => identifiantsDesBillets.Contains(reduction.BilletId))
            .Select(reduction => reduction.BilletId)
            .ToList();
}
