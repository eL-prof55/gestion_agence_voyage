using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using MboaTrip.Serveur.Fonctionnalites.Comptes;
using Microsoft.IdentityModel.Tokens;

namespace MboaTrip.Serveur.Fonctionnalites.Connexion;

public class GenerateurDeJeton
{
    public const string EmetteurDuJeton = "MboaTrip.Serveur";
    public const string DestinataireDuJeton = "MboaTrip.Postes";

    private readonly string cleSecrete;
    private readonly int dureeDeValiditeEnHeures;

    public GenerateurDeJeton(IConfiguration configuration)
    {
        cleSecrete = configuration["Jeton:CleSecrete"] ?? throw new InvalidOperationException("Clé secrète du jeton absente.");
        dureeDeValiditeEnHeures = int.TryParse(configuration["Jeton:DureeDeValiditeEnHeures"], out int duree) ? duree : 10;
    }

    public (string Jeton, DateTime ValableJusquA) CreerUnJeton(Employe employe)
    {
        DateTime valableJusquA = DateTime.Now.AddHours(dureeDeValiditeEnHeures);
        Claim[] informations =
        [
            new(ClaimTypes.NameIdentifier, employe.Id.ToString()),
            new(ClaimTypes.Name, employe.NomComplet),
            new(ClaimTypes.Role, employe.Role)
        ];

        var cle = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(cleSecrete));
        var jeton = new JwtSecurityToken(
            issuer: EmetteurDuJeton,
            audience: DestinataireDuJeton,
            claims: informations,
            expires: valableJusquA,
            signingCredentials: new SigningCredentials(cle, SecurityAlgorithms.HmacSha256));

        return (new JwtSecurityTokenHandler().WriteToken(jeton), valableJusquA);
    }
}
