using System.Windows.Media;
using MboaTrip.Commun.Roles;

namespace MboaTrip.Postes.Apparence;

public record ThemeDeLApplication(
    Brush Fond,
    Brush FondDuMenu,
    Brush FondDesCartes,
    Brush Bordure,
    Brush Texte,
    Brush TexteDiscret,
    Brush Accent,
    Brush TexteSurAccent,
    Brush Succes,
    Brush Attention,
    Brush Danger,
    Brush SoleilDuLogo,
    Brush MotTripDuLogo)
{
    public static readonly ThemeDeLApplication VertForet = new(
        Fond: Couleur("#0A1A14"),
        FondDuMenu: Couleur("#0D2119"),
        FondDesCartes: Couleur("#112B20"),
        Bordure: Couleur("#294B3A"),
        Texte: Couleur("#F5F2EA"),
        TexteDiscret: Couleur("#AABBB0"),
        Accent: Couleur("#D9BD87"),
        TexteSurAccent: Couleur("#0A1A14"),
        Succes: Couleur("#62B88A"),
        Attention: Couleur("#E5B45C"),
        Danger: Couleur("#E98282"),
        SoleilDuLogo: Couleur("#D9BD87"),
        MotTripDuLogo: Couleur("#D9BD87"));

    public static readonly ThemeDeLApplication Clair = new(
        Fond: Couleur("#F5F2EA"),
        FondDuMenu: Couleur("#FFFFFF"),
        FondDesCartes: Couleur("#FFFFFF"),
        Bordure: Couleur("#D9E1D9"),
        Texte: Couleur("#172A20"),
        TexteDiscret: Couleur("#617267"),
        Accent: Couleur("#174332"),
        TexteSurAccent: Couleur("#FFFFFF"),
        Succes: Couleur("#1E6B44"),
        Attention: Couleur("#B26A00"),
        Danger: Couleur("#C62828"),
        SoleilDuLogo: Couleur("#B8995A"),
        MotTripDuLogo: Couleur("#8A6E33"));

    public static readonly Brush VertDuDrapeau = Couleur("#007A5E");
    public static readonly Brush RougeDuDrapeau = Couleur("#CE1126");
    public static readonly Brush JauneDuDrapeau = Couleur("#FCD116");

    public static ThemeDeLApplication PourLeRole(string role)
        => role is NomsDesRoles.Chauffeur or NomsDesRoles.Hotesse or NomsDesRoles.Reparateur ? Clair : VertForet;

    public static SolidColorBrush Couleur(string codeHexadecimal)
    {
        var pinceau = new SolidColorBrush((Color)ColorConverter.ConvertFromString(codeHexadecimal));
        pinceau.Freeze();
        return pinceau;
    }
}
