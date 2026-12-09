namespace MboaTrip.Commun.Terrain;

public record DemandeDeSignalement(string TypeDeSignalement, int? MissionId, int? BusId, string Lieu, string Description, bool EstUneUrgence);

public record DemandeDeResolution(string Resolution);

public record ResultatDUnPoint(string Point, bool EstConforme);

public record DemandeDeControleAvantDepart(int MissionId, List<ResultatDUnPoint> Points, decimal CoutDuLavage, string Remarque);

public record ReparateurJoignable(string NomComplet, string Telephone);
