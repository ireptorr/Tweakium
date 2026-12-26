// Tweakium : petits outils partagés par toute l'interface (couleurs, contrôles, registre, journal, liens).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Tweakium
{
    // ----- Couleurs (un pinceau par couleur, partagé ; il suit le thème choisi) -----
    public static class Coul
    {
        // Design « Noir et blanc » : l'accent est le blanc. Vert, orange et rouge = état et risque, rien d'autre.
        // Gris : uniquement les jetons de DESIGN.md (Script, Menu et Neutre = --text-nav). Les anciens noms Bleu, Violet, Rose et Lilas sont retirés.
        public const string Fond = "#050505", Barre = "#0A0A0A", Surface = "#0E0E0E", Carte = "#111111", Survol = "#1A1A1A", Bord = "#1F1F1F", BordMoyen = "#2E2E2E", BordFort = "#626262";
        public const string Texte = "#FAFAFA", Sous = "#A3A3A3", Discret = "#8F8F8F", Accent = "#FAFAFA", Vert = "#3DDC97", Orange = "#FFB547", Rouge = "#FF6B6B";
        public const string Script = "#D4D4D4", Menu = "#D4D4D4", Noir = "#050505", Neutre = "#D4D4D4";
        // Bouton « danger » (--danger-bg, --danger-border, --danger-fg) : aussi le bouton Fermer de la barre de titre au survol.
        public const string DangerFond = "#1F0F10", DangerBord = "#4A2326", DangerTexte = "#FF8A8A";
        static readonly Dictionary<string, SolidColorBrush> cache = new Dictionary<string, SolidColorBrush>(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<string, SolidColorBrush> fixes = new Dictionary<string, SolidColorBrush>(StringComparer.OrdinalIgnoreCase);

        // Pinceau d'une couleur du design (écrite en version Noir) : il suit le thème choisi. Un seul pinceau
        // par couleur, partagé par toute l'interface : changer de thème change sa couleur, partout, à chaud.
        // « =#RRGGBB » = couleur fixe, jamais convertie (aperçus de Windows, nuancier des thèmes).
        public static SolidColorBrush P(string hex)
        {
            if (string.IsNullOrEmpty(hex)) hex = "#8A93A6";
            if (hex[0] == '=') return Fixe(hex.Substring(1));
            var app = Application.Current;
            if (app == null || !app.Dispatcher.CheckAccess())
            {
                // Hors du fil de l'interface : pinceau gelé (utilisable partout), à la couleur du moment.
                var g = new SolidColorBrush(T(hex));
                g.Freeze();
                return g;
            }
            SolidColorBrush p;
            if (cache.TryGetValue(hex, out p))
            {
                if (!p.IsFrozen) return p;
                cache.Remove(hex);
            }
            p = new SolidColorBrush(T(hex));
            cache[hex] = p;
            return p;
        }
        // Pinceau d'une couleur fixe (gelé, ne suit pas le thème).
        public static SolidColorBrush Fixe(string hex)
        {
            if (string.IsNullOrEmpty(hex)) hex = "#8A93A6";
            if (hex[0] == '=') hex = hex.Substring(1);
            lock (fixes)
            {
                SolidColorBrush p;
                if (fixes.TryGetValue(hex, out p)) return p;
                p = new SolidColorBrush(C(hex));
                p.Freeze();
                fixes[hex] = p;
                return p;
            }
        }
        // Même couleur avec une transparence (0 à 255).
        public static SolidColorBrush PA(string hex, int alpha)
        {
            string h = hex ?? "";
            string fixe = "";
            if (h.StartsWith("=")) { fixe = "="; h = h.Substring(1); }
            h = h.TrimStart('#');
            if (h.Length == 8) h = h.Substring(2);
            return P(fixe + "#" + alpha.ToString("X2") + h);
        }
        // Couleur telle qu'écrite (sans thème).
        public static Color C(string hex)
        {
            try
            {
                if (!string.IsNullOrEmpty(hex) && hex[0] == '=') hex = hex.Substring(1);
                return (Color)ColorConverter.ConvertFromString(hex);
            }
            catch { return Colors.Gray; }
        }
        // Couleur dans le thème actuel.
        public static Color T(string hex)
        {
            if (!string.IsNullOrEmpty(hex) && hex[0] == '=') return C(hex);
            Color c = C(hex);
            byte r = c.R, g = c.G, b = c.B;
            Apparence.Convertir(ref r, ref g, ref b);
            return Color.FromArgb(c.A, r, g, b);
        }
        // Après un changement de thème : chaque pinceau partagé prend sa nouvelle couleur.
        public static void Rafraichir()
        {
            var figes = new List<string>();
            foreach (var kv in cache.ToList())
            {
                try
                {
                    if (kv.Value.IsFrozen) { cache.Remove(kv.Key); figes.Add(kv.Key); continue; }
                    kv.Value.Color = T(kv.Key);
                }
                catch (Exception e) { figes.Add(kv.Key + " (" + e.Message + ")"); }
            }
            Programme.Trace("Thème " + Apparence.Actuel + " : " + cache.Count + " couleur(s) changée(s)" + (figes.Count > 0 ? ", figées (non changées) : " + string.Join(", ", figes.ToArray()) : ""));
        }
        public static string Niveau(string n) { return n == "C" ? Rouge : (n == "A" ? Orange : Vert); }
        public static string NomNiveau(string n) { return n == "C" ? "Risqué" : (n == "A" ? "Prudence" : "Sans risque"); }

        // Une couleur par rubrique (menu, en-tête de page, interrupteurs, bandeaux). Même palette que les tuiles de l'Accueil.
        public const string Encre = "#111216";      // glyphe et texte posés sur une couleur de rubrique (toujours foncé)
        static readonly Dictionary<string, string> rubriques = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Accueil", Teinte.Blanc }, { "Diagnostic", Teinte.Corail }, { "Nettoyage", Teinte.Azur }, { "Espace disque", Teinte.Lavande },
            { "Jeu et performances", Teinte.Citron }, { "Graphismes", Teinte.Azur }, { "Alimentation et démarrage", Teinte.Ambre },
            { "Confidentialité et réseau", Teinte.Violet }, { "Confidentialité", Teinte.Violet }, { "Interface", Teinte.Fuchsia }, { "Explorateur Windows", Teinte.Or },
            { "Mises à jour", Teinte.Pervenche }, { "Sécurité", Teinte.Menthe }, { "Applis Windows", Teinte.Peche }, { "Services", Teinte.Gris },
            { "Logiciels", Teinte.Azur }, { "Désinstaller", Teinte.Fuchsia }, { "Pilotes", Teinte.Ambre },
            { "Réinstallation", Teinte.Pervenche }, { "Après réinstallation", Teinte.Ciel }, { "Démarrage", Teinte.Citron }, { "Mesures", Teinte.Menthe },
            { "Menu clic droit", Teinte.Violet }, { "Outils", Teinte.Peche }, { "Crédits", Teinte.Ambre }, { "À propos", Teinte.Lavande },
            { "Navigateurs", Teinte.Bleu }, { "Nvidia", Teinte.VertNvidia }, { "Nvidia avancé", Teinte.VertNvidia }, { "Carte réseau", Teinte.Mauve }
        };
        public static string Rubrique(string cle)
        {
            string c;
            return cle != null && rubriques.TryGetValue(cle, out c) ? c : Teinte.Gris;
        }
        public static int OrdreNiveau(string n) { return n == "C" ? 2 : (n == "A" ? 1 : 0); }
    }

    // ----- Tailles de texte : six tailles seulement (DESIGN.md, section 2), plus le grand titre de l'Accueil -----
    // Un demi-pixel d'écart ne se voit pas : chaque niveau se distingue par sa taille, pas seulement par sa couleur.
    public static class Police
    {
        public const double Petit = 12;     // métadonnées, notes, pastilles, nom technique, risque
        public const double Corps = 13;     // texte courant, boutons, champs (taille de la fenêtre)
        public const double Nom = 14;       // noms de réglages et d'applis (SemiBold), phrases mises en avant
        public const double Carte = 16;     // titres de carte et de bloc
        public const double Section = 20;   // titres de section, d'étape et de fenêtre
        public const double Page = 30;      // titre de page, grand chiffre
        public const double Accueil = 34;   // « Que veux-tu faire ? »
    }

    // ----- Teintes des marques de couleur : rubriques, tuiles de l'Accueil, types de logiciels, cartes, tâches -----
    // Une seule palette pour tout ce qui est en couleur sans être un état (vert, orange, rouge = Coul.Vert, Coul.Orange,
    // Coul.Rouge). Pleines (carré, tuile), elles portent Coul.Encre et ne changent pas avec le thème (Coul.Fixe) ;
    // en texte ou en icône (Coul.P), le thème Blanc garde leur teinte et les fonce.
    // Voir DESIGN.md (tokens --mark-*).
    public static class Teinte
    {
        public const string Blanc = "#F4F5F7", Corail = "#FF8A8A", Citron = "#B8F33A", Azur = "#46C2FF", Ambre = "#FFD43B", Or = "#FFC83D";
        public const string Violet = "#B69CFF", Mauve = "#C084FC", Lavande = "#C4B5FD", Fuchsia = "#FF8FCF", Rose = "#F9A8D4", Orchidee = "#F0ABFC";
        public const string Pervenche = "#9DB0FF", Bleu = "#4F8BFF", Ciel = "#7DD3FC", Menthe = "#5EEAD4", Peche = "#FFB38A", VertNvidia = "#76B900";
        public const string Gris = "#C9D1D9", Perle = "#E5E5E5", Ardoise = "#94A3B8";
    }

    // ----- Constructeurs de contrôles -----
    public static class U
    {
        public static Window Fenetre;
        static FontFamily icones;
        public static FontFamily Icones { get { if (icones == null) icones = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"); return icones; } }
        public static readonly FontFamily Titres = new FontFamily("Segoe UI Variable Display, Segoe UI");
        public static readonly FontFamily Mono = new FontFamily("Cascadia Mono, Consolas");

        public static Thickness M(double t) { return new Thickness(t); }
        public static Thickness M(double h, double v) { return new Thickness(h, v, h, v); }
        public static Thickness M(double g, double h, double d, double b) { return new Thickness(g, h, d, b); }

        public static string Chr(string code)
        {
            try { return ((char)Convert.ToInt32(code, 16)).ToString(); } catch { return "?"; }
        }

        public static Style Style(string nom)
        {
            try { return Fenetre != null ? Fenetre.FindResource(nom) as Style : null; } catch { return null; }
        }

        // Typographie française : espace insécable après « et avant » : ; ! ?, pour qu'une ligne ne coupe jamais
        // entre le signe et son mot (sinon « reste seul en fin de ligne).
        static readonly char[] SignesTypo = { '«', '»', ':', ';', '!', '?' };
        public static string Typo(string s)
        {
            if (string.IsNullOrEmpty(s) || s.IndexOfAny(SignesTypo) < 0) return s;
            var sb = new StringBuilder(s);
            for (int i = 0; i < sb.Length; i++)
            {
                char c = sb[i];
                if (c == '«') { if (i + 1 < sb.Length && sb[i + 1] == ' ') sb[i + 1] = '\u00A0'; }
                else if (Array.IndexOf(SignesTypo, c) >= 0 && i > 0 && sb[i - 1] == ' ') sb[i - 1] = '\u00A0';
            }
            return sb.ToString();
        }
        // Un seul endroit pour toute l'appli : chaque texte affiché est corrigé (et traduit, voir Langue.cs) quand il entre dans la fenêtre.
        public static void InstallerTypo()
        {
            EventManager.RegisterClassHandler(typeof(TextBlock), FrameworkElement.LoadedEvent, new RoutedEventHandler(TypoCharge));
            InstallerRecherche();
        }

        // Champs de recherche (style « Recherche », Fenetre.xaml) : la petite croix et Échap effacent ce qui est écrit,
        // dans toutes les pages et fenêtres. La recherche se relance d'elle-même (TextChanged).
        static void InstallerRecherche()
        {
            EventManager.RegisterClassHandler(typeof(Button), System.Windows.Controls.Primitives.ButtonBase.ClickEvent, new RoutedEventHandler(delegate (object s, RoutedEventArgs e)
            {
                var b = s as Button;
                var tb = b == null || b.Name != "EffacerRecherche" ? null : b.TemplatedParent as TextBox;
                if (tb == null) return;
                tb.Clear();
                tb.Focus();
                e.Handled = true;
            }));
            EventManager.RegisterClassHandler(typeof(TextBox), UIElement.KeyDownEvent, new KeyEventHandler(delegate (object s, KeyEventArgs e)
            {
                var tb = s as TextBox;
                if (e.Key != Key.Escape || tb == null || tb.Text.Length == 0 || tb.Template == null || tb.Template.FindName("EffacerRecherche", tb) == null) return;
                tb.Clear();
                e.Handled = true;
            }));
        }
        // Nom de fichier ou chemin : affiché tel quel, jamais traduit ni corrigé (un dossier « Jeux » reste « Jeux » en anglais).
        public static readonly object Brut = new object();
        public static TextBlock NomBrut(string nom, string couleur, double taille)
        {
            var t = Texte("", couleur, taille);
            t.Tag = Brut;
            t.Text = nom ?? "";
            t.TextWrapping = TextWrapping.NoWrap;
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            return t;
        }
        static void TypoCharge(object sender, RoutedEventArgs e)
        {
            var tb = sender as TextBlock;
            if (tb == null || ReferenceEquals(tb.Tag, Brut)) return;
            try { TypoInlines(tb.Inlines); } catch { }
        }
        static void TypoInlines(System.Windows.Documents.InlineCollection liste)
        {
            foreach (var i in liste)
            {
                var r = i as System.Windows.Documents.Run;
                if (r != null)
                {
                    string t = L.T(r.Text);
                    if (!string.Equals(t, r.Text, StringComparison.Ordinal)) r.Text = t;
                    continue;
                }
                var sp = i as System.Windows.Documents.Span;
                if (sp != null) TypoInlines(sp.Inlines);
            }
        }

        public static TextBlock Texte(string texte, string couleur, double taille, Thickness marge)
        {
            var tb = new TextBlock();
            tb.Text = L.T(texte ?? "");
            tb.TextWrapping = TextWrapping.Wrap;
            tb.Foreground = Coul.P(couleur);
            tb.FontSize = taille;
            tb.Margin = marge;
            return tb;
        }
        public static TextBlock Texte(string texte, string couleur, double taille) { return Texte(texte, couleur, taille, new Thickness(0)); }
        public static TextBlock Texte(string texte) { return Texte(texte, Coul.Sous, Police.Corps, new Thickness(0)); }
        public static TextBlock Gras(string texte, string couleur, double taille)
        {
            var t = Texte(texte, couleur, taille);
            t.FontWeight = FontWeights.SemiBold;
            return t;
        }
        // Nom technique d'un service, en petit et en gris, à la suite d'un titre.
        public static System.Windows.Documents.Run NomTechnique(string nom)
        {
            var r = new System.Windows.Documents.Run("   " + nom);
            r.FontWeight = FontWeights.Normal;
            r.FontSize = Police.Petit;
            r.Foreground = Coul.P(Coul.Discret);
            return r;
        }
        public static TextBlock Titre(string texte, double taille)
        {
            var t = Gras(texte, Coul.Texte, taille);
            t.FontFamily = Titres;
            return t;
        }

        public static TextBlock Glyphe(string code, double taille, string couleur)
        {
            var tb = new TextBlock();
            tb.Text = Chr(code);
            tb.FontFamily = Icones;
            tb.FontSize = taille;
            if (couleur != null) tb.Foreground = Coul.P(couleur);
            tb.VerticalAlignment = VerticalAlignment.Center;
            return tb;
        }

        // Pastille arrondie avec un point de couleur.
        public static Border Pastille(string texte, string couleur)
        {
            var b = new Border();
            b.CornerRadius = new CornerRadius(6);
            b.Padding = new Thickness(8, 2, 8, 2);
            b.Margin = new Thickness(0, 0, 6, 4);
            b.VerticalAlignment = VerticalAlignment.Center;
            b.HorizontalAlignment = HorizontalAlignment.Left;
            var sp = new StackPanel();
            sp.Orientation = Orientation.Horizontal;
            var point = new Border();
            point.Width = 6; point.Height = 6;
            point.CornerRadius = new CornerRadius(2);
            point.Margin = new Thickness(0, 0, 6, 0);
            point.VerticalAlignment = VerticalAlignment.Center;
            var tb = Texte(texte, couleur, Police.Petit);
            tb.FontWeight = FontWeights.SemiBold;
            tb.TextWrapping = TextWrapping.NoWrap;
            sp.Children.Add(point);
            sp.Children.Add(tb);
            b.Child = sp;
            MajPastille(b, texte, couleur);
            return b;
        }
        public static void MajPastille(Border b, string texte, string couleur)
        {
            if (b == null) return;
            b.Background = Coul.PA(couleur, 0x24);
            var sp = b.Child as StackPanel;
            if (sp == null || sp.Children.Count < 2) return;
            ((Border)sp.Children[0]).Background = Coul.P(couleur);
            var tb = (TextBlock)sp.Children[1];
            tb.Text = L.T(texte);
            tb.Foreground = Coul.P(couleur);
        }

        public static Button Bouton(string texte, Action clic, string style, string glyphe)
        {
            var b = new Button();
            var st = Style(style ?? "Bouton");
            if (st != null) b.Style = st;
            if (glyphe != null)
            {
                var sp = new StackPanel();
                sp.Orientation = Orientation.Horizontal;
                var g = Glyphe(glyphe, 13, null);
                g.Margin = new Thickness(0, 0, 8, 0);
                var t = new TextBlock();
                t.Text = L.T(texte);
                t.FontSize = Police.Corps;
                t.VerticalAlignment = VerticalAlignment.Center;
                sp.Children.Add(g);
                sp.Children.Add(t);
                b.Content = sp;
            }
            else b.Content = L.T(texte);
            if (texte != null) System.Windows.Automation.AutomationProperties.SetName(b, L.T(texte));
            if (clic != null) b.Click += delegate { Proteger(clic); };
            if (style == "BoutonLien")
            {
                // Un lien se souligne au survol (son texte peut changer : on le cherche à chaque fois).
                b.MouseEnter += delegate { Souligner(b, true); };
                b.MouseLeave += delegate { Souligner(b, false); };
            }
            return b;
        }
        public static Button Bouton(string texte, Action clic) { return Bouton(texte, clic, null, null); }

        static void Souligner(Button b, bool oui)
        {
            var s = b.Content as string;
            if (s != null) { var tb = new TextBlock(); tb.Text = s; b.Content = tb; }
            var t = b.Content as TextBlock;
            var sp = b.Content as StackPanel;
            if (t == null && sp != null && sp.Children.Count > 1) t = sp.Children[sp.Children.Count - 1] as TextBlock;
            if (t != null) t.TextDecorations = oui ? TextDecorations.Underline : null;
        }

        public static Button BoutonIcone(string glyphe, string infobulle, Action clic)
        {
            var b = new Button();
            var st = Style("BoutonIcone");
            if (st != null) b.Style = st;
            b.Content = Chr(glyphe);
            b.ToolTip = L.T(infobulle);
            System.Windows.Automation.AutomationProperties.SetName(b, L.T(infobulle ?? ""));   // lu par le lecteur d'écran
            if (clic != null) b.Click += delegate { Proteger(clic); };
            return b;
        }

        // « Détails » d'une ligne de liste : un chevron discret (infobulle « Détails »), collé à l'interrupteur ou au bouton.
        // Un seul bouton bordé répété sur chaque ligne faisait du bruit ; le nom de la ligne déplie aussi.
        public static Button BoutonDetails(string nom, Action clic)
        {
            var b = BoutonIcone("E70D", "Détails", clic);
            b.Margin = new Thickness(0, 0, 6, 0);
            b.VerticalAlignment = VerticalAlignment.Center;
            System.Windows.Automation.AutomationProperties.SetName(b, L.T("Détails") + " : " + L.T(nom ?? ""));
            return b;
        }
        public static void MajDetails(Button b, bool ouvert)
        {
            if (b == null) return;
            b.Content = Chr(ouvert ? "E70E" : "E70D");
            b.ToolTip = L.T(ouvert ? "Moins" : "Détails");
        }
        // Le nom et la phrase d'une ligne déplient aussi « Détails ».
        public static void DeplieAuClic(FrameworkElement zone, Action clic)
        {
            zone.Cursor = System.Windows.Input.Cursors.Hand;
            zone.MouseLeftButtonUp += delegate (object o, System.Windows.Input.MouseButtonEventArgs e) { e.Handled = true; Proteger(clic); };
        }

        public static Border Carte(Thickness marge, Thickness rembourrage)
        {
            var c = new Border();
            c.Background = Coul.P(Coul.Carte);
            c.BorderBrush = Coul.P(Coul.Bord);
            c.BorderThickness = new Thickness(1);
            c.CornerRadius = new CornerRadius(12);
            c.Padding = rembourrage;
            c.Margin = marge;
            return c;
        }
        public static Border Carte() { return Carte(new Thickness(0, 0, 0, 6), new Thickness(14, 10, 14, 10)); }

        public static void Survol(Border b) { Survol(b, Coul.Carte); }
        public static void Survol(Border b, string normal)
        {
            b.MouseEnter += delegate { b.Background = Coul.P(Coul.Survol); };
            b.MouseLeave += delegate { b.Background = Coul.P(normal); };
        }
        public static void Survol(Panel b, string normal)
        {
            b.MouseEnter += delegate { b.Background = Coul.P(Coul.Survol); };
            b.MouseLeave += delegate { b.Background = Coul.P(normal); };
        }

        static readonly GridLengthConverter convLongueur = new GridLengthConverter();
        public static Grid Grille(params string[] colonnes)
        {
            var g = new Grid();
            foreach (string l in colonnes)
            {
                var c = new ColumnDefinition();
                c.Width = (GridLength)convLongueur.ConvertFromInvariantString(l);
                g.ColumnDefinitions.Add(c);
            }
            return g;
        }
        public static void Lignes(Grid g, params string[] hauteurs)
        {
            foreach (string h in hauteurs)
            {
                var r = new RowDefinition();
                r.Height = (GridLength)convLongueur.ConvertFromInvariantString(h);
                g.RowDefinitions.Add(r);
            }
        }
        public static T Cellule<T>(Grid g, T e, int colonne) where T : UIElement
        {
            Grid.SetColumn(e, colonne);
            g.Children.Add(e);
            return e;
        }
        public static T Rang<T>(Grid g, T e, int ligne) where T : UIElement
        {
            Grid.SetRow(e, ligne);
            g.Children.Add(e);
            return e;
        }
        public static StackPanel Pile(Orientation o)
        {
            var sp = new StackPanel();
            sp.Orientation = o;
            return sp;
        }

        public static string Resume(string texte, int max)
        {
            if (string.IsNullOrEmpty(texte)) return "";
            string t = texte.Split('\n')[0].TrimEnd('\r');
            if (t.Length > max) t = t.Substring(0, max).TrimEnd() + "…";
            return t;
        }
        public static string Resume(string texte) { return Resume(texte, 120); }

        // Pastille carrée pleine de la couleur d'une rubrique, glyphe foncé (menu, en-têtes) : couleurs fixes, comme les tuiles de l'Accueil.
        public static Border PastilleRubrique(string glyphe, string couleur, double taille, double rayon, double tailleGlyphe)
        {
            var b = new Border();
            b.Width = taille; b.Height = taille;
            b.CornerRadius = new CornerRadius(rayon);
            b.Background = Coul.Fixe(couleur);
            b.VerticalAlignment = VerticalAlignment.Center;
            var g = Glyphe(glyphe, tailleGlyphe, null);
            g.Foreground = Coul.Fixe(Coul.Encre);
            g.HorizontalAlignment = HorizontalAlignment.Center;
            b.Child = g;
            return b;
        }

        // Risque écrit en toutes lettres avec un petit carré de couleur (« Sans risque », « Prudence », « Risqué »).
        public static StackPanel Risque(string niveau)
        {
            var sp = new StackPanel();
            sp.Orientation = Orientation.Horizontal;
            sp.VerticalAlignment = VerticalAlignment.Center;
            var carre = new Border();
            carre.Width = 8; carre.Height = 8;
            carre.CornerRadius = new CornerRadius(2);
            carre.Background = Coul.P(Coul.Niveau(niveau));
            carre.Margin = new Thickness(0, 1, 6, 0);
            carre.VerticalAlignment = VerticalAlignment.Center;
            var t = Texte(Coul.NomNiveau(niveau), Coul.Niveau(niveau), Police.Petit);
            t.FontWeight = FontWeights.SemiBold;
            t.TextWrapping = TextWrapping.NoWrap;
            sp.Children.Add(carre);
            sp.Children.Add(t);
            return sp;
        }

        // « 1 réglage », « 3 réglages » : jamais de « réglage(s) ».
        public static string Pluriel(int n, string un, string plusieurs) { return n + " " + (n > 1 ? plusieurs : un); }

        // Icône carrée de couleur (glyphe au centre), comme sur les lignes et les cartes.
        public static Border Icone(string glyphe, string couleur, double taille, double rayon, double tailleGlyphe)
        {
            var b = new Border();
            b.Width = taille; b.Height = taille;
            b.CornerRadius = new CornerRadius(Math.Min(rayon, Math.Round(taille * 0.28)));   // carré arrondi, jamais un rond
            b.Background = Coul.PA(couleur, 0x1E);
            var g = Glyphe(glyphe, tailleGlyphe, couleur);
            g.HorizontalAlignment = HorizontalAlignment.Center;
            b.Child = g;
            return b;
        }

        // Questions et messages : fenêtre de Tweakium (Boites.cs), plus jamais la boîte de message de Windows.
        public static MessageBoxResult Question(string texte, string titre, MessageBoxButton boutons, MessageBoxImage image)
        {
            return Boite.Question(texte, titre, boutons, image);
        }
        public static bool Oui(string texte, MessageBoxImage image)
        {
            return Question(texte, "Tweakium", MessageBoxButton.YesNo, image) == MessageBoxResult.Yes;
        }
        public static bool Oui(string texte) { return Oui(texte, MessageBoxImage.Question); }

        // Une erreur dans un clic ne doit jamais fermer l'application : elle va dans le journal.
        public static void Proteger(Action a)
        {
            try { a(); }
            catch (Exception e) { Journal.Ecrire("Erreur : " + e.Message, "Erreur"); Programme.Trace(e.ToString()); }
        }

        // Exécute plus tard sur le fil de l'interface (priorité normale).
        public static void Plus_tard(Action a)
        {
            if (Application.Current == null) return;
            Application.Current.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(delegate { Proteger(a); }));
        }
        public static void SurUI(Action a)
        {
            if (Application.Current == null) return;
            if (Application.Current.Dispatcher.CheckAccess()) Proteger(a);
            else Application.Current.Dispatcher.BeginInvoke(new Action(delegate { Proteger(a); }));
        }
        // Travail en arrière-plan puis suite sur l'interface.
        public static void Fond(Action travail, Action fin)
        {
            var t = new System.Threading.Thread(delegate ()
            {
                try { travail(); }
                catch (Exception e) { Programme.Trace("Tâche de fond : " + e); }
                if (fin != null) SurUI(fin);
            });
            t.IsBackground = true;
            t.Start();
        }
        // Même chose sur un fil STA (objets COM de Windows : Windows Update, planificateur de tâches, raccourcis).
        public static void FondSta(Action travail, Action fin)
        {
            var t = new System.Threading.Thread(delegate ()
            {
                try { travail(); }
                catch (Exception e) { Programme.Trace("Tâche de fond : " + e); }
                if (fin != null) SurUI(fin);
            });
            t.SetApartmentState(System.Threading.ApartmentState.STA);
            t.IsBackground = true;
            t.Start();
        }

        // Ouvre une adresse web dans le navigateur, SANS les droits administrateur (via l'explorateur).
        public static void Lien(string url)
        {
            if (string.IsNullOrEmpty(url)) return;
            if (!url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) && !url.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            {
                Journal.Ecrire("Adresse refusée : " + url, "Attention");
                return;
            }
            url = LienLangue(url);
            try { Process.Start("explorer.exe", "\"" + url + "\""); }
            catch (Exception e) { Journal.Ecrire("Impossible d'ouvrir " + url + " : " + e.Message, "Erreur"); }
        }
        // Sites de Microsoft et de Nvidia : la page dans la langue de Tweakium plutôt qu'en français.
        public static string LienLangue(string url)
        {
            if (L.Fr || url == null || url.IndexOf("/fr-fr/", StringComparison.OrdinalIgnoreCase) < 0) return url;
            string loc = L.Code == "es" ? "es-es" : L.Code == "pt" ? "pt-br" : L.Code == "de" ? "de-de" : "en-us";
            if (url.IndexOf("microsoft.com", StringComparison.OrdinalIgnoreCase) < 0 && url.IndexOf("nvidia.com", StringComparison.OrdinalIgnoreCase) < 0) return url;
            return System.Text.RegularExpressions.Regex.Replace(url, "/fr-fr/", "/" + loc + "/", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        }
        public static void Explorer(string dossier)
        {
            try { Process.Start("explorer.exe", "\"" + dossier + "\""); } catch (Exception e) { Journal.Ecrire(e.Message, "Erreur"); }
        }
        public static void Lancer(string fichier, string arguments)
        {
            try
            {
                if (string.IsNullOrEmpty(arguments)) Process.Start(fichier);
                else Process.Start(fichier, arguments);
            }
            catch (Exception e) { Journal.Ecrire("Impossible de lancer " + fichier + " : " + e.Message, "Erreur"); }
        }

        // Lance du code PowerShell sans fenêtre : son texte va dans le journal du bas (voir Silencieux).
        // toujours = action qui ne modifie pas Windows (téléchargement, lecture…) : faite aussi en simulation.
        public static void FenetrePS(string titre, string code, bool toujours)
        {
            if (Programme.Simulation && !toujours)
            {
                Journal.Ecrire("(simulation) « " + titre + " » non lancé : cette action modifie Windows. Relance sans simulation pour la faire vraiment.", "Attention");
                return;
            }
            Silencieux.Lancer(titre, code);
        }
        public static string PSChaine(string s) { return "'" + (s ?? "").Replace("'", "''") + "'"; }

        // Boîte de saisie de texte simple (renvoie null si annulé).
        public static string Saisie(string titre, string question, string defaut)
        {
            var w = NouvelleFenetre(titre, 480);
            var sp = new StackPanel();
            sp.Margin = new Thickness(22, 18, 22, 18);
            sp.Children.Add(Texte(question, Coul.Sous, Police.Corps, new Thickness(0, 0, 0, 10)));
            var tb = new TextBox();
            tb.Text = defaut ?? "";
            tb.Padding = new Thickness(8, 6, 8, 6);
            tb.Background = Coul.P(Coul.Surface);
            tb.Foreground = Coul.P(Coul.Texte);
            tb.BorderBrush = Coul.P(Coul.Bord);
            tb.CaretBrush = Coul.P(Coul.Texte);
            sp.Children.Add(tb);
            var bas = Pile(Orientation.Horizontal);
            bas.HorizontalAlignment = HorizontalAlignment.Right;
            bas.Margin = new Thickness(0, 16, 0, 0);
            bas.Children.Add(Bouton("Annuler", delegate { w.DialogResult = false; }, null, "E711"));
            var ok = Bouton("OK", delegate { w.DialogResult = true; }, "BoutonAccent", "E73E");
            ok.IsDefault = true;
            ok.Margin = new Thickness(0);
            bas.Children.Add(ok);
            sp.Children.Add(bas);
            w.Content = sp;
            w.Loaded += delegate { tb.Focus(); tb.SelectAll(); };
            return w.ShowDialog() == true ? tb.Text : null;
        }

        // Fenêtre de dialogue dans le style de Tweakium (sans cadre Windows, voile sur la fenêtre principale).
        public static Window NouvelleFenetre(string titre, double largeur)
        {
            var w = new FenetreTweakium();
            w.Title = titre;
            w.Width = largeur + 2 * FenetreTweakium.Marge;
            return w;
        }

        // Barre de titre aux couleurs du thème (Windows 11).
        public static void BarreSombre(Window w)
        {
            try
            {
                IntPtr h = new System.Windows.Interop.WindowInteropHelper(w).Handle;
                if (h == IntPtr.Zero) return;
                int v = Apparence.Clair ? 0 : 1; Dwm.DwmSetWindowAttribute(h, 20, ref v, 4);
                Color f = Coul.T(Coul.Barre);
                int c = f.R | (f.G << 8) | (f.B << 16); Dwm.DwmSetWindowAttribute(h, 35, ref c, 4);
                Color t = Coul.T(Coul.Texte);
                int ct = t.R | (t.G << 8) | (t.B << 16); Dwm.DwmSetWindowAttribute(h, 36, ref ct, 4);
            }
            catch { }
        }

        public static string Taille(long octets)
        {
            if (octets >= 1L << 30) return (octets / (double)(1L << 30)).ToString("0.0", L.Culture) + " " + L.Go;
            if (octets >= 1L << 20) return (octets / (double)(1L << 20)).ToString("0", L.Culture) + " " + L.Mo;
            return (octets / 1024.0).ToString("0", L.Culture) + " " + L.Ko;
        }
    }

    // ----- Journal (zone du bas + fichier journal.txt, même format que le moteur) -----
    public static class Journal
    {
        public static TextBox Boite;
        public static Action<string> SurAlerte;
        static readonly object verrou = new object();
        static int nbLignes;   // lignes affichées dans la zone du journal
        public static string Fichier { get { return System.IO.Path.Combine(Programme.Dossier, "journal.txt"); } }

        public static void Ecrire(string message) { Ecrire(message, "Info"); }
        public static void Ecrire(string message, string niveau)
        {
            string ligne = string.Format("{0}  [{1}]  {2}", DateTime.Now.ToString("HH:mm:ss"), L.T(niveau), L.T(message));
            Fichier_(DateTime.Now.ToString("yyyy-MM-dd ") + ligne);
            Montrer(ligne, niveau);
        }
        // Ligne déjà formatée (venant du moteur, qui l'a déjà écrite dans le fichier) : traduite à l'affichage.
        static readonly System.Text.RegularExpressions.Regex debutLigne = new System.Text.RegularExpressions.Regex(@"^(\d\d:\d\d:\d\d\s+\[)([^\]]+)(\]\s+)(.*)$", System.Text.RegularExpressions.RegexOptions.Singleline);
        public static void Afficher(string ligne, string niveau)
        {
            if (!L.Fr && ligne != null)
            {
                var m = debutLigne.Match(ligne);
                ligne = m.Success ? m.Groups[1].Value + L.T(m.Groups[2].Value) + m.Groups[3].Value + L.T(m.Groups[4].Value) : L.T(ligne);
            }
            Montrer(ligne, niveau);
        }
        static void Montrer(string ligne, string niveau)
        {
            U.SurUI(delegate
            {
                if (Boite == null) return;
                Boite.AppendText(ligne + Environment.NewLine);
                nbLignes += 1;
                foreach (char ch in ligne) if (ch == '\n') nbLignes++;
                // Au-delà de 1 200 lignes, seules les 1 000 dernières restent à l'écran (le fichier journal garde tout).
                if (nbLignes > 1200)
                {
                    string t = Boite.Text;
                    int coupe = 0;
                    for (int i = nbLignes - 1000; i > 0; i--) { int p = t.IndexOf('\n', coupe); if (p < 0) break; coupe = p + 1; }
                    Boite.Text = L.T("(lignes plus anciennes : voir le fichier journal.txt)") + Environment.NewLine + t.Substring(coupe);
                    nbLignes = 1001;
                }
                Boite.ScrollToEnd();
                if ((niveau == "Erreur" || niveau == "Attention") && SurAlerte != null) SurAlerte(niveau);
            });
        }
        static void Fichier_(string ligne)
        {
            try
            {
                lock (verrou)
                {
                    using (var fs = new FileStream(Fichier, FileMode.Append, FileAccess.Write, FileShare.ReadWrite))
                    using (var sw = new StreamWriter(fs, new UTF8Encoding(false))) sw.WriteLine(ligne);
                }
            }
            catch { }
        }
    }

    // ----- Registre -----
    public static class Reg
    {
        // « HKLM:\SOFTWARE\... », « HKCU:\... », « Registry::HKEY_USERS\... » -> (racine, sous-clé).
        public static RegistryKey Racine(string chemin, out string sous)
        {
            sous = "";
            if (string.IsNullOrEmpty(chemin)) return null;
            string c = chemin.Trim();
            if (c.StartsWith("Registry::", StringComparison.OrdinalIgnoreCase)) c = c.Substring(10);
            if (c.StartsWith("Microsoft.PowerShell.Core\\Registry::", StringComparison.OrdinalIgnoreCase)) c = c.Substring(37);
            int i = c.IndexOf('\\');
            string tete = i < 0 ? c : c.Substring(0, i);
            sous = i < 0 ? "" : c.Substring(i + 1).Trim('\\');
            switch (tete.TrimEnd(':').ToUpperInvariant())
            {
                case "HKLM": case "HKEY_LOCAL_MACHINE": return RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
                case "HKCU": case "HKEY_CURRENT_USER": return RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64);
                case "HKCR": case "HKEY_CLASSES_ROOT": return RegistryKey.OpenBaseKey(RegistryHive.ClassesRoot, RegistryView.Registry64);
                case "HKU": case "HKEY_USERS": return RegistryKey.OpenBaseKey(RegistryHive.Users, RegistryView.Registry64);
                case "HKCC": case "HKEY_CURRENT_CONFIG": return RegistryKey.OpenBaseKey(RegistryHive.CurrentConfig, RegistryView.Registry64);
            }
            return null;
        }
        public static RegistryKey Ouvrir(string chemin) { return Ouvrir(chemin, false); }
        public static RegistryKey Ouvrir(string chemin, bool ecriture)
        {
            string sous;
            RegistryKey r = Racine(chemin, out sous);
            if (r == null) return null;
            try
            {
                if (sous.Length == 0) return r;
                RegistryKey k = r.OpenSubKey(sous, ecriture);
                r.Dispose();
                return k;
            }
            catch { r.Dispose(); return null; }
        }
        public static RegistryKey Creer(string chemin)
        {
            string sous;
            RegistryKey r = Racine(chemin, out sous);
            if (r == null) return null;
            try { RegistryKey k = sous.Length == 0 ? r : r.CreateSubKey(sous); if (k != r) r.Dispose(); return k; }
            catch { r.Dispose(); return null; }
        }
        public static bool Existe(string chemin)
        {
            using (var k = Ouvrir(chemin)) return k != null;
        }
        public static object Valeur(string chemin, string nom)
        {
            try { using (var k = Ouvrir(chemin)) return k == null ? null : k.GetValue(nom, null, RegistryValueOptions.DoNotExpandEnvironmentNames); }
            catch { return null; }
        }
        public static int? Entier(string chemin, string nom)
        {
            object o = Valeur(chemin, nom);
            if (o is int) return (int)o;
            if (o is long) return (int)(long)o;
            return null;
        }
        public static string Chaine(string chemin, string nom)
        {
            object o = Valeur(chemin, nom);
            return o == null ? null : Convert.ToString(o, CultureInfo.InvariantCulture);
        }
        public static bool AValeur(RegistryKey k, string nom)
        {
            foreach (string n in k.GetValueNames()) if (string.Equals(n, nom, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
        public static string[] SousCles(string chemin)
        {
            try { using (var k = Ouvrir(chemin)) return k == null ? new string[0] : k.GetSubKeyNames(); }
            catch { return new string[0]; }
        }

        // Valeur lue -> texte, comme PowerShell ([string] d'un tableau = éléments séparés par des espaces).
        public static string EnTexte(object o)
        {
            if (o == null) return "";
            var b = o as byte[];
            if (b != null) return string.Join(" ", b.Select(x => x.ToString(CultureInfo.InvariantCulture)).ToArray());
            var s = o as string[];
            if (s != null) return string.Join(" ", s);
            return Convert.ToString(o, CultureInfo.InvariantCulture);
        }
        public static long? Nombre(string s)
        {
            if (s == null) return null;
            s = s.Trim();
            long v;
            if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                ulong u;
                if (ulong.TryParse(s.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out u)) return unchecked((long)u);
                return null;
            }
            if (long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) return v;
            double d;
            if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out d)) return (long)Math.Round(d);
            return null;
        }
        // Valeur attendue (texte ou liste de textes du catalogue) convertie dans le type de la valeur trouvée.
        public static string Attendu(object valeur, RegistryValueKind type)
        {
            var liste = new List<string>();
            var tab = valeur as IList;
            if (valeur is string) liste.Add((string)valeur);
            else if (tab != null) foreach (object x in tab) liste.Add(Convert.ToString(x, CultureInfo.InvariantCulture));
            else if (valeur != null) liste.Add(Convert.ToString(valeur, CultureInfo.InvariantCulture));
            switch (type)
            {
                case RegistryValueKind.DWord:
                    {
                        if (liste.Count != 1) return null;
                        long? n = Nombre(liste[0]);
                        if (n == null || n.Value > uint.MaxValue || n.Value < int.MinValue) return null;
                        return unchecked((int)n.Value).ToString(CultureInfo.InvariantCulture);
                    }
                case RegistryValueKind.QWord:
                    {
                        if (liste.Count != 1) return null;
                        long? n = Nombre(liste[0]);
                        return n == null ? null : n.Value.ToString(CultureInfo.InvariantCulture);
                    }
                case RegistryValueKind.Binary:
                    {
                        var r = new List<string>();
                        foreach (string x in liste)
                        {
                            long? n = Nombre(x);
                            if (n == null || n.Value < 0 || n.Value > 255) return null;
                            r.Add(n.Value.ToString(CultureInfo.InvariantCulture));
                        }
                        return string.Join(" ", r.ToArray());
                    }
                default:
                    return string.Join(" ", liste.ToArray());
            }
        }
        // Test-ValeurRegistre : la valeur existe et vaut déjà ce que l'outil écrirait.
        public static bool Teste(string chemin, string nom, object valeur)
        {
            try
            {
                using (var k = Ouvrir(chemin))
                {
                    if (k == null || !AValeur(k, nom)) return false;
                    RegistryValueKind type = k.GetValueKind(nom);
                    string attendu = Attendu(valeur, type);
                    if (attendu == null) return false;
                    return string.Equals(EnTexte(k.GetValue(nom)), attendu, StringComparison.OrdinalIgnoreCase);
                }
            }
            catch { return false; }
        }
        // Opération « Supprimer » : déjà faite si la valeur (ou la clé) n'existe pas.
        public static bool Absente(string chemin, string nom)
        {
            try { using (var k = Ouvrir(chemin)) return k == null || !AValeur(k, nom); }
            catch { return false; }
        }
    }

    // ----- Fonctions de Windows -----
    public static class Natif
    {
        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SystemParametersInfo(uint uiAction, uint uiParam, int[] pvParam, uint fWinIni);
    }

    public static class Dwm
    {
        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
    }

    public static class Texte
    {
        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
        private static extern int SHLoadIndirectString(string pszSource, StringBuilder pszOutBuf, int cchOutBuf, IntPtr ppvReserved);
        public static string Lire(string s)
        {
            if (string.IsNullOrEmpty(s) || s[0] != '@') return s;
            try { var sb = new StringBuilder(1024); return SHLoadIndirectString(s, sb, sb.Capacity, IntPtr.Zero) == 0 ? sb.ToString() : s; }
            catch { return s; }
        }
    }

    public static class Icones
    {
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        public static extern int ExtractIconEx(string lpszFile, int nIconIndex, IntPtr[] phiconLarge, IntPtr[] phiconSmall, int nIcons);
        [DllImport("user32.dll")]
        public static extern bool DestroyIcon(IntPtr hIcon);
    }
}
