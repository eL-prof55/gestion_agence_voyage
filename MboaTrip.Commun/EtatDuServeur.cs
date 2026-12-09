namespace MboaTrip.Commun.Connexion;

public record EtatDuServeur(
    bool LaBaseDeDonneesRepond,
    DateTime HeureDuServeur,
    string VersionDuServeur,
    int MinutesDeFonctionnement);
