// Tweakium : briques des pages « en cartes de couleur » (Diagnostic, Mesures, Pilotes, Installer, Menu clic droit),
// au même style que Réinstallation, Après réinstallation et les pages de réglages :
// - Carte : un carré plein de couleur avec son icône, un titre, une phrase, « Détails » à droite pour le reste ;
// - Bandeau : la phrase de la page sur un fond teinté de sa couleur, avec son bouton principal plein ;
// - Etat : une tuile teintée vert / orange / rouge (ou neutre) pour un résultat, une phrase, le reste derrière « Que faire ? » ;
// - Chiffres : une rangée de grandes tuiles (un chiffre, ce qu'il mesure, une petite ligne en couleur) ;
// - Tableau : un tableau lisible (en-tête teinté, lignes séparées) dans un cadre arrondi ;
// - Pliable : un bloc repliable (icône, nom, phrase, nombre, chevron), ses lignes collées dessous, état retenu.
// Formes : coins de 6 à 12 px, jamais de pilule ni de rond. Vert, orange et rouge = état et risque seulement.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Tweakium
{
    public static class Cartes
    {
        // Couleurs des cartes d'une page (pas de vert, orange ni rouge : réservés au risque), comme les étapes de Réinstallation.
        public const string Ciel = Teinte.Ciel, Menthe = Teinte.Menthe, Pervenche = Teinte.Pervenche, Rose = Teinte.Rose, Lavande = Teinte.Lavande, Orchidee = Teinte.Orchidee, Ambre = Teinte.Ambre, Peche = Teinte.Peche;

        // Carte avec un carré plein de couleur (glyphe foncé), comme les étapes numérotées.
        public static Border Carte(string glyphe, string couleur, string titre, string texte, string details, out StackPanel corps)
        {
            var ic = U.PastilleRubrique(glyphe, couleur, 34, 9, 16);
            ic.Margin = new Thickness(0, 0, 14, 0);
            return Etapes.Construire(ic, titre, texte, details, out corps);
        }

        // ----- Bandeau en haut de page : phrase en gras puis en clair, boutons à droite (le dernier en couleur pleine) -----
        public class Bandeau
        {
            public Border Cadre;
            public TextBlock Gras, Texte;
            public WrapPanel Boutons;
            public void Poser(string gras, string texte)
            {
                Gras.Text = L.T(gras ?? "");
                Gras.Visibility = string.IsNullOrEmpty(gras) ? Visibility.Collapsed : Visibility.Visible;
                Texte.Text = L.T(texte ?? "");
            }
        }

        public static Bandeau NouveauBandeau(string couleur, string gras, string texte)
        {
            var b = new Bandeau();
            b.Cadre = new Border();
            b.Cadre.CornerRadius = new CornerRadius(12);
            b.Cadre.Padding = new Thickness(18, 9, 9, 9);
            b.Cadre.Margin = new Thickness(0, 0, 0, 12);
            b.Cadre.MinHeight = 56;
            b.Cadre.Background = Coul.PA(couleur, 0x14);
            b.Cadre.BorderBrush = Coul.PA(couleur, 0x59);
            b.Cadre.BorderThickness = new Thickness(1);
            var g = U.Grille("*", "Auto");
            var phrase = new TextBlock();
            phrase.TextWrapping = TextWrapping.Wrap;
            phrase.VerticalAlignment = VerticalAlignment.Center;
            phrase.Margin = new Thickness(0, 4, 12, 4);
            b.Gras = U.Gras("", Coul.Texte, Police.Nom);
            b.Gras.Margin = new Thickness(0, 0, 5, 0);
            b.Texte = U.Texte("", Coul.Neutre, Police.Nom);
            var wp = new WrapPanel();
            wp.VerticalAlignment = VerticalAlignment.Center;
            wp.Children.Add(b.Gras);
            wp.Children.Add(b.Texte);
            b.Boutons = new WrapPanel();
            b.Boutons.VerticalAlignment = VerticalAlignment.Center;
            b.Boutons.HorizontalAlignment = HorizontalAlignment.Right;
            U.Cellule(g, wp, 0); U.Cellule(g, b.Boutons, 1);
            b.Cadre.Child = g;
            b.Poser(gras, texte);
            return b;
        }

        // Bouton discret du bandeau (comme « Remettre la page comme avant »).
        public static Button Lien(string texte, Action clic, string glyphe)
        {
            var b = U.Bouton(texte, clic, "BoutonLien", glyphe);
            b.Margin = new Thickness(0, 0, 8, 0);
            b.VerticalAlignment = VerticalAlignment.Center;
            return b;
        }

        // Bouton plein de la couleur de la page (comme « Tout activer »).
        public static Button Plein(string texte, Action clic, string glyphe, string couleur)
        {
            var b = Etapes.Principal(texte, clic, glyphe, couleur);
            b.VerticalAlignment = VerticalAlignment.Center;
            return b;
        }

        // ----- Tuile d'état : teintée de la couleur de l'état, une phrase ; le reste derrière « Que faire ? » -----
        public class Etat
        {
            public Border Cadre;
            public Border Icone;
            public TextBlock Titre, Texte, Suite;
            public Button Plus, Action;
            public string Couleur;

            public void Poser(string couleur, string glyphe, string titre, string texte)
            {
                Couleur = couleur;
                string c = TeinteIcone(couleur);
                Cadre.Background = Coul.PA(c, 0x12);
                Cadre.BorderBrush = Coul.PA(c, 0x40);
                Icone.Background = Coul.PA(c, 0x26);
                var gl = Icone.Child as TextBlock;
                if (gl != null) { gl.Text = U.Chr(glyphe ?? "E946"); gl.Foreground = Coul.P(c); }
                Titre.Text = L.T(titre ?? "");
                Texte.Text = L.T(texte ?? "");
                Texte.Visibility = string.IsNullOrEmpty(texte) ? Visibility.Collapsed : Visibility.Visible;
            }
        }

        // Couleur « neutre » (Discret, Sous) : la tuile reste grise, l'icône claire.
        static string TeinteIcone(string couleur) { return couleur == Coul.Discret || couleur == Coul.Bleu || string.IsNullOrEmpty(couleur) ? Coul.Sous : couleur; }

        public static Etat NouvelEtat(string couleur, string glyphe, string titre, string texte) { return NouvelEtat(couleur, glyphe, titre, texte, null, null, null); }

        // suite : texte plus long montré par « Que faire ? » ; bouton/clic : un lien d'action à droite (site officiel…).
        public static Etat NouvelEtat(string couleur, string glyphe, string titre, string texte, string suite, string bouton, Action clic)
        {
            var e = new Etat();
            e.Cadre = new Border();
            e.Cadre.CornerRadius = new CornerRadius(12);
            e.Cadre.BorderThickness = new Thickness(1);
            e.Cadre.Padding = new Thickness(12, 10, 10, 10);
            e.Cadre.Margin = new Thickness(0, 0, 0, 8);
            var g = U.Grille("Auto", "*", "Auto");
            e.Icone = U.Icone(glyphe ?? "E946", TeinteIcone(couleur), 30, 8, 15);
            e.Icone.Margin = new Thickness(0, 0, 12, 0);
            e.Icone.VerticalAlignment = VerticalAlignment.Top;
            var sp = new StackPanel();
            sp.VerticalAlignment = VerticalAlignment.Center;
            e.Titre = U.Gras("", Coul.Texte, Police.Nom);
            e.Titre.TextWrapping = TextWrapping.Wrap;
            sp.Children.Add(e.Titre);
            e.Texte = U.Texte("", Coul.Neutre, Police.Corps, new Thickness(0, 2, 0, 0));
            e.Texte.LineHeight = 19;
            e.Texte.MaxWidth = 900;
            e.Texte.HorizontalAlignment = HorizontalAlignment.Left;
            sp.Children.Add(e.Texte);
            if (!string.IsNullOrEmpty(suite))
            {
                e.Suite = U.Texte(suite, Coul.Sous, Police.Corps, new Thickness(0, 6, 0, 0));
                e.Suite.LineHeight = 19;
                e.Suite.MaxWidth = 900;
                e.Suite.HorizontalAlignment = HorizontalAlignment.Left;
                e.Suite.Visibility = Visibility.Collapsed;
                sp.Children.Add(e.Suite);
            }
            var droite = U.Pile(Orientation.Horizontal);
            droite.VerticalAlignment = VerticalAlignment.Center;
            if (!string.IsNullOrEmpty(bouton) && clic != null)
            {
                e.Action = U.Bouton(bouton, clic, "BoutonLien", "E8A7");
                e.Action.Margin = new Thickness(8, 0, 0, 0);
                droite.Children.Add(e.Action);
            }
            if (e.Suite != null)
            {
                var suiteT = e.Suite;
                Button b = null;
                b = U.Bouton("Que faire ?", delegate
                {
                    bool voir = suiteT.Visibility != Visibility.Visible;
                    suiteT.Visibility = voir ? Visibility.Visible : Visibility.Collapsed;
                    b.Content = L.T(voir ? "Moins" : "Que faire ?");
                }, null, null);
                b.Padding = new Thickness(12, 5, 12, 5);
                b.Margin = new Thickness(8, 0, 0, 0);
                System.Windows.Automation.AutomationProperties.SetName(b, L.T("Que faire ?") + " " + L.T(titre ?? ""));
                e.Plus = b;
                droite.Children.Add(b);
            }
            U.Cellule(g, e.Icone, 0); U.Cellule(g, sp, 1); U.Cellule(g, droite, 2);
            e.Cadre.Child = g;
            e.Poser(couleur, glyphe, titre, texte);
            return e;
        }

        // ----- Grandes tuiles de chiffres (Diagnostic, Mesures) -----
        public class Chiffre
        {
            public Border Cadre, Carre;
            public TextBlock Libelle, Valeur, Sous;
            public void Poser(string valeur, string sous, string couleur)
            {
                // Un nombre (« 60 °C », « 144 ») s'affiche tel quel ; un mot (« Rien », « Bon état ») est traduit.
                string v = valeur ?? "—";
                Valeur.Text = v.Length > 0 && (char.IsDigit(v[0]) || v[0] == '+' || v[0] == '-' || v[0] == '—' || v[0] == '…') ? v : L.T(v);
                Sous.Text = L.T(sous ?? "");
                Sous.Foreground = Coul.P(string.IsNullOrEmpty(couleur) ? Coul.Discret : couleur);
                Carre.Background = Coul.P(string.IsNullOrEmpty(couleur) ? Coul.Discret : couleur);
            }
        }

        public static Chiffre NouveauChiffre(string libelle, string glyphe)
        {
            var c = new Chiffre();
            c.Cadre = U.Carte(new Thickness(0, 0, 10, 10), new Thickness(16, 14, 16, 14));
            var sp = new StackPanel();
            var haut = U.Grille("Auto", "*");
            c.Carre = new Border();
            c.Carre.Width = 9; c.Carre.Height = 9;
            c.Carre.CornerRadius = new CornerRadius(2);
            c.Carre.Margin = new Thickness(0, 1, 8, 0);
            c.Carre.VerticalAlignment = VerticalAlignment.Center;
            c.Libelle = U.Texte(libelle, Coul.Sous, Police.Corps);
            c.Libelle.TextWrapping = TextWrapping.NoWrap;
            c.Libelle.TextTrimming = TextTrimming.CharacterEllipsis;
            U.Cellule(haut, c.Carre, 0); U.Cellule(haut, c.Libelle, 1);
            sp.Children.Add(haut);
            c.Valeur = U.Titre("—", Police.Page);
            c.Valeur.Margin = new Thickness(0, 6, 0, 0);
            c.Valeur.TextWrapping = TextWrapping.NoWrap;
            c.Valeur.TextTrimming = TextTrimming.CharacterEllipsis;
            sp.Children.Add(c.Valeur);
            c.Sous = U.Texte("", Coul.Discret, Police.Petit, new Thickness(0, 2, 0, 0));
            c.Sous.TextWrapping = TextWrapping.NoWrap;
            c.Sous.TextTrimming = TextTrimming.CharacterEllipsis;
            sp.Children.Add(c.Sous);
            if (!string.IsNullOrEmpty(glyphe))
            {
                // Glyphe discret en haut à droite de la tuile (sp n'est posé qu'à un seul endroit).
                var gl = U.Glyphe(glyphe, 15, Coul.Discret);
                gl.HorizontalAlignment = HorizontalAlignment.Right;
                gl.VerticalAlignment = VerticalAlignment.Top;
                var grille = new Grid();
                grille.Children.Add(sp);
                grille.Children.Add(gl);
                c.Cadre.Child = grille;
            }
            else c.Cadre.Child = sp;
            c.Poser("…", "", Coul.Discret);
            return c;
        }

        // Valeur affichée sans traduction (le texte est déjà prêt).
        public static void PoserBrut(Chiffre c, string valeur, string sous, string couleur)
        {
            c.Poser(valeur, "", couleur);
            c.Sous.Text = sous ?? "";
        }

        // Écart avec une mesure de référence : « −3,2 s » / « +6 % », en vert si c'est mieux, en orange sinon.
        // seuil : écart en dessous duquel on reste neutre (marge normale d'une mesure à l'autre).
        public static string Ecart(double v, double v0, bool plusBasMieux, bool enPourcent, string unite, double seuil, out string couleur)
        {
            couleur = Coul.Discret;
            if (v0 == 0 && !enPourcent && v == 0) return L.T("comme avant");
            double d = enPourcent ? (v0 != 0 ? (v - v0) / v0 * 100.0 : 0) : v - v0;
            double pc = v0 != 0 ? Math.Abs((v - v0) / v0 * 100.0) : 100;
            if (pc < seuil || Math.Abs(d) < 1e-9) return L.T("comme avant");
            bool mieux = plusBasMieux ? d < 0 : d > 0;
            couleur = mieux ? Coul.Vert : Coul.Orange;
            string n = Math.Abs(d) >= 100 || enPourcent ? Math.Round(d).ToString("+0;−0", L.Culture) : Math.Round(d, 2).ToString("+0.##;−0.##", L.Culture);
            return n + (enPourcent ? " %" : (string.IsNullOrEmpty(unite) ? "" : " " + unite));
        }

        // Rangée de tuiles de même largeur (2 à 4 par ligne selon la place).
        public static UniformGrid Rangee(params Chiffre[] tuiles)
        {
            var ug = new UniformGrid();
            ug.Columns = tuiles.Length;
            ug.Margin = new Thickness(0, 0, -10, 2);
            foreach (var t in tuiles) ug.Children.Add(t.Cadre);
            ug.SizeChanged += delegate
            {
                int n = Math.Max(1, Math.Min(tuiles.Length, (int)Math.Floor((ug.ActualWidth + 10) / 220)));
                if (n == 3 && tuiles.Length == 4) n = 2;   // 2 + 2 plutôt que 3 + 1
                if (ug.Columns != n) ug.Columns = n;
            };
            return ug;
        }

        // Rend une tuile cliquable : un clic amène à la carte voulue.
        public static void VersCarte(Chiffre c, FrameworkElement carte)
        {
            c.Cadre.Cursor = Cursors.Hand;
            c.Cadre.MouseEnter += delegate { c.Cadre.Background = Coul.P(Coul.Survol); };
            c.Cadre.MouseLeave += delegate { c.Cadre.Background = Coul.P(Coul.Carte); };
            c.Cadre.MouseLeftButtonUp += delegate { carte.BringIntoView(new Rect(0, 0, carte.ActualWidth, Math.Min(carte.ActualHeight, 400))); };
            c.Cadre.ToolTip = L.T("Voir le détail plus bas");
        }

        // ----- Tableau : en-tête teinté, lignes séparées par un filet, coins arrondis ; défile en largeur si besoin -----
        // couleurs : même forme que lignes (null = couleur normale).
        public static FrameworkElement Tableau(string[] entetes, IList<string[]> lignes, IList<string[]> couleurs)
        {
            var g = new Grid();
            int n = entetes.Length;
            for (int i = 0; i < n; i++) g.ColumnDefinitions.Add(new ColumnDefinition { Width = i == n - 1 ? new GridLength(1, GridUnitType.Star) : GridLength.Auto });
            for (int r = 0; r <= lignes.Count; r++) g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var fond = new Border();
            fond.Background = Coul.P(Coul.Survol);
            fond.CornerRadius = new CornerRadius(9, 9, 0, 0);
            Grid.SetColumnSpan(fond, n);
            g.Children.Add(fond);
            for (int ci = 0; ci < n; ci++)
            {
                var t = U.Gras(entetes[ci], Coul.Sous, Police.Petit);
                t.TextWrapping = TextWrapping.NoWrap;
                t.Margin = new Thickness(ci == 0 ? 14 : 8, 9, 14, 9);
                Grid.SetColumn(t, ci);
                g.Children.Add(t);
            }
            for (int ri = 0; ri < lignes.Count; ri++)
            {
                if (ri > 0)
                {
                    var filet = new Border();
                    filet.Height = 1;
                    filet.VerticalAlignment = VerticalAlignment.Top;
                    filet.Background = Coul.P(Coul.Bord);
                    Grid.SetRow(filet, ri + 1);
                    Grid.SetColumnSpan(filet, n);
                    g.Children.Add(filet);
                }
                for (int ci = 0; ci < n && ci < lignes[ri].Length; ci++)
                {
                    string coul = couleurs != null && ri < couleurs.Count && couleurs[ri] != null && ci < couleurs[ri].Length ? couleurs[ri][ci] : null;
                    var t = U.Texte(lignes[ri][ci] ?? "—", coul ?? (ci == 0 ? Coul.Texte : Coul.Sous), Police.Corps);
                    t.TextWrapping = TextWrapping.NoWrap;
                    t.Margin = new Thickness(ci == 0 ? 14 : 8, 8, 14, 8);
                    if (coul != null && coul != Coul.Sous) t.FontWeight = FontWeights.SemiBold;
                    Grid.SetRow(t, ri + 1); Grid.SetColumn(t, ci);
                    g.Children.Add(t);
                }
            }
            var cadre = new Border();
            cadre.CornerRadius = new CornerRadius(12);
            cadre.BorderBrush = Coul.P(Coul.Bord);
            cadre.BorderThickness = new Thickness(1);
            cadre.Background = Coul.P(Coul.Surface);
            cadre.Child = g;
            var sv = new ScrollViewer();
            sv.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
            sv.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
            sv.Content = cadre;
            sv.Margin = new Thickness(0, 4, 0, 6);
            return sv;
        }

        // ----- Bloc repliable : en-tête (icône, nom, phrase, nombre, chevron), lignes collées dessous -----
        public class Pliable
        {
            public StackPanel Racine, Lignes;
            public Border Tete, Corps;
            public TextBlock Titre, Phrase, Compte;
            public Button Chevron;
            public string Cle;
            public bool FermeDOffice = true;
            public Func<bool> Fige = delegate { return false; };
            public Action Apres;

            public bool Ouvert { get { return Fige() || !Repli.Est(Cle, FermeDOffice); } }

            public void Basculer()
            {
                if (Fige()) return;
                Repli.Mettre(Cle, Ouvert);
                Maj();
                if (Apres != null) Apres();
            }

            public void Maj()
            {
                bool ouvert = Ouvert && Lignes.Children.Count > 0;
                Corps.Visibility = ouvert ? Visibility.Visible : Visibility.Collapsed;
                Tete.CornerRadius = ouvert ? new CornerRadius(12, 12, 0, 0) : new CornerRadius(12);
                Tete.BorderThickness = ouvert ? new Thickness(1, 1, 1, 0) : new Thickness(1);
                Chevron.Content = U.Chr(ouvert ? "E70E" : "E70D");
                string info = L.T(ouvert ? "Replier" : "Déplier") + " : " + Titre.Text;
                Chevron.ToolTip = info;
                System.Windows.Automation.AutomationProperties.SetName(Chevron, info);
                Chevron.Visibility = Fige() || Lignes.Children.Count == 0 ? Visibility.Hidden : Visibility.Visible;
                Tete.Cursor = Fige() ? null : Cursors.Hand;
                // La dernière ligne visible ferme le bloc : coins arrondis en bas.
                Border derniere = null;
                foreach (UIElement x in Lignes.Children) { var b = x as Border; if (b != null && b.Visibility == Visibility.Visible) derniere = b; }
                foreach (UIElement x in Lignes.Children) { var b = x as Border; if (b != null) b.CornerRadius = ReferenceEquals(b, derniere) ? new CornerRadius(0, 0, 11, 11) : new CornerRadius(0); }
            }
        }

        // icone : un élément de 40 px (U.Icone, ou une image dans un carré teinté).
        public static Pliable NouveauPliable(UIElement icone, string titre, string phrase, string cle)
        {
            var p = new Pliable();
            p.Cle = cle;
            p.Racine = new StackPanel();
            p.Racine.Margin = new Thickness(0, 0, 0, 10);
            var tete = new Border();
            p.Tete = tete;
            tete.Background = Coul.P(Coul.Carte);
            tete.BorderBrush = Coul.P(Coul.Bord);
            tete.Padding = new Thickness(14, 12, 12, 12);
            tete.Cursor = Cursors.Hand;
            tete.MouseEnter += delegate { if (!p.Fige()) tete.Background = Coul.P(Coul.Survol); };
            tete.MouseLeave += delegate { tete.Background = Coul.P(Coul.Carte); };
            var g = U.Grille("Auto", "*", "Auto", "Auto");
            var fe = icone as FrameworkElement;
            if (fe != null) { fe.Margin = new Thickness(0, 0, 14, 0); fe.VerticalAlignment = VerticalAlignment.Center; }
            var textes = new StackPanel();
            textes.VerticalAlignment = VerticalAlignment.Center;
            textes.Margin = new Thickness(0, 0, 16, 0);
            p.Titre = U.Titre(titre, Police.Carte);
            p.Titre.TextWrapping = TextWrapping.NoWrap;
            p.Titre.TextTrimming = TextTrimming.CharacterEllipsis;
            textes.Children.Add(p.Titre);
            p.Phrase = U.Texte(phrase ?? "", Coul.Sous, Police.Corps, new Thickness(0, 2, 0, 0));
            p.Phrase.TextWrapping = TextWrapping.NoWrap;
            p.Phrase.TextTrimming = TextTrimming.CharacterEllipsis;
            if (string.IsNullOrEmpty(phrase)) p.Phrase.Visibility = Visibility.Collapsed;
            textes.Children.Add(p.Phrase);
            p.Compte = U.Texte("", Coul.Sous, Police.Corps);
            p.Compte.TextWrapping = TextWrapping.NoWrap;
            p.Compte.VerticalAlignment = VerticalAlignment.Center;
            p.Chevron = U.BoutonIcone("E70D", titre, p.Basculer);
            p.Chevron.Margin = new Thickness(12, 0, 0, 0);
            p.Chevron.VerticalAlignment = VerticalAlignment.Center;
            U.Cellule(g, icone, 0); U.Cellule(g, textes, 1); U.Cellule(g, p.Compte, 2); U.Cellule(g, p.Chevron, 3);
            tete.Child = g;
            tete.MouseLeftButtonUp += delegate (object s, MouseButtonEventArgs e)
            {
                if (p.Fige() || Repli.Dans(e.OriginalSource as DependencyObject, p.Chevron)) return;
                if (EstDansUnControle(e.OriginalSource as DependencyObject, tete)) return;
                p.Basculer();
            };
            p.Lignes = new StackPanel();
            p.Corps = new Border();
            p.Corps.Background = Coul.P(Coul.Carte);
            p.Corps.BorderBrush = Coul.P(Coul.Bord);
            p.Corps.BorderThickness = new Thickness(1, 0, 1, 1);
            p.Corps.CornerRadius = new CornerRadius(0, 0, 12, 12);
            p.Corps.Child = p.Lignes;
            p.Racine.Children.Add(tete);
            p.Racine.Children.Add(p.Corps);
            return p;
        }

        // Un clic sur un bouton ou un interrupteur posé dans l'en-tête n'ouvre pas le bloc.
        static bool EstDansUnControle(DependencyObject d, DependencyObject limite)
        {
            while (d != null && !ReferenceEquals(d, limite))
            {
                if (d is ButtonBase) return true;
                d = d is Visual ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d);
            }
            return false;
        }

        // Ligne d'un bloc : fond de carte, filet en haut, survol ; contenu libre.
        public static Border LigneBloc(UIElement contenu)
        {
            var b = new Border();
            b.Background = Coul.P(Coul.Carte);
            b.BorderBrush = Coul.P(Coul.Bord);
            b.BorderThickness = new Thickness(0, 1, 0, 0);
            b.Padding = new Thickness(16, 9, 14, 9);
            b.Child = contenu;
            b.MouseEnter += delegate { b.Background = Coul.P(Coul.Survol); };
            b.MouseLeave += delegate { b.Background = Coul.P(Coul.Carte); };
            return b;
        }

        // Carré teinté qui porte une image (icône d'une appli) à la place d'un glyphe.
        public static Border IconeImage(ImageSource source, string couleur, double taille, double tailleImage, string glypheSinon)
        {
            if (source == null) return U.Icone(glypheSinon ?? "E71D", couleur, taille, 10, Math.Round(taille * 0.45));
            var b = new Border();
            b.Width = taille; b.Height = taille;
            b.CornerRadius = new CornerRadius(Math.Min(10, Math.Round(taille * 0.28)));
            b.Background = Coul.PA(couleur, 0x1E);
            var i = new Image();
            i.Source = source;
            i.Width = tailleImage; i.Height = tailleImage;
            i.HorizontalAlignment = HorizontalAlignment.Center;
            i.VerticalAlignment = VerticalAlignment.Center;
            RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality);
            b.Child = i;
            return b;
        }
    }
}
