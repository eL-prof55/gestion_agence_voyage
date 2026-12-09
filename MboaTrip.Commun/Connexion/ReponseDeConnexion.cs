namespace MboaTrip.Commun.Connexion;

public record ReponseDeConnexion(
    bool ConnexionReussie,
    string MessageDErreur,
    string Jeton,
    DateTime JetonValableJusquA,
    int IdentifiantDeLEmploye,
    string NomComplet,
    string Role,
    IReadOnlyList<string> EspacesAutorises,
    bool DoitChangerSonMotDePasse,
    bool CodeDeDoubleAuthentificationDemande = false);
