using MboaTrip.Commun.Assistant;

namespace MboaTrip.Postes.Serveur;

public static class ClientDeLAssistant
{
    public static Task<ReponseDuServeur<EtatDeLAssistant>> LireLEtatAsync()
        => ClientDuServeur.LireAsync<EtatDeLAssistant>("api/assistant/etat");

    public static Task<ReponseDuServeur<ReponseDeLAssistant>> PoserUneQuestionAsync(DemandeALAssistant demande)
        => ClientDuServeur.EnvoyerEtLireAsync<DemandeALAssistant, ReponseDeLAssistant>("api/assistant/question", demande);
}
