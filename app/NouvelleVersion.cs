// Tweakium : « Une nouvelle version est disponible ».
// Au démarrage, Tweakium demande à GitHub quelle est la dernière version publiée (MiseAJour, PagesSysteme.cs) : une seule
// adresse, aucune donnée sur toi ni sur ton PC, et rien ne s'affiche si tu n'as pas Internet. Si elle est plus récente,
// un bandeau apparaît en haut de toutes les pages :
// - « Mettre à jour » télécharge le nouveau Tweakium.exe dans l'appli, vérifie sa taille, son empreinte SHA-256 (celle que
//   GitHub donne pour le fichier) et que c'est bien Tweakium, puis le met à la place de l'ancien. Un redémarrage suffit ;
//   tes réglages et ce que tu as fait (C:\ProgramData\Tweakium) ne bougent pas.
// - la croix cache le bandeau jusqu'au prochain lancement, « Ignorer cette version » jusqu'à la version suivante.
// Si le dossier de Tweakium ne peut pas être modifié, le nouveau fichier est posé dans Téléchargements.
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
        static string versionInstallee, fichierSecours;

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
            titre = U.Gras("", Coul.Texte, 14.5);
            texte = U.Texte("", Coul.Sous, 13, new Thickness(0, 2, 0, 0));
            piste = new BarreProgression(8, 3);
            piste.Margin = new Thickness(0, 9, 12, 2);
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

            // Ancien Tweakium.exe gardé par la dernière mise à jour : supprimé une fois l'ancienne fenêtre bien fermée.
            var m = new DispatcherTimer();
            m.Interval = TimeSpan.FromSeconds(20);
            m.Tick += delegate { m.Stop(); U.Fond(MajExe.Nettoyer, null); };
            m.Start();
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

        static void Prete(string v)
        {
            Poser("Tweakium " + v + " est installé", "Redémarre Tweakium pour l'utiliser. Sinon, il sera là au prochain lancement.");
            Barre(-1);
            boutons.Children.Clear();
            boutons.Children.Add(Plein("Redémarrer maintenant", Redemarrer, "E72C"));
            fermer.Visibility = Visibility.Visible;
            Afficher();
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

        static void Secours(string v, string fichier)
        {
            Poser("Tweakium " + v + " est dans tes Téléchargements",
                  "Le dossier de ton Tweakium ne peut pas être modifié : ferme Tweakium et remplace l'ancien Tweakium.exe par celui-ci.");
            Barre(-1);
            boutons.Children.Clear();
            boutons.Children.Add(Plein("Ouvrir le dossier", delegate
            {
                try { Process.Start("explorer.exe", "/select,\"" + fichier + "\""); }
                catch (Exception e) { Journal.Ecrire("Impossible d'ouvrir le dossier : " + e.Message, "Erreur"); }
            }, "E838"));
            fermer.Visibility = Visibility.Visible;
            Afficher();
        }

        // « Mettre à jour » (bandeau ou page À propos).
        public static void Installer()
        {
            if (MiseAJour.Version == null) { MiseAJour.Verifier(false); return; }
            if (enCours || cadre == null) return;
            if (installee) { Prete(versionInstallee); Redemarrer(); return; }
            if (fichierSecours != null && File.Exists(fichierSecours)) { Secours(MiseAJour.Version, fichierSecours); return; }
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
                if (r.EnPlace)
                {
                    installee = true;
                    versionInstallee = infos.Version;
                    Journal.Ecrire("Tweakium " + infos.Version + " est installé : il sera utilisé au prochain lancement.", "OK");
                    Prete(infos.Version);
                }
                else
                {
                    fichierSecours = r.Fichier;
                    Journal.Ecrire("Tweakium " + infos.Version + " téléchargé : " + r.Fichier, "OK");
                    Secours(infos.Version, r.Fichier);
                }
            });
        }

        static void Ignorer()
        {
            string v = MiseAJour.Version;
            if (v == null) { Cacher(); return; }
            try { Directory.CreateDirectory(Programme.Dossier); File.WriteAllText(FichierIgnoree, v, new UTF8Encoding(false)); } catch { }
            if (FenetrePrincipale.Instance != null) FenetrePrincipale.Instance.Pastille("À propos", null);
            Cacher();
            Toast.Montrer("Version " + v + " ignorée. Tu seras prévenu à la suivante (À propos > Mettre à jour pour l'installer quand même).", null, Couleur, true);
        }

        static void Redemarrer()
        {
            var f = FenetrePrincipale.Instance;
            if (f != null && f.Occupe) { Toast.Montrer("Attends la fin du travail en cours, puis redémarre Tweakium.", null, null, false); return; }
            Relancer = true;
            if (f != null) f.Fenetre.Close();
        }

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
        static string Suivante(string v)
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
            b.Padding = new Thickness(18, 9, 20, 9);
            b.Margin = new Thickness(0);
            b.VerticalAlignment = VerticalAlignment.Center;
            var sp = b.Content as StackPanel;
            var tb = sp != null && sp.Children.Count > 1 ? sp.Children[1] as TextBlock : null;
            if (tb != null) { tb.FontSize = 14; tb.FontWeight = FontWeights.SemiBold; }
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
        public class Resultat { public string Fichier; public bool EnPlace; }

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

        // Télécharge le nouveau .exe à côté de l'ancien, le vérifie, puis échange les deux fichiers : l'ancien (celui qui tourne)
        // est renommé « .ancien », ce que Windows permet même pendant qu'il tourne, et le nouveau prend son nom.
        public static Resultat Telecharger(Infos i, Action<long, long> avance)
        {
            if (string.IsNullOrEmpty(i.Url) || !Regex.IsMatch(i.Url, @"^https://github\.com/[\w.-]+/[\w.-]+/releases/download/", RegexOptions.IgnoreCase))
                throw new Exception(L.T("Cette version n'a pas de Tweakium.exe sur GitHub."));
            string v = Regex.Replace(i.Version ?? "", @"[^\w.-]", "");
            string exe = Programme.Exe;
            string dossier = Path.GetDirectoryName(exe);
            string part = Path.Combine(dossier, Path.GetFileNameWithoutExtension(exe) + "-" + v + ".part");
            bool secours = false;
            try { using (new FileStream(part, FileMode.Create, FileAccess.Write)) { } }
            catch (Exception)
            {
                secours = true;
                part = Path.Combine(Telechargements.DossierTelechargements, "Tweakium-" + v + ".part");
            }
            try
            {
                Recevoir(i, part, avance);
                if (!secours)
                {
                    string ancien = exe + ".ancien";
                    try { if (File.Exists(ancien)) File.Delete(ancien); }
                    catch { ancien = exe + "." + DateTime.Now.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture) + ".ancien"; }
                    bool deplace = false;
                    try { Deplacer(exe, ancien); deplace = true; }
                    catch (Exception e) { Programme.Trace("Mise à jour : l'ancien .exe ne peut pas être renommé (" + e.Message + ") : nouveau fichier dans Téléchargements."); }
                    if (deplace)
                    {
                        try { Deplacer(part, exe); }
                        catch { try { Deplacer(ancien, exe); } catch { } throw; }
                        return new Resultat { Fichier = exe, EnPlace = true };
                    }
                    string ailleurs = Path.Combine(Telechargements.DossierTelechargements, "Tweakium-" + v + ".part");
                    if (File.Exists(ailleurs)) File.Delete(ailleurs);
                    Deplacer(part, ailleurs);
                    part = ailleurs;
                }
                string final = Path.Combine(Path.GetDirectoryName(part), "Tweakium-" + v + ".exe");
                if (File.Exists(final)) File.Delete(final);
                Deplacer(part, final);
                return new Resultat { Fichier = final, EnPlace = false };
            }
            catch
            {
                try { if (File.Exists(part)) File.Delete(part); } catch { }
                throw;
            }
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
            if (!string.IsNullOrEmpty(i.Sha256) && !string.Equals(empreinte, i.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new Exception(L.T("Le fichier reçu ne correspond pas à celui publié sur GitHub (empreinte SHA-256 différente)."));
            var fv = FileVersionInfo.GetVersionInfo(part);
            if (!string.Equals(fv.ProductName, "Tweakium", StringComparison.Ordinal)) throw new Exception(L.T("Le fichier reçu n'est pas Tweakium."));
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

        // Au lancement suivant : l'ancien .exe et un téléchargement interrompu sont supprimés.
        public static void Nettoyer()
        {
            try
            {
                string exe = Programme.Exe;
                if (string.IsNullOrEmpty(exe)) return;
                string dossier = Path.GetDirectoryName(exe);
                string nom = Path.GetFileName(exe), base0 = Path.GetFileNameWithoutExtension(exe);
                foreach (string f in Directory.GetFiles(dossier, nom + "*.ancien"))
                    try { File.Delete(f); Programme.Trace("Mise à jour : ancien .exe supprimé (" + Path.GetFileName(f) + ")"); } catch { }
                foreach (string f in Directory.GetFiles(dossier, base0 + "-*.part"))
                    try { File.Delete(f); } catch { }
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
                sb.AppendLine("Téléchargé et vérifié en " + chrono.ElapsedMilliseconds + " ms (" + etapes + " avancées). Mis en place : " + r.EnPlace + " (" + r.Fichier + ")");
                string apres = Empreinte(Programme.Exe);
                sb.AppendLine("Exe après : SHA-256 " + apres + "  ·  ancien gardé : " + File.Exists(Programme.Exe + ".ancien"));
                bool ok = r.EnPlace && (string.IsNullOrEmpty(i.Sha256) || apres == i.Sha256) && File.Exists(Programme.Exe + ".ancien");
                sb.AppendLine(ok ? "RÉSULTAT : OK" : "RÉSULTAT : ÉCHEC");
                code = ok ? 0 : 1;
            }
            catch (Exception e) { sb.AppendLine("RÉSULTAT : ÉCHEC : " + e); }
            try { File.WriteAllText(fichier, sb.ToString(), new UTF8Encoding(true)); } catch { }
            return code;
        }
    }
}
