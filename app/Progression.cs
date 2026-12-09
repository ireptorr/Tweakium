// Tweakium : de vraies barres de progression pour tout ce qui prend du temps (ISO de Windows, fichiers de ta langue,
// « Créer ton ISO », clé USB, sauvegarde, installations winget, pilote Nvidia, réparation de Windows, mise à jour…).
// - Operation : une chose en cours, avec la couleur de sa page, son pourcentage, ses octets, sa vitesse et le temps restant ;
// - Progression : la liste des opérations, remplie depuis n'importe quel fil, annoncée à l'interface 4 fois par seconde
//   au plus, et montrée aussi sur le bouton de Tweakium dans la barre des tâches ;
// - Barre, VueOperation, ZoneProgression, ListeMenu : la barre au style de Tweakium (coins de 2 à 12 px, jamais de
//   pilule), en grand dans les pages, en petit dans le menu de gauche, en mini dans les tuiles de l'Accueil.
// Les scripts PowerShell donnent leur avancement par Write-Progress ou par leur texte (winget, DISM, sfc…) : voir Silencieux.cs.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shell;
using System.Windows.Threading;

namespace Tweakium
{
    public class Operation
    {
        public string Cle, Titre, Couleur, Glyphe;
        public string Etape;                    // ce qui se passe maintenant (traduit à l'affichage)
        public double Pourcent = -1;            // 0 à 100 ; -1 = inconnu (un bloc défile dans la barre)
        public long Fait = -1, Total = -1;      // octets (Total -1 = taille inconnue)
        public double Vitesse = -1;             // octets par seconde
        public double Reste = -1;               // secondes ; -1 = pas encore d'estimation
        public bool ResteApproche;              // estimé sur le pourcentage (pas sur les octets) : « environ »
        public DateTime Debut = DateTime.Now;
        public int Etat;                        // 0 en cours, 1 terminé, 2 échec, 3 arrêté ou terminé avec des erreurs
        public string Fin;                      // phrase de fin
        public DateTime FinLe;
        public Action Arreter;                  // null : pas de bouton « Arrêter »
        public string QuestionArret;            // confirmation avant d'arrêter
        public bool Montree;                    // déjà visible (une opération de moins d'une seconde ne s'affiche jamais)
        public string Page;                     // page ouverte quand elle a commencé (un clic sur sa notification y ramène)
        public bool Finie { get { return Etat != 0; } }
        // Vitesse : points { secondes, octets } des dernières secondes ; pourcentage : le premier vu, pour l'estimation.
        internal readonly List<double[]> points = new List<double[]>();
        internal double premierT = -1, premierP;
        internal double debutOctetsT = -1; internal long debutOctets = -1;
    }

    public static class Progression
    {
        static readonly List<Operation> liste = new List<Operation>();
        static readonly object verrou = new object();
        static readonly Stopwatch horloge = Stopwatch.StartNew();
        static volatile bool change;
        static DispatcherTimer minuterie;
        public static event Action Change;       // sur le fil de la fenêtre, 4 fois par seconde au plus
        public static event Action<Operation> Terminee;   // une opération vient de finir, quel que soit son état (fil de la fenêtre)
        public static bool Exemple;              // captures : opérations d'exemple, aucune n'est retirée toute seule

        // Couleur et icône des scripts connus (titre du script = clé de son opération), pour ceux lancés par le moteur.
        static readonly Dictionary<string, string[]> connus = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            { PageReinstallation.TitreSauvegarde, new[] { PageReinstallation.CouleurEtapes, "E8F1" } },
            { PageReinstallation.TitreCle, new[] { PageReinstallation.CouleurEtapes, "E88E" } },
            { IsoTweakium.Titre, new[] { PageReinstallation.CouleurEtapes, "E7B8" } },
            { "Après réinstallation", new[] { Teinte.Ciel, "E777" } },
            { "Installation (winget)", new[] { Teinte.Azur, "E896" } },
            { "Désinstallation (winget)", new[] { Teinte.Fuchsia, "E74D" } },
            { LogicielsGitHub.TitreInstallation, new[] { Teinte.Azur, "E896" } },
            { LogicielsGitHub.TitreDesinstallation, new[] { Teinte.Fuchsia, "E74D" } },
            { "Mises à jour (winget)", new[] { Teinte.Ambre, "E895" } },
            { "Nettoyage du PC", new[] { Teinte.Azur, "EA99" } },
            { "Nettoyage", new[] { Teinte.Azur, "EA99" } },
            { "Pilote Nvidia allégé", new[] { Teinte.VertNvidia, "E7F4" } },
            { "Pilotes Windows Update", new[] { Teinte.Ambre, "E895" } },
            { "Panneau de configuration NVIDIA classique", new[] { Teinte.VertNvidia, "E713" } },
            { "Rufus", new[] { PageReinstallation.CouleurEtapes, "E88E" } },
            { "Mise à jour de Tweakium", new[] { Teinte.Azur, "E896" } },
            { PageAccueil.ActionReparer, new[] { Teinte.Menthe, "E90F" } }
        };
        static readonly Dictionary<string, string[]> prevus = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        // Une page qui fait lancer un script par le moteur donne d'avance sa couleur et son icône.
        public static void Prevoir(string cle, string couleur, string glyphe)
        {
            if (string.IsNullOrEmpty(cle)) return;
            lock (verrou) prevus[cle] = new[] { couleur, glyphe };
        }

