namespace MboaTrip.Postes.Serveur;

public record ReponseDuServeur<TResultat>(TResultat? Resultat, string? Erreur)
{
    public bool EstReussie => Erreur is null && Resultat is not null;

    public static ReponseDuServeur<TResultat> Reussite(TResultat resultat) => new(resultat, null);

    public static ReponseDuServeur<TResultat> Echec(string erreur) => new(default, erreur);
}
