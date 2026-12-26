// Tweakium : auto-test (lancer avec -Simulation -Test "fichier.txt"). Ne modifie rien sur le PC.
// Vérifie l'exécution sans fenêtre (couleurs, questions, erreurs, programmes externes, passage par le moteur),
// les liens des ISO sur massgrave.dev et le lien Microsoft (Fido, sans télécharger), écrit le résultat puis ferme Tweakium.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace Tweakium
{
    public static class AutoTest
    {
        public static string Fichier;   // non nul = mode test
        static readonly List<string> rapport = new List<string>();
        static int echecs;

        static void L(string s) { lock (rapport) rapport.Add(DateTime.Now.ToString("HH:mm:ss") + "  " + s); }
        static void Verifier(bool ok, string quoi) { if (!ok) Interlocked.Increment(ref echecs); L((ok ? "OK      " : "ÉCHEC   ") + quoi); }

        const string CodeTest =
@"Write-Host 'vert' -ForegroundColor Green
Write-Host 'jaune' -ForegroundColor Yellow
Write-Host 'accents : éèàçù « » ✓'
'tube-1', 'tube-2' | Write-Host -ForegroundColor Cyan
cmd /c echo sortie-de-cmd
Write-Error 'erreur-de-test'
$r = Read-Host 'Choisis 1 ou 2'
Write-Host ('reponse=' + $r)
cmd /c pause
Pause
Clear-Host
Write-Progress -Activity 'Auto-test' -Status 'etape-test' -PercentComplete 42 -CurrentOperation '1048576/2097152'
Write-Output 'objet-de-sortie'
exit 3
";

        // ----- Suivi d'un désinstalleur jusqu'à sa vraie fin (SuiviDesinstalleur.cs) -----
        // 1. Faux désinstalleur : « Tweakium -EssaiSuivi 1 » lance une copie de lui-même et se ferme aussitôt, la copie en lance
        //    une troisième puis se ferme ; la dernière tourne 5 s. Le suivi doit attendre la dernière, pas la première.
        //    L'entrée de la liste est une clé d'essai à part (HKCU\Software\Tweakium-essai-suivi), retirée à la fin.
        // 2. Avec TWEAKIUM_ESSAI_DESINSTALLATION (machine de test GitHub seulement, « nom|options;nom|options ») : vraie
        //    désinstallation silencieuse de ces logiciels, installés avant par le workflow, puis recherche de leurs restes.
        // Pour comparer, chaque essai note aussi quand l'ancienne attente (programme lancé, puis noms de désinstalleur) se serait arrêtée.
        static readonly System.Text.RegularExpressions.Regex AncienNom = new System.Text.RegularExpressions.Regex(@"^(au_|un_|_iu|unins|uninst|setup|update|.*uninstall)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        static bool AncienActif(DateTime debut)
        {
            foreach (var p in System.Diagnostics.Process.GetProcesses())
            {
                try { if (AncienNom.IsMatch(p.ProcessName) && p.StartTime >= debut.AddSeconds(-2)) return true; }
                catch { }
                finally { p.Dispose(); }
            }
            return false;
        }

        class Mesure { public double Premier = -1, Ancien = -1, Fin = -1, Parti = -1; public bool AncienInstalle; public List<string> Vus = new List<string>(); public bool Job; }

        static Mesure Suivre(LogicielInstalle l, System.Diagnostics.ProcessStartInfo psi, double max)
        {
            var m = new Mesure();
            using (var s = new SuiviDesinstalleur(l))
            {
                var debut = DateTime.Now;
                var p = System.Diagnostics.Process.Start(psi);
                s.Suivre(p);
                m.Job = s.AvecJob;
                int ancienCalme = 0;
                double calmeDepuis = -1;
                while ((DateTime.Now - debut).TotalSeconds < max)
                {
                    Thread.Sleep(300);
                    double t = (DateTime.Now - debut).TotalSeconds;
                    if (m.Premier < 0 && p.HasExited) m.Premier = t;
                    // Ancienne attente : le programme lancé, puis 2 tours de 1,2 s sans programme au nom de désinstalleur.
                    if (m.Premier >= 0 && m.Ancien < 0)
                    {
                        if (AncienActif(debut)) ancienCalme = 0; else ancienCalme++;
                        if (ancienCalme >= 8) { m.Ancien = t; m.AncienInstalle = Reg.Existe(l.Cle); }
                    }
                    var e = s.Lire();
                    foreach (string n in e.Actifs) if (!m.Vus.Contains(n)) m.Vus.Add(n);
                    if (!e.Installe && m.Parti < 0) m.Parti = t;
                    if (e.Occupe) calmeDepuis = -1; else if (calmeDepuis < 0) calmeDepuis = t;
                    if (calmeDepuis >= 0 && m.Fin < 0) m.Fin = calmeDepuis;
                    if (e.Occupe) m.Fin = -1;
                    if (m.Fin >= 0 && m.Ancien >= 0 && (!e.Installe || t - m.Fin > 10) && t - m.Fin >= 1.5) break;
                }
            }
            return m;
        }

        static string Txt(double s) { return s < 0 ? "jamais" : s.ToString("0.0") + " s"; }

        static void TesterSuiviDesinstalleur()
        {
            const string cle = @"HKCU:\Software\Tweakium-essai-suivi";
            try
            {
                using (var k = Reg.Creer(cle)) { if (k != null) k.SetValue("DisplayName", "Tweakium essai"); }
                var l = new LogicielInstalle { Nom = "Tweakium essai", Cle = cle };
                var psi = new System.Diagnostics.ProcessStartInfo(Programme.Exe, "-EssaiSuivi 1");
                psi.UseShellExecute = false;
                var m = Suivre(l, psi, 25);
                L("Suivi d'un faux désinstalleur qui se relance : premier programme fermé après " + Txt(m.Premier) + ", ancienne attente arrêtée après " + Txt(m.Ancien)
                  + ", nouveau suivi fini après " + Txt(m.Fin) + " (job : " + (m.Job ? "oui" : "non") + ", vus : " + string.Join(", ", m.Vus.ToArray()) + ")");
                Verifier(m.Premier >= 0 && m.Premier < 3 && m.Fin > 5 && m.Fin < 14, "suivi d'un désinstalleur qui se relance : attend le dernier programme (" + Txt(m.Fin) + "), pas le premier (" + Txt(m.Premier) + ")");
                Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(@"Software\Tweakium-essai-suivi", false);
                using (var s = new SuiviDesinstalleur(l)) Verifier(!s.Lire().Installe, "suivi : entrée de la liste disparue, vue tout de suite");
            }
            catch (Exception x) { Verifier(false, "suivi d'un désinstalleur : " + x.Message); }
            finally { try { Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(@"Software\Tweakium-essai-suivi", false); } catch { } }

            string essais = Environment.GetEnvironmentVariable("TWEAKIUM_ESSAI_DESINSTALLATION");
            if (string.IsNullOrEmpty(essais) || !string.Equals(Environment.GetEnvironmentVariable("GITHUB_ACTIONS"), "true", StringComparison.OrdinalIgnoreCase)) return;
            foreach (string essai in essais.Split(';'))
            {
                string[] e = essai.Split('|');
                string nom = e[0].Trim(), options = e.Length > 1 ? e[1].Trim() : "";
                if (nom.Length == 0) continue;
                try
                {
                    var tous = Installes.Lire();
                    var l = tous.FirstOrDefault(x => x.Nom.StartsWith(nom, StringComparison.OrdinalIgnoreCase));
                    if (l == null) { Verifier(false, "vraie désinstallation : « " + nom + " » n'est pas installé (" + string.Join(", ", tous.Select(x => x.Nom).Take(40).ToArray()) + ")"); continue; }
                    string exe, args;
                    if (!Desinstalleur.Commande(l, out exe, out args)) { Verifier(false, "vraie désinstallation : pas de désinstalleur pour « " + l.Nom + " »"); continue; }
                    L("Vraie désinstallation de « " + l.Nom + " » (" + (l.Msi ? "MSI" : "exe") + ", dossier : " + (l.Dossier ?? "?") + ") : " + exe + " " + args + " " + options);
                    var psi = new System.Diagnostics.ProcessStartInfo(exe, (args + " " + options).Trim());
                    psi.UseShellExecute = true;
                    var m = Suivre(l, psi, 240);
                    L("  premier programme fermé après " + Txt(m.Premier) + " ; ancienne attente arrêtée après " + Txt(m.Ancien) + (m.Ancien >= 0 ? (m.AncienInstalle ? " (encore dans la liste : l'ancienne fenêtre disait « toujours dans la liste »)" : " (déjà parti de la liste)") : "")
                      + " ; entrée de la liste disparue après " + Txt(m.Parti) + " ; nouveau suivi fini après " + Txt(m.Fin) + " (job : " + (m.Job ? "oui" : "non") + ", vus : " + string.Join(", ", m.Vus.ToArray()) + ")");
                    Verifier(m.Parti >= 0 && m.Fin >= 0, "vraie désinstallation de « " + l.Nom + " » : fin vue par le suivi (" + Txt(m.Fin) + "), logiciel parti de la liste (" + Txt(m.Parti) + ")");
                    // Restes : même recherche que la fenêtre (fil STA : raccourcis, tâches et pare-feu passent par COM).
                    string base_ = Restes.SansVersion(l.Nom);
                    var autres = tous.Where(x => !ReferenceEquals(x, l) && !string.IsNullOrEmpty(x.Dossier) && !string.Equals(Restes.SansVersion(x.Nom), base_, StringComparison.OrdinalIgnoreCase))
                                     .Select(x => new[] { x.Dossier, x.Nom }).ToList();
                    List<Reste> r = null;
                    var t = new Thread(delegate () { try { r = Restes.Chercher(l, autres, false, false); } catch (Exception x) { L("  restes : " + x.Message); } });
                    t.SetApartmentState(ApartmentState.STA);
                    t.Start();
                    t.Join(120000);
                    r = r ?? new List<Reste>();
                    L("  " + r.Count + " reste(s) trouvé(s) :");
                    foreach (var x in r.Take(25)) L("    " + (x.Sur ? "[coché]   " : "[décoché] ") + x.Type + " : " + x.Affiche + "  ·  " + x.Info);
                    Verifier(r.All(x => x.Type != "Dossier" || Restes.CheminSur(x.Chemin)), "restes de « " + l.Nom + " » : aucun dossier protégé proposé");
                }
                catch (Exception x) { Verifier(false, "vraie désinstallation de « " + nom + " » : " + x.Message); }
            }
        }

        // ----- ISO sans navigateur (Telechargements.cs, FenetreWeb.cs) -----
        // Copies vérifiées : chaque ISO à l'empreinte connue a au moins une copie sur archive.org avec la taille et le SHA-1 de Microsoft.
        static void TesterCopiesIso()
        {
            foreach (var c in Telechargements.Connus)
            {
                int bonnes = 0;
                var notes = new List<string>();
                // La première copie bonne suffit (38 ISO : l'essai reste court).
                foreach (string id in c.Copies)
                {
                    try { bool ok = Telechargements.CopieArchive(id, c) != null; if (ok) bonnes++; notes.Add(id + (ok ? " ok" : " absente")); }
                    catch (Exception x) { notes.Add(id + " : " + x.Message); }
                    if (bonnes > 0) break;
                }
                Verifier(bonnes > 0, "Copies vérifiées : une copie archive.org de " + c.Nom + " a la taille et le SHA-1 de Microsoft (" + string.Join(", ", notes.ToArray()) + ")");
            }
            Verifier(Telechargements.Connu("en-us_windows_11_iot_enterprise_ltsc_2024_x64_dvd_f6b14814 (1).iso") != null && Telechargements.Connu("autre.iso") == null,
                     "Copies vérifiées : un ISO renommé « (1) » par un navigateur est reconnu, un autre non");
        }

        // Fenêtre intégrée : WebView2 démarre, un fichier y est téléchargé et posé dans le dossier choisi (sans clic : on ouvre
        // directement l'adresse d'un fichier). Variable TWEAKIUM_CAPTURE_FENETRE (dossier) : image de la vraie fenêtre sur la
        // page buzzheavier de l'ISO IoT LTSC, prise à l'écran (WebView2 ne se dessine pas dans les captures internes).
        static void TesterFenetreWeb()
        {
            string dossier = Path.Combine(Path.GetTempPath(), "Tweakium-essai-fenetre");
            try { if (Directory.Exists(dossier)) Directory.Delete(dossier, true); } catch { }
            var t = System.Diagnostics.Stopwatch.StartNew();
            string recu = null, erreur = null;
            bool ouverte = false, repli = false;
            var fin = new ManualResetEvent(false);
            NavigateurIntegre.Essai = true;
            var op = Progression.Commencer("essai-fenetre", "Essai de la fenêtre intégrée", null, null);
            U.SurUI(delegate
            {
                try
                {
                    ouverte = NavigateurIntegre.Telecharger("https://github.com/ireptorr/Tweakium/archive/refs/heads/main.zip", "Tweakium-main.zip", "github.com", dossier, op,
                        delegate (string f, string e, bool r) { recu = f; erreur = e; repli = r; fin.Set(); });
                }
                catch (Exception x) { erreur = x.ToString(); }
                if (!ouverte) fin.Set();
            });
            bool fini = fin.WaitOne(180000);
            NavigateurIntegre.Essai = false;
            Progression.Finir(op, 1, "Essai fini");
            bool zip = false;
            try { if (recu != null && File.Exists(recu)) using (var f = File.OpenRead(recu)) zip = f.ReadByte() == 'P' && f.ReadByte() == 'K'; } catch { }
            Verifier(ouverte && fini && zip && recu.StartsWith(dossier, StringComparison.OrdinalIgnoreCase),
                     "Fenêtre intégrée (WebView2) : fichier reçu par la fenêtre et posé dans le dossier choisi en " + (int)t.Elapsed.TotalSeconds + " s ("
                     + (ouverte ? "ouverte" : "pas ouverte") + (repli ? ", repli sur le navigateur" : "") + ", " + (recu ?? "rien reçu") + (string.IsNullOrEmpty(erreur) ? "" : ", " + erreur) + ")");

            string captures = Environment.GetEnvironmentVariable("TWEAKIUM_CAPTURE_FENETRE");
            if (string.IsNullOrEmpty(captures)) return;
            // Vraies pages des hébergeurs (buzzheavier pour IoT LTSC, zerofs pour Windows 11 grand public) : image et pubs bloquées.
            foreach (var essai in new[] { new[] { "IOTLTSC", "fenetre-web-noir.png" }, new[] { "W11", "fenetre-web-zerofs-noir.png" } })
            {
                string page = null, nom = null;
                try { page = Telechargements.LienMassgrave(essai[0], "en-us", out nom); } catch (Exception x) { L("INFO    capture de la fenêtre : " + x.Message); }
                if (page == null) { L("INFO    capture de la fenêtre : pas de lien massgrave pour " + essai[0]); continue; }
                var fin2 = new ManualResetEvent(false);
                var op2 = Progression.Commencer("essai-fenetre", "Essai de la fenêtre intégrée", null, null);
                string image = essai[1];
                U.SurUI(delegate
                {
                    try { NavigateurIntegre.Telecharger(page, nom, new Uri(page).Host, Path.Combine(dossier, "iso"), op2, delegate (string f, string e, bool r) { fin2.Set(); }); }
                    catch (Exception x) { L("INFO    capture de la fenêtre : " + x.Message); fin2.Set(); }
                });
                Thread.Sleep(15000);
                U.SurUI(delegate
                {
                    try
                    {
                        Directory.CreateDirectory(captures);
                        var w = NavigateurIntegre.Fenetre;
                        if (w != null) { CaptureEcran(w, Path.Combine(captures, image)); if (essai[0] == "IOTLTSC") CaptureEcran(U.Fenetre, Path.Combine(captures, "fenetre-web-derriere-noir.png")); }
                        string bloques;
                        lock (NavigateurIntegre.Bloques) bloques = string.Join(", ", NavigateurIntegre.Bloques.ToArray());
                        L("INFO    capture de la vraie fenêtre sur " + page + (w != null ? "" : " : fenêtre déjà fermée") + " ; pubs bloquées : " + (bloques.Length > 0 ? bloques : "aucune"));
                    }
                    catch (Exception x) { L("INFO    capture de la fenêtre : " + x.Message); }
                    try { NavigateurIntegre.Annuler(); } catch { }
                });
                fin2.WaitOne(20000);
                Progression.Finir(op2, 1, "Essai fini");
            }
        }

        // Fenêtre des nouveautés : construite sans erreur (pas montrée), avec une carte par nouveauté de cette version.
        static void TesterNouveautes()
        {
            int nouveautes = 0;
            string erreur = null;
            var fin = new ManualResetEvent(false);
            U.SurUI(delegate
            {
                try
                {
                    var l = Nouveautes.Depuis("", Programme.Version);
                    nouveautes = l.Count;
                    var w = Nouveautes.Construire(l, BandeauMaj.Suivante(Programme.Version), Programme.Version, true);
                    if (w.Content == null) erreur = "fenêtre vide";
                    try { w.Close(); } catch { }
                }
                catch (Exception x) { erreur = x.Message; }
                finally { fin.Set(); }
            });
            fin.WaitOne(10000);
            Verifier(nouveautes > 0 && erreur == null, "Nouveautés : fenêtre prête (" + nouveautes + " nouveautés pour la " + Programme.Version + ")" + (erreur != null ? " (" + erreur + ")" : ""));
        }

        // Notification de Windows (icône près de l'horloge) envoyée sans erreur, et la fenêtre de la première fermeture.
        static void TesterNotifications()
        {
            bool envoyee = false, fenetre = false;
            string erreur = null;
            var fin = new ManualResetEvent(false);
            U.SurUI(delegate
            {
                try
                {
                    envoyee = Notifications.Envoyer(Notifications.Taches, "Tweakium", "Essai de notification", true, "À propos", null, true);
                    var c = Notifications.ContenuFermeture("Téléchargement de Windows (45 %)", true);
                    fenetre = c.Choix.Count == 2 && c.SiFerme == System.Windows.MessageBoxResult.Cancel && !string.IsNullOrEmpty(c.Alerte);
                }
                catch (Exception x) { erreur = x.Message; }
                finally { Notifications.FinExemple(); fin.Set(); }
            });
            fin.WaitOne(10000);
            Verifier(envoyee && fenetre && erreur == null, "Notifications : notification de Windows envoyée par l'icône près de l'horloge, fenêtre de la première fermeture prête" + (erreur != null ? " (" + erreur + ")" : ""));
        }

        // Petit chiffre sur l'icône de Tweakium (barre des tâches et près de l'horloge), sur le fil de la fenêtre.
        static void TesterPastille()
        {
            var fin = new ManualResetEvent(false);
            U.SurUI(delegate
            {
                try { PastilleBarre.Essai(Verifier); }
                finally { fin.Set(); }
            });
            if (!fin.WaitOne(10000)) Verifier(false, "Pastille de la barre des tâches : pas de réponse de la fenêtre en 10 s");
        }

        // Image d'une fenêtre prise à l'écran (avec ce que dessinent les autres processus, comme WebView2).
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Rect r);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        struct Rect { public int G, H, D, B; }
        public static void CaptureEcran(System.Windows.Window w, string fichier)
        {
            var h = new System.Windows.Interop.WindowInteropHelper(w).Handle;
            SetForegroundWindow(h);
            Rect r;
            if (!GetWindowRect(h, out r) || r.D <= r.G || r.B <= r.H) return;
            using (var bmp = new System.Drawing.Bitmap(r.D - r.G, r.B - r.H))
            {
                using (var g = System.Drawing.Graphics.FromImage(bmp)) g.CopyFromScreen(r.G, r.H, 0, 0, bmp.Size);
                bmp.Save(fichier, System.Drawing.Imaging.ImageFormat.Png);
            }
        }

        // Variable TWEAKIUM_ESSAI_ISO (dossier) : le vrai téléchargement de l'ISO IoT LTSC par Tweakium (massgrave.dev, copie
        // vérifiée en morceaux, SHA-256), avec une image de la page Réinstallation pendant le téléchargement.
        static void EssaiIsoComplet()
        {
            string dossier = Environment.GetEnvironmentVariable("TWEAKIUM_ESSAI_ISO");
            if (string.IsNullOrEmpty(dossier)) return;
            string captures = Environment.GetEnvironmentVariable("TWEAKIUM_CAPTURE_FENETRE");
            string pret = null;
            Action<string> quandPret = delegate (string f) { pret = f; };
            U.SurUI(delegate { Telechargements.IsoPret += quandPret; });
            var t = System.Diagnostics.Stopwatch.StartNew();
            U.SurUI(delegate { Telechargements.DepuisMassgrave("IOTLTSC", "Windows 11 IoT Entreprise LTSC 2024", "English", dossier); });
            Thread.Sleep(3000);
            bool image = false;
            while (Telechargements.EnCours && t.Elapsed.TotalMinutes < 50)
            {
                Thread.Sleep(2000);
                var o = Progression.De(Telechargements.CleOperation);
                if (!image && captures != null && o != null && o.Total > 0 && o.Fait > o.Total / 5)
                {
                    image = true;
                    U.SurUI(delegate
                    {
                        try
                        {
                            Directory.CreateDirectory(captures);
                            if (FenetrePrincipale.Instance != null) FenetrePrincipale.Instance.Montrer("Réinstallation");
                        }
                        catch (Exception x) { L("INFO    page Réinstallation : " + x.Message); }
                    });
                    Thread.Sleep(3000);
                    U.SurUI(delegate { try { CaptureEcran(U.Fenetre, Path.Combine(captures, "iso-direct-noir.png")); } catch (Exception x) { L("INFO    capture : " + x.Message); } });
                    // Pendant le téléchargement de l'étape 1, « Créer l'ISO » et « Créer la clé » sont grisés (demande du 05/12).
                    U.SurUI(delegate
                    {
                        try
                        {
                            var grises = Boutons(U.Fenetre).Where(b => System.Windows.Automation.AutomationProperties.GetName(b) == global::Tweakium.L.T("ISO en téléchargement…")).ToList();
                            Verifier(grises.Count >= 2 && grises.All(b => !b.IsEnabled), "Pendant le téléchargement de l'étape 1, « Créer l'ISO » et « Créer la clé » sont grisés (" + grises.Count + " boutons)");
                            if (grises.Count > 0) grises[0].BringIntoView();
                        }
                        catch (Exception x) { Verifier(false, "Boutons grisés pendant le téléchargement : " + x.Message); }
                    });
                    Thread.Sleep(2000);
                    U.SurUI(delegate { try { CaptureEcran(U.Fenetre, Path.Combine(captures, "iso-grise-noir.png")); } catch (Exception x) { L("INFO    capture : " + x.Message); } });
                }
            }
            Thread.Sleep(1500);
            string fichier = Path.Combine(dossier, "en-us_windows_11_iot_enterprise_ltsc_2024_x64_dvd_f6b14814.iso");
            Verifier(pret != null && File.Exists(fichier) && File.Exists(fichier + ".sha256.txt"),
                     "ISO IoT LTSC téléchargé par Tweakium sans navigateur ni clic, SHA-256 vérifié, en " + (int)t.Elapsed.TotalMinutes + " min " + t.Elapsed.Seconds + " s ("
                     + (File.Exists(fichier) ? U.Taille(new FileInfo(fichier).Length) : "pas de fichier") + ")");
        }

        static IEnumerable<System.Windows.Controls.Button> Boutons(System.Windows.DependencyObject o)
        {
            if (o == null) yield break;
            var b = o as System.Windows.Controls.Button;
            if (b != null) yield return b;
            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(o); i++)
                foreach (var x in Boutons(System.Windows.Media.VisualTreeHelper.GetChild(o, i))) yield return x;
        }

        // Sections repliables : l'état se retient et se relit (fenetre.txt), puis on remet celui d'avant.
        static void TesterRepli()
        {
            var avant = Repli.Copie();
            try
            {
                string a = Repli.Cle("Nvidia avancé", "Synchro et fréquence"), b = Repli.Cle("Jeu et performances", "Jeu; souris");
                string c = Repli.Cle("Interface", "Apparence");
                Repli.ParDefaut();
                Repli.Mettre(a, true); Repli.Mettre(b, true); Repli.Mettre(c, false);
                string texte = Repli.Texte();
                Repli.ParDefaut();
                Repli.Lire(texte);
                Verifier(Repli.Est(a) && Repli.Est(b) && !Repli.Est(Repli.Cle("Nvidia", "Écrans")), "Sections repliables : état retenu puis relu (" + texte + ")");
                Repli.Mettre(a, false);
                Verifier(!Repli.Est(a) && Repli.Est(b), "Sections repliables : une section se déplie seule");
                // Grandes pages : catégories fermées d'office ; celle qu'on a ouverte le reste d'un lancement à l'autre.
                Verifier(Repli.Est(Repli.Cle(PageExplorateur.Nom, "Menu clic droit"), true) && !Repli.Est(c, true), "Catégories fermées d'office, celle ouverte exprès retenue");
            }
            catch (Exception x) { Verifier(false, "Sections repliables : " + x.Message); }
            finally { Repli.Remettre(avant); }
        }

        // Détection de l'état réel (app\Detection.cs) : chaque réglage doit être lu sur le PC, et « Déjà fait » dès que
        // Windows est réglé ainsi, même sans Tweakium. Tout se joue dans un registre en mémoire : rien n'est écrit.
        static readonly string[] SortesHorsRegistre = { "Alim", "Fonction", "Tache", "Fichier", "Hosts", "Wmi", "Acl", "Processus", "Dns", "Flags", "Souris", "Appx" };
        static Detection.Contexte Simule(RegistreSimule r) { return new Detection.Contexte { Registre = r, Appx = new HashSet<string>(), RamKo = 32L * 1024 * 1024 }; }
        static string Liste(List<string> l) { return l.Count == 0 ? "" : " : " + string.Join(", ", l.Take(25).ToArray()) + (l.Count > 25 ? "…" : ""); }

        static void TesterDetection()
        {
            try
            {
                var tous = Cat.Reglages.Where(t => !t.Masque).ToList();
                var verifiables = tous.Where(t => t.Verifier != null && t.Verifier.Count > 0).ToList();
                var vide = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                // 1. Chaque réglage visible (hors applis et actions définitives) sait comment se lire sur le PC.
                var sansLecture = tous.Where(t => string.IsNullOrEmpty(t.Appx) && !t.Irreversible && !t.NonVerifiable && (t.Verifier == null || t.Verifier.Count == 0)).Select(t => t.Id).ToList();
                Verifier(sansLecture.Count == 0, "Détection : chaque réglage a une lecture de l'état réel (" + verifiables.Count + " lisibles, " + tous.Count(t => t.NonVerifiable) + " actions sans état)" + (sansLecture.Count > 0 ? ", sans lecture" + Liste(sansLecture) : ""));

                // 2. Réglé ainsi (chaque façon possible) -> « Déjà fait » ; réglé autrement -> pas fait.
                var ratesFait = new List<string>(); var ratesAutre = new List<string>();
                foreach (var t in verifiables)
                {
                    foreach (int branche in new[] { 0, 99 })
                    {
                        var r = new RegistreSimule();
                        Detection.Ecrire(t.Verifier, r, true, branche);
                        var c = Simule(r);
                        bool? ok = Detection.Evaluer(t, c);
                        if (ok != true) { ratesFait.Add(t.Id + (branche == 0 ? "" : "(2e façon)") + "=" + (ok == null ? "?" : "non") + (c.Erreurs.Count > 0 ? " [" + c.Erreurs[0] + "]" : "")); break; }
                    }
                    var r2 = new RegistreSimule();
                    Detection.Ecrire(t.Verifier, r2, false, -1);
                    bool? non = Detection.Evaluer(t, Simule(r2));
                    if (non != false) ratesAutre.Add(t.Id + "=" + (non == null ? "?" : "oui"));
                }
                Verifier(ratesFait.Count == 0, "Détection : réglé comme l'outil (ou d'une autre façon reconnue) -> « Déjà fait » pour " + (verifiables.Count - ratesFait.Count) + "/" + verifiables.Count + Liste(ratesFait));
                Verifier(ratesAutre.Count == 0, "Détection : réglé autrement -> pas « Déjà fait » pour " + (verifiables.Count - ratesAutre.Count) + "/" + verifiables.Count + Liste(ratesAutre));

                // 3. Les valeurs et services que l'outil écrit lui-même suffisent à le voir « Déjà fait » (scripts compris),
                //    et un registre vide ne montre « Déjà fait » que pour ce qui consiste à supprimer quelque chose.
                var ratesOutil = new List<string>(); int nOutil = 0;
                foreach (var t in verifiables.Where(x => string.IsNullOrEmpty(x.Appx) && (x.Registre.Count > 0 || x.Services.Count > 0)))
                {
                    var r = new RegistreSimule();
                    foreach (string k in SortesHorsRegistre) r.Sortes[k] = true;
                    foreach (var o in t.Registre)
                    {
                        if (string.Equals(o.Type, "Supprimer", StringComparison.OrdinalIgnoreCase)) r.Supprimer(o.Chemin, o.Nom);
                        else EcrireOp(r, o);
                    }
                    foreach (var sv in t.Services) r.Ecrire(Detection.CleServices + sv.Nom, "Start", sv.Start, Microsoft.Win32.RegistryValueKind.DWord);
                    nOutil++;
                    string st = Statuts.Calculer(t, vide, Simule(r));
                    if (st != "Déjà en place") ratesOutil.Add(t.Id + "=" + (st ?? "?"));
                }
                Verifier(ratesOutil.Count == 0, "Détection : valeurs écrites par l'outil -> « Déjà fait » pour " + (nOutil - ratesOutil.Count) + "/" + nOutil + Liste(ratesOutil));

                // 4. Cas précis.
                Reglage a;
                if (Cat.ParId.TryGetValue("AccelSouris", out a))
                {
                    const string m = @"HKCU:\Control Panel\Mouse";
                    Func<string, string, string, int, bool?> souris = delegate (string v, string s1, string s2, int direct)
                    {
                        var r = new RegistreSimule { Souris = direct };
                        r.Ecrire(m, "MouseSpeed", v, Microsoft.Win32.RegistryValueKind.String);
                        r.Ecrire(m, "MouseThreshold1", s1, Microsoft.Win32.RegistryValueKind.String);
                        r.Ecrire(m, "MouseThreshold2", s2, Microsoft.Win32.RegistryValueKind.String);
                        return Detection.Evaluer(a, Simule(r));
                    };
                    Verifier(souris("0", "0", "0", 1) == true, "Souris : case « Améliorer la précision du pointeur » décochée dans Windows (0, 0, 0) -> « Déjà fait »");
                    Verifier(souris("0", "6", "10", 1) == true, "Souris : MouseSpeed = 0 seul (autres outils) -> « Déjà fait »");
                    Verifier(souris("1", "6", "10", 1) == false, "Souris : réglage de base de Windows (1, 6, 10) -> pas fait");
                    Verifier(souris("1", "6", "10", 0) == true, "Souris : accélération coupée en direct (logiciel de souris) -> « Déjà fait »");
                    var rd = new RegistreSimule { Souris = 1 };
                    rd.Ecrire(m, "MouseSpeed", 0, Microsoft.Win32.RegistryValueKind.DWord);
                    Verifier(Detection.Evaluer(a, Simule(rd)) == true, "Souris : MouseSpeed écrit en DWORD par un autre outil -> « Déjà fait »");
                    Verifier(Statuts.Calculer(a, vide, Simule(new RegistreSimule { Souris = 0 })) == "Déjà en place", "Souris : la ligne affiche « Déjà actif » dès le premier lancement");
                }
                else Verifier(false, "Détection : réglage AccelSouris introuvable");

                var rs = new RegistreSimule();
                var cs = Simule(rs);
                rs.Ecrire(Detection.CleServices + "TestSvc", "Start", 4, Microsoft.Win32.RegistryValueKind.DWord);
                Verifier(Detection.Service("TestSvc", 3, true, cs) == true, "Service : voulu Manuel, trouvé Désactivé -> « Déjà fait »");
                Verifier(Detection.Service("TestSvc", 4, true, cs) == true, "Service : voulu Désactivé, trouvé Désactivé -> « Déjà fait »");
                rs.Ecrire(Detection.CleServices + "TestSvc", "Start", 3, Microsoft.Win32.RegistryValueKind.DWord);
                Verifier(Detection.Service("TestSvc", 4, true, cs) == false, "Service : voulu Désactivé, trouvé Manuel -> pas fait");
                Verifier(Detection.Service("Absent", 4, true, cs) == true && Detection.Service("Absent", 2, false, cs) == false, "Service : absent de ce Windows -> rien à couper, mais pas « installé »");

                Verifier(Detection.Egale(0, Microsoft.Win32.RegistryValueKind.DWord, "0") && Detection.Egale("0", Microsoft.Win32.RegistryValueKind.String, "0")
                         && Detection.Egale(-1, Microsoft.Win32.RegistryValueKind.DWord, "0xFFFFFFFF") && !Detection.Egale(1, Microsoft.Win32.RegistryValueKind.DWord, "0"),
                         "Registre : même valeur en DWORD ou en texte, nombres sans signe");

                // Effets visuels : « Ajuster afin d'obtenir les meilleures performances » choisi dans Windows (ce qu'il écrit), puis
                // « Laisser Windows choisir » (tout actif) : chaque case est lue à part, bit par bit pour UserPreferencesMask.
                {
                    const string bureau = @"HKCU:\Control Panel\Desktop", avance = @"HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", dwm = @"HKCU:\Software\Microsoft\Windows\DWM";
                    Func<bool, RegistreSimule> windows = delegate (bool perf)
                    {
                        var r = new RegistreSimule();
                        r.Ecrire(bureau, "UserPreferencesMask", perf ? new byte[] { 0x90, 0x12, 0x03, 0x80, 0x10, 0, 0, 0 } : new byte[] { 0x9E, 0x3E, 0x07, 0x80, 0x12, 0, 0, 0 }, Microsoft.Win32.RegistryValueKind.Binary);
                        r.Ecrire(bureau, "DragFullWindows", perf ? "0" : "1", Microsoft.Win32.RegistryValueKind.String);
                        r.Ecrire(bureau + @"\WindowMetrics", "MinAnimate", perf ? "0" : "1", Microsoft.Win32.RegistryValueKind.String);
                        r.Ecrire(bureau, "FontSmoothing", "2", Microsoft.Win32.RegistryValueKind.String);
                        foreach (string n in new[] { "ListviewAlphaSelect", "ListviewShadow", "TaskbarAnimations" }) r.Ecrire(avance, n, perf ? 0 : 1, Microsoft.Win32.RegistryValueKind.DWord);
                        r.Ecrire(avance, "IconsOnly", 0, Microsoft.Win32.RegistryValueKind.DWord);
                        r.Ecrire(dwm, "EnableAeroPeek", perf ? 0 : 1, Microsoft.Win32.RegistryValueKind.DWord);
                        r.Ecrire(dwm, "AlwaysHibernateThumbnails", 0, Microsoft.Win32.RegistryValueKind.DWord);
                        return r;
                    };
                    var perfs = Cat.Reglages.Where(t => t.Performances).ToList();
                    var ratesPerf = perfs.Where(t => Detection.Evaluer(t, Simule(windows(true))) != true).Select(t => t.Id).ToList();
                    var ratesBase = perfs.Where(t => Detection.Evaluer(t, Simule(windows(false))) != false).Select(t => t.Id).ToList();
                    Reglage lissage, miniatures;
                    bool gardes = Cat.ParId.TryGetValue("EV_LissagePolices", out lissage) && Cat.ParId.TryGetValue("EXP_IconesSeules", out miniatures)
                                  && Detection.Evaluer(lissage, Simule(windows(true))) == false && Detection.Evaluer(miniatures, Simule(windows(true))) == false;
                    Verifier(perfs.Count == 14 && ratesPerf.Count == 0 && ratesBase.Count == 0 && gardes,
                             "Effets visuels : « meilleures performances » de Windows -> les " + perfs.Count + " cases « Déjà fait », lissage et miniatures gardés ; Windows de base -> aucune"
                             + Liste(ratesPerf) + Liste(ratesBase));
                }
                if (Cat.ParId.TryGetValue("WU_WPFTweaksTeredo", out a))
                {
                    var r = new RegistreSimule();
                    r.Ecrire(@"HKLM:\SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters", "DisabledComponents", 255, Microsoft.Win32.RegistryValueKind.DWord);
                    Verifier(Detection.Evaluer(a, Simule(r)) == true, "Teredo : coupé avec tout IPv6 (DisabledComponents = 255) -> « Déjà fait »");
                    r.Ecrire(@"HKLM:\SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters", "DisabledComponents", 32, Microsoft.Win32.RegistryValueKind.DWord);
                    Verifier(Detection.Evaluer(a, Simule(r)) == false, "Teredo : IPv4 préféré seulement (32) -> pas fait");
                }
                if (Cat.ParId.TryGetValue("Hibernation", out a))
                {
                    var r = new RegistreSimule();
                    r.Sortes["Fichier"] = false;   // hiberfil.sys présent
                    r.Ecrire(@"HKLM:\SYSTEM\CurrentControlSet\Control\Power", "HibernateEnabled", 0, Microsoft.Win32.RegistryValueKind.DWord);
                    Verifier(Detection.Evaluer(a, Simule(r)) == true, "Veille prolongée coupée par powercfg (HibernateEnabled = 0) -> « Déjà fait »");
                    r.Ecrire(@"HKLM:\SYSTEM\CurrentControlSet\Control\Power", "HibernateEnabled", 1, Microsoft.Win32.RegistryValueKind.DWord);
                    Verifier(Detection.Evaluer(a, Simule(r)) == false, "Veille prolongée active -> pas fait");
                }
                var rv = new RegistreSimule();
                Verifier(Statuts.Calculer(verifiables[0], new HashSet<string>(new[] { verifiables[0].Id }, StringComparer.OrdinalIgnoreCase), Simule(rv)) == "Appliqué", "Fait par Tweakium : reste « Fait par l'outil »");

                // 5. Sur ce PC, pour de vrai : aucune lecture ne doit échouer, et le tout reste rapide.
                var reel = new Detection.Contexte { Appx = Statuts.Appx, Attendre = true };
                var sw = System.Diagnostics.Stopwatch.StartNew();
                int oui = 0, non2 = 0, inconnu = 0;
                var dejaFaits = new List<string>();
                foreach (var t in verifiables)
                {
                    bool? x = Detection.Evaluer(t, reel);
                    if (x == true) { oui++; dejaFaits.Add(t.Id); } else if (x == false) non2++; else inconnu++;
                }
                long ms = sw.ElapsedMilliseconds;
                L("INFO    Détection sur ce PC : " + oui + " déjà faits, " + non2 + " pas faits, " + inconnu + " inconnus, en " + ms + " ms ; lectures : " + string.Join(", ", reel.Comptes.OrderByDescending(kv => kv.Value).Select(kv => kv.Key + " " + kv.Value).ToArray()));
                L("INFO    Déjà faits sur ce PC" + Liste(dejaFaits));
                Verifier(reel.Erreurs.Count == 0, "Détection sur ce PC : aucune lecture en erreur" + (reel.Erreurs.Count > 0 ? " (" + reel.Erreurs.Count + ") : " + string.Join(" | ", reel.Erreurs.Take(15).ToArray()) : ""));
                Verifier(ms < 5000, "Détection sur ce PC : " + ms + " ms pour " + verifiables.Count + " réglages");
            }
            catch (Exception x) { Verifier(false, "Détection : " + x); }
        }

        static void EcrirePourTest(RegistreSimule r, string chemin, string nom, object valeur, string type)
        {
            var l = new List<object>();
            var v = new Dictionary<string, object> { { "Chemin", chemin }, { "Nom", nom }, { "Valeur", valeur }, { "Type", type } };
            l.Add(v);
            Detection.Ecrire(l, r, true, -1);
        }
        static void EcrireOp(RegistreSimule r, OpRegistre o) { EcrirePourTest(r, o.Chemin, o.Nom, o.Valeur, o.Type); }

        // Page Carte réseau : cartes trouvées, réglages du pilote lus, chaque ligne lue. En simulation, chaque ligne
        // possible est aussi « écrite » dans les deux sens (rien n'est écrit pour de vrai, la carte n'est pas relancée).
        static void TesterReseau()
        {
            try
            {
                Reglage ult;
                Verifier(!Cat.ParId.TryGetValue("ULT_CartesReseau", out ult) || ult.Masque,
                    "Carte réseau : « Couper les économies d'énergie de la carte réseau » (Ultimate) repris par la page, masqué ailleurs (une seule ligne)");
                var cartes = Reseau.Lister();
                if (cartes.Count == 0) { L("INFO    Carte réseau : aucune carte Ethernet ou Wi-Fi branchée"); return; }
                foreach (var c in cartes)
                {
                    var ps = Reseau.Params(c);
                    Dictionary<string, string[]> liaisons = null;
                    try { liaisons = Reseau.LireLiaisons(c); } catch (Exception x) { L("INFO    Carte réseau : composants illisibles (" + x.Message + ")"); }
                    var morceaux = new List<string>();
                    int possibles = 0;
                    foreach (var l in Reseau.Lignes)
                    {
                        var e = Reseau.Lire(l, c, ps, liaisons);
                        if (!e.Possible) { morceaux.Add(l.Nom + " = pas disponible"); continue; }
                        possibles++;
                        morceaux.Add(l.Nom + " = " + (e.Actif ? "activé" : "désactivé"));
                        if (Programme.Simulation) { Reseau.Ecrire(l, c, ps, !e.Actif); Reseau.Ecrire(l, c, ps, e.Actif); }
                    }
                    Verifier(ps.Count > 0 && possibles > 0, "Carte réseau « " + c.Nom + " » (" + c.Modele + ", " + c.TexteVitesse + ", pilote " + c.Pilote + ") : "
                        + ps.Count + " réglages du pilote, " + possibles + " lignes possibles, composants " + (liaisons == null ? "non lus" : liaisons.Count + " lus"));
                    L("INFO    Carte réseau « " + c.Nom + " » : " + string.Join(" ; ", morceaux.ToArray()));
                }
            }
            catch (Exception x) { Verifier(false, "Carte réseau : " + x.Message); }
        }

        // Pages Nvidia : lien avec le pilote, profils, écrans, listes de réglages. Lecture seulement, sauf en simulation
        // où un profil de test est créé, réglé, exporté puis supprimé dans la mémoire du pilote (rien n'est enregistré).
        static void TesterNvidia()
        {
            var debut = DateTime.Now;
            if (!Nv.Demarrer()) { L("INFO    Nvidia : pas de pilote Nvidia (" + Nv.Raison + ")"); return; }
            L("OK      Nvidia : " + Nv.NomCarte + ", pilote " + Nv.VersionPilote + " (" + Nv.Branche + "), " + Nv.CheminDll);
            try
            {
                var profils = Nv.Profils();
                Verifier(profils.Count > 100, "Nvidia : " + profils.Count + " profils lus, global « " + Nv.NomProfilGlobal() + " »");
                int tech = profils.Count(p => PageNvidia.Technique(p.Nom));
                Verifier(PageNvidia.Technique("0x0C41:0x0097") && !PageNvidia.Technique("007 Legends") && !PageNvidia.Technique("[Remix] Painkiller"),
                    "Nvidia : " + tech + " profils techniques (« 0x… ») reconnus, cachés dans « Un jeu précis… »");
                var dj = DateTime.Now;
                var jeux = JeuxInstalles.Calculer();
                L("INFO    Nvidia : " + jeux.Count + " jeux installés reconnus en " + (int)(DateTime.Now - dj).TotalMilliseconds + " ms (" + JeuxInstalles.NbDossiers + " dossiers, " + JeuxInstalles.NbExe + " .exe) : "
                    + string.Join(", ", jeux.Select(kv => kv.Key.Trim() + " [" + string.Join(", ", kv.Value.Take(2).ToArray()) + "]").Take(15).ToArray()));
                var g = Nv.Reglages(null);
                L("INFO    Nvidia : " + g.Count + " réglages posés dans le profil global, dont " + g.Count(v => v.ModifieParToi) + " par toi");
                int poses = 0, defaut = 0;
                var inconnues = new List<string>();
                foreach (var l in NvPanneau.Lignes)
                {
                    foreach (uint id in l.Ids) { if (Nv.Lire(null, id) == null) defaut++; else poses++; }
                    var et = NvPanneau.Lire(l, null);
                    if (et.Option < 0) inconnues.Add(l.Nom + " = " + string.Join("/", et.Valeurs.Select(x => "0x" + x.ToString("X")).ToArray()));
                }
                L("OK      Nvidia : " + NvPanneau.Lignes.Count + " lignes du panneau lues (" + poses + " valeurs posées dans le profil global, " + defaut + " par défaut du pilote)");
                if (inconnues.Count > 0) L("INFO    Nvidia : valeur sans nom dans la liste : " + string.Join(" ; ", inconnues.ToArray()));
            }
            catch (Exception x) { Verifier(false, "Nvidia, profils : " + x.Message); }
            try
            {
                // Pilote à jour ? (même question que l'en-tête de la page Nvidia)
                Verifier(PiloteNvidia.Comparer("621.47", "625.10") < 0 && PiloteNvidia.Comparer("625.10", "625.10") == 0 && PiloteNvidia.Comparer("626.02", "625.10") > 0, "Nvidia : comparaison des versions du pilote");
                string dev = PiloteNvidia.Dev(), err;
                var res = dev == null ? null : PiloteNvidia.Demander(dev, PiloteNvidia.Studio, null, out err);
                if (res == null) L("INFO    Nvidia : dernier pilote pas trouvé (carte " + (dev ?? "?") + ")");
                else L("INFO    Nvidia : installé " + Nv.VersionPilote + ", dernier " + res[0] + " (" + res[1] + ") : " + (PiloteNvidia.Comparer(Nv.VersionPilote, res[0]) >= 0 ? "à jour" : "pas à jour"));
            }
            catch (Exception x) { Verifier(false, "Nvidia, dernier pilote : " + x.Message); }
            try
            {
                NvCatalogue.Charger();
                var t = NvCatalogue.Tout;
                Verifier(t.Count > 300 && t.Values.Count(m => m.Csn) >= 100 && t.Values.Count(m => m.Sdk) >= 100,
                    "Nvidia : " + t.Count + " réglages connus (" + t.Values.Count(m => m.Csn) + " Profile Inspector, " + t.Values.Count(m => m.Sdk) + " SDK, " + t.Values.Count(m => m.Pilote) + " pilote, " + t.Values.Count(m => m.Nom != m.Anglais) + " en français)");
            }
            catch (Exception x) { Verifier(false, "Nvidia, listes de réglages : " + x.Message); }
            try
            {
                var ecrans = Ecrans.Lister();
                Verifier(ecrans.Count > 0, "Nvidia : " + ecrans.Count + " écran(s) : " + string.Join(" ; ", ecrans.Select(e => e.Nom + " " + e.Largeur + "×" + e.Hauteur + " " + e.Frequence + " Hz").ToArray()));
                foreach (var e in ecrans)
                {
                    uint id = Nv.IdEcran(e.NomGdi);
                    if (id == 0) { L("INFO    Nvidia : " + e.Nom + " n'est pas sur la carte Nvidia"); continue; }
                    var c = Nv.LireCouleur(id);
                    var vrr = Nv.Vrr(id);
                    var vib = Nv.LireVibrance(e.NomGdi);
                    var te = Nv.LireTeinte(e.NomGdi);
                    var perso = Nv.ResolutionsPerso(id);
                    L("OK      Nvidia, " + e.Nom + " : modes " + Ecrans.Modes(e.NomGdi).Count + ", couleurs " + (c == null ? "illisibles" : "format " + c.Format + " plage " + c.Plage + " bpc " + c.Bpc)
                      + ", mise à l'échelle " + Nv.LireMiseAEchelle(id) + ", G-SYNC " + (vrr == null ? "?" : string.Join("/", vrr.Select(b => b ? "1" : "0").ToArray()))
                      + ", vibrance " + (vib == null ? "non" : vib[0] + " (" + vib[1] + "-" + vib[2] + ")") + ", teinte " + (te == null ? "non" : te[0].ToString())
                      + ", " + perso.Count + " résolution(s) perso");
                }
            }
            catch (Exception x) { Verifier(false, "Nvidia, écrans : " + x.Message); }
            if (Programme.Simulation)
            {
                const string nom = "Tweakium auto-test";
                string f = Path.Combine(Path.GetTempPath(), "tweakium-test.nip");
                try
                {
                    if (Nv.ProfilExiste(nom)) Nv.SupprimerProfil(nom);
                    Nv.CreerProfil(nom);
                    Nv.AjouterAppli(nom, "tweakium-auto-test.exe");
                    Nv.Ecrire(nom, 0x1057EB71, 1);
                    var v = Nv.Lire(nom, 0x1057EB71);
                    Verifier(v != null && v.Lieu == 0 && v.Dword == 1 && v.ModifieParToi, "Nvidia (simulation) : réglage écrit et relu dans un profil de test");
                    Verifier(Nv.ProfilDe("tweakium-auto-test.exe") == nom, "Nvidia (simulation) : programme rattaché au profil de test");
                    int n = Nv.ExporterNip(new[] { nom }, f, false);
                    Nv.SupprimerProfil(nom);
                    string r = Nv.ImporterNip(f);
                    var v2 = Nv.Lire(nom, 0x1057EB71);
                    Verifier(n == 1 && v2 != null && v2.Dword == 1, "Nvidia (simulation) : export puis import .nip (" + n + " réglage, " + r + ")");
                    Nv.SupprimerProfil(nom);
                    var sc = Nv.Scanner(null);
                    L("OK      Nvidia : scan de " + sc.Total + " profils, " + sc.Modifies.Count + " changé(s) ou créé(s) par toi, " + sc.Vues.Count + " réglages avec des valeurs de Nvidia");
                }
                catch (Exception x) { Verifier(false, "Nvidia (simulation) : " + x.Message); }
                finally { try { File.Delete(f); } catch { } }
            }
            L("INFO    Nvidia : tests en " + (int)(DateTime.Now - debut).TotalMilliseconds + " ms");
        }

        // ----- L'interrupteur suit le clic (Statuts.Poser, Direct) -----
        // 1. Un état posé par Tweakium s'affiche tout de suite ; un calcul commencé avant l'écriture ne le défait pas ; le calcul
        //    suivant relit le PC et le remplace. 2. En simulation : éteindre un réglage « Déjà fait » (remis comme Windows de base)
        //    le montre éteint pendant le travail, puis juste après la réponse du moteur, sans attendre la relecture du PC (une à
        //    deux secondes sur certains PC : l'interrupteur revenait sur « Déjà fait » et il fallait recliquer).
        static void TesterInterrupteur(Action fin)
        {
            var debut = DateTime.Now;
            int etape = 0, vus = 0;
            Reglage r = null, d = null;
            Action changes = null;
            var m = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Background);
            m.Interval = TimeSpan.FromMilliseconds(15);
            Action finir = delegate { m.Stop(); if (changes != null) Statuts.Changes -= changes; fin(); };
            m.Tick += delegate
            {
                try
                {
                    if ((DateTime.Now - debut).TotalSeconds > 90) { Verifier(false, "interrupteur qui suit le clic : pas fini en 90 s (étape " + etape + ")"); finir(); return; }
                    if (etape == 0)
                    {
                        if (Statuts.ParId.Count == 0 || Statuts.Calcul || Statuts.Appx == null) return;
                        r = Cat.Reglages.FirstOrDefault(x => string.IsNullOrEmpty(x.Appx) && !Etat.Contient(x.Id) && Statuts.De(x.Id) != null);
                        if (r == null) { L("INFO    interrupteur qui suit le clic : aucun réglage à essayer"); finir(); return; }
                        changes = delegate
                        {
                            vus++;
                            if (vus == 1)
                            {
                                Verifier(Statuts.De(r.Id) == "Essai", "calcul commencé avant l'écriture : l'état posé par Tweakium reste (« " + Statuts.De(r.Id) + " »)");
                                Statuts.Rafraichir();   // commence après l'écriture : relit le PC
                            }
                            else if (vus == 2)
                            {
                                string s = Statuts.De(r.Id);
                                Verifier(s != null && s != "Essai", "calcul suivant : l'état relu sur le PC remplace l'état posé (« " + s + " »)");
                                etape = 2;
                            }
                        };
                        Statuts.Rafraichir();
                        Statuts.Poser(new[] { r.Id }, "Essai");
                        Verifier(Statuts.De(r.Id) == "Essai", "état posé par Tweakium affiché tout de suite (" + r.Id + ")");
                        Statuts.Changes += changes;
                        etape = 1;
                        return;
                    }
                    if (etape == 2)
                    {
                        if (!Programme.Simulation) { finir(); return; }
                        if (Statuts.Calcul) return;
                        d = Cat.Reglages.FirstOrDefault(x => !x.Masque && string.IsNullOrEmpty(x.Appx) && Materiel.Visible(x) && !Direct.EnCours.Contains(x.Id) && Direct.ModeRetour(x) == "Défaut");
                        if (d == null) { L("INFO    interrupteur qui suit le clic : aucun réglage « Déjà fait » à remettre comme Windows de base sur cette machine"); finir(); return; }
                        bool avant = Direct.Allume(d);
                        Direct.Basculer(d, false, Coul.Sous);
                        Verifier(avant && Direct.EnCours.Contains(d.Id) && !Direct.Allume(d), "clic sur « " + d.Nom + " » (Déjà fait) : l'interrupteur s'éteint tout de suite, pendant que Tweakium s'en occupe");
                        etape = 3;
                        return;
                    }
                    if (etape == 3)
                    {
                        if (Direct.EnCours.Contains(d.Id)) return;
                        string s = Statuts.De(d.Id);
                        Verifier(!Direct.Allume(d) && s == "Non appliqué", "juste après « remis comme Windows de base » : l'interrupteur reste éteint, sans attendre la relecture du PC (« " + s + " »)");
                        finir();
                    }
                }
                catch (Exception x) { Verifier(false, "interrupteur qui suit le clic : " + x.Message); finir(); }
            };
            m.Start();
        }

        public static void Lancer(FenetrePrincipale f)
        {
            if (string.IsNullOrEmpty(Fichier)) return;
            L("Tweakium " + Programme.Version + (Programme.Simulation ? " (simulation)" : "") + ", test démarré");
            L("Dossier Téléchargements : " + Telechargements.DossierTelechargements);
            var sortie = new List<string>();
            var questions = new List<string>();
            Silencieux.RepondreAuto = delegate (string titre, string question, List<string> contexte)
            {
                lock (questions) questions.Add(question + " | contexte : " + string.Join(" / ", contexte.ToArray()));
                return "2";
            };
            int fini = 0;
            // 1. Script sans fenêtre, lancé directement.
            Silencieux.Lancer("Auto-test", CodeTest, null, delegate (string l) { lock (sortie) sortie.Add(l); }, delegate (int code)
            {
                List<string> s;
                lock (sortie) s = new List<string>(sortie);
                L("Sortie du script (" + s.Count + " ligne(s)) : " + string.Join(" ‖ ", s.ToArray()));
                Verifier(code == 3, "code de sortie 3 (reçu " + code + ")");
                Verifier(s.Contains("vert") && s.Contains("jaune"), "Write-Host passe par le journal");
                Verifier(s.Contains("tube-1") && s.Contains("tube-2"), "Write-Host reçoit aussi ce qu'on lui passe par | (une ligne par objet)");
                Verifier(s.Any(x => x.Contains("éèàçù")), "accents conservés");
                Verifier(s.Any(x => x.Contains("sortie-de-cmd")), "sortie d'un programme externe (cmd)");
                Verifier(s.Any(x => x.Contains("erreur-de-test")), "Write-Error passe par le journal");
                Verifier(s.Contains("reponse=2"), "Read-Host répondu par Tweakium");
                Verifier(s.Contains("objet-de-sortie"), "Write-Output passe par le journal");
                lock (questions) Verifier(questions.Count == 1, "une question posée : " + string.Join(" ; ", questions.ToArray()));
                var op = Progression.De("Auto-test");
                Verifier(op != null && op.Etape == "etape-test" && op.Total == 2097152 && op.Etat == 2,
                         "Write-Progress d'un script donne sa barre de progression (" + (op == null ? "aucune" : op.Etape + ", " + op.Fait + "/" + op.Total + ", état " + op.Etat) + ")");
                Interlocked.Increment(ref fini);
            });
            // 2. Même chose en passant par le moteur PowerShell (comme les actions de la page Outils).
            bool moteurVu = false;
            Action<string, int> surFin = null;
            surFin = delegate (string titre, int code)
            {
                if (titre != "Auto-test moteur") return;
                moteurVu = true;
                Verifier(code == 0, "script lancé par le moteur, sans fenêtre (code " + code + ")");
                Silencieux.Fini -= surFin;
                Interlocked.Increment(ref fini);
            };
            Silencieux.Fini += surFin;
            Moteur.Appeler("Start-FenetrePowerShell", Moteur.P("Titre", "Auto-test moteur", "Code", "Write-Host 'moteur-ok' -ForegroundColor Green", "Toujours", true));

            // 1 ter. Page Pilotes : dates qui ne disent pas l'âge du pilote, et pilotes de Windows Update plus anciens que ceux
            // installés (cas réel : chipset Intel 10.1.11.3 daté du 18/07/1968 ; Windows Update propose 10.1.1.38, daté de 2016).
            {
                var d16 = new DateTime(2016, 10, 3);
                Func<string, string, string, List<PagePilotes.PiloteInstalle>> inst = delegate (string four, string version, string date)
                {
                    return new List<PagePilotes.PiloteInstalle> { new PagePilotes.PiloteInstalle { Fournisseur = four, Version = version, Date = date == null ? (DateTime?)null : DateTime.ParseExact(date, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) } };
                };
                Verifier(!PagePilotes.DateUtile(new DateTime(1968, 7, 18), "INTEL") && !PagePilotes.DateUtile(new DateTime(1970, 1, 1), "Intel") && !PagePilotes.DateUtile(new DateTime(2006, 6, 21), "Microsoft")
                         && PagePilotes.DateUtile(new DateTime(2006, 6, 21), "Realtek") && PagePilotes.DateUtile(d16, "Intel") && !PagePilotes.DateUtile(null, "Intel"),
                         "Pilotes : dates symboliques (18/07/1968, 01/01/1970, 21/06/2006 des pilotes de Windows) pas affichées");
                var dw = PagePilotes.DateWmi("19680718000000.******+000");
                Verifier(dw.HasValue && dw.Value == new DateTime(1968, 7, 18) && PagePilotes.DateWmi("") == null, "Pilotes : date WMI lue sans décalage horaire");
                Verifier(PagePilotes.VersionTitre("INTEL - System - 10/3/2016 12:00:00 AM - 10.1.1.38") == "10.1.1.38"
                         && PagePilotes.VersionTitre("Intel - Other hardware - Intel(R) 200 Series Chipset Family LPC Controller - A2C9") == null, "Pilotes : version lue dans le titre Windows Update");
                Verifier(PagePilotes.PlusAncien("INTEL - System - 10/3/2016 12:00:00 AM - 10.1.1.38", "INTEL", d16, inst("INTEL", "10.1.11.3", "1968-07-18")), "Pilotes : Intel 10.1.1.38 (2016) plus ancien que le 10.1.11.3 installé (1968)");
                Verifier(PagePilotes.PlusAncien("Intel - Other hardware - Intel(R) 200 Series Chipset Family LPC Controller - A2C9", "Intel", d16, inst("INTEL", "10.1.11.3", "1968-07-18")), "Pilotes : Intel de 2016 sans version plus ancien qu'un Intel daté de 1968");
                Verifier(!PagePilotes.PlusAncien("INTEL - System - 10/3/2016 12:00:00 AM - 10.1.1.38", "INTEL", d16, inst("INTEL", "10.1.0.5", "1968-07-18")), "Pilotes : version plus récente gardée");
                Verifier(!PagePilotes.PlusAncien("Intel - Other hardware - Gaussian Mixture Model - 1911", "Intel", new DateTime(1970, 1, 1), inst("", "", null)), "Pilotes : appareil sans pilote, paquet gardé");
                Verifier(!PagePilotes.PlusAncien("ASMedia Technology Inc - USB - 8/29/2016 12:00:00 AM - 1.16.38.1", "ASMedia Technology Inc", new DateTime(2016, 8, 29), inst("Microsoft", "10.0.26100.9974", "2026-08-11")), "Pilotes : pilote de marque à la place de celui de Windows gardé, comme avant");
                Verifier(!PagePilotes.PlusAncien("Realtek - MEDIA - 6.0.9600.1", "Realtek", new DateTime(2025, 3, 1), inst("Realtek Semiconductor Corp.", "6.0.9500.1", "2024-01-10")), "Pilotes : version plus récente du même fabricant gardée");
                Verifier(PagePilotes.PlusAncien("Realtek - Audio", "Realtek", new DateTime(2023, 3, 1), inst("Realtek Semiconductor Corp.", "6.0.9500.1", "2024-01-10")), "Pilotes : même fabricant, date plus ancienne : pas une mise à jour");
                Verifier(!PagePilotes.PlusAncien("Intel - System", "Intel", d16, new List<PagePilotes.PiloteInstalle>()), "Pilotes : pilote installé pas lu, paquet gardé");
            }

            // 1 bis. Catalogue sain : identifiants uniques, titres et textes présents, niveaux valides, aucun réglage
            // rangé par défaut (une source mal lue finissait dans une rubrique « Divers » vide de sens).
            {
                var visibles = Cat.Reglages.Where(t => !t.Masque).ToList();
                var doublons = Cat.Reglages.GroupBy(t => t.Id, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
                Verifier(doublons.Count == 0, "identifiants uniques" + (doublons.Count > 0 ? " (en double : " + string.Join(", ", doublons.Take(8).ToArray()) + ")" : ""));
                var titres = visibles.Where(t => (t.Nom ?? "").Trim().Length < 6 || t.Nom.TrimEnd().EndsWith(":")).Select(t => t.Id).ToList();
                Verifier(titres.Count == 0, "titres complets" + (titres.Count > 0 ? " (" + string.Join(", ", titres.Take(8).ToArray()) + ")" : ""));
                var vides = visibles.Where(t => TextesSimples.Ligne(t).Trim().Length < 15).Select(t => t.Id).ToList();
                Verifier(vides.Count == 0, "descriptions présentes" + (vides.Count > 0 ? " (" + string.Join(", ", vides.Take(8).ToArray()) + ")" : ""));
                // Les sources ne s'affichent que dans Crédits : aucun titre ne doit en citer une (« Ultimate Performance » est le nom anglais du plan Windows, pas la source).
                var sources = new[] { "WinUtil", "CAPET", "Winaero", "Ultimate", "ThisIsWin11", "WindowsSpyBlocker", "Win11Debloat", "(version " };
                var cites = visibles.Where(t => sources.Any(x => (t.Nom ?? "").Replace("Ultimate Performance", "").IndexOf(x, StringComparison.OrdinalIgnoreCase) >= 0)).Select(t => t.Id).ToList();
                Verifier(cites.Count == 0, "aucune source dans les titres" + (cites.Count > 0 ? " (" + cites.Count + " : " + string.Join(", ", cites.Take(8).ToArray()) + ")" : ""));
                var divers = visibles.Where(t => t.Section == "Divers").Select(t => t.Id).ToList();
                Verifier(divers.Count == 0, "aucun réglage dans « Divers »" + (divers.Count > 0 ? " (" + divers.Count + " : " + string.Join(", ", divers.Take(8).ToArray()) + ")" : ""));
                // Une seule ligne par chose : un service n'est coupé que par une seule ligne visible dans toute l'appli.
                var parService = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
                foreach (var t in visibles)
                    foreach (var s in t.Services)
                    {
                        List<string> l;
                        if (!parService.TryGetValue(s.Nom, out l)) { l = new List<string>(); parService[s.Nom] = l; }
                        l.Add(t.Id);
                    }
                var deux = parService.Where(kv => kv.Value.Count > 1).Select(kv => kv.Key + " (" + string.Join(", ", kv.Value.ToArray()) + ")").ToList();
                Verifier(deux.Count == 0, "une seule ligne par service" + (deux.Count > 0 ? " (en double : " + string.Join(" ; ", deux.Take(8).ToArray()) + ")" : ""));
                var simples = visibles.Count(t => !string.IsNullOrEmpty(t.Ligne));
                L("Textes simples : " + simples + " réglage(s) sur " + visibles.Count + " ; sans : " + string.Join(", ", visibles.Where(t => string.IsNullOrEmpty(t.Ligne)).Select(t => t.Id).Take(40).ToArray()));
                // Une phrase courte (une ligne) sous chaque nom : le texte complet est dans « Détails ».
                var sansCourt = visibles.Where(t => string.IsNullOrEmpty(t.Court)).Select(t => t.Id).ToList();
                Verifier(sansCourt.Count == 0, "phrase courte sous chaque réglage (" + (visibles.Count - sansCourt.Count) + " sur " + visibles.Count + (sansCourt.Count > 0 ? " ; sans : " + string.Join(", ", sansCourt.Take(12).ToArray()) : "") + ")");
                var longues = visibles.Where(t => (t.Court ?? "").Length > 70).Select(t => t.Id + " (" + t.Court.Length + ")").ToList();
                if (longues.Count > 0) L("INFO    phrases courtes de plus de 70 caractères : " + string.Join(", ", longues.Take(20).ToArray()));
                var gardesSans = Cat.AGarder.Where(x => string.IsNullOrEmpty(x.Court)).Select(x => x.Nom).ToList();
                Verifier(gardesSans.Count == 0, "phrase courte sous chaque service à garder" + (gardesSans.Count > 0 ? " (sans : " + string.Join(", ", gardesSans.ToArray()) + ")" : ""));
                var reseauSans = Reseau.Lignes.Where(x => string.IsNullOrEmpty(x.Court) || x.Court.Length > 70).Select(x => x.Nom).ToList();
                Verifier(reseauSans.Count == 0, "phrase courte sous chaque réglage de la carte réseau" + (reseauSans.Count > 0 ? " (sans ou trop longue : " + string.Join(", ", reseauSans.ToArray()) + ")" : ""));
                var sectionsSans = Cat.Themes.Where(th => !th.Repliable).SelectMany(th => th.Sections.Where(x => string.IsNullOrEmpty(x.Phrase) && Cat.DePage(th.Nom).Any(t => t.Section == x.Nom)).Select(x => th.Nom + "|" + x.Nom)).ToList();
                Verifier(sectionsSans.Count == 0, "phrase sous chaque catégorie" + (sectionsSans.Count > 0 ? " (sans : " + string.Join(", ", sectionsSans.ToArray()) + ")" : ""));
                // Page Explorateur Windows : tout ce qui touche à l'Explorateur y est regroupé, et nulle part ailleurs.
                var explo = Cat.DePage(PageExplorateur.Nom).ToList();
                var attendus = new[] { "WA_OuvrirCePC", "WA_MasquerAccueil", "WA_MasquerGalerie", "W11D_Objets3D", "WA_PubsExplorateur", "Extensions", "CAP_MenuClassique", "WA_MenuAlimentation", "EXP_Compact", "EXP_NouveauAllege" };
                var manquent = attendus.Where(id => !explo.Any(t => t.Id == id)).ToList();
                // Sauf « Icônes au lieu des miniatures » : c'est une des cases « Effets visuels » de Windows (page Interface).
                var ailleurs = visibles.Where(t => t.Theme != PageExplorateur.Nom && t.Id != "EXP_IconesSeules" && (t.Id.StartsWith("EXP_") || t.Id.StartsWith("WA_Volet") || t.Id.StartsWith("WA_Menu") || t.Id.StartsWith("WA_Retirer") || t.Id.StartsWith("WA_Masquer"))).Select(t => t.Id).ToList();
                Verifier(explo.Count >= 50 && manquent.Count == 0 && ailleurs.Count == 0, "page Explorateur Windows : " + explo.Count + " réglages en " + explo.Select(t => t.Section).Distinct().Count() + " catégories"
                    + (manquent.Count > 0 ? " ; manquent : " + string.Join(", ", manquent.ToArray()) : "") + (ailleurs.Count > 0 ? " ; ailleurs : " + string.Join(", ", ailleurs.ToArray()) : ""));
            }
            // 1 ter quater. Page Interface, catégorie « Effets visuels » : les 17 cases de Windows, une ligne chacune ; l'ancien
            // réglage qui faisait tout d'un coup est masqué ; le profil Minimal coupe les effets mais garde lissage et miniatures.
            {
                var cases = new[] { "EV_Peek", "EXP_IconesSeules", "EV_OmbrePointeur", "EV_ContenuDeplacement", "EV_SelectionTranslucide", "EV_ListesDeroulantes",
                                    "EV_OmbreFenetres", "EV_AnimBarre", "EV_AnimControles", "EV_AnimFenetres", "EV_GarderMiniatures", "EV_DefilementListes",
                                    "EV_FonduClic", "EV_AnimInfobulles", "EV_AnimMenus", "EV_LissagePolices", "EV_OmbreIcones" };
                var ev = Cat.DePage(PageInterface.Nom).Where(t => t.Section == PageInterface.SectionEffets).ToList();
                var absentes = cases.Where(id => !ev.Any(t => t.Id == id)).ToList();
                Reglage ancien;
                bool masque = !Cat.ParId.TryGetValue("WU_WPFTweaksDisplay", out ancien) || ancien.Masque;
                var minimal = Cat.Profils.FirstOrDefault(x => x.Nom == "Minimal");
                var perf = Cat.Reglages.Where(t => t.Performances).Select(t => t.Id).ToList();
                bool profil = minimal != null && perf.All(id => minimal.Reglages.Contains(id)) && !minimal.Reglages.Contains("EV_LissagePolices") && !minimal.Reglages.Contains("EXP_IconesSeules")
                              && !Cat.Profils.Any(x => x.Reglages.Contains("EV_LissagePolices") || x.Reglages.Contains("EXP_IconesSeules") || x.Reglages.Contains("WU_WPFTweaksDisplay"));
                bool auChoix = ev.All(t => t.AuChoix);
                var sansDefaut = ev.Where(t => t.Id.StartsWith("EV_") && t.Registre.Count == 0 && !t.DefautScript).Select(t => t.Id).ToList();
                Verifier(absentes.Count == 0 && masque && profil && auChoix && sansDefaut.Count == 0,
                         "page Interface, Effets visuels : " + ev.Count + " lignes (17 cases de Windows" + (absentes.Count > 0 ? ", manquent : " + string.Join(", ", absentes.ToArray()) : "") + ")"
                         + (masque ? "" : " ; l'ancien « tout d'un coup » est encore visible") + (profil ? "" : " ; profils : lissage ou miniatures coupés, ou effets absents de Minimal")
                         + (auChoix ? "" : " ; pas tous « au choix »") + (sansDefaut.Count > 0 ? " ; sans retour à Windows de base : " + string.Join(", ", sansDefaut.ToArray()) : ""));
            }
            // 1 ter bis. Réglages rendus inutiles par un autre : chaque identifiant existe.
            {
                var inconnus = Cat.Inutiles.SelectMany(kv => new[] { kv.Key }.Concat(kv.Value.Si))
                                  .Where(id => !Cat.ParId.ContainsKey(id) && !Cat.Doublons.ContainsKey(id)).Distinct().ToList();
                Verifier(Cat.Inutiles.Count >= 7 && inconnus.Count == 0 && Cat.Inutiles.Values.All(i => i.Si.Count > 0 && !string.IsNullOrEmpty(i.Note)),
                         "réglages rendus inutiles par un autre : " + Cat.Inutiles.Count + (inconnus.Count > 0 ? " ; inconnus : " + string.Join(", ", inconnus.ToArray()) : ""));
            }
            // 1 ter. ISO avec ton profil (IsoTweakium.cs) : le script se lit sans erreur, le nouvel ISO est bien nommé.
            foreach (var v in IsoTweakium.Verifications()) Verifier(v.Key, v.Value);
            foreach (var v in ContenuIso.Verifications()) Verifier(v.Key, v.Value);
            foreach (var v in PackLangue.Verifications()) Verifier(v.Key, v.Value);
            foreach (var v in Progression.Verifications()) Verifier(v.Key, v.Value);
            foreach (var v in DemarrageCle.Verifications()) Verifier(v.Key, v.Value);
            foreach (var v in Surveillance.Verifications()) Verifier(v.Key, v.Value);
            foreach (var v in MisesAJourLogiciels.Verifications()) Verifier(v.Key, v.Value);

            // 2 bis. Interrupteur direct, en simulation seulement : allumer un réglage vert puis l'éteindre.
            if (Programme.Simulation)
            {
                var t = Cat.Reglages.FirstOrDefault(x => !x.Masque && x.Niveau == "S" && !x.Irreversible && !x.Console && !x.Script && string.IsNullOrEmpty(x.Appx)
                                                         && x.Registre.Count > 0 && x.Services.Count == 0 && !Etat.Contient(x.Id));
                if (t == null) { L("INFO    interrupteur direct : aucun réglage vert simple trouvé"); Interlocked.Increment(ref fini); }
                else
                {
                    string id = t.Id;
                    Moteur.Appeler("Invoke-MoteurDirect", Moteur.P("Ids", new[] { id }), delegate (List<object> res)
                    {
                        bool marque = res.Any(o => (o as string) == "FAIT:" + id);
                        Verifier(marque && Etat.Contient(id), "interrupteur direct allumé : « " + t.Nom + " » (réponse du moteur : " + string.Join(", ", res.Select(o => o == null ? "null" : o.ToString()).ToArray()) + ")");
                        Moteur.Appeler("Undo-MoteurIds", Moteur.P("Ids", new[] { id }), delegate
                        {
                            Verifier(!Etat.Contient(id), "interrupteur direct éteint : « " + t.Nom + " » remis comme avant");
                            // « Déjà fait » sans trace : éteindre remet le réglage de base de Windows ; appli absente : réinstallation.
                            var appli = Cat.Reglages.FirstOrDefault(x => !string.IsNullOrEmpty(x.Appx) && !x.LotApplis);
                            // Puis : ancien lot éclaté repris par ses lignes, valeurs laissées par une autre ligne (moteur, simulation).
                            Action surveillance = delegate
                            {
                                Moteur.Appeler("Test-MoteurSurveillance", null, delegate (List<object> r4)
                                {
                                    var lignes = r4.Select(o => o as string).Where(x => x != null && x.Length > 3).ToList();
                                    if (lignes.Count == 0) Verifier(false, "surveillance (moteur) : aucune réponse");
                                    foreach (string x in lignes) Verifier(x.StartsWith("OK|"), "surveillance (moteur) : " + x.Substring(3));
                                    Interlocked.Increment(ref fini);
                                }, false);
                            };
                            Moteur.Appeler("Reset-MoteurDefaut", Moteur.P("Ids", new[] { id }), delegate (List<object> r2)
                            {
                                Verifier(r2.Any(o => (o as string) == "FAIT:" + id) && !Etat.Contient(id), "réglage de base de Windows remis (simulation) : « " + t.Nom + " »");
                                if (appli == null) { L("INFO    réinstallation d'appli : aucune appli dans le catalogue"); surveillance(); return; }
                                Moteur.Appeler("Install-MoteurApplis", Moteur.P("Ids", new[] { appli.Id }), delegate (List<object> r3)
                                {
                                    Verifier(r3.Any(o => (o as string) == "FAIT:" + appli.Id), "appli réinstallée (simulation) : « " + appli.Nom + " »");
                                    surveillance();
                                }, true);
                            }, true);
                        }, true);
                    }, true);
                }
            }
            else Interlocked.Increment(ref fini);

            // 2 ter. L'interrupteur suit le clic (état posé tout de suite, pas défait par un calcul plus ancien).
            TesterInterrupteur(delegate { Interlocked.Increment(ref fini); });

            // 3. Liens des ISO (lecture des pages seulement) et lien Microsoft (Fido), en arrière-plan.
            U.Fond(delegate
            {
                foreach (var e in new[] { new[] { "W11", "French" }, new[] { "LTSC", "French" }, new[] { "IOTLTSC", "French" }, new[] { "IOTLTSC", "English" }, new[] { "W10", "French" } })
                {
                    try
                    {
                        string nom, lien = null;
                        lien = Telechargements.LienMassgrave(e[0], Telechargements.CodeLangue(e[1]), out nom);
                        if (nom == null && e[0] == "IOTLTSC" && e[1] != "English") L("INFO    massgrave IOTLTSC " + e[1] + " : n'existe qu'en anglais (Tweakium prend l'anglais et « Créer ton ISO » y ajoute la langue)");
                        else Verifier(nom != null && lien != null, "massgrave " + e[0] + " " + e[1] + " : " + (nom ?? "(pas de nom)") + " -> " + (lien ?? "(pas de lien)"));
                    }
                    catch (Exception x) { Verifier(false, "massgrave " + e[0] + " " + e[1] + " : " + x.Message); }
                }
                try
                {
                    string url = Telechargements.LienMicrosoft("11", "French");
                    // Microsoft refuse parfois ces demandes : noté, sans compter comme un échec de Tweakium.
                    L((url != null ? "OK      " : "INFO    ") + "Microsoft (Fido) Windows 11 French : " + (url != null ? new Uri(url).Host + " (" + url.Length + " caractères)" : "pas de lien (refus de Microsoft ?)"));
                }
                catch (Exception x) { L("INFO    Microsoft (Fido) : " + x.Message); }
                TesterNvidia();
                TesterDetection();
                foreach (var v in Nettoyage.Verifications()) Verifier(v.Key, v.Value);
                foreach (var v in Nouveautes.Verifications()) Verifier(v.Key, v.Value);
                TesterNouveautes();
                TesterRepli();
                TesterReseau();
                TypesLogiciels.AutoTest(Verifier, delegate (string texteTypes) { L(texteTypes); });
                TesterCopiesIso();
                TesterFenetreWeb();
                TesterNotifications();
                VeilleNvidia.Essai(Verifier, L);   // vraie demande à Nvidia, comme celle de chaque jour
                TesterPastille();
                TesterSuiviDesinstalleur();
                MinuteriesDemarrage.Essai(Verifier, L);   // magasin BCD ; sur GitHub, vraie remise des minuteries (TWEAKIUM_ESSAI_MINUTERIES)
                MisesAJourLogiciels.Essai(Verifier, L);   // vraie liste de winget ; sur GitHub, une vraie mise à jour (TWEAKIUM_ESSAI_MAJ)
                LogicielsGitHub.Essai(Verifier, L);       // logiciels publiés sur GitHub ; vraie installation avec TWEAKIUM_ESSAI_GITHUB
                EssaiEspace.Essai(Verifier, L);           // vrai disque de Windows, lecture seule ; vraie Corbeille avec TWEAKIUM_ESSAI_CORBEILLE
                EssaiIsoComplet();
            }, delegate
            {
                // Attend la fin des deux scripts (au plus 60 s), puis écrit le rapport et ferme.
                var debut = DateTime.Now;
                var m = new System.Windows.Threading.DispatcherTimer();
                m.Interval = TimeSpan.FromMilliseconds(500);
                m.Tick += delegate
                {
                    if (fini < 4 && (DateTime.Now - debut).TotalSeconds < 60) return;
                    m.Stop();
                    if (!moteurVu) Verifier(false, "script lancé par le moteur : pas de fin reçue");
                    if (fini < 1) Verifier(false, "script direct : pas de fin reçue");
                    L(echecs == 0 ? "RÉSULTAT : tout est bon." : "RÉSULTAT : " + echecs + " échec(s).");
                    try
                    {
                        string d = Path.GetDirectoryName(Path.GetFullPath(Fichier));
                        if (!string.IsNullOrEmpty(d)) Directory.CreateDirectory(d);
                        lock (rapport) File.WriteAllLines(Fichier, rapport.ToArray(), new UTF8Encoding(true));
                    }
                    catch (Exception x) { Programme.Trace("Auto-test : rapport non écrit : " + x.Message); }
                    Silencieux.RepondreAuto = null;
                    U.Plus_tard(delegate { f.Fenetre.Close(); });
                };
                m.Start();
            });
        }
    }
}
