// Tweakium : fenêtre principale (barre latérale, pages, panneau d'explication, journal).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Tweakium
{
    public class FenetrePrincipale
    {
        public static FenetrePrincipale Instance;
        int occupeMoteur, occupeScripts;
        string texteTelechargement;
        // Badge du bas : demandes du moteur + scripts cachés en cours + téléchargement d'ISO.
        void MajOccupation()
        {
            int n = occupeMoteur + occupeScripts + (texteTelechargement != null ? 1 : 0);
            badgeOccupe.Visibility = n > 0 ? Visibility.Visible : Visibility.Collapsed;
            if (texteTelechargement != null) texteOccupe.Text = texteTelechargement;
            else texteOccupe.Text = n > 1 ? "Travail en cours (" + n + ")…" : "Travail en cours…";
        }
        public Window Fenetre;
        public readonly List<Page> Pages = new List<Page>();
        public Page Courante;
        Grid zonePages;
        StackPanel navigation;
        TextBlock chargement;
        Border badgeOccupe;
        TextBlock texteOccupe;
        double echelle = 1.0;
        bool catalogueCharge;

        public FenetrePrincipale()
        {
            Instance = this;
            // Les couleurs écrites dans Fenetre.xaml (en version Noir) deviennent des ressources partagées :
            // elles suivent le thème choisi, à chaud.
            string xaml;
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Fenetre.xaml"))
            using (var lecteur = new StreamReader(s, Encoding.UTF8)) xaml = lecteur.ReadToEnd();
            var couleurs = new HashSet<string>();
            xaml = Regex.Replace(xaml, "\\b(Background|Foreground|BorderBrush|Fill|Stroke|Value|CaretBrush|SelectionBrush)=\"#([0-9A-Fa-f]{6})\"", delegate (Match m)
            {
                string h = m.Groups[2].Value.ToUpperInvariant();
                couleurs.Add(h);
                return m.Groups[1].Value + "=\"{DynamicResource C" + h + "}\"";
            });
            Fenetre = (Window)XamlReader.Parse(xaml);
            // Icône de la fenêtre et de la barre des tâches lue dans le .exe : Windows garde sinon en cache l'ancienne icône d'un fichier du même nom.
            try
            {
                var flux = Assembly.GetExecutingAssembly().GetManifestResourceStream("Tweakium.ico");
                if (flux != null) Fenetre.Icon = System.Windows.Media.Imaging.BitmapFrame.Create(flux, System.Windows.Media.Imaging.BitmapCreateOptions.None, System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
            }
            catch (Exception e) { Programme.Trace("Icône : " + e.Message); }
            couleursXaml.AddRange(couleurs);
            PoserCouleursXaml();
            U.Fenetre = Fenetre;
            ChoixTheme();
            Apparence.Surveiller();
            Apparence.Change += QuandTheme;
            QuandTheme();
            zonePages = (Grid)Fenetre.FindName("ZonePages");
            navigation = (StackPanel)Fenetre.FindName("Navigation");
            ((TextBlock)Fenetre.FindName("TexteVersion")).Text = Programme.Version;
            if (Programme.Simulation) ((Border)Fenetre.FindName("BadgeSimulation")).Visibility = Visibility.Visible;
            Detail.Init(Fenetre);
            PanneauProfil.Init(Fenetre);

            // Journal en bas : s'ouvre tout seul en cas d'erreur ou d'avertissement.
            Journal.Boite = (TextBox)Fenetre.FindName("Journal");
            var zoneJournal = (Border)Fenetre.FindName("ZoneJournal");
            var boutonJournal = (RadioButton)Fenetre.FindName("BoutonJournal");
            Journal.SurAlerte = delegate { zoneJournal.Visibility = Visibility.Visible; boutonJournal.IsChecked = true; };
            boutonJournal.Click += delegate
            {
                bool ouvert = zoneJournal.Visibility == Visibility.Visible;
                zoneJournal.Visibility = ouvert ? Visibility.Collapsed : Visibility.Visible;
                boutonJournal.IsChecked = !ouvert;
            };

            // Petit badge « travail en cours » (le moteur travaille, la fenêtre reste libre).
            var badgeSim = (Border)Fenetre.FindName("BadgeSimulation");
            var pied = badgeSim.Parent as StackPanel;
            badgeOccupe = new Border();
            badgeOccupe.Background = Coul.P(Coul.Survol);
            badgeOccupe.BorderBrush = Coul.P("#2E2E2E");
            badgeOccupe.BorderThickness = new Thickness(1);
            badgeOccupe.CornerRadius = new CornerRadius(8);
            badgeOccupe.Padding = new Thickness(12, 7, 12, 7);
            badgeOccupe.Margin = new Thickness(0, 0, 0, 8);
            badgeOccupe.Visibility = Visibility.Collapsed;
            var spo = U.Pile(Orientation.Horizontal);
            var go = U.Glyphe("E895", 12, Coul.Lilas);
            go.Margin = new Thickness(0, 0, 8, 0);
            var rot = new RotateTransform();
            go.RenderTransformOrigin = new Point(0.5, 0.5);
            go.RenderTransform = rot;
            var anim = new System.Windows.Media.Animation.DoubleAnimation(0, 360, new Duration(TimeSpan.FromSeconds(1.2)));
            anim.RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever;
            rot.BeginAnimation(RotateTransform.AngleProperty, anim);
            texteOccupe = U.Texte("Travail en cours…", Coul.Lilas, 12);
            spo.Children.Add(go); spo.Children.Add(texteOccupe);
            badgeOccupe.Child = spo;
            if (pied != null) pied.Children.Insert(0, badgeOccupe);
            Moteur.Occupation += delegate (int n) { occupeMoteur = n; MajOccupation(); };
            Silencieux.Occupation += delegate (int n) { occupeScripts = n; MajOccupation(); };
            Telechargements.Avancement += delegate (string texte) { texteTelechargement = texte; MajOccupation(); };

            chargement = U.Texte("Chargement du catalogue…", Coul.Discret, 14);
            chargement.HorizontalAlignment = HorizontalAlignment.Center;
            chargement.VerticalAlignment = VerticalAlignment.Center;
            zonePages.Children.Add(chargement);

            RestaurerPlace();
            Fenetre.Closing += delegate { EnregistrerPlace(); };
            Fenetre.PreviewKeyDown += Clavier;
            Fenetre.SourceInitialized += delegate { U.BarreSombre(Fenetre); };
            Fenetre.SizeChanged += delegate { Adapter(); };
            Fenetre.ContentRendered += delegate { Programme.Ecran.Fermer(); Programme.Trace("fenêtre affichée"); Demarrer(); };
            Statuts.Changes += delegate
            {
                foreach (var p in Pages) if (p.Construite) { try { p.Actualiser(); } catch (Exception e) { Programme.Trace("Actualiser " + p.Cle + " : " + e); } }
                MajNombres();
            };
            Selection.Changee += delegate { foreach (var p in Pages) if (p.Construite) { try { p.MajCompteur(); } catch { } } };
        }

        // Même interface quelle que soit la taille de l'écran : le panneau de droite s'affine ou se cache sur les
        // petits écrans, et l'ensemble n'est réduit que légèrement (jamais sous 90 %).
        void Adapter()
        {
            var racine = Fenetre.Content as FrameworkElement;
            double l = Fenetre.ActualWidth;
            if (racine == null || l <= 0) return;
            var colonne = (ColumnDefinition)Fenetre.FindName("ColonneDetail");
            var panneau = (Border)Fenetre.FindName("PanneauDetail");
            if (l < 1280 || (Courante != null && Courante.SansDetail)) { colonne.Width = new GridLength(0); panneau.Visibility = Visibility.Collapsed; }
            else { colonne.Width = new GridLength(l < 1700 ? 300 : 370); panneau.Visibility = Visibility.Visible; }
            double e = Math.Max(0.9, Math.Min(1.0, l / 1700.0));
            if (Math.Abs(e - echelle) < 0.005 && racine.LayoutTransform is ScaleTransform) return;
            echelle = e;
            racine.LayoutTransform = new ScaleTransform(e, e);
        }

        void Demarrer()
        {
            Etat.LireFichier();
            U.Fond(Materiel.Detecter, delegate
            {
                Programme.Trace("matériel détecté");
                foreach (var p in Pages) if (p.Construite) { try { p.QuandMateriel(); } catch (Exception e) { Programme.Trace("QuandMateriel : " + e); } }
                if (catalogueCharge) Statuts.Rafraichir();
            });
            string cache = Cat.FichierCache;
            // Anciennes versions du catalogue : supprimées.
            try
            {
                string dossier = System.IO.Path.GetDirectoryName(cache);
                if (Directory.Exists(dossier))
                    foreach (string f in Directory.GetFiles(dossier, "catalogue-*"))
                        if (!string.Equals(f, cache, StringComparison.OrdinalIgnoreCase)) { try { File.Delete(f); } catch { } }
            }
            catch { }
            bool enCache = File.Exists(cache);
            if (enCache) ChargerCatalogue(cache, false);
            else chargement.Text = "Préparation du catalogue (premier lancement de cette version, quelques secondes)…";
            Moteur.Demarrer(delegate (bool pret)
            {
                if (!pret)
                {
                    Journal.Ecrire("Le moteur PowerShell n'a pas pu démarrer : " + Moteur.Erreur + ". Les pages s'affichent, mais rien ne peut être appliqué. Détail : " + Programme.FichierTrace, "Erreur");
                    if (!enCache) chargement.Text = "Le catalogue n'a pas pu être préparé : " + Moteur.Erreur;
                    return;
                }
                if (!enCache)
                {
                    Moteur.ExporterCatalogue(cache, delegate (bool ok)
                    {
                        if (ok) ChargerCatalogue(cache, true);
                        else chargement.Text = "Le catalogue n'a pas pu être préparé : " + Moteur.Erreur + "\nDétail : " + Programme.FichierTrace;
                    });
                }
            });
        }

        void ChargerCatalogue(string fichier, bool supprimerSiErreur)
        {
            bool ok = false;
            string erreur = null;
            U.Fond(delegate
            {
                try { ok = Cat.Charger(J.LireFichier(fichier)); }
                catch (Exception e) { erreur = e.Message; Programme.Trace("Catalogue illisible : " + e); }
            }, delegate
            {
                if (!ok)
                {
                    try { File.Delete(fichier); } catch { }
                    chargement.Text = "Catalogue illisible (" + erreur + "). Relance Tweakium : il sera refait.";
                    return;
                }
                Programme.Trace("catalogue chargé : " + Cat.Reglages.Count + " réglages");
                catalogueCharge = true;
                CreerPages();
                Statuts.Rafraichir();
                Statuts.LireAppx();
            });
        }

        void CreerPages()
        {
            zonePages.Children.Remove(chargement);
            // Menu rangé par groupes : Réglages, Logiciels, Windows, Tweakium.
            Ajouter(new PageAccueil(), null);
            foreach (var th in Cat.Themes) Ajouter(new PageTheme(th), "Réglages");
            Ajouter(new PageServices(), "Réglages");
            Ajouter(new PageLogiciels(), "Logiciels");
            Ajouter(new PageDesinstaller(), "Logiciels");
            Ajouter(new PagePilotes(), "Logiciels");
            Ajouter(new PageReinstallation(), "Windows");
            Ajouter(new PageApres(), "Windows");
            Ajouter(new PageDemarrage(), "Windows");
            Ajouter(new PageMesures(), "Windows");
            Ajouter(new PageMenu(), "Windows");
            Ajouter(new PageOutils(), "Windows");
            Ajouter(new PageCredits(), "Tweakium");
            Ajouter(new PageAPropos(), "Tweakium");
            MajNombres();
            // Rouvre la page où tu étais la dernière fois (sinon l'Accueil).
            Montrer(pageAuDemarrage != null && PageDe(pageAuDemarrage) != null ? pageAuDemarrage : "Accueil");
            if (pastilleEnAttente != null) { Pastille(pastilleEnAttente[0], pastilleEnAttente[1]); pastilleEnAttente = null; }
            Programme.Trace("pages prêtes");
            if (Captures.Dossier != null) Captures.Lancer(this);
            if (AutoTest.Fichier != null) AutoTest.Lancer(this);
            // Une fois tout affiché : lectures longues faites en arrière-plan à l'avance (menu clic droit).
            var m = new DispatcherTimer(DispatcherPriority.ApplicationIdle);
            m.Interval = TimeSpan.FromSeconds(2);
            m.Tick += delegate { m.Stop(); foreach (var p in Pages) { try { p.PreparerEnAvance(); } catch { } } };
            m.Start();
        }

        string dernierGroupe;
        void Ajouter(Page p, string groupe)
        {
            p.Groupe = groupe;
            Pages.Add(p);
            p.Grille.Visibility = Visibility.Collapsed;
            zonePages.Children.Add(p.Grille);
            // Titre de groupe dans le menu (« Réglages », « Logiciels »…), au premier élément du groupe.
            if (groupe != null && groupe != dernierGroupe)
            {
                var tg = U.Texte(groupe, Coul.Discret, 12, new Thickness(12, 18, 0, 6));
                navigation.Children.Add(tg);
            }
            dernierGroupe = groupe;
            // Entrée de navigation : texte seul ; le libellé et le nombre prennent la couleur du bouton
            // (gris clair, noir sur la pilule blanche quand la page est ouverte).
            var rb = new RadioButton();
            var st = U.Style("Nav");
            if (st != null) rb.Style = st;
            var g = U.Grille("Auto", "*", "Auto", "Auto");
            if (!string.IsNullOrEmpty(p.Glyphe))
            {
                var ic = U.Glyphe(p.Glyphe, 14, null);
                ic.Width = 24;
                U.Cellule(g, ic, 0);
            }
            var lib = new TextBlock();
            lib.Text = p.TitreNav ?? p.Titre;
            lib.VerticalAlignment = VerticalAlignment.Center;
            lib.TextTrimming = TextTrimming.CharacterEllipsis;
            lib.ToolTip = p.Titre;
            U.Cellule(g, lib, 1);
            var nb = new TextBlock();
            nb.FontSize = 12;
            nb.Opacity = 0.62;
            nb.VerticalAlignment = VerticalAlignment.Center;
            nb.Margin = new Thickness(8, 0, 0, 0);
            U.Cellule(g, nb, 2);
            p.NombreNav = nb;
            rb.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            rb.Content = g;
            rb.Checked += delegate { Afficher(p); };
            navigation.Children.Add(rb);
            p.Nav = rb;
        }

        // Nombres à droite du menu : réglages appliqués par thème, nombre de logiciels…
        public void MajNombres()
        {
            foreach (var p in Pages)
            {
                if (p.NombreNav == null) continue;
                string n = "";
                try { n = p.NombreActuel() ?? ""; } catch { }
                p.NombreNav.Text = n;
                p.NombreNav.ToolTip = string.IsNullOrEmpty(n) ? null : p.InfoNombre(n);
            }
        }

        public Page PageDe(string cle) { return Pages.FirstOrDefault(x => x.Cle == cle); }

        // ----- Clavier : Ctrl+F pour chercher, Échap pour effacer la recherche -----
        void Clavier(object s, KeyEventArgs e)
        {
            var p = Courante;
            if (p == null || p.Recherche == null) return;
            if (e.Key == Key.F && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                p.Recherche.Focus();
                p.Recherche.SelectAll();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape && (p.Recherche.IsKeyboardFocusWithin || p.Recherche.Text.Length > 0))
            {
                if (p.Recherche.Text.Length > 0) p.Recherche.Text = "";
                else Keyboard.ClearFocus();
                e.Handled = true;
            }
        }

        // ----- Petite pastille à droite d'une entrée du menu (ex. : « Nouveau » sur À propos) -----
        string[] pastilleEnAttente;
        public void Pastille(string cle, string texte)
        {
            var p = PageDe(cle);
            if (p == null || p.Nav == null) { pastilleEnAttente = new[] { cle, texte }; return; }
            var g = p.Nav.Content as Grid;
            if (g == null) return;
            foreach (var vieille in g.Children.OfType<Border>().Where(y => Equals(y.Tag, "pastille")).ToList()) g.Children.Remove(vieille);
            if (string.IsNullOrEmpty(texte)) return;
            // Pilule à bord fin, de la couleur du texte du bouton (lisible sur la pilule blanche aussi).
            var b = new Border();
            b.Tag = "pastille";
            b.BorderThickness = new Thickness(1);
            b.CornerRadius = new CornerRadius(6);
            b.Padding = new Thickness(7, 0, 7, 1);
            b.Margin = new Thickness(8, 0, 0, 0);
            b.VerticalAlignment = VerticalAlignment.Center;
            b.SetBinding(Border.BorderBrushProperty, new System.Windows.Data.Binding("Foreground") { Source = p.Nav });
            var tp = new TextBlock();
            tp.Text = texte;
            tp.FontSize = 11;
            b.Child = tp;
            U.Cellule(g, b, 3);
        }

        // ----- Thème : Système, Noir, Blanc, Bleu nuit (barre du haut) -----
        readonly Dictionary<string, RadioButton> boutonsTheme = new Dictionary<string, RadioButton>();
        public void ChoisirTheme(string nom)
        {
            RadioButton rb;
            if (boutonsTheme.TryGetValue(nom, out rb)) rb.IsChecked = true;
            else Apparence.Choisir(nom);
        }

        void ChoixTheme()
        {
            var zone = (StackPanel)Fenetre.FindName("ChoixTheme");
            if (zone == null) return;
            var lib = U.Texte("Thème", Coul.Discret, 12, new Thickness(0, 0, 10, 0));
            lib.VerticalAlignment = VerticalAlignment.Center;
            zone.Children.Add(lib);
            var cadre = new Border();
            cadre.Background = Coul.P(Coul.Carte);
            cadre.BorderBrush = Coul.P(Coul.Bord);
            cadre.BorderThickness = new Thickness(1);
            cadre.CornerRadius = new CornerRadius(8);
            cadre.Padding = new Thickness(3);
            var sp = U.Pile(Orientation.Horizontal);
            foreach (string nom in Apparence.Choix)
            {
                var rb = new RadioButton();
                var st = U.Style("Segment");
                if (st != null) rb.Style = st;
                rb.GroupName = "Theme";
                var c = U.Pile(Orientation.Horizontal);
                c.Children.Add(Nuancier(nom));
                var t = new TextBlock();
                t.Text = nom;
                t.Margin = new Thickness(7, 0, 0, 1);
                t.VerticalAlignment = VerticalAlignment.Center;
                c.Children.Add(t);
                rb.Content = c;
                rb.ToolTip = nom == "Système" ? "Comme Windows : clair ou sombre selon Paramètres > Personnalisation > Couleurs" : "Thème " + nom.ToLowerInvariant();
                rb.IsChecked = nom == Apparence.Choisi;
                string choix = nom;
                rb.Checked += delegate { U.Proteger(delegate { Apparence.Choisir(choix); }); };
                boutonsTheme[nom] = rb;
                sp.Children.Add(rb);
            }
            cadre.Child = sp;
            zone.Children.Add(cadre);
        }

        // Petit carré aux couleurs du thème (fixes : il montre le thème, il ne le suit pas).
        static UIElement Nuancier(string nom)
        {
            var b = new Border();
            b.Width = 12; b.Height = 12;
            b.CornerRadius = new CornerRadius(3);
            b.BorderThickness = new Thickness(1);
            b.VerticalAlignment = VerticalAlignment.Center;
            switch (nom)
            {
                case "Noir": b.Background = Coul.Fixe("#050505"); b.BorderBrush = Coul.Fixe("#5C5C5C"); break;
                case "Blanc": b.Background = Coul.Fixe("#FFFFFF"); b.BorderBrush = Coul.Fixe("#A3A3A3"); break;
                case "Bleu nuit": b.Background = Coul.Fixe("#131D34"); b.BorderBrush = Coul.Fixe("#5A6B91"); break;
                default:
                    var moitie = new LinearGradientBrush();
                    moitie.StartPoint = new Point(0, 0); moitie.EndPoint = new Point(1, 1);
                    moitie.GradientStops.Add(new GradientStop(Coul.C("#FFFFFF"), 0));
                    moitie.GradientStops.Add(new GradientStop(Coul.C("#FFFFFF"), 0.5));
                    moitie.GradientStops.Add(new GradientStop(Coul.C("#050505"), 0.5));
                    moitie.GradientStops.Add(new GradientStop(Coul.C("#050505"), 1));
                    moitie.Freeze();
                    b.Background = moitie; b.BorderBrush = Coul.Fixe("#8F8F8F");
                    break;
            }
            return b;
        }

        // Couleurs de Fenetre.xaml : des pinceaux à elles (WPF fige ceux qu'utilisent les styles et les modèles),
        // remplacés à chaque changement de thème ; les références « DynamicResource » suivent toutes seules.
        readonly List<string> couleursXaml = new List<string>();
        void PoserCouleursXaml()
        {
            foreach (string hx in couleursXaml)
            {
                var p = new SolidColorBrush(Coul.T("#" + hx));
                p.Freeze();
                Fenetre.Resources["C" + hx] = p;
            }
        }

        // Ce que les pinceaux partagés ne couvrent pas : couleurs de Fenetre.xaml, ombre du panneau des profils.
        void QuandTheme()
        {
            PoserCouleursXaml();
            var pp = Fenetre.FindName("PanneauProfil") as Border;
            var ombre = pp != null ? pp.Effect as DropShadowEffect : null;
            if (ombre != null) ombre.Opacity = Apparence.Clair ? 0.16 : 0.7;
        }

        // ----- Taille, place de la fenêtre et dernière page : retenues d'un lancement à l'autre -----
        static string FichierFenetre { get { return System.IO.Path.Combine(Programme.Dossier, "fenetre.txt"); } }
        string pageAuDemarrage;

        void RestaurerPlace()
        {
            try
            {
                if (!File.Exists(FichierFenetre)) return;
                var v = new Dictionary<string, string>();
                foreach (string l in File.ReadAllLines(FichierFenetre, System.Text.Encoding.UTF8))
                {
                    int i = l.IndexOf('=');
                    if (i > 0) v[l.Substring(0, i).Trim()] = l.Substring(i + 1).Trim();
                }
                string page;
                if (v.TryGetValue("Page", out page) && page.Length > 0) pageAuDemarrage = page;
                double x, y, w, h;
                if (!Nombre(v, "X", out x) || !Nombre(v, "Y", out y) || !Nombre(v, "Largeur", out w) || !Nombre(v, "Hauteur", out h)) return;
                // Seulement si la fenêtre retombe sur un écran branché (sinon : place par défaut, agrandie).
                double gauche = SystemParameters.VirtualScreenLeft, haut = SystemParameters.VirtualScreenTop;
                double droite = gauche + SystemParameters.VirtualScreenWidth, bas = haut + SystemParameters.VirtualScreenHeight;
                if (w < Fenetre.MinWidth || h < Fenetre.MinHeight || x + 120 > droite || x + w - 120 < gauche || y < haut - 8 || y + 40 > bas) return;
                string agrandie;
                v.TryGetValue("Agrandie", out agrandie);
                Fenetre.WindowStartupLocation = WindowStartupLocation.Manual;
                Fenetre.WindowState = WindowState.Normal;
                Fenetre.Left = x; Fenetre.Top = y; Fenetre.Width = w; Fenetre.Height = h;
                // Agrandie : sur l'écran où elle était (Left/Top placés avant).
                if (agrandie != "0") Fenetre.WindowState = WindowState.Maximized;
            }
            catch (Exception e) { Programme.Trace("Place de la fenêtre non reprise : " + e.Message); }
        }

        static bool Nombre(Dictionary<string, string> v, string cle, out double n)
        {
            n = 0;
            string t;
            return v.TryGetValue(cle, out t) && double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out n) && !double.IsNaN(n) && !double.IsInfinity(n);
        }

        void EnregistrerPlace()
        {
            try
            {
                Rect r = Fenetre.WindowState == WindowState.Normal ? new Rect(Fenetre.Left, Fenetre.Top, Fenetre.ActualWidth, Fenetre.ActualHeight) : Fenetre.RestoreBounds;
                if (r.IsEmpty || r.Width <= 0 || r.Height <= 0) return;
                var ci = CultureInfo.InvariantCulture;
                File.WriteAllLines(FichierFenetre, new[]
                {
                    "X=" + Math.Round(r.Left).ToString(ci), "Y=" + Math.Round(r.Top).ToString(ci),
                    "Largeur=" + Math.Round(r.Width).ToString(ci), "Hauteur=" + Math.Round(r.Height).ToString(ci),
                    "Agrandie=" + (Fenetre.WindowState == WindowState.Normal ? "0" : "1"),
                    "Page=" + (Courante != null ? Courante.Cle : "")
                }, System.Text.Encoding.UTF8);
            }
            catch (Exception e) { Programme.Trace("Place de la fenêtre non enregistrée : " + e.Message); }
        }

        public void Montrer(string cle)
        {
            var p = PageDe(cle);
            if (p == null) return;
            if (p.Nav.IsChecked == true) Afficher(p);
            else p.Nav.IsChecked = true;
        }

        void Afficher(Page p)
        {
            foreach (var x in Pages) if (!ReferenceEquals(x, p)) x.Grille.Visibility = Visibility.Collapsed;
            Courante = p;
            if (!p.Construite)
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                p.Construire();
                Programme.Trace("page « " + p.Cle + " » prête en " + sw.ElapsedMilliseconds + " ms");
            }
            p.Grille.Visibility = Visibility.Visible;
            Adapter();
            try { p.Affichee(); } catch (Exception e) { Programme.Trace("Affichee : " + e); }
        }

        public void ToutActualiser()
        {
            foreach (var p in Pages) if (p.Construite) { try { p.Actualiser(); p.MajCompteur(); } catch (Exception e) { Programme.Trace(e.ToString()); } }
        }
        public void FiltresChanges()
        {
            foreach (var p in Pages) if (p.Construite) { try { p.QuandMateriel(); } catch (Exception e) { Programme.Trace(e.ToString()); } }
        }
    }

    // ----- Une page : titre, recherche et filtres, contenu, barre de boutons en bas -----
    public abstract class Page
    {
        public string Cle, Titre, SousTitre, Glyphe, Nombre;
        public string Groupe, TitreNav;     // groupe du menu de gauche ; libellé du menu s'il diffère du titre
        public TextBlock NombreNav;
        public bool SansDetail;             // true = pas de panneau d'explication à droite (plus de place)
        public bool SansEntete;             // true = la page fait son propre en-tête (Accueil)
        public bool AvecRecherche, AvecFiltres, Virtuelle;
        public Grid Grille = new Grid();
        public RadioButton Nav;
        public bool Construite;
        public TextBox Recherche;
        public string Filtre = "Tous";
        public Border Barre;
        public StackPanel Boutons;
        public TextBlock Compteur;
        public StackPanel Liste;            // pages simples : contenu dans un StackPanel qui défile
        public ScrollViewer Defile;
        public ListeObservable Elements;    // pages virtualisées
        public ItemsControl ListeV;
        double largeurPleine;

        public string TexteRecherche { get { return Recherche == null ? "" : Recherche.Text.Trim(); } }

        // Nombre affiché à droite dans le menu (vide = rien), et son infobulle.
        public virtual string NombreActuel() { return Nombre; }
        public virtual string InfoNombre(string n) { return n; }

        public void Construire()
        {
            Construite = true;
            U.Lignes(Grille, "Auto", "Auto", "*", "Auto");
            var entete = new StackPanel();
            var titre = U.Titre(Titre, 30);
            var ligneTitre = U.Grille("Auto", "*");
            if (!string.IsNullOrEmpty(Glyphe))
            {
                var ic = U.Icone(Glyphe, Coul.Texte, 40, 10, 18);
                ic.Margin = new Thickness(0, 0, 14, 0);
                ic.VerticalAlignment = VerticalAlignment.Center;
                U.Cellule(ligneTitre, ic, 0);
            }
            titre.VerticalAlignment = VerticalAlignment.Center;
            U.Cellule(ligneTitre, titre, 1);
            entete.Children.Add(ligneTitre);
            if (!string.IsNullOrEmpty(SousTitre)) entete.Children.Add(U.Texte(SousTitre, Coul.Sous, 14, new Thickness(0, 10, 0, 20)));
            else ligneTitre.Margin = new Thickness(0, 0, 0, 20);
            if (SansEntete) entete.Visibility = Visibility.Collapsed;
            U.Rang(Grille, entete, 0);

            var outils = new DockPanel();
            outils.Margin = new Thickness(0, 0, 0, 12);
            if (AvecRecherche)
            {
                Recherche = new TextBox();
                var st = U.Style("Recherche");
                if (st != null) Recherche.Style = st;
                Recherche.Tag = "Rechercher…  (Ctrl+F)";
                Recherche.Width = 320; Recherche.Height = 38;
                var minuteur = new DispatcherTimer();
                minuteur.Interval = TimeSpan.FromMilliseconds(90);
                minuteur.Tick += delegate { minuteur.Stop(); U.Proteger(QuandFiltre); };
                Recherche.TextChanged += delegate { minuteur.Stop(); minuteur.Start(); };
                DockPanel.SetDock(Recherche, Dock.Left);
                outils.Children.Add(Recherche);
            }
            if (AvecFiltres)
            {
                var puces = U.Pile(Orientation.Horizontal);
                puces.Margin = new Thickness(12, 0, 0, 0);
                puces.VerticalAlignment = VerticalAlignment.Center;
                string groupe = "Filtre" + Guid.NewGuid().ToString("N");
                foreach (var f in new[] { new[] { "Tous", "Tous", Coul.Sous }, new[] { "S", "Sûr", Coul.Vert }, new[] { "A", "Attention", Coul.Orange }, new[] { "C", "Risqué", Coul.Rouge } })
                {
                    var rb = new RadioButton();
                    var st = U.Style("Puce");
                    if (st != null) rb.Style = st;
                    rb.GroupName = groupe;
                    var sp = U.Pile(Orientation.Horizontal);
                    if (f[0] != "Tous")
                    {
                        var pt = new Ellipse();
                        pt.Width = 7; pt.Height = 7; pt.Fill = Coul.P(f[2]); pt.Margin = new Thickness(0, 0, 7, 0); pt.VerticalAlignment = VerticalAlignment.Center;
                        sp.Children.Add(pt);
                    }
                    var lib = new TextBlock();
                    lib.Text = f[1]; lib.FontSize = 12.5;
                    sp.Children.Add(lib);
                    rb.Content = sp;
                    if (f[0] == "Tous") rb.IsChecked = true;
                    string niveau = f[0];
                    rb.Checked += delegate { Filtre = niveau; U.Proteger(QuandFiltre); };
                    puces.Children.Add(rb);
                }
                outils.Children.Add(puces);
            }
            else outils.Children.Add(new Border());
            if (!AvecRecherche && !AvecFiltres) outils.Visibility = Visibility.Collapsed;
            U.Rang(Grille, outils, 1);

            if (Virtuelle)
            {
                Elements = new ListeObservable();
                ListeV = ListeVirtuelle.Creer(Elements);
                U.Rang(Grille, ListeV, 2);
            }
            else
            {
                Defile = new ScrollViewer();
                Defile.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
                Defile.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
                Liste = new StackPanel();
                Liste.Margin = new Thickness(0, 0, 10, 0);
                Defile.Content = Liste;
                U.Rang(Grille, Defile, 2);
            }

            Barre = new Border();
            Barre.Margin = new Thickness(0, 14, 0, 0);
            Barre.Padding = new Thickness(18, 10, 12, 10);
            Barre.CornerRadius = new CornerRadius(12);
            Barre.Background = Coul.P(Coul.Carte);
            Barre.BorderBrush = Coul.P(Coul.Bord);
            Barre.BorderThickness = new Thickness(1);
            var dock = U.Grille("*", "Auto");
            Compteur = U.Texte("", Coul.Sous, 12.5);
            Compteur.VerticalAlignment = VerticalAlignment.Center;
            Compteur.TextWrapping = TextWrapping.NoWrap;
            Compteur.TextTrimming = TextTrimming.CharacterEllipsis;
            Compteur.Margin = new Thickness(0, 0, 12, 0);
            Boutons = U.Pile(Orientation.Horizontal);
            Boutons.HorizontalAlignment = HorizontalAlignment.Right;
            U.Cellule(dock, Compteur, 0); U.Cellule(dock, Boutons, 1);
            Barre.Child = dock;
            Barre.Visibility = Visibility.Collapsed;
            Barre.SizeChanged += delegate { BarreCompacte(); };
            U.Rang(Grille, Barre, 3);

            try { Remplir(); }
            catch (Exception e)
            {
                Journal.Ecrire("Erreur à l'ouverture de la page " + Cle + " : " + e.Message, "Erreur");
                Programme.Trace(e.ToString());
            }
            try { MajCompteur(); } catch { }
        }

        protected abstract void Remplir();
        public virtual void QuandFiltre() { }
        public virtual void QuandMateriel() { }
        public virtual void MajCompteur() { }
        public virtual void Actualiser() { }
        public virtual void Affichee() { }
        public virtual void PreparerEnAvance() { }

        // Boutons du bas : seulement l'icône quand la place manque (le texte passe en infobulle).
        void BarreCompacte()
        {
            if (Barre.ActualWidth <= 0 || Boutons.Children.Count < 2) return;
            if (largeurPleine <= 0)
            {
                Boutons.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                largeurPleine = Boutons.DesiredSize.Width;
            }
            bool compact = (Barre.ActualWidth - 260) < largeurPleine;
            for (int i = 0; i < Boutons.Children.Count - 1; i++)
            {
                var b = Boutons.Children[i] as Button;
                if (b == null) continue;
                var sp = b.Content as StackPanel;
                if (sp == null || sp.Children.Count < 2) continue;
                sp.Children[1].Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
                ((FrameworkElement)sp.Children[0]).Margin = compact ? new Thickness(0) : new Thickness(0, 0, 8, 0);
                if (b.ToolTip == null) b.ToolTip = ((TextBlock)sp.Children[1]).Text;
            }
        }
        public void AjouterBouton(Button b)
        {
            if (Boutons.Children.Count > 0)
            {
                var precedent = Boutons.Children[Boutons.Children.Count - 1] as Button;
                if (precedent != null) precedent.Margin = new Thickness(0, 0, 8, 0);
            }
            b.Margin = new Thickness(0);
            Boutons.Children.Add(b);
            Barre.Visibility = Visibility.Visible;
            largeurPleine = 0;
        }

        // Titre de section dans une page simple.
        public StackPanel Section(string texte, string glyphe)
        {
            var sp = (StackPanel)new ElemSection(texte, glyphe).Visuel;
            Liste.Children.Add(sp);
            return sp;
        }
    }

    // ----- Panneau d'explication à droite -----
    public static class Detail
    {
        static TextBlock titre, glyphe, texte, risque, extra;
        static Border risqueCadre;
        static WrapPanel pastilles;
        static ContentControl apercu;
        static DispatcherTimer minuteur;
        static Action action;

        public static void Init(Window f)
        {
            titre = (TextBlock)f.FindName("DescTitre");
            glyphe = (TextBlock)f.FindName("DescGlyphe");
            texte = (TextBlock)f.FindName("DescTexte");
            risque = (TextBlock)f.FindName("DescRisque");
            extra = (TextBlock)f.FindName("DescExtra");
            risqueCadre = (Border)f.FindName("DescRisqueCadre");
            pastilles = (WrapPanel)f.FindName("DescPastilles");
            apercu = (ContentControl)f.FindName("DescApercu");
            // Affiché 120 ms après le survol : traverser une liste à la souris ne fait aucun travail inutile.
            minuteur = new DispatcherTimer();
            minuteur.Interval = TimeSpan.FromMilliseconds(120);
            minuteur.Tick += delegate { minuteur.Stop(); if (action != null) U.Proteger(action); };
        }

        public static void Demander(Action a)
        {
            action = a;
            minuteur.Stop();
            minuteur.Start();
        }

        public static void Afficher(string t, string g, IEnumerable<string[]> p, string tx, string r, string e)
        {
            titre.Text = t ?? "";
            if (!string.IsNullOrEmpty(g)) glyphe.Text = U.Chr(g);
            pastilles.Children.Clear();
            if (p != null) foreach (var x in p) if (x != null && x.Length >= 2) pastilles.Children.Add(U.Pastille(x[0], x[1]));
            texte.Text = tx ?? "";
            risque.Text = r ?? "";
            risqueCadre.Visibility = string.IsNullOrEmpty(r) ? Visibility.Collapsed : Visibility.Visible;
            extra.Text = e ?? "";
            apercu.Content = null;
            apercu.Visibility = Visibility.Collapsed;
        }
        public static void Apercu(UIElement e)
        {
            if (e == null) return;
            apercu.Content = e;
            apercu.Visibility = Visibility.Visible;
        }
        public static string[] P(string texte, string couleur) { return new[] { texte, couleur }; }
    }
}
