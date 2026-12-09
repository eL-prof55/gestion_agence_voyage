using System.Diagnostics;
using MboaTrip.Commun.Connexion;

namespace MboaTrip.Postes.Serveur;

public record EtatMesureDuServeur(EtatDuServeur? Etat, long TempsDeReponseEnMillisecondes)
{
    public bool LeServeurRepond => Etat is not null;
}

public static class ClientDeLEtatDuServeur
{
    public static async Task<EtatMesureDuServeur> MesurerLEtatDuServeurAsync()
    {
        Stopwatch chronometre = Stopwatch.StartNew();
        ReponseDuServeur<EtatDuServeur> reponse = await ClientDuServeur.LireAsync<EtatDuServeur>("api/etat");
        chronometre.Stop();
        return new EtatMesureDuServeur(reponse.EstReussie ? reponse.Resultat : null, chronometre.ElapsedMilliseconds);
    }
}
