using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using MboaTrip.Commun.Billets;
using MboaTrip.Commun.Departs;
using MboaTrip.Postes.Apparence;
using MboaTrip.Postes.Navigation;
using MboaTrip.Postes.Serveur;

namespace MboaTrip.Postes.Ecrans.Billets;

public class PageDeVerificationDesBillets : PageDeLEspace
{
    private const int TousLesDeparts = 0;

    private readonly TextBox champDuCode;
    private readonly ComboBox listeDesDeparts = FabriqueDeControles.ListeDeChoix([]);
    private readonly CheckBox caseEmbarquement;
    private readonly ContentControl zoneDuResultat = new();
    private readonly StackPanel derniersControles = new();

    public PageDeVerificationDesBillets(ThemeDeLApplication theme, NavigateurDeLEspace navigateur)
        : base(MenuDeLEspace.LibelleVerification, theme, navigateur)
    {
        champDuCode = FabriqueDeControles.ChampDeSaisie(theme);
        champDuCode.FontSize = 22;
        champDuCode.Height = 56;
        champDuCode.KeyDown += async (expediteur, evenement) => { if (evenement.Key == Key.Enter) await VerifierAsync(); };
        caseEmbarquement = new CheckBox { Content = "Enregistrer l'embarquement si le billet est valide (un billet ne passe qu'une fois)", IsChecked = true, Foreground = theme.Texte, FontSize = 14, Margin = new Thickness(0, 0, 0, 14) };

        var contenu = new StackPanel { MaxWidth = 900, HorizontalAlignment = HorizontalAlignment.Left };
        TextBlock aide = FabriqueDeControles.Texte("Scannez le QR code du billet avec la douchette (il s'écrit tout seul), ou tapez le numéro du billet ou son code, puis Entrée.", 14, theme.TexteDiscret);
        aide.Margin = new Thickness(0, 0, 0, 12);
        contenu.Children.Add(aide);
        contenu.Children.Add(FabriqueDeControles.ChampAvecEtiquette("Départ contrôlé", listeDesDeparts, theme));
        contenu.Children.Add(FabriqueDeControles.ChampAvecEtiquette("QR code, numéro ou code du billet", champDuCode, theme));
        contenu.Children.Add(caseEmbarquement);
        Button boutonVerifier = FabriqueDeControles.Bouton("Vérifier", theme, estPrincipal: true);
        boutonVerifier.HorizontalAlignment = HorizontalAlignment.Left;
        boutonVerifier.Click += async (expediteur, evenement) => await VerifierAsync();
        contenu.Children.Add(boutonVerifier);
        zoneDuResultat.Margin = new Thickness(0, 16, 0, 0);
        contenu.Children.Add(zoneDuResultat);
        TextBlock titreDesControles = FabriqueDeControles.Texte("Derniers contrôles sur ce poste", 15, theme.Texte, enGras: true);
        titreDesControles.Margin = new Thickness(0, 18, 0, 8);
        contenu.Children.Add(titreDesControles);
        contenu.Children.Add(derniersControles);
        Content = contenu;
    }

    public override async Task ChargerAsync()
    {
        ReponseDuServeur<List<DepartAffiche>> reponse = await ClientDesDeparts.ListerLesDepartsDuJourAsync(DateTime.Today);
        listeDesDeparts.Items.Clear();
        listeDesDeparts.Items.Add(new ChoixAffiche(TousLesDeparts, "Tous les départs (ne vérifie pas le départ)", true));
        if (reponse.EstReussie)
            foreach (DepartAffiche depart in reponse.Resultat!.Where(depart => depart.Etat != EtatsDuDepart.Annule))
                listeDesDeparts.Items.Add(new ChoixAffiche(depart.Identifiant, $"{FormatsDAffichage.Heure(depart.HeureDeDepart)} · {depart.Trajet} · {depart.NumeroDuDepart} · {depart.Etat}", true));
        listeDesDeparts.SelectedIndex = listeDesDeparts.Items.Count > 1 ? 1 : 0;
        champDuCode.Focus();
    }

    private async Task VerifierAsync()
    {
        string texteLu = champDuCode.Text.Trim();
        if (texteLu.Length == 0)
            return;
        int departChoisi = (listeDesDeparts.SelectedItem as ChoixAffiche)?.Identifiant ?? TousLesDeparts;
        ReponseDuServeur<ResultatDeVerificationDuBillet> reponse = await ClientDesBillets.VerifierUnBilletAsync(
            new DemandeDeVerification(texteLu, departChoisi == TousLesDeparts ? null : departChoisi, caseEmbarquement.IsChecked == true));
        champDuCode.Text = "";
        champDuCode.Focus();
        if (!reponse.EstReussie)
        {
            zoneDuResultat.Content = CarteDuVerdict("Erreur", reponse.Erreur ?? "", Theme.Danger);
            return;
        }

        ResultatDeVerificationDuBillet resultat = reponse.Resultat!;
        Brush couleur = resultat.Verdict == VerdictsDeVerification.Valide ? Theme.Succes
            : resultat.Verdict == VerdictsDeVerification.BonDeReservation ? Theme.Attention : Theme.Danger;
        string voyagesDuClient = resultat.Billet is BilletAffiche billetVerifie
            ? $"{billetVerifie.NomDuClient} · {billetVerifie.NombreDeVoyagesDuClient} voyage(s) effectué(s)"
            : "";
        zoneDuResultat.Content = CarteDuVerdict(resultat.Verdict.ToUpperInvariant(), resultat.Message, couleur, voyagesDuClient);
        TextBlock ligne = FabriqueDeControles.Texte($"{DateTime.Now:HH:mm:ss} · {resultat.Verdict} · {resultat.Billet?.Numero ?? texteLu} · {resultat.Billet?.NomDuClient ?? ""}", 13, couleur);
        derniersControles.Children.Insert(0, ligne);
        if (derniersControles.Children.Count > 15)
            derniersControles.Children.RemoveAt(derniersControles.Children.Count - 1);
    }

    private Border CarteDuVerdict(string verdict, string message, Brush couleur, string voyagesDuClient = "")
    {
        var bloc = new StackPanel();
        bloc.Children.Add(FabriqueDeControles.Texte(verdict, 34, couleur, enGras: true));
        bloc.Children.Add(FabriqueDeControles.Texte(message, 17, Theme.Texte));
        if (voyagesDuClient.Length > 0)
        {
            TextBlock texteDesVoyages = FabriqueDeControles.Texte($"🚌 {voyagesDuClient}", 17, Theme.Accent, enGras: true);
            texteDesVoyages.Margin = new Thickness(0, 10, 0, 0);
            bloc.Children.Add(texteDesVoyages);
        }
        Border carte = FabriqueDeControles.Carte(bloc, Theme, 24);
        carte.BorderBrush = couleur;
        carte.BorderThickness = new Thickness(3);
        return carte;
    }
}
