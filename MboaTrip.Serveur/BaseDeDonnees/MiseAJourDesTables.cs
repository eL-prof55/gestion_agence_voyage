using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace MboaTrip.Serveur.BaseDeDonnees;

public static class MiseAJourDesTables
{
    public static void CreerLaBaseOuLesTablesManquantes(BaseDeDonneesMboaTrip baseDeDonnees)
    {
        bool laBaseVientDEtreCreee = baseDeDonnees.Database.EnsureCreated();
        if (laBaseVientDEtreCreee)
            return;

        string scriptDeCreation = baseDeDonnees.Database.GenerateCreateScript();
        foreach (string instruction in DecouperEnInstructions(scriptDeCreation))
        {
            if (instruction.StartsWith("CREATE TABLE ", StringComparison.OrdinalIgnoreCase))
                baseDeDonnees.Database.ExecuteSqlRaw("CREATE TABLE IF NOT EXISTS " + instruction["CREATE TABLE ".Length..]);
            else if (instruction.StartsWith("CREATE INDEX ", StringComparison.OrdinalIgnoreCase)
                  || instruction.StartsWith("CREATE UNIQUE INDEX ", StringComparison.OrdinalIgnoreCase))
                ExecuterSiLIndexNExistePasDeja(baseDeDonnees, instruction);
        }
    }

    private static IEnumerable<string> DecouperEnInstructions(string script)
        => Regex.Split(script, @";\s*(?:\r?\n|$)")
            .Select(instruction => instruction.Trim())
            .Where(instruction => instruction.Length > 0);

    private static void ExecuterSiLIndexNExistePasDeja(BaseDeDonneesMboaTrip baseDeDonnees, string instruction)
    {
        try
        {
            baseDeDonnees.Database.ExecuteSqlRaw(instruction);
        }
        catch (Exception erreur) when (erreur.Message.Contains("Duplicate key name", StringComparison.OrdinalIgnoreCase))
        {
        }
    }
}
