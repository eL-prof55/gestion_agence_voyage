using System.Media;
using System.Windows.Threading;
using MboaTrip.Commun.Gps;
using MboaTrip.Commun.Roles;
using MboaTrip.Postes.Serveur;
using MboaTrip.Postes.Session;

namespace MboaTrip.Postes.Ecrans.Gps;

public record EtatDeLaSimulation(
    PointGps Position,
    double VitesseEnKmH,
    int VitesseLimiteEnKmH,
    string ZoneActuelle,
    string ProchainRadar,
    string Avertissement,
    bool EstEnExcesDeVitesse,
    double KilometresParcourus,
    double KilometresTotal,
    DateTime HeureSimulee,
    string EtatDeLEnvoi,
    bool EstArrive);

public class SimulateurDuTrajet
{
    private const double DistanceDAvertissementEnMetres = 800;
    private const int SecondesReellesEntreDeuxEnvois = 5;
    private const int SecondesReellesEntreDeuxRappelsDeVitesse = 8;
    private const int SecondesReellesEntreDeuxChangementsDAllure = 10;

    private readonly ItineraireDuVoyage itineraire;
    private readonly List<double> kilometresCumules;
    private readonly DispatcherTimer minuterie = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly Random hasard = new();
    private readonly HashSet<int> zonesDejaAnnoncees = [];
    private readonly List<PositionEnvoyee> positionsAEnvoyer = [];
    private readonly bool peutEnvoyerSaPosition;
    private double kilometresParcourus;
    private double vitesseActuelle;
    private double ecartDAllure;
    private int secondesReellesEcoulees;
    private int derniereSecondeDeRappel = -100;
    private DateTime heureSimulee;
    private string etatDeLEnvoi = "";
    private string avertissementEnCours = "";

    public SimulateurDuTrajet(ItineraireDuVoyage itineraire)
    {
        this.itineraire = itineraire;
        kilometresCumules = CalculsGeographiques.CalculerLesKilometresCumules(itineraire.Trace);
        heureSimulee = itineraire.Debut;
        peutEnvoyerSaPosition = AutorisationsDuGps.LeRoleEstDansLaListe(SessionDuPoste.Role, AutorisationsDuGps.RolesQuiEnvoientLeurPosition);
        etatDeLEnvoi = peutEnvoyerSaPosition ? "" : "Simulation à l'écran seulement (votre rôle n'envoie pas de position).";
        minuterie.Tick += async (expediteur, evenement) => await AvancerDUneSecondeAsync();
    }

    public int FacteurDAcceleration { get; set; } = 60;

    public bool EstEnCours => minuterie.IsEnabled;

    public double KilometresTotal => kilometresCumules[^1];

    public event Action<EtatDeLaSimulation>? QuandLEtatChange;

    public void Demarrer()
    {
        if (kilometresParcourus >= KilometresTotal)
            Recommencer();
        minuterie.Start();
    }

    public void MettreEnPause() => minuterie.Stop();

    public void Recommencer()
    {
        minuterie.Stop();
        kilometresParcourus = 0;
        vitesseActuelle = 0;
        heureSimulee = itineraire.Debut;
        zonesDejaAnnoncees.Clear();
        positionsAEnvoyer.Clear();
        avertissementEnCours = "";
        PublierLEtat(itineraire.Trace[0], 0, itineraire.VitesseHorsAgglomerationEnKmH, "Prêt à partir", false, false);
    }

