namespace MboaTrip.Commun.Securite;

public record EtatDeMaDoubleAuthentification(bool EstActivee, bool EstObligatoirePourMonRole);

public record PreparationDeLaDoubleAuthentification(string SecretEnBase32, string LienPourLApplication);

public record DemandeDeCode(string Code);

public record DemandeDeDesactivation(string MotDePasse, string Code);

public record SauvegardeAffichee(int Identifiant, DateTime DateEtHeure, string NomDuFichier, long TailleEnOctets, string Declencheur, bool EstReussie, string Erreur);

public record CompteEtSaSecurite(int IdentifiantDeLEmploye, string NomComplet, string Role, bool DoubleAuthentificationActivee, DateTime? DerniereConnexion, bool EstBloque);

public record TentativeEchoueeAffichee(DateTime DateEtHeure, string IdentifiantSaisi, string NomDuPoste, string AdresseIp);

public record TableauDeLaSecurite(
    List<SauvegardeAffichee> Sauvegardes,
    List<CompteEtSaSecurite> Comptes,
    List<TentativeEchoueeAffichee> TentativesEchouees,
    string DossierDesSauvegardes,
    string HeureDeLaSauvegarde,
    int JoursDeConservation);
