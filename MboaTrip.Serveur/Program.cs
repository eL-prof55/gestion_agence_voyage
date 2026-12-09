using System.Text;
using System.Threading.RateLimiting;
using MboaTrip.Serveur.BaseDeDonnees;
using MboaTrip.Serveur.Fonctionnalites.ActivityTrace;
using MboaTrip.Serveur.Fonctionnalites.AgencyWatch;
using MboaTrip.Serveur.Fonctionnalites.Alertes;
using MboaTrip.Serveur.Fonctionnalites.Assistant;
using MboaTrip.Serveur.Fonctionnalites.Automatismes;
using MboaTrip.Serveur.Fonctionnalites.Billets;
using MboaTrip.Serveur.Fonctionnalites.BusHealth;
using MboaTrip.Serveur.Fonctionnalites.Caisses;
using MboaTrip.Serveur.Fonctionnalites.Clients;
using MboaTrip.Serveur.Fonctionnalites.Securite;
using MboaTrip.Serveur.Fonctionnalites.Comptes;
using MboaTrip.Serveur.Fonctionnalites.Connexion;
using MboaTrip.Serveur.Fonctionnalites.Crud;
using MboaTrip.Serveur.Fonctionnalites.Departs;
using MboaTrip.Serveur.Fonctionnalites.Emails;
using MboaTrip.Serveur.Fonctionnalites.Exports;
using MboaTrip.Serveur.Fonctionnalites.Fidelite;
using MboaTrip.Serveur.Fonctionnalites.Flotte;
using MboaTrip.Serveur.Fonctionnalites.Gps;
using MboaTrip.Serveur.Fonctionnalites.Personnel;
using MboaTrip.Serveur.Fonctionnalites.Planning;
using MboaTrip.Serveur.Fonctionnalites.Rapports;
using MboaTrip.Serveur.Fonctionnalites.Reparations;
using MboaTrip.Serveur.Fonctionnalites.Sauvegardes;
using MboaTrip.Serveur.Fonctionnalites.Terrain;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var constructeur = WebApplication.CreateBuilder(args);

string chaineDeConnexion = constructeur.Configuration["BaseDeDonnees:ChaineDeConnexion"] ?? "";
string cleSecreteDuJeton = constructeur.Configuration["Jeton:CleSecrete"] ?? "";
if (string.IsNullOrWhiteSpace(chaineDeConnexion))
    throw new InvalidOperationException("Configuration MySQL manquante : renseignez BaseDeDonnees:ChaineDeConnexion dans MboaTrip.Serveur/appsettings.json.");
if (string.IsNullOrWhiteSpace(cleSecreteDuJeton) || cleSecreteDuJeton.Length < 64)
    throw new InvalidOperationException("Configuration JWT invalide : renseignez Jeton:CleSecrete dans appsettings.json avec au moins 64 caractères aléatoires.");

constructeur.Services.AddDbContext<BaseDeDonneesMboaTrip>(options =>
    options.UseMySql(chaineDeConnexion, ServerVersion.AutoDetect(chaineDeConnexion)));