        // Nouvelle opération ; une opération de même clé encore en cours continue (même barre, valeurs remises à zéro).
        // titre, couleur, glyphe null : ceux d'avant, sinon ceux prévus, sinon le titre = la clé et le blanc du design.
        public static Operation Commencer(string cle, string titre, string couleur, string glyphe)
        {
            Operation o;
            lock (verrou)
            {
                o = liste.FirstOrDefault(x => x.Cle == cle && !x.Finie);
                if (o == null)
                {
                    liste.RemoveAll(x => x.Cle == cle);
                    o = new Operation { Cle = cle };
                    liste.Add(o);
                }
                else RemettreAZero(o);
                string[] p;
                if (!prevus.TryGetValue(cle ?? "", out p) && !connus.TryGetValue(cle ?? "", out p)) p = new string[] { null, null };
                o.Titre = titre ?? o.Titre ?? cle;
                o.Couleur = couleur ?? o.Couleur ?? p[0];
                o.Glyphe = glyphe ?? o.Glyphe ?? p[1] ?? "E896";
                if (o.Page == null)
                {
                    var f = FenetrePrincipale.Instance;
                    var page = f != null ? f.Courante : null;
                    if (page != null) o.Page = page.Cle;
                }
            }
            Signaler();
            return o;
        }

        static void RemettreAZero(Operation o)
        {
            o.Pourcent = -1; o.Fait = -1; o.Total = -1; o.Vitesse = -1; o.Reste = -1; o.ResteApproche = false;
            o.points.Clear(); o.premierT = -1; o.debutOctetsT = -1; o.debutOctets = -1;
        }

        // Grandes barres d'une page, pour ces clés (titres des scripts, « iso »…), sous les boutons qui les lancent.
        public static ZoneProgression Zone(params string[] cles)
        {
            var z = new ZoneProgression(VueOperation.Taille.Grande, cles);
            z.Margin = new Thickness(0, 12, 0, 0);
            return z;
        }

        public static Operation De(string cle)
        {
            lock (verrou) return liste.LastOrDefault(x => x.Cle == cle);
        }

        public static List<Operation> Liste()
        {
            lock (verrou) return liste.Where(x => x.Montree).ToList();
        }

        public static bool Actives { get { lock (verrou) return liste.Any(x => x.Montree && !x.Finie); } }

        // Octets reçus ou copiés. pourcentDesOctets = false : le pourcentage vient d'ailleurs (Pourcent), les octets
        // ne donnent que la vitesse et le temps restant de cette partie.
        public static void Octets(Operation o, long fait, long total) { Octets(o, fait, total, true); }
        public static void Octets(Operation o, long fait, long total, bool pourcentDesOctets)
        {
            if (o == null || o.Finie) return;
            lock (verrou)
            {
                double t = horloge.Elapsed.TotalSeconds;
                if (fait < o.Fait || (total != o.Total && o.Total > 0))
                {
                    // Nouveau fichier ou reprise : la vitesse repart de là.
                    o.points.Clear(); o.debutOctetsT = -1;
                }
                if (o.debutOctetsT < 0) { o.debutOctetsT = t; o.debutOctets = fait; }
                o.Fait = fait; o.Total = total;
                if (pourcentDesOctets) o.Pourcent = total > 0 ? Math.Max(0, Math.Min(100, fait * 100.0 / total)) : -1;
                if (o.points.Count == 0 || t - o.points[o.points.Count - 1][0] >= 0.2) o.points.Add(new[] { t, (double)fait });
                while (o.points.Count > 2 && t - o.points[0][0] > 8) o.points.RemoveAt(0);
                double[] a = o.points[0], b = o.points[o.points.Count - 1];
                if (b[0] - a[0] >= 1)
                {
                    double v = Math.Max(0, (b[1] - a[1]) / (b[0] - a[0]));
                    o.Vitesse = o.Vitesse < 0 ? v : 0.75 * o.Vitesse + 0.25 * v;
                }
                // Temps restant : après 3 secondes, pour que la première vitesse (souvent fausse) ne compte pas.
                if (total > 0 && o.Vitesse > 0 && t - o.debutOctetsT >= 3) { o.Reste = (total - fait) / o.Vitesse; o.ResteApproche = false; }
                else if (total <= 0) o.Reste = -1;
            }
            change = true;
        }

        // Pourcentage (0 à 100) ; -1 = inconnu. Sans octets, le temps restant est estimé sur l'avancement depuis le début.
        public static void Pourcent(Operation o, double p)
        {
            if (o == null || o.Finie) return;
            lock (verrou)
            {
                double t = horloge.Elapsed.TotalSeconds;
                if (p < 0 || double.IsNaN(p)) { o.Pourcent = -1; o.premierT = -1; if (o.Total <= 0) o.Reste = -1; }
                else
                {
                    p = Math.Min(100, p);
                    if (o.premierT < 0 || p < o.premierP) { o.premierT = t; o.premierP = p; }
                    o.Pourcent = p;
                    if (o.Total <= 0)
                    {
                        double dt = t - o.premierT, dp = p - o.premierP;
                        if (dt >= 8 && dp >= 2) { o.Reste = dt * (100 - p) / dp; o.ResteApproche = true; }
                        else o.Reste = -1;
                    }
                }
            }
            change = true;
        }

        public static void Etape(Operation o, string texte)
        {
            if (o == null || o.Finie) return;
            o.Etape = texte;
            change = true;
        }

