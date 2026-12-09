namespace MboaTrip.Commun.Caisses;

public record MouvementDeCaisseAffiche(DateTime DateEtHeure, string TypeDeMouvement, string NumeroDuBillet, string ModeDePaiement, decimal Montant, string Reference);

public record DepenseDeCaisseAffichee(int Identifiant, DateTime DateEtHeure, string Categorie, decimal Montant, string Motif, string Beneficiaire, bool AUnePhotoDuRecu);

public record DetailDeLaSessionDeCaisse(
    SessionDeCaisseAffichee Session,
    List<MouvementDeCaisseAffiche> Mouvements,
    List<DepenseDeCaisseAffichee> Depenses,
    string DetailDuComptage,
    decimal EcartTolere);

public record EtatDesCaisses(SessionDeCaisseAffichee? MaSessionOuverte, List<CaisseDeLAgenceAffichee> Caisses, decimal EcartTolere, decimal MontantAPartirDuquelLeRecuEstObligatoire);

public record CaisseDeLAgenceAffichee(string NomDeLaCaisse, bool EstOuverte, string OuverteParNom, DateTime? OuverteDepuis);

public record PersonneQuiPeutRecevoirLaRemise(int Identifiant, string NomComplet, string Role);
