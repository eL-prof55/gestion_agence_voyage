namespace MboaTrip.Commun.Assistant;

public record MessageDeLAssistant(bool EstDeLEmploye, string Texte);

public record DemandeALAssistant(string Question, List<MessageDeLAssistant> Historique);

public record ReponseDeLAssistant(string Texte);

public record EtatDeLAssistant(bool EstConfigure, string Fournisseur, List<string> QuestionsSuggerees);
