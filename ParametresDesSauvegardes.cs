namespace MboaTrip.Serveur.Fonctionnalites.Sauvegardes;

public class ParametresDesSauvegardes
{
    public ParametresDesSauvegardes(IConfiguration configuration, IWebHostEnvironment environnement)
    {
        DossierDesSauvegardes = configuration["Sauvegardes:Dossier"] is { Length: > 0 } dossier
            ? dossier
            : Path.Combine(environnement.ContentRootPath, "Sauvegardes");
        CheminDeMysqldump = configuration["Sauvegardes:CheminDeMysqldump"] ?? "";
        string heure = configuration["Sauvegardes:Heure"] ?? "23:00";
        HeureDeLaSauvegarde = TimeSpan.TryParse(heure, out TimeSpan heureLue) ? heureLue : new TimeSpan(23, 0, 0);
        JoursDeConservation = Math.Max(3, configuration.GetValue("Sauvegardes:JoursDeConservation", 30));
        SauvegardeAutomatiqueActive = configuration.GetValue("Sauvegardes:Automatique", true);
    }

    public string DossierDesSauvegardes { get; }
    public string CheminDeMysqldump { get; }
    public TimeSpan HeureDeLaSauvegarde { get; }
    public int JoursDeConservation { get; }
    public bool SauvegardeAutomatiqueActive { get; }
}
