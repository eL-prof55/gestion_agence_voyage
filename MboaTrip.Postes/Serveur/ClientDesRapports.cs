using System.Globalization;
using MboaTrip.Commun.Rapports;

namespace MboaTrip.Postes.Serveur;

public static class ClientDesRapports
{
    public static Task<ReponseDuServeur<RapportDeLActivite>> LireUnApercuAsync(string typeDeRapport, DateTime debut, DateTime fin)
        => ClientDuServeur.LireAsync<RapportDeLActivite>(
            $"api/rapports/apercu?type={Uri.EscapeDataString(typeDeRapport)}&debut={FormatDeDate(debut)}&fin={FormatDeDate(fin)}");

    public static Task<ReponseDuServeur<RapportGenereAffiche>> GenererUnRapportAsync(DemandeDeRapport demande)
        => ClientDuServeur.EnvoyerEtLireAsync<DemandeDeRapport, RapportGenereAffiche>("api/rapports/generer", demande);

    public static Task<ReponseDuServeur<List<RapportGenereAffiche>>> ListerLesRapportsGeneresAsync()
        => ClientDuServeur.LireAsync<List<RapportGenereAffiche>>("api/rapports/historique");

    public static Task<ReponseDuServeur<DocumentPdf>> LireLePdfAsync(int identifiantDuRapport)
        => ClientDuServeur.LireAsync<DocumentPdf>($"api/rapports/{identifiantDuRapport}/pdf");

    public static Task<ReponseDuServeur<EtatDeLEnvoiDesEmails>> LireLEtatDesEmailsAsync()
        => ClientDuServeur.LireAsync<EtatDeLEnvoiDesEmails>("api/rapports/etat-des-emails");

    public static Task<ReponseDuServeur<List<RegleDeSurveillance>>> ListerLesReglesAgencyWatchAsync()
        => ClientDuServeur.LireAsync<List<RegleDeSurveillance>>("api/agency-watch/regles");

    public static Task<ReponseDuServeur<ResultatDeLaSurveillance>> LancerAgencyWatchAsync()
        => ClientDuServeur.EnvoyerEtLireAsync<object, ResultatDeLaSurveillance>("api/agency-watch/lancer", new { });

    private static string FormatDeDate(DateTime date) => date.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
}
