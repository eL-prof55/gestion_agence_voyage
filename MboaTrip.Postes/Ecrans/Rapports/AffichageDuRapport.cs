using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MboaTrip.Commun.Rapports;
using MboaTrip.Postes.Apparence;

namespace MboaTrip.Postes.Ecrans.Rapports;

public static class AffichageDuRapport
{
    public static UIElement Creer(RapportDeLActivite rapport, ThemeDeLApplication theme)
    {
        var contenu = new StackPanel();
        contenu.Children.Add(FabriqueDeControles.Texte($"Rapport d’activité · {rapport.TypeDeRapport} {rapport.Periode}", 20, theme.Texte, enGras: true));

        var chiffres = new WrapPanel { Margin = new Thickness(0, 12, 0, 4) };
        chiffres.Children.Add(CreerUnChiffre("Encaissé", FormatsDAffichage.Montant(rapport.TotalEncaisse), theme.Succes, theme));
        chiffres.Children.Add(CreerUnChiffre("Remboursé", FormatsDAffichage.Montant(rapport.TotalRembourse), theme.Attention, theme));
        chiffres.Children.Add(CreerUnChiffre("Dépenses", FormatsDAffichage.Montant(rapport.DepensesDesBus + rapport.DepensesDeCaisse), theme.Attention, theme));
        chiffres.Children.Add(CreerUnChiffre("Résultat", FormatsDAffichage.Montant(rapport.Resultat), rapport.Resultat >= 0 ? theme.Succes : theme.Danger, theme));
        chiffres.Children.Add(CreerUnChiffre("Billets vendus", rapport.BilletsVendus.ToString(), theme.Texte, theme));
        chiffres.Children.Add(CreerUnChiffre("Départs", $"{rapport.NombreDeDeparts} ({rapport.DepartsAnnules} annulé)", theme.Texte, theme));
        chiffres.Children.Add(CreerUnChiffre("Remplissage", $"{rapport.TauxDeRemplissageMoyen:0.#} %", theme.Accent, theme));
        chiffres.Children.Add(CreerUnChiffre("Écarts de caisse", FormatsDAffichage.Montant(rapport.SommeDesEcartsDeCaisse),
            rapport.SommeDesEcartsDeCaisse == 0 ? theme.Succes : theme.Danger, theme));
        contenu.Children.Add(chiffres);

        var grille = new Grid { Margin = new Thickness(0, 8, 0, 8) };
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grille.Children.Add(CreerUneListe("Points clés", rapport.PointsCles, theme));
        UIElement recommandations = CreerUneListe("Recommandations", rapport.Recommandations, theme);
        Grid.SetColumn(recommandations, 2);
        grille.Children.Add(recommandations);
        contenu.Children.Add(grille);

        contenu.Children.Add(CreerUnTitre("Recettes par trajet", theme));
        contenu.Children.Add(FabriqueDeControles.Tableau(theme,
            ["Trajet", "Départs", "Places occupées", "Remplissage", "Recette"],
            [2, 0.8, 1.2, 1, 1.2],
            rapport.RecettesParTrajet.Select(ligne => new LigneDuTableau(
                [ligne.Trajet, ligne.NombreDeDeparts.ToString(), $"{ligne.PlacesOccupees} / {ligne.PlacesProposees}",
                 $"{ligne.TauxDeRemplissage:0.#} %", FormatsDAffichage.Montant(ligne.Recette)],
                theme.Succes))));

        contenu.Children.Add(CreerUnTitre("Rentabilité par bus · données enregistrées", theme));
        contenu.Children.Add(FabriqueDeControles.Tableau(theme,
            ["Bus", "Recettes nettes", "Dépenses du bus", "Résultat"], [1.2, 1.2, 1.2, 1.2],
            rapport.RentabiliteParBus.Select(ligne => new LigneDuTableau(
                [ligne.Bus, FormatsDAffichage.Montant(ligne.RecettesNettes), FormatsDAffichage.Montant(ligne.Depenses),
                 FormatsDAffichage.Montant(ligne.Resultat)], ligne.Resultat >= 0 ? theme.Succes : theme.Danger))));
        TextBlock noteRentabilite = FabriqueDeControles.Texte(
            "Lecture comptable indicative : les recettes sont affectées au bus du départ ; seules les dépenses directement enregistrées sur ce bus sont déduites. Les charges communes de l'agence ne sont pas réparties.",
            12, theme.TexteDiscret);
        noteRentabilite.TextWrapping = TextWrapping.Wrap;
        noteRentabilite.Margin = new Thickness(0, 4, 0, 8);
        contenu.Children.Add(noteRentabilite);

        var tableauxDuBas = new Grid { Margin = new Thickness(0, 8, 0, 0) };
        tableauxDuBas.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        tableauxDuBas.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        tableauxDuBas.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var colonneGauche = new StackPanel();
        colonneGauche.Children.Add(CreerUnTitre("Encaissements par mode", theme));
        colonneGauche.Children.Add(CreerUnTableauDeMontants(rapport.EncaissementsParMode, theme, theme.Succes));
        colonneGauche.Children.Add(CreerUnTitre("Encaissements par employé", theme));
        colonneGauche.Children.Add(FabriqueDeControles.Tableau(theme, ["Employé", "Encaissements", "Montant"], [1.6, 1, 1.2],
            rapport.VentesParEmploye.Select(ligne => new LigneDuTableau(
                [ligne.NomDeLEmploye, ligne.NombreDePaiements.ToString(), FormatsDAffichage.Montant(ligne.Montant)], theme.Succes))));
        tableauxDuBas.Children.Add(colonneGauche);
        var colonneDroite = new StackPanel();
        colonneDroite.Children.Add(CreerUnTitre("Dépenses par catégorie", theme));
        colonneDroite.Children.Add(CreerUnTableauDeMontants(rapport.DepensesParCategorie, theme, theme.Attention));
        Grid.SetColumn(colonneDroite, 2);
        tableauxDuBas.Children.Add(colonneDroite);
        contenu.Children.Add(tableauxDuBas);

        TextBlock terrain = FabriqueDeControles.Texte(
            $"Terrain : {rapport.SignalementsTerrain} signalement(s) dont {rapport.Urgences} urgence(s) · réparations validées : {rapport.InterventionsValidees} "
            + $"({FormatsDAffichage.Montant(rapport.CoutDesReparations)}) · alertes non traitées : {rapport.AlertesNonTraitees}",
            13, theme.TexteDiscret);
        terrain.TextWrapping = TextWrapping.Wrap;
        terrain.Margin = new Thickness(0, 14, 0, 0);
        contenu.Children.Add(terrain);
        return contenu;
    }

