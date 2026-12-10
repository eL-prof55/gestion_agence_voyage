using MboaTrip.Commun.Connexion;

namespace MboaTrip.Postes.Session;

public static class SessionDuPoste
{
    private static ReponseDeConnexion? connexionEnCours;

    public static bool EstOuverte => connexionEnCours is not null && connexionEnCours.JetonValableJusquA > DateTime.Now;
    public static string Jeton => connexionEnCours?.Jeton ?? "";
    public static string NomComplet => connexionEnCours?.NomComplet ?? "";
    public static string Role => connexionEnCours?.Role ?? "";
    public static IReadOnlyList<string> EspacesAutorises => connexionEnCours?.EspacesAutorises ?? [];

    public static void Ouvrir(ReponseDeConnexion reponseDeConnexion) => connexionEnCours = reponseDeConnexion;

    public static void Fermer() => connexionEnCours = null;
}
