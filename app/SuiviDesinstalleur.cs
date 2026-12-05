// Tweakium : savoir quand le désinstalleur d'un logiciel a vraiment fini (page Désinstaller).
// Le programme lancé n'est souvent qu'un début : beaucoup de désinstalleurs se recopient dans le dossier temporaire et
// relancent cette copie avant de se fermer (Inno Setup « _iu14D2N.tmp », NSIS « Au_.exe »), passent par msiexec,
// ou confient le travail à un lanceur déjà ouvert (Steam, Epic…). Attendre la fin du seul programme lancé ne suffit donc pas.
// Tweakium suit :
//   1. tous les processus nés du désinstalleur, même quand le premier s'est déjà fermé : objet « job » de Windows
//      (les enfants y entrent tout seuls), plus la parenté relevée à chaque tour pour ceux qui en sortent ;
//   2. une installation Windows Installer en cours (verrou Global\_MSIExecute), pour les logiciels MSI ;
//   3. les programmes lancés depuis le dossier du logiciel, ou au nom de désinstalleur (unins…, Au_…), depuis le lancement ;
//   4. l'entrée de la liste des logiciels installés : quand elle disparaît, la désinstallation est faite.
// Jamais attendus : navigateurs (page « au revoir » ouverte à la fin), Explorateur, lanceurs de jeux, Bloc-notes.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Tweakium
{
    public sealed class SuiviDesinstalleur : IDisposable
    {
        // Ce qu'on voit à un tour.
        public class Etat
        {
            public string[] Actifs = new string[0];   // programmes qu'on attend encore (noms sans .exe)
            public bool Msi;                           // installation Windows Installer en cours
            public bool Installe = true;               // toujours dans la liste des logiciels installés
            public bool Occupe { get { return Actifs.Length > 0 || Msi; } }
        }

        // Jamais attendus (ils restent ouverts après la désinstallation, ou n'en font pas partie).
        static readonly HashSet<string> Ignores = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "chrome", "msedge", "msedgewebview2", "firefox", "brave", "opera", "opera_gx", "vivaldi", "iexplore", "librewolf",
            "waterfox", "chromium", "thorium", "floorp", "zen", "arc",
            "explorer", "conhost", "openconsole", "werfault", "wermgr", "notepad", "notepad++", "openwith", "applicationframehost",
            "steam", "steamwebhelper", "steamservice", "epicgameslauncher", "epicwebhelper", "battle.net", "upc", "ubisoftconnect",
            "uplaywebcore", "eadesktop", "eabackgroundservice", "origin", "galaxyclient", "galaxyclienthelper", "riotclientservices",
            "riotclientux", "riotclientuxrender", "xboxpcapp", "playnite.desktopapp"
        };
        // Programmes au nom de désinstalleur, lancés hors de la famille (par un service, par l'élévation…).
        static readonly Regex NomDesinstalleur = new Regex(@"^(au_|un_[a-z]|_iu|unins|uninst|.*uninstall)", RegexOptions.IgnoreCase);

        readonly LogicielInstalle logiciel;
        readonly string dossier;
        readonly long debut;                                                  // heure du lancement - 3 s (FILETIME UTC)
        readonly HashSet<int> avant = new HashSet<int>();                     // processus déjà là au lancement
        readonly Dictionary<int, long> famille = new Dictionary<int, long>(); // pid -> heure de création
        readonly Dictionary<string, string> chemins = new Dictionary<string, string>();   // « pid|création » -> chemin de l'exe
        IntPtr job = IntPtr.Zero;
        bool msiVu;
        public bool AvecJob { get { return job != IntPtr.Zero; } }

        // À créer juste AVANT de lancer le désinstalleur (pour savoir ce qui tournait déjà), puis Suivre(processus lancé).
        public SuiviDesinstalleur(LogicielInstalle l)
        {
            logiciel = l;
            debut = DateTime.UtcNow.AddSeconds(-3).ToFileTimeUtc();
            dossier = l == null ? null : Restes.Plein(l.Dossier);
            if (dossier != null && !Restes.CheminSur(dossier)) dossier = null;
            msiVu = l != null && l.Msi;
            foreach (var p in Instantane()) avant.Add(p.Pid);
            try
            {
                job = CreateJobObject(IntPtr.Zero, null);
                if (job != IntPtr.Zero)
                {
                    // Un enfant qui demande à sortir du job le peut (sinon Windows refuserait de le lancer et casserait le désinstalleur).
                    var lim = new LimitesJob();
                    lim.Drapeaux = 0x800;   // JOB_OBJECT_LIMIT_BREAKAWAY_OK
                    SetInformationJobObject(job, 2, ref lim, Marshal.SizeOf(typeof(LimitesJob)));
                }
            }
            catch { job = IntPtr.Zero; }
        }

        public void Suivre(Process p)
        {
            if (p == null) return;
            int pid;
            try { pid = p.Id; } catch { return; }
            try { if (job != IntPtr.Zero && !AssignProcessToJobObject(job, p.Handle)) Programme.Trace("Suivi du désinstalleur : job refusé (" + Marshal.GetLastWin32Error() + "), suivi par la parenté seulement"); }
            catch { }
            long c = Creation(pid);
            if (c > 0) famille[pid] = c;
        }

        // Un tour (fil de fond) : qui tourne encore pour ce désinstalleur, et le logiciel est-il toujours installé ?
        public Etat Lire()
        {
            var e = new Etat();
            var liste = Instantane();
            var vivants = new Dictionary<int, Proc>();
            foreach (var p in liste) vivants[p.Pid] = p;
            var creations = new Dictionary<int, long>();
            Func<int, long> creation = delegate (int pid)
            {
                long c;
                if (!creations.TryGetValue(pid, out c)) { c = Creation(pid); creations[pid] = c; }
                return c;
            };

            // 1. Le job : tous les processus nés du désinstalleur qui ne l'ont pas quitté.
            foreach (int pid in DansLeJob())
            {
                if (famille.ContainsKey(pid)) continue;
                long c = creation(pid);
                if (c > 0) famille[pid] = c;
            }
            // 2. La parenté (pour ceux qui sont sortis du job) : enfant d'un membre, né après lui.
            //    Un parent encore en vie doit être le même processus (Windows réutilise les numéros).
            bool ajout = true;
            int tours = 0;
            while (ajout && tours++ < 8)
            {
                ajout = false;
                foreach (var p in liste)
                {
                    if (famille.ContainsKey(p.Pid)) continue;
                    long cp;
                    if (!famille.TryGetValue(p.Parent, out cp)) continue;
                    if (vivants.ContainsKey(p.Parent) && creation(p.Parent) != cp) continue;
                    long c = creation(p.Pid);
                    if (c <= 0 || c < cp) continue;
                    famille[p.Pid] = c;
                    ajout = true;
                }
            }
            // 3. Nouveaux venus hors famille : au nom de désinstalleur, ou lancés depuis le dossier du logiciel.
            foreach (var p in liste)
            {
                if (avant.Contains(p.Pid) || famille.ContainsKey(p.Pid) || Ignores.Contains(p.Nom)) continue;
                bool nom = NomDesinstalleur.IsMatch(p.Nom);
                if (!nom && dossier == null) continue;
                long c = creation(p.Pid);
                if (c < debut) continue;
                if (nom || Restes.Dans(Chemin(p.Pid, c), dossier)) famille[p.Pid] = c;
            }
            // 4. Ceux qui tournent encore.
            var actifs = new List<string>();
            foreach (var p in liste)
            {
                long c;
                if (!famille.TryGetValue(p.Pid, out c) || creation(p.Pid) != c) continue;
                if (p.Nom.Equals("msiexec", StringComparison.OrdinalIgnoreCase)) msiVu = true;
                if (Ignores.Contains(p.Nom)) continue;
                if (!actifs.Contains(p.Nom, StringComparer.OrdinalIgnoreCase)) actifs.Add(p.Nom);
            }
            e.Actifs = actifs.ToArray();
            e.Msi = msiVu && InstallationMsi();
            e.Installe = logiciel != null && !string.IsNullOrEmpty(logiciel.Cle) && Reg.Existe(logiciel.Cle);
            return e;
        }

        public void Dispose()
        {
            // Fermer le job ne ferme aucun programme (pas de JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE).
            if (job != IntPtr.Zero) { try { CloseHandle(job); } catch { } job = IntPtr.Zero; }
        }

        // ---------- Windows ----------
        class Proc { public int Pid, Parent; public string Nom; }

        static List<Proc> Instantane()
        {
            var r = new List<Proc>();
            IntPtr snap = CreateToolhelp32Snapshot(0x2, 0);   // TH32CS_SNAPPROCESS
            if (snap == IntPtr.Zero || snap == new IntPtr(-1)) return r;
            try
            {
                var pe = new PROCESSENTRY32();
                pe.dwSize = (uint)Marshal.SizeOf(typeof(PROCESSENTRY32));
                if (!Process32FirstW(snap, ref pe)) return r;
                do
                {
                    string n = pe.szExeFile ?? "";
                    if (n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) n = n.Substring(0, n.Length - 4);
                    if (pe.th32ProcessID != 0) r.Add(new Proc { Pid = (int)pe.th32ProcessID, Parent = (int)pe.th32ParentProcessID, Nom = n });
                    pe.dwSize = (uint)Marshal.SizeOf(typeof(PROCESSENTRY32));
                }
                while (Process32NextW(snap, ref pe));
            }
            finally { CloseHandle(snap); }
            return r;
        }

        // Heure de création d'un processus (0 = introuvable ou fermé).
        static long Creation(int pid)
        {
            IntPtr h = OpenProcess(0x1000, false, pid);   // PROCESS_QUERY_LIMITED_INFORMATION
            if (h == IntPtr.Zero) return 0;
            try
            {
                long c, x, k, u;
                return GetProcessTimes(h, out c, out x, out k, out u) ? c : 0;
            }
            finally { CloseHandle(h); }
        }

        string Chemin(int pid, long creation)
        {
            string cle = pid + "|" + creation, r;
            if (chemins.TryGetValue(cle, out r)) return r;
            r = null;
            IntPtr h = OpenProcess(0x1000, false, pid);
            if (h != IntPtr.Zero)
            {
                try
                {
                    var sb = new StringBuilder(1024);
                    int n = sb.Capacity;
                    if (QueryFullProcessImageNameW(h, 0, sb, ref n)) r = sb.ToString(0, n);
                }
                finally { CloseHandle(h); }
            }
            chemins[cle] = r;
            return r;
        }

        List<int> DansLeJob()
        {
            var r = new List<int>();
            if (job == IntPtr.Zero) return r;
            const int max = 512;
            int taille = 8 + max * IntPtr.Size;
            IntPtr buf = Marshal.AllocHGlobal(taille);
            try
            {
                int lu;
                bool ok = QueryInformationJobObject(job, 3, buf, taille, out lu);   // JobObjectBasicProcessIdList
                if (!ok && Marshal.GetLastWin32Error() != 234) return r;          // 234 = liste coupée, le début reste bon
                int n = Math.Min(Marshal.ReadInt32(buf, 4), max);
                for (int i = 0; i < n; i++) r.Add((int)Marshal.ReadIntPtr(buf, 8 + i * IntPtr.Size).ToInt64());
            }
            catch { }
            finally { Marshal.FreeHGlobal(buf); }
            return r;
        }

        // Windows Installer tient ce verrou pendant toute installation ou désinstallation MSI.
        static bool InstallationMsi()
        {
            IntPtr h = OpenMutexW(0x00100000, false, @"Global\_MSIExecute");   // SYNCHRONIZE
            if (h == IntPtr.Zero) return false;
            CloseHandle(h);
            return true;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct LimitesJob
        {
            public long TempsProcessus, TempsJob;
            public uint Drapeaux;
            public UIntPtr MinMemoire, MaxMemoire;
            public uint NbProcessus;
            public UIntPtr Affinite;
            public uint Priorite, Ordonnancement;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct PROCESSENTRY32
        {
            public uint dwSize, cntUsage, th32ProcessID;
            public IntPtr th32DefaultHeapID;
            public uint th32ModuleID, cntThreads, th32ParentProcessID;
            public int pcPriClassBase;
            public uint dwFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szExeFile;
        }

        [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr CreateToolhelp32Snapshot(uint flags, uint pid);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool Process32FirstW(IntPtr snap, ref PROCESSENTRY32 pe);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool Process32NextW(IntPtr snap, ref PROCESSENTRY32 pe);
        [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr OpenProcess(uint acces, bool heriter, int pid);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool GetProcessTimes(IntPtr h, out long creation, out long sortie, out long noyau, out long utilisateur);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool QueryFullProcessImageNameW(IntPtr h, int drapeaux, StringBuilder nom, ref int taille);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CreateJobObject(IntPtr securite, string nom);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool AssignProcessToJobObject(IntPtr job, IntPtr processus);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool SetInformationJobObject(IntPtr job, int classe, ref LimitesJob info, int taille);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool QueryInformationJobObject(IntPtr job, int classe, IntPtr info, int taille, out int lu);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr OpenMutexW(uint acces, bool heriter, string nom);
    }
}
