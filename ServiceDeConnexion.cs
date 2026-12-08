using MboaTrip.Commun.Comptes;
using MboaTrip.Commun.Connexion;
using MboaTrip.Commun.Roles;
using MboaTrip.Serveur.BaseDeDonnees;
using MboaTrip.Serveur.Fonctionnalites.ActivityTrace;
using MboaTrip.Serveur.Fonctionnalites.Comptes;
using MboaTrip.Serveur.Fonctionnalites.Securite;

namespace MboaTrip.Serveur.Fonctionnalites.Connexion;

public class ServiceDeConnexion
{
    private const string MessageIdentifiantsIncorrects = "Identifiant ou mot de passe incorrect.";

    private readonly BaseDeDonneesMboaTrip baseDeDonnees;
    private readonly GenerateurDeJeton generateurDeJeton;
    private readonly ServiceActivityTrace serviceActivityTrace;
    private readonly ServiceDeLaDoubleAuthentification serviceDeLaDoubleAuthentification;
    private readonly int nombreMaximumDEchecs;
    private readonly int dureeDuBlocageEnMinutes;

    public ServiceDeConnexion(BaseDeDonneesMboaTrip baseDeDonnees, GenerateurDeJeton generateurDeJeton,
        ServiceActivityTrace serviceActivityTrace, ServiceDeLaDoubleAuthentification serviceDeLaDoubleAuthentification, IConfiguration configuration)
    {
        this.serviceDeLaDoubleAuthentification = serviceDeLaDoubleAuthentification;
        this.baseDeDonnees = baseDeDonnees;
        this.generateurDeJeton = generateurDeJeton;
        this.serviceActivityTrace = serviceActivityTrace;
        nombreMaximumDEchecs = int.TryParse(configuration["Securite:NombreMaximumDEchecs"], out int echecs) ? echecs : 5;
        dureeDuBlocageEnMinutes = int.TryParse(configuration["Securite:DureeDuBlocageEnMinutes"], out int minutes) ? minutes : 15;
    }

    public ReponseDeConnexion SeConnecter(DemandeDeConnexion demande, string adresseIp)
    {
        string identifiantSaisi = demande.Identifiant.Trim().Replace(" ", "");
        Employe? employe = baseDeDonnees.Employes.FirstOrDefault(e => e.Identifiant == identifiantSaisi);

        if (employe is null)
            return Refuser(identifiantSaisi, demande.NomDuPoste, adresseIp, MessageIdentifiantsIncorrects);

        if (employe.BloqueJusquA is DateTime finDuBlocage && finDuBlocage > DateTime.Now)
            return Refuser(identifiantSaisi, demande.NomDuPoste, adresseIp,
                $"Compte bloqué après {nombreMaximumDEchecs} essais ratés. Réessayez après {finDuBlocage:HH:mm}.");

        if (!HachageDesMotsDePasse.LeMotDePasseEstCorrect(demande.MotDePasse, employe.EmpreinteDuMotDePasse))
            return CompterUnEchec(employe, identifiantSaisi, demande.NomDuPoste, adresseIp, MessageIdentifiantsIncorrects);

        if (employe.Statut == StatutsDuCompte.EnAttenteDeValidation)
            return Refuser(identifiantSaisi, demande.NomDuPoste, adresseIp, "Votre compte attend la validation de l'administrateur.");
        if (employe.Statut != StatutsDuCompte.Actif)
            return Refuser(identifiantSaisi, demande.NomDuPoste, adresseIp, "Ce compte est désactivé. Contactez l'administrateur.");

        if (serviceDeLaDoubleAuthentification.EstActiveePour(employe.Id))
        {
            if (string.IsNullOrWhiteSpace(demande.CodeDeDoubleAuthentification))
                return new ReponseDeConnexion(false, "Tapez le code à 6 chiffres affiché dans votre application d'authentification.",
                    "", DateTime.MinValue, 0, "", "", [], false, CodeDeDoubleAuthentificationDemande: true);
            if (!serviceDeLaDoubleAuthentification.LeCodeEstValablePourLaConnexion(employe.Id, demande.CodeDeDoubleAuthentification))
                return CompterUnEchec(employe, identifiantSaisi, demande.NomDuPoste, adresseIp, "Code à 6 chiffres incorrect ou déjà utilisé.") with
                {
                    CodeDeDoubleAuthentificationDemande = true
                };
        }

        employe.NombreDEchecsConsecutifs = 0;
        employe.BloqueJusquA = null;
        employe.DateDeDerniereConnexion = DateTime.Now;
        EnregistrerLaTentative(identifiantSaisi, true, demande.NomDuPoste, adresseIp);
        baseDeDonnees.SaveChanges();

        serviceActivityTrace.Enregistrer(new EmployeConnecte(employe.Id, employe.NomComplet, employe.Role, demande.NomDuPoste),
            "Connexion", $"Depuis {adresseIp}.");

        var (jeton, valableJusquA) = generateurDeJeton.CreerUnJeton(employe);
        return new ReponseDeConnexion(true, "", jeton, valableJusquA, employe.Id, employe.NomComplet, employe.Role,
            EspacesAutorisesParRole.EspacesDuRole(employe.Role), employe.DoitChangerSonMotDePasse);
    }

