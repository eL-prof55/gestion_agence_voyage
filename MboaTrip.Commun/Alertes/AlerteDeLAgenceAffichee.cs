namespace MboaTrip.Commun.Alertes;

public record AlerteDeLAgenceAffichee(
    int Identifiant,
    DateTime DateEtHeure,
    string Niveau,
    string Categorie,
    string Titre,
    string Message,
    bool EstTraitee,
    string TraiteeParNom,
    DateTime? DateDeTraitement);
