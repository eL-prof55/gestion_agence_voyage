using MboaTrip.Commun.Securite;
using MboaTrip.Serveur.BaseDeDonnees;
using MboaTrip.Serveur.Fonctionnalites.ActivityTrace;
using MboaTrip.Serveur.Fonctionnalites.Comptes;

namespace MboaTrip.Serveur.Fonctionnalites.Securite;

public class ServiceDeLaDoubleAuthentification
{
    private readonly BaseDeDonneesMboaTrip baseDeDonnees;
    private readonly ServiceDesDocumentsProteges serviceDesDocumentsProteges;
    private readonly ServiceActivityTrace serviceActivityTrace;
    private readonly IReadOnlyList<string> rolesQuiDoiventLActiver;

    public ServiceDeLaDoubleAuthentification(BaseDeDonneesMboaTrip baseDeDonnees, ServiceDesDocumentsProteges serviceDesDocumentsProteges,
        ServiceActivityTrace serviceActivityTrace, IConfiguration configuration)
    {
        this.baseDeDonnees = baseDeDonnees;
        this.serviceDesDocumentsProteges = serviceDesDocumentsProteges;
        this.serviceActivityTrace = serviceActivityTrace;
        rolesQuiDoiventLActiver = (configuration["Securite:DoubleAuthentificationObligatoirePour"] ?? "Administrateur,Comptable")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    public bool EstObligatoirePourLeRole(string role) => rolesQuiDoiventLActiver.Contains(role);

    public bool EstActiveePour(int identifiantDeLEmploye)
        => baseDeDonnees.DoublesAuthentifications.Any(reglage => reglage.EmployeId == identifiantDeLEmploye && reglage.EstActivee);

    public EtatDeMaDoubleAuthentification LireLEtat(EmployeConnecte employe)
        => new(EstActiveePour(employe.Identifiant), EstObligatoirePourLeRole(employe.Role));

    public PreparationDeLaDoubleAuthentification Preparer(EmployeConnecte employe)
    {
        Employe compte = baseDeDonnees.Employes.Find(employe.Identifiant)!;
        string secretEnBase32 = Base32.Encoder(AlgorithmeTotp.GenererUnSecret());
        DoubleAuthentification reglage = LireOuCreerLeReglage(employe.Identifiant);
        if (reglage.EstActivee)
            throw new InvalidOperationException("La double authentification est déjà activée.");
        reglage.SecretChiffre = serviceDesDocumentsProteges.ChiffrerUnTexte(secretEnBase32);
        baseDeDonnees.SaveChanges();
        return new PreparationDeLaDoubleAuthentification(secretEnBase32, AlgorithmeTotp.CreerLeLienPourLApplication(secretEnBase32, compte.Identifiant));
    }

    public string? Activer(EmployeConnecte employe, string code)
    {
        DoubleAuthentification? reglage = baseDeDonnees.DoublesAuthentifications.FirstOrDefault(d => d.EmployeId == employe.Identifiant);
        if (reglage is null || reglage.SecretChiffre == "")
            return "Affichez d'abord le QR code.";
        if (reglage.EstActivee)
            return "La double authentification est déjà activée.";
        long? pas = TrouverLePas(reglage, code);
        if (pas is null)
            return "Code incorrect. Vérifiez que l'heure du téléphone est automatique, puis tapez le code affiché maintenant.";

        reglage.EstActivee = true;
        reglage.DateDActivation = DateTime.Now;
        reglage.DernierPasUtilise = pas.Value;
        baseDeDonnees.SaveChanges();
        serviceActivityTrace.Enregistrer(employe, "Double authentification activée", "");
        return null;
    }

    public string? Desactiver(EmployeConnecte employe, DemandeDeDesactivation demande)
    {
        if (EstObligatoirePourLeRole(employe.Role))
            return "Pour votre rôle, la double authentification est obligatoire.";
        Employe compte = baseDeDonnees.Employes.Find(employe.Identifiant)!;
        if (!HachageDesMotsDePasse.LeMotDePasseEstCorrect(demande.MotDePasse, compte.EmpreinteDuMotDePasse))
            return "Mot de passe incorrect.";
        DoubleAuthentification? reglage = baseDeDonnees.DoublesAuthentifications.FirstOrDefault(d => d.EmployeId == employe.Identifiant && d.EstActivee);
        if (reglage is null)
            return "La double authentification n'est pas activée.";
        if (TrouverLePas(reglage, demande.Code) is null)
            return "Code incorrect.";

        baseDeDonnees.DoublesAuthentifications.Remove(reglage);
        baseDeDonnees.SaveChanges();
        serviceActivityTrace.Enregistrer(employe, "Double authentification désactivée", "");
        return null;
    }

    public string? ReinitialiserPourUnEmploye(int identifiantDeLEmploye, EmployeConnecte administrateur)
    {
        if (identifiantDeLEmploye == administrateur.Identifiant)
            return "Vous ne pouvez pas réinitialiser votre propre code : demandez à un autre administrateur.";
        Employe? compte = baseDeDonnees.Employes.Find(identifiantDeLEmploye);
        if (compte is null)
            return "Compte introuvable.";
        DoubleAuthentification? reglage = baseDeDonnees.DoublesAuthentifications.FirstOrDefault(d => d.EmployeId == identifiantDeLEmploye);
        if (reglage is null)
            return "Ce compte n'a pas de double authentification.";

        baseDeDonnees.DoublesAuthentifications.Remove(reglage);
        baseDeDonnees.SaveChanges();
        serviceActivityTrace.Enregistrer(administrateur, "Double authentification réinitialisée", $"{compte.NomComplet} (téléphone perdu ou changé)");
        return null;
    }

    public bool LeCodeEstValablePourLaConnexion(int identifiantDeLEmploye, string code)
    {
        DoubleAuthentification? reglage = baseDeDonnees.DoublesAuthentifications.FirstOrDefault(d => d.EmployeId == identifiantDeLEmploye && d.EstActivee);
        if (reglage is null)
            return true;
        long? pas = TrouverLePas(reglage, code);
        if (pas is null || pas.Value <= reglage.DernierPasUtilise)
            return false;
        reglage.DernierPasUtilise = pas.Value;
        return true;
    }

    private long? TrouverLePas(DoubleAuthentification reglage, string code)
    {
        byte[] secret = Base32.Decoder(serviceDesDocumentsProteges.DechiffrerUnTexte(reglage.SecretChiffre));
        return AlgorithmeTotp.TrouverLePasDuCode(secret, code, DateTimeOffset.UtcNow);
    }

    private DoubleAuthentification LireOuCreerLeReglage(int identifiantDeLEmploye)
    {
        DoubleAuthentification? reglage = baseDeDonnees.DoublesAuthentifications.FirstOrDefault(d => d.EmployeId == identifiantDeLEmploye);
        if (reglage is not null)
            return reglage;
        reglage = new DoubleAuthentification { EmployeId = identifiantDeLEmploye };
        baseDeDonnees.DoublesAuthentifications.Add(reglage);
        return reglage;
    }
}
