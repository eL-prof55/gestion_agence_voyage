using System.Windows.Media;

namespace MboaTrip.Postes.Carte;

public record MarqueurDeLaCarte(double Latitude, double Longitude, string Texte, Brush Couleur, Action? QuandOnClique);
