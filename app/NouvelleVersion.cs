// Tweakium : « Une nouvelle version est disponible ».
// Au démarrage, Tweakium demande à GitHub quelle est la dernière version publiée (MiseAJour, PagesSysteme.cs) : une seule
// adresse, aucune donnée sur toi ni sur ton PC, et rien ne s'affiche si tu n'as pas Internet. Si elle est plus récente,
// un bandeau apparaît en haut de toutes les pages :
// - « Mettre à jour » fait une mise à jour comme celle de n'importe quelle appli : Tweakium télécharge sa nouvelle version
//   et vérifie sa taille, son empreinte SHA-256 (celle que GitHub donne pour le fichier) et que c'est bien Tweakium, se met
//   à jour lui-même au même endroit, sous le même nom, puis se rouvre tout seul et supprime l'ancienne version. Rien ne va
//   dans Téléchargements ; tes réglages et ce que tu as fait (C:\ProgramData\Tweakium) ne bougent pas.
// - la croix cache le bandeau jusqu'au prochain lancement, « Ignorer cette version » jusqu'à la version suivante.
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Tweakium
{
    // ----- Bandeau en haut des pages -----
    public static class BandeauMaj
    {
        const string Couleur = Teinte.Azur;     // bleu de « Installer » : un téléchargement
        public static bool Relancer;           // nouvelle version en place : Tweakium se rouvre en se fermant (Programme.cs)
        static Border cadre;
        static BarreProgression piste;   // la même barre que partout (Progression.cs)
        static Operation op;
        static TranslateTransform glissement;
        static Grid grille;
        static TextBlock titre, texte;
        static WrapPanel boutons;
        static Button fermer;
        static bool exemple, enCours, installee, plusTard, etroit;
        static string versionInstallee;
        static DispatcherTimer compteARebours;   // nouvelle version en place : Tweakium se rouvre tout seul quelques secondes après
        static int secondes;
        const int Delai = 5;

        static string FichierIgnoree { get { return Path.Combine(Programme.Dossier, "version-ignoree.txt"); } }

        // Rangée du haut de la zone des pages (vide jusque-là), au-dessus de la page affichée.
        public static void Init(Grid zone)
        {
            if (zone == null) return;
            cadre = new Border();
            Grid.SetRow(cadre, 0);
            cadre.Margin = new Thickness(44, 18, 28, -12);
            cadre.Padding = new Thickness(14, 10, 10, 10);
            cadre.CornerRadius = new CornerRadius(12);
            cadre.BorderThickness = new Thickness(1);
            cadre.Background = Coul.PA(Couleur, 0x14);
            cadre.BorderBrush = Coul.PA(Couleur, 0x59);
            cadre.Visibility = Visibility.Collapsed;
            glissement = new TranslateTransform();
            cadre.RenderTransform = glissement;

            grille = U.Grille("Auto", "*", "Auto", "Auto");
            U.Lignes(grille, "Auto", "Auto");
            var icone = U.PastilleRubrique("E896", Couleur, 34, 9, 16);
            icone.Margin = new Thickness(0, 0, 14, 0);
            U.Cellule(grille, icone, 0);

            var sp = new StackPanel();
            sp.VerticalAlignment = VerticalAlignment.Center;
            titre = U.Gras("", Coul.Texte, Police.Nom);
            texte = U.Texte("", Coul.Sous, Police.Corps, new Thickness(0, 2, 0, 0));
            piste = new BarreProgression(8, 3);
            piste.Margin = new Thickness(0, 10, 12, 2);
            piste.Visibility = Visibility.Collapsed;
            sp.Children.Add(titre); sp.Children.Add(texte); sp.Children.Add(piste);
            U.Cellule(grille, sp, 1);

            boutons = new WrapPanel();
            boutons.VerticalAlignment = VerticalAlignment.Center;
            U.Cellule(grille, boutons, 2);

            fermer = U.BoutonIcone("E711", "Plus tard", delegate { plusTard = true; Cacher(); });
            fermer.Width = 34; fermer.Height = 34; fermer.Padding = new Thickness(0);
            fermer.Margin = new Thickness(6, 0, 0, 0);
            fermer.VerticalAlignment = VerticalAlignment.Center;
            U.Cellule(grille, fermer, 3);

            cadre.Child = grille;
            zone.Children.Add(cadre);
            cadre.SizeChanged += delegate { Disposer(false); };
            Disposer(true);

            // Tweakium vient de se mettre à jour : la fenêtre des nouveautés (Nouveautes.cs), sinon un petit mot, et l'ancienne
            // version est supprimée dès qu'elle est fermée.
            string avant = MajExe.JusteMisAJour();
            Nouveautes.Preparer(avant);
            if (avant != null && Captures.Dossier == null && AutoTest.Fichier == null)
            {
                var t = new DispatcherTimer();
                t.Interval = TimeSpan.FromSeconds(2.5);
                t.Tick += delegate
                {
                    t.Stop();
                    if (!Nouveautes.Prevue) Toast.Montrer("Tweakium est à jour : version " + Programme.Version + ".", null, Couleur, true);
                    Journal.Ecrire("Tweakium s'est mis à jour : " + avant + " → " + Programme.Version + ".", "OK");
                };
                t.Start();
            }
            U.Fond(MajExe.Nettoyer, null);
            // Tweakium resté ouvert : nouvelle vérification discrète toutes les 6 heures.
            var v = new DispatcherTimer();
            v.Interval = TimeSpan.FromHours(6);
            v.Tick += delegate
            {
                if (!enCours && !installee && Captures.Dossier == null && AutoTest.Fichier == null && MiseAJour.Depot() != null) MiseAJour.Verifier(true);
            };
            v.Start();
        }

        // Fenêtre étroite : les boutons passent sous la phrase.
        static void Disposer(bool forcer)
        {
            if (cadre == null) return;
            bool e = cadre.ActualWidth > 0 && cadre.ActualWidth < 900;
            if (e == etroit && !forcer) return;
            etroit = e;
            Grid.SetColumn(boutons, e ? 1 : 2);
            Grid.SetRow(boutons, e ? 1 : 0);
            boutons.HorizontalAlignment = e ? HorizontalAlignment.Left : HorizontalAlignment.Right;
            boutons.Margin = e ? new Thickness(0, 10, 0, 0) : new Thickness(12, 0, 0, 0);
        }

        // Après la vérification (MiseAJour.Verifier) : une version plus récente existe. forcer = tu as cliqué « Vérifier ».
        public static void Montrer(bool forcer)
        {
            if (cadre == null || MiseAJour.Version == null || enCours || installee) return;
            if (Captures.Dossier != null || AutoTest.Fichier != null) return;   // captures et auto-test : pas de vrai bandeau
            if (!forcer && (plusTard || Ignoree(MiseAJour.Version))) return;
            Disponible(MiseAJour.Version, MiseAJour.Page);
        }

        public static bool Ignoree(string version)
        {
            try { return File.Exists(FichierIgnoree) && string.Equals(File.ReadAllText(FichierIgnoree).Trim(), version, StringComparison.OrdinalIgnoreCase); }
            catch { return false; }
        }

        static void Disponible(string v, string page)
        {
            Poser("Une nouvelle version de Tweakium est disponible",
                  "Tweakium " + v + " est sorti (tu as la " + Programme.Version + "). Tes réglages et tout ce que tu as fait sont gardés.");
            Barre(-1);
            boutons.Children.Clear();
            if (!string.IsNullOrEmpty(page)) boutons.Children.Add(Lien("Nouveautés", delegate { U.Lien(page); }, "E8A7"));
            boutons.Children.Add(Lien("Ignorer cette version", Ignorer, null));
            boutons.Children.Add(Plein("Mettre à jour", Installer, "E896"));
            fermer.Visibility = Visibility.Visible;
            Afficher();
        }

        static void Telechargement(string v)
        {
            Poser("Téléchargement de Tweakium " + v + "…", "Depuis la page officielle de Tweakium sur GitHub. Le fichier est vérifié avant d'être installé.");
            Barre(0);
            boutons.Children.Clear();
            fermer.Visibility = Visibility.Collapsed;
            Afficher();
        }

        static void Avance(long recu, long total)
        {
            if (!enCours && !exemple) return;
            double p = total > 0 ? Math.Min(1.0, (double)recu / total) : 0;
            Barre(p);
            texte.Text = total > 0
                ? L.F("{0} Mo sur {1} Mo ({2} %)", Mo(recu), Mo(total), ((int)Math.Round(p * 100)).ToString(CultureInfo.InvariantCulture))
                : L.F("{0} Mo reçus", Mo(recu));
            // Vitesse et temps restant, comme les autres barres de Tweakium.
            if (op != null && !op.Finie && op.Vitesse > 0)
            {
                string d = Progression.Detail(op);
                if (!string.IsNullOrEmpty(d)) texte.Text = d + (total > 0 ? "  ·  " + L.F("{0} %", (int)Math.Round(p * 100)) : "");
            }
        }

        // Nouvelle version en place : Tweakium se rouvre tout seul après quelques secondes (« Plus tard » pour attendre).
        static void Prete(string v)
        {
            Poser("Tweakium " + v + " est installé", "");
            Barre(-1);
            boutons.Children.Clear();
            boutons.Children.Add(Lien("Plus tard", PlusTard, null));
            boutons.Children.Add(Plein("Redémarrer maintenant", Redemarrer, "E72C"));
            fermer.Visibility = Visibility.Collapsed;
            Afficher();
            if (exemple) { texte.Text = L.F("Tweakium se rouvre tout seul dans {0} s, à la même place.", Delai); return; }
            secondes = Delai;
            Decompte();
            if (compteARebours == null)
            {
                compteARebours = new DispatcherTimer();
                compteARebours.Interval = TimeSpan.FromSeconds(1);
                compteARebours.Tick += delegate { secondes--; Decompte(); };
            }
            compteARebours.Start();
        }

        static void Decompte()
        {
            var f = FenetrePrincipale.Instance;
            if (f != null && f.Occupe)
            {
                secondes = Math.Max(secondes, 2);   // le travail en cours d'abord, puis encore 2 secondes
                texte.Text = L.T("Tweakium se rouvrira tout seul dès que le travail en cours sera fini.");
                return;
            }
            if (secondes <= 0) { compteARebours.Stop(); Redemarrer(); return; }
            texte.Text = L.F("Tweakium se rouvre tout seul dans {0} s, à la même place.", secondes);
        }

        static void PlusTard()
        {
            if (compteARebours != null) compteARebours.Stop();
            texte.Text = L.T("La nouvelle version s'ouvrira au prochain lancement de Tweakium.");
            boutons.Children.Clear();
            boutons.Children.Add(Plein("Redémarrer maintenant", Redemarrer, "E72C"));
            fermer.Visibility = Visibility.Visible;
        }

        static void Echec(string erreur, string page)
        {
            Poser("La mise à jour n'a pas pu se faire", erreur + "\n" + "Réessaie, ou télécharge-la toi-même sur la page GitHub de Tweakium.");
            Barre(-1);
            boutons.Children.Clear();
            if (!string.IsNullOrEmpty(page)) boutons.Children.Add(Lien("Page GitHub", delegate { U.Lien(page); }, "E8A7"));
            boutons.Children.Add(Plein("Réessayer", Installer, "E72C"));
            fermer.Visibility = Visibility.Visible;
            Afficher();
        }

        // « Mettre à jour » (bandeau ou page À propos).
        public static void Installer()
        {
            if (MiseAJour.Version == null) { MiseAJour.Verifier(false); return; }
            if (enCours || cadre == null) return;
            if (installee) { Redemarrer(); return; }
            if (Programme.Simulation)
            {
                Journal.Ecrire("(simulation) La mise à jour n'est pas installée : relance Tweakium sans simulation pour la faire.", "Attention");
                return;
            }
            var infos = new MajExe.Infos { Version = MiseAJour.Version, Page = MiseAJour.Page, Url = MiseAJour.Fichier, Sha256 = MiseAJour.Empreinte, Taille = MiseAJour.Taille };
            if (string.IsNullOrEmpty(infos.Url)) { U.Lien(infos.Page); return; }
            enCours = true;
            Telechargement(infos.Version);
            op = Progression.Commencer("maj", "Mise à jour de Tweakium", Couleur, "E896");
            Progression.Etape(op, "Tweakium " + infos.Version);
            MajExe.Resultat r = null;
            string erreur = null;
            U.Fond(delegate
            {
                try { r = MajExe.Telecharger(infos, delegate (long recu, long total) { Progression.Octets(op, recu, total); U.SurUI(delegate { Avance(recu, total); }); }); }
                catch (Exception e) { erreur = e.Message; Programme.Trace("Mise à jour de Tweakium : " + e); }
            }, delegate
            {
                enCours = false;
                Progression.Finir(op, erreur != null || r == null ? 2 : 1, erreur != null || r == null ? "Pas terminé" : "Installée");
                if (erreur != null || r == null)
                {
                    Journal.Ecrire("Mise à jour de Tweakium impossible : " + (erreur ?? "?"), "Info");
                    Echec(erreur ?? "?", infos.Page);
                    return;
                }
                installee = true;
                versionInstallee = infos.Version;
                if (FenetrePrincipale.Instance != null) FenetrePrincipale.Instance.Pastille("À propos", null);
                Journal.Ecrire("Tweakium " + infos.Version + " est installé : il sera utilisé au prochain lancement.", "OK");
                Prete(infos.Version);
                if (Change != null) Change();
            });
        }

        static void Ignorer()
        {
            string v = MiseAJour.Version;
            if (v == null) { Cacher(); return; }
            try { Directory.CreateDirectory(Programme.Dossier); File.WriteAllText(FichierIgnoree, v, new UTF8Encoding(false)); } catch { }
            if (FenetrePrincipale.Instance != null) FenetrePrincipale.Instance.Pastille("À propos", null);
            Cacher();
            if (Change != null) Change();   // le petit chiffre de l'icône ne la compte plus (PastilleBarre)
            Toast.Montrer("Version " + v + " ignorée. Tu seras prévenu à la suivante (À propos > Mettre à jour pour l'installer quand même).", null, Couleur, true);
        }

        static void Redemarrer()
        {
            var f = FenetrePrincipale.Instance;
            if (f != null && f.Occupe) { Toast.Montrer("Attends la fin du travail en cours, puis redémarre Tweakium.", null, null, false); return; }
            if (compteARebours != null) compteARebours.Stop();
            Relancer = true;
            if (f != null) f.Fenetre.Close();
        }

        // Pour la page À propos : la nouvelle version est déjà en place (il ne manque que le redémarrage).
        public static bool Installee { get { return installee; } }
        public static string VersionInstallee { get { return versionInstallee; } }
        public static event Action Change;

        // ----- Captures (README, essais) : le bandeau avec la version suivante, sans rien télécharger -----
        public static void Exemple(string etat)
        {
            if (cadre == null) return;
            exemple = true;
            string v = Suivante(Programme.Version);
            if (etat == "telechargement") { Telechargement(v); Avance(1300000, 3100000); }
            else if (etat == "prete") Prete(v);
            else Disponible(v, "https://github.com/" + (MiseAJour.Depot() ?? "ireptorr/Tweakium") + "/releases/latest");
        }
        public static void FinExemple()
        {
            if (!exemple) return;
            exemple = false;
            if (cadre != null) cadre.Visibility = Visibility.Collapsed;
        }
        public static string Suivante(string v)
        {
            var m = Regex.Match(v ?? "", @"^(.*?)(\d+)$");
            if (!m.Success) return "1.1";
            return m.Groups[1].Value + (long.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture) + 1).ToString(CultureInfo.InvariantCulture);
        }

        // ----- Petites briques -----
        static void Poser(string t, string s)
        {
            titre.Text = L.T(t);
            texte.Text = L.T(s);
        }

        static void Barre(double p)
        {
            piste.Visibility = p < 0 ? Visibility.Collapsed : Visibility.Visible;
            if (p >= 0) piste.Poser(p, Couleur, null);
        }

        static void Afficher()
        {
            if (cadre.Visibility == Visibility.Visible) return;
            cadre.Visibility = Visibility.Visible;
            if (exemple) return;   // captures : tout de suite, sans animation
            var d = new Duration(TimeSpan.FromMilliseconds(220));
            var e = new QuadraticEase { EasingMode = EasingMode.EaseOut };
            cadre.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, d) { EasingFunction = e });
            glissement.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-8, 0, d) { EasingFunction = e });
        }

        static void Cacher()
        {
            if (cadre != null) cadre.Visibility = Visibility.Collapsed;
        }

        static Button Lien(string t, Action clic, string glyphe)
        {
            var b = U.Bouton(t, clic, "BoutonLien", glyphe);
            b.Margin = new Thickness(0, 0, 8, 0);
            b.VerticalAlignment = VerticalAlignment.Center;
            return b;
        }

        // Bouton plein de la couleur du bandeau, texte foncé (comme les boutons principaux des pages en cartes).
        static Button Plein(string t, Action clic, string glyphe)
        {
            var b = U.Bouton(t, clic, "BoutonAccent", glyphe);
            b.Background = Coul.Fixe(Couleur);
            b.BorderBrush = Coul.Fixe(Couleur);
            b.Foreground = Coul.Fixe(Coul.Encre);
            b.Padding = new Thickness(18, 8, 20, 8);
            b.Margin = new Thickness(0);
            b.VerticalAlignment = VerticalAlignment.Center;
            var sp = b.Content as StackPanel;
            var tb = sp != null && sp.Children.Count > 1 ? sp.Children[1] as TextBlock : null;
            if (tb != null) { tb.FontSize = Police.Nom; tb.FontWeight = FontWeights.SemiBold; }
            return b;
        }

        static string Mo(long octets)
        {
            return (octets / 1048576.0).ToString("0.0", L.Culture);
        }
    }

    // ----- Téléchargement vérifié et remplacement du .exe (fil d'arrière-plan, sans fenêtre) -----
    public static class MajExe
    {
        public class Infos { public string Version, Page, Url, Sha256; public long Taille; }

        // Dernière version publiée (les versions « pré-publication » et les brouillons ne sont jamais proposés par GitHub ici).
        public static Infos Lire(string depot)
        {
            object r = J.Lire(Web.Texte("https://api.github.com/repos/" + depot + "/releases/latest", 15000, "Tweakium"));
            var i = new Infos();
            i.Version = J.S(r, "tag_name").TrimStart('v', 'V');
            i.Page = J.S(r, "html_url");
            foreach (object a in J.A(r, "assets"))
            {
                if (!J.S(a, "name").EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) continue;
                i.Url = J.S(a, "browser_download_url");
                string d = J.S(a, "digest");
                if (d.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase)) i.Sha256 = d.Substring(7).ToLowerInvariant();
                i.Taille = (long)J.N(a, "size");
                break;
            }
            return i;
        }

        static string FichierFait { get { return Path.Combine(Programme.Dossier, "mise-a-jour-faite.txt"); } }

        // Mise à jour comme une appli normale : Tweakium reçoit sa nouvelle version, la vérifie, puis se remplace lui-même au
        // même endroit, sous le même nom (raccourcis, épingles et menu Démarrer continuent de marcher). Windows permet de
        // renommer un .exe pendant qu'il tourne : l'ancien devient « Tweakium.exe.ancien » le temps que Tweakium se rouvre,
        // puis la nouvelle version le supprime dès son démarrage. Rien n'est caché ni déplacé ailleurs (c'est ce que font les
        // logiciels malveillants, et les antivirus le surveillent).
        public static Resultat Telecharger(Infos i, Action<long, long> avance)
        {
            // Le fichier doit venir des versions publiées du dépôt de Tweakium lui-même (pas d'un autre dépôt GitHub), et GitHub
            // doit donner son empreinte SHA-256 : sans elle, rien ne prouve que le fichier reçu est celui qui a été publié.
            string depot = MiseAJour.Depot();
            if (depot == null || string.IsNullOrEmpty(i.Url) || !i.Url.StartsWith("https://github.com/" + depot + "/releases/download/", StringComparison.OrdinalIgnoreCase))
                throw new Exception(L.T("Cette version n'a pas de Tweakium.exe sur GitHub."));
            if (string.IsNullOrEmpty(i.Sha256) || !Regex.IsMatch(i.Sha256, "^[0-9a-f]{64}$"))
                throw new Exception(L.T("GitHub n'a pas donné l'empreinte de ce fichier : mise à jour refusée par prudence."));
            string v = Regex.Replace(i.Version ?? "", @"[^\w.-]", "");
            string exe = Programme.Exe;
            string dossier = Path.GetDirectoryName(exe);
            string part = Path.Combine(dossier, Path.GetFileNameWithoutExtension(exe) + "-" + v + ".part");
            try { using (new FileStream(part, FileMode.Create, FileAccess.Write)) { } }
            catch (Exception e) { throw Refus(e, dossier); }
            try
            {
                Recevoir(i, part, avance);
                string ancien = exe + ".ancien";
                try { if (File.Exists(ancien)) File.Delete(ancien); }
                catch { ancien = exe + "." + DateTime.Now.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture) + ".ancien"; }
                try { Deplacer(exe, ancien); }
                catch (Exception e) { throw Refus(e, dossier); }
                try { Deplacer(part, exe); }
                catch (Exception e)
                {
                    try { if (!File.Exists(exe)) Deplacer(ancien, exe); } catch { }
                    throw Refus(e, dossier);
                }
                try { File.WriteAllText(FichierFait, Programme.Version + "\r\n" + v, new UTF8Encoding(false)); } catch { }
                Programme.Trace("Mise à jour : " + exe + " remplacé par la version " + v + " (ancienne version : " + ancien + ")");
                return new Resultat { Fichier = exe, Ancien = ancien };
            }
            catch
            {
                try { if (File.Exists(part)) File.Delete(part); } catch { }
                throw;
            }
        }

        public class Resultat { public string Fichier, Ancien; }

        // Message clair quand Windows refuse de toucher au dossier de Tweakium. Les réglages de Microsoft Defender ne sont
        // pas lus (« Accès contrôlé aux dossiers ») : le message cite seulement cette cause possible.
        static Exception Refus(Exception e, string dossier)
        {
            if (e is UnauthorizedAccessException)
                return new Exception(L.F("Windows refuse de modifier le dossier de Tweakium ({0}). Si « Accès contrôlé aux dossiers » est activé dans Sécurité Windows, autorise Tweakium ou range-le dans un autre dossier, puis réessaie.", dossier), e);
            return new Exception(e.Message, e);
        }

        // Au démarrage : la version d'avant si Tweakium vient de se mettre à jour (null sinon). Ne répond qu'une fois.
        public static string JusteMisAJour()
        {
            try
            {
                if (!File.Exists(FichierFait)) return null;
                string[] l = File.ReadAllLines(FichierFait);
                File.Delete(FichierFait);
                // « 1.1 » et « 1.1.0 » (tag de la version) sont la même version.
                return l.Length >= 2 && MiseAJour.MemeVersion(l[1].Trim(), Programme.Version) && !MiseAJour.MemeVersion(l[0].Trim(), Programme.Version) ? l[0].Trim() : null;
            }
            catch { return null; }
        }

        // Réception dans le fichier .part, empreinte calculée au fil de l'eau, puis les trois vérifications.
        static void Recevoir(Infos i, string part, Action<long, long> avance)
        {
            try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
            var req = (HttpWebRequest)WebRequest.Create(i.Url);
            req.UserAgent = "Tweakium";
            req.Timeout = 30000; req.ReadWriteTimeout = 60000;
            req.AllowAutoRedirect = true;
            long recu = 0, total = i.Taille;
            string empreinte;
            using (var rep = (HttpWebResponse)req.GetResponse())
            using (var s = rep.GetResponseStream())
            using (var f = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var sha = SHA256.Create())
            {
                if (total <= 0) total = rep.ContentLength;
                var tampon = new byte[81920];
                var chrono = Stopwatch.StartNew();
                int n;
                while ((n = s.Read(tampon, 0, tampon.Length)) > 0)
                {
                    f.Write(tampon, 0, n);
                    sha.TransformBlock(tampon, 0, n, null, 0);
                    recu += n;
                    if (total > 0 && recu > total + 1048576) throw new Exception(L.T("Le fichier reçu est plus gros que prévu."));
                    if (avance != null && chrono.ElapsedMilliseconds >= 120) { chrono.Restart(); avance(recu, total); }
                }
                sha.TransformFinalBlock(tampon, 0, 0);
                empreinte = Hex(sha.Hash);
            }
            if (avance != null) avance(recu, total > 0 ? total : recu);
            if (i.Taille > 0 && recu != i.Taille) throw new Exception(L.T("Le fichier reçu est incomplet."));
            if (!string.Equals(empreinte, i.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new Exception(L.T("Le fichier reçu ne correspond pas à celui publié sur GitHub (empreinte SHA-256 différente)."));
            var fv = FileVersionInfo.GetVersionInfo(part);
            if (!string.Equals(fv.ProductName, "Tweakium", StringComparison.Ordinal)) throw new Exception(L.T("Le fichier reçu n'est pas Tweakium."));
            // Ce Tweakium est signé (signature numérique valide) : la nouvelle version doit l'être aussi, par le même éditeur.
            // Même si quelqu'un publiait un faux fichier sur le dépôt, il ne pourrait pas le signer au nom de l'éditeur.
            string moi = Signature(Programme.Exe);
            if (moi.StartsWith("Valid|", StringComparison.OrdinalIgnoreCase) && !string.Equals(Signature(part), moi, StringComparison.OrdinalIgnoreCase))
                throw new Exception(L.T("Le fichier reçu n'est pas signé par le même éditeur que ce Tweakium."));
        }

        // Signature Authenticode vérifiée par Windows : « Valid|sujet du certificat », « NotSigned| »… (PowerShell dans Tweakium).
        static string Signature(string fichier)
        {
            try
            {
                string code = "$s = Get-AuthenticodeSignature -LiteralPath '" + fichier.Replace("'", "''") + "'; [string]$s.Status + '|' + [string]$s.SignerCertificate.Subject";
                return string.Join("", Silencieux.PowerShellInterne(code, 30000).ToArray()).Trim();
            }
            catch (Exception e) { Programme.Trace("Signature de " + fichier + " non lue : " + e.Message); return "Erreur|"; }
        }

        // L'antivirus lit parfois le fichier juste après son écriture : quelques essais avant d'abandonner.
        static void Deplacer(string de, string vers)
        {
            for (int essai = 1; ; essai++)
            {
                try { File.Move(de, vers); return; }
                catch (UnauthorizedAccessException) { throw; }
                catch (IOException) { if (essai >= 5 || !File.Exists(de)) throw; System.Threading.Thread.Sleep(400 * essai); }
            }
        }

        // Au démarrage (fil d'arrière-plan) : l'ancienne version et un téléchargement interrompu sont supprimés. L'ancienne
        // fenêtre met une seconde ou deux à se fermer : quelques essais, une fois par seconde.
        public static void Nettoyer()
        {
            try
            {
                string exe = Programme.Exe;
                if (string.IsNullOrEmpty(exe)) return;
                string dossier = Path.GetDirectoryName(exe);
                string nom = Path.GetFileName(exe), base0 = Path.GetFileNameWithoutExtension(exe);
                for (int essai = 0; essai < 20; essai++)
                {
                    bool reste = false;
                    foreach (string f in Directory.GetFiles(dossier, nom + "*.ancien"))
                    {
                        try { File.Delete(f); Programme.Trace("Mise à jour : ancienne version supprimée (" + Path.GetFileName(f) + ")"); }
                        catch { reste = true; }
                    }
                    if (essai == 0)
                        foreach (string f in Directory.GetFiles(dossier, base0 + "-*.part"))
                            try { File.Delete(f); } catch { }
                    if (!reste) return;
                    System.Threading.Thread.Sleep(1000);
                }
            }
            catch { }
        }

        static string Hex(byte[] b)
        {
            var sb = new StringBuilder(b.Length * 2);
            foreach (byte x in b) sb.Append(x.ToString("x2", CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        static string Empreinte(string fichier)
        {
            using (var f = File.OpenRead(fichier))
            using (var sha = SHA256.Create()) return Hex(sha.ComputeHash(f));
        }

        // -EssaiMiseAJour <fichier> (GitHub Actions, workflow « Test the update ») : la vraie mise à jour, sans fenêtre.
        // Prend le Tweakium.exe de la dernière version publiée, le vérifie et le met à la place de celui-ci, même s'il
        // n'est pas plus récent ; le compte rendu va dans le fichier. Code de sortie 0 = la mise à jour a marché.
        public static int Essai(string fichier)
        {
            var sb = new StringBuilder();
            int code = 1;
            try
            {
                Programme.Exe = Assembly.GetExecutingAssembly().Location;
                Programme.ChargerFichiers();
                string depot = MiseAJour.Depot() ?? "ireptorr/Tweakium";
                sb.AppendLine("Exe : " + Programme.Exe + " (" + new FileInfo(Programme.Exe).Length + " octets, SHA-256 " + Empreinte(Programme.Exe) + ")");
                var i = Lire(depot);
                sb.AppendLine("Dernière version de " + depot + " : " + i.Version + "  ·  " + i.Url + "  ·  " + i.Taille + " octets  ·  SHA-256 " + i.Sha256);
                var chrono = Stopwatch.StartNew();
                long etapes = 0;
                var r = Telecharger(i, delegate (long recu, long total) { etapes++; });
                sb.AppendLine("Téléchargé et vérifié en " + chrono.ElapsedMilliseconds + " ms (" + etapes + " avancées). Mis à jour sur place : " + r.Fichier);
                string apres = Empreinte(Programme.Exe);
                string[] voisins = Directory.GetFiles(Path.GetDirectoryName(Programme.Exe));
                sb.AppendLine("Exe après : SHA-256 " + apres);
                sb.AppendLine("ANCIEN=" + r.Ancien);
                sb.AppendLine("Fichiers à côté de l'exe : " + string.Join(", ", Array.ConvertAll(voisins, Path.GetFileName)));
                // Seuls l'exe et l'ancienne version (supprimée au démarrage suivant) : ni .part, ni autre fichier.
                bool seul = Array.TrueForAll(voisins, f => string.Equals(f, Programme.Exe, StringComparison.OrdinalIgnoreCase) || string.Equals(f, r.Ancien, StringComparison.OrdinalIgnoreCase));
                bool ok = (string.IsNullOrEmpty(i.Sha256) || apres == i.Sha256) && File.Exists(r.Ancien) && seul;
                sb.AppendLine(ok ? "RÉSULTAT : OK" : "RÉSULTAT : ÉCHEC");
                code = ok ? 0 : 1;
            }
            catch (Exception e) { sb.AppendLine("RÉSULTAT : ÉCHEC : " + e); }
            try { File.WriteAllText(fichier, sb.ToString(), new UTF8Encoding(true)); } catch { }
            return code;
        }
    }
}