        // Plus de pourcentage connu (nouvelle étape) : un bloc défile dans la barre.
        public static void Indetermine(Operation o)
        {
            if (o == null || o.Finie) return;
            lock (verrou) RemettreAZero(o);
            change = true;
        }

        // etat : 1 terminé, 2 échec, 3 arrêté ou terminé avec des erreurs.
        public static void Finir(Operation o, int etat, string fin)
        {
            if (o == null) return;
            lock (verrou)
            {
                if (o.Finie) return;
                o.Etat = etat;
                o.Fin = fin;
                o.FinLe = DateTime.Now;
                o.Arreter = null;
                o.Reste = -1;
                if (etat == 1)
                {
                    if (o.Total > 0) o.Fait = o.Total;
                    o.Pourcent = 100;
                }
            }
            Signaler();
            // Ex. : la page Réinstallation descend à l'étape suivante quand une étape réussit (Enchainement.cs).
            U.SurUI(delegate { if (Terminee != null) { try { Terminee(o); } catch (Exception e) { Programme.Trace("Progression terminée : " + e); } } });
        }

        static void Signaler()
        {
            change = true;
            U.SurUI(Demarrer);
        }

        // ----- Minuterie de l'interface : annonces, opérations à montrer ou à retirer, barre des tâches -----
        public static void Demarrer()
        {
            if (Application.Current == null) return;
            if (minuterie == null)
            {
                minuterie = new DispatcherTimer(DispatcherPriority.Background);
                minuterie.Interval = TimeSpan.FromMilliseconds(250);
                minuterie.Tick += delegate { Tic(); };
            }
            if (!minuterie.IsEnabled) minuterie.Start();
        }

        static void Tic()
        {
            bool vide;
            lock (verrou)
            {
                var maintenant = DateTime.Now;
                foreach (var o in liste)
                {
                    if (o.Montree) continue;
                    // Montrée après une seconde (ou dès qu'un pourcentage arrive) : une chose très courte ne clignote pas.
                    if (!o.Finie && ((maintenant - o.Debut).TotalSeconds >= 1 || o.Pourcent >= 0)) { o.Montree = true; change = true; }
                }
                if (!Exemple)
                {
                    int avant = liste.Count;
                    // Une fois finie : le résultat reste quelques secondes (plus longtemps si ça s'est mal passé).
                    liste.RemoveAll(o => o.Finie && (!o.Montree || (maintenant - o.FinLe).TotalSeconds > (o.Etat == 1 ? 6 : 20)));
                    if (liste.Count != avant) change = true;
                }
                vide = liste.Count == 0;
            }
            if (change)
            {
                change = false;
                if (Change != null) { try { Change(); } catch (Exception e) { Programme.Trace("Progression : " + e); } }
                BarreDesTaches();
            }
            if (vide && minuterie != null) minuterie.Stop();
        }

        // Le bouton de Tweakium dans la barre des tâches se remplit comme la barre (vert de Windows), ou défile.
        static void BarreDesTaches()
        {
            try
            {
                var f = FenetrePrincipale.Instance;
                if (f == null || f.Fenetre == null) return;
                var en = Liste().Where(o => !o.Finie).ToList();
                if (f.Fenetre.TaskbarItemInfo == null)
                {
                    if (en.Count == 0) return;
                    f.Fenetre.TaskbarItemInfo = new TaskbarItemInfo();
                }
                var info = f.Fenetre.TaskbarItemInfo;
                var avecPc = en.FirstOrDefault(o => o.Pourcent >= 0);
                if (en.Count == 0) info.ProgressState = TaskbarItemProgressState.None;
                else if (avecPc == null) info.ProgressState = TaskbarItemProgressState.Indeterminate;
                else { info.ProgressState = TaskbarItemProgressState.Normal; info.ProgressValue = avecPc.Pourcent / 100.0; }
            }
            catch (Exception e) { Programme.Trace("Barre des tâches : " + e.Message); }
        }

        // ----- Textes -----
        public static string TextePourcent(Operation o)
        {
            if (o.Etat == 1) return L.F("{0} %", 100);
            if (o.Pourcent < 0) return "";
            return L.F("{0} %", (int)Math.Floor(o.Pourcent));
        }

        // « 1,9 Go sur 4,7 Go  ·  8,4 Mo/s  ·  encore 5 min » (ce qui est connu seulement).
        public static string Detail(Operation o)
        {
            var parts = new List<string>();
            if (o.Fait >= 0 && (o.Fait > 0 || o.Total > 0)) parts.Add(o.Total > 0 ? L.F("{0} sur {1}", U.Taille(o.Fait), U.Taille(o.Total)) : L.F("{0} reçus", U.Taille(o.Fait)));
            if (o.Vitesse > 0 && !o.Finie) parts.Add(U.Taille((long)o.Vitesse) + "/s");
            if (o.Reste >= 0 && !o.Finie) parts.Add(o.ResteApproche ? L.F("encore environ {0}", Duree(o.Reste)) : L.F("encore {0}", Duree(o.Reste)));
            return string.Join("  ·  ", parts.ToArray());
        }

        // Phrase de fin : « Terminé en 9 min », « Pas terminé (code 1) »…
        public static string TexteFin(Operation o)
        {
            string f = L.T(o.Fin ?? (o.Etat == 1 ? "Terminé" : (o.Etat == 2 ? "Échec" : "Arrêté")));
            if (o.Etat == 1)
            {
                double s = (o.FinLe - o.Debut).TotalSeconds;
                if (s >= 2 && !Exemple) f = L.F("{0} en {1}", f, Duree(s));
            }
            return f;
        }

