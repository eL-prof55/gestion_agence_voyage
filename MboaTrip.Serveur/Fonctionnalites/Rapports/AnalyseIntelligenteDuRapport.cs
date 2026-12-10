using MboaTrip.Commun.Rapports;

namespace MboaTrip.Serveur.Fonctionnalites.Rapports;

public static class AnalyseIntelligenteDuRapport
{
    private const double TauxDeRemplissageFaible = 40;
    private const double TauxDeRemplissageFort = 90;
    private const decimal PartDuCarburantJugeeElevee = 0.40m;

    public static List<string> TrouverLesPointsCles(RapportDeLActivite rapport, DonneesPourLAnalyse donnees)
    {
        var pointsCles = new List<string>
        {
            $"Encaissé : {Montant(rapport.TotalEncaisse)} pour {rapport.BilletsVendus} billet(s) vendu(s). Résultat après dépenses : {Montant(rapport.Resultat)}."
        };

        if (donnees.TotalEncaisseDeLaPeriodePrecedente > 0)
        {
            decimal evolution = (rapport.TotalEncaisse - donnees.TotalEncaisseDeLaPeriodePrecedente) / donnees.TotalEncaisseDeLaPeriodePrecedente * 100;
            string sens = evolution >= 0 ? "en hausse" : "en baisse";
            pointsCles.Add($"Recettes {sens} de {Math.Abs(evolution):0.#} % par rapport à {donnees.LibelleDeLaPeriodePrecedente} ({Montant(donnees.TotalEncaisseDeLaPeriodePrecedente)}).");
        }

        if (rapport.NombreDeDeparts > 0)
            pointsCles.Add($"{rapport.NombreDeDeparts} départ(s), remplissage moyen {rapport.TauxDeRemplissageMoyen:0.#} %"
                + (rapport.DepartsAnnules > 0 ? $", {rapport.DepartsAnnules} annulé(s)." : "."));

        LigneDeRecetteParTrajet? meilleurTrajet = rapport.RecettesParTrajet.OrderByDescending(ligne => ligne.Recette).FirstOrDefault();
        if (meilleurTrajet is not null && meilleurTrajet.Recette > 0)
            pointsCles.Add($"Trajet le plus rentable : {meilleurTrajet.Trajet} ({Montant(meilleurTrajet.Recette)}, {meilleurTrajet.TauxDeRemplissage:0.#} % de remplissage).");

        if (donnees.HeureDePointeDesVentes is int heure)
            pointsCles.Add($"Heure de pointe aux guichets : entre {heure} h et {heure + 1} h.");

        LigneDeVenteParEmploye? meilleurVendeur = rapport.VentesParEmploye.OrderByDescending(ligne => ligne.Montant).FirstOrDefault();
        if (meilleurVendeur is not null)
            pointsCles.Add($"Meilleures ventes : {meilleurVendeur.NomDeLEmploye} ({meilleurVendeur.NombreDePaiements} encaissement(s), {Montant(meilleurVendeur.Montant)}).");

        if (donnees.BusAvecLePlusDeDepenses != "")
            pointsCles.Add($"Bus le plus coûteux : {donnees.BusAvecLePlusDeDepenses} ({Montant(donnees.DepensesDuBusLePlusCouteux)} de dépenses).");

        if (rapport.SignalementsTerrain > 0)
            pointsCles.Add($"{rapport.SignalementsTerrain} problème(s) signalé(s) sur le terrain, dont {rapport.Urgences} urgence(s).");

        return pointsCles;
    }

    public static List<string> ProposerDesRecommandations(RapportDeLActivite rapport, DonneesPourLAnalyse donnees)
    {
        var recommandations = new List<string>();

        foreach (LigneDeRecetteParTrajet trajet in rapport.RecettesParTrajet.Where(ligne => ligne.NombreDeDeparts >= 2))
        {
            if (trajet.TauxDeRemplissage < TauxDeRemplissageFaible)
                recommandations.Add($"{trajet.Trajet} n'est rempli qu'à {trajet.TauxDeRemplissage:0.#} % : regrouper des départs ou utiliser un plus petit bus.");
            else if (trajet.TauxDeRemplissage > TauxDeRemplissageFort)
                recommandations.Add($"{trajet.Trajet} est presque plein ({trajet.TauxDeRemplissage:0.#} %) : ajouter un départ ou un grand porteur aux heures chargées.");
        }

        if (rapport.SommeDesEcartsDeCaisse != 0)
            recommandations.Add($"Les caisses ont un écart total de {Montant(rapport.SommeDesEcartsDeCaisse)} : vérifier les explications des caissières.");

        if (rapport.TotalEncaisse > 0 && donnees.DepensesDeCarburant > rapport.TotalEncaisse * PartDuCarburantJugeeElevee)
            recommandations.Add($"Le carburant représente {donnees.DepensesDeCarburant / rapport.TotalEncaisse * 100:0} % des recettes : contrôler la consommation des bus.");

        if (rapport.Urgences > 0)
            recommandations.Add($"Faire le point avec les équipages sur les {rapport.Urgences} urgence(s) de la période.");

        if (rapport.BilletsVendus > 0 && rapport.BilletsAnnules * 5 > rapport.BilletsVendus)
            recommandations.Add($"Beaucoup d'annulations ({rapport.BilletsAnnules}) : vérifier les motifs dans la liste des billets.");

        if (rapport.AlertesNonTraitees > 0)
            recommandations.Add($"{rapport.AlertesNonTraitees} alerte(s) attendent encore un traitement dans « Alertes ».");

        if (rapport.Resultat < 0)
            recommandations.Add("Le résultat est négatif : comparer les dépenses des bus avec les recettes de chaque trajet.");

        if (recommandations.Count == 0)
            recommandations.Add("Aucune anomalie détectée : activité normale.");

        return recommandations;
    }

    private static string Montant(decimal montant) => $"{montant:N0} FCFA";
}