constructeur.Services.AddScoped<ServiceActivityTrace>();
constructeur.Services.AddScoped<ServiceDesComptes>();
constructeur.Services.AddScoped<ServiceDeConnexion>();
constructeur.Services.AddScoped<ServiceBusHealth>();
constructeur.Services.AddScoped<ServiceDesBus>();
constructeur.Services.AddSingleton<ParametresDuPlanning>();
constructeur.Services.AddScoped<ServiceSmartPlanning>();
constructeur.Services.AddScoped<ServiceDuPersonnel>();
constructeur.Services.AddSingleton<ParametresDesDeparts>();
constructeur.Services.AddScoped<ServiceDesTrajets>();
constructeur.Services.AddScoped<ServiceDesDeparts>();
constructeur.Services.AddSingleton<ServiceDesDocumentsProteges>();
constructeur.Services.AddSingleton<ParametresDesClients>();
constructeur.Services.AddScoped<ServiceDesClients>();
constructeur.Services.AddSingleton<ParametresDesBillets>();
constructeur.Services.AddScoped<ServiceDesSieges>();
constructeur.Services.AddScoped<ServiceDeLaFidelite>();
constructeur.Services.AddScoped<ServiceDeMonProfil>();
constructeur.Services.AddScoped<ServiceDesExports>();
constructeur.Services.AddScoped<ServiceDesBillets>();
constructeur.Services.AddScoped(typeof(CrudService<>));
constructeur.Services.AddScoped<ServiceDesAlertes>();
constructeur.Services.AddSingleton<ParametresDesCaisses>();
constructeur.Services.AddScoped<ServiceDesCaisses>();
constructeur.Services.AddScoped<ServiceDuTerrain>();
constructeur.Services.AddScoped<ServiceDesReparations>();
constructeur.Services.AddSingleton<ParametresDesEmails>();
constructeur.Services.AddScoped<ServiceDEnvoiDesEmails>();
constructeur.Services.AddSingleton<ParametresDesRapports>();
constructeur.Services.AddScoped<ServiceDesRapports>();
constructeur.Services.AddSingleton<ParametresDuGps>();
constructeur.Services.AddScoped<ServiceDuSuiviGps>();
constructeur.Services.AddScoped<CalculateurDeRoute>();
constructeur.Services.AddScoped<ServiceDesItineraires>();
constructeur.Services.AddScoped<ServiceAgencyWatch>();
constructeur.Services.AddSingleton<ParametresDeLAssistant>();
constructeur.Services.AddSingleton<LimiteurDeQuestions>();
constructeur.Services.AddScoped<ConstructeurDuContexte>();
constructeur.Services.AddScoped<ServiceDeLAssistantIA>();
constructeur.Services.AddHttpClient();
constructeur.Services.AddScoped<ServiceDeLaDoubleAuthentification>();
constructeur.Services.AddSingleton<ParametresDesSauvegardes>();
constructeur.Services.AddScoped<ServiceDesSauvegardes>();
constructeur.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(ControleurDeConnexion.PolitiqueDeLimiteDesConnexions, contexte =>
        RateLimitPartition.GetFixedWindowLimiter(
            contexte.Connection.RemoteIpAddress?.ToString() ?? "adresse-inconnue",
            adresse => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});
constructeur.Services.AddHostedService<PlanificateurDesTachesAutomatiques>();
constructeur.Services.AddSingleton<GenerateurDeJeton>();
constructeur.Services.AddHttpContextAccessor();
constructeur.Services.AddControllers();

constructeur.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = GenerateurDeJeton.EmetteurDuJeton,
            ValidateAudience = true,
            ValidAudience = GenerateurDeJeton.DestinataireDuJeton,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(cleSecreteDuJeton)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });
constructeur.Services.AddAuthorization();

var application = constructeur.Build();

using (var portee = application.Services.CreateScope())
{
    var baseDeDonnees = portee.ServiceProvider.GetRequiredService<BaseDeDonneesMboaTrip>();
    MiseAJourDesTables.CreerLaBaseOuLesTablesManquantes(baseDeDonnees);
    DonneesDeDepart.CreerLePremierAdministrateurSiAucunCompte(baseDeDonnees, application.Configuration);
    ReinitialisationDUnMotDePasse.AppliquerSiLeFichierExiste(baseDeDonnees, application.Environment.ContentRootPath, application.Logger);
    DonneesDeDemonstration.AjouterLaFlotteDExempleSiAucunBus(baseDeDonnees, application.Configuration);
    DonneesDeDemonstration.AjouterLePersonnelDExempleSiAucunChauffeur(baseDeDonnees, application.Configuration);
    DonneesDeDemonstration.AjouterLesTrajetsEtLesDepartsDExempleSiAucunTrajet(baseDeDonnees, application.Configuration);
    DonneesDeDemonstration.AjouterDesClientsDExempleSiAucunClient(baseDeDonnees, application.Configuration);
    DonneesDeDemonstration.AjouterLesZonesDeVitesseDExempleSiAucuneZone(baseDeDonnees, application.Configuration);
    DonneesDeDemonstration.AjouterUneSemaineDeDepartsSiAucunDepartAVenir(baseDeDonnees, application.Configuration);
    portee.ServiceProvider.GetRequiredService<ServiceDesClients>().SupprimerLesPhotosExpirees();
}

application.Use(async (contexte, suite) =>
{
    contexte.Response.Headers["X-Content-Type-Options"] = "nosniff";
    contexte.Response.Headers["X-Frame-Options"] = "DENY";
    contexte.Response.Headers["Referrer-Policy"] = "no-referrer";
    contexte.Response.Headers["Cache-Control"] = "no-store";
    await suite();
});
application.UseRateLimiter();
application.UseAuthentication();
application.UseAuthorization();
application.MapControllers();
application.MapGet("/api/sante", () => Results.Ok(new { Etat = "Serveur MboaTrip en ligne", Heure = DateTime.Now }));

application.Run();
