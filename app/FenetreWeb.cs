// Tweakium : la page d'un hébergeur de fichiers dans une fenêtre de Tweakium, au lieu du navigateur.
// Sert pour les hébergeurs qui demandent une vérification humaine (buzzheavier.com : défi Cloudflare ; zerofs.link :
// CAPTCHA). La personne clique elle-même sur le bouton de téléchargement, dans la fenêtre : Tweakium ne remplit, ne
// résout et ne contourne jamais ces vérifications, il montre la page telle quelle. Dès que le fichier commence à
// arriver, la fenêtre se cache ; il va directement dans le dossier choisi, avec la barre de progression de Tweakium.
// Moteur : WebView2, le moteur d'Edge présent dans Windows 10 et 11. Ses trois bibliothèques (Microsoft, licence BSD,
// build\webview2) sont dans l'exe et copiées à la première ouverture dans Program Files\Tweakium\WebView2, un dossier
// où seuls les administrateurs écrivent (Tweakium tourne en administrateur : il ne charge jamais une bibliothèque
// qu'un autre compte aurait pu poser). Sans le moteur, la page s'ouvre dans le navigateur (Telechargements.ViaNavigateur).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Tweakium
{
    // ----- Bibliothèques de WebView2 : dans l'exe, copiées sur le disque à la première utilisation -----
    public static class WebView2Libs
    {
        public const string Version = "1.0.4370.26";
        static readonly string[] Fichiers = { "Microsoft.Web.WebView2.Core.dll", "Microsoft.Web.WebView2.Wpf.dll", "WebView2Loader.dll" };
        static readonly object verrou = new object();
        static bool pretes;

        public static string Dossier { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Tweakium", "WebView2", Version); } }
        // Profil de la fenêtre (cookies du site, cache) : dans le dossier du compte, à part de tout navigateur.
        public static string Profil { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Tweakium", "WebView2"); } }

        // Au démarrage : les bibliothèques .NET de WebView2 seront lues dans ce dossier quand une fenêtre en aura besoin.
        public static void Brancher() { AppDomain.CurrentDomain.AssemblyResolve += Resoudre; }

        static Assembly Resoudre(object s, ResolveEventArgs e)
        {
            string nom = new AssemblyName(e.Name).Name;
            if (nom != "Microsoft.Web.WebView2.Core" && nom != "Microsoft.Web.WebView2.Wpf") return null;
            try { Extraire(); return Assembly.LoadFrom(Path.Combine(Dossier, nom + ".dll")); }
            catch (Exception x) { Programme.Trace("WebView2 : " + x.Message); return null; }
        }

        // Copie (ou recopie) les bibliothèques ; une copie différente de celle de l'exe est toujours remplacée.
        public static void Extraire()
        {
            lock (verrou)
            {
                if (pretes) return;
                Directory.CreateDirectory(Dossier);
                var a = Assembly.GetExecutingAssembly();
                foreach (string f in Fichiers)
                {
                    byte[] octets;
                    using (Stream s = a.GetManifestResourceStream("WebView2." + f))
                    {
                        if (s == null) throw new FileNotFoundException("bibliothèque absente de l'exe : " + f);
                        using (var m = new MemoryStream()) { s.CopyTo(m); octets = m.ToArray(); }
                    }
                    string chemin = Path.Combine(Dossier, f);
                    if (File.Exists(chemin) && File.ReadAllBytes(chemin).SequenceEqual(octets)) continue;
                    string tmp = chemin + ".tmp";
                    File.WriteAllBytes(tmp, octets);
                    if (File.Exists(chemin)) File.Delete(chemin);
                    File.Move(tmp, chemin);
                }
                pretes = true;
            }
        }
    }

    // ----- Entrée depuis Telechargements (aucun type de WebView2 dans sa signature) -----
    public static class NavigateurIntegre
    {
        static FenetreWeb ouverte;
        static bool chargeur;
        public static bool Essai;   // auto-test : accepte un fichier qui n'est pas un ISO

        // Ouvre la fenêtre sur la page (fil de la fenêtre). false : pas de moteur WebView2 sur ce PC.
        // fin(fichier reçu, erreur, repli) : erreur "" = fenêtre fermée par la personne ; repli = passer au navigateur.
        public static bool Telecharger(string page, string nomAttendu, string hote, string dossier, Operation op, Action<string, string, bool> fin)
        {
            WebView2Libs.Extraire();
            string version = Moteur();
            if (version == null) { Programme.Trace("WebView2 : moteur absent de ce PC"); return false; }
            Programme.Trace("WebView2 : moteur " + version + ", bibliothèques " + WebView2Libs.Version);
            if (ouverte != null) { try { ouverte.Annuler(); } catch { } }
            ouverte = new FenetreWeb(page, nomAttendu, hote, dossier, op, fin);
            ouverte.Closed += delegate (object s, EventArgs e) { if (ReferenceEquals(ouverte, s)) ouverte = null; };
            ouverte.Show();
            return true;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static string Moteur()
        {
            if (!chargeur)
            {
                chargeur = true;
                try { CoreWebView2Environment.SetLoaderDllFolderPath(WebView2Libs.Dossier); } catch (Exception x) { Programme.Trace("WebView2, chargeur : " + x.Message); }
            }
            try { return CoreWebView2Environment.GetAvailableBrowserVersionString(null); }
            catch (WebView2RuntimeNotFoundException) { return null; }
        }

        // « Arrêter » sur la barre de progression.
        public static void Annuler() { if (ouverte != null) ouverte.Annuler(); }
        public static Window Fenetre { get { return ouverte; } }   // captures et auto-test
        // Adresses bloquées dans la dernière fenêtre (pubs) : auto-test et journal.
        public static readonly List<string> Bloques = new List<string>();
    }

    // ----- La fenêtre : un bandeau de Tweakium au-dessus de la page -----
    public class FenetreWeb : Window
    {
        readonly string page, nomAttendu, hote, dossier;
        readonly Operation op;
        readonly Action<string, string, bool> rappel;
        readonly WebView2 vue;
        readonly TextBlock etat;
        CoreWebView2DownloadOperation dl;
        CoreWebView2Environment environnement;
        // Bloqueur de pubs : seuls le site de l'hébergeur, celui de la page affichée et la vérification de Cloudflare
        // chargent des scripts, des cadres et le reste. Les régies de pub (scripts d'autres sites) ne se chargent donc
        // jamais, et ne peuvent ni ouvrir de fenêtre ni changer de page. Les pages elles-mêmes (le serveur du fichier)
        // ne sont pas bloquées : le téléchargement passe souvent par un autre site.
        string site, siteActuel;
        int bloques;
        bool finie, annulee;
        int reprises;

        public FenetreWeb(string page, string nomAttendu, string hote, string dossier, Operation op, Action<string, string, bool> rappel)
        {
            this.page = page; this.nomAttendu = nomAttendu; this.hote = hote; this.dossier = dossier; this.op = op; this.rappel = rappel;
            Title = "Tweakium : " + hote;
            // Grande, mais jamais plus que l'écran (petits écrans, mise à l'échelle de Windows).
            double l = 1120, h = 820;
            try { var zone = SystemParameters.WorkArea; l = Math.Min(l, zone.Width - 40); h = Math.Min(h, zone.Height - 40); } catch { }
            Width = l; Height = h; MinWidth = Math.Min(720, l); MinHeight = Math.Min(520, h);
            Background = Coul.P(Coul.Fond);
            Foreground = Coul.P(Coul.Texte);
            FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
            FontSize = 13;
            UseLayoutRounding = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            if (U.Fenetre != null)
            {
                try { Resources.MergedDictionaries.Add(U.Fenetre.Resources); } catch { }
                try { Icon = U.Fenetre.Icon; } catch { }
                if (U.Fenetre.IsVisible) { Owner = U.Fenetre; WindowStartupLocation = WindowStartupLocation.CenterOwner; }
            }
            // Pas de MaxHeight : la taille de départ tient déjà dans l'écran, et une hauteur maximale empêcherait la fenêtre
            // agrandie de remplir l'écran (elle déborde de l'épaisseur du cadre, comme toute fenêtre agrandie).

            var g = new Grid();
            U.Lignes(g, "40", "Auto", "*");

            // Barre de titre maison (BarreTitre.cs), de la couleur du bandeau : le titre, puis réduire / agrandir / fermer.
            var barre = U.Grille("*", "Auto");
            barre.Background = Coul.P(Coul.Carte);
            var titreBarre = U.Texte(Title, Coul.Discret, Police.Petit);
            titreBarre.TextWrapping = TextWrapping.NoWrap;
            titreBarre.TextTrimming = TextTrimming.CharacterEllipsis;
            titreBarre.VerticalAlignment = VerticalAlignment.Center;
            titreBarre.Margin = new Thickness(20, 0, 12, 0);
            titreBarre.IsHitTestVisible = false;
            U.Cellule(barre, titreBarre, 0);
            var boutonsBarre = U.Pile(Orientation.Horizontal);
            U.Cellule(barre, boutonsBarre, 1);
            U.Rang(g, barre, 0);
            BarreTitre.Brancher(this, boutonsBarre, 40, 4, barre);
            SourceInitialized += delegate { U.BarreSombre(this); };   // bord de Windows 11 sombre ou clair, selon le thème

            // Bandeau : ce qu'il faut faire, où va le fichier, et deux boutons.
            var bandeau = new Border();
            bandeau.Background = Coul.P(Coul.Carte);
            bandeau.BorderBrush = Coul.P(Coul.Bord);
            bandeau.BorderThickness = new Thickness(0, 0, 0, 1);
            bandeau.Padding = new Thickness(20, 14, 16, 14);
            var bg = U.Grille("Auto", "*", "Auto");
            var pastille = new Border();
            pastille.Width = 36; pastille.Height = 36;
            pastille.CornerRadius = new CornerRadius(8);
            // Couleur de l'opération (celle de l'étape « Télécharger Windows »).
            string couleur = op != null && !string.IsNullOrEmpty(op.Couleur) ? op.Couleur : Coul.Sous;
            pastille.Background = Coul.PA(couleur, 40);
            pastille.VerticalAlignment = VerticalAlignment.Top;
            pastille.Margin = new Thickness(0, 2, 14, 0);
            var ico = U.Glyphe("E896", 17, couleur);
            ico.HorizontalAlignment = HorizontalAlignment.Center;
            ico.VerticalAlignment = VerticalAlignment.Center;
            pastille.Child = ico;
            U.Cellule(bg, pastille, 0);
            var textes = new StackPanel();
            var titre = U.Texte("Clique sur le bouton de téléchargement de la page", Coul.Texte, 15);
            titre.FontWeight = FontWeights.SemiBold;
            textes.Children.Add(titre);
            var aide = U.Texte(L.F("{0} demande une vérification humaine : c'est toi qui cliques, Tweakium ne la fait pas à ta place. Dès que le téléchargement commence, cette fenêtre se ferme et l'ISO arrive dans {1}, avec la barre de progression de Tweakium.", hote, dossier), Coul.Sous, 12.5, new Thickness(0, 3, 0, 0));
            aide.TextWrapping = TextWrapping.Wrap;
            textes.Children.Add(aide);
            etat = U.Texte("Ouverture de la page…", Coul.Discret, 12, new Thickness(0, 6, 0, 0));
            etat.TextWrapping = TextWrapping.Wrap;
            textes.Children.Add(etat);
            U.Cellule(bg, textes, 1);
            var boutons = new StackPanel();
            boutons.Orientation = Orientation.Horizontal;
            boutons.VerticalAlignment = VerticalAlignment.Top;
            boutons.Margin = new Thickness(14, 0, 0, 0);
            boutons.Children.Add(U.Bouton("Revenir à la page", delegate { try { if (vue.CoreWebView2 != null) vue.CoreWebView2.Navigate(this.page); } catch { } }, null, "E72B"));
            var annuler = U.Bouton("Annuler", delegate { Close(); }, null, "E711");
            annuler.Margin = new Thickness(0);
            boutons.Children.Add(annuler);
            U.Cellule(bg, boutons, 2);
            bandeau.Child = bg;
            U.Rang(g, bandeau, 1);

            vue = new WebView2();
            try
            {
                var c = ((SolidColorBrush)Coul.P(Coul.Fond)).Color;
                vue.DefaultBackgroundColor = System.Drawing.Color.FromArgb(255, c.R, c.G, c.B);
            }
            catch { }
            U.Rang(g, vue, 2);
            Content = g;

            Loaded += delegate { Demarrer(); };
            Closed += delegate
            {
                // Fermée avant le début du téléchargement : rien n'a été reçu.
                if (dl == null) Fin(null, annulee ? L.T("Téléchargement arrêté.") : "", false);
                try { vue.Dispose(); } catch { }
            };
        }

        async void Demarrer()
        {
            try
            {
                Directory.CreateDirectory(WebView2Libs.Profil);
                var options = new CoreWebView2EnvironmentOptions(null, LangueNavigateur());
                var env = await CoreWebView2Environment.CreateAsync(null, WebView2Libs.Profil, options);
                await vue.EnsureCoreWebView2Async(env);
                environnement = env;
                var c = vue.CoreWebView2;
                try { site = Site(new Uri(page).Host); } catch { site = ""; }
                siteActuel = site;
                lock (NavigateurIntegre.Bloques) NavigateurIntegre.Bloques.Clear();
                c.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
                c.WebResourceRequested += Filtrer;
                c.FrameNavigationStarting += delegate (object s, CoreWebView2NavigationStartingEventArgs e)
                {
                    // Cadre d'un autre site (bannière, régie de pub) : bloqué. La case de Cloudflare reste.
                    Uri u;
                    if (Uri.TryCreate(e.Uri, UriKind.Absolute, out u) && (u.Scheme == "http" || u.Scheme == "https") && !Autorise(u.Host)) { e.Cancel = true; Bloquer(u.Host); }
                };
                c.NavigationStarting += delegate (object s, CoreWebView2NavigationStartingEventArgs e)
                {
                    Uri u;
                    if (Uri.TryCreate(e.Uri, UriKind.Absolute, out u)) siteActuel = Site(u.Host);
                };
                c.Settings.AreDevToolsEnabled = false;
                c.Settings.IsStatusBarEnabled = false;
                c.Settings.AreHostObjectsAllowed = false;
                c.Settings.IsWebMessageEnabled = false;
                c.DownloadStarting += Debut;
                c.NewWindowRequested += NouvelleFenetre;
                c.NavigationCompleted += delegate (object s, CoreWebView2NavigationCompletedEventArgs e)
                {
                    if (dl != null) return;
                    string ici = "";
                    try { ici = new Uri(c.Source).Host; } catch { }
                    // Une page de vérification humaine arrive souvent avec un code HTTP 403 : IsSuccess est faux, mais la page
                    // est bien là. Seule une page sans réponse du serveur (code 0 : réseau, nom introuvable…) est un échec.
                    int code = 0;
                    try { code = e.HttpStatusCode; } catch { }
                    etat.Text = e.IsSuccess || code > 0 ? L.F("Page ouverte : {0}. Le fichier attendu : {1}.", ici, nomAttendu) : L.F("La page n'a pas pu s'ouvrir ({0}). Clique sur « Revenir à la page ».", e.WebErrorStatus);
                    if (bloques > 0) etat.Text += " " + L.F("Pubs bloquées : {0}.", bloques);
                };
                c.Navigate(page);
            }
            catch (Exception x)
            {
                // Le moteur n'a pas démarré : la page ira dans le navigateur, comme avant.
                Fin(null, "WebView2 : " + x.Message, true);
                Close();
            }
        }

        // Langue de la page : celle de Tweakium.
        static string LangueNavigateur()
        {
            switch (L.Code)
            {
                case "en": return "en-US";
                case "es": return "es-ES";
                case "pt": return "pt-BR";
                case "de": return "de-DE";
                default: return "fr-FR";
            }
        }

        // Pas de deuxième fenêtre ni de fenêtre surgissante : un lien cliqué s'ouvre ici même (« Revenir à la page » ramène
        // au fichier), une fenêtre ouverte toute seule (publicité) est ignorée.
        void NouvelleFenetre(object s, CoreWebView2NewWindowRequestedEventArgs e)
        {
            // Jamais de nouvelle fenêtre. Un clic qui ouvre l'hébergeur ou un fichier .iso remplace cette page ; une fenêtre
            // demandée sans clic, ou vers un autre site (pub, page « Télécharger Opera », boutons de partage), est bloquée.
            e.Handled = true;
            Uri u;
            if (!e.IsUserInitiated || !Uri.TryCreate(e.Uri, UriKind.Absolute, out u)
                || !(Autorise(u.Host) || u.AbsolutePath.EndsWith(".iso", StringComparison.OrdinalIgnoreCase))) { Bloquer(e.Uri); return; }
            try { vue.CoreWebView2.Navigate(e.Uri); } catch { }
        }

        // Partie « nom.extension » d'un nom d'hôte (dl.zerofs.link et zerofs.link : même site).
        static string Site(string hote)
        {
            if (string.IsNullOrEmpty(hote)) return "";
            string[] p = hote.ToLowerInvariant().TrimEnd('.').Split('.');
            return p.Length <= 2 ? string.Join(".", p) : p[p.Length - 2] + "." + p[p.Length - 1];
        }

        bool Autorise(string hote)
        {
            string s = Site(hote);
            return s.Length > 0 && (s == site || s == siteActuel || string.Equals(hote, "challenges.cloudflare.com", StringComparison.OrdinalIgnoreCase));
        }

        void Filtrer(object s, CoreWebView2WebResourceRequestedEventArgs e)
        {
            try
            {
                // Les pages (et les cadres, filtrés à part) passent : le téléchargement va souvent sur le serveur d'un autre site.
                if (e.ResourceContext == CoreWebView2WebResourceContext.Document) return;
                Uri u;
                if (!Uri.TryCreate(e.Request.Uri, UriKind.Absolute, out u) || (u.Scheme != "http" && u.Scheme != "https")) return;
                if (Autorise(u.Host)) return;
                e.Response = environnement.CreateWebResourceResponse(null, 403, "Blocked", "");
                Bloquer(u.Host);
            }
            catch { }
        }

        void Bloquer(string quoi)
        {
            bloques++;
            lock (NavigateurIntegre.Bloques) if (!NavigateurIntegre.Bloques.Contains(quoi ?? "")) NavigateurIntegre.Bloques.Add(quoi ?? "");
        }

        void Debut(object s, CoreWebView2DownloadStartingEventArgs e)
        {
            string propose = Path.GetFileName(e.ResultFilePath ?? "");
            if (dl != null) { e.Cancel = true; return; }
            if (!NavigateurIntegre.Essai && !propose.EndsWith(".iso", StringComparison.OrdinalIgnoreCase))
            {
                // Une publicité qui lance un programme, par exemple : refusé, la page reste ouverte.
                e.Cancel = true;
                etat.Text = L.F("Téléchargement refusé : « {0} » n'est pas un ISO. Clique sur le bouton de téléchargement du fichier.", propose);
                Journal.Ecrire("   Fenêtre de Tweakium : téléchargement refusé, « " + propose + " » n'est pas un ISO.", "Attention");
                return;
            }
            string nom = NomFichier(propose);
            Directory.CreateDirectory(dossier);
            string chemin = Path.Combine(dossier, nom);
            for (int i = 2; File.Exists(chemin); i++) chemin = Path.Combine(dossier, Path.GetFileNameWithoutExtension(nom) + " (" + i + ")" + Path.GetExtension(nom));
            e.ResultFilePath = chemin;
            e.Handled = true;   // pas la petite fenêtre des téléchargements d'Edge : la barre de Tweakium suffit
            dl = e.DownloadOperation;
            dl.BytesReceivedChanged += Avance;
            dl.StateChanged += EtatChange;
            Journal.Ecrire("   Téléchargement commencé dans la fenêtre de Tweakium, vers " + chemin + ".", "OK");
            Progression.Etape(op, "Reçu par la fenêtre de Tweakium");
            Progression.Octets(op, 0, Total());
            Hide();   // le téléchargement continue : la fenêtre reste ouverte, cachée, jusqu'à la fin
        }

        // Le nom de massgrave.dev si c'est le fichier attendu (même renommé « (1) » par le site), sinon celui du site.
        string NomFichier(string propose)
        {
            string net = string.Concat((propose ?? "").Select(ch => Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch)).Trim();
            if (net.Length == 0) return nomAttendu;
            string sansNumero = System.Text.RegularExpressions.Regex.Replace(net, @" \(\d+\)(\.[a-z0-9]+)$", "$1", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            return string.Equals(sansNumero, nomAttendu, StringComparison.OrdinalIgnoreCase) ? nomAttendu : net;
        }

        long Total()
        {
            try { object t = dl.TotalBytesToReceive; return t == null ? -1 : Convert.ToInt64(t); } catch { return -1; }
        }

        void Avance(object s, object e)
        {
            long recu = 0;
            try { recu = Convert.ToInt64((object)dl.BytesReceived); } catch { }
            long total = Total();
            Telechargements.AvancerFenetre(recu, total > 0 ? total : -1);
        }

        async void EtatChange(object s, object e)
        {
            if (dl == null) return;
            if (dl.State == CoreWebView2DownloadState.Completed)
            {
                Fin(dl.ResultFilePath, null, false);
                Close();
                return;
            }
            if (dl.State != CoreWebView2DownloadState.Interrupted) return;
            if (annulee) { Fin(null, L.T("Téléchargement arrêté."), false); Close(); return; }
            // Coupure du réseau : jusqu'à 5 reprises, là où le téléchargement s'était arrêté.
            if (dl.CanResume && reprises < 5)
            {
                reprises++;
                Journal.Ecrire("   Connexion coupée (" + dl.InterruptReason + ") : reprise dans 5 s (" + reprises + "/5)…", "Attention");
                await Task.Delay(5000);
                try { if (!annulee && dl.State == CoreWebView2DownloadState.Interrupted) dl.Resume(); return; } catch { }
            }
            Fin(null, L.F("téléchargement interrompu ({0}). Relance-le depuis l'étape 1.", dl.InterruptReason), false);
            Close();
        }

        public void Annuler()
        {
            annulee = true;
            if (dl != null && dl.State == CoreWebView2DownloadState.InProgress) { try { dl.Cancel(); return; } catch { } }
            if (dl != null) Fin(null, L.T("Téléchargement arrêté."), false);
            Close();
        }

        void Fin(string fichier, string erreur, bool repli)
        {
            if (finie) return;
            finie = true;
            try { rappel(fichier, erreur, repli); } catch (Exception x) { Programme.Trace("Fenêtre intégrée, fin : " + x); }
        }
    }
}
