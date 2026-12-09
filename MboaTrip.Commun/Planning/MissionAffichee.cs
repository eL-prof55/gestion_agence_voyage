namespace MboaTrip.Commun.Planning;

public record MissionAffichee(
    int Identifiant,
    string VilleDeDepart,
    string VilleDArrivee,
    DateTime Debut,
    DateTime FinPrevue,
    int BusId,
    string NumeroInterneDuBus,
    string TypeDeBus,
    int ChauffeurId,
    string NomDuChauffeur,
    int? HotesseId,
    string NomDeLHotesse,
    string Statut,
    int? Note,
    string Commentaire)
{
    public string Trajet => $"{VilleDeDepart} → {VilleDArrivee}";
}
