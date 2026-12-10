namespace MboaTrip.Postes.Apparence;

public record ChoixAffiche(int Identifiant, string Texte, bool EstRecommande)
{
    public override string ToString() => EstRecommande ? $"✓  {Texte}" : $"✗  {Texte}";
}
