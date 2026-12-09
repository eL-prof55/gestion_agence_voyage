using MboaTrip.Commun.Comptes;

namespace MboaTrip.Postes.Serveur;

public static class ClientDeMonProfil
{
    public static Task<ReponseDuServeur<MonProfil>> LireMonProfilAsync()
        => ClientDuServeur.LireAsync<MonProfil>("api/mon-profil");

    public static Task<string?> ModifierMonTelephoneAsync(string nouveauTelephone)
        => ClientDuServeur.EnvoyerAsync("api/mon-profil/telephone", new DemandeDeModificationDuTelephone(nouveauTelephone));
}
