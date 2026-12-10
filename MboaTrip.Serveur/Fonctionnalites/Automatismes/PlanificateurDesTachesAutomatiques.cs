using MboaTrip.Commun.Rapports;
using MboaTrip.Commun.Roles;
using MboaTrip.Serveur.Fonctionnalites.AgencyWatch;
using MboaTrip.Serveur.Fonctionnalites.Gps;
using MboaTrip.Serveur.Fonctionnalites.Rapports;
using MboaTrip.Serveur.Fonctionnalites.Sauvegardes;

namespace MboaTrip.Serveur.Fonctionnalites.Automatismes;

public class PlanificateurDesTachesAutomatiques : BackgroundService
{
    private readonly IServiceScopeFactory fabriqueDePortees;
    private readonly ParametresDesRapports parametres;
    private readonly ParametresDesSauvegardes parametresDesSauvegardes;
    private readonly ILogger<PlanificateurDesTachesAutomatiques> journal;
    private DateTime dateDuDernierNettoyageGps = DateTime.MinValue;

    public PlanificateurDesTachesAutomatiques(IServiceScopeFactory fabriqueDePortees, ParametresDesRapports parametres,
        ParametresDesSauvegardes parametresDesSauvegardes, ILogger<PlanificateurDesTachesAutomatiques> journal)
    {
        this.parametresDesSauvegardes = parametresDesSauvegardes;
        this.fabriqueDePortees = fabriqueDePortees;
        this.parametres = parametres;
        this.journal = journal;
    }

    protected override async Task ExecuteAsync(CancellationToken jetonDArret)
    {
        using var minuterie = new PeriodicTimer(TimeSpan.FromMinutes(parametres.MinutesEntreDeuxVerifications));
        do
        {
            try
            {
                await ExecuterLesTachesAsync();
            }
            catch (Exception erreur)
            {
                journal.LogError(erreur, "Erreur pendant les tâches automatiques (Agency Watch ou rapports).");
            }
        }
        while (await minuterie.WaitForNextTickAsync(jetonDArret));
    }

    private async Task ExecuterLesTachesAsync()
    {
        using IServiceScope portee = fabriqueDePortees.CreateScope();

        if (parametres.AgencyWatchAutomatique)
        {
            ResultatDeLaSurveillance resultat = portee.ServiceProvider.GetRequiredService<ServiceAgencyWatch>().Surveiller();
            if (resultat.NouvellesAlertes > 0)
                journal.LogInformation("Agency Watch : {Nombre} nouvelle(s) alerte(s).", resultat.NouvellesAlertes);
        }

        await SauvegarderSiCEstLHeureAsync(portee);
        NettoyerLesPositionsGpsUneFoisParJour(portee);

        if (!parametres.EnvoiAutomatiqueActive || DateTime.Now.TimeOfDay < parametres.HeureDuRapportJournalier)
            return;

        var serviceDesRapports = portee.ServiceProvider.GetRequiredService<ServiceDesRapports>();
        DateTime aujourdhui = DateTime.Today;
        if (!serviceDesRapports.LeRapportExisteDeja(TypesDeRapport.Journalier, aujourdhui))
            await GenererAsync(serviceDesRapports, new DemandeDeRapport(TypesDeRapport.Journalier, aujourdhui, aujourdhui.AddDays(1), EnvoyerParEmail: true));

        if (aujourdhui.Day == 1)
        {
            DateTime debutDuMoisPrecedent = aujourdhui.AddMonths(-1);
            if (!serviceDesRapports.LeRapportExisteDeja(TypesDeRapport.Mensuel, debutDuMoisPrecedent))
                await GenererAsync(serviceDesRapports, new DemandeDeRapport(TypesDeRapport.Mensuel, debutDuMoisPrecedent, aujourdhui, EnvoyerParEmail: true));
        }
    }

    private async Task SauvegarderSiCEstLHeureAsync(IServiceScope portee)
    {
        if (!parametresDesSauvegardes.SauvegardeAutomatiqueActive || DateTime.Now.TimeOfDay < parametresDesSauvegardes.HeureDeLaSauvegarde)
            return;
        var serviceDesSauvegardes = portee.ServiceProvider.GetRequiredService<ServiceDesSauvegardes>();
        if (serviceDesSauvegardes.UneSauvegardeAutomatiqueAEteTenteeDepuis(DateTime.Today))
            return;
        string? erreur = await serviceDesSauvegardes.FaireUneSauvegardeAsync(ServiceDesSauvegardes.DeclencheurAutomatique);
        if (erreur is null)
            journal.LogInformation("Sauvegarde automatique réussie.");
        else
            journal.LogWarning("Sauvegarde automatique échouée : {Erreur}", erreur);
    }

    private void NettoyerLesPositionsGpsUneFoisParJour(IServiceScope portee)
    {
        if (dateDuDernierNettoyageGps == DateTime.Today)
            return;
        dateDuDernierNettoyageGps = DateTime.Today;
        int nombreSupprime = portee.ServiceProvider.GetRequiredService<ServiceDuSuiviGps>().SupprimerLesPositionsAnciennes();
        if (nombreSupprime > 0)
            journal.LogInformation("{Nombre} anciennes positions GPS supprimées.", nombreSupprime);
    }

    private async Task GenererAsync(ServiceDesRapports serviceDesRapports, DemandeDeRapport demande)
    {
        (string? erreur, RapportGenereAffiche? rapport) =
            await serviceDesRapports.GenererEtEnregistrerAsync(demande, ServiceDesRapports.GenerePourLeProgrammeAutomatique, null);
        if (erreur is not null)
            journal.LogWarning("Rapport {Type} non généré : {Erreur}", demande.TypeDeRapport, erreur);
        else if (rapport!.ErreurDEnvoi != "")
            journal.LogWarning("Rapport {Type} généré mais pas envoyé : {Erreur}", demande.TypeDeRapport, rapport.ErreurDEnvoi);
        else
            journal.LogInformation("Rapport {Type} {Debut:dd/MM/yyyy} généré et envoyé.", demande.TypeDeRapport, demande.Debut);
    }
}
