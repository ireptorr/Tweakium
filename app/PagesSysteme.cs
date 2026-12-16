// Tweakium : pages Démarrage, Mesures, Pilotes, Crédits et À propos (avec la vérification des mises à jour).
// Tout ce qui lit Windows (registre, journaux, WMI, Windows Update, Internet) se fait en arrière-plan.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.Net;
using System.ServiceProcess;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace Tweakium
{
    // ----- Icône d'un fichier (.exe, .dll, .ico avec son numéro, ou image), préparée en arrière-plan -----
    public static class IconeFichier
    {
        static readonly Dictionary<string, ImageSource> cache = new Dictionary<string, ImageSource>(StringComparer.OrdinalIgnoreCase);
        static readonly object verrou = new object();

        public static ImageSource Lire(string src, int idx)
        {
            if (string.IsNullOrEmpty(src)) return null;
            string k = src + "|" + idx;
            lock (verrou) { ImageSource deja; if (cache.TryGetValue(k, out deja)) return deja; }
            ImageSource r = null;
            try
            {
                if (File.Exists(src))
                {
                    if (Regex.IsMatch(src, @"\.(png|jpg|jpeg|bmp)$", RegexOptions.IgnoreCase))
                    {
                        var bi = new BitmapImage();
                        bi.BeginInit(); bi.UriSource = new Uri(src); bi.DecodePixelWidth = 32; bi.CacheOption = BitmapCacheOption.OnLoad; bi.EndInit(); bi.Freeze();
                        r = bi;
                    }
                    else
                    {
                        var grand = new IntPtr[1]; var petit = new IntPtr[1];
                        int n = Icones.ExtractIconEx(src, idx, grand, petit, 1);
                        IntPtr h = grand[0] != IntPtr.Zero ? grand[0] : petit[0];
                        try
                        {
                            if (n > 0 && h != IntPtr.Zero)
                            {
                                using (var ico = System.Drawing.Icon.FromHandle(h))
                                using (var bmp = ico.ToBitmap())
                                using (var ms = new MemoryStream())
                                {
                                    bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                                    ms.Position = 0;
                                    var bi = new BitmapImage();
                                    bi.BeginInit(); bi.StreamSource = ms; bi.DecodePixelWidth = 32; bi.CacheOption = BitmapCacheOption.OnLoad; bi.EndInit(); bi.Freeze();
                                    r = bi;
                                }
                            }
                        }
                        finally
                        {
                            if (grand[0] != IntPtr.Zero) Icones.DestroyIcon(grand[0]);
                            if (petit[0] != IntPtr.Zero) Icones.DestroyIcon(petit[0]);
                        }
                    }
                }
            }
            catch { r = null; }
            lock (verrou) cache[k] = r;
            return r;
        }

        // Petite icône 16 px : la vraie si on l'a, sinon un glyphe.
        public static UIElement Element(ImageSource img, string glypheDefaut)
        {
            if (img != null)
            {
                var i = new Image();
                i.Source = img;
                i.Width = 16; i.Height = 16;
                RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality);
                return i;
            }
            var g = U.Glyphe(glypheDefaut ?? "E71D", 13, Coul.Sous);
            g.Width = 16;
            g.TextAlignment = TextAlignment.Center;
            return g;
        }
    }

    // ----- Page Démarrage : ce qui se lance avec Windows -----
    public class ElementDemarrage
    {
        public string Type, Nom, Commande = "", Fichier = "", Editeur = "", Description = "", Ou, CleApprouve, NomApprouve, Cle, Chemin;
        public bool Actif;
        public int Impact;
        public ImageSource Icone;
    }

    // Rangés par type (Jeux, Navigateurs, Mises à jour… : voir TypesLogiciels.cs), en blocs repliables comme Désinstaller.
    // Le mode de lancement (registre, dossier Démarrage, tâche planifiée, appli du Store) est écrit en petit sur chaque ligne.
    public class PageDemarrage : Page
    {
        class Ligne { public ElementDemarrage E; public Border Carte; public string Texte, Lisible, NomType; public Rangement R; public BlocsTypes.Element B; }
        readonly List<Ligne> lignes = new List<Ligne>();
        List<ElementDemarrage> lus = new List<ElementDemarrage>();
        BlocsTypes blocs;
        bool lecture;

        bool Fige { get { return TexteRecherche.Length > 0; } }

        public PageDemarrage()
        {
            Cle = "Démarrage"; Titre = "Démarrage"; Glyphe = "E768";
            SousTitre = "Ce qui se lance avec Windows. Allumé, ça se lance ; éteint, plus rien au démarrage (rien n'est désinstallé). « Ralentit le démarrage » vient des mesures de Windows.";
            AvecRecherche = true;
        }

        protected override void Remplir()
        {
            blocs = new BlocsTypes("ouverts-demarrage");
            blocs.Couleur = Couleur;
            blocs.Fige = delegate { return Fige; };
            blocs.TexteCompte = delegate (BlocsTypes.Bloc g, bool fige)
            {
                var l = g.Elements.Where(x => !fige || x.Visible).Select(x => (Ligne)x.Objet).ToList();
                int a = l.Count(x => x.E.Actif);
                return L.T(U.Pluriel(l.Count, "programme", "programmes")) + "  ·  " + L.T(a == 0 ? "aucun ne se lance" : U.Pluriel(a, "se lance", "se lancent"));
            };
            AjouterBouton(U.Bouton("Relire", Lire, null, "E721"));
            AjouterBouton(blocs.CreerBoutonTout());
            AjouterBouton(U.Bouton("Gestionnaire des tâches", delegate { U.Lancer("taskmgr.exe", "/0 /startup"); }, null, "E8A7"));
            AjouterBouton(U.Bouton("Ajouter un programme", delegate { AjoutDemarrage.Fenetre(lus, Lire).ShowDialog(); }, "BoutonAccent", "E710"));
            var net = blocs.CaseInternet(ChercherInconnus);
            net.HorizontalAlignment = HorizontalAlignment.Right;
            net.Margin = new Thickness(0, 0, 0, 12);
            Liste.Children.Add(net);
            Liste.Children.Add(blocs.Zone);
            Lire();
        }

        // Le nom qui sert de clé (rangement retenu, recherche sur internet). Appli du Store : « SpotifyAB.SpotifyMusic » -> « Spotify ».
        static string NomCle(ElementDemarrage e, string lisible)
        {
            if (e.Type != "Appli") return lisible;
            var v = VariantesAppli(e.Nom);
            return v.Count > 1 ? v[1] : v[0];
        }
        static List<string> VariantesAppli(string paquet)
        {
            string n = paquet ?? "";
            int i = n.LastIndexOf('.');
            string fin = i >= 0 && i < n.Length - 1 ? n.Substring(i + 1) : n;
            var r = new List<string> { fin };
            string court = Regex.Replace(fin, "(Desktop|App|Beta|Preview|Music|Startup)$", "");
            if (court.Length >= 3 && court != fin) r.Add(court);
            string mots = Nettoyer(fin);
            if (mots != fin) r.Add(mots);
            return r;
        }
        static readonly Regex FichierGenerique = new Regex(@"^(update|updater|launcher|app|setup|helper|service|run|start|main|client|loader|bootstrapper|cmd|powershell|pwsh|wscript|cscript|rundll32|explorer|conhost)$", RegexOptions.IgnoreCase);

        static Rangement Classer(ElementDemarrage e, string lisible)
        {
            var surs = new List<string> { NomCle(e, lisible), lisible };
            var autres = new List<string>();
            string editeur = e.Editeur;
            if (e.Type == "Appli")
            {
                autres.AddRange(VariantesAppli(e.Nom));
                if ((e.Nom ?? "").StartsWith("Microsoft.", StringComparison.OrdinalIgnoreCase) && string.IsNullOrEmpty(editeur)) editeur = "Microsoft";
            }
            else
            {
                surs.Add(e.Nom);
                surs.Add(Nettoyer(e.Nom));
                if (e.Type != "Tache") autres.Add(e.Description);
                string f = "";
                try { f = Path.GetFileNameWithoutExtension(e.Fichier ?? ""); } catch { }
                if (f.Length >= 3 && !FichierGenerique.IsMatch(f)) autres.Add(f);
            }
            return TypesLogiciels.ClasserDemarrage(surs, autres, editeur, e.Fichier, e.Commande);
        }

        void Lire()
        {
            if (lecture || blocs == null) return;
            lecture = true;
            lignes.Clear();
            blocs.Vider(U.Texte("Lecture…", Coul.Discret, Police.Petit));
            List<ElementDemarrage> res = null;
            List<string> noms = null;
            List<Rangement> rangs = null;
            var sw = Stopwatch.StartNew();
            U.FondSta(delegate
            {
                res = LectureDemarrage.Tout();
                noms = res.Select(x => NomLisible(x)).ToList();
                rangs = res.Select((x, i) => Classer(x, noms[i])).ToList();
            }, delegate
            {
                lecture = false;
                Programme.Trace("démarrage lu et rangé par type en " + sw.ElapsedMilliseconds + " ms");
                Afficher(res ?? new List<ElementDemarrage>(), noms, rangs);
            });
        }

        void Afficher(List<ElementDemarrage> liste, List<string> noms, List<Rangement> rangs)
        {
            lignes.Clear();
            lus = liste;
            if (liste.Count == 0)
            {
                blocs.Vider(U.Texte("Rien ne se lance avec Windows en dehors de Windows lui-même.", Coul.Sous, Police.Corps));
                MajCompteur();
                return;
            }
            for (int i = 0; i < liste.Count; i++)
            {
                var e = liste[i];
                string lisible = noms != null && i < noms.Count ? noms[i] : NomLisible(e);
                var li = new Ligne { E = e, Lisible = lisible, NomType = NomCle(e, lisible) };
                li.R = rangs != null && i < rangs.Count && rangs[i] != null ? rangs[i] : Classer(e, lisible);
                li.Carte = Carte(li);
                li.B = new BlocsTypes.Element { Carte = li.Carte, Objet = li, Type = li.R.Type };
                li.Texte = (lisible + " " + e.Nom + " " + e.Description + " " + e.Editeur + " " + e.Commande + " " + Mode(e) + " " + L.T(Mode(e))).ToLowerInvariant();
                lignes.Add(li);
            }
            blocs.Construire(TypesLogiciels.ListeDemarrage);
            Placer();
            ChercherInconnus();
        }

        // Dans chaque bloc : ce qui ralentit le plus le démarrage d'abord, puis par nom.
        void Placer()
        {
            if (blocs == null || blocs.Blocs.Count == 0) return;
            foreach (var l in lignes) l.B.Type = l.R.Type;
            blocs.Placer(lignes.OrderByDescending(x => x.E.Impact).ThenBy(x => x.Lisible, StringComparer.CurrentCultureIgnoreCase).Select(x => x.B));
            QuandFiltre();
        }

        void ChercherInconnus()
        {
            if (blocs == null) return;
            blocs.ChercherInconnus(lignes.Where(x => x.R.Inconnu).Select(x => x.NomType), Reclasser);
        }

        void Reclasser()
        {
            foreach (var l in lignes) l.R = Classer(l.E, l.Lisible);
            Placer();
        }

        // Comment Windows le lance, en peu de mots.
        static string Mode(ElementDemarrage e)
        {
            switch (e.Ou ?? "")
            {
                case "Ton compte": return "Registre, ton compte";
                case "Tous les comptes": return "Registre, tous les comptes";
                case "Tous les comptes (32 bits)": return "Registre, tous les comptes (32 bits)";
                default: return e.Ou ?? "";
            }
        }

        Border Carte(Ligne li)
        {
            var e = li.E;
            var carte = new Border();
            carte.Background = Coul.P(Coul.Carte);
            carte.BorderBrush = Coul.P(Coul.Bord);
            carte.BorderThickness = new Thickness(0, 1, 0, 0);
            carte.Padding = new Thickness(18, 10, 12, 10);
            var gr = U.Grille("Auto", "Auto", "*", "Auto");
            var cb = Interrupteur.Creer("Ne se lance pas", "Se lance");
            cb.Margin = new Thickness(0, 0, 12, 0);
            cb.VerticalAlignment = VerticalAlignment.Center;
            cb.IsChecked = e.Actif;
            cb.Click += delegate
            {
                U.Proteger(delegate
                {
                    bool v = cb.IsChecked == true;
                    if (LectureDemarrage.Definir(e, v)) e.Actif = v; else cb.IsChecked = !v;
                });
                blocs.Maj();
                MajCompteur();
            };
            var ic = IconeFichier.Element(e.Icone, "E7E8");
            ((FrameworkElement)ic).Margin = new Thickness(0, 0, 10, 0);
            ((FrameworkElement)ic).VerticalAlignment = VerticalAlignment.Center;
            // Un nom court sur une ligne, l'explication sur deux lignes au plus, le nom technique complet en info-bulle.
            var tx = new StackPanel();
            tx.VerticalAlignment = VerticalAlignment.Center;
            string lisible = li.Lisible, expl = Explication(e, lisible);
            var nom = U.Gras(lisible, Coul.Texte, Police.Corps);
            nom.TextWrapping = TextWrapping.NoWrap;
            nom.TextTrimming = TextTrimming.CharacterEllipsis;
            tx.Children.Add(nom);
            if (expl.Length > 0)
            {
                var ex = U.Texte(expl, Coul.Sous, Police.Petit, new Thickness(0, 2, 0, 0));
                ex.TextTrimming = TextTrimming.WordEllipsis;
                ex.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
                ex.LineHeight = 17;
                ex.MaxHeight = 34;   // deux lignes au plus
                tx.Children.Add(ex);
            }
            // En petit : comment il se lance, puis l'éditeur (ou ce qu'il lance).
            string qui = !string.IsNullOrEmpty(e.Editeur) ? e.Editeur : e.Commande;
            var sous = U.Texte(Mode(e) + (string.IsNullOrEmpty(qui) ? "" : "  ·  " + qui), Coul.Discret, Police.Petit, new Thickness(0, 2, 0, 0));
            sous.TextWrapping = TextWrapping.NoWrap;
            sous.TextTrimming = TextTrimming.CharacterEllipsis;
            tx.Children.Add(sous);
            // Programmes connus : un conseil très court (le garder, le couper sans souci, ou à toi de voir).
            var cs = Conseil(e, lisible);
            if (cs != null)
            {
                var tc = new TextBlock();
                tc.TextWrapping = TextWrapping.Wrap;
                tc.FontSize = Police.Petit;
                tc.Margin = new Thickness(0, 4, 0, 0);
                var r1 = new System.Windows.Documents.Run(L.T(cs[1] == "V" ? "Coupe-le sans souci : " : (cs[1] == "G" ? "Garde-le : " : "À toi de voir : ")));
                r1.Foreground = Coul.P(cs[1] == "V" ? Coul.Vert : (cs[1] == "G" ? Coul.Orange : Coul.Texte));
                r1.FontWeight = FontWeights.SemiBold;
                var r2 = new System.Windows.Documents.Run(L.T(cs[2]));
                r2.Foreground = Coul.P(Coul.Sous);
                tc.Inlines.Add(r1);
                tc.Inlines.Add(r2);
                tx.Children.Add(tc);
            }
            if (e.Impact > 0)
            {
                string coul = e.Impact > 3000 ? Coul.Rouge : (e.Impact > 1000 ? Coul.Orange : Coul.Vert);
                var pi = U.Pastille("Ralentit le démarrage : " + (e.Impact / 1000.0).ToString("N1", CultureInfo.GetCultureInfo("fr-FR")) + " s", coul);
                pi.Margin = new Thickness(0, 6, 0, 0);
                pi.HorizontalAlignment = HorizontalAlignment.Left;
                tx.Children.Add(pi);
            }
            carte.ToolTip = InfoTechnique(li);
            U.Cellule(gr, cb, 0); U.Cellule(gr, ic, 1); U.Cellule(gr, tx, 2);
            // Ce que Tweakium a ajouté peut aussi être retiré (le raccourci est supprimé, le programme reste).
            if (AjoutDemarrage.EstAjoute(e))
            {
                var ret = U.Bouton("Retirer", delegate { if (AjoutDemarrage.Retirer(e)) Lire(); }, null, "E74D");
                ret.Margin = new Thickness(12, 0, 0, 0);
                ret.VerticalAlignment = VerticalAlignment.Center;
                U.Cellule(gr, ret, 3);
            }
            carte.Child = gr;
            carte.MouseEnter += delegate { carte.Background = Coul.P(Coul.Survol); };
            carte.MouseLeave += delegate { carte.Background = Coul.P(Coul.Carte); };
            // Clic droit : le ranger dans un autre type.
            carte.MouseRightButtonUp += delegate (object s, System.Windows.Input.MouseButtonEventArgs a)
            {
                a.Handled = true;
                if (BlocsTypes.Ranger(li.NomType, li.R.Type, li.R.ParToi, TypesLogiciels.ListeDemarrage, Couleur)) Reclasser();
            };
            return carte;
        }

        // Nom à afficher : les tâches planifiées portent souvent un nom technique (BraveSoftwareUpdateTaskMachineCore{GUID}) ;
        // on prend alors la description du programme lancé, ou le nom sans GUID ni version, mots séparés.
        static readonly Regex ReGuid = new Regex(@"\{?[0-9A-Fa-f]{8}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{12}\}?");
        static readonly Regex ReVersion = new Regex(@"\d+(\.\d+){1,3}");
        static string Nettoyer(string s)
        {
            s = ReVersion.Replace(ReGuid.Replace(s ?? "", " "), " ");
            s = Regex.Replace(s, "([a-z])([A-Z])", "$1 $2");          // GoogleUpdaterTask -> Google Updater Task
            s = Regex.Replace(s, "[_]+", " ");
            return Regex.Replace(s, @"\s+", " ").Trim();
        }
        static string Lettres(string s) { return Regex.Replace((s ?? "").ToLowerInvariant(), "[^a-z]", ""); }

        static string NomLisible(ElementDemarrage e)
        {
            string n = e.Nom ?? "";
            if (e.Type == "Tache")
            {
                string prog = "";
                try { if (!string.IsNullOrEmpty(e.Fichier) && File.Exists(e.Fichier)) prog = (FileVersionInfo.GetVersionInfo(e.Fichier).FileDescription ?? "").Trim(); } catch { }
                n = prog.Length > 0 ? prog : Nettoyer(n);
                if (n.Length == 0) n = e.Nom ?? "";
            }
            else if (ReGuid.IsMatch(n) || n.Length > 48) { string c = Nettoyer(n); if (c.Length > 0) n = c; }
            // « Brave Update », « Google Updater », « Microsoft Edge Update » -> « Mise à jour de … »
            var m = Regex.Match(n, @"^(.+?)\s*(Update|Updater|Update Service)$", RegexOptions.IgnoreCase);
            if (m.Success)
            {
                string produit = Regex.Replace(m.Groups[1].Value, "Software$", "", RegexOptions.IgnoreCase).Trim();
                if (produit.Length > 0) n = "Mise à jour de " + produit;
            }
            return n;
        }

        // Conseils pour les programmes courants : { motif, V (coupe-le sans souci) / G (garde-le) / C (à toi de voir), texte }.
        // Le motif est cherché dans le nom affiché, le nom d'origine, la commande et le fichier. Le premier qui correspond gagne.
        const string Launcher = "il s'ouvre tout seul quand tu lances un de ses jeux.";
        const string Discussion = "il s'ouvre quand tu le lances. D'ici là, tu apparais hors ligne.";
        const string Peripherique = "sans lui, les réglages de ta souris ou de ton clavier (DPI, macros, lumières) ne s'appliquent pas.";
        const string Synchro = "coupé, tes fichiers ne se synchronisent plus tant que tu ne l'ouvres pas.";
        static readonly string[][] Conseils =
        {
            new[] { @"google\s*updat|googleupdate", "G", "il met Chrome à jour. Coupé, Chrome ne reçoit plus ses correctifs de sécurité tout seul." },
            new[] { @"edge.*updat|edgeupdate", "G", "il met à jour Edge et WebView2, dont beaucoup d'applis ont besoin pour s'afficher." },
            new[] { @"brave.*updat", "G", "il met Brave à jour. Coupé, Brave ne reçoit plus ses correctifs de sécurité tout seul." },
            new[] { @"office automatic updates", "G", "il met Office à jour. Coupé, Office ne reçoit plus ses correctifs tout seul." },
            new[] { @"default browser agent", "V", "il dit seulement à Mozilla quel navigateur tu utilises." },
            new[] { @"firefox background update", "V", "Firefox se met aussi à jour quand tu l'ouvres." },
            new[] { @"microsoftedgeautolaunch|msedge.*no-startup-window", "V", "Edge se prépare en avance pour s'ouvrir plus vite. Rien d'autre ne change." },
            new[] { @"opera.*assistant|browser_assistant", "V", "un assistant d'Opera. Le navigateur marche sans lui." },
            new[] { @"officebackgroundtaskhandler|office feature updates|office performance monitor", "V", "une tâche de fond d'Office. Office marche aussi sans elle." },
            new[] { @"onedrive", "C", Synchro },
            new[] { @"googledrivefs|google drive", "C", Synchro },
            new[] { @"dropbox", "C", Synchro },
            new[] { @"\bsteam", "V", Launcher },
            new[] { @"epicgameslauncher|epic games", "V", Launcher },
            new[] { @"eadesktop|\bea app\b", "V", Launcher },
            new[] { @"ubisoft|\bupc\.exe|uplay", "V", Launcher },
            new[] { @"battle\.net", "V", Launcher },
            new[] { @"galaxyclient|gog galaxy", "V", Launcher },
            new[] { @"riotclient|riot client", "V", Launcher },
            new[] { @"vanguard|vgtray", "C", "c'est l'anti-triche de Riot (Valorant, League of Legends). Si un de ces jeux refuse de se lancer, rallume-le." },
            new[] { @"discord|\bteams\b|msteams|skype|whatsapp|telegram", "V", Discussion },
            new[] { @"\bzoom\b", "V", "Zoom s'ouvre quand tu rejoins une réunion." },
            new[] { @"spotify", "V", "Spotify s'ouvre quand tu le lances. Rien d'autre ne change." },
            new[] { @"claude", "C", "coupé, ouvre Claude toi-même après un redémarrage si tu veux piloter ce PC à distance." },
            new[] { @"sharex", "C", "coupé, la touche Impr. écran ne passe plus par ShareX tant qu'il est fermé." },
            new[] { @"blitz", "C", "coupé, ouvre Blitz toi-même avant tes parties." },
            new[] { @"overwolf|outplayed|\bmedal", "C", "coupé, il n'enregistre plus tes clips tant que tu ne l'ouvres pas." },
            new[] { @"powertoys", "C", "coupé, ses raccourcis (FancyZones, PowerToys Run…) attendent que tu l'ouvres." },
            new[] { @"wallpaper\s*engine|wallpaper(32|64)\.exe", "C", "coupé, plus de fond d'écran animé tant que tu ne l'ouvres pas." },
            new[] { @"rainmeter|translucenttb", "C", "coupé, ton bureau perd ses retouches tant que tu ne l'ouvres pas." },
            new[] { @"parsec|anydesk|teamviewer|rustdesk", "C", "coupé, personne ne peut prendre la main sur ce PC à distance avant que tu l'ouvres." },
            new[] { @"lghub|\bg hub\b|logitech g|razer|synapse|icue|corsair|steelseries", "G", Peripherique },
            new[] { @"rtss|rivatuner", "G", "sans lui, plus de limite d'images par seconde ni de compteur en jeu." },
            new[] { @"afterburner", "G", "sans lui, ta courbe de ventilateurs et ton overclock ne s'appliquent pas." },
            new[] { @"elgato|stream\s*deck", "G", "sans lui, les touches de ton Stream Deck ne font rien." },
            new[] { @"rtkaud|realtek|ravcpl|ravbg|rtkngui", "G", "il gère le son Realtek (prises jack, effets). Mieux vaut ne pas y toucher." },
            new[] { @"nvtmrep", "V", "il envoie les rapports de plantage à Nvidia. Rien d'autre ne change." },
            new[] { @"nvidia|nvbackend", "C", "coupé, l'overlay Nvidia (Alt+Z) et l'enregistrement des parties attendent que tu ouvres l'appli Nvidia." },
            new[] { @"radeonsoftware|amd software|adrenalin", "C", "coupé, l'overlay AMD et ses réglages rapides attendent que tu ouvres le logiciel AMD." },
            new[] { @"securityhealth", "C", "c'est juste l'icône de Sécurité Windows. L'antivirus de Windows marche aussi sans elle." },
            new[] { @"malwarebytes|avast|\bavg\b|kaspersky|bitdefender|norton|\beset\b|mcafee", "G", "c'est ton antivirus. Coupé, il ne te protège plus dès le démarrage." },
            new[] { @"adobe|acrobat|ccxprocess", "V", "les logiciels Adobe marchent aussi sans lui." },
            new[] { @"jusched|java update", "V", "il cherche seulement les mises à jour de Java." },
            new[] { @"itunes", "V", "il ouvre iTunes quand tu branches un iPhone. Rien d'autre ne change." },
            new[] { @"ccleaner", "V", "lance CCleaner toi-même quand tu en as besoin." },
        };
        static readonly Regex[] MotifsConseils = Conseils.Select(c => new Regex(c[0], RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)).ToArray();

        static string[] Conseil(ElementDemarrage e, string lisible)
        {
            string t = lisible + " " + e.Nom + " " + e.Commande + " " + e.Fichier;
            for (int i = 0; i < Conseils.Length; i++) if (MotifsConseils[i].IsMatch(t)) return Conseils[i];
            return null;
        }

        // Ce que fait l'élément, quand la description dit autre chose que le nom (sans les parenthèses qui l'entourent parfois).
        static string Explication(ElementDemarrage e, string lisible)
        {
            if (e.Type == "Appli") return "";
            string d = (e.Description ?? "").Trim();
            if (d.StartsWith("(") && d.EndsWith(")")) d = d.Substring(1, d.Length - 2).Trim();
            if (d.Length == 0) return "";
            string ld = Lettres(Nettoyer(d)), ln = Lettres(Nettoyer(e.Nom)), ll = Lettres(lisible);
            if (ld.Length == 0 || ld == ll || ld == ln || ln.StartsWith(ld) || ld.StartsWith(ln) || ll.StartsWith(ld)) return "";
            return d;
        }

        static object InfoTechnique(Ligne li)
        {
            var e = li.E;
            var l = new List<string>();
            l.Add((e.Type == "Tache" ? "Tâche planifiée : " : "Nom : ") + (e.Type == "Tache" && !string.IsNullOrEmpty(e.Chemin) ? e.Chemin : e.Nom));
            if (!string.IsNullOrEmpty(e.Description)) l.Add(e.Description);
            if (!string.IsNullOrEmpty(e.Commande)) l.Add("Lance : " + e.Commande);
            l.Add("Type : " + li.R.Type + " (" + li.R.Pourquoi + ")");
            l.Add("Clic droit : le ranger dans un autre type.");
            var tb = new TextBlock();
            tb.Text = L.T(string.Join("\n", l.ToArray()));
            tb.TextWrapping = TextWrapping.Wrap;
            tb.MaxWidth = 560;
            return tb;
        }

        // Recherche : le nom, l'éditeur, ce qu'il lance, son mode de lancement ou son type (« jeux » montre tous les jeux).
        public override void QuandFiltre()
        {
            if (blocs == null) return;
            string q = TexteRecherche.ToLowerInvariant();
            foreach (var l in lignes)
            {
                l.B.Visible = q.Length == 0 || l.Texte.Contains(q) || (l.R.Type + " " + L.T(l.R.Type)).ToLowerInvariant().Contains(q);
                l.Carte.Visibility = l.B.Visible ? Visibility.Visible : Visibility.Collapsed;
            }
            blocs.Maj();
            MajCompteur();
        }

        public override void MajCompteur()
        {
            if (Compteur == null) return;
            int n = lignes.Count, a = lignes.Count(l => l.E.Actif);
            Compteur.Text = L.T(n == 0 ? "" : a + " sur " + n + " se lancent avec Windows");
        }
    }

    public static class LectureDemarrage
    {
        static readonly Regex Donnee = new Regex("<Data Name=['\"]([^'\"]+)['\"]>([^<]*)</Data>");

        public static Dictionary<string, string> DonneesEvenement(EventRecord ev)
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (Match m in Donnee.Matches(ev.ToXml())) d[m.Groups[1].Value] = m.Groups[2].Value;
            return d;
        }

        static string Decouper(string c)
        {
            c = Environment.ExpandEnvironmentVariables(c ?? "").Trim();
            var m = Regex.Match(c, "^\"([^\"]+)\"");
            if (m.Success) return m.Groups[1].Value;
            m = Regex.Match(c, @"^(.+?\.exe)", RegexOptions.IgnoreCase);
            if (m.Success) return m.Groups[1].Value;
            return c.Split(' ')[0];
        }
        static string[] Info(string f)
        {
            var r = new[] { "", "" };
            try { if (!string.IsNullOrEmpty(f) && File.Exists(f)) { var v = FileVersionInfo.GetVersionInfo(f); r[0] = (v.CompanyName ?? "").Trim(); r[1] = (v.FileDescription ?? "").Trim(); } } catch { }
            return r;
        }
        static bool Approuve(string cle, string nom)
        {
            var v = Reg.Valeur(cle, nom) as byte[];
            if (v != null && v.Length > 0) return (v[0] & 1) == 0;
            return true;
        }
        static string NomFichier(string f) { try { return Path.GetFileName(f ?? "").ToLowerInvariant(); } catch { return ""; } }

        // Fil STA (raccourcis et planificateur de tâches passent par COM).
        public static List<ElementDemarrage> Tout()
        {
            var res = new List<ElementDemarrage>();
            var impact = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            try
            {
                var q = new EventLogQuery("Microsoft-Windows-Diagnostics-Performance/Operational", PathType.LogName, "*[System[(EventID=101)]]");
                q.ReverseDirection = true;
                using (var r = new EventLogReader(q))
                {
                    int n = 0;
                    EventRecord ev;
                    while (n < 300 && (ev = r.ReadEvent()) != null)
                    {
                        using (ev)
                        {
                            n++;
                            var d = DonneesEvenement(ev);
                            string nom, tt;
                            int t;
                            if (!d.TryGetValue("FileName", out nom) || !d.TryGetValue("TotalTime", out tt) || !int.TryParse(tt, out t) || nom.Length == 0) continue;
                            int deja;
                            if (!impact.TryGetValue(nom, out deja) || deja < t) impact[nom] = t;
                        }
                    }
                }
            }
            catch { }
            Func<string, int> imp = f => { int v; return impact.TryGetValue(NomFichier(f), out v) ? v : 0; };

            var sources = new[]
            {
                new[] { @"HKCU:\Software\Microsoft\Windows\CurrentVersion\Run", @"HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run", "Ton compte" },
                new[] { @"HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Run", @"HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run", "Tous les comptes" },
                new[] { @"HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Run", @"HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run32", "Tous les comptes (32 bits)" }
            };
            foreach (var s in sources)
            {
                try
                {
                    using (var k = Reg.Ouvrir(s[0]))
                    {
                        if (k == null) continue;
                        foreach (string nom in k.GetValueNames())
                        {
                            if (nom.Length == 0) continue;
                            string cmd = Convert.ToString(k.GetValue(nom));
                            string exe = Decouper(cmd);
                            var i = Info(exe);
                            res.Add(new ElementDemarrage { Type = "Run", Nom = nom, Commande = cmd, Fichier = exe, Editeur = i[0], Description = i[1], Ou = s[2], CleApprouve = s[1], Actif = Approuve(s[1], nom), Impact = imp(exe) });
                        }
                    }
                }
                catch { }
            }

            dynamic shell = null;
            try { shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); } catch { }
            foreach (var s in new[]
            {
                new[] { Environment.GetFolderPath(Environment.SpecialFolder.Startup), @"HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder", "Dossier Démarrage" },
                new[] { Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup), @"HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder", "Dossier Démarrage (tous)" }
            })
            {
                try
                {
                    if (string.IsNullOrEmpty(s[0]) || !Directory.Exists(s[0])) continue;
                    foreach (string f in Directory.GetFiles(s[0]))
                    {
                        string nomF = Path.GetFileName(f);
                        if (string.Equals(nomF, "desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                        string cible = f;
                        if (shell != null && f.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
                        {
                            try { string t = shell.CreateShortcut(f).TargetPath; if (!string.IsNullOrEmpty(t)) cible = t; } catch { }
                        }
                        var i = Info(cible);
                        res.Add(new ElementDemarrage { Type = "Dossier", Nom = Path.GetFileNameWithoutExtension(f), Commande = cible, Fichier = cible, Editeur = i[0], Description = i[1], Ou = s[2], CleApprouve = s[1], NomApprouve = nomF, Actif = Approuve(s[1], nomF), Impact = imp(cible) });
                    }
                }
                catch { }
            }

            // Applis du Store qui démarrent avec Windows (Paramètres > Applications > Démarrage).
            const string bas = @"HKCU:\Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData";
            foreach (string pk in Reg.SousCles(bas))
            {
                foreach (string t in Reg.SousCles(bas + "\\" + pk))
                {
                    string cle = bas + "\\" + pk + "\\" + t;
                    object st = Reg.Valeur(cle, "State");
                    if (!(st is int)) continue;
                    int v = (int)st;
                    res.Add(new ElementDemarrage { Type = "Appli", Nom = pk.Split('_')[0], Commande = t, Description = "Appli du Store", Ou = "Appli du Store", Cle = cle, Actif = v == 2 || v == 4 });
                }
            }

            // Tâches planifiées lancées à l'ouverture de session ou au démarrage (hors celles de Microsoft).
            try
            {
                dynamic ts = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
                ts.Connect();
                var pile = new Stack<object>();
                pile.Push(ts.GetFolder("\\"));
                while (pile.Count > 0)
                {
                    dynamic f = pile.Pop();
                    string chemin = f.Path;
                    if (chemin.StartsWith("\\Microsoft", StringComparison.OrdinalIgnoreCase)) continue;
                    dynamic sous = f.GetFolders(0);
                    int ns = sous.Count;
                    for (int i = 1; i <= ns; i++) pile.Push(sous[i]);
                    dynamic taches = f.GetTasks(1);
                    int nt = taches.Count;
                    for (int i = 1; i <= nt; i++)
                    {
                        try
                        {
                            dynamic t = taches[i];
                            dynamic def = t.Definition;
                            bool auDemarrage = false;
                            dynamic decl = def.Triggers;
                            int nd = decl.Count;
                            for (int j = 1; j <= nd; j++) { int ty = decl[j].Type; if (ty == 8 || ty == 9) auDemarrage = true; }
                            if (!auDemarrage) continue;
                            string exe = "";
                            dynamic actions = def.Actions;
                            if (actions.Count > 0) { dynamic a = actions[1]; if ((int)a.Type == 0) exe = Environment.ExpandEnvironmentVariables((string)a.Path ?? "").Trim('"'); }
                            var inf = Info(exe);
                            string desc = "";
                            try { desc = (string)def.RegistrationInfo.Description ?? ""; } catch { }
                            res.Add(new ElementDemarrage { Type = "Tache", Nom = (string)t.Name, Chemin = (string)t.Path, Commande = exe, Fichier = exe, Editeur = inf[0], Description = desc, Ou = "Tâche planifiée", Actif = (bool)t.Enabled, Impact = imp(exe) });
                        }
                        catch { }
                    }
                }
            }
            catch (Exception e) { Programme.Trace("Tâches planifiées : " + e.Message); }

            foreach (var e in res) e.Icone = IconeFichier.Lire(e.Fichier, 0);
            return res;
        }

        public static bool Definir(ElementDemarrage e, bool actif)
        {
            if (Programme.Simulation)
            {
                Journal.Ecrire("(simulation) Démarrage « " + e.Nom + " » : " + (actif ? "activé" : "désactivé") + " seulement à l'écran.", "Attention");
                return true;
            }
            try
            {
                switch (e.Type)
                {
                    case "Run":
                    case "Dossier":
                        {
                            // Même méthode que le Gestionnaire des tâches : l'entrée reste, Windows ne la lance plus.
                            string nom = !string.IsNullOrEmpty(e.NomApprouve) ? e.NomApprouve : e.Nom;
                            var octets = new byte[12];
                            if (actif) octets[0] = 2;
                            else { octets[0] = 3; Array.Copy(BitConverter.GetBytes(DateTime.Now.ToFileTime()), 0, octets, 4, 8); }
                            using (var k = Reg.Creer(e.CleApprouve))
                            {
                                if (k == null) throw new Exception("clé inaccessible : " + e.CleApprouve);
                                k.SetValue(nom, octets, RegistryValueKind.Binary);
                            }
                            break;
                        }
                    case "Appli":
                        using (var k = Reg.Ouvrir(e.Cle, true))
                        {
                            if (k == null) throw new Exception("clé introuvable");
                            k.SetValue("State", actif ? 2 : 1, RegistryValueKind.DWord);
                        }
                        break;
                    case "Tache":
                        {
                            dynamic ts = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
                            ts.Connect();
                            string chemin = e.Chemin ?? ("\\" + e.Nom);
                            int i = chemin.LastIndexOf('\\');
                            string dossier = i <= 0 ? "\\" : chemin.Substring(0, i);
                            dynamic t = ts.GetFolder(dossier).GetTask(chemin.Substring(i + 1));
                            t.Enabled = actif;
                            break;
                        }
                }
                Journal.Ecrire("Démarrage : « " + e.Nom + " » " + (actif ? "réactivé" : "ne se lance plus avec Windows") + ".", "OK");
                return true;
            }
            catch (Exception x) { Journal.Ecrire("Démarrage « " + e.Nom + " » : " + x.Message, "Erreur"); return false; }
        }
    }

    // ----- Ajouter un programme au démarrage : un raccourci dans le dossier Démarrage de l'utilisateur -----
    // Il apparaît ensuite dans la page avec son interrupteur, et un bouton « Retirer » (seulement pour ce que Tweakium a ajouté).
    public static class AjoutDemarrage
    {
        static string Liste { get { return Path.Combine(Programme.Dossier, "demarrage-ajouts.txt"); } }
        static string Dossier { get { return Environment.GetFolderPath(Environment.SpecialFolder.Startup); } }
        const string CleApprouve = @"HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder";

        static List<string> Ajouts()
        {
            try { if (File.Exists(Liste)) return File.ReadAllLines(Liste).Where(l => l.Trim().Length > 0).ToList(); } catch { }
            return new List<string>();
        }
        static void Noter(List<string> l)
        {
            try { Directory.CreateDirectory(Programme.Dossier); File.WriteAllLines(Liste, l.ToArray()); } catch (Exception e) { Programme.Trace("Liste des ajouts au démarrage : " + e.Message); }
        }

        public static bool EstAjoute(ElementDemarrage e)
        {
            if (e == null || e.Type != "Dossier" || string.IsNullOrEmpty(e.NomApprouve)) return false;
            string f = Path.Combine(Dossier, e.NomApprouve);
            return Ajouts().Any(l => string.Equals(l, f, StringComparison.OrdinalIgnoreCase));
        }

        // Le champ de texte reprend le style de la recherche, avec une autre icône que la loupe.
        static void Icone(TextBox tb, string glyphe)
        {
            tb.Loaded += delegate
            {
                tb.ApplyTemplate();
                var pile = new Stack<DependencyObject>();
                pile.Push(tb);
                while (pile.Count > 0)
                {
                    var o = pile.Pop();
                    var t = o as TextBlock;
                    if (t != null && t.Text == "") { t.Text = ((char)Convert.ToInt32(glyphe, 16)).ToString(); return; }
                    for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) pile.Push(VisualTreeHelper.GetChild(o, i));
                }
            };
        }

        static TextBlock Etiquette(string texte, double haut)
        {
            var t = U.Gras(texte, Coul.Sous, Police.Petit);
            t.Margin = new Thickness(0, haut, 0, 6);
            return t;
        }

        // existants : ce que la page a lu (pour prévenir d'un doublon) ; apres : relire la page. Les deux peuvent être nuls (captures).
        public static FenetreTweakium Fenetre(List<ElementDemarrage> existants, Action apres)
        {
            var c = new ContenuBoite();
            c.Titre = "Ajouter un programme au démarrage";
            c.Glyphe = "E710";
            c.Couleur = Coul.Vert;
            c.Intro = "Il se lancera à chaque ouverture de ta session Windows. Tu pourras l'éteindre ou le retirer ici quand tu veux.";
            var sp = new StackPanel();
            sp.Children.Add(Etiquette("Programme", 18));
            var ligne = U.Grille("*", "Auto");
            var chemin = Etapes.ChampTexte("", 300, "Choisis un programme (.exe) ou un raccourci");
            chemin.Width = double.NaN;
            chemin.HorizontalAlignment = HorizontalAlignment.Stretch;
            chemin.Height = 36;
            Icone(chemin, "E7C3");
            var parcourir = U.Bouton("Parcourir…", delegate
            {
                var d = new Microsoft.Win32.OpenFileDialog();
                d.Title = "Programme à lancer avec Windows";
                d.Filter = "Programmes et raccourcis (*.exe;*.lnk;*.bat;*.cmd)|*.exe;*.lnk;*.bat;*.cmd|Tous les fichiers (*.*)|*.*";
                try { d.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles); } catch { }
                if (d.ShowDialog(Window.GetWindow(chemin)) == true) chemin.Text = d.FileName;
            }, null, "E8E5");
            parcourir.Margin = new Thickness(8, 0, 0, 0);
            U.Cellule(ligne, chemin, 0);
            U.Cellule(ligne, parcourir, 1);
            sp.Children.Add(ligne);
            sp.Children.Add(Etiquette("Options de lancement (facultatif)", 16));
            var options = Etapes.ChampTexte("", 300, "Exemple : --minimized");
            options.Width = double.NaN;
            options.HorizontalAlignment = HorizontalAlignment.Stretch;
            options.Height = 36;
            Icone(options, "E713");
            sp.Children.Add(options);
            sp.Children.Add(U.Texte("Seulement si le programme le demande. Sinon, laisse vide.", Coul.Discret, Police.Petit, new Thickness(0, 6, 0, 0)));
            var reduit = Etapes.Option(null, "Ouvrir sa fenêtre réduite dans la barre des tâches", false, null);
            reduit.Margin = new Thickness(0, 12, 0, 0);
            sp.Children.Add(reduit);
            c.Extra = sp;
            c.Choix.Add(new Choix("Annuler", MessageBoxResult.Cancel));
            c.Choix.Add(new Choix("Ajouter au démarrage", MessageBoxResult.OK) { Principal = true, Glyphe = "E710" });
            c.PrincipalCree = delegate (Button b)
            {
                Action maj = delegate { b.IsEnabled = Fichier(chemin.Text).Length > 0; };
                chemin.TextChanged += delegate { maj(); };
                maj();
            };
            return Boite.Construire(c, delegate (MessageBoxResult r)
            {
                if (r != MessageBoxResult.OK) return;
                string f = Fichier(chemin.Text);
                if (f.Length == 0) return;
                if (existants != null)
                {
                    var deja = existants.FirstOrDefault(x => string.Equals(x.Fichier ?? "", Cible(f), StringComparison.OrdinalIgnoreCase));
                    if (deja != null && !U.Oui("« " + Path.GetFileNameWithoutExtension(f) + " » est déjà dans la liste (" + deja.Ou + ")" + (deja.Actif ? "" : ", éteint") + ".\n\nL'ajouter quand même ?")) return;
                }
                Ajouter(f, options.Text.Trim(), reduit.IsChecked == true);
                if (apres != null) apres();
            });
        }

        // Chemin tapé ou choisi, sans guillemets ; vide s'il ne mène à aucun fichier.
        static string Fichier(string s)
        {
            s = Environment.ExpandEnvironmentVariables((s ?? "").Trim().Trim('"'));
            try { return s.Length > 0 && File.Exists(s) ? Path.GetFullPath(s) : ""; } catch { return ""; }
        }
        static string Cible(string f)
        {
            if (!f.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) return f;
            try { dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); string t = sh.CreateShortcut(f).TargetPath; if (!string.IsNullOrEmpty(t)) return t; } catch { }
            return f;
        }

        static void Ajouter(string f, string options, bool reduit)
        {
            string nom = Path.GetFileNameWithoutExtension(f);
            if (Programme.Simulation)
            {
                Journal.Ecrire("(simulation) Démarrage : « " + nom + " » serait ajouté. Rien n'est écrit.", "Attention");
                return;
            }
            try
            {
                Directory.CreateDirectory(Dossier);
                string lnk = Path.Combine(Dossier, nom + ".lnk");
                for (int i = 2; File.Exists(lnk); i++) lnk = Path.Combine(Dossier, nom + " (" + i + ").lnk");
                dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                bool raccourci = f.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase);
                string cible = raccourci ? Cible(f) : f;
                if (raccourci && string.Equals(cible, f, StringComparison.OrdinalIgnoreCase))
                {
                    // Raccourci spécial (appli du Store, installateur Windows…) : copié tel quel.
                    File.Copy(f, lnk);
                }
                else
                {
                    dynamic s = sh.CreateShortcut(lnk);
                    if (raccourci)
                    {
                        dynamic o = sh.CreateShortcut(f);
                        s.TargetPath = cible;
                        s.Arguments = options.Length > 0 ? options : (string)o.Arguments;
                        s.WorkingDirectory = (string)o.WorkingDirectory;
                        s.IconLocation = (string)o.IconLocation;
                    }
                    else
                    {
                        s.TargetPath = f;
                        s.Arguments = options;
                        s.WorkingDirectory = Path.GetDirectoryName(f);
                    }
                    s.WindowStyle = reduit ? 7 : 1;
                    s.Description = "Ajouté par Tweakium";
                    s.Save();
                }
                // Une ancienne entrée éteinte du même nom ne doit pas bloquer le nouveau raccourci.
                using (var k = Reg.Ouvrir(CleApprouve, true)) { if (k != null) k.DeleteValue(Path.GetFileName(lnk), false); }
                var l = Ajouts();
                l.Add(lnk);
                Noter(l);
                Journal.Ecrire("Démarrage : « " + nom + " » se lancera à l'ouverture de ta session.", "OK");
            }
            catch (Exception x) { Journal.Ecrire("Démarrage : impossible d'ajouter « " + nom + " » : " + x.Message, "Erreur"); }
        }

        public static bool Retirer(ElementDemarrage e)
        {
            string lisible = e.Nom;
            if (!U.Oui("Retirer « " + lisible + " » du démarrage ?\n\nSeul le raccourci ajouté par Tweakium est supprimé. Le programme reste installé.")) return false;
            if (Programme.Simulation)
            {
                Journal.Ecrire("(simulation) Démarrage : « " + lisible + " » serait retiré. Rien n'est écrit.", "Attention");
                return false;
            }
            try
            {
                string lnk = Path.Combine(Dossier, e.NomApprouve);
                if (File.Exists(lnk)) File.Delete(lnk);
                using (var k = Reg.Ouvrir(CleApprouve, true)) { if (k != null) k.DeleteValue(e.NomApprouve, false); }
                Noter(Ajouts().Where(l => !string.Equals(l, lnk, StringComparison.OrdinalIgnoreCase)).ToList());
                Journal.Ecrire("Démarrage : « " + lisible + " » retiré.", "OK");
                return true;
            }
            catch (Exception x) { Journal.Ecrire("Démarrage : impossible de retirer « " + lisible + " » : " + x.Message, "Erreur"); return false; }
        }
    }

    // ----- Page Mesures : avant / après -----
    public class PageMesures : Page
    {
        static string Fichier { get { return Path.Combine(Programme.Dossier, "mesures.json"); } }
        StackPanel zone;
        TextBox etiquette;
        Button bouton;

        public PageMesures()
        {
            Cle = "Mesures"; Titre = "Mesures"; Glyphe = "E9D9";
            SousTitre = "Ce que tes réglages changent vraiment : images par seconde en jeu, démarrage, mémoire, latence.";
        }

        // Même présentation que Réinstallation : une carte de couleur par mesure, un bouton principal plein, le dernier
        // résultat en grandes tuiles (avec l'écart à la première mesure), et toutes les mesures dans un tableau repliable.
        protected override void Remplir()
        {
            MesureFps.Ajouter(Liste);   // images par seconde dans un jeu, avant / après (MesureFps.cs) : la mesure qui compte le plus pour un joueur
            StackPanel corps;
            var c = Cartes.Carte("E9D9", Couleur, "Démarrage, mémoire et latence", "Une mesure avant tes réglages, une autre après un redémarrage.",
                "Fais une mesure avant tes réglages, puis une après un redémarrage. Ferme tes jeux et logiciels lourds pendant la mesure.", out corps);
            corps.Children.Add(Etapes.Section("Nom de la mesure"));
            etiquette = Etapes.ChampTexte("", 280, "Nom (ex. : avant, après jeu)");
            etiquette.Height = 34;
            etiquette.Margin = new Thickness(0, 0, 0, 10);
            corps.Children.Add(etiquette);
            bouton = Etapes.Principal("Mesurer maintenant", Mesurer, "E9D9", Couleur);
            var eff = U.Bouton("Effacer les mesures", delegate
            {
                if (!U.Oui("Effacer toutes les mesures ?")) return;
                try { File.Delete(Fichier); } catch { }
                Montrer();
            }, null, "E74D");
            Etapes.Boutons(corps, bouton, eff);
            zone = new StackPanel();
            zone.Margin = new Thickness(0, 6, 0, 0);
            corps.Children.Add(zone);
            Liste.Children.Add(c);
            Montrer();
        }

        static List<object> Lire()
        {
            var l = new List<object>();
            try
            {
                if (File.Exists(Fichier))
                {
                    Ajouter(l, J.Lire(J.LireFichier(Fichier)));
                }
            }
            catch { }
            if (l.Count == 0 && BlocsTypes.EnCaptures) l.AddRange(Exemple());
            return l;
        }

        // Captures d'écran sans mesure sur le PC : deux mesures d'exemple (jamais enregistrées), pour montrer les résultats.
        static List<object> Exemple()
        {
            return new List<object>
            {
                new Dictionary<string, object> { { "Etiquette", "Avant" }, { "Date", "2026-12-04 18:02" }, { "Demarrage", 24.3 }, { "DemarrageBureau", 9.8 }, { "MemoireUtilisee", 5.42 }, { "Processus", 182 }, { "Services", 121 }, { "Dpc", 0.41 }, { "Interruptions", 0.22 }, { "CpuRepos", 4 } },
                new Dictionary<string, object> { { "Etiquette", "Après" }, { "Date", "2026-12-04 18:31" }, { "Demarrage", 18.1 }, { "DemarrageBureau", 7.2 }, { "MemoireUtilisee", 4.61 }, { "Processus", 141 }, { "Services", 96 }, { "Dpc", 0.18 }, { "Interruptions", 0.12 }, { "CpuRepos", 2 } }
            };
        }

        // Les mesures enregistrées par l'ancienne version PowerShell sont parfois emballées
        // dans { "value": [ ... ], "Count": n } : on les déballe pour qu'elles s'affichent.
        static void Ajouter(List<object> l, object o)
        {
            var t = o as IList;
            if (t != null) { foreach (object x in t) Ajouter(l, x); return; }
            var d = o as IDictionary<string, object>;
            if (d == null) return;
            object v;
            if (d.TryGetValue("value", out v) && v is IList && !d.ContainsKey("Date")) { Ajouter(l, v); return; }
            l.Add(d);
        }

        void Montrer()
        {
            zone.Children.Clear();
            var l = Lire();
            if (l.Count == 0)
            {
                zone.Children.Add(Cartes.NouvelEtat(Coul.Discret, "E9D9", "Aucune mesure pour l'instant", "Fais-en une maintenant (avant tes réglages), puis une autre après un redémarrage.").Cadre);
                return;
            }
            // Dernière mesure en grandes tuiles, avec l'écart à la première (plus bas = mieux pour toutes ces valeurs).
            object der = l[l.Count - 1], pre = l[0];
            bool seule = l.Count == 1;
            zone.Children.Add(Etapes.Section("Dernière mesure : « " + J.S(der, "Etiquette") + " »"));
            var tuiles = new List<Cartes.Chiffre>();
            foreach (var x in new[] { new[] { "Demarrage", "Démarrage", "s", "E7E8" }, new[] { "MemoireUtilisee", "Mémoire utilisée", L.Go, "E964" }, new[] { "Processus", "Processus", "", "E9F5" }, new[] { "Dpc", "Latence (DPC)", "%", "EC4A" } })
            {
                var t = Cartes.NouveauChiffre(x[1], x[3]);
                object v = J.V(der, x[0]);
                if (v == null) { Cartes.PoserBrut(t, "—", L.T("non mesuré"), Coul.Discret); tuiles.Add(t); continue; }
                double dv = J.N(der, x[0]);
                string valeur = dv.ToString(x[0] == "Processus" ? "0" : "0.##", L.Culture) + (x[2].Length > 0 ? " " + x[2] : "");
                string coul = Coul.Discret, sous = L.T("première mesure");
                if (!seule && J.V(pre, x[0]) != null)
                {
                    sous = Cartes.Ecart(dv, J.N(pre, x[0]), true, false, x[2], 3, out coul) + "  " + L.T("depuis « " + J.S(pre, "Etiquette") + " »");
                }
                Cartes.PoserBrut(t, valeur, sous, coul);
                tuiles.Add(t);
            }
            zone.Children.Add(Cartes.Rangee(tuiles.ToArray()));
            var cols = new[] { new[] { "Etiquette", "Mesure" }, new[] { "Date", "Date" }, new[] { "Demarrage", "Démarrage (s)" }, new[] { "DemarrageBureau", "Jusqu'au Bureau (s)" }, new[] { "MemoireUtilisee", "Mémoire utilisée (Go)" }, new[] { "Processus", "Processus" }, new[] { "Services", "Services actifs" }, new[] { "Dpc", "DPC (%)" }, new[] { "Interruptions", "Interruptions (%)" }, new[] { "CpuRepos", "Processeur au repos (%)" } };
            var lignes = new List<string[]>();
            var couleurs = new List<string[]>();
            for (int ri = 0; ri < l.Count; ri++)
            {
                var ligne = new string[cols.Length];
                var cl = new string[cols.Length];
                for (int ci = 0; ci < cols.Length; ci++)
                {
                    object v = J.V(l[ri], cols[ci][0]);
                    string txt = v != null ? Convert.ToString(v, CultureInfo.InvariantCulture) : "—";
                    // Référence : la première mesure qui a une valeur dans cette colonne.
                    object p0 = null; int r0 = -1;
                    for (int k = 0; k < l.Count && p0 == null; k++) { p0 = J.V(l[k], cols[ci][0]); r0 = k; }
                    if (ri > r0 && ci >= 2 && v != null && p0 != null)
                    {
                        try
                        {
                            double d = Convert.ToDouble(v, CultureInfo.InvariantCulture) - Convert.ToDouble(p0, CultureInfo.InvariantCulture);
                            if (d < 0) { cl[ci] = Coul.Vert; txt += "  ▼"; } else if (d > 0) { cl[ci] = Coul.Orange; txt += "  ▲"; }
                        }
                        catch { }
                    }
                    ligne[ci] = txt;
                }
                lignes.Add(ligne);
                couleurs.Add(cl);
            }
            var tableau = new StackPanel();
            tableau.Children.Add(Cartes.Tableau(cols.Select(x => x[1]).ToArray(), lignes, couleurs));
            tableau.Children.Add(Etapes.Note("▼ en vert : mieux que la première mesure. ▲ en orange : moins bien. Le démarrage est celui du dernier allumage du PC : redémarre entre deux mesures."));
            zone.Children.Add(Etapes.Repliable("Toutes les mesures (" + l.Count + ")", tableau, "Mesures|Toutes", false));
        }

        void Mesurer()
        {
            string nom = (etiquette.Text ?? "").Trim();
            if (nom.Length == 0) nom = "Mesure " + (Lire().Count + 1);
            bouton.IsEnabled = false;
            var lib = ((StackPanel)bouton.Content).Children[1] as TextBlock;
            if (lib != null) lib.Text = L.T("Mesure en cours (10 s)…");
            Dictionary<string, object> m = null;
            string erreur = null;
            U.Fond(delegate
            {
                try { m = Prendre(); } catch (Exception e) { erreur = e.Message; }
            }, delegate
            {
                bouton.IsEnabled = true;
                if (lib != null) lib.Text = L.T("Mesurer maintenant");
                if (m == null) { Journal.Ecrire("Mesure impossible : " + erreur, "Erreur"); return; }
                m["Etiquette"] = nom;
                var l = Lire();
                l.Add(m);
                try { File.WriteAllText(Fichier, J.Ecrire(l), new UTF8Encoding(true)); } catch (Exception e) { Journal.Ecrire("Mesure non enregistrée : " + e.Message, "Erreur"); }
                Montrer();
                Journal.Ecrire("Mesure « " + nom + " » enregistrée.", "OK");
            });
        }

        static Dictionary<string, object> Prendre()
        {
            var m = new Dictionary<string, object>();
            m["Date"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            try
            {
                var q = new EventLogQuery("Microsoft-Windows-Diagnostics-Performance/Operational", PathType.LogName, "*[System[(EventID=100)]]");
                q.ReverseDirection = true;
                using (var r = new EventLogReader(q))
                using (var ev = r.ReadEvent())
                {
                    if (ev != null)
                    {
                        var d = LectureDemarrage.DonneesEvenement(ev);
                        string v; int n;
                        if (d.TryGetValue("BootTime", out v) && int.TryParse(v, out n)) m["Demarrage"] = Math.Round(n / 1000.0, 1);
                        if (d.TryGetValue("MainPathBootTime", out v) && int.TryParse(v, out n)) m["DemarrageBureau"] = Math.Round(n / 1000.0, 1);
                        if (ev.TimeCreated.HasValue) m["DateDemarrage"] = ev.TimeCreated.Value.ToString("dd/MM HH:mm");
                    }
                }
            }
            catch { }
            using (var s = new ManagementObjectSearcher("SELECT TotalVisibleMemorySize, FreePhysicalMemory FROM Win32_OperatingSystem"))
                foreach (ManagementObject o in s.Get())
                    using (o) m["MemoireUtilisee"] = Math.Round((Convert.ToDouble(o["TotalVisibleMemorySize"]) - Convert.ToDouble(o["FreePhysicalMemory"])) / 1048576.0, 2);
            m["Processus"] = Process.GetProcesses().Length;
            try { m["Services"] = ServiceController.GetServices().Count(x => { try { return x.Status == ServiceControllerStatus.Running; } catch { return false; } }); } catch { }
            // Temps processeur passé en DPC et interruptions (latence), moyenne sur 10 secondes.
            double dpc = 0, inter = 0; int nb = 0;
            for (int i = 0; i < 10; i++)
            {
                try
                {
                    using (var s = new ManagementObjectSearcher("SELECT PercentDPCTime, PercentInterruptTime FROM Win32_PerfFormattedData_PerfOS_Processor WHERE Name='_Total'"))
                        foreach (ManagementObject o in s.Get())
                            using (o) { dpc += Convert.ToDouble(o["PercentDPCTime"]); inter += Convert.ToDouble(o["PercentInterruptTime"]); nb++; }
                }
                catch { }
                System.Threading.Thread.Sleep(1000);
            }
            if (nb > 0) { m["Dpc"] = Math.Round(dpc / nb, 2); m["Interruptions"] = Math.Round(inter / nb, 2); }
            try
            {
                double total = 0; int n = 0;
                using (var s = new ManagementObjectSearcher("SELECT LoadPercentage FROM Win32_Processor"))
                    foreach (ManagementObject o in s.Get()) using (o) { if (o["LoadPercentage"] != null) { total += Convert.ToDouble(o["LoadPercentage"]); n++; } }
                if (n > 0) m["CpuRepos"] = Math.Round(total / n, 0);
            }
            catch { }
            return m;
        }
    }

    // ----- Page Pilotes : seulement les pilotes utiles, sans les surcouches des constructeurs -----
    public class PagePilotes : Page
    {
        class Gpu { public string Nom, Version, Ven, Dev; }
        class PiloteWU
        {
            public string Id, Titre, Classe, Modele, Fournisseur, Date; public long Taille; public CheckBox Case;
            public DateTime? DateBrute;                                       // date donnée par Windows Update (01/01/1970 = aucune)
            public List<string> Materiels = new List<string>();              // identifiants matériels visés (une entrée par appareil)
            public List<PiloteInstalle> Installes = new List<PiloteInstalle>(); // pilote actuel de chaque appareil visé
            public bool PlusAncien;                                           // pas plus récent que celui installé
        }
        public class PiloteInstalle { public string Fournisseur, Version; public DateTime? Date; }
        const string AppNvcp = "shell:AppsFolder\\NVIDIACorp.NVIDIAControlPanel_56jybvy8sckqj!NVIDIACorp.NVIDIAControlPanel";
        static string ExeNvcp { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"NVIDIA Corporation\Control Panel Client\nvcplui.exe"); } }
        static readonly Regex Surcouche = new Regex(@"Nahimic|A-Volute|Sonic ?(Studio|Radar)|\bMSI\b|Micro-Star|Dragon ?Center|Mystic ?Light|Killer|Rivet|SmartByte|Armoury|\bROG\b|\bAura\b|RGB|Gigabyte|App Center|Dolby|\bDTS\b|Waves|MaxxAudio|Audio Console|Control Cent|Utility|Software Component|SoftwareComponent|Extension|Lenovo Vantage|MyASUS|Dell (Optimizer|Command)|HP (Smart|Command)", RegexOptions.IgnoreCase);

        List<Gpu> gpus = new List<Gpu>();
        StackPanel zoneGpu, zoneNvcp, zoneWU, zoneInventaire;
        Cartes.Etat etatNvidia, etatNvcp;   // tuiles d'état : pilote Nvidia (à jour ?), panneau classique (installé ?)
        TextBlock texteNvidia, texteNvcp;
        Button boutonInstallerWU;
        // Une seule couleur pour toutes les cartes : celle de la page (vert, orange et rouge restent pour l'état).
        string CGpu { get { return Couleur; } }
        string CNvcp { get { return Couleur; } }
        string CWU { get { return Couleur; } }
        string CInventaire { get { return Couleur; } }
        string[] dernierNvidia;   // { version, date, lien }
        string typeDernierNvidia; // type (Game Ready / Studio) de dernierNvidia
        int demandeNvidia;        // numéro de la dernière demande : une réponse plus ancienne est ignorée
        List<PiloteWU> pilotesWU = new List<PiloteWU>();
        bool rechercheWU;
        bool exemple;             // captures d'écran : listes d'exemple, la vraie lecture ne les remplace pas
        FrameworkElement carteWU, carteInventaire;

        public PagePilotes()
        {
            Cle = "Pilotes"; Titre = "Pilotes"; Glyphe = "E964";
            SousTitre = "Seulement les pilotes utiles, en dernière version. Pas de logiciel de marque en plus.";
            // La vérification de chaque jour (VeilleNvidia.cs) a une réponse plus neuve de Nvidia : la tuile la montre, pour
            // ne pas dire « à jour » quand la notification vient de dire le contraire.
            VeilleNvidia.Change += delegate
            {
                var r = VeilleNvidia.Reponse;
                if (texteNvidia == null || gpus == null || r == null || exemple) return;
                var gpu = gpus.FirstOrDefault(g => g.Ven == "10DE");
                string type = Etapes.C("TypeNvidia") == "Studio" ? "Studio" : "GameReady";
                if (gpu == null || VeilleNvidia.Type != type || (dernierNvidia != null && typeDernierNvidia == type && dernierNvidia[0] == r[0])) return;
                dernierNvidia = r;
                typeDernierNvidia = type;
                MontrerNvidia(gpu, r);
            };
        }

        // Même présentation que Réinstallation : une carte de couleur par sujet, une phrase, le reste derrière « Détails »,
        // l'état dans une tuile teintée (vert = à jour, orange = mise à jour), un bouton principal plein.
        protected override void Remplir()
        {
            exemple = false;
            StackPanel corps;
            var e1 = Cartes.Carte("E7F4", CGpu, "Carte graphique", "Le pilote seul, sans Nvidia App, GeForce Experience ni Adrenalin complet.", null, out corps);
            zoneGpu = new StackPanel();
            zoneGpu.Children.Add(Etapes.Note("Lecture de la carte graphique…"));
            corps.Children.Add(zoneGpu);
            corps.Children.Add(Progression.Zone("Pilote Nvidia allégé", "Panneau de configuration NVIDIA classique"));
            Liste.Children.Add(e1);

            zoneNvcp = new StackPanel();
            Liste.Children.Add(zoneNvcp);

            var e3 = Cartes.Carte("E895", CWU, "Autres pilotes", "Chipset, réseau, Wi-Fi, son, Bluetooth et stockage, pris chez Windows Update.",
                "Pris chez Windows Update : pilotes officiels des fabricants (Intel, AMD, Realtek…), signés par Microsoft. Les logiciels en plus (Nahimic, MSI Center, Killer, RGB…) sont écartés.", out corps);
            zoneWU = new StackPanel();
            zoneWU.Children.Add(Cartes.NouvelEtat(Coul.Discret, "E721", "Pas encore cherché", "Clique « Chercher » (une à deux minutes).").Cadre);
            corps.Children.Add(zoneWU);
            boutonInstallerWU = U.Bouton("Installer la sélection", InstallerWU, null, "E896");
            boutonInstallerWU.IsEnabled = false;
            Etapes.Boutons(corps, Etapes.Principal("Chercher", ChercherWU, "E721", CWU), boutonInstallerWU);
            corps.Children.Add(Progression.Zone("Pilotes Windows Update"));
            Liste.Children.Add(e3);
            carteWU = e3;

            var e4 = Cartes.Carte("E950", CInventaire, "Pilotes installés", "Version et date des pilotes de tes composants (sans les pilotes génériques de Windows).", null, out corps);
            zoneInventaire = new StackPanel();
            zoneInventaire.Children.Add(Etapes.Note("Lecture…"));
            corps.Children.Add(zoneInventaire);
            Liste.Children.Add(e4);
            carteInventaire = e4;

            LireGpu();
            LireInventaire();
        }

        public override void QuandMateriel() { if (zoneGpu != null && gpus != null) MontrerGpu(); }

        // ----- Carte graphique -----
        void LireGpu()
        {
            var l = new List<Gpu>();
            U.Fond(delegate
            {
                using (var s = new ManagementObjectSearcher("SELECT Name, DriverVersion, PNPDeviceID FROM Win32_VideoController"))
                    foreach (ManagementObject o in s.Get())
                        using (o)
                        {
                            var m = Regex.Match(Convert.ToString(o["PNPDeviceID"]), "VEN_([0-9A-F]{4})&DEV_([0-9A-F]{4})", RegexOptions.IgnoreCase);
                            l.Add(new Gpu { Nom = Convert.ToString(o["Name"]), Version = Convert.ToString(o["DriverVersion"]), Ven = m.Groups[1].Value.ToUpperInvariant(), Dev = m.Groups[2].Value.ToUpperInvariant() });
                        }
            }, delegate { gpus = l; MontrerGpu(); });
        }

        void MontrerGpu()
        {
            zoneGpu.Children.Clear();
            texteNvidia = null;   // l'ancien texte n'est plus affiché : pas de recherche pendant la reconstruction
            etatNvidia = null;
            bool nvidia = gpus.Any(g => g.Ven == "10DE"), amd = gpus.Any(g => g.Ven == "1002"), intel = gpus.Any(g => g.Ven == "8086");
            // Chaque carte : une ligne discrète (nom et version) ; l'état du pilote Nvidia va dans sa tuile.
            foreach (var g in gpus.Where(x => x.Ven != "10DE" || !(nvidia || Materiel.ToutAfficher)))
                zoneGpu.Children.Add(Cartes.NouvelEtat(Coul.Discret, "E7F4", g.Nom, "Pilote installé : " + g.Version).Cadre);
            if (nvidia || Materiel.ToutAfficher)
            {
                var gn = gpus.FirstOrDefault(x => x.Ven == "10DE");
                etatNvidia = Cartes.NouvelEtat(Coul.Discret, "E721", gn != null ? gn.Nom : "Nvidia", "");
                zoneGpu.Children.Add(etatNvidia.Cadre);
                texteNvidia = etatNvidia.Texte;
                zoneGpu.Children.Add(Etapes.Section("Type de pilote Nvidia"));
                zoneGpu.Children.Add(Etapes.Puces("TypeNvidia", new[] { new[] { "GameReady", "Game Ready", "Pour les jeux : sort le jour des nouveaux jeux." }, new[] { "Studio", "Studio", "Pour la création (montage, 3D, stream) : sort moins souvent, testé plus longtemps." } }, Etapes.C("TypeNvidia") ?? "GameReady", ChercherNvidia));
                var options = new StackPanel();
                options.Margin = new Thickness(26, 0, 0, 6);
                options.Children.Add(Etapes.Option("NvGarderApp", "Garder Nvidia App si elle est installée", true, "Sinon, l'installation allégée la désinstalle."));
                options.Children.Add(Etapes.Option("NvHdAudio", "Garder le son par HDMI / DisplayPort", true, "Utile si ton écran ou ta télé a des haut-parleurs. Sinon, décoche."));
                options.Children.Add(Etapes.Option("NvPhysX", "Garder PhysX (quelques anciens jeux)", true, null));
                options.Children.Add(Etapes.Option("NvPropre", "Installation propre (remet les réglages du pilote à zéro)", false, null));
                zoneGpu.Children.Add(Etapes.Repliable("Ce que garde le pilote allégé", options, "Pilotes|OptionsNvidia", true));
                Etapes.Boutons(zoneGpu,
                    Etapes.Principal("Installer le pilote allégé", delegate { InstallerNvidia(null); }, "E896", CGpu),
                    U.Bouton("Chercher la dernière version", delegate { dernierNvidia = null; ChercherNvidia(); }, null, "E721"),
                    U.Bouton("J'ai déjà le fichier", delegate
                    {
                        var d = new Microsoft.Win32.OpenFileDialog();
                        d.Filter = "Pilote Nvidia (*.exe)|*.exe";
                        d.Title = "Choisir le pilote Nvidia téléchargé sur nvidia.com";
                        d.InitialDirectory = Etapes.Telechargements;
                        if (d.ShowDialog(U.Fenetre) == true) InstallerNvidia(d.FileName);
                    }, null, "E8E5"),
                    U.Bouton("Site Nvidia", delegate { U.Lien("https://www.nvidia.com/fr-fr/drivers/"); }, null, "E8A7"));
                ChercherNvidia();
            }
            if (amd || Materiel.ToutAfficher)
            {
                zoneGpu.Children.Add(Etapes.Section("AMD : type de pilote"));
                zoneGpu.Children.Add(Etapes.Puces("TypeAmd", new[] { new[] { "Recent", "Adrenalin récent", "Le plus récent (optionnel), avec les derniers correctifs de jeux." }, new[] { "WHQL", "Recommandé (WHQL)", "Version certifiée par Microsoft, plus stable." } }, "WHQL", null));
                zoneGpu.Children.Add(Cartes.NouvelEtat(Coul.Discret, "E946", "Sur le site d'AMD, choisis « Pilote uniquement »", "Tu as le pilote sans le logiciel Adrenalin.",
                    "AMD ne permet pas de télécharger le pilote automatiquement. Sur la page d'AMD, prends la version choisie ci-dessus, puis dans l'installateur choisis « Pilote uniquement » (Driver Only) : tu as le pilote sans le logiciel Adrenalin. Windows Update (plus bas) propose aussi le pilote AMD seul, parfois un peu plus ancien.", null, null).Cadre);
                Etapes.Boutons(zoneGpu, Etapes.Principal("Page des pilotes AMD", delegate { U.Lien("https://www.amd.com/fr/support/download/drivers.html"); }, "E8A7", CGpu));
            }
            if (intel && !nvidia && !amd) zoneGpu.Children.Add(Cartes.NouvelEtat(Coul.Discret, "E895", "Graphismes Intel", "Le pilote arrive par Windows Update (plus bas).").Cadre);

            // Panneau Nvidia classique
            zoneNvcp.Children.Clear();
            etatNvcp = null;
            if (nvidia || Materiel.ToutAfficher)
            {
                StackPanel corps;
                var e2 = Cartes.Carte("E713", CNvcp, "Panneau de configuration NVIDIA classique", "Le vrai panneau d'avant, sans le Microsoft Store ni la Nvidia App.",
                    "Le vrai panneau d'avant, sans passer par le Microsoft Store ni par la Nvidia App, avec son entrée dans le clic droit du Bureau.", out corps);
                etatNvcp = Cartes.NouvelEtat(Coul.Discret, "E713", "Lecture…", "");
                corps.Children.Add(etatNvcp.Cadre);
                texteNvcp = etatNvcp.Texte;
                MajNvcp();
                Etapes.Boutons(corps,
                    Etapes.Principal("Installer la version classique", delegate { Moteur.Appeler("Install-NvcpClassique", null); }, "E896", CNvcp),
                    U.Bouton("Ajouter au clic droit du Bureau", delegate { Moteur.Appeler("Set-MenuNvcp", Moteur.P("Oui", true), delegate { MajNvcp(); }, false); }, null, "E710"),
                    U.Bouton("Retirer du clic droit", delegate { Moteur.Appeler("Set-MenuNvcp", Moteur.P("Oui", false), delegate { MajNvcp(); }, false); }, null, "E738"),
                    U.Bouton("Ouvrir le panneau", delegate { if (File.Exists(ExeNvcp)) U.Lancer(ExeNvcp, null); else U.Lancer("explorer.exe", AppNvcp); }, null, "E8A7"));
                zoneNvcp.Children.Add(e2);
            }
        }

        void MajNvcp()
        {
            if (texteNvcp == null) return;
            string version = null;
            bool autonome = false, menu = false;
            U.Fond(delegate
            {
                autonome = File.Exists(ExeNvcp);
                menu = Reg.Existe(@"HKCR:\DesktopBackground\Shell\TweakerNvidia");
                foreach (string k in Reg.SousCles(@"HKCU:\Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages"))
                    if (k.StartsWith("NVIDIACorp.NVIDIAControlPanel_", StringComparison.OrdinalIgnoreCase)) { var p = k.Split('_'); version = p.Length > 1 ? p[1] : "?"; break; }
            }, delegate
            {
                if (etatNvcp == null) return;
                string titre = autonome ? "Version classique installée (sans Store)" : (version != null ? "Installé en version Store (" + version + ")." : "Pas installé.");
                string t = menu ? "Présent dans le clic droit du Bureau." : "Absent du clic droit du Bureau.";
                etatNvcp.Poser(autonome ? Coul.Vert : version != null ? Coul.Orange : Coul.Discret, autonome ? "E73E" : "E713", titre, t);
                etatNvcp.Cadre.ToolTip = autonome ? ExeNvcp : null;
            });
        }

        // Version Nvidia lisible : 32.0.15.6614 -> 566.14
        static string VersionNvidia(string v) { return PiloteNvidia.Lisible(v); }

        // Demande à Nvidia le dernier pilote pour cette carte (même service que celui de son propre logiciel).
        void ChercherNvidia()
        {
            if (texteNvidia == null) return;
            var gpu = gpus.FirstOrDefault(g => g.Ven == "10DE");
            if (gpu == null) { if (etatNvidia != null) etatNvidia.Poser(Coul.Discret, "E7F4", "Nvidia", "Aucune carte Nvidia détectée."); return; }
            bool studio = Etapes.C("TypeNvidia") == "Studio";
            string type = studio ? "Studio" : "GameReady";
            if (dernierNvidia != null && typeDernierNvidia == type) { MontrerNvidia(gpu, dernierNvidia); return; }
            dernierNvidia = null;
            int demande = ++demandeNvidia;
            var texte = texteNvidia;
            if (etatNvidia != null) etatNvidia.Poser(Coul.Discret, "E721", gpu.Nom, "Installé : " + VersionNvidia(gpu.Version) + "  ·  Recherche du dernier pilote " + (studio ? "Studio" : "Game Ready") + "…");
            string[] res = null;
            string erreur = null;
            string build = Reg.Chaine(@"HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuildNumber") ?? Environment.OSVersion.Version.Build.ToString();
            U.Fond(delegate
            {
                res = PiloteNvidia.Demander(gpu.Dev, studio, build, out erreur);
            }, delegate
            {
                // Une demande plus récente (autre type choisi, page refaite) est passée depuis : cette réponse ne compte plus.
                if (demande != demandeNvidia || !ReferenceEquals(texte, texteNvidia)) return;
                if (res != null && res[0].Length > 0)
                {
                    dernierNvidia = res;
                    typeDernierNvidia = type;
                    MontrerNvidia(gpu, res);
                }
                else
                {
                    dernierNvidia = null;
                    if (etatNvidia != null) etatNvidia.Poser(Coul.Discret, "E7BA", gpu.Nom + " (installé : " + VersionNvidia(gpu.Version) + ")", "Le service de Nvidia n'a pas répondu (" + (erreur ?? "?") + "). Télécharge le pilote sur nvidia.com puis utilise « J'ai déjà le fichier ».");
                }
            });
        }

        void MontrerNvidia(Gpu gpu, string[] res)
        {
            if (texteNvidia == null) return;
            string inst = VersionNvidia(gpu.Version);
            bool aJour = PiloteNvidia.Comparer(inst, res[0]) >= 0;
            if (etatNvidia != null)
                etatNvidia.Poser(aJour ? Coul.Vert : Coul.Orange, aJour ? "E73E" : "E896", gpu.Nom + " : " + (aJour ? "tu es à jour" : "une mise à jour est disponible"),
                    "Installé : " + inst + "  ·  Dernier : " + res[0] + (res[1].Length > 0 ? " (" + res[1] + ")" : ""));
        }

        // Installation « pilote seul » : on garde le pilote, le panneau de configuration classique et, au choix,
        // le son HDMI et PhysX. Tout le reste (Nvidia App, télémétrie, ShadowPlay, FrameView…) est retiré avant l'installation.
        // Sauf si Nvidia App est installée (et « Garder Nvidia App » coché, par défaut) : l'installeur de Nvidia
        // désinstalle ce qui manque au paquet, donc le paquet est alors gardé en entier.
        void InstallerNvidia(string fichier)
        {
            string url = "";
            if (fichier == null)
            {
                string typeChoisi = Etapes.C("TypeNvidia") == "Studio" ? "Studio" : "GameReady";
                if (dernierNvidia == null || dernierNvidia[2].Length == 0 || typeDernierNvidia != typeChoisi) { U.Question("Clique d'abord « Chercher la dernière version », ou utilise « J'ai déjà le fichier ».", "Tweakium", MessageBoxButton.OK, MessageBoxImage.Information); return; }
                url = dernierNvidia[2];
                if (!Regex.IsMatch(url, @"^https://[a-z0-9.-]*\.(nvidia\.com|geforce\.com)/", RegexOptions.IgnoreCase)) { U.Question("Adresse de téléchargement inattendue, refusée :\n" + url, "Tweakium", MessageBoxButton.OK, MessageBoxImage.Stop); return; }
            }
            bool hd = Etapes.O("NvHdAudio"), physx = Etapes.O("NvPhysX"), propre = Etapes.O("NvPropre");
            bool app = PiloteNvidia.AppInstallee(), garderApp = app && Etapes.O("NvGarderApp");
            // Une phrase par ligne : chacune a sa traduction.
            string msg = "Installer le pilote Nvidia en version allégée ?" + (fichier == null ? "\n\nVersion " + dernierNvidia[0] + " (" + (typeDernierNvidia == "Studio" ? "Studio" : "Game Ready") + ")." : "");
            if (garderApp) msg += "\n\nNvidia App est installée : elle est gardée, avec ce dont elle a besoin. Rien n'est retiré du paquet de Nvidia.";
            else msg += "\n\nGardé : pilote, panneau de configuration NVIDIA" + (hd ? ", son HDMI" : "") + (physx ? ", PhysX" : "") + "."
                + (app ? "\nRetiré : Nvidia App (elle sera désinstallée), GeForce Experience, télémétrie, ShadowPlay, FrameView et le reste."
                       : "\nPas installé : Nvidia App, GeForce Experience, télémétrie, ShadowPlay, FrameView et le reste.");
            msg += "\n\nL'écran va clignoter pendant l'installation." + (propre ? "\n\nInstallation propre : les réglages du pilote reviennent à zéro." : "");
            if (U.Question(msg, "Tweakium : pilote Nvidia", MessageBoxButton.YesNo, app && !garderApp ? MessageBoxImage.Warning : MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            Moteur.Appeler("Install-PiloteNvidia", Moteur.P("Fichier", fichier ?? "", "Url", url, "HdAudio", hd, "PhysX", physx, "Propre", propre, "GarderApp", garderApp));
        }

        // ----- Windows Update -----
        void ChercherWU()
        {
            if (rechercheWU) return;
            rechercheWU = true;
            zoneWU.Children.Clear();
            zoneWU.Children.Add(Cartes.NouvelEtat(Coul.Discret, "E721", "Recherche chez Windows Update…", "Une à deux minutes.").Cadre);
            if (boutonInstallerWU != null) boutonInstallerWU.IsEnabled = false;
            var l = new List<PiloteWU>();
            string erreur = null;
            U.FondSta(delegate
            {
                try
                {
                    dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.Session"));
                    dynamic se = s.CreateUpdateSearcher();
                    se.ServerSelection = 2;
                    dynamic r = se.Search("IsInstalled=0 and Type='Driver' and IsHidden=0");
                    dynamic maj = r.Updates;
                    int n = maj.Count;
                    for (int i = 0; i < n; i++)
                    {
                        dynamic u = maj[i];
                        // Pas de date (01/01/1970) ou date symbolique : rien d'affiché, ce n'est pas l'âge du pilote.
                        DateTime? brute = null;
                        try { brute = (DateTime)u.DriverVerDate; } catch { }
                        string four = Convert.ToString(u.DriverProvider);
                        string date = DateUtile(brute, four) ? brute.Value.ToString("dd/MM/yyyy") : "";
                        long taille = 0;
                        try { taille = Convert.ToInt64(u.MaxDownloadSize); } catch { }
                        var p = new PiloteWU { Id = (string)u.Identity.UpdateID, Titre = (string)u.Title, Classe = Convert.ToString(u.DriverClass), Modele = Convert.ToString(u.DriverModel), Fournisseur = four, Date = date, Taille = taille, DateBrute = brute };
                        // Un même paquet peut viser plusieurs appareils (une entrée chacun).
                        try
                        {
                            dynamic entrees = u.WindowsDriverUpdateEntries;
                            int ne = entrees.Count;
                            for (int j = 0; j < ne; j++) { string h = Convert.ToString(entrees[j].DriverHardwareID); if (h.Length > 0 && !p.Materiels.Contains(h, StringComparer.OrdinalIgnoreCase)) p.Materiels.Add(h); }
                        }
                        catch { }
                        try { string h = Convert.ToString(u.DriverHardwareID); if (h.Length > 0 && !p.Materiels.Contains(h, StringComparer.OrdinalIgnoreCase)) p.Materiels.Add(h); } catch { }
                        l.Add(p);
                    }
                }
                catch (Exception e) { erreur = "ERREUR : " + e.Message; }
                // Pilote déjà installé sur chaque appareil visé, pour ne pas présenter un retour en arrière comme une mise à jour.
                if (erreur == null && l.Count > 0)
                {
                    try { LireInstalles(l); }
                    catch (Exception e) { Programme.Trace("Pilotes : lecture des pilotes installés : " + e.Message); }
                }
            }, delegate
            {
                rechercheWU = false;
                MontrerWU(l, erreur);
            });
        }

        static bool EstSurcouche(PiloteWU u) { return Regex.IsMatch(u.Classe ?? "", "^(SoftwareComponent|Extension)$") || Surcouche.IsMatch(u.Titre + " " + u.Modele + " " + u.Fournisseur); }

        // ----- Dates et versions des pilotes -----
        // Certaines dates ne disent pas l'âge du pilote : Intel date exprès ses pilotes de chipset du 18/07/1968 (jour de sa
        // fondation) et Windows ses pilotes intégrés du 21/06/2006, pour que Windows leur préfère tout autre pilote.
        // 01/01/1970 : Windows Update n'a pas de date. Ces dates ne sont ni affichées ni comparées.
        public static bool DateUtile(DateTime? d, string fournisseur)
        {
            if (!d.HasValue || d.Value.Year < 1980) return false;
            if (d.Value.Date == new DateTime(2006, 6, 21) && (fournisseur ?? "").StartsWith("Microsoft", StringComparison.OrdinalIgnoreCase)) return false;
            return true;
        }

        // Date d'un pilote lue par WMI (« 19680718000000.******+000 ») : le jour seul. Convertie en heure locale, elle
        // reculait d'un jour à l'ouest de Greenwich (18/07 devenait 17/07).
        public static DateTime? DateWmi(string dd)
        {
            DateTime d;
            if (dd != null && dd.Length >= 8 && DateTime.TryParseExact(dd.Substring(0, 8), "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) return d;
            return null;
        }

        // Version écrite à la fin du titre (« INTEL - System - 10/3/2016 12:00:00 AM - 10.1.1.38 »), sinon null.
        public static string VersionTitre(string titre)
        {
            var m = Regex.Match(titre ?? "", @"\s-\s(\d+(?:\.\d+){1,3})\s*$");
            return m.Success ? m.Groups[1].Value : null;
        }

        // « INTEL », « Intel » et « Intel Corporation » : le même fabricant.
        static string Famille(string fournisseur)
        {
            var m = Regex.Match(fournisseur ?? "", "[A-Za-z0-9]+");
            return m.Success ? m.Value.ToLowerInvariant() : "";
        }

        // Le pilote proposé est-il plus ancien que celui installé sur chaque appareil visé (ou le même) ? Windows Update
        // classe les pilotes par date : un pilote Intel de 2016 (10.1.1.38) passe donc avant le 10.1.11.3 installé, daté de
        // 1968. On compare les versions, et seulement entre pilotes du même fabricant (un pilote de marque qui remplace celui
        // de Windows reste proposé, comme avant). Un pilote plus ancien n'est pas montré.
        public static bool PlusAncien(string titre, string fournisseur, DateTime? date, List<PiloteInstalle> installes)
        {
            if (installes == null || installes.Count == 0) return false;
            string vWU = VersionTitre(titre);
            foreach (var i in installes)
            {
                // Appareil sans pilote, pas retrouvé, ou pilote d'un autre fabricant : le paquet lui apporte quelque chose.
                if (i == null || string.IsNullOrEmpty(i.Version) || Famille(i.Fournisseur) != Famille(fournisseur)) return false;
                Version va, vb;
                if (vWU != null && Version.TryParse(vWU, out va) && Version.TryParse(i.Version.Trim(), out vb))
                {
                    if (vb < va) return false;
                    continue;
                }
                // Pas de version dans le titre : les dates, si les deux sont de vraies dates.
                bool dWU = DateUtile(date, fournisseur);
                if (dWU && DateUtile(i.Date, i.Fournisseur)) { if (i.Date.Value.Date <= date.Value.Date) return false; continue; }
                // Installé daté d'avant 1980 exprès (Intel) et paquet daté pour de vrai : le paquet est d'avant cette
                // convention, donc plus ancien.
                if (dWU && i.Date.HasValue && i.Date.Value.Year < 1980) continue;
                return false;
            }
            return true;
        }

        // Pilote actuel des appareils visés par chaque paquet (un des identifiants matériels ou compatibles de l'appareil).
        static void LireInstalles(List<PiloteWU> l)
        {
            var voulus = new HashSet<string>(l.SelectMany(x => x.Materiels), StringComparer.OrdinalIgnoreCase);
            if (voulus.Count == 0) return;
            var appareils = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);   // identifiant -> appareils
            using (var s = new ManagementObjectSearcher("SELECT DeviceID, HardwareID, CompatibleID FROM Win32_PnPEntity"))
                foreach (ManagementObject o in s.Get())
                    using (o)
                    {
                        string id = Convert.ToString(o["DeviceID"]);
                        if (id.Length == 0) continue;
                        foreach (string champ in new[] { "HardwareID", "CompatibleID" })
                        {
                            var ids = o[champ] as string[];
                            if (ids == null) continue;
                            foreach (string h in ids)
                            {
                                if (h == null || !voulus.Contains(h)) continue;
                                List<string> a;
                                if (!appareils.TryGetValue(h, out a)) appareils[h] = a = new List<string>();
                                if (!a.Contains(id, StringComparer.OrdinalIgnoreCase)) a.Add(id);
                            }
                        }
                    }
            var pilotes = new Dictionary<string, PiloteInstalle>(StringComparer.OrdinalIgnoreCase);
            using (var s = new ManagementObjectSearcher("SELECT DeviceID, DriverProviderName, DriverVersion, DriverDate FROM Win32_PnPSignedDriver"))
                foreach (ManagementObject d in s.Get())
                    using (d)
                    {
                        string id = Convert.ToString(d["DeviceID"]);
                        if (id.Length > 0) pilotes[id] = new PiloteInstalle { Fournisseur = Convert.ToString(d["DriverProviderName"]), Version = Convert.ToString(d["DriverVersion"]), Date = DateWmi(Convert.ToString(d["DriverDate"])) };
                    }
            foreach (var p in l)
            {
                foreach (string h in p.Materiels)
                {
                    List<string> a;
                    if (!appareils.TryGetValue(h, out a)) { p.Installes.Add(new PiloteInstalle()); continue; }   // pas retrouvé : rien à comparer
                    foreach (string id in a)
                    {
                        PiloteInstalle i;
                        p.Installes.Add(pilotes.TryGetValue(id, out i) ? i : new PiloteInstalle());
                    }
                }
                p.PlusAncien = PlusAncien(p.Titre, p.Fournisseur, p.DateBrute, p.Installes);
            }
        }

        // « Installé : INTEL 10.1.11.3 », ou « Aucun pilote installé pour cet appareil », pour l'infobulle d'une ligne.
        static string TexteInstalle(PiloteWU u)
        {
            if (u.Installes.Count == 0) return null;
            var l = u.Installes.Where(i => !string.IsNullOrEmpty(i.Version))
                .Select(i => (i.Fournisseur + " " + i.Version).Trim() + (DateUtile(i.Date, i.Fournisseur) ? " (" + i.Date.Value.ToString("dd/MM/yyyy") + ")" : ""))
                .Distinct().ToArray();
            if (l.Length == 0) return L.T("Aucun pilote installé pour cet appareil");
            return L.T("Installé : " + string.Join(", ", l));
        }

        void MontrerWU(List<PiloteWU> liste, string erreur)
        {
            zoneWU.Children.Clear();
            pilotesWU = new List<PiloteWU>();
            if (boutonInstallerWU != null) boutonInstallerWU.IsEnabled = false;
            if (erreur != null) { zoneWU.Children.Add(Cartes.NouvelEtat(Coul.Rouge, "E7BA", "Windows Update n'a pas répondu", erreur).Cadre); return; }
            var vrais = liste.Where(x => !EstSurcouche(x)).ToList();
            // Les plus anciens que ceux installés (ou les mêmes) ne sont pas montrés : ce ne sont pas des mises à jour.
            var nouveaux = vrais.Where(x => !x.PlusAncien).ToList();
            if (nouveaux.Count == 0)
            {
                string msg = "Windows Update ne propose aucun pilote plus récent : tout est à jour.";
                if (Reg.Entier(@"HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", "ExcludeWUDriversInQualityUpdate") == 1)
                    msg += " (Les pilotes sont exclus de Windows Update par un réglage de la page Mises à jour : la liste peut être incomplète.)";
                zoneWU.Children.Add(Cartes.NouvelEtat(Coul.Vert, "E73E", "Tout est à jour", msg).Cadre);
            }
            else
                zoneWU.Children.Add(Cartes.NouvelEtat(Coul.Orange, "E896", U.Pluriel(nouveaux.Count, "pilote plus récent", "pilotes plus récents"), "Coche ceux à installer, puis « Installer la sélection ».").Cadre);
            if (nouveaux.Count > 0)
            {
                // Une ligne par pilote : case, nom, date et taille à droite, dans un cadre arrondi.
                var cadre = new Border();
                cadre.CornerRadius = new CornerRadius(12);
                cadre.BorderBrush = Coul.P(Coul.Bord);
                cadre.BorderThickness = new Thickness(1);
                cadre.Background = Coul.P(Coul.Surface);
                cadre.Margin = new Thickness(0, 0, 0, 8);
                var pile = new StackPanel();
                foreach (var u in nouveaux)
                {
                    bool firmware = u.Classe == "Firmware";
                    var g = U.Grille("Auto", "*", "Auto");
                    var cb = new CheckBox();
                    var stc = U.Style("Case");
                    if (stc != null) cb.Style = stc;
                    cb.VerticalAlignment = VerticalAlignment.Center;
                    cb.Margin = new Thickness(0, 0, 12, 0);
                    cb.IsChecked = !firmware;
                    System.Windows.Automation.AutomationProperties.SetName(cb, u.Titre);
                    var t = U.Texte(u.Titre, Coul.Texte, Police.Corps);
                    t.TextWrapping = TextWrapping.NoWrap;
                    t.TextTrimming = TextTrimming.CharacterEllipsis;
                    t.VerticalAlignment = VerticalAlignment.Center;
                    string installe = TexteInstalle(u);
                    t.ToolTip = u.Titre + (string.IsNullOrEmpty(u.Fournisseur) ? "" : "\n" + u.Fournisseur) + (installe == null ? "" : "\n" + installe);
                    // Taille en Ko sous 1 Mo : un pilote de chipset pèse une soixantaine de Ko (« 0 Mo » avant).
                    var info = U.Texte(string.Join("  ·  ", new[] { firmware ? L.T("Micrologiciel") : null, u.Date, u.Taille > 0 ? U.Taille(u.Taille) : null }.Where(x => !string.IsNullOrEmpty(x)).ToArray()), firmware ? Coul.Orange : Coul.Discret, Police.Petit);
                    info.TextWrapping = TextWrapping.NoWrap;
                    info.Margin = new Thickness(12, 0, 0, 0);
                    info.VerticalAlignment = VerticalAlignment.Center;
                    if (firmware) cb.ToolTip = L.T("Mise à jour du micrologiciel (BIOS ou périphérique) : pas cochée d'avance, à faire seulement si tu sais pourquoi.");
                    U.Cellule(g, cb, 0); U.Cellule(g, t, 1); U.Cellule(g, info, 2);
                    var ligne = new Border();
                    ligne.Padding = new Thickness(14, 8, 14, 8);
                    ligne.BorderBrush = Coul.P(Coul.Bord);
                    ligne.BorderThickness = new Thickness(0, pile.Children.Count == 0 ? 0 : 1, 0, 0);
                    ligne.Child = g;
                    ligne.Background = Brushes.Transparent;
                    ligne.Cursor = System.Windows.Input.Cursors.Hand;
                    var cbl = cb;
                    ligne.MouseLeftButtonUp += delegate (object s2, System.Windows.Input.MouseButtonEventArgs ev) { if (!Repli.Dans(ev.OriginalSource as DependencyObject, cbl)) cbl.IsChecked = cbl.IsChecked != true; };
                    u.Case = cb;
                    pilotesWU.Add(u);
                    pile.Children.Add(ligne);
                }
                cadre.Child = pile;
                zoneWU.Children.Add(cadre);
                if (boutonInstallerWU != null) boutonInstallerWU.IsEnabled = true;
            }
            var surcouches = liste.Where(EstSurcouche).ToList();
            if (surcouches.Count > 0)
                zoneWU.Children.Add(Etapes.Note("Ignorés car ce ne sont pas des pilotes (logiciels en plus) : " + string.Join(" ; ", surcouches.Select(x => x.Titre).ToArray())));
        }

        void InstallerWU()
        {
            var ids = pilotesWU.Where(p => p.Case != null && p.Case.IsChecked == true).Select(p => p.Id).ToArray();
            if (ids.Length == 0) { Journal.Ecrire("Coche au moins un pilote.", "Attention"); return; }
            if (!U.Oui("Installer " + U.Pluriel(ids.Length, "pilote", "pilotes") + " depuis Windows Update ?\n\nUn point de restauration est créé d'abord.")) return;
            Moteur.Appeler("Install-PilotesWU", Moteur.P("Ids", ids));
        }

        // ----- Inventaire (Win32_PnPSignedDriver prend quelques secondes : en arrière-plan) -----
        void LireInventaire()
        {
            var classes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { "Display", "Carte graphique" }, { "Net", "Réseau" }, { "MEDIA", "Son" }, { "Bluetooth", "Bluetooth" }, { "System", "Carte mère et chipset" }, { "HDC", "Stockage" }, { "SCSIAdapter", "Stockage" } };
            var res = new List<string[]>();   // classe, nom, fournisseur, version, date, ids, date symbolique (non affichée)
            U.Fond(delegate
            {
                var vus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using (var s = new ManagementObjectSearcher("SELECT DeviceClass, DeviceName, DriverProviderName, DriverVersion, DriverDate, HardWareID FROM Win32_PnPSignedDriver"))
                    foreach (ManagementObject d in s.Get())
                        using (d)
                        {
                            string cl = Convert.ToString(d["DeviceClass"]), nom = Convert.ToString(d["DeviceName"]);
                            string clN;
                            if (!classes.TryGetValue(cl, out clN) || nom.Length == 0) continue;
                            string four = Convert.ToString(d["DriverProviderName"]);
                            // Pilotes génériques de Microsoft : utiles seulement à signaler pour la carte graphique et le stockage.
                            if (four.StartsWith("Microsoft", StringComparison.OrdinalIgnoreCase) && cl != "Display" && cl != "HDC" && cl != "SCSIAdapter") continue;
                            if (Regex.IsMatch(nom, @"WAN Miniport|Virtual|Hyper-V|Kernel Debug|Teredo|ISATAP|Bluetooth Device \(Personal|RFCOMM", RegexOptions.IgnoreCase)) continue;
                            string version = Convert.ToString(d["DriverVersion"]);
                            if (!vus.Add(nom + "|" + version)) continue;
                            // 18/07/1968 (Intel), 21/06/2006 (pilotes de Windows) : pas l'âge du pilote, seulement dans l'infobulle.
                            var dt = DateWmi(Convert.ToString(d["DriverDate"]));
                            bool utile = DateUtile(dt, four);
                            string date = utile ? dt.Value.ToString("dd/MM/yyyy") : "";
                            string symbolique = !utile && dt.HasValue && dt.Value.Year != 1970 ? dt.Value.ToString("dd/MM/yyyy") : "";
                            res.Add(new[] { clN, nom, four, version, date, Convert.ToString(d["HardWareID"]), symbolique });
                        }
            }, delegate
            {
                if (!exemple) MontrerInventaire(res);
            });
        }

        void MontrerInventaire(List<string[]> res)
        {
            zoneInventaire.Children.Clear();
            if (res.Count == 0) { zoneInventaire.Children.Add(Cartes.NouvelEtat(Coul.Discret, "E946", "Aucun pilote lu.", "").Cadre); return; }
            // Un bloc repliable par composant (fermé d'office), ses pilotes collés dessous.
            var glyphes = new Dictionary<string, string> { { "Carte graphique", "E7F4" }, { "Réseau", "E968" }, { "Son", "E767" }, { "Bluetooth", "E702" }, { "Carte mère et chipset", "E950" }, { "Stockage", "EDA2" } };
            var groupes = res.OrderBy(x => x[0], StringComparer.CurrentCultureIgnoreCase).ThenBy(x => x[1], StringComparer.CurrentCultureIgnoreCase).GroupBy(x => x[0]).ToList();
            bool premier = true;
            foreach (var grp in groupes)
            {
                string gl;
                if (!glyphes.TryGetValue(grp.Key, out gl)) gl = "E950";
                bool basique = grp.Any(d => d[0] == "Carte graphique" && d[2].StartsWith("Microsoft", StringComparison.OrdinalIgnoreCase));
                var bloc = Cartes.NouveauPliable(U.Icone(gl, CInventaire, 36, 9, 16), grp.Key, basique ? "Pilote de base de Windows : installe le vrai pilote ci-dessus" : null, Repli.Cle("Pilotes", grp.Key));
                if (basique) bloc.Phrase.Foreground = Coul.P(Coul.Orange);
                bloc.Racine.Margin = new Thickness(0, 0, 0, 8);
                bloc.Compte.Text = L.T(U.Pluriel(grp.Count(), "pilote", "pilotes"));
                // Captures d'écran : le premier bloc ouvert, pour montrer ses lignes (l'exemple : la carte mère).
                if (BlocsTypes.EnCaptures) Repli.Mettre(bloc.Cle, exemple ? grp.Key != "Carte mère et chipset" : !premier);
                premier = false;
                foreach (var d in grp)
                {
                    var g = U.Grille("*", "Auto");
                    var n = U.Texte(d[1], Coul.Texte, Police.Corps);
                    n.TextTrimming = TextTrimming.CharacterEllipsis;
                    n.TextWrapping = TextWrapping.NoWrap;
                    n.VerticalAlignment = VerticalAlignment.Center;
                    n.ToolTip = L.T(d[1] + "\nFournisseur : " + d[2] + "\n" + d[5]
                        + (d[6].Length > 0 ? "\nDate inscrite dans le pilote : " + d[6] + ". Ce n'est pas son âge : le fabricant met exprès une date très ancienne pour que Windows lui préfère tout autre pilote. Seule la version compte." : ""));
                    var v = U.Texte(string.Join("  ·  ", new[] { d[2], d[3], d[4] }.Where(x => !string.IsNullOrEmpty(x)).ToArray()), Coul.Discret, Police.Petit);
                    if (d[6].Length > 0) v.ToolTip = n.ToolTip;
                    v.TextWrapping = TextWrapping.NoWrap;
                    v.Margin = new Thickness(12, 0, 0, 0);
                    v.VerticalAlignment = VerticalAlignment.Center;
                    if (d[0] == "Carte graphique" && d[2].StartsWith("Microsoft", StringComparison.OrdinalIgnoreCase)) { v.Text = L.T("Pilote de base de Windows : installe le vrai pilote ci-dessus"); v.Foreground = Coul.P(Coul.Orange); }
                    U.Cellule(g, n, 0); U.Cellule(g, v, 1);
                    bloc.Lignes.Children.Add(Cartes.LigneBloc(g));
                }
                bloc.Maj();
                zoneInventaire.Children.Add(bloc.Racine);
            }
        }

        // ----- Captures d'écran : listes d'exemple (un PC Intel série 300 dont Windows Update propose les pilotes de chipset
        // de 2016), passées par les mêmes comparaisons que les vraies. Rien n'est lu ni installé.
        public void Exemple()
        {
            if (zoneWU == null || zoneInventaire == null) return;
            exemple = true;
            Func<string, string, DateTime?, long, string[][], PiloteWU> wu = delegate (string titre, string four, DateTime? date, long taille, string[][] installes)
            {
                var p = new PiloteWU { Id = Guid.NewGuid().ToString(), Titre = titre, Classe = "OtherHardware", Fournisseur = four, DateBrute = date, Taille = taille };
                p.Date = DateUtile(date, four) ? date.Value.ToString("dd/MM/yyyy") : "";
                foreach (var i in installes)
                    p.Installes.Add(new PiloteInstalle { Fournisseur = i[0], Version = i[1], Date = i[2].Length > 0 ? (DateTime?)DateTime.ParseExact(i[2], "yyyy-MM-dd", CultureInfo.InvariantCulture) : null });
                p.PlusAncien = PlusAncien(p.Titre, p.Fournisseur, p.DateBrute, p.Installes);
                return p;
            };
            var d16 = new DateTime(2016, 10, 3);
            var chipset = new[] { new[] { "INTEL", "10.1.11.3", "1968-07-18" } };
            var l = new List<PiloteWU>
            {
                wu("Intel - Other hardware - Intel(R) 200 Series Chipset Family PCI Express Root Port #17 - A2E7", "Intel", d16, 60161, chipset),
                wu("Intel - Other hardware - Intel(R) Xeon(R) E3 - 1200/1500 v5/6th Gen Intel(R) Core(TM) PCIe Controller (x16) - 1901", "Intel", d16, 60161, new[] { new[] { "INTEL", "10.1.7.4", "1968-07-18" } }),
                wu("INTEL - System - 10/3/2016 12:00:00 AM - 10.1.1.38", "INTEL", d16, 59579, chipset),
                wu("Intel - Other hardware - Intel(R) Xeon(R) E3 - 1200/1500 v5/6th Gen Intel(R) Core(TM) Gaussian Mixture Model - 1911", "Intel", new DateTime(1970, 1, 1), 60161, new[] { new[] { "", "", "" } }),
                wu("ASMedia Technology Inc - USB - 8/29/2016 12:00:00 AM - 1.16.38.1", "ASMedia Technology Inc", new DateTime(2016, 8, 29), 972952, new[] { new[] { "Microsoft", "10.0.26100.9974", "2026-08-11" } }),
                wu("Intel - Other hardware - Intel(R) 200 Series Chipset Family LPC Controller - A2C9", "Intel", d16, 60161, chipset),
                wu("INTEL - System - 10/3/2016 12:00:00 AM - 10.1.1.38", "INTEL", d16, 59579, new[] { chipset[0], chipset[0] }),
                wu("Intel - Other hardware - Intel(R) 200 Series Chipset Family PCI Express Root Port #8 - A297", "Intel", d16, 60161, chipset),
                wu("Intel - Other hardware - Intel(R) 200 Series Chipset Family PCI Express Root Port #1 - A290", "Intel", d16, 60161, chipset),
            };
            MontrerWU(l, null);
            Func<string, string, string, string, string[]> ligne = delegate (string nom, string four, string version, string date)
            {
                var dt = DateTime.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture);
                bool utile = DateUtile(dt, four);
                return new[] { "Carte mère et chipset", nom, four, version, utile ? dt.ToString("dd/MM/yyyy") : "", "PCI\\VEN_8086", utile ? "" : dt.ToString("dd/MM/yyyy") };
            };
            var inv = new List<string[]>
            {
                new[] { "Carte graphique", "NVIDIA GeForce RTX", "NVIDIA", "32.0.15.8180", "01/10/2026", "PCI\\VEN_10DE", "" },
                ligne("Intel(R) 300 Series Chipset Family LPC Controller (Z370) - A2C9", "INTEL", "10.1.11.3", "1968-07-18"),
                ligne("Intel(R) Host Bridge/DRAM Registers - 3EC2", "INTEL", "10.1.14.8", "1968-07-18"),
                ligne("Intel(R) Management Engine Interface #1", "Intel", "2131.1.4.0", "2021-07-27"),
                ligne("Intel(R) PCI Express Root Port #1 - A290", "INTEL", "10.1.11.3", "1968-07-18"),
                ligne("Intel(R) PCI Express Root Port #17 - A2E7", "INTEL", "10.1.11.3", "1968-07-18"),
                ligne("Intel(R) PCI Express Root Port #5 - A294", "INTEL", "10.1.11.3", "1968-07-18"),
                ligne("Intel(R) PCI Express Root Port #8 - A297", "INTEL", "10.1.11.3", "1968-07-18"),
                ligne("Intel(R) PCIe Controller (x16) - 1901", "INTEL", "10.1.7.4", "1968-07-18"),
                ligne("Intel(R) PMC - A2A1", "INTEL", "10.1.11.3", "1968-07-18"),
                ligne("Intel(R) SMBUS - A2A3", "INTEL", "10.1.11.3", "1968-07-18"),
                ligne("Intel(R) Thermal subsystem - A2B1", "INTEL", "10.1.11.3", "1968-07-18"),
                ligne("Intel(R) Watchdog Timer Driver (Intel(R) WDT)", "Intel", "11.7.0.1000", "2017-09-19"),
            };
            MontrerInventaire(inv);
        }

        // Haut d'une carte (« wu » : Autres pilotes, « inventaire » : Pilotes installés), pour y descendre.
        public double PositionSection(string t)
        {
            var e = t == "wu" ? carteWU : t == "inventaire" ? carteInventaire : null;
            if (Liste == null || e == null) return -1;
            try { return Math.Max(0, e.TranslatePoint(new Point(0, 0), Liste).Y - 10); } catch { return -1; }
        }
    }

    // ----- Dernier pilote Nvidia : le service que le logiciel de Nvidia interroge lui-même -----
    public static class PiloteNvidia
    {
        // Dernière réponse par type (« GameReady » / « Studio ») : { version, date, lien }, et son heure.
        static readonly Dictionary<string, string[]> derniers = new Dictionary<string, string[]>();
        static readonly Dictionary<string, DateTime> heures = new Dictionary<string, DateTime>();

        public static bool Studio { get { return Etapes.C("TypeNvidia") == "Studio"; } }

        // Nvidia vient de répondre (page Pilotes, page Nvidia ou la vérification de chaque jour, VeilleNvidia.cs) : studio, réponse.
        // Appelé sur le fil qui a fait la demande, pas celui de l'interface.
        public static event Action<bool, string[]> Repondu;

        // À appeler hors du fil de l'interface (accès réseau).
        public static string[] Demander(string dev, bool studio, string build, out string erreur)
        {
            erreur = null;
            try
            {
                if (string.IsNullOrEmpty(build)) build = Reg.Chaine(@"HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuildNumber") ?? Environment.OSVersion.Version.Build.ToString();
                string q = "{\"dIDa\":[\"" + dev + "_10DE\"],\"osC\":\"10.0\",\"osB\":\"" + build + "\",\"is6\":\"1\",\"lg\":\"1036\",\"iLp\":\"0\",\"prvMd\":\"0\",\"gcV\":\"3.28.0.417\",\"gIsB\":\"1\",\"dch\":\"1\",\"upCRD\":\"" + (studio ? "1" : "0") + "\",\"isCRD\":\"" + (studio ? "1" : "0") + "\"}";
                string url = "https://gfwsl.geforce.com/nvidia_web_services/controller.gfeclientcontent.NG.php/com.nvidia.services.GFEClientContent_NG.getDispDrvrByDevid/" + Uri.EscapeDataString(q);
                string json = Web.Texte(url, 20000, null);
                var a = J.V(J.Lire(json), "DriverAttributes");
                if (a == null) { erreur = "réponse inattendue de Nvidia"; return null; }
                string lien = J.S(a, "DownloadURLAdmin");
                if (lien.Length == 0) lien = J.S(a, "DownloadURL");
                var res = new[] { J.S(a, "Version"), J.S(a, "ReleaseDateTime"), lien };
                if (res[0].Length == 0) { erreur = "pas de version dans la réponse de Nvidia"; return null; }
                string type = studio ? "Studio" : "GameReady";
                lock (derniers) { derniers[dev + type] = res; heures[dev + type] = DateTime.Now; }
                var r = Repondu;
                if (r != null) { try { r(studio, res); } catch (Exception e) { Programme.Trace("Pilote Nvidia : " + e.Message); } }
                return res;
            }
            catch (Exception e) { erreur = e.Message; return null; }
        }

        // Nvidia App (ou l'ancienne GeForce Experience) est-elle installée ? Son programme, ou sa ligne dans la liste des
        // programmes installés. Le pilote allégé la désinstallerait (l'installeur de Nvidia retire ce qui manque au paquet).
        public static bool AppInstallee()
        {
            try
            {
                string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                if (File.Exists(Path.Combine(pf, @"NVIDIA Corporation\NVIDIA app\CEF\NVIDIA app.exe"))) return true;
                if (File.Exists(Path.Combine(pf, @"NVIDIA Corporation\NVIDIA GeForce Experience\NVIDIA GeForce Experience.exe"))) return true;
                using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"))
                {
                    if (k == null) return false;
                    foreach (string n in k.GetSubKeyNames())
                    {
                        if (!n.StartsWith("{B2FE1952-0186-46C3-BAEC-A80AA35AC5B8}", StringComparison.OrdinalIgnoreCase)) continue;
                        if (n.EndsWith("_Display.NvApp", StringComparison.OrdinalIgnoreCase) || n.EndsWith("_Display.GFExperience", StringComparison.OrdinalIgnoreCase)) return true;
                        using (var e = k.OpenSubKey(n))
                        {
                            string nom = e == null ? "" : Convert.ToString(e.GetValue("DisplayName"));
                            if (nom.StartsWith("NVIDIA app", StringComparison.OrdinalIgnoreCase) || nom.StartsWith("NVIDIA GeForce Experience", StringComparison.OrdinalIgnoreCase)) return true;
                        }
                    }
                }
            }
            catch (Exception e) { Programme.Trace("Nvidia App : " + e.Message); }
            return false;
        }

        // Réponse gardée de moins d'une heure (sinon null).
        public static string[] Recent(string dev, bool studio)
        {
            string k = dev + (studio ? "Studio" : "GameReady");
            lock (derniers)
            {
                string[] r; DateTime h;
                if (derniers.TryGetValue(k, out r) && heures.TryGetValue(k, out h) && (DateTime.Now - h).TotalMinutes < 60) return r;
            }
            return null;
        }

        // Identifiant de la carte Nvidia (DEV_xxxx), lu par WMI. Hors du fil de l'interface.
        public static string Dev()
        {
            try
            {
                using (var s = new ManagementObjectSearcher("SELECT PNPDeviceID FROM Win32_VideoController"))
                    foreach (ManagementObject o in s.Get())
                        using (o)
                        {
                            var m = Regex.Match(Convert.ToString(o["PNPDeviceID"]), "VEN_10DE&DEV_([0-9A-F]{4})", RegexOptions.IgnoreCase);
                            if (m.Success) return m.Groups[1].Value.ToUpperInvariant();
                        }
            }
            catch { }
            return null;
        }

        // La carte Nvidia de ce PC et son pilote : { DEV_xxxx, version lisible « 566.36 », nom }, null sans carte Nvidia.
        // Lu par WMI, hors du fil de l'interface (la première carte Nvidia, comme la page Pilotes).
        public static string[] Installe()
        {
            try
            {
                using (var s = new ManagementObjectSearcher("SELECT Name, DriverVersion, PNPDeviceID FROM Win32_VideoController"))
                    foreach (ManagementObject o in s.Get())
                        using (o)
                        {
                            var m = Regex.Match(Convert.ToString(o["PNPDeviceID"]), "VEN_10DE&DEV_([0-9A-F]{4})", RegexOptions.IgnoreCase);
                            if (m.Success) return new[] { m.Groups[1].Value.ToUpperInvariant(), Lisible(Convert.ToString(o["DriverVersion"])), Convert.ToString(o["Name"]) };
                        }
            }
            catch (Exception e) { Programme.Trace("Pilote Nvidia : carte illisible : " + e.Message); }
            return null;
        }

        // Version de Windows du pilote en version Nvidia : 32.0.15.6636 -> 566.36.
        public static string Lisible(string v)
        {
            var p = (v ?? "").Split('.');
            if (p.Length != 4) return v;
            string c = (p[2] + p[3]);
            if (c.Length < 2) return v;
            c = c.Substring(1);
            if (c.Length < 5) return v;
            return c.Substring(0, 3) + "." + c.Substring(3, 2);
        }

        // « 621.47 » contre « 625.10 » : négatif si a est plus ancien que b.
        public static int Comparer(string a, string b)
        {
            Version va, vb;
            if (Version.TryParse((a ?? "").Trim(), out va) && Version.TryParse((b ?? "").Trim(), out vb)) return va.CompareTo(vb);
            return string.Equals((a ?? "").Trim(), (b ?? "").Trim(), StringComparison.Ordinal) ? 0 : -1;
        }
    }

    // ----- Petit client web (fil d'arrière-plan uniquement) -----
    public static class Web
    {
        public static string Texte(string url, int delai, string agent)
        {
            try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = agent ?? "Tweakium";
            req.Timeout = delai; req.ReadWriteTimeout = delai;
            req.Accept = "application/json, text/html, */*";
            req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            using (var rep = (HttpWebResponse)req.GetResponse())
            using (var s = rep.GetResponseStream())
            using (var lr = new StreamReader(s, Encoding.UTF8))
                return lr.ReadToEnd();
        }
    }

    // ----- Mises à jour de l'outil (dépôt GitHub dans github-repo.txt) -----
    public static class MiseAJour
    {
        public static string Version, Page, Fichier, Empreinte;   // Empreinte : SHA-256 du .exe donnée par GitHub
        public static long Taille;
        public static event Action Change;
        public static string Etat = "";
        public static bool Verifiee;      // GitHub a répondu au moins une fois depuis le lancement
        public static string Derniere;    // dernière version publiée sur GitHub
        public static bool Injoignable;   // la dernière recherche demandée n'a pas pu joindre GitHub (pas d'Internet…)

        // Dépôt des mises à jour : seulement celui écrit dans l'exe. Plus de fichier github-repo.txt lu dans ProgramData :
        // un fichier posé là par un autre programme aurait pu faire télécharger et installer un autre « Tweakium ».
        public static string Depot()
        {
            string d = (Programme.TexteInterne("github-repo.txt") ?? "").Trim();
            return Regex.IsMatch(d, @"^[\w.-]+/[\w.-]+$") ? d : null;
        }

        // Compare seulement les nombres du nom de version : « v4.1-beta » = 4.1, « 4.0.1.2 » = 4.0.1.2.
        public static bool PlusRecente(string a, string b)
        {
            var na = Nombres(a); var nb = Nombres(b);
            if (na.Count == 0) return false;
            for (int i = 0; i < Math.Max(na.Count, nb.Count); i++)
            {
                long x = i < na.Count ? na[i] : 0, y = i < nb.Count ? nb[i] : 0;
                if (x != y) return x > y;
            }
            return false;
        }
        public static bool MemeVersion(string a, string b) { return !PlusRecente(a, b) && !PlusRecente(b, a); }
        static List<long> Nombres(string v)
        {
            var l = new List<long>();
            var m = Regex.Match(v ?? "", @"\d+(\.\d+)*");
            if (!m.Success) return l;
            foreach (string p in m.Value.Split('.')) { long n; if (long.TryParse(p, out n)) l.Add(n); }
            return l;
        }

        public static void Verifier(bool silencieux)
        {
            string depot = Depot();
            if (depot == null)
            {
                if (!silencieux) Journal.Ecrire("Mises à jour : aucun dépôt GitHub réglé (fichier github-repo.txt).", "Attention");
                return;
            }
            string v = null, page = null, fichier = null, empreinte = null, erreur = null;
            long taille = 0;
            U.Fond(delegate
            {
                try
                {
                    var i = MajExe.Lire(depot);   // NouvelleVersion.cs
                    v = i.Version; page = i.Page; fichier = i.Url; empreinte = i.Sha256; taille = i.Taille;
                }
                catch (Exception e) { erreur = e.Message; }
            }, delegate
            {
                if (erreur != null || string.IsNullOrEmpty(v))
                {
                    if (!silencieux)
                    {
                        Journal.Ecrire("Mises à jour : " + (erreur ?? "réponse vide"), "Erreur");
                        Injoignable = true;
                        Notifications.ApresRecherche();
                        if (Change != null) Change();
                    }
                    return;
                }
                Injoignable = false;
                // Les versions 3.x publiées sur GitHub sont l'ancien Tweakium (tout en PowerShell) : jamais proposées.
                if (Regex.IsMatch(v, @"^3(\.|$)")) v = Programme.Version;
                Verifiee = true;
                Derniere = v;
                if (PlusRecente(v, Programme.Version))
                {
                    Version = v; Page = page; Fichier = fichier; Empreinte = empreinte; Taille = taille;
                    Etat = "Version " + v + " disponible (tu as la " + Programme.Version + ").";
                    // Vérification discrète : bandeau en haut des pages et pastille « Nouveau » sur À propos, sans ouvrir le journal
                    // (rien du tout pour une version que tu as choisi d'ignorer, sauf si tu as cliqué « Vérifier »).
                    Journal.Ecrire("Nouvelle version de Tweakium disponible : " + v + " (tu as la " + Programme.Version + "). À propos > Mettre à jour.", silencieux ? "Info" : "Attention");
                    if (!silencieux || !BandeauMaj.Ignoree(v))
                    {
                        if (FenetrePrincipale.Instance != null) FenetrePrincipale.Instance.Pastille("À propos", "Nouveau");
                        BandeauMaj.Montrer(!silencieux);
                    }
                    // Fenêtre réduite, derrière une autre ou en fond : une notification de Windows, une fois par version.
                    Notifications.NouvelleVersion(v);
                }
                else
                {
                    Etat = "À jour (" + Programme.Version + ").";
                    if (!silencieux) Journal.Ecrire("Tweakium est à jour (" + Programme.Version + ").", "OK");
                }
                Notifications.ApresRecherche();   // recherche lancée depuis l'icône près de l'horloge : la réponse en notification
                if (Change != null) Change();
            });
        }

        // Télécharge la nouvelle version dans l'appli, la vérifie et la met à la place de l'ancienne (bandeau, NouvelleVersion.cs).
        public static void Installer() { BandeauMaj.Installer(); }
    }
}
