using MboaTrip.Commun.ActivityTrace;
using MboaTrip.Serveur.BaseDeDonnees;
using MboaTrip.Serveur.Fonctionnalites.Securite;

namespace MboaTrip.Serveur.Fonctionnalites.ActivityTrace;

public class ServiceActivityTrace
{
    private readonly BaseDeDonneesMboaTrip baseDeDonnees;

    public ServiceActivityTrace(BaseDeDonneesMboaTrip baseDeDonnees) => this.baseDeDonnees = baseDeDonnees;

    public void Enregistrer(EmployeConnecte employe, string action, string detail)
    {
        baseDeDonnees.OperationsTracees.Add(new OperationTracee
        {
            DateEtHeure = DateTime.Now,
            IdentifiantDeLEmploye = employe.Identifiant,
            NomDeLEmploye = employe.NomComplet,
            Role = employe.Role,
            NomDuPoste = employe.NomDuPoste,
            Action = action,
            Detail = detail.Length > 500 ? detail[..500] : detail
        });
        baseDeDonnees.SaveChanges();
    }

    public List<LigneDeTrace> LireLesDernieresOperations(int nombreMaximum)
        => baseDeDonnees.OperationsTracees
            .OrderByDescending(operation => operation.DateEtHeure)
            .Take(nombreMaximum)
            .Select(operation => new LigneDeTrace(operation.DateEtHeure, operation.NomDeLEmploye, operation.Role,
                operation.NomDuPoste, operation.Action, operation.Detail))
            .ToList();
}
