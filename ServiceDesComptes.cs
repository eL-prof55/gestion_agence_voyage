using MboaTrip.Commun.Comptes;
using MboaTrip.Commun.Connexion;
using MboaTrip.Commun.Roles;
using MboaTrip.Serveur.BaseDeDonnees;
using MboaTrip.Serveur.Fonctionnalites.ActivityTrace;
using MboaTrip.Serveur.Fonctionnalites.Securite;

namespace MboaTrip.Serveur.Fonctionnalites.Comptes;

public class ServiceDesComptes
{
    private readonly BaseDeDonneesMboaTrip baseDeDonnees;
    private readonly ServiceActivityTrace serviceActivityTrace;

    public ServiceDesComptes(BaseDeDonneesMboaTrip baseDeDonnees, ServiceActivityTrace serviceActivityTrace)
    {
        this.baseDeDonnees = baseDeDonnees;
        this.serviceActivityTrace = serviceActivityTrace;
    }

    public string? EnregistrerUneDemandeDeCompte(DemandeDeCompte demande, string nomDuPoste)
    {
        string? erreur = VerifierLaDemande(demande);
        if (erreur is not null)
            return erreur;

        baseDeDonnees.Employes.Add(new Employe
        {
            Identifiant = demande.Telephone.Trim(),
            Nom = demande.Nom.Trim().ToUpperInvariant(),
            Prenom = demande.Prenom.Trim(),
            Telephone = demande.Telephone.Trim(),
            Role = demande.RoleDemande,
            Statut = StatutsDuCompte.EnAttenteDeValidation,
            NumeroDuPermis = demande.NumeroDuPermis.Trim(),
            EmpreinteDuMotDePasse = HachageDesMotsDePasse.CalculerLEmpreinte(demande.MotDePasse),
            DateDeCreation = DateTime.Now
        });
        baseDeDonnees.SaveChanges();

        serviceActivityTrace.Enregistrer(new EmployeConnecte(0, $"{demande.Prenom} {demande.Nom}", demande.RoleDemande, nomDuPoste),
            "Demande de compte", $"Compte {demande.RoleDemande} demandé pour le {demande.Telephone}, en attente de l'administrateur.");
        return null;
    }

    public string? CreerUnCompteParLAdministrateur(DemandeDeCompte demande, EmployeConnecte administrateur)
    {
        string? erreur = VerifierLaDemande(demande);
        if (erreur is not null)
            return erreur;

        baseDeDonnees.Employes.Add(new Employe
        {
            Identifiant = demande.Telephone.Trim(),
            Nom = demande.Nom.Trim().ToUpperInvariant(),
            Prenom = demande.Prenom.Trim(),
            Telephone = demande.Telephone.Trim(),
            Role = demande.RoleDemande,
            Statut = StatutsDuCompte.Actif,
            NumeroDuPermis = demande.NumeroDuPermis.Trim(),
            EmpreinteDuMotDePasse = HachageDesMotsDePasse.CalculerLEmpreinte(demande.MotDePasse),
            DoitChangerSonMotDePasse = true,
            DateDeCreation = DateTime.Now,
            ValideParLAdministrateurId = administrateur.Identifiant
        });
        baseDeDonnees.SaveChanges();

        serviceActivityTrace.Enregistrer(administrateur, "Création de compte", $"{demande.RoleDemande} {demande.Prenom} {demande.Nom} ({demande.Telephone}).");
        return null;
    }

    public List<CompteAffiche> ListerLesComptes(string? statutRecherche)
        => baseDeDonnees.Employes
            .Where(employe => statutRecherche == null || employe.Statut == statutRecherche)
            .OrderByDescending(employe => employe.DateDeCreation)
            .ToList()
            .Select(employe => new CompteAffiche(employe.Id, employe.NomComplet, employe.Telephone, employe.Role, employe.Statut, employe.DateDeCreation))
            .ToList();

