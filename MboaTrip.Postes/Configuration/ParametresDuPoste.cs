using System.IO;
using System.Text.Json;

namespace MboaTrip.Postes.Configuration;

public class ParametresDuPoste
{
    public string AdresseDuServeur { get; set; } = "http://localhost:5080/";
    public string NomDuPoste { get; set; } = "POSTE-INCONNU";
    public int MinutesDInactiviteAvantDeconnexion { get; set; } = 10;

    private static ParametresDuPoste? parametresCharges;

    public static ParametresDuPoste Actuels => parametresCharges ??= Charger();

    private static ParametresDuPoste Charger()
    {
        string cheminDuFichier = Path.Combine(AppContext.BaseDirectory, "Configuration", "parametres-du-poste.json");
        if (!File.Exists(cheminDuFichier))
            return new ParametresDuPoste();

        return JsonSerializer.Deserialize<ParametresDuPoste>(File.ReadAllText(cheminDuFichier)) ?? new ParametresDuPoste();
    }
}
