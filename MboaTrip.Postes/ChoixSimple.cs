namespace MboaTrip.Postes.Apparence;

public record ChoixSimple(int Identifiant, string Texte)
{
    public override string ToString() => Texte;
}
