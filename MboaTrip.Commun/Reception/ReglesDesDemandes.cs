namespace MboaTrip.Commun.Reception;

public static class ReglesDesDemandes
{
    public static string? VerifierLaDemande(DemandeDeLaReceptionAffichee demande)
    {
        if (!ListesDeLaReception.TypesDeDemande.Contains(demande.TypeDeDemande))
            return "Choisissez le type de demande.";
        if (demande.NomDuClient.Trim().Length < 2)
            return "Le nom du client est obligatoire.";
        if (demande.Sujet.Trim().Length < 3)
            return "Écrivez le sujet de la demande.";
        if (!ListesDeLaReception.Statuts.Contains(demande.Statut))
            return "Choisissez le statut.";
        if (demande.Statut is "Résolue" or "Fermée" && demande.Reponse.Trim().Length < 3)
            return "Une demande résolue ou fermée doit avoir une réponse.";
        return null;
    }
}