    private async Task AvancerDUneSecondeAsync()
    {
        secondesReellesEcoulees++;
        PointGps position = CalculsGeographiques.TrouverLePointAuKilometre(itineraire.Trace, kilometresCumules, kilometresParcourus);
        (int vitesseLimite, ZoneDeVitesseAffichee? zoneActuelle) = CalculsGeographiques.TrouverLaVitesseLimite(
            position.Latitude, position.Longitude, itineraire.ZonesDeVitesse, itineraire.VitesseHorsAgglomerationEnKmH);

        if (secondesReellesEcoulees % SecondesReellesEntreDeuxChangementsDAllure == 1)
            ecartDAllure = hasard.Next(-12, 18);
        double vitesseVisee = Math.Max(20, vitesseLimite + ecartDAllure);
        vitesseActuelle += (vitesseVisee - vitesseActuelle) * 0.35;

        double secondesSimulees = FacteurDAcceleration;
        kilometresParcourus = Math.Min(KilometresTotal, kilometresParcourus + vitesseActuelle * secondesSimulees / 3600);
        heureSimulee = heureSimulee.AddSeconds(secondesSimulees);

        bool estEnExces = vitesseActuelle > vitesseLimite + itineraire.ToleranceEnKmH;
        VerifierLesAvertissements(position, vitesseLimite, estEnExces);

        positionsAEnvoyer.Add(new PositionEnvoyee(itineraire.MissionId, position.Latitude, position.Longitude, Math.Round(vitesseActuelle, 1), 8, DateTime.Now));
        if (peutEnvoyerSaPosition && secondesReellesEcoulees % SecondesReellesEntreDeuxEnvois == 0)
            await EnvoyerLesPositionsAsync();

        bool estArrive = kilometresParcourus >= KilometresTotal;
        if (estArrive)
        {
            minuterie.Stop();
            avertissementEnCours = $"Arrivé à {itineraire.Villes[^1].Nom}. Bon repos !";
            SystemSounds.Asterisk.Play();
            if (peutEnvoyerSaPosition)
                await EnvoyerLesPositionsAsync();
        }

        string zone = zoneActuelle is null ? "Hors agglomération" : $"{zoneActuelle.TypeDeZone} · {zoneActuelle.Nom}";
        PublierLEtat(position, vitesseActuelle, vitesseLimite, zone, estEnExces, estArrive);
    }

    private void VerifierLesAvertissements(PointGps position, int vitesseLimite, bool estEnExces)
    {
        var zoneQuiApproche = CalculsGeographiques.TrouverLaZoneQuiApproche(position.Latitude, position.Longitude, itineraire.ZonesDeVitesse, DistanceDAvertissementEnMetres);
        if (zoneQuiApproche is { } approche && zonesDejaAnnoncees.Add(approche.Zone.Id))
        {
            avertissementEnCours = $"⚠ {approche.Zone.TypeDeZone} « {approche.Zone.Nom} » dans {Math.Round(approche.DistanceEnMetres / 50) * 50:0} m : {approche.Zone.VitesseLimiteEnKmH} km/h";
            SystemSounds.Exclamation.Play();
            return;
        }
        if (estEnExces && secondesReellesEcoulees - derniereSecondeDeRappel >= SecondesReellesEntreDeuxRappelsDeVitesse)
        {
            derniereSecondeDeRappel = secondesReellesEcoulees;
            avertissementEnCours = $"Ralentissez : {vitesseActuelle:0} km/h pour {vitesseLimite} km/h autorisés.";
            SystemSounds.Hand.Play();
        }
        else if (!estEnExces && avertissementEnCours.StartsWith("Ralentissez"))
            avertissementEnCours = "";
    }

    private async Task EnvoyerLesPositionsAsync()
    {
        if (positionsAEnvoyer.Count == 0)
            return;
        List<PositionEnvoyee> lot = positionsAEnvoyer.ToList();
        positionsAEnvoyer.Clear();
        ReponseDuServeur<ReponseALEnvoiDesPositions> reponse = await ClientDuGps.EnvoyerDesPositionsAsync(new LotDePositions(lot));
        etatDeLEnvoi = !reponse.EstReussie
            ? $"Positions non envoyées : {reponse.Erreur}"
            : reponse.Resultat!.NombreEnregistrees > 0
                ? $"Position envoyée à l'agence à {DateTime.Now:HH:mm:ss} : le bus bouge sur la carte de l'administrateur."
                : "Simulation à l'écran seulement : l'agence n'enregistre la position que de 3 h avant à 3 h après l'heure du voyage.";
    }

    private void PublierLEtat(PointGps position, double vitesse, int vitesseLimite, string zone, bool estEnExces, bool estArrive)
    {
        RadarSurLaRoute? prochainRadar = itineraire.Radars.FirstOrDefault(radar => radar.KilometreDepuisLeDepart > kilometresParcourus);
        string texteDuProchainRadar = prochainRadar is null
            ? "Plus aucun radar sur la route"
            : $"{prochainRadar.TypeDeZone} « {prochainRadar.Nom} » dans {prochainRadar.KilometreDepuisLeDepart - kilometresParcourus:0.0} km · {prochainRadar.VitesseLimiteEnKmH} km/h";
        QuandLEtatChange?.Invoke(new EtatDeLaSimulation(position, vitesse, vitesseLimite, zone, texteDuProchainRadar, avertissementEnCours, estEnExces,
            kilometresParcourus, KilometresTotal, heureSimulee, etatDeLEnvoi, estArrive));
    }
}
