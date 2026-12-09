using MboaTrip.Commun.Comptes;
using MboaTrip.Serveur.BaseDeDonnees;
using MboaTrip.Serveur.Fonctionnalites.ActivityTrace;
using MboaTrip.Serveur.Fonctionnalites.Securite;

namespace MboaTrip.Serveur.Fonctionnalites.Comptes;

public class ServiceDeMonProfil
{
    private readonly BaseDeDonneesMboaTrip baseDeDonnees;
    private readonly ServiceActivityTrace serviceActivityTrace;

    public ServiceDeMonProfil(BaseDeDonneesMboaTrip baseDeDonnees, ServiceActivityTrace serviceActivityTrace)
    {
        this.baseDeDonnees = baseDeDonnees;
        this.serviceActivityTrace = serviceActivityTrace;
    }

    public MonProfil? LireMonProfil(int identifiantDeLEmploye)
    {
        Employe? employe = baseDeDonnees.Employes.Find(identifiantDeLEmploye);
        if (employe is null)
            return null;

        bool laDoubleAuthentificationEstActivee = baseDeDonnees.DoublesAuthentifications
            .Any(doubleAuthentification => doubleAuthentification.EmployeId == identifiantDeLEmploye && doubleAuthentification.EstActivee);

        return new MonProfil(employe.Identifiant, employe.NomComplet, employe.Role, employe.Telephone, employe.NumeroDuPermis,
            employe.DateDeCreation, employe.DateDeDerniereConnexion, laDoubleAuthentificationEstActivee);
    }

    public string? ModifierMonTelephone(EmployeConnecte employeConnecte, string nouveauTelephone)
    {
        string? erreur = ReglesDuTelephone.VerifierLeTelephone(nouveauTelephone);
        if (erreur is not null)
            return erreur;

        Employe? employe = baseDeDonnees.Employes.Find(employeConnecte.Identifiant);
        if (employe is null)
            return "Compte introuvable.";

        string ancienTelephone = employe.Telephone;
        employe.Telephone = ReglesDuTelephone.GarderLesChiffres(nouveauTelephone);
        baseDeDonnees.SaveChanges();
        serviceActivityTrace.Enregistrer(employeConnecte, "Téléphone modifié", $"{ancienTelephone} → {employe.Telephone}");
        return null;
    }
}
