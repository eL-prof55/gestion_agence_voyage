using System.Windows.Media;

namespace MboaTrip.Postes.Apparence;

public record LigneDuTableau(string[] Valeurs, Brush? CouleurDeLaDerniereColonne = null, Action? QuandOnClique = null);
