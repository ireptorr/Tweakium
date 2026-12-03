// Tweakium : page Logiciels (une colonne par catégorie, comme WinUtil) et icônes officielles des sites.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Tweakium
{
    // ----- Icônes officielles : favicon du site de l'éditeur, téléchargé en arrière-plan et gardé en cache -----
    public static class IconesSites
    {
        public static string Dossier { get { return Path.Combine(Programme.Dossier, "icones"); } }
        class Attente { public string Hote, Url; public Image Image; public TextBlock Glyphe; public BitmapSource Bitmap; }
        static readonly List<Attente> attentes = new List<Attente>();
        static readonly Dictionary<string, BitmapSource> decodees = new Dictionary<string, BitmapSource>(StringComparer.OrdinalIgnoreCase);
        static readonly object verrou = new object();
        static bool planifie, telechargement;

        public static string Hote(string url)
        {
            try
            {
                var u = new Uri(url);
                string h = u.Host.ToLowerInvariant();
                if (h.StartsWith("www.")) h = h.Substring(4);
                // Projets GitHub : l'avatar du projet plutôt que le logo de GitHub.
                if (h == "github.com" && u.Segments.Length >= 2) h += "_" + u.Segments[1].Trim('/').ToLowerInvariant();
                return h;
            }
            catch { return null; }
        }

        // Petite case d'icône : glyphe gris en attendant, remplacé par l'icône officielle dès qu'elle est en cache.
        public static Grid Creer(string url, string glyphe, double taille)
        {
            var g = new Grid();
            g.Width = taille; g.Height = taille;
            var gl = U.Glyphe(glyphe ?? "E71D", taille * 0.7, Coul.Discret);
            gl.HorizontalAlignment = HorizontalAlignment.Center;
            var img = new Image();
            img.Width = taille; img.Height = taille;
            img.Visibility = Visibility.Collapsed;
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
            g.Children.Add(gl);
            g.Children.Add(img);
            string h = string.IsNullOrEmpty(url) ? null : Hote(url);
            if (h != null)
            {
                attentes.Add(new Attente { Hote = h, Url = url, Image = img, Glyphe = gl });
                Planifier();
            }
            return g;
        }

        static void Planifier()
        {
            if (planifie) return;
            planifie = true;
            U.Plus_tard(Charger);
        }

        // Lit le cache disque et décode les images en arrière-plan, puis les pose dans la fenêtre.
        static void Charger()
        {
            planifie = false;
            var lot = attentes.ToList();
            if (lot.Count == 0) return;
            U.Fond(delegate
            {
                var disque = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                try { if (Directory.Exists(Dossier)) foreach (string f in Directory.GetFiles(Dossier)) if (!f.EndsWith(".absent", StringComparison.OrdinalIgnoreCase)) disque[Path.GetFileNameWithoutExtension(f)] = f; }
                catch { }
                foreach (var a in lot)
                {
                    string f;
                    if (!disque.TryGetValue(a.Hote, out f)) continue;
                    a.Bitmap = Decoder(f);
                }
            }, delegate
            {
                foreach (var a in lot)
                {
                    if (a.Bitmap == null) continue;
                    a.Image.Source = a.Bitmap;
                    a.Image.Visibility = Visibility.Visible;
                    a.Glyphe.Visibility = Visibility.Collapsed;
                    attentes.Remove(a);
                }
            });
        }

        static BitmapSource Decoder(string f)
        {
            lock (verrou)
            {
                BitmapSource b;
                if (decodees.TryGetValue(f, out b)) return b;
                try
                {
                    var bi = new BitmapImage();
                    bi.BeginInit();
                    bi.CacheOption = BitmapCacheOption.OnLoad;
                    bi.DecodePixelWidth = 40;
                    bi.UriSource = new Uri(f);
                    bi.EndInit();
                    bi.Freeze();
                    b = bi;
                }
                catch { b = null; }
                decodees[f] = b;
                return b;
            }
        }

        // Télécharge les icônes manquantes (8 fils, en arrière-plan).
        public static void Telecharger()
        {
            if (telechargement) return;
            try { Directory.CreateDirectory(Dossier); } catch { }
            var presentes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                foreach (string f in Directory.GetFiles(Dossier))
                {
                    // Site sans icône : on ne redemande pas avant 7 jours (ou un clic sur « Recharger les icônes »).
                    if (f.EndsWith(".absent", StringComparison.OrdinalIgnoreCase) && (DateTime.Now - File.GetLastWriteTime(f)).TotalDays > 7) continue;
                    presentes.Add(Path.GetFileNameWithoutExtension(f));
                }
            }
            catch { }
            var liste = new List<string[]>();
            var vus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var a in attentes)
            {
                if (vus.Contains(a.Hote) || presentes.Contains(a.Hote)) continue;
                vus.Add(a.Hote);
                liste.Add(new[] { a.Hote, a.Url });
            }
            if (liste.Count == 0) return;
            telechargement = true;
            Journal.Ecrire("Icônes officielles : téléchargement de " + U.Pluriel(liste.Count, "icône", "icônes") + " depuis les sites des éditeurs, en arrière-plan.");
            int nbFils = Math.Min(8, liste.Count);
            int restants = nbFils;
            string dossier = Dossier;
            for (int i = 0; i < nbFils; i++)
            {
                var part = new List<string[]>();
                for (int k = i; k < liste.Count; k += nbFils) part.Add(liste[k]);
                var t = new Thread(delegate ()
                {
                    foreach (var x in part)
                    {
                        try
                        {
                            if (TelechargerUne(x[0], x[1], dossier)) U.SurUI(Planifier);
                            else File.WriteAllBytes(Path.Combine(dossier, x[0] + ".absent"), new byte[0]);
                        }
                        catch (Exception e) { Programme.Trace("Icône " + x[0] + " : " + e.Message); }
                    }
                    if (Interlocked.Decrement(ref restants) == 0)
                        U.SurUI(delegate { telechargement = false; Planifier(); Journal.Ecrire("Icônes officielles : terminé (celles introuvables gardent une icône générique).", "OK"); });
                });
                t.IsBackground = true;
                t.Start();
            }
        }

        // « Recharger les icônes » : redemande aussi celles qui n'avaient pas été trouvées.
        public static void Retenter()
        {
            try { foreach (string f in Directory.GetFiles(Dossier, "*.absent")) File.Delete(f); } catch { }
            Telecharger();
        }

        const string Agent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64)";

        static byte[] Lire(string url, int delai, out Uri finale)
        {
            finale = null;
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = Agent;
            req.Timeout = delai; req.ReadWriteTimeout = delai;
            req.AllowAutoRedirect = true;
            req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            using (var rep = (HttpWebResponse)req.GetResponse())
            using (var s = rep.GetResponseStream())
            using (var ms = new MemoryStream())
            {
                finale = rep.ResponseUri;
                var tampon = new byte[16384];
                int n;
                while ((n = s.Read(tampon, 0, tampon.Length)) > 0)
                {
                    ms.Write(tampon, 0, n);
                    if (ms.Length > 2 * 1024 * 1024) break;
                }
                return ms.ToArray();
            }
        }

        static bool TelechargerUne(string hote, string url, string dossier)
        {
            try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
            Uri bas = new Uri(url);
            var candidats = new List<string>();
            if (bas.Host.EndsWith("github.com", StringComparison.OrdinalIgnoreCase) && bas.Segments.Length >= 2)
                candidats.Add("https://github.com/" + bas.Segments[1].Trim('/') + ".png?size=64");
            try
            {
                Uri finale;
                string page = Encoding.UTF8.GetString(Lire(url, 8000, out finale));
                if (finale != null) bas = finale;
                var tries = new List<KeyValuePair<int, string>>();
                foreach (Match l in Regex.Matches(page, "<link[^>]+>", RegexOptions.IgnoreCase))
                {
                    string t = l.Value;
                    if (!Regex.IsMatch(t, "rel\\s*=\\s*[\"'][^\"']*icon", RegexOptions.IgnoreCase)) continue;
                    var mh = Regex.Match(t, "href\\s*=\\s*[\"']([^\"']+)[\"']", RegexOptions.IgnoreCase);
                    if (!mh.Success) continue;
                    string h = mh.Groups[1].Value;
                    if (Regex.IsMatch(h, "\\.svg($|\\?)", RegexOptions.IgnoreCase)) continue;
                    int score = 2;
                    if (Regex.IsMatch(t, "apple-touch-icon", RegexOptions.IgnoreCase)) score = 0;
                    else
                    {
                        var mt = Regex.Match(t, "(\\d{2,3})x\\1");
                        if (mt.Success && int.Parse(mt.Groups[1].Value) >= 32) score = 1;
                    }
                    try { tries.Add(new KeyValuePair<int, string>(score, new Uri(bas, WebUtility.HtmlDecode(h)).AbsoluteUri)); } catch { }
                }
                foreach (var c in tries.OrderBy(x => x.Key)) candidats.Add(c.Value);
            }
            catch { }
            candidats.Add(new Uri(bas, "/favicon.ico").AbsoluteUri);
            // Rien d'autre : seul le site de l'éditeur est interrogé (pas de service d'icônes tiers).
            foreach (string c in candidats)
            {
                try
                {
                    Uri f;
                    byte[] o = Lire(c, 8000, out f);
                    if (o.Length < 64 || o.Length > 1024 * 1024) continue;
                    string ext = null;
                    if (o[0] == 0x89 && o[1] == 0x50) ext = "png";
                    else if (o[0] == 0 && o[1] == 0 && o[2] == 1) ext = "ico";
                    else if (o[0] == 0xFF && o[1] == 0xD8) ext = "png";
                    if (ext == null) continue;
                    File.WriteAllBytes(Path.Combine(dossier, hote + "." + ext), o);
                    return true;
                }
                catch { }
            }
            return false;
        }
    }

    // ----- Page Logiciels -----
    public class PageLogiciels : Page
    {
        // Une ligne existe dès le départ (pour la recherche), son visuel (Element, Case) est fabriqué un peu plus tard.
        class Ligne { public Logiciel A; public Grid Element; public CheckBox Case; public string Texte; public Border Carte; public bool Visible = true; public bool Installe; public Border Badge; }
        class CarteCat { public Border Carte; public StackPanel Pile; public int Poids; public List<Ligne> Lignes = new List<Ligne>(); }
        readonly List<Ligne> lignes = new List<Ligne>();
        readonly List<CarteCat> cartes = new List<CarteCat>();
        Grid colonnes;
        int nbColonnes;
        bool maj;

        static readonly Dictionary<string, string> Glyphes = new Dictionary<string, string>
        {
            { "Auto-hébergement", "E968" }, { "Communication", "E8BD" }, { "Documents", "E8A5" }, { "Développement", "E943" }, { "Jeux", "E7FC" },
            { "Multimédia", "E8B2" }, { "Navigateurs", "E774" }, { "Outils Microsoft", "E713" }, { "Outils pro", "E821" }, { "Utilitaires", "E90F" }
        };

        public PageLogiciels()
        {
            Cle = "Logiciels"; Titre = "Installer des logiciels"; TitreNav = "Installer"; Glyphe = "E896";
            SousTitre = "Coche les applis puis « Installer ». Tout vient du site officiel de l'éditeur, sans fenêtre ni question.";
            Nombre = null;   // le menu ne montre un chiffre que pour ce que Tweakium a fait
            AvecRecherche = true;
        }

        protected override void Remplir()
        {
            foreach (var groupe in Cat.Logiciels.GroupBy(a => a.Categorie).OrderBy(g => g.Key, StringComparer.CurrentCultureIgnoreCase))
            {
                var cc = new CarteCat();
                var carte = U.Carte(new Thickness(0, 0, 12, 12), new Thickness(14, 12, 14, 12));
                carte.VerticalAlignment = VerticalAlignment.Top;
                var sp = new StackPanel();
                var entete = U.Pile(Orientation.Horizontal);
                entete.Margin = new Thickness(2, 0, 0, 8);
                string gl;
                if (!Glyphes.TryGetValue(groupe.Key ?? "", out gl)) gl = "E71D";
                var ge = U.Glyphe(gl, 14, Coul.Accent);
                ge.Margin = new Thickness(0, 0, 9, 0);
                var te = U.Texte(groupe.Key + "  ·  " + groupe.Count(), Coul.Texte, 13.5);
                te.FontWeight = FontWeights.SemiBold;
                entete.Children.Add(ge); entete.Children.Add(te);
                sp.Children.Add(entete);
                foreach (var a in groupe.OrderBy(x => x.Nom, StringComparer.CurrentCultureIgnoreCase))
                {
                    var l = new Ligne { A = a, Carte = carte, Texte = (a.Nom + " " + a.Winget + " " + a.Categorie + " " + a.Description).ToLowerInvariant() };
                    cc.Lignes.Add(l);
                    lignes.Add(l);
                }
                carte.Child = sp;
                cc.Carte = carte;
                cc.Pile = sp;
                cc.Poids = groupe.Count() + 2;
                cartes.Add(cc);
            }
            colonnes = new Grid();
            Liste.Children.Add(colonnes);
            Defile.SizeChanged += delegate { Repartir(); };
            // Les ~240 lignes sont fabriquées par petits paquets (25 ms max chacun) : la page s'affiche tout de suite
            // et reste utilisable pendant qu'elle se remplit. Une ligne de chaque catégorie à tour de rôle, pour que
            // toutes les colonnes se remplissent ensemble, du haut vers le bas.
            int max = cartes.Count == 0 ? 0 : cartes.Max(c => c.Lignes.Count);
            for (int i = 0; i < max; i++)
                foreach (var c in cartes)
                    if (i < c.Lignes.Count) ordre.Add(new KeyValuePair<Ligne, CarteCat>(c.Lignes[i], c));
            FabriquerPaquet();

            AjouterBouton(U.Bouton("Tout mettre à jour", delegate
            {
                if (!U.Oui("Mettre à jour TOUTES les applis installées avec winget (même celles installées sans Tweakium) ?\n\nRien ne s'ouvre : l'avancement s'affiche dans le journal en bas.", MessageBoxImage.Question)) return;
                U.FenetrePS("Mises à jour (winget)", "winget upgrade --all --silent --accept-source-agreements --accept-package-agreements --disable-interactivity", false);
            }, null, "E895"));
            AjouterBouton(U.Bouton("Désinstaller", delegate { Lancer("uninstall"); }, "BoutonDanger", "E74D"));
            boutonInstaller = U.Bouton("Installer", delegate { Lancer("install"); }, "BoutonAccent", "E896");
            AjouterBouton(boutonInstaller);
        }

        Button boutonInstaller;
        readonly List<KeyValuePair<Ligne, CarteCat>> ordre = new List<KeyValuePair<Ligne, CarteCat>>();
        int prochaine;   // prochaine ligne à fabriquer dans « ordre »
        void FabriquerPaquet()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            while (prochaine < ordre.Count && (sw.ElapsedMilliseconds < 25 || prochaine == 0))
            {
                var l = ordre[prochaine].Key;
                var pile = ordre[prochaine].Value.Pile;
                prochaine++;
                try
                {
                    CreerLigne(l);
                    if (!l.Visible) l.Element.Visibility = Visibility.Collapsed;
                    pile.Children.Add(l.Element);
                }
                catch (Exception e) { Programme.Trace("Logiciels, ligne " + l.A.Nom + " : " + e.Message); }
            }
            if (prochaine < ordre.Count) U.Plus_tard(FabriquerPaquet);
            else
            {
                Programme.Trace("page « Logiciels » : " + lignes.Count + " lignes fabriquées");
                // Toutes les icônes sont demandées : on peut télécharger celles qui manquent.
                U.Plus_tard(IconesSites.Telecharger);
            }
        }

        void CreerLigne(Ligne l)
        {
            var a = l.A;
            var g = U.Grille("Auto", "Auto", "*", "Auto", "Auto");
            g.Background = Brushes.Transparent;
            g.Margin = new Thickness(0, 1, 0, 1);
            g.MinHeight = 32;
            g.Cursor = Cursors.Hand;
            // Case carrée (pas un interrupteur) : on coche, puis on installe d'un coup.
            var cb = new CheckBox();
            var stc = U.Style("Case");
            if (stc != null) cb.Style = stc;
            cb.Margin = new Thickness(0, 0, 10, 0);
            cb.VerticalAlignment = VerticalAlignment.Center;
            System.Windows.Automation.AutomationProperties.SetName(cb, a.Nom);
            cb.IsChecked = Selection.Logiciels.Contains(a.Winget);
            cb.Checked += delegate { if (maj) return; Selection.Logiciels.Add(a.Winget); Selection.Signaler(); };
            cb.Unchecked += delegate { if (maj) return; Selection.Logiciels.Remove(a.Winget); Selection.Signaler(); };
            var ic = IconesSites.Creer(a.Lien, "E71D", 20);
            ic.Margin = new Thickness(0, 0, 10, 0);
            var nom = U.Texte(a.Nom, Coul.Texte, 13);
            nom.TextWrapping = TextWrapping.NoWrap;
            nom.TextTrimming = TextTrimming.CharacterEllipsis;
            nom.VerticalAlignment = VerticalAlignment.Center;
            var lien = U.BoutonIcone("E8A7", "Site officiel", delegate { U.Lien(a.Lien); });
            // Petite étiquette « Installé » (montrée une fois la liste de winget lue).
            var badge = new Border();
            badge.CornerRadius = new CornerRadius(6);
            badge.Padding = new Thickness(6, 1, 6, 1);
            badge.Margin = new Thickness(6, 0, 4, 0);
            badge.VerticalAlignment = VerticalAlignment.Center;
            badge.Background = Coul.P(Coul.Survol);
            badge.BorderBrush = Coul.P(Coul.Bord);
            badge.BorderThickness = new Thickness(1);
            badge.Child = U.Texte("Installé", Coul.Sous, 11);
            badge.ToolTip = L.T("Déjà installé sur ce PC (d'après winget).");
            badge.Visibility = l.Installe ? Visibility.Visible : Visibility.Collapsed;
            l.Badge = badge;
            U.Cellule(g, cb, 0); U.Cellule(g, ic, 1); U.Cellule(g, nom, 2); U.Cellule(g, badge, 3); U.Cellule(g, lien, 4);
            g.MouseEnter += delegate { g.Background = Coul.P(Coul.Survol); };
            // Ce que fait le logiciel : dans une infobulle sur la ligne (plus de panneau à droite).
            Detail.InfoBulle(g, a.Nom, delegate
            {
                var pastilles = l.Installe ? new[] { Detail.P(a.Categorie, Coul.Neutre), Detail.P("Déjà installé", Coul.Neutre) } : new[] { Detail.P(a.Categorie, Coul.Neutre) };
                return Detail.Carte(a.Nom, pastilles, a.Description, "", "Identifiant winget : " + a.Winget + "\nSite officiel : " + a.Lien);
            });
            g.MouseLeave += delegate { g.Background = Brushes.Transparent; };
            g.MouseLeftButtonUp += delegate (object s, MouseButtonEventArgs e)
            {
                // Un clic sur la case ou le bouton du site est déjà traité par eux.
                var src = e.OriginalSource as DependencyObject;
                while (src != null && !ReferenceEquals(src, g))
                {
                    if (src is System.Windows.Controls.Primitives.ButtonBase) return;
                    src = src is Visual ? VisualTreeHelper.GetParent(src) : null;
                }
                cb.IsChecked = cb.IsChecked != true;
            };
            l.Element = g;
            l.Case = cb;
        }
        // Répartit les catégories sur autant de colonnes que la largeur le permet, chacune dans la colonne la moins remplie.
        void Repartir()
        {
            double largeur = Defile.ActualWidth - 20;
            if (largeur <= 0) return;
            int n = (int)Math.Max(1, Math.Min(5, Math.Floor(largeur / 300)));
            if (n == nbColonnes) return;
            nbColonnes = n;
            Placer();
        }

        void Placer()
        {
            if (nbColonnes <= 0) return;
            foreach (UIElement c in colonnes.Children) { var p = c as StackPanel; if (p != null) p.Children.Clear(); }
            colonnes.Children.Clear();
            colonnes.ColumnDefinitions.Clear();
            var piles = new StackPanel[nbColonnes];
            var hauteurs = new int[nbColonnes];
            for (int i = 0; i < nbColonnes; i++)
            {
                var cd = new ColumnDefinition();
                cd.Width = new GridLength(1, GridUnitType.Star);
                colonnes.ColumnDefinitions.Add(cd);
                piles[i] = new StackPanel();
                Grid.SetColumn(piles[i], i);
                colonnes.Children.Add(piles[i]);
            }
            foreach (var c in cartes)
            {
                if (c.Carte.Visibility != Visibility.Visible) continue;
                int k = 0;
                for (int i = 1; i < nbColonnes; i++) if (hauteurs[i] < hauteurs[k]) k = i;
                piles[k].Children.Add(c.Carte);
                hauteurs[k] += c.Poids;
            }
        }

        public override void QuandFiltre()
        {
            string q = TexteRecherche.ToLowerInvariant();
            foreach (var c in cartes)
            {
                int vis = 0;
                foreach (var l in c.Lignes)
                {
                    bool ok = q.Length == 0 || l.Texte.Contains(q) || (l.Installe && "déjà installé".Contains(q));
                    l.Visible = ok;
                    if (l.Element != null) l.Element.Visibility = ok ? Visibility.Visible : Visibility.Collapsed;
                    if (ok) vis++;
                }
                c.Carte.Visibility = vis > 0 ? Visibility.Visible : Visibility.Collapsed;
                c.Poids = vis + 2;
            }
            Placer();
            if (Defile != null) Defile.ScrollToTop();
        }

        public override void Actualiser()
        {
            maj = true;
            try { foreach (var l in lignes) if (l.Case != null) l.Case.IsChecked = Selection.Logiciels.Contains(l.A.Winget); }
            finally { maj = false; }
        }

        public override void MajCompteur()
        {
            int n = lignes.Count(l => Selection.Logiciels.Contains(l.A.Winget));
            Compteur.Text = L.T(n == 0 ? "Coche les logiciels à installer." : U.Pluriel(n, "logiciel coché", "logiciels cochés"));
            if (boutonInstaller != null) MajLibelle(boutonInstaller, n == 0 ? "Installer" : "Installer (" + n + ")");
        }

        static void MajLibelle(Button b, string texte)
        {
            var sp = b.Content as StackPanel;
            if (sp != null && sp.Children.Count > 1 && sp.Children[1] is TextBlock) ((TextBlock)sp.Children[1]).Text = L.T(texte);
            else b.Content = texte;
        }

        List<string> Coches() { return lignes.Where(l => Selection.Logiciels.Contains(l.A.Winget)).Select(l => l.A.Winget).ToList(); }

        void Lancer(string verbe)
        {
            var ids = Coches();
            if (ids.Count == 0) { Journal.Ecrire("Coche au moins un logiciel.", "Attention"); return; }
            bool installer = verbe == "install";
            string msg = (installer ? "Installer " : "Désinstaller ") + U.Pluriel(ids.Count, "logiciel", "logiciels") + (installer ? " avec winget" : "") + " ?\n\n" + string.Join("\n", ids.ToArray());
            if (!U.Oui(msg, installer ? MessageBoxImage.Question : MessageBoxImage.Warning)) return;
            Moteur.Appeler("Start-MoteurWinget", Moteur.P("Ids", ids.ToArray(), "Verbe", verbe));
        }

        // ----- Logiciels déjà installés : « winget export » donne leurs identifiants exacts (lu en arrière-plan) -----
        HashSet<string> installes;
        DateTime luA = DateTime.MinValue;
        bool lectureInstalles;

        // À chaque arrivée sur la page (au plus une fois par minute) : tient compte de ce qui a été installé entre-temps.
        public override void Affichee() { if ((DateTime.Now - luA).TotalSeconds > 60) LireInstalles(); }

        void LireInstalles()
        {
            if (lectureInstalles) return;
            string w = TrouverWinget();
            if (w == null) return;
            lectureInstalles = true;
            var trouves = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool ok = false;
            U.Fond(delegate
            {
                string f = Path.Combine(Path.GetTempPath(), "tweakium-winget-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".json");
                try
                {
                    var psi = new System.Diagnostics.ProcessStartInfo(w, "export -o \"" + f + "\" --accept-source-agreements");
                    psi.UseShellExecute = false;
                    psi.CreateNoWindow = true;
                    psi.RedirectStandardInput = true;
                    psi.RedirectStandardOutput = true;
                    psi.RedirectStandardError = true;
                    using (var p = System.Diagnostics.Process.Start(psi))
                    {
                        p.StandardInput.Close();   // aucune question ne peut bloquer : winget lit « rien »
                        p.OutputDataReceived += delegate { };
                        p.ErrorDataReceived += delegate { };
                        p.BeginOutputReadLine();
                        p.BeginErrorReadLine();
                        if (!p.WaitForExit(120000)) { try { p.Kill(); } catch { } }
                    }
                    if (File.Exists(f))
                    {
                        object j = J.Lire(File.ReadAllText(f));
                        foreach (object src in J.A(j, "Sources"))
                            foreach (object pk in J.A(src, "Packages"))
                            {
                                string id = J.S(pk, "PackageIdentifier");
                                if (id.Length > 0) trouves.Add(id);
                            }
                        ok = true;
                    }
                }
                catch (Exception e) { Programme.Trace("winget export : " + e.Message); }
                finally { try { if (File.Exists(f)) File.Delete(f); } catch { } }
            }, delegate
            {
                lectureInstalles = false;
                if (!ok) return;
                installes = trouves;
                luA = DateTime.Now;
                int n = 0;
                foreach (var l in lignes)
                {
                    string id = l.A.Winget ?? "";
                    if (id.StartsWith("msstore:", StringComparison.OrdinalIgnoreCase)) id = id.Substring(8);
                    l.Installe = installes.Contains(id);
                    if (l.Installe) n++;
                    if (l.Badge != null) l.Badge.Visibility = l.Installe ? Visibility.Visible : Visibility.Collapsed;
                }
                Programme.Trace("logiciels déjà installés (winget) : " + n);
            });
        }

        public static string TrouverWinget()
        {
            try
            {
                foreach (string d in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';'))
                {
                    if (string.IsNullOrEmpty(d)) continue;
                    try { string f = Path.Combine(Environment.ExpandEnvironmentVariables(d.Trim()), "winget.exe"); if (File.Exists(f)) return f; } catch { }
                }
                string w = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WindowsApps\winget.exe");
                if (File.Exists(w)) return w;
            }
            catch { }
            return null;
        }
    }
}
