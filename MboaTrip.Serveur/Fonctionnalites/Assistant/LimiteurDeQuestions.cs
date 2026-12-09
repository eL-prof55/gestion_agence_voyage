using System.Collections.Concurrent;

namespace MboaTrip.Serveur.Fonctionnalites.Assistant;

public class LimiteurDeQuestions
{
    private readonly ConcurrentDictionary<int, Queue<DateTime>> questionsParEmploye = new();

    public bool LEmployePeutPoserUneQuestion(int identifiantDeLEmploye, int maximumParHeure)
    {
        Queue<DateTime> questions = questionsParEmploye.GetOrAdd(identifiantDeLEmploye, _ => new Queue<DateTime>());
        lock (questions)
        {
            DateTime ilYAUneHeure = DateTime.Now.AddHours(-1);
            while (questions.Count > 0 && questions.Peek() < ilYAUneHeure)
                questions.Dequeue();
            if (questions.Count >= maximumParHeure)
                return false;
            questions.Enqueue(DateTime.Now);
            return true;
        }
    }
}