    public string? ValiderUnCompte(int identifiantDuCompte, EmployeConnecte administrateur)
    {
        Employe? employe = baseDeDonnees.Employes.Find(identifiantDuCompte);
        if (employe is null)
            return "Compte introuvable.";
        if (employe.Statut != StatutsDuCompte.EnAttenteDeValidation)
            return "Ce compte n'est pas en attente de validation.";

        employe.Statut = StatutsDuCompte.Actif;
        employe.ValideParLAdministrateurId = administrateur.Identifiant;
        baseDeDonnees.SaveChanges();

        serviceActivityTrace.Enregistrer(administrateur, "Validation de compte", $"{employe.Role} {employe.NomComplet} peut maintenant se connecter.");
        return null;
    }

    public string? DesactiverUnCompte(int identifiantDuCompte, EmployeConnecte administrateur)
    {
        Employe? employe = baseDeDonnees.Employes.Find(identifiantDuCompte);
        if (employe is null)
            return "Compte introuvable.";
        if (employe.Id == administrateur.Identifiant)
            return "Vous ne pouvez pas désactiver votre propre compte.";

        employe.Statut = StatutsDuCompte.Desactive;
        baseDeDonnees.SaveChanges();

        serviceActivityTrace.Enregistrer(administrateur, "Désactivation de compte", $"{employe.Role} {employe.NomComplet}.");
        return null;
    }

    public string? ReactiverUnCompte(int identifiantDuCompte, EmployeConnecte administrateur)
    {
        Employe? employe = baseDeDonnees.Employes.Find(identifiantDuCompte);
        if (employe is null)
            return "Compte introuvable.";
        if (employe.Statut != StatutsDuCompte.Desactive)
            return "Ce compte n'est pas désactivé.";

        employe.Statut = StatutsDuCompte.Actif;
        employe.NombreDEchecsConsecutifs = 0;
        employe.BloqueJusquA = null;
        baseDeDonnees.SaveChanges();

        serviceActivityTrace.Enregistrer(administrateur, "Réactivation de compte", $"{employe.Role} {employe.NomComplet}.");
        return null;
    }

    public string? ReinitialiserLeMotDePasse(int identifiantDuCompte, string motDePasseTemporaire, EmployeConnecte administrateur)
    {
        Employe? employe = baseDeDonnees.Employes.Find(identifiantDuCompte);
        if (employe is null)
            return "Compte introuvable.";
        if (employe.Id == administrateur.Identifiant)
            return "Pour votre propre compte, utilisez « Changer mon mot de passe ».";
        if (ReglesDuMotDePasse.TrouverLErreur(motDePasseTemporaire) is string erreurDuMotDePasse)
            return erreurDuMotDePasse;

        employe.EmpreinteDuMotDePasse = HachageDesMotsDePasse.CalculerLEmpreinte(motDePasseTemporaire);
        employe.DoitChangerSonMotDePasse = true;
        employe.NombreDEchecsConsecutifs = 0;
        employe.BloqueJusquA = null;
        baseDeDonnees.SaveChanges();

        serviceActivityTrace.Enregistrer(administrateur, "Réinitialisation du mot de passe", $"{employe.Role} {employe.NomComplet} devra choisir un nouveau mot de passe.");
        return null;
    }

    private string? VerifierLaDemande(DemandeDeCompte demande)
    {
        if (demande.Nom.Trim().Length < 2 || demande.Prenom.Trim().Length < 2)
            return "Le nom et le prénom sont obligatoires.";
        if (demande.Telephone.Trim().Length != 9 || !demande.Telephone.Trim().All(char.IsDigit))
            return "Le téléphone doit contenir 9 chiffres (ex. 6XXXXXXXX).";
        if (!NomsDesRoles.EstUnRoleConnu(demande.RoleDemande))
            return "Rôle inconnu.";
        if (demande.RoleDemande == NomsDesRoles.Chauffeur && demande.NumeroDuPermis.Trim().Length == 0)
            return "Le numéro de permis est obligatoire pour un chauffeur.";
        if (ReglesDuMotDePasse.TrouverLErreur(demande.MotDePasse) is string erreurDuMotDePasse)
            return erreurDuMotDePasse;
        if (baseDeDonnees.Employes.Any(employe => employe.Identifiant == demande.Telephone.Trim()))
            return "Un compte existe déjà avec ce numéro de téléphone.";
        return null;
    }
}
