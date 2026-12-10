using MboaTrip.Commun.Rapports;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MboaTrip.Serveur.Fonctionnalites.Rapports;

public static class GenerateurDuRapportPdf
{
    private const string VertForet = "#0F2A20";
    private const string Champagne = "#E9D8B4";
    private const string VertDuDrapeau = "#007A5E";
    private const string RougeDuDrapeau = "#CE1126";
    private const string JauneDuDrapeau = "#FCD116";
    private const string GrisDiscret = "#4E6358";
    private const string FondDesLignes = "#F7F3EA";

    public static byte[] Generer(RapportDeLActivite rapport, string nomDeLAgence)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(32);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(style => style.FontSize(10).FontFamily("Arial").FontColor("#13261D"));

                page.Header().Element(entete => DessinerLEntete(entete, rapport, nomDeLAgence));
                page.Content().PaddingVertical(14).Element(contenu => DessinerLeContenu(contenu, rapport));
                page.Footer().AlignCenter().Text(texte =>
                {
                    texte.Span($"MboaTrip · {nomDeLAgence} · généré le {rapport.DateDeGeneration:dd/MM/yyyy à HH:mm} · page ").FontColor(GrisDiscret);
                    texte.CurrentPageNumber().FontColor(GrisDiscret);
                    texte.Span(" / ").FontColor(GrisDiscret);
                    texte.TotalPages().FontColor(GrisDiscret);
                });
            });
        }).GeneratePdf();
    }

    private static void DessinerLEntete(IContainer entete, RapportDeLActivite rapport, string nomDeLAgence)
    {
        entete.Column(colonne =>
        {
            colonne.Item().Background(VertForet).Padding(14).Row(ligne =>
            {
                ligne.RelativeItem().Column(titre =>
                {
                    titre.Item().Text("MboaTrip").FontSize(22).Bold().FontColor(Champagne);
                    titre.Item().Text(nomDeLAgence).FontSize(11).FontColor(Champagne);
                });
                ligne.RelativeItem().AlignRight().Column(titre =>
                {
                    titre.Item().AlignRight().Text("Rapport d’activité").FontSize(13).Bold().FontColor(Champagne);
                    titre.Item().AlignRight().Text($"Rapport {rapport.TypeDeRapport.ToLowerInvariant()} · {rapport.Periode}").FontSize(10).FontColor(Champagne);
                });
            });
            colonne.Item().Height(5).Row(drapeau =>
            {
                drapeau.RelativeItem().Background(VertDuDrapeau);
                drapeau.RelativeItem().Background(RougeDuDrapeau);
                drapeau.RelativeItem().Background(JauneDuDrapeau);
            });
        });
    }

    private static void DessinerLeContenu(IContainer contenu, RapportDeLActivite rapport)
    {
        contenu.Column(colonne =>
        {
            colonne.Spacing(12);

            colonne.Item().Row(ligne =>
            {
                ligne.Spacing(8);
                DessinerUnChiffre(ligne.RelativeItem(), "Encaissé", Montant(rapport.TotalEncaisse));
                DessinerUnChiffre(ligne.RelativeItem(), "Remboursé", Montant(rapport.TotalRembourse));
                DessinerUnChiffre(ligne.RelativeItem(), "Dépenses", Montant(rapport.DepensesDesBus + rapport.DepensesDeCaisse));
                DessinerUnChiffre(ligne.RelativeItem(), "Résultat", Montant(rapport.Resultat));
            });
            colonne.Item().Row(ligne =>
            {
                ligne.Spacing(8);
                DessinerUnChiffre(ligne.RelativeItem(), "Billets vendus", rapport.BilletsVendus.ToString());
                DessinerUnChiffre(ligne.RelativeItem(), "Départs", $"{rapport.NombreDeDeparts} ({rapport.DepartsAnnules} annulé(s))");
                DessinerUnChiffre(ligne.RelativeItem(), "Remplissage", $"{rapport.TauxDeRemplissageMoyen:0.#} %");
                DessinerUnChiffre(ligne.RelativeItem(), "Écarts de caisse", Montant(rapport.SommeDesEcartsDeCaisse));
            });

            DessinerUneListe(colonne.Item(), "Points clés", rapport.PointsCles);
            DessinerUneListe(colonne.Item(), "Recommandations", rapport.Recommandations);

            DessinerUnTableau(colonne.Item(), "Recettes par trajet",
                ["Trajet", "Départs", "Places occupées", "Remplissage", "Recette"], [3, 1, 1.5, 1.3, 1.8],
                rapport.RecettesParTrajet.Select(ligne => new[]
                {
                    ligne.Trajet, ligne.NombreDeDeparts.ToString(), $"{ligne.PlacesOccupees} / {ligne.PlacesProposees}",
                    $"{ligne.TauxDeRemplissage:0.#} %", Montant(ligne.Recette)
                }));
            DessinerUnTableau(colonne.Item(), "Rentabilité par bus · données enregistrées",
                ["Bus", "Recettes nettes", "Dépenses", "Résultat"], [2, 1.5, 1.5, 1.5],
                rapport.RentabiliteParBus.Select(ligne => new[]
                { ligne.Bus, Montant(ligne.RecettesNettes), Montant(ligne.Depenses), Montant(ligne.Resultat) }));
            colonne.Item().Text("Note : les recettes sont rattachées au bus du départ. Seules les dépenses directement enregistrées sur le bus sont déduites ; les charges communes de l’agence ne sont pas réparties.")
                .FontSize(8).FontColor(GrisDiscret);
            DessinerUnTableau(colonne.Item(), "Encaissements par mode de paiement",
                ["Mode", "Montant"], [3, 2],
                rapport.EncaissementsParMode.Select(ligne => new[] { ligne.Libelle, Montant(ligne.Montant) }));
            DessinerUnTableau(colonne.Item(), "Dépenses par catégorie",
                ["Catégorie", "Montant"], [3, 2],
                rapport.DepensesParCategorie.Select(ligne => new[] { ligne.Libelle, Montant(ligne.Montant) }));
            DessinerUnTableau(colonne.Item(), "Encaissements par employé",
                ["Employé", "Encaissements", "Montant"], [3, 1.5, 2],
                rapport.VentesParEmploye.Select(ligne => new[] { ligne.NomDeLEmploye, ligne.NombreDePaiements.ToString(), Montant(ligne.Montant) }));

            colonne.Item().Text(
                $"Terrain : {rapport.SignalementsTerrain} signalement(s), {rapport.Urgences} urgence(s). Réparations validées : {rapport.InterventionsValidees} "
                + $"pour {Montant(rapport.CoutDesReparations)}. Caisses tenues : {rapport.NombreDeSessionsDeCaisse}. Alertes non traitées : {rapport.AlertesNonTraitees}.")
                .FontColor(GrisDiscret);
        });
    }

    private static void DessinerUnChiffre(IContainer case_, string libelle, string valeur)
    {
        case_.Border(1).BorderColor(Champagne).Background(FondDesLignes).Padding(8).Column(colonne =>
        {
            colonne.Item().Text(libelle).FontSize(8).FontColor(GrisDiscret);
            colonne.Item().Text(valeur).FontSize(12).Bold().FontColor(VertForet);
        });
    }

    private static void DessinerUneListe(IContainer zone, string titre, List<string> elements)
    {
        zone.Column(colonne =>
        {
            colonne.Item().PaddingBottom(4).Text(titre).FontSize(13).Bold().FontColor(VertForet);
            foreach (string element in elements)
                colonne.Item().PaddingBottom(2).Text($"•  {element}");
        });
    }

    private static void DessinerUnTableau(IContainer zone, string titre, string[] entetes, double[] largeurs, IEnumerable<string[]> lignes)
    {
        List<string[]> lignesDuTableau = lignes.ToList();
        zone.Column(colonne =>
        {
            colonne.Item().PaddingBottom(4).Text(titre).FontSize(13).Bold().FontColor(VertForet);
            if (lignesDuTableau.Count == 0)
            {
                colonne.Item().Text("Aucune donnée sur cette période.").FontColor(GrisDiscret);
                return;
            }
            colonne.Item().Table(tableau =>
            {
                tableau.ColumnsDefinition(colonnes =>
                {
                    foreach (double largeur in largeurs)
                        colonnes.RelativeColumn((float)largeur);
                });
                tableau.Header(entete =>
                {
                    foreach (string texteDeLEntete in entetes)
                        entete.Cell().Background(VertForet).Padding(5).Text(texteDeLEntete).FontColor(Champagne).Bold();
                });
                for (int numeroDeLigne = 0; numeroDeLigne < lignesDuTableau.Count; numeroDeLigne++)
                {
                    string couleurDuFond = numeroDeLigne % 2 == 0 ? "#FFFFFF" : FondDesLignes;
                    foreach (string valeur in lignesDuTableau[numeroDeLigne])
                        tableau.Cell().Background(couleurDuFond).BorderBottom(0.5f).BorderColor(Champagne).Padding(5).Text(valeur);
                }
            });
        });
    }

    private static string Montant(decimal montant) => $"{montant:N0} FCFA";
}