    private static UIElement CreerUnTableauDeMontants(List<LigneDeMontant> lignes, ThemeDeLApplication theme, Brush couleur)
        => FabriqueDeControles.Tableau(theme, ["Libellé", "Montant"], [2, 1],
            lignes.Select(ligne => new LigneDuTableau([ligne.Libelle, FormatsDAffichage.Montant(ligne.Montant)], couleur)));

    private static Border CreerUneListe(string titre, List<string> elements, ThemeDeLApplication theme)
    {
        var liste = new StackPanel();
        liste.Children.Add(FabriqueDeControles.Texte(titre, 16, theme.Texte, enGras: true));
        foreach (string element in elements)
        {
            TextBlock ligne = FabriqueDeControles.Texte($"•  {element}", 14, theme.Texte);
            ligne.TextWrapping = TextWrapping.Wrap;
            ligne.Margin = new Thickness(0, 6, 0, 0);
            liste.Children.Add(ligne);
        }
        return FabriqueDeControles.Carte(liste, theme, 18);
    }

    private static TextBlock CreerUnTitre(string titre, ThemeDeLApplication theme)
    {
        TextBlock texte = FabriqueDeControles.Texte(titre, 16, theme.Texte, enGras: true);
        texte.Margin = new Thickness(0, 14, 0, 8);
        return texte;
    }

    private static Border CreerUnChiffre(string libelle, string valeur, Brush couleur, ThemeDeLApplication theme)
    {
        var bloc = new StackPanel();
        bloc.Children.Add(FabriqueDeControles.Texte(libelle, 12, theme.TexteDiscret));
        TextBlock texteDeLaValeur = FabriqueDeControles.Texte(valeur, 19, couleur, enGras: true);
        texteDeLaValeur.Margin = new Thickness(0, 4, 0, 0);
        bloc.Children.Add(texteDeLaValeur);
        Border carte = FabriqueDeControles.Carte(bloc, theme, 14);
        carte.Width = 200;
        carte.Margin = new Thickness(0, 0, 12, 10);
        return carte;
    }
}
