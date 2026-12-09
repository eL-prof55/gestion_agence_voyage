namespace MboaTrip.Commun.Reception;

public static class ListesDeLaReception
{
    public static readonly IReadOnlyList<string> TypesDeDemande = ["Information", "Réclamation", "Billet perdu", "Objet perdu", "Autre"];

    public static readonly IReadOnlyList<string> Priorites = ["Normale", "Urgente"];

    public static readonly IReadOnlyList<string> Statuts = ["Ouverte", "En cours", "Résolue", "Fermée"];
}
