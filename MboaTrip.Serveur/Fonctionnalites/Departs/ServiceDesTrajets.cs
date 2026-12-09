using MboaTrip.Commun.Departs;
using MboaTrip.Serveur.BaseDeDonnees;
using MboaTrip.Serveur.Fonctionnalites.ActivityTrace;
using MboaTrip.Serveur.Fonctionnalites.Securite;

namespace MboaTrip.Serveur.Fonctionnalites.Departs;

public class ServiceDesTrajets
{
    private readonly BaseDeDonneesMboaTrip baseDeDonnees;
    private readonly ServiceActivityTrace serviceActivityTrace;

    public ServiceDesTrajets(BaseDeDonneesMboaTrip baseDeDonnees, ServiceActivityTrace serviceActivityTrace)
    {
        this.baseDeDonnees = baseDeDonnees;
        this.serviceActivityTrace = serviceActivityTrace;
    }

    public List<TrajetAffiche> ListerLesTrajets(bool seulementLesTrajetsActifs)
        => baseDeDonnees.Trajets
            .Where(trajet => !seulementLesTrajetsActifs || trajet.EstActif)
            .OrderBy(trajet => trajet.VilleDeDepart)
            .ThenBy(trajet => trajet.VilleDArrivee)
            .ToList()
            .Select(TransformerEnTrajetAffiche)
            .ToList();

    public string? AjouterUnTrajet(DemandeDeTrajet demande, EmployeConnecte administrateur)
    {
        string? erreur = VerifierLaDemande(demande, null);
        if (erreur is not null)
            return erreur;

        var trajet = new Trajet();
        RemplirLeTrajet(trajet, demande);
        baseDeDonnees.Trajets.Add(trajet);
        baseDeDonnees.SaveChanges();

        serviceActivityTrace.Enregistrer(administrateur, "Trajet ajouté",
            $"{demande.VilleDeDepart} → {demande.VilleDArrivee} · {demande.TarifNormal:N0} / {demande.TarifVip:N0} FCFA");
        return null;
    }

    public string? ModifierUnTrajet(int identifiantDuTrajet, DemandeDeTrajet demande, EmployeConnecte administrateur)
    {
        Trajet? trajet = baseDeDonnees.Trajets.Find(identifiantDuTrajet);
        if (trajet is null)
            return "Trajet introuvable.";
        string? erreur = VerifierLaDemande(demande, identifiantDuTrajet);
        if (erreur is not null)
            return erreur;

        string anciensTarifs = $"{trajet.TarifNormal:N0} / {trajet.TarifVip:N0}";
        RemplirLeTrajet(trajet, demande);
        baseDeDonnees.SaveChanges();

        serviceActivityTrace.Enregistrer(administrateur, "Trajet modifié",
            $"{trajet.VilleDeDepart} → {trajet.VilleDArrivee} · tarifs {anciensTarifs} → {demande.TarifNormal:N0} / {demande.TarifVip:N0} FCFA · {(demande.EstActif ? "actif" : "désactivé")}");
        return null;
    }

    public static TrajetAffiche TransformerEnTrajetAffiche(Trajet trajet)
        => new(trajet.Id, trajet.VilleDeDepart, trajet.VilleDArrivee, trajet.DureeEstimeeEnMinutes, trajet.DistanceEnKilometres,
            trajet.TarifNormal, trajet.TarifVip, trajet.ListeDesEscales(), trajet.EstActif);

    private static void RemplirLeTrajet(Trajet trajet, DemandeDeTrajet demande)
    {
        trajet.VilleDeDepart = demande.VilleDeDepart.Trim();
        trajet.VilleDArrivee = demande.VilleDArrivee.Trim();
        trajet.DureeEstimeeEnMinutes = demande.DureeEstimeeEnMinutes;
        trajet.DistanceEnKilometres = demande.DistanceEnKilometres;
        trajet.TarifNormal = demande.TarifNormal;
        trajet.TarifVip = demande.TarifVip;
        trajet.EscalesSepareesParDesPointsVirgules = string.Join(Trajet.SeparateurDesEscales,
            demande.Escales.Select(escale => escale.Trim()).Where(escale => escale.Length > 0));
        trajet.EstActif = demande.EstActif;
    }

    private string? VerifierLaDemande(DemandeDeTrajet demande, int? trajetAIgnorer)
    {
        if (string.IsNullOrWhiteSpace(demande.VilleDeDepart) || string.IsNullOrWhiteSpace(demande.VilleDArrivee))
            return "Choisissez la ville de départ et la ville d'arrivée.";
        if (demande.VilleDeDepart.Trim() == demande.VilleDArrivee.Trim())
            return "La ville d'arrivée doit être différente de la ville de départ.";
        if (demande.DureeEstimeeEnMinutes < 15 || demande.DureeEstimeeEnMinutes > 24 * 60)
            return "La durée du trajet doit être comprise entre 15 minutes et 24 heures.";
        if (demande.TarifNormal <= 0 || demande.TarifVip < demande.TarifNormal)
            return "Le tarif normal doit être positif et le tarif VIP au moins égal au tarif normal.";
        int identifiantDuTrajetAIgnorer = trajetAIgnorer ?? 0;
        string villeDeDepart = demande.VilleDeDepart.Trim();
        string villeDArrivee = demande.VilleDArrivee.Trim();
        bool existeDeja = baseDeDonnees.Trajets.Any(trajet => trajet.Id != identifiantDuTrajetAIgnorer
            && trajet.VilleDeDepart == villeDeDepart && trajet.VilleDArrivee == villeDArrivee);
        return existeDeja ? "Ce trajet existe déjà : modifiez-le plutôt que d'en créer un second." : null;
    }
}
