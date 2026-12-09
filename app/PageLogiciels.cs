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
    // ----- Icônes officielles : logos des éditeurs rangés DANS le .exe (engine\icons, un PNG par site) -----
    // Tweakium ne contacte aucun site pour les afficher : une icône absente garde son glyphe gris.
    // Avant (jusqu'au 04/12/2026), elles étaient téléchargées depuis plus de 200 sites à l'ouverture de la page,
    // et un antivirus qui bloque un de ces sites (Malwarebytes et qtox.github.io) affichait une alerte.
    public static class IconesSites
    {
        static readonly Dictionary<string, BitmapSource> decodees = new Dictionary<string, BitmapSource>(StringComparer.OrdinalIgnoreCase);
        static readonly object verrou = new object();

        public static string Hote(string url)
        {
            try
            {
                var u = new Uri(url);
                string h = u.Host.ToLowerInvariant();
                if (h.StartsWith("www.")) h = h.Substring(4);
                // Projets GitHub : le logo du projet plutôt que celui de GitHub.
                if (h == "github.com" && u.Segments.Length >= 2) h += "_" + u.Segments[1].Trim('/').ToLowerInvariant();
                return h;
            }
            catch { return null; }
        }

        // Logo d'une appli : d'abord celui nommé d'après son identifiant winget (icons\Mozilla.Firefox.png), car plusieurs
        // applis partagent un site (Firefox sur mozilla.org, Chrome sur google.com, Edge sur microsoft.com) ; sinon celui du site.
        public static BitmapSource Logo(string url, string winget)
        {
            BitmapSource b = string.IsNullOrEmpty(winget) || winget.IndexOf(':') >= 0 ? null : Icone(winget);
            if (b != null) return b;
            string h = string.IsNullOrEmpty(url) ? null : Hote(url);
            return h == null ? null : Icone(h);
        }

        // Petite case d'icône : l'icône officielle si le .exe l'a, sinon le glyphe gris.
        public static Grid Creer(string url, string glyphe, double taille) { return Creer(url, glyphe, taille, null); }
        public static Grid Creer(string url, string glyphe, double taille, string winget)
        {
            var g = new Grid();
            g.Width = taille; g.Height = taille;
            BitmapSource b = Logo(url, winget);
            if (b == null)
            {
                var gl = U.Glyphe(glyphe ?? "E71D", taille * 0.7, Coul.Discret);
                gl.HorizontalAlignment = HorizontalAlignment.Center;
                g.Children.Add(gl);
                return g;
            }
            var img = new Image();
            img.Width = taille; img.Height = taille;
            img.Source = b;
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
            g.Children.Add(img);
            return g;
        }

        // Décodée une seule fois par site (quelques Ko, lus dans l'archive déjà en mémoire).
        static BitmapSource Icone(string hote)
        {
            lock (verrou)
            {
                BitmapSource b;
                if (decodees.TryGetValue(hote, out b)) return b;
                b = null;
                try
                {
                    var o = Programme.Fichiers == null ? null : Programme.Fichiers["icons\\" + hote + ".png"] as byte[];
                    if (o != null)
                    {
                        var bi = new BitmapImage();
                        bi.BeginInit();
                        bi.CacheOption = BitmapCacheOption.OnLoad;
                        bi.DecodePixelWidth = 40;
                        bi.StreamSource = new MemoryStream(o);
                        bi.EndInit();
                        bi.Freeze();
                        b = bi;
                    }
                }
                catch (Exception e) { Programme.Trace("Icône " + hote + " : " + e.Message); b = null; }
                decodees[hote] = b;
                return b;
            }
        }

        // Ancien cache des icônes téléchargées (C:\ProgramData\Tweakium\icones) : plus utilisé, effacé une fois.
        public static void EffacerAncienCache()
        {
            U.Fond(delegate
            {
                try
                {
                    string d = Path.Combine(Programme.Dossier, "icones");
                    if (Directory.Exists(d)) Directory.Delete(d, true);
                }
                catch { }
            }, null);
        }
    }

    // ----- Page Logiciels (Installer) -----
    // Même présentation que Désinstaller et Programmes au démarrage : un bloc repliable par catégorie (icône de couleur,
    // nom, une phrase, nombre de logiciels et de cochés), fermé d'office ; une ligne par logiciel avec son icône
    // officielle, son nom et ce qu'il fait en une phrase. La recherche ouvre tout ce qui correspond.
    public class PageLogiciels : Page
    {
        class Ligne { public Logiciel A; public Border Cadre; public CheckBox Case; public string Texte; public bool Visible = true; public bool Installe; public Border Badge; public BlocsTypes.Element E; }
        readonly List<Ligne> lignes = new List<Ligne>();
        BlocsTypes blocs;
        bool maj;

        // Catégories du catalogue : icône, couleur et phrase de chaque bloc (mêmes couleurs que les types de Désinstaller).
        static readonly TypeLogiciel[] Categories =
        {
            new TypeLogiciel("Navigateurs", "E774", Teinte.Bleu, "Pour aller sur internet"),
            new TypeLogiciel("Communication", "E8BD", Teinte.Fuchsia, "Messagerie, appels, visio et mails"),
            new TypeLogiciel("Jeux", "E7FC", Teinte.Citron, "Lanceurs, boutiques et émulateurs"),
            new TypeLogiciel("Multimédia", "E8B2", Teinte.Peche, "Musique, vidéo, photo, dessin et 3D"),
            new TypeLogiciel("Documents", "E8A5", Teinte.Ambre, "Documents, PDF et notes"),
            new TypeLogiciel("Utilitaires", "E90F", Teinte.Perle, "Petits outils du quotidien : archives, nettoyage, partage…"),
            new TypeLogiciel("Développement", "E943", Teinte.Violet, "Outils pour programmer"),
            new TypeLogiciel("Outils pro", "E821", Teinte.Menthe, "Matériel, réseau et VPN : CPU-Z, HWiNFO, Tailscale…"),
            new TypeLogiciel("Outils Microsoft", "E713", Teinte.Azur, "Outils officiels de Microsoft : PowerShell, .NET, PowerToys…"),
            new TypeLogiciel("Auto-hébergement", "E968", Teinte.Pervenche, "Serveurs chez toi : films, fichiers, jeux à distance")
        };

        public PageLogiciels()
        {
            Cle = "Logiciels"; Titre = "Installer des logiciels"; TitreNav = "Installer"; Glyphe = "E896";
            SousTitre = "Coche les applis puis « Installer ». Tout vient du site officiel de l'éditeur, sans fenêtre ni question.";
            Nombre = null;   // le menu ne montre un chiffre que pour ce que Tweakium a fait
            AvecRecherche = true;
            IconesSites.EffacerAncienCache();
        }

        protected override void Remplir()
        {
            blocs = new BlocsTypes("Installer");
            blocs.Couleur = Couleur;
            blocs.Fige = delegate { return TexteRecherche.Length > 0; };
            blocs.TexteCompte = delegate (BlocsTypes.Bloc b, bool fige)
            {
                int n = fige ? b.Elements.Count(x => x.Visible) : b.Elements.Count;
                int coches = b.Elements.Count(x => Selection.Logiciels.Contains(((Ligne)x.Objet).A.Winget));
                return L.T(U.Pluriel(n, "logiciel", "logiciels")) + (coches > 0 ? "  ·  " + L.T(U.Pluriel(coches, "coché", "cochés")) : "");
            };
            // Les catégories du catalogue, dans l'ordre ci-dessus ; une catégorie inconnue a son bloc en fin de liste.
            var noms = Cat.Logiciels.Select(a => a.Categorie ?? "").Distinct().ToList();
            var types = Categories.Where(t => noms.Contains(t.Nom)).ToList();
            foreach (string n in noms.Where(x => !Categories.Any(t => t.Nom == x)).OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase))
                types.Add(new TypeLogiciel(n, "E71D", Teinte.Gris, ""));
            blocs.Construire(types);
            // Chaque ligne a sa place tout de suite (les blocs montrent leur nombre) ; son contenu est fabriqué par petits paquets.
            var elements = new List<BlocsTypes.Element>();
            foreach (var a in Cat.Logiciels.OrderBy(x => x.Nom, StringComparer.CurrentCultureIgnoreCase))
            {
                var cadre = Cartes.LigneBloc(null);
                cadre.Padding = new Thickness(16, 8, 12, 8);
                var l = new Ligne { A = a, Cadre = cadre, Texte = (a.Nom + " " + a.Winget + " " + a.Categorie + " " + a.Description).ToLowerInvariant() };
                l.E = new BlocsTypes.Element { Type = a.Categorie, Carte = cadre, Objet = l };
                lignes.Add(l);
                elements.Add(l.E);
                ordre.Add(l);
            }
            blocs.Placer(elements);
            // Installations, désinstallations et mises à jour winget en cours : leur barre en haut de la page.
            // Logiciels publiés sur GitHub (hors winget, LogicielsGitHub.cs) : leur propre barre.
            var barres = Progression.Zone("Installation (winget)", "Désinstallation (winget)", MisesAJourLogiciels.Titre,
                                          LogicielsGitHub.TitreInstallation, LogicielsGitHub.TitreDesinstallation);
            barres.Margin = new Thickness(0, 0, 0, 2);
            Liste.Children.Add(barres);
            Liste.Children.Add(blocs.Zone);
            FabriquerPaquet();

            AjouterBouton(blocs.CreerBoutonTout());
            // Même liste que la tuile de l'Accueil : ce qui a une nouvelle version, à cocher (MisesAJourLogiciels.cs).
            AjouterBouton(U.Bouton("Voir les mises à jour", delegate
            {
                MisesAJourLogiciels.Demarrer(null, delegate (string code) { U.FenetrePS(MisesAJourLogiciels.Titre, code, false); });
            }, null, "E895"));
            boutonDesinstaller = U.Bouton("Désinstaller", delegate { Lancer("uninstall"); }, "BoutonDanger", "E74D");
            AjouterBouton(boutonDesinstaller);
            boutonInstaller = Etapes.Principal("Installer", delegate { Lancer("install"); }, "E896", Couleur);
            AjouterBouton(boutonInstaller);
        }

        Button boutonInstaller, boutonDesinstaller;
        readonly List<Ligne> ordre = new List<Ligne>();
        int prochaine;   // prochaine ligne à fabriquer dans « ordre »
        void FabriquerPaquet()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            while (prochaine < ordre.Count && (sw.ElapsedMilliseconds < 25 || prochaine == 0))
            {
                var l = ordre[prochaine];
                prochaine++;
                try { CreerLigne(l); }
                catch (Exception e) { Programme.Trace("Logiciels, ligne " + l.A.Nom + " : " + e.Message); }
            }
            if (prochaine < ordre.Count) U.Plus_tard(FabriquerPaquet);
            else
            {
                Programme.Trace("page « Logiciels » : " + lignes.Count + " lignes fabriquées");
            }
        }

        void CreerLigne(Ligne l)
        {
            var a = l.A;
            var g = U.Grille("Auto", "Auto", "*", "Auto", "Auto");
            g.MinHeight = 38;
            // Case carrée (pas un interrupteur) : on coche, puis on installe d'un coup.
            var cb = new CheckBox();
            var stc = U.Style("Case");
            if (stc != null) cb.Style = stc;
            cb.Margin = new Thickness(0, 0, 12, 0);
            cb.VerticalAlignment = VerticalAlignment.Center;
            System.Windows.Automation.AutomationProperties.SetName(cb, a.Nom);
            cb.IsChecked = Selection.Logiciels.Contains(a.Winget);
            cb.Checked += delegate { if (maj) return; Selection.Logiciels.Add(a.Winget); Selection.Signaler(); };
            cb.Unchecked += delegate { if (maj) return; Selection.Logiciels.Remove(a.Winget); Selection.Signaler(); };
            var ic = IconesSites.Creer(a.Lien, "E71D", 22, a.Winget);
            ic.Margin = new Thickness(0, 0, 12, 0);
            ic.VerticalAlignment = VerticalAlignment.Center;
            // Nom, puis ce que fait le logiciel en une ligne (le texte entier est dans l'infobulle).
            var textes = new StackPanel();
            textes.VerticalAlignment = VerticalAlignment.Center;
            // Nom et description sont déjà dans la langue choisie (catalogue traduit) : posés tels quels.
            var nom = U.Gras("", Coul.Texte, Police.Nom);
            nom.Text = a.Nom;
            nom.TextWrapping = TextWrapping.NoWrap;
            nom.TextTrimming = TextTrimming.CharacterEllipsis;
            textes.Children.Add(nom);
            if (!string.IsNullOrEmpty(a.Description))
            {
                var d = U.Texte("", Coul.Sous, Police.Petit, new Thickness(0, 1, 0, 0));
                d.Text = a.Description;
                d.TextWrapping = TextWrapping.NoWrap;
                d.TextTrimming = TextTrimming.CharacterEllipsis;
                textes.Children.Add(d);
            }
            var lien = U.BoutonIcone("E8A7", "Site officiel", delegate { U.Lien(a.Lien); });
            lien.VerticalAlignment = VerticalAlignment.Center;
            // Étiquette « Installé » (montrée une fois la liste de winget lue).
            var badge = U.Pastille("Installé", Coul.Vert);
            badge.Margin = new Thickness(10, 0, 6, 0);
            badge.ToolTip = L.T(LogicielsGitHub.Est(a.Winget) ? "Déjà installé sur ce PC." : "Déjà installé sur ce PC (d'après winget).");
            badge.Visibility = l.Installe ? Visibility.Visible : Visibility.Collapsed;
            l.Badge = badge;
            U.Cellule(g, cb, 0); U.Cellule(g, ic, 1); U.Cellule(g, textes, 2); U.Cellule(g, badge, 3); U.Cellule(g, lien, 4);
            var cadre = l.Cadre;
            cadre.Child = g;
            cadre.Cursor = Cursors.Hand;
            // Ce que fait le logiciel : en entier dans l'infobulle de la ligne.
            Detail.InfoBulle(cadre, a.Nom, delegate
            {
                var pastilles = l.Installe ? new[] { Detail.P(a.Categorie, Coul.Neutre), Detail.P("Déjà installé", Coul.Neutre) } : new[] { Detail.P(a.Categorie, Coul.Neutre) };
                string source = LogicielsGitHub.Est(a.Winget)
                    ? "Pas dans winget : téléchargé depuis les versions publiées sur GitHub (github.com/" + LogicielsGitHub.Depot(a.Winget) + "), fichier vérifié par son empreinte SHA-256."
                    : "Identifiant winget : " + a.Winget + "\nSite officiel : " + a.Lien;
                return Detail.Carte(a.Nom, pastilles, a.Description, "", source);
            });
            cadre.MouseLeftButtonUp += delegate (object s, MouseButtonEventArgs e)
            {
                // Un clic sur la case ou le bouton du site est déjà traité par eux.
                var src = e.OriginalSource as DependencyObject;
                while (src != null && !ReferenceEquals(src, cadre))
                {
                    if (src is System.Windows.Controls.Primitives.ButtonBase) return;
                    src = src is Visual ? VisualTreeHelper.GetParent(src) : null;
                }
                cb.IsChecked = cb.IsChecked != true;
            };
            l.Case = cb;
        }

        public override void QuandFiltre()
        {
            if (blocs == null) return;
            string q = TexteRecherche.ToLowerInvariant();
            foreach (var l in lignes)
            {
                bool ok = q.Length == 0 || l.Texte.Contains(q) || (l.Installe && "déjà installé".Contains(q));
                l.Visible = ok;
                l.E.Visible = ok;
                l.Cadre.Visibility = ok ? Visibility.Visible : Visibility.Collapsed;
            }
            blocs.Maj();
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
            if (blocs != null) blocs.Maj();   // « 2 cochés » sur chaque bloc
            int n = lignes.Count(l => Selection.Logiciels.Contains(l.A.Winget));
            Compteur.Text = L.T(n == 0 ? "Coche les logiciels à installer." : U.Pluriel(n, "logiciel coché", "logiciels cochés"));
            if (boutonInstaller != null) MajLibelle(boutonInstaller, n == 0 ? "Installer" : "Installer (" + n + ")");
            // Rien de coché : les deux actions sur la sélection sont grisées (un bouton plein invitait à cliquer pour rien).
            if (boutonInstaller != null) boutonInstaller.IsEnabled = n > 0;
            if (boutonDesinstaller != null) boutonDesinstaller.IsEnabled = n > 0;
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
            // Ceux publiés sur GitHub (hors winget) sont installés par Tweakium lui-même (LogicielsGitHub.cs).
            var github = ids.Where(LogicielsGitHub.Est).ToList();
            var winget = ids.Where(x => !LogicielsGitHub.Est(x)).ToList();
            string msg = (installer ? "Installer " : "Désinstaller ") + U.Pluriel(ids.Count, "logiciel", "logiciels") + (installer && github.Count == 0 ? " avec winget" : "") + " ?\n\n"
                         + string.Join("\n", winget.Concat(github.Select(x => LogicielsGitHub.Libelle(x))).ToArray());
            if (!U.Oui(msg, installer ? MessageBoxImage.Question : MessageBoxImage.Warning)) return;
            if (winget.Count > 0) Moteur.Appeler("Start-MoteurWinget", Moteur.P("Ids", winget.ToArray(), "Verbe", verbe));
            if (github.Count > 0) LogicielsGitHub.Lancer(github, installer);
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
            // Ceux publiés sur GitHub ne sont pas dans la liste de winget : leur clé de « Programmes et fonctionnalités » est lue.
            var idsGitHub = lignes.Select(l => l.A.Winget).Where(LogicielsGitHub.Est).ToList();
            if (w == null && idsGitHub.Count == 0) return;
            lectureInstalles = true;
            HashSet<string> trouves = null;
            var github = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            U.Fond(delegate
            {
                foreach (string id in idsGitHub) if (LogicielsGitHub.Installe(id)) github.Add(id);
                if (w != null) trouves = IdsInstalles(w);
            }, delegate
            {
                lectureInstalles = false;
                if (trouves != null)
                {
                    installes = trouves;
                    luA = DateTime.Now;
                }
                int n = 0;
                foreach (var l in lignes)
                {
                    string id = l.A.Winget ?? "";
                    if (LogicielsGitHub.Est(id)) l.Installe = github.Contains(id);
                    else if (trouves == null) continue;
                    else
                    {
                        if (id.StartsWith("msstore:", StringComparison.OrdinalIgnoreCase)) id = id.Substring(8);
                        l.Installe = installes.Contains(id);
                    }
                    if (l.Installe) n++;
                    if (l.Badge != null) l.Badge.Visibility = l.Installe ? Visibility.Visible : Visibility.Collapsed;
                }
                Programme.Trace("logiciels déjà installés (winget et GitHub) : " + n);
            });
        }

        // Identifiants winget de tout ce qui est installé (« winget export », fil de fond) ; null si winget n'a rien donné.
        // Aussi pour retrouver en entier un identifiant que « winget upgrade » a coupé (MisesAJourLogiciels.cs).
        public static HashSet<string> IdsInstalles(string w)
        {
            var trouves = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool ok = false;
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
            return ok ? trouves : null;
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
