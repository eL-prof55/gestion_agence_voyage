using MboaTrip.Commun.Securite;

namespace MboaTrip.Postes.Serveur;

public static class ClientDeLaSecurite
{
    public static Task<ReponseDuServeur<EtatDeMaDoubleAuthentification>> LireMaDoubleAuthentificationAsync()
        => ClientDuServeur.LireAsync<EtatDeMaDoubleAuthentification>("api/securite/ma-double-authentification");

    public static Task<ReponseDuServeur<PreparationDeLaDoubleAuthentification>> PreparerMaDoubleAuthentificationAsync()
        => ClientDuServeur.EnvoyerEtLireAsync<object, PreparationDeLaDoubleAuthentification>("api/securite/ma-double-authentification/preparer", new { });

    public static Task<string?> ActiverMaDoubleAuthentificationAsync(string code)
        => ClientDuServeur.EnvoyerAsync("api/securite/ma-double-authentification/activer", new DemandeDeCode(code));

    public static Task<string?> DesactiverMaDoubleAuthentificationAsync(string motDePasse, string code)
        => ClientDuServeur.EnvoyerAsync("api/securite/ma-double-authentification/desactiver", new DemandeDeDesactivation(motDePasse, code));

    public static Task<ReponseDuServeur<TableauDeLaSecurite>> LireLeTableauAsync()
        => ClientDuServeur.LireAsync<TableauDeLaSecurite>("api/securite/tableau");

    public static Task<string?> ReinitialiserLaDoubleAuthentificationAsync(int identifiantDeLEmploye)
        => ClientDuServeur.EnvoyerAsync($"api/securite/comptes/{identifiantDeLEmploye}/reinitialiser-double-authentification", new { });

    public static Task<string?> SauvegarderMaintenantAsync()
        => ClientDuServeur.EnvoyerAsync("api/securite/sauvegardes", new { });

    public static Task<string?> PreparerLaRestaurationAsync(int identifiantDeLaSauvegarde)
        => ClientDuServeur.EnvoyerAsync($"api/securite/sauvegardes/{identifiantDeLaSauvegarde}/preparer-la-restauration", new { });
}