        // Durée lisible et stable (arrondie pour ne pas sauter à chaque seconde).
        public static string Duree(double secondes)
        {
            if (secondes < 0) secondes = 0;
            if (secondes < 10) return L.F("{0} s", Math.Max(1, (int)Math.Ceiling(secondes)));
            if (secondes < 60) return L.F("{0} s", (int)(Math.Ceiling(secondes / 5) * 5));
            if (secondes < 3600) return L.F("{0} min", (int)Math.Ceiling(secondes / 60));
            int h = (int)(secondes / 3600), m = (int)Math.Ceiling((secondes - h * 3600) / 60);
            if (m == 60) { h++; m = 0; }
            return L.F("{0} h {1}", h, m.ToString("00", CultureInfo.InvariantCulture));
        }

        // ----- Lecture des lignes de programmes (winget, DISM, sfc, robocopy…) -----
        // « 45.2 MB / 100 MB » (winget) ; « [=====  42.0%  ] » (DISM) ; « Vérification 45 % effectuée » (sfc) ; « 42% ».
        static readonly Regex OctetsLus = new Regex(@"(\d+(?:[.,]\d+)?)\s*([KMGT]i?B|[KMGT]o)\s*/\s*(\d+(?:[.,]\d+)?)\s*([KMGT]i?B|[KMGT]o)\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        static readonly Regex PourcentLu = new Regex(@"(?<![\d.,])(\d{1,3}(?:[.,]\d+)?)\s?%", RegexOptions.Compiled);
        static readonly Regex Barre = new Regex(@"[█▒■▓░=#]{3,}|\[[\s=>#|-]*\d", RegexOptions.Compiled);

        public static bool LireOctets(string ligne, out long fait, out long total)
        {
            fait = total = -1;
            if (string.IsNullOrEmpty(ligne)) return false;
            Match m = OctetsLus.Match(ligne);
            if (!m.Success) return false;
            double a, b;
            if (!Nombre(m.Groups[1].Value, out a) || !Nombre(m.Groups[3].Value, out b) || b <= 0) return false;
            fait = (long)(a * Unite(m.Groups[2].Value));
            total = (long)(b * Unite(m.Groups[4].Value));
            return total > 0 && fait <= total * 1.01;
        }

        // Un pourcentage d'avancement (pas un chiffre au milieu d'une phrase : la ligne est courte ou c'est une barre).
        public static bool LirePourcent(string ligne, out double p)
        {
            p = -1;
            if (string.IsNullOrEmpty(ligne)) return false;
            Match m = PourcentLu.Match(ligne);
            if (!m.Success) return false;
            string t = ligne.Trim();
            if (t.Length > 70 && !Barre.IsMatch(t)) return false;
            double v;
            if (!Nombre(m.Groups[1].Value, out v) || v > 100) return false;
            p = v;
            return true;
        }

        static bool Nombre(string s, out double v)
        {
            return double.TryParse(s.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        }

        static double Unite(string u)
        {
            switch (char.ToUpperInvariant(u[0]))
            {
                case 'K': return 1024.0;
                case 'M': return 1024.0 * 1024;
                case 'G': return 1024.0 * 1024 * 1024;
                case 'T': return 1024.0 * 1024 * 1024 * 1024;
                default: return 1;
            }
        }

        // « 123/456 » donné par un script dans Write-Progress -CurrentOperation : octets faits / total.
        public static bool LireFaitTotal(string s, out long fait, out long total)
        {
            fait = total = -1;
            if (string.IsNullOrEmpty(s)) return false;
            Match m = Regex.Match(s.Trim(), @"^(\d+)\s*/\s*(\d+)$");
            return m.Success && long.TryParse(m.Groups[1].Value, out fait) && long.TryParse(m.Groups[2].Value, out total) && total > 0;
        }

        // ----- Téléchargement simple d'un fichier, avec sa barre -----
        public static void Telecharger(string url, string fichier, Operation o)
        {
            try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "Tweakium";
            req.AllowAutoRedirect = true;
            req.Timeout = 60000;
            req.ReadWriteTimeout = 120000;
            string partiel = fichier + ".part";
            using (var rep = (HttpWebResponse)req.GetResponse())
            using (var s = rep.GetResponseStream())
            using (var f = new FileStream(partiel, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16))
            {
                long total = rep.ContentLength, recu = 0;
                var tampon = new byte[1 << 16];
                int n;
                Octets(o, 0, total);
                while ((n = s.Read(tampon, 0, tampon.Length)) > 0)
                {
                    f.Write(tampon, 0, n);
                    recu += n;
                    Octets(o, recu, total);
                }
                if (total > 0 && recu < total) throw new IOException("téléchargement coupé à " + U.Taille(recu) + " sur " + U.Taille(total));
            }
            if (File.Exists(fichier)) File.Delete(fichier);
            File.Move(partiel, fichier);
        }

        // ----- Captures : des opérations d'exemple, figées (rien n'est téléchargé) -----
        public static void Exemples(string page)
        {
            Exemple = true;
            lock (verrou) liste.Clear();
            Operation o;
            if (page == "Réinstallation")
            {
                o = Commencer("iso", "Téléchargement de Windows", PageReinstallation.CouleurEtapes, "E896");
                o.Etape = "Windows 11 IoT Enterprise LTSC 2024 (en-us)";
                Poser(o, 2126008811L, 5060722688L, 9.4 * 1048576, 312);
                o.Arreter = delegate { };
                o = Commencer(PageReinstallation.TitreSauvegarde, null, null, null);
                o.Etape = "Documents";
                Poser(o, 14388903936L, 38654705664L, 61.5 * 1048576, 395);
                o = Commencer(IsoTweakium.Titre, "Créer ton ISO", PageReinstallation.CouleurEtapes, "E7B8");
                o.Etape = "Écriture de Windows-11-IoT-Tweakium.iso";
                Poser(o, 3435973837L, 5368709120L, 212.0 * 1048576, 8);
                o = Commencer(PageReinstallation.TitreCle, null, null, null);
                o.Etape = "Copie des fichiers de Windows sur la clé";
                o.Pourcent = 31;
            }
            else if (page == "Logiciels")
            {
                o = Commencer("Installation (winget)", null, null, null);
                o.Etape = "Mozilla.Firefox (2 sur 3)";
                Poser(o, 47395635L, 80530637L, 11.2 * 1048576, 3);
            }
            else
            {
                o = Commencer("Nettoyage du PC", null, null, null);
                o.Etape = "Google Chrome · Cache";
                Poser(o, 905969664L, 2469606195L, 0, -1);
                o = Commencer("Mises à jour (winget)", null, null, null);
                o.Etape = "Discord (1 sur 3)";
                Poser(o, 66060288L, 104857600L, 7.6 * 1048576, 5);
                o = Commencer(PageAccueil.ActionReparer, null, null, null);
                o.Etape = "Réparation de l'image de Windows (DISM)";
                o.Pourcent = 62.3; o.Reste = 260; o.ResteApproche = true;
            }
            lock (verrou) foreach (var x in liste) x.Montree = true;
            change = true;
            Tic();
        }

        static void Poser(Operation o, long fait, long total, double vitesse, double reste)
        {
            o.Fait = fait; o.Total = total; o.Pourcent = fait * 100.0 / total; o.Vitesse = vitesse; o.Reste = reste;
        }

        public static void FinExemples()
        {
            if (!Exemple) return;
            Exemple = false;
            lock (verrou) liste.Clear();
            change = true;
            Tic();
        }

        // ----- Vérifications de l'auto-test : lecture des lignes de winget, DISM, sfc, robocopy -----
        public static IEnumerable<KeyValuePair<bool, string>> Verifications()
        {
            long a, b; double p;
            yield return new KeyValuePair<bool, string>(LireOctets("  ██████████████▒▒▒▒▒▒▒▒▒▒  45.2 MB / 100 MB", out a, out b) && b == 104857600 && Math.Abs(a - 47395635) < 2,
                "Progression : octets de winget lus (" + a + " / " + b + ")");
            yield return new KeyValuePair<bool, string>(LireOctets("  ████▒▒▒▒  1,5 Go / 4,7 Go", out a, out b) && b == (long)(4.7 * 1073741824),
                "Progression : octets en français lus");
            yield return new KeyValuePair<bool, string>(LirePourcent("[==========================62.3%=====                 ]", out p) && Math.Abs(p - 62.3) < 0.01, "Progression : DISM lu (" + p + ")");
            yield return new KeyValuePair<bool, string>(LirePourcent("Vérification 45 % effectuée.", out p) && p == 45, "Progression : sfc en français lu");
            yield return new KeyValuePair<bool, string>(LirePourcent("Verification 7% complete.", out p) && p == 7, "Progression : sfc en anglais lu");
            yield return new KeyValuePair<bool, string>(!LirePourcent("Ta batterie a perdu 12 % de sa capacité depuis qu'elle est neuve, ce qui reste tout à fait normal pour son âge.", out p),
                "Progression : un pourcentage dans une longue phrase n'est pas un avancement");
            yield return new KeyValuePair<bool, string>(!LirePourcent("Version 10.0.26100.1", out p) && !LireOctets("Found Google Chrome [Google.Chrome] Version 131.0", out a, out b),
                "Progression : une version n'est pas un avancement");
            yield return new KeyValuePair<bool, string>(LireFaitTotal("1048576/2097152", out a, out b) && a == 1048576 && b == 2097152, "Progression : octets donnés par Write-Progress lus");
            yield return new KeyValuePair<bool, string>(Duree(4.2) == L.F("{0} s", 5) && Duree(312) == L.F("{0} min", 6) && Duree(3700) == L.F("{0} h {1}", 1, "02"),
                "Progression : durées lisibles (" + Duree(4.2) + ", " + Duree(312) + ", " + Duree(3700) + ")");
        }
    }

    // ----- La barre : une piste teintée de la couleur de la page, remplie de cette couleur ; sans pourcentage, un bloc défile -----
    // Le remplissage garde toute la largeur et glisse (TranslateTransform) : aucune animation de largeur, donc pas de
    // nouveau calcul de la mise en page à chaque image. La piste coupe ce qui dépasse, en gardant ses coins arrondis.
    public class BarreProgression : Border
    {
        readonly Border plein;
        readonly TranslateTransform glisse = new TranslateTransform();
        double valeur = -2;
        bool defile;
        string couleur = "?";

        public BarreProgression(double hauteur, double rayon)
        {
            Height = hauteur;
            CornerRadius = new CornerRadius(rayon);
            ClipToBounds = true;
            plein = new Border();
            plein.CornerRadius = new CornerRadius(rayon);
            plein.HorizontalAlignment = HorizontalAlignment.Left;
            plein.Width = 0;
            plein.RenderTransform = glisse;
            Child = plein;
            SizeChanged += delegate { Disposer(false); };
            Loaded += delegate { Disposer(true); };
        }

        // p : 0 à 1, ou -1 (inconnu : un bloc défile). couleur : celle de la page (null = la couleur du texte).
        public void Poser(double p, string couleurPage, string couleurFin)
        {
            string c = couleurFin ?? couleurPage;
            if (c != couleur)
            {
                couleur = c;
                plein.Background = string.IsNullOrEmpty(c) ? (Brush)Coul.P(Coul.Texte) : Coul.Fixe(c);
                Background = string.IsNullOrEmpty(couleurPage) ? (Brush)Coul.P(Coul.Survol) : Coul.PA(couleurPage, 0x2E);
            }
            if (Math.Abs(p - valeur) < 0.0005) return;
            bool ancien = defile;
            valeur = p;
            defile = p < 0;
            Disposer(defile != ancien);
        }

        void Disposer(bool changement)
        {
            double l = ActualWidth;
            if (l <= 0) return;
            Clip = new RectangleGeometry(new Rect(0, 0, l, ActualHeight), CornerRadius.TopLeft, CornerRadius.TopLeft);
            if (defile)
            {
                double w = Math.Max(24, l * 0.28);
                plein.Width = w;
                var a = new DoubleAnimation(-w, l, new Duration(TimeSpan.FromSeconds(1.5)));
                a.RepeatBehavior = RepeatBehavior.Forever;
                a.EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut };
                if (Progression.Exemple) { glisse.BeginAnimation(TranslateTransform.XProperty, null); glisse.X = l * 0.36; }
                else glisse.BeginAnimation(TranslateTransform.XProperty, a);
                return;
            }
            double cible = (Math.Max(0, Math.Min(1, valeur)) - 1) * l;
            bool autreLargeur = Math.Abs(plein.Width - l) > 0.5;
            plein.Width = l;
            if (changement || autreLargeur || Progression.Exemple || cible < glisse.X - 1)
            {
                glisse.BeginAnimation(TranslateTransform.XProperty, null);
                glisse.X = cible;
                return;
            }
            var d = new DoubleAnimation(cible, new Duration(TimeSpan.FromMilliseconds(240)));
            d.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut };
            glisse.BeginAnimation(TranslateTransform.XProperty, d);
        }
    }

    // ----- Une opération en carte : grande dans les pages, petite dans le menu de gauche, mini dans une tuile -----
    public class VueOperation
    {
        public enum Taille { Grande, Menu, Mini }
        public readonly Border Cadre = new Border();
        public readonly Operation Op;
        readonly Taille taille;
        readonly TextBlock titre, pourcent, etape, detail;
        readonly BarreProgression barre;
        readonly Border icone;
        readonly Button arreter;
        readonly List<UIElement> textes = new List<UIElement>();
        string glypheIcone;

        public VueOperation(Operation o, Taille t)
        {
            Op = o;
            taille = t;
            if (t == Taille.Grande)
            {
                string c = o.Couleur ?? Coul.Sous;
                Cadre.CornerRadius = new CornerRadius(12);
                Cadre.Padding = new Thickness(14, 12, 12, 12);
                Cadre.Margin = new Thickness(0, 0, 0, 10);
                Cadre.BorderThickness = new Thickness(1);
                Cadre.Background = Coul.PA(c, 0x12);
                Cadre.BorderBrush = Coul.PA(c, 0x4D);
                var g = U.Grille("Auto", "*", "Auto");
                icone = U.PastilleRubrique(o.Glyphe ?? "E896", o.Couleur ?? Teinte.Gris, 34, 9, 16);
                icone.Margin = new Thickness(0, 0, 14, 0);
                icone.VerticalAlignment = VerticalAlignment.Top;
                glypheIcone = o.Glyphe;
                U.Cellule(g, icone, 0);
                var sp = new StackPanel();
                var haut = U.Grille("*", "Auto");
                titre = U.Gras("", Coul.Texte, Police.Nom);
                titre.TextWrapping = TextWrapping.NoWrap;
                titre.TextTrimming = TextTrimming.CharacterEllipsis;
                titre.VerticalAlignment = VerticalAlignment.Bottom;
                U.Cellule(haut, titre, 0);
                pourcent = new TextBlock();
                pourcent.FontFamily = U.Titres;
                pourcent.FontSize = Police.Section;
                pourcent.FontWeight = FontWeight.FromOpenTypeWeight(350);
                pourcent.Foreground = Coul.P(Coul.Texte);
                pourcent.Margin = new Thickness(12, -6, 0, 0);
                pourcent.VerticalAlignment = VerticalAlignment.Bottom;
                U.Cellule(haut, pourcent, 1);
                sp.Children.Add(haut);
                barre = new BarreProgression(10, 3);
                barre.Margin = new Thickness(0, 8, 0, 0);
                sp.Children.Add(barre);
                var bas = U.Grille("*", "Auto");
                bas.Margin = new Thickness(0, 8, 0, 0);
                etape = U.Texte("", Coul.Sous, Police.Petit);
                etape.TextWrapping = TextWrapping.NoWrap;
                etape.TextTrimming = TextTrimming.CharacterEllipsis;
                U.Cellule(bas, etape, 0);
                detail = U.Texte("", Coul.Sous, Police.Petit);
                detail.TextWrapping = TextWrapping.NoWrap;
                detail.Margin = new Thickness(14, 0, 0, 0);
                U.Cellule(bas, detail, 1);
                sp.Children.Add(bas);
                U.Cellule(g, sp, 1);
                arreter = U.BoutonIcone("E711", "Arrêter", Arreter);
                arreter.Width = 34; arreter.Height = 34; arreter.Padding = new Thickness(0);
                arreter.Margin = new Thickness(10, 0, 0, 0);
                arreter.VerticalAlignment = VerticalAlignment.Center;
                U.Cellule(g, arreter, 2);
                Cadre.Child = g;
            }
            else if (t == Taille.Menu)
            {
                Cadre.CornerRadius = new CornerRadius(8);
                Cadre.Padding = new Thickness(12, 8, 12, 8);
                Cadre.Margin = new Thickness(0, 0, 0, 8);
                Cadre.BorderThickness = new Thickness(1);
                Cadre.Background = Coul.P(Coul.Survol);
                Cadre.BorderBrush = Coul.P(Coul.BordMoyen);
                var sp = new StackPanel();
                var haut = U.Grille("*", "Auto");
                titre = U.Gras("", Coul.Texte, Police.Petit);
                titre.TextWrapping = TextWrapping.NoWrap;
                titre.TextTrimming = TextTrimming.CharacterEllipsis;
                U.Cellule(haut, titre, 0);
                textes.Add(titre);
                pourcent = U.Gras("", Coul.Texte, Police.Petit);
                pourcent.Margin = new Thickness(8, 0, 0, 0);
                U.Cellule(haut, pourcent, 1);
                sp.Children.Add(haut);
                barre = new BarreProgression(6, 2);
                barre.Margin = new Thickness(0, 6, 0, 0);
                sp.Children.Add(barre);
                detail = U.Texte("", Coul.Discret, Police.Petit);
                detail.TextWrapping = TextWrapping.NoWrap;
                detail.TextTrimming = TextTrimming.CharacterEllipsis;
                detail.Margin = new Thickness(0, 6, 0, 0);
                sp.Children.Add(detail);
                textes.Add(detail);
                Cadre.Child = sp;
            }
            else
            {
                var sp = new StackPanel();
                sp.Margin = new Thickness(0, 10, 0, 0);
                barre = new BarreProgression(6, 2);
                sp.Children.Add(barre);
                detail = new TextBlock();
                detail.FontSize = Police.Petit;
                detail.FontWeight = FontWeights.SemiBold;
                detail.Margin = new Thickness(0, 6, 0, 0);
                detail.TextWrapping = TextWrapping.NoWrap;
                detail.TextTrimming = TextTrimming.CharacterEllipsis;
                sp.Children.Add(detail);
                Cadre.Child = sp;
            }
            Maj();
        }

        void Arreter()
        {
            var a = Op.Arreter;
            if (a == null) return;
            if (!U.Oui(Op.QuestionArret ?? L.F("Arrêter « {0} » ?", L.T(Op.Titre)))) return;
            try { a(); } catch (Exception e) { Programme.Trace("Arrêter : " + e.Message); }
        }

        // Menu réduit à une barre d'icônes : seulement le pourcentage et la barre.
        public void Reduire(bool r)
        {
            if (taille != Taille.Menu) return;
            foreach (var e in textes) e.Visibility = r ? Visibility.Collapsed : Visibility.Visible;
            Cadre.Padding = r ? new Thickness(6, 6, 6, 6) : new Thickness(12, 8, 12, 8);
            pourcent.Margin = new Thickness(r ? 0 : 8, 0, 0, 0);
            pourcent.HorizontalAlignment = r ? HorizontalAlignment.Center : HorizontalAlignment.Right;
            pourcent.FontSize = r ? 11 : 12.5;
            Grid.SetColumn(pourcent, r ? 0 : 1);
            Grid.SetColumnSpan(pourcent, r ? 2 : 1);
        }

        public void Maj()
        {
            var o = Op;
            string couleurFin = o.Etat == 2 ? Coul.Rouge : (o.Etat == 3 ? Coul.Orange : null);
            barre.Poser(o.Etat == 1 ? 1 : (o.Etat != 0 ? Math.Max(0, o.Pourcent) / 100 : (o.Pourcent < 0 ? -1 : o.Pourcent / 100)), o.Couleur, couleurFin);
            string pc = Progression.TextePourcent(o);
            string det = o.Finie ? Progression.TexteFin(o) : Progression.Detail(o);
            string et = o.Finie ? "" : L.T(o.Etape ?? "");
            string couleurTexte = o.Etat == 1 ? Coul.Vert : (o.Etat == 2 ? Coul.Rouge : (o.Etat == 3 ? Coul.Orange : null));
            if (taille == Taille.Grande)
            {
                titre.Text = L.T(o.Titre ?? "");
                pourcent.Text = o.Etat == 2 || o.Etat == 3 ? "" : pc;
                if (o.Finie)
                {
                    etape.Text = Progression.TexteFin(o);
                    etape.Foreground = Coul.P(couleurTexte);
                    detail.Text = o.Total > 0 ? U.Taille(o.Fait >= 0 ? o.Fait : o.Total) : "";
                }
                else
                {
                    etape.Text = string.IsNullOrEmpty(et) ? (o.Pourcent < 0 && o.Fait < 0 ? L.T("En cours…") : "") : et;
                    etape.Foreground = Coul.P(Coul.Sous);
                    detail.Text = det;
                }
                etape.ToolTip = string.IsNullOrEmpty(etape.Text) ? null : etape.Text;
                string g = o.Etat == 1 ? "E73E" : (o.Etat == 2 ? "E783" : (o.Etat == 3 ? "E7BA" : o.Glyphe));
                if (g != glypheIcone)
                {
                    glypheIcone = g;
                    var gl = icone.Child as TextBlock;
                    if (gl != null) gl.Text = U.Chr(g ?? "E896");
                }
                arreter.Visibility = o.Arreter != null && !o.Finie ? Visibility.Visible : Visibility.Collapsed;
            }
            else if (taille == Taille.Menu)
            {
                titre.Text = L.T(o.Titre ?? "");
                pourcent.Text = o.Etat == 2 || o.Etat == 3 ? "" : pc;
                pourcent.Foreground = Coul.P(couleurTexte ?? Coul.Texte);
                // Vitesse et temps restant d'abord (l'essentiel dans peu de place), sinon l'étape.
                string court = o.Finie ? Progression.TexteFin(o) : CourtMenu(o);
                detail.Text = string.IsNullOrEmpty(court) ? et : court;
                detail.Foreground = Coul.P(couleurTexte ?? Coul.Discret);
                Cadre.ToolTip = L.T(o.Titre ?? "") + (string.IsNullOrEmpty(et) ? "" : "\n" + et) + (string.IsNullOrEmpty(det) ? "" : "\n" + det);
            }
            else
            {
                var parts = new List<string>();
                if (!string.IsNullOrEmpty(pc)) parts.Add(pc);
                if (o.Reste >= 0) parts.Add(o.ResteApproche ? L.F("encore environ {0}", Progression.Duree(o.Reste)) : L.F("encore {0}", Progression.Duree(o.Reste)));
                if (parts.Count == 0) parts.Add(string.IsNullOrEmpty(et) ? L.T("En cours…") : et);
                detail.Text = string.Join("  ·  ", parts.ToArray());
                detail.ToolTip = (string.IsNullOrEmpty(et) ? "" : et + "\n") + det;
            }
        }

        static string CourtMenu(Operation o)
        {
            var parts = new List<string>();
            if (o.Vitesse > 0) parts.Add(U.Taille((long)o.Vitesse) + "/s");
            if (o.Reste >= 0) parts.Add(Progression.Duree(o.Reste));
            if (parts.Count == 0 && o.Fait > 0) parts.Add(o.Total > 0 ? U.Taille(o.Fait) : L.F("{0} reçus", U.Taille(o.Fait)));
            return string.Join("  ·  ", parts.ToArray());
        }
    }

    // ----- Zone d'une page : les opérations de ces clés, en grandes cartes (ou en mini dans une tuile) -----
    public class ZoneProgression : StackPanel
    {
        readonly HashSet<string> cles;
        readonly VueOperation.Taille taille;
        readonly Dictionary<Operation, VueOperation> vues = new Dictionary<Operation, VueOperation>();
        public event Action Visible;   // la zone montre au moins une opération (ou plus aucune)
        public bool Occupee { get { return vues.Count > 0; } }

        public ZoneProgression(VueOperation.Taille t, params string[] lesCles)
        {
            taille = t;
            cles = new HashSet<string>(lesCles.Where(x => x != null), StringComparer.OrdinalIgnoreCase);
            Loaded += delegate { Progression.Change -= Maj; Progression.Change += Maj; Maj(); };
            Unloaded += delegate { Progression.Change -= Maj; };
            Maj();
        }

        void Maj()
        {
            var ops = Progression.Liste().Where(o => cles.Contains(o.Cle) && (taille != VueOperation.Taille.Mini || !o.Finie)).ToList();
            bool avant = vues.Count > 0;
            foreach (var o in vues.Keys.Where(x => !ops.Contains(x)).ToList()) { Children.Remove(vues[o].Cadre); vues.Remove(o); }
            foreach (var o in ops)
            {
                VueOperation v;
                if (!vues.TryGetValue(o, out v)) { v = new VueOperation(o, taille); vues[o] = v; Children.Add(v.Cadre); }
                else v.Maj();
            }
            if (avant != vues.Count > 0 && Visible != null) Visible();
        }
    }

    // ----- Menu de gauche : tout ce qui est en cours, en petit (visible de toutes les pages) -----
    public class ListeMenu : StackPanel
    {
        readonly Dictionary<Operation, VueOperation> vues = new Dictionary<Operation, VueOperation>();
        bool reduit;
        public event Action Changee;

        public ListeMenu()
        {
            Progression.Change += Maj;
        }

        public bool Occupee { get { return vues.Values.Any(v => !v.Op.Finie); } }

        public void Reduire(bool r)
        {
            reduit = r;
            foreach (var v in vues.Values) v.Reduire(r);
        }

        void Maj()
        {
            // Trois au plus : les plus récentes.
            var ops = Progression.Liste().OrderBy(o => o.Finie).ThenByDescending(o => o.Debut).Take(3).ToList();
            foreach (var o in vues.Keys.Where(x => !ops.Contains(x)).ToList()) { Children.Remove(vues[o].Cadre); vues.Remove(o); }
            foreach (var o in ops)
            {
                VueOperation v;
                if (!vues.TryGetValue(o, out v))
                {
                    v = new VueOperation(o, VueOperation.Taille.Menu);
                    v.Reduire(reduit);
                    vues[o] = v;
                    Children.Add(v.Cadre);
                }
                else v.Maj();
            }
            if (Changee != null) Changee();
        }
    }
}
