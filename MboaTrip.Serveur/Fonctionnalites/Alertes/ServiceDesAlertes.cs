using MboaTrip.Commun.Alertes;
using MboaTrip.Serveur.BaseDeDonnees;
using MboaTrip.Serveur.Fonctionnalites.ActivityTrace;
using MboaTrip.Serveur.Fonctionnalites.Securite;

namespace MboaTrip.Serveur.Fonctionnalites.Alertes;

public class ServiceDesAlertes
{
    private readonly BaseDeDonneesMboaTrip baseDeDonnees;
    private readonly ServiceActivityTrace serviceActivityTrace;

    public ServiceDesAlertes(BaseDeDonneesMboaTrip baseDeDonnees, ServiceActivityTrace serviceActivityTrace)
    {
        this.baseDeDonnees = baseDeDonnees;
        this.serviceActivityTrace = serviceActivityTrace;
    }

    public bool LeverUneAlerte(string niveau, string categorie, string titre, string message, string cleDUnicite = "")
    {
        if (cleDUnicite != "" && baseDeDonnees.AlertesDeLAgence.Any(alerte => alerte.CleDUnicite == cleDUnicite))
            return false;

        baseDeDonnees.AlertesDeLAgence.Add(new AlerteDeLAgence
        {
            DateEtHeure = DateTime.Now,
            Niveau = niveau,
            Categorie = categorie,
            Titre = Couper(titre, 150),
            Message = Couper(message, 1000),
            CleDUnicite = Couper(cleDUnicite, 120)
        });
        baseDeDonnees.SaveChanges();
        return true;
    }

    public List<AlerteDeLAgenceAffichee> ListerLesAlertes(bool seulementLesNonTraitees, int nombreMaximum)
        => baseDeDonnees.AlertesDeLAgence
            .Where(alerte => !seulementLesNonTraitees || !alerte.EstTraitee)
            .OrderByDescending(alerte => alerte.DateEtHeure)
            .Take(nombreMaximum)
            .Select(alerte => new AlerteDeLAgenceAffichee(alerte.Id, alerte.DateEtHeure, alerte.Niveau, alerte.Categorie,
                alerte.Titre, alerte.Message, alerte.EstTraitee, alerte.TraiteeParNom, alerte.DateDeTraitement))
            .ToList();

    public int CompterLesAlertesNonTraitees() => baseDeDonnees.AlertesDeLAgence.Count(alerte => !alerte.EstTraitee);

    public string? MarquerCommeTraitee(int identifiantDeLAlerte, EmployeConnecte employe)
    {
        AlerteDeLAgence? alerte = baseDeDonnees.AlertesDeLAgence.Find(identifiantDeLAlerte);
        if (alerte is null)
            return "Alerte introuvable.";
        if (alerte.EstTraitee)
            return "Cette alerte est déjà traitée.";

        alerte.EstTraitee = true;
        alerte.TraiteeParNom = employe.NomComplet;
        alerte.DateDeTraitement = DateTime.Now;
        baseDeDonnees.SaveChanges();
        serviceActivityTrace.Enregistrer(employe, "Alerte traitée", alerte.Titre);
        return null;
    }

    private static string Couper(string texte, int longueurMaximum) => texte.Length > longueurMaximum ? texte[..longueurMaximum] : texte;
}
