namespace MboaTrip.Commun.Rapports;

public record RegleDeSurveillance(string Code, string Nom, string Description, string Niveau);

public record ResultatDeLaSurveillance(DateTime DateEtHeure, int NombreDeReglesVerifiees, int NouvellesAlertes, List<string> Details);
