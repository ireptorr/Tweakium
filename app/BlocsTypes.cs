// Tweakium : liste rangée par type, en blocs repliables (pages Désinstaller et Démarrage).
// Un bloc par type (icône, nom, phrase, nombre, chevron), fermé d'office : un clic l'ouvre et ses lignes se collent dessous.
// Les blocs ouverts sont retenus. Pendant une recherche (Fige), tout ce qui correspond est ouvert.
// Le bloc « Autres » dit quand Tweakium cherche sur internet ce que sont les logiciels inconnus.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Tweakium
{
    public class BlocsTypes
    {
        public class Element { public string Type; public Border Carte; public bool Visible = true; public object Objet; }
        public class Bloc
        {
            public TypeLogiciel T;
            public StackPanel Racine, Pile;
            public Border Tete, Corps;
            public TextBlock Compte, Phrase;
            public Button Chevron;
            public readonly List<Element> Elements = new List<Element>();
        }

        public readonly StackPanel Zone = new StackPanel();
        public readonly List<Bloc> Blocs = new List<Bloc>();
        public Button BoutonTout;
        public string Couleur;   // couleur de la page : une seule pour toutes les icônes de blocs (null = celle du type)
        public Func<bool> Fige = delegate { return false; };
        // Texte du nombre à droite du titre : (bloc, recherche en cours).
        public Func<Bloc, bool, string> TexteCompte = delegate (Bloc b, bool fige) { return L.T(U.Pluriel(b.Elements.Count, "logiciel", "logiciels")); };
        readonly string cleOuverts;
        readonly HashSet<string> ouverts;
        List<TypeLogiciel> types = new List<TypeLogiciel>();

        // Recherche sur internet des inconnus (bloc « Autres »).
        bool enRecherche;
        int aChercher, cherches;

        public static bool EnCaptures { get { return Captures.Dossier != null || CapturesPages.Dossier != null; } }

        public BlocsTypes(string cleOuverts)
        {
            this.cleOuverts = cleOuverts;
            ouverts = TypesLogiciels.Ouverts(cleOuverts);
        }

        public Button CreerBoutonTout()
        {
            BoutonTout = U.Bouton("Tout déplier", ToutBasculer, null, "E70D");
            return BoutonTout;
        }

        public void Vider(UIElement message)
        {
            Zone.Children.Clear();
            Blocs.Clear();
            if (message != null) Zone.Children.Add(message);
            MajBoutonTout();
        }

        public void Construire(IEnumerable<TypeLogiciel> liste)
        {
            types = liste.ToList();
            Zone.Children.Clear();
            Blocs.Clear();
            foreach (var t in types)
            {
                var g = NouveauBloc(t);
                Blocs.Add(g);
                Zone.Children.Add(g.Racine);
            }
        }

        // Range les éléments (dans l'ordre donné) dans le bloc de leur type ; un type inconnu va dans le dernier bloc.
        public void Placer(IEnumerable<Element> elements)
        {
            if (Blocs.Count == 0) return;
            foreach (var g in Blocs) { g.Elements.Clear(); g.Pile.Children.Clear(); }
            var dernier = Blocs[Blocs.Count - 1];
            foreach (var e in elements)
            {
                var g = Blocs.FirstOrDefault(x => x.T.Nom == e.Type) ?? dernier;
                g.Elements.Add(e);
                g.Pile.Children.Add(e.Carte);
            }
            Maj();
        }

        public void Maj()
        {
            foreach (var g in Blocs) MajBloc(g);
            MajBoutonTout();
        }

        Bloc NouveauBloc(TypeLogiciel t)
        {
            var g = new Bloc { T = t };
            g.Racine = new StackPanel();
            g.Racine.Margin = new Thickness(0, 0, 0, 10);

            var tete = new Border();
            g.Tete = tete;
            tete.Background = Coul.P(Coul.Carte);
            tete.BorderBrush = Coul.P(Coul.Bord);
            tete.Padding = new Thickness(14, 12, 12, 12);
            tete.Cursor = Cursors.Hand;
            tete.MouseEnter += delegate { if (!Fige()) tete.Background = Coul.P(Coul.Survol); };
            tete.MouseLeave += delegate { tete.Background = Coul.P(Coul.Carte); };
            var grille = U.Grille("Auto", "*", "Auto", "Auto");
            var ic = U.Icone(t.Glyphe, Couleur ?? t.Couleur, 40, 10, 18);
            ic.Margin = new Thickness(0, 0, 14, 0);
            ic.VerticalAlignment = VerticalAlignment.Center;
            var textes = new StackPanel();
            textes.VerticalAlignment = VerticalAlignment.Center;
            textes.Margin = new Thickness(0, 0, 16, 0);
            var titre = U.Titre(t.Nom, Police.Carte);
            titre.TextWrapping = TextWrapping.NoWrap;
            titre.TextTrimming = TextTrimming.CharacterEllipsis;
            textes.Children.Add(titre);
            g.Phrase = U.Texte(t.Phrase, Coul.Sous, Police.Corps, new Thickness(0, 2, 0, 0));
            g.Phrase.TextWrapping = TextWrapping.NoWrap;
            g.Phrase.TextTrimming = TextTrimming.CharacterEllipsis;
            textes.Children.Add(g.Phrase);
            g.Compte = U.Texte("", Coul.Sous, Police.Corps);
            g.Compte.TextWrapping = TextWrapping.NoWrap;
            g.Compte.VerticalAlignment = VerticalAlignment.Center;
            var gg = g;
            g.Chevron = U.BoutonIcone("E70D", t.Nom, delegate { Basculer(gg); });
            g.Chevron.Margin = new Thickness(12, 0, 0, 0);
            g.Chevron.VerticalAlignment = VerticalAlignment.Center;
            U.Cellule(grille, ic, 0); U.Cellule(grille, textes, 1); U.Cellule(grille, g.Compte, 2); U.Cellule(grille, g.Chevron, 3);
            tete.Child = grille;
            tete.MouseLeftButtonUp += delegate (object s, MouseButtonEventArgs e)
            {
                if (Fige() || Repli.Dans(e.OriginalSource as DependencyObject, gg.Chevron)) return;
                Basculer(gg);
            };

            g.Pile = new StackPanel();
            g.Corps = new Border();
            g.Corps.Background = Coul.P(Coul.Carte);
            g.Corps.BorderBrush = Coul.P(Coul.Bord);
            g.Corps.BorderThickness = new Thickness(1, 0, 1, 1);
            g.Corps.CornerRadius = new CornerRadius(0, 0, 12, 12);
            g.Corps.Child = g.Pile;
            g.Racine.Children.Add(tete);
            g.Racine.Children.Add(g.Corps);
            return g;
        }

        bool Ouvert(Bloc g)
        {
            if (Fige()) return true;
            // Captures d'écran sans blocs retenus : le premier bloc qui a des lignes est ouvert, pour les montrer.
            if (EnCaptures && ouverts.Count == 0) return ReferenceEquals(g, Blocs.FirstOrDefault(x => x.Elements.Count > 0));
            return ouverts.Contains(g.T.Nom);
        }

        void Retenir() { if (!EnCaptures) TypesLogiciels.Ouverts(cleOuverts, ouverts); }

        void Basculer(Bloc g)
        {
            if (Fige()) return;
            if (!ouverts.Remove(g.T.Nom)) ouverts.Add(g.T.Nom);
            Retenir();
            MajBloc(g);
            MajBoutonTout();
        }

        void ToutBasculer()
        {
            if (Fige()) return;
            var pleins = Blocs.Where(x => x.Elements.Count > 0).ToList();
            bool tout = pleins.Count > 0 && pleins.All(x => Ouvert(x));
            foreach (var g in pleins) { if (tout) ouverts.Remove(g.T.Nom); else ouverts.Add(g.T.Nom); }
            Retenir();
            Maj();
        }

        void MajBoutonTout()
        {
            if (BoutonTout == null) return;
            var pleins = Blocs.Where(x => x.Elements.Count > 0).ToList();
            bool tout = pleins.Count > 0 && pleins.All(x => Ouvert(x));
            Repli.Libelle(BoutonTout, tout ? "Tout replier" : "Tout déplier", tout ? "E70E" : "E70D");
            BoutonTout.IsEnabled = !Fige() && pleins.Count > 0;
        }

        void MajBloc(Bloc g)
        {
            bool fige = Fige();
            int n = g.Elements.Count;
            var vis = g.Elements.Where(x => x.Visible).ToList();
            g.Racine.Visibility = (fige ? vis.Count : n) > 0 ? Visibility.Visible : Visibility.Collapsed;
            if (g.Racine.Visibility != Visibility.Visible) return;
            g.Compte.Text = TexteCompte(g, fige);
            bool ouvert = vis.Count > 0 && Ouvert(g);
            g.Corps.Visibility = ouvert ? Visibility.Visible : Visibility.Collapsed;
            // Ouvert : arrondi en haut seulement, les lignes se collent dessous. Fermé : une carte entière.
            g.Tete.CornerRadius = ouvert ? new CornerRadius(12, 12, 0, 0) : new CornerRadius(12);
            g.Tete.BorderThickness = ouvert ? new Thickness(1, 1, 1, 0) : new Thickness(1);
            g.Chevron.Content = U.Chr(ouvert ? "E70E" : "E70D");
            string info = L.T((ouvert ? "Replier : " : "Déplier : ") + g.T.Nom);
            g.Chevron.ToolTip = info;
            System.Windows.Automation.AutomationProperties.SetName(g.Chevron, info);
            g.Chevron.Visibility = fige ? Visibility.Hidden : Visibility.Visible;
            g.Tete.Cursor = fige ? null : Cursors.Hand;
            // La dernière ligne visible ferme le bloc : coins arrondis en bas, comme la carte.
            Element derniere = vis.LastOrDefault();
            foreach (var e in g.Elements) e.Carte.CornerRadius = ReferenceEquals(e, derniere) ? new CornerRadius(0, 0, 11, 11) : new CornerRadius(0);
            if (g.T.Nom == TypesLogiciels.Autres) MajAutres();
        }

        // ---------- Inconnus : leur nom est demandé à Wikidata en arrière-plan ; chaque réponse est retenue sur le PC ----------
        public void MajAutres()
        {
            var g = Blocs.FirstOrDefault(x => x.T.Nom == TypesLogiciels.Autres);
            if (g == null || g.Phrase == null) return;
            g.Phrase.Text = enRecherche ? L.T("Je cherche sur internet ce qu'ils sont… " + Math.Min(cherches + 1, aChercher) + " sur " + aChercher) : L.T(g.T.Phrase);
        }

        public void ChercherInconnus(IEnumerable<string> inconnus, Action reclasser)
        {
            if (enRecherche || !TypesLogiciels.Internet || TypesLogiciels.HorsLigne) { MajAutres(); return; }
            var noms = inconnus.Where(x => !string.IsNullOrEmpty(x)).Distinct(StringComparer.OrdinalIgnoreCase)
                               .Where(x => TypesLogiciels.AChercher(x)).Take(40).ToList();
            if (noms.Count == 0) { MajAutres(); return; }
            enRecherche = true;
            aChercher = noms.Count;
            cherches = 0;
            MajAutres();
            var fil = new Thread(delegate ()
            {
                int faits = 0;
                foreach (string nom in noms)
                {
                    if (!TypesLogiciels.Internet) break;
                    bool ok = TypesLogiciels.ChercherEtRetenir(nom);
                    if (ok) faits++;
                    Interlocked.Increment(ref cherches);
                    U.SurUI(MajAutres);
                    if (!ok && TypesLogiciels.HorsLigne) break;
                    Thread.Sleep(150);
                }
                Programme.Trace("Types de logiciels : " + faits + " sur " + noms.Count + " demandés à Wikidata");
                U.SurUI(delegate { enRecherche = false; reclasser(); });
            });
            fil.IsBackground = true;
            fil.Start();
        }

        // Case « Chercher les inconnus sur internet » (à droite, au-dessus des blocs).
        public CheckBox CaseInternet(Action relancer)
        {
            var net = new CheckBox();
            var sc = U.Style("Case");
            if (sc != null) net.Style = sc;
            net.Content = U.Texte("Chercher les inconnus sur internet", Coul.Sous, Police.Petit);
            net.IsChecked = TypesLogiciels.Internet;
            net.ToolTip = L.T("Seul le nom du logiciel est envoyé à Wikidata, la base de données libre de Wikipédia. La réponse est gardée sur ce PC.");
            System.Windows.Automation.AutomationProperties.SetName(net, L.T("Chercher les inconnus sur internet"));
            net.VerticalAlignment = VerticalAlignment.Center;
            net.Checked += delegate { TypesLogiciels.Internet = true; relancer(); };
            net.Unchecked += delegate { TypesLogiciels.Internet = false; MajAutres(); };
            return net;
        }

        // Clic droit sur une ligne : choisir son type. Retenu sur le PC, avant tout le reste. Vrai si quelque chose a changé.
        public static bool Ranger(string nom, string typeActuel, bool parToi, IEnumerable<TypeLogiciel> liste, string couleur)
        {
            var c = new ContenuBoite();
            c.Titre = "Ranger « " + nom + " »";
            c.Glyphe = "E8EC";
            c.Couleur = couleur;
            c.Intro = "Choisis son type. Tweakium s'en souviendra.";
            string choisi = null;
            var wp = new WrapPanel();
            wp.Margin = new Thickness(0, 14, 0, 0);
            foreach (var t in liste)
            {
                string nomType = t.Nom;
                Button b = null;
                b = U.Bouton(t.Nom, delegate
                {
                    choisi = nomType;
                    var w = Window.GetWindow(b);
                    if (w != null) w.Close();
                }, t.Nom == typeActuel ? "BoutonAccent" : null, t.Glyphe);
                b.Margin = new Thickness(0, 0, 8, 8);
                wp.Children.Add(b);
            }
            c.Extra = wp;
            if (parToi) c.Choix.Add(new Choix("Rangement automatique", MessageBoxResult.No) { Lien = true, Glyphe = "E72C" });
            c.Choix.Add(new Choix("Annuler", MessageBoxResult.Cancel));
            var r = Boite.Montrer(c);
            if (choisi != null) TypesLogiciels.Ranger(nom, choisi);
            else if (r == MessageBoxResult.No) TypesLogiciels.Ranger(nom, null);
            else return false;
            return true;
        }
    }
}