    public string? ChangerLeMotDePasse(EmployeConnecte employeConnecte, DemandeDeChangementDuMotDePasse demande)
    {
        Employe? employe = baseDeDonnees.Employes.Find(employeConnecte.Identifiant);
        if (employe is null)
            return "Compte introuvable.";
        if (!HachageDesMotsDePasse.LeMotDePasseEstCorrect(demande.AncienMotDePasse, employe.EmpreinteDuMotDePasse))
            return "L'ancien mot de passe est incorrect.";
        if (ReglesDuMotDePasse.TrouverLErreur(demande.NouveauMotDePasse) is string erreur)
            return erreur;
        if (demande.NouveauMotDePasse == demande.AncienMotDePasse)
            return "Le nouveau mot de passe doit être différent de l'ancien.";

        employe.EmpreinteDuMotDePasse = HachageDesMotsDePasse.CalculerLEmpreinte(demande.NouveauMotDePasse);
        employe.DoitChangerSonMotDePasse = false;
        baseDeDonnees.SaveChanges();

        serviceActivityTrace.Enregistrer(employeConnecte, "Changement du mot de passe", "");
        return null;
    }

    private ReponseDeConnexion CompterUnEchec(Employe employe, string identifiantSaisi, string nomDuPoste, string adresseIp, string message)
    {
        employe.NombreDEchecsConsecutifs++;
        if (employe.NombreDEchecsConsecutifs >= nombreMaximumDEchecs)
        {
            employe.BloqueJusquA = DateTime.Now.AddMinutes(dureeDuBlocageEnMinutes);
            employe.NombreDEchecsConsecutifs = 0;
            serviceActivityTrace.Enregistrer(new EmployeConnecte(employe.Id, employe.NomComplet, employe.Role, nomDuPoste),
                "Compte bloqué", $"{nombreMaximumDEchecs} essais faux depuis {adresseIp}.");
        }
        baseDeDonnees.SaveChanges();
        return Refuser(identifiantSaisi, nomDuPoste, adresseIp, message);
    }

    private ReponseDeConnexion Refuser(string identifiantSaisi, string nomDuPoste, string adresseIp, string message)
    {
        EnregistrerLaTentative(identifiantSaisi, false, nomDuPoste, adresseIp);
        baseDeDonnees.SaveChanges();
        return new ReponseDeConnexion(false, message, "", DateTime.MinValue, 0, "", "", [], false);
    }

    private void EnregistrerLaTentative(string identifiantSaisi, bool reussie, string nomDuPoste, string adresseIp)
        => baseDeDonnees.TentativesDeConnexion.Add(new TentativeDeConnexion
        {
            DateEtHeure = DateTime.Now,
            IdentifiantSaisi = identifiantSaisi,
            Reussie = reussie,
            NomDuPoste = nomDuPoste,
            AdresseIp = adresseIp
        });
}
