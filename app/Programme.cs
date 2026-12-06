// Tweakium : l'application complète en un seul .exe, interface en C# (WPF).
// L'interface ne fait jamais tourner PowerShell : elle lit le registre, les services et le matériel directement,
// en arrière-plan. PowerShell (Tweakium.ps1 -Moteur, intégré au .exe) est chargé dans un fil à part et ne sert
// qu'à appliquer / annuler les réglages et à lancer les actions (scripts Ultimate, winget, clé USB…).
// Seuls sont écrits : tes réglages, journaux et profils (C:\ProgramData\Tweakium, réservé aux administrateurs),
// et une copie des scripts Ultimate dans un dossier temporaire, seulement quand tu demandes à les voir.
using System;
using System.Collections;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Threading;

[assembly: AssemblyTitle("Tweakium")]
[assembly: AssemblyProduct("Tweakium")]
[assembly: AssemblyCompany("ireptorr")]
[assembly: AssemblyCopyright("Tweakium, MIT License. Credits in the app.")]
[assembly: AssemblyDescription("Tweakium: simple, reversible tweaks for Windows 10 and 11")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace Tweakium
{
    // ----- Un seul Tweakium ouvert à la fois -----
    public static class SeuleFenetre
    {
        static Mutex verrou;
        static bool tenu;

        // true = cette fenêtre est la seule ; false = une autre est déjà ouverte (elle est ramenée devant).
        // relance : Tweakium vient de se fermer pour se rouvrir (mise à jour, langue), on attend qu'il ait fini de se fermer.
        public static bool Prendre(bool relance)
        {
            try
            {
                verrou = new Mutex(false, @"Global\Tweakium.Fenetre");
                try { tenu = verrou.WaitOne(relance ? 30000 : 0); }
                catch (AbandonedMutexException) { tenu = true; }
                if (tenu) return true;
                // Lancé avec Windows alors que Tweakium est déjà ouvert : rien à faire, et surtout pas ramener sa fenêtre devant.
                if (Programme.Fond) { Programme.Trace("Tweakium est déjà ouvert : le lancement avec Windows s'arrête là."); return false; }
                Programme.Trace("Tweakium est déjà ouvert : sa fenêtre est ramenée devant.");
                // Celui qui est ouvert se montre lui-même (il peut être caché près de l'horloge, sans fenêtre visible) ;
                // ce Tweakium-ci, lancé par toi, lui laisse passer devant.
                try { AllowSetForegroundWindow(-1); } catch { }
                if (!Notifications.DemanderRamener()) Ramener();
                return false;
            }
            catch (Exception e) { Programme.Trace("Vérification d'un autre Tweakium ouvert impossible : " + e.Message); return true; }
        }

        public static void Rendre()
        {
            try { if (tenu && verrou != null) { tenu = false; verrou.ReleaseMutex(); } } catch { }
        }

        static void Ramener()
        {
            int moi = Process.GetCurrentProcess().Id;
            foreach (var p in Process.GetProcesses())
            {
                try
                {
                    if (p.Id == moi || p.MainWindowHandle == IntPtr.Zero || p.MainWindowTitle != "Tweakium") continue;
                    IntPtr h = p.MainWindowHandle;
                    ShowWindow(h, IsIconic(h) ? 9 : 5);   // SW_RESTORE si réduite, sinon SW_SHOW
                    SetForegroundWindow(h);
                    return;
                }
                catch { }
                finally { p.Dispose(); }
            }
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int n);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int processus);
    }

    // Petit écran de démarrage, affiché tout de suite au clic, fermé quand la fenêtre est affichée.
    public class EcranDemarrage
    {
        System.Windows.Forms.Form fenetre;
        volatile bool ferme;

        public void Lancer()
        {
            var t = new Thread(delegate ()
            {
                if (ferme) return;
                var f = new System.Windows.Forms.Form();
                fenetre = f;
                f.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
                f.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
                f.Size = new Size(360, 130);
                f.BackColor = Apparence.Forms(Coul.Barre);
                f.ShowInTaskbar = true;
                f.Text = "Tweakium";
                try { f.Icon = Icon.ExtractAssociatedIcon(System.Windows.Forms.Application.ExecutablePath); } catch { }
                var titre = new System.Windows.Forms.Label();
                titre.Text = "Tweakium"; titre.ForeColor = Apparence.Forms(Coul.Texte); titre.Font = new Font("Segoe UI Semibold", 16f);
                titre.AutoSize = true; titre.Location = new Point(24, 26); titre.BackColor = Color.Transparent;
                var sous = new System.Windows.Forms.Label();
                sous.Text = L.Fr ? "Chargement…" : L.Code == "es" ? "Cargando…" : L.Code == "pt" ? "Carregando…" : L.Code == "de" ? "Wird geladen…" : "Loading…"; sous.ForeColor = Apparence.Forms(Coul.Sous); sous.Font = new Font("Segoe UI", 10f);
                sous.AutoSize = true; sous.Location = new Point(26, 70); sous.BackColor = Color.Transparent;
                var barre = new System.Windows.Forms.ProgressBar();
                barre.Style = System.Windows.Forms.ProgressBarStyle.Marquee; barre.MarqueeAnimationSpeed = 25;
                barre.Location = new Point(26, 100); barre.Size = new Size(308, 6);
                f.Controls.Add(titre); f.Controls.Add(sous); f.Controls.Add(barre);
                f.Shown += delegate { if (ferme) f.Close(); };
                System.Windows.Forms.Application.Run(f);
            });
            t.IsBackground = true;
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
        }

        public void Fermer()
        {
            ferme = true;
            try
            {
                var f = fenetre;
                if (f != null && f.IsHandleCreated) f.BeginInvoke(new Action(delegate { f.Close(); }));
            }
            catch { }
        }
    }

    public static class Programme
    {
        public const string Version = "1.0";
        public static readonly string Dossier = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Tweakium");
        public static bool Simulation;
        public static bool Fond;                   // -Fond : lancé avec Windows (À propos > Notifications), caché près de l'horloge
        public static Hashtable Fichiers;          // fichiers de l'outil (archive intégrée) : chemin relatif -> octets
        public static string Empreinte = "";       // empreinte de l'archive : le catalogue en cache est refait quand elle change
        public static string Exe;
        public static EcranDemarrage Ecran;
        public static readonly Stopwatch Chrono = Stopwatch.StartNew();
        static StreamWriter trace;
        public static string FichierTrace { get { return Path.Combine(Dossier, "dernier-lancement.txt"); } }

        // dernier-lancement.txt : déroulement du démarrage et erreurs (lisible pour le dépannage).
        public static void Trace(string ligne)
        {
            try
            {
                lock (typeof(Programme))
                {
                    if (trace != null) { trace.WriteLine(string.Format("  [{0,6} ms] {1}", Chrono.ElapsedMilliseconds, ligne)); trace.Flush(); }
                }
            }
            catch { }
        }

        static Hashtable LireFichiers(out string empreinte)
        {
            empreinte = "";
            var fichiers = new Hashtable(StringComparer.OrdinalIgnoreCase);
            byte[] octets;
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Tweakium.zip"))
            {
                if (s == null) return null;
                using (var m = new MemoryStream()) { s.CopyTo(m); octets = m.ToArray(); }
            }
            using (var sha = SHA1.Create())
            {
                var sb = new StringBuilder();
                foreach (byte b in sha.ComputeHash(octets)) sb.Append(b.ToString("x2"));
                empreinte = sb.ToString().Substring(0, 16);
            }
            using (var zip = new ZipArchive(new MemoryStream(octets), ZipArchiveMode.Read))
            {
                foreach (ZipArchiveEntry e in zip.Entries)
                {
                    string nom = e.FullName.Replace('/', '\\');
                    if (nom.EndsWith("\\") || nom.Contains("..")) continue;
                    using (Stream es = e.Open())
                    using (var m = new MemoryStream()) { es.CopyTo(m); fichiers[nom] = m.ToArray(); }
                }
            }
            return fichiers;
        }

        // Archive intégrée lue sans le reste du démarrage (mode -Verifier).
        public static void ChargerFichiers()
        {
            string e;
            if (Fichiers == null) { Fichiers = LireFichiers(out e); Empreinte = e; }
        }

        public static string TexteInterne(string relatif)
        {
            if (Fichiers == null) return null;
            var o = Fichiers[relatif] as byte[];
            if (o == null) return null;
            string t = Encoding.UTF8.GetString(o);
            return (t.Length > 0 && t[0] == '\uFEFF') ? t.Substring(1) : t;
        }

        // Raccourci « Tweakium » dans le menu Démarrer (tous les utilisateurs), mis à jour si le .exe a bougé.
        // ----- Raccourci du menu Démarrer (tous les utilisateurs) -----
        // Posé seulement quand tu le demandes (À propos > Notifications), jamais en douce au lancement : un programme
        // inconnu qui pose un raccourci vers lui-même à chaque démarrage ressemble, pour un antivirus, à un programme qui
        // s'installe pour revenir. Au lancement, un raccourci déjà là est seulement remis sur ce Tweakium.exe quand celui
        // qu'il visait n'existe plus (exe déplacé ou renommé) : lancer une autre copie ne le détourne pas.
        public static string FichierRaccourci { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), "Tweakium.lnk"); } }
        public static bool RaccourciPresent { get { try { return File.Exists(FichierRaccourci); } catch { return false; } } }

        static object OuvrirRaccourci(out Type tr)
        {
            tr = null;
            Type type = Type.GetTypeFromProgID("WScript.Shell");
            if (type == null) return null;
            object shell = Activator.CreateInstance(type);
            object raccourci = type.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { FichierRaccourci });
            tr = raccourci.GetType();
            return raccourci;
        }

        static void EcrireRaccourci()
        {
            Type tr;
            object raccourci = OuvrirRaccourci(out tr);
            if (raccourci == null) throw new Exception("WScript.Shell");
            tr.InvokeMember("TargetPath", BindingFlags.SetProperty, null, raccourci, new object[] { Exe });
            tr.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, raccourci, new object[] { Path.GetDirectoryName(Exe) });
            tr.InvokeMember("IconLocation", BindingFlags.SetProperty, null, raccourci, new object[] { Exe + ",0" });
            tr.InvokeMember("Description", BindingFlags.SetProperty, null, raccourci, new object[] { "Tweakium : " + L.T("réglages de Windows simples et réversibles") });
            tr.InvokeMember("Save", BindingFlags.InvokeMethod, null, raccourci, null);
        }

        // null = fait ; sinon le message d'erreur. En simulation, rien n'est écrit.
        public static string RaccourciMenu(bool oui)
        {
            if (Simulation) return null;
            try
            {
                if (oui) EcrireRaccourci();
                else if (File.Exists(FichierRaccourci)) File.Delete(FichierRaccourci);
                Trace("Raccourci du menu Démarrer " + (oui ? "posé : " + Exe : "retiré."));
                return null;
            }
            catch (Exception e) { Trace("Raccourci du menu Démarrer : " + e.Message); return e.Message; }
        }

        static void VerifierRaccourci()
        {
            try
            {
                if (Simulation || !File.Exists(FichierRaccourci)) return;
                Type tr;
                object raccourci = OuvrirRaccourci(out tr);
                if (raccourci == null) return;
                string cible = tr.InvokeMember("TargetPath", BindingFlags.GetProperty, null, raccourci, null) as string;
                if (string.Equals(cible, Exe, StringComparison.OrdinalIgnoreCase)) return;
                if (!string.IsNullOrEmpty(cible) && File.Exists(cible)) return;
                EcrireRaccourci();
                Trace("Raccourci du menu Démarrer remis sur " + Exe + " (l'ancien Tweakium.exe n'existe plus).");
            }
            catch (Exception e) { Trace("Raccourci du menu Démarrer non vérifié : " + e.Message); }
        }

        // ----- Droits du dossier de données (C:\ProgramData\Tweakium) -----
        // Dans ProgramData, tout compte du PC peut créer des fichiers par défaut. Tweakium tourne en administrateur et
        // relit ce dossier (état des réglages, préférences, outils téléchargés comme PresentMon) : un compte sans droits
        // pourrait y poser un fichier que Tweakium lirait ou lancerait avec ses droits. Le dossier est donc réservé aux
        // administrateurs et à Windows ; les autres comptes peuvent seulement le lire. Fait une fois (vérifié à chaque
        // lancement), dans un fil à part qui finit son travail même si la fenêtre est fermée entre-temps.
        static void ProtegerDossier()
        {
            try
            {
                var di = new DirectoryInfo(Dossier);
                if (!di.Exists) return;
                var admins = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
                var systeme = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
                // Le fichier témoin n'est écrit qu'une fois tout le dossier passé : un travail interrompu (dossier verrouillé, PC
                // éteint) est repris au lancement suivant.
                string temoin = Path.Combine(Dossier, "droits-proteges.txt");
                if (File.Exists(temoin) && DejaProtege(di.GetAccessControl(AccessControlSections.Access | AccessControlSections.Owner), admins, systeme)) return;
                var neuf = new DirectorySecurity();
                neuf.SetOwner(admins);
                neuf.SetAccessRuleProtection(true, false);
                var h = InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit;
                neuf.AddAccessRule(new FileSystemAccessRule(systeme, FileSystemRights.FullControl, h, PropagationFlags.None, AccessControlType.Allow));
                neuf.AddAccessRule(new FileSystemAccessRule(admins, FileSystemRights.FullControl, h, PropagationFlags.None, AccessControlType.Allow));
                neuf.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null), FileSystemRights.ReadAndExecute, h, PropagationFlags.None, AccessControlType.Allow));
                // OWNER RIGHTS : le compte qui a créé un fichier n'a pas plus de droits que les autres (il ne peut pas les rouvrir).
                neuf.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier("S-1-3-4"), FileSystemRights.ReadAndExecute, h, PropagationFlags.None, AccessControlType.Allow));
                var chrono = Stopwatch.StartNew();
                di.SetAccessControl(neuf);
                File.WriteAllText(temoin, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                Trace("Dossier de données réservé aux administrateurs, lecture seule pour les autres comptes (" + chrono.ElapsedMilliseconds + " ms).");
            }
            catch (Exception e) { Trace("Droits du dossier de données non changés : " + e.Message); }
        }

        static bool DejaProtege(DirectorySecurity s, SecurityIdentifier admins, SecurityIdentifier systeme)
        {
            if (!s.AreAccessRulesProtected) return false;
            var o = s.GetOwner(typeof(SecurityIdentifier)) as SecurityIdentifier;
            if (o == null || !(o.Equals(admins) || o.Equals(systeme))) return false;
            const FileSystemRights ecrire = FileSystemRights.WriteData | FileSystemRights.AppendData | FileSystemRights.WriteAttributes |
                FileSystemRights.WriteExtendedAttributes | FileSystemRights.Delete | FileSystemRights.DeleteSubdirectoriesAndFiles |
                FileSystemRights.ChangePermissions | FileSystemRights.TakeOwnership;
            foreach (FileSystemAccessRule r in s.GetAccessRules(true, true, typeof(SecurityIdentifier)))
            {
                if (r.AccessControlType != AccessControlType.Allow) continue;
                var sid = r.IdentityReference as SecurityIdentifier;
                if (sid != null && (sid.Equals(admins) || sid.Equals(systeme))) continue;
                if ((r.FileSystemRights & ecrire) != 0) return false;
            }
            return true;
        }

        static void Erreur(string texte)
        {
            System.Windows.Forms.MessageBox.Show(texte, "Tweakium", System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Error);
        }

        [STAThread]
        static int Main(string[] args)
        {
            // -EssaiSuivi <1|2|3> : faux désinstalleur de l'auto-test (SuiviDesinstalleur.cs), sans fenêtre. 1 lance 2 et se ferme
            // aussitôt (comme un désinstalleur qui se relance depuis le dossier temporaire), 2 lance 3 et se ferme 1 s après, 3 dure 5 s.
            for (int i = 0; i + 1 < args.Length; i++)
                if (string.Equals(args[i], "-EssaiSuivi", StringComparison.OrdinalIgnoreCase))
                {
                    int n;
                    int.TryParse(args[i + 1], out n);
                    try
                    {
                        if (n == 1 || n == 2)
                        {
                            var psi = new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, "-EssaiSuivi " + (n + 1));
                            psi.UseShellExecute = false;
                            Process.Start(psi).Dispose();
                        }
                    }
                    catch { }
                    Thread.Sleep(n == 2 ? 1000 : n == 3 ? 5000 : 0);
                    return 0;
                }
            // -CouleursNvidia : lancé par la tâche planifiée à l'ouverture de session. Remet la vibrance, la teinte
            // et les couleurs du bureau choisies dans la page Nvidia, puis se ferme sans rien afficher.
            foreach (string a in args)
                if (string.Equals(a, "-CouleursNvidia", StringComparison.OrdinalIgnoreCase))
                {
                    try { CouleursEcrans.Appliquer(); } catch { }
                    return 0;
                }
            // -EssaiMiseAJour <fichier> : essai de la mise à jour sans fenêtre (GitHub Actions, voir NouvelleVersion.cs).
            for (int i = 0; i + 1 < args.Length; i++)
                if (string.Equals(args[i], "-EssaiMiseAJour", StringComparison.OrdinalIgnoreCase)) return MajExe.Essai(args[i + 1]);
            // -EssaiLancement <fichier> : crée, relit puis supprime la vraie tâche « Lancer Tweakium avec Windows » (GitHub Actions).
            for (int i = 0; i + 1 < args.Length; i++)
                if (string.Equals(args[i], "-EssaiLancement", StringComparison.OrdinalIgnoreCase))
                {
                    Exe = Assembly.GetExecutingAssembly().Location;
                    return Notifications.EssaiLancement(args[i + 1]);
                }
            // -EssaiIcone <dossier> : l'icône près de l'horloge posée, perdue, l'Explorateur redémarré (GitHub Actions).
            for (int i = 0; i + 1 < args.Length; i++)
                if (string.Equals(args[i], "-EssaiIcone", StringComparison.OrdinalIgnoreCase))
                {
                    Exe = Assembly.GetExecutingAssembly().Location;
                    return Notifications.EssaiIcone(args[i + 1]);
                }
            System.Windows.Forms.Application.EnableVisualStyles();
            WebView2Libs.Brancher();   // fenêtre de téléchargement intégrée (FenetreWeb.cs) : bibliothèques lues à la demande
            if (Ameliorations.AvantTout(args)) return 0;   // -Verifier : sans fenêtre (Ameliorations.cs)
            Apparence.Charger();
            L.Choisir();   // langue de l'interface (Langue.cs)
            // -Fond : lancé avec Windows par sa tâche planifiée (Notifications.cs) : ni écran de démarrage ni fenêtre,
            // seulement l'icône près de l'horloge.
            foreach (string a in args) if (string.Equals(a, "-Fond", StringComparison.OrdinalIgnoreCase)) Fond = true;
            Ecran = new EcranDemarrage();
            if (!Fond) Ecran.Lancer();
            Exe = Assembly.GetExecutingAssembly().Location;
            bool relance = false;
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (string.Equals(a, "-Simulation", StringComparison.OrdinalIgnoreCase) || string.Equals(a, "/simulation", StringComparison.OrdinalIgnoreCase)) Simulation = true;
                // -Test [fichier] : auto-test sans rien modifier (exécution sans fenêtre, liens des ISO), puis fermeture.
                else if (string.Equals(a, "-Test", StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 < args.Length && !args[i + 1].StartsWith("-")) AutoTest.Fichier = args[++i];
                    else AutoTest.Fichier = Path.Combine(Dossier, "auto-test.txt");
                }
                // -TextesManquants <fichier> : textes affichés sans traduction (langue autre que le français).
                else if (string.Equals(a, "-TextesManquants", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) L.FichierManquants = args[++i];
                // -Langue <fr|en|es|pt|de> : langue de cette exécution seulement (le choix enregistré ne change pas).
                else if (string.Equals(a, "-Langue", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) { L.Forcee = args[++i].Trim().ToLowerInvariant(); L.Choisir(); }
                // -Seulement <début du nom> : avec -Captures, seulement ces images (ex. : -Seulement reseau).
                else if (string.Equals(a, "-Seulement", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) Captures.Seulement = args[++i];
                // -Captures [dossier] : images de quelques pages dans chaque thème (pour le README), puis fermeture.
                else if (string.Equals(a, "-Captures", StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 < args.Length && !args[i + 1].StartsWith("-")) Captures.Dossier = args[++i];
                    else
                    {
                        string sources = Path.Combine(Path.GetDirectoryName(Exe), ".sources");
                        Captures.Dossier = Directory.Exists(sources) ? Path.Combine(sources, "captures") : Path.Combine(Dossier, "captures");
                    }
                }
                // -Relance : Tweakium se rouvre lui-même (mise à jour, langue) ; il attend que l'ancienne fenêtre soit fermée.
                else if (string.Equals(a, "-Relance", StringComparison.OrdinalIgnoreCase)) relance = true;
                else if (string.Equals(a, "-Fond", StringComparison.OrdinalIgnoreCase)) { }   // lu plus haut
                // -Profil, -CapturesPages : voir Ameliorations.cs.
                else if (Ameliorations.Argument(args, ref i)) { }
            }
            // Un seul Tweakium ouvert à la fois : le relancer (raccourci, Bureau, menu Démarrer) ramène la fenêtre déjà ouverte
            // au lieu d'en ouvrir une deuxième. Les captures et l'auto-test (GitHub) ne sont pas concernés.
            if (Captures.Dossier == null && AutoTest.Fichier == null && CapturesPages.Dossier == null && !SeuleFenetre.Prendre(relance))
            {
                Ecran.Fermer();
                return 0;
            }

            // L'outil s'appelait « Tweaker Abel » : ses données sont reprises (dossier renommé), et l'ancien raccourci retiré.
            try
            {
                string ancien = Path.Combine(Path.GetDirectoryName(Dossier), "TweakerAbel");
                if (Directory.Exists(ancien) && !Directory.Exists(Dossier)) Directory.Move(ancien, Dossier);
                string ancienLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), "Tweaker Abel.lnk");
                if (File.Exists(ancienLnk)) File.Delete(ancienLnk);
            }
            catch { }
            try
            {
                Directory.CreateDirectory(Dossier);
                trace = new StreamWriter(FichierTrace, false, new UTF8Encoding(true));
                trace.WriteLine("Tweakium " + Version + " : démarrage (" + DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss") + ")" + (Simulation ? " en simulation" : ""));
            }
            catch { }
            try
            {
                new Thread(ProtegerDossier) { IsBackground = false, Name = "Droits du dossier" }.Start();
            }
            catch { }
            try { Trace(string.Format("avant le programme : {0} ms (démarrage Windows, .NET, antivirus)", (int)(DateTime.Now - Process.GetCurrentProcess().StartTime).TotalMilliseconds)); } catch { }

            int code = 0;
            try
            {
                string empreinte;
                Fichiers = LireFichiers(out empreinte);
                Empreinte = empreinte;
                if (Fichiers == null || !Fichiers.ContainsKey("Tweakium.ps1"))
                    throw new Exception("Ce Tweakium.exe ne contient pas l'outil. Refais-le avec build\\Build-Exe.cmd.");
                Trace("fichiers lus en mémoire (empreinte " + Empreinte + ")");
                L.Charger();
                Environment.SetEnvironmentVariable("TWEAKIUM_EXE", Exe);
                VerifierRaccourci();

                var app = new System.Windows.Application();
                app.ShutdownMode = System.Windows.ShutdownMode.OnMainWindowClose;
                U.InstallerTypo();
                app.DispatcherUnhandledException += delegate (object s, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
                {
                    Trace("ERREUR non gérée : " + e.Exception);
                    try { Journal.Ecrire("Erreur inattendue : " + e.Exception.Message, "Erreur"); } catch { }
                    e.Handled = true;
                };
                AppDomain.CurrentDomain.UnhandledException += delegate (object s, UnhandledExceptionEventArgs e) { Trace("ERREUR fatale : " + e.ExceptionObject); };
                var fenetre = new FenetrePrincipale();
                Trace("fenêtre créée");
                if (Fond)
                {
                    // Lancé avec Windows : tout se prépare sans montrer la fenêtre ; un clic sur l'icône près de l'horloge l'ouvre.
                    app.MainWindow = fenetre.Fenetre;
                    fenetre.DemarrerEnFond();
                    app.Run();
                }
                else app.Run(fenetre.Fenetre);
                L.EcrireManquants();
                Moteur.Arreter();
                Trace("Tweakium fermé normalement.");
                // Langue changée, ou nouvelle version mise en place : Tweakium se rouvre tout seul (mêmes droits, même mode).
                if (L.Relancer || BandeauMaj.Relancer)
                {
                    SeuleFenetre.Rendre();
                    try { Process.Start(new ProcessStartInfo(Exe, (Simulation ? "-Simulation " : "") + "-Relance") { UseShellExecute = true }); }
                    catch (Exception e) { Trace("Relance de Tweakium impossible : " + e.Message); }
                }
            }
            catch (Exception e)
            {
                code = 1;
                Ecran.Fermer();
                Trace("==================== ERREUR ====================");
                Trace(e.ToString());
                Erreur(L.T("Tweakium n'a pas pu démarrer.") + "\n\n" + e.Message + "\n\n" + L.T("Le détail complet est dans :") + "\n" + FichierTrace);
            }
            finally
            {
                SeuleFenetre.Rendre();
                Ecran.Fermer();
                try { if (trace != null) trace.Dispose(); } catch { }
            }
            return code;
        }
    }
}
