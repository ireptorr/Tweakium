// Feasibility test (not part of the app): size of every folder of an NTFS drive, read straight from its file table (MFT),
// compared with a normal walk of the folders. Read only. C# 5, compiled with the csc.exe of Windows like Tweakium.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32.SafeHandles;

static unsafe class Proto
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFileW(string nom, uint acces, uint partage, IntPtr sec, uint creation, uint options, IntPtr modele);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool DeviceIoControl(SafeFileHandle h, uint code, void* e, int te, void* s, int ts, out int rendu, IntPtr o);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool ReadFile(SafeFileHandle h, byte* tampon, int taille, out int lu, IntPtr o);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool SetFilePointerEx(SafeFileHandle h, long pos, IntPtr nouvelle, int mode);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr FindFirstFileExW(string chemin, int info, out WIN32_FIND_DATA d, int op, IntPtr filtre, int options);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool FindNextFileW(IntPtr h, out WIN32_FIND_DATA d);
    [DllImport("kernel32.dll")] static extern bool FindClose(IntPtr h);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode, Pack = 4)]
    struct WIN32_FIND_DATA
    {
        public uint Attr; public long C, A, W; public uint TailleH, TailleB, R0, R1;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string Nom;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 14)] public string Court;
    }

    // One entry per record of the file table.
    static int N; static byte[] Etat; static uint[] Parent; static long[] Taille, Place, PosNom; static byte[] LgNom; static ushort[] Liens;
    static char[] Noms = new char[1 << 24]; static long FinNoms;
    static long PlaceTotale; static int Extensions, Abimes;

    static List<long[]> Morceaux(byte* a, uint cluster)
    {
        var l = new List<long[]>(); byte* p = a + *(ushort*)(a + 0x20); long lcn = 0;
        while (*p != 0)
        {
            int nl = *p & 15, no = *p >> 4; p++;
            long n = 0, d = 0;
            for (int i = 0; i < nl; i++) n |= (long)p[i] << (8 * i); p += nl;
            for (int i = 0; i < no; i++) d |= (long)p[i] << (8 * i);
            if (no > 0 && (p[no - 1] & 0x80) != 0 && no < 8) d |= -1L << (8 * no);
            p += no; lcn += d; l.Add(new[] { lcn * cluster, n * cluster });
        }
        return l;
    }

    static bool Reparer(byte* r, int taille, int secteur)
    {
        if (*(uint*)r != 0x454C4946) return false;            // "FILE"
        ushort* u = (ushort*)(r + *(ushort*)(r + 4)); int nb = *(ushort*)(r + 6) - 1; int pas = taille / nb;
        for (int i = 0; i < nb; i++) { ushort* fin = (ushort*)(r + (i + 1) * pas - 2); if (*fin != u[0]) { Abimes++; return false; } *fin = u[i + 1]; }
        return true;
    }

    static void Lire(byte* r, int num, int taille)
    {
        ushort drap = *(ushort*)(r + 0x16); if ((drap & 1) == 0) return;
        long bas = *(long*)(r + 0x20) & 0xFFFFFFFFFFFF; int cible = num;
        if (bas != 0) { cible = (int)bas; Extensions++; } else Etat[num] = (byte)((drap & 2) != 0 ? 3 : 1);
        byte* a = r + *(ushort*)(r + 0x14), fin = r + Math.Min(*(int*)(r + 0x18), taille);
        while (a + 8 < fin)
        {
            uint type = *(uint*)a; if (type == 0xFFFFFFFF) break; int lg = *(int*)(a + 4); if (lg <= 0) break;
            bool nonRes = a[8] != 0; bool sansNom = a[9] == 0;
            if (nonRes)
            {
                if (*(long*)(a + 0x10) == 0)
                {
                    ushort f = *(ushort*)(a + 0x0C);
                    long place = (f & 0x8001) != 0 ? *(long*)(a + 0x40) : *(long*)(a + 0x28);
                    if (cible != 8) { Place[cible] += place; PlaceTotale += place; }   // 8 = $BadClus, a hollow file as big as the drive
                    if (type == 0x80 && sansNom) Taille[cible] = *(long*)(a + 0x30);
                }
            }
            else
            {
                byte* v = a + *(ushort*)(a + 0x14);
                if (type == 0x80 && sansNom) Taille[cible] = *(int*)(a + 0x10);
                else if (type == 0x30 && v[0x41] != 2)          // 2 = short DOS name of the same link
                {
                    Liens[cible]++;
                    if (LgNom[cible] == 0)
                    {
                        Parent[cible] = (uint)(*(long*)v & 0xFFFFFFFF); byte n = v[0x40];
                        if (FinNoms + n > Noms.Length) Array.Resize(ref Noms, Noms.Length * 2);
                        PosNom[cible] = FinNoms; LgNom[cible] = n; char* c = (char*)(v + 0x42);
                        for (int i = 0; i < n; i++) Noms[FinNoms++] = c[i];
                    }
                }
            }
            a += lg;
        }
    }

    static string Nom(int i) { return new string(Noms, (int)PosNom[i], LgNom[i]); }
    static string Chemin(int i, string lecteur)
    {
        var s = new Stack<string>(); int garde = 0;
        while (i != 5 && LgNom[i] > 0 && garde++ < 256) { s.Push(Nom(i)); i = (int)Parent[i]; }
        return lecteur + "\\" + string.Join("\\", s);
    }

    static void Table(string lecteur)
    {
        var t = Stopwatch.StartNew();
        using (var h = CreateFileW(@"\\.\" + lecteur, 0x80000000, 7, IntPtr.Zero, 3, 0x20000000 /* no cache */, IntPtr.Zero))
        {
            if (h.IsInvalid) throw new System.ComponentModel.Win32Exception();
            byte* infos = stackalloc byte[128]; int rendu;
            if (!DeviceIoControl(h, 0x90064, null, 0, infos, 128, out rendu, IntPtr.Zero)) throw new System.ComponentModel.Win32Exception();
            int secteur = *(int*)(infos + 40), cluster = *(int*)(infos + 44), fiche = *(int*)(infos + 48);
            long valide = *(long*)(infos + 56), debut = *(long*)(infos + 64) * cluster;
            N = (int)(valide / fiche);
            Etat = new byte[N]; Parent = new uint[N]; Taille = new long[N]; Place = new long[N]; PosNom = new long[N]; LgNom = new byte[N]; Liens = new ushort[N];
            const int Bloc = 4 << 20; IntPtr brut = Marshal.AllocHGlobal(Bloc + 4096); byte* b = (byte*)(((long)brut + 4095) & ~4095L);
            int lu; SetFilePointerEx(h, debut, IntPtr.Zero, 0);
            if (!ReadFile(h, b, 65536, out lu, IntPtr.Zero) || !Reparer(b, fiche, secteur)) throw new Exception("record 0 not readable");
            List<long[]> runs = null; bool liste = false;
            for (byte* a = b + *(ushort*)(b + 0x14); *(uint*)a != 0xFFFFFFFF; a += *(int*)(a + 4))
            { if (*(uint*)a == 0x20) liste = true; if (*(uint*)a == 0x80) runs = Morceaux(a, (uint)cluster); }
            long couvert = runs.Sum(x => x[1]);
            Console.WriteLine("File table: {0:N0} records of {1} bytes ({2:N0} MB) in {3} pieces, attribute list: {4}, covered: {5}", N, fiche, valide >> 20, runs.Count, liste, couvert >= valide);
            int num = 0;
            foreach (var m in runs)
                for (long fait = 0; fait < m[1] && num < N; )
                {
                    int q = (int)Math.Min(Bloc, m[1] - fait); SetFilePointerEx(h, m[0] + fait, IntPtr.Zero, 0);
                    if (!ReadFile(h, b, q, out lu, IntPtr.Zero)) throw new System.ComponentModel.Win32Exception();
                    for (int o = 0; o + fiche <= lu && num < N; o += fiche, num++) if (Reparer(b + o, fiche, secteur)) Lire(b + o, num, fiche);
                    fait += lu;
                }
            Marshal.FreeHGlobal(brut);
        }
        double lecture = t.Elapsed.TotalSeconds;
        // Adds each file to all its parent folders.
        var total = new long[N]; var sousTotal = new long[N]; int fichiers = 0, dossiers = 0; long liens = 0, logique = 0;
        for (int i = 0; i < N; i++)
        {
            if (Etat[i] == 0 || i == 5) continue;
            if ((Etat[i] & 2) != 0) dossiers++; else { fichiers++; liens += Liens[i]; logique += Taille[i]; }
            int p = i, garde = 0;
            while (p != 5 && LgNom[p] > 0 && garde++ < 256) { p = (int)Parent[p]; if (p >= N) break; total[p] += Place[i]; sousTotal[p] += Taille[i]; }
        }
        Console.WriteLine("MFT: {0:F2} s in all (read {1:F2} s). {2:N0} files ({3:N0} links), {4:N0} folders, {5:N0} extension records, {6} damaged. Memory: {7:N0} MB",
            t.Elapsed.TotalSeconds, lecture, fichiers, liens, dossiers, Extensions, Abimes, Process.GetCurrentProcess().PeakWorkingSet64 >> 20);
        var d = new DriveInfo(lecteur); long pris = d.TotalSize - d.TotalFreeSpace;
        Console.WriteLine("Used on the drive according to Windows: {0:N0} MB. Found in the file table: {1:N0} MB. Difference: {2:F2} %", pris >> 20, PlaceTotale >> 20, 100.0 * (PlaceTotale - pris) / pris);
        Racine = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < N; i++) if (Etat[i] == 3 && Parent[i] == 5 && i != 5) Racine[Nom(i)] = sousTotal[i];
        Console.WriteLine("Biggest folders of the root (space really taken):");
        foreach (int i in Enumerable.Range(0, N).Where(x => Etat[x] == 3 && x != 5 && Parent[x] == 5).OrderByDescending(x => total[x]).Take(8)) Console.WriteLine("  {0,9:N0} MB  {1}", total[i] >> 20, Chemin(i, lecteur));
        Console.WriteLine("Biggest files:");
        foreach (int i in Enumerable.Range(24, N - 24).Where(x => Etat[x] == 1).OrderByDescending(x => Place[x]).Take(5)) Console.WriteLine("  {0,9:N0} MB  {1}", Place[i] >> 20, Chemin(i, lecteur));
    }
    static Dictionary<string, long> Racine;

    // The normal way: ask Windows for the content of each folder, several folders at a time.
    static void Parcours(string lecteur)
    {
        var t = Stopwatch.StartNew(); long fichiers = 0, dossiers = 0, refus = 0; var parRacine = new ConcurrentDictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        var file = new BlockingCollection<string[]>(new ConcurrentStack<string[]>()); int reste = 1; file.Add(new[] { @"\\?\" + lecteur, "" });
        var fils = new List<Thread>();
        for (int k = 0; k < Math.Max(4, Environment.ProcessorCount * 2); k++)
        {
            var th = new Thread(delegate()
            {
                foreach (var e in file.GetConsumingEnumerable())
                {
                    WIN32_FIND_DATA d; IntPtr f = FindFirstFileExW(e[0] + "\\*", 1, out d, 0, IntPtr.Zero, 2); long somme = 0;
                    if (f == new IntPtr(-1)) Interlocked.Increment(ref refus);
                    else
                    {
                        do
                        {
                            if ((d.Attr & 0x10) != 0)
                            {
                                if (d.Nom == "." || d.Nom == "..") continue; Interlocked.Increment(ref dossiers);
                                if ((d.Attr & 0x400) != 0) continue;
                                Interlocked.Increment(ref reste); file.Add(new[] { e[0] + "\\" + d.Nom, e[1] == "" ? d.Nom : e[1] });
                            }
                            else { Interlocked.Increment(ref fichiers); somme += ((long)d.TailleH << 32) | d.TailleB; }
                        } while (FindNextFileW(f, out d));
                        FindClose(f);
                    }
                    if (e[1] != "") parRacine.AddOrUpdate(e[1], somme, (x, y) => y + somme);
                    if (Interlocked.Decrement(ref reste) == 0) file.CompleteAdding();
                }
            });
            th.Start(); fils.Add(th);
        }
        foreach (var th in fils) th.Join();
        Console.WriteLine("Normal walk: {0:F2} s. {1:N0} file names, {2:N0} folders, {3} folders refused", t.Elapsed.TotalSeconds, fichiers, dossiers, refus);
        Console.WriteLine("Same folders, both methods (file sizes; hard links are counted once by the MFT, once per name by the walk):");
        foreach (var r in parRacine.OrderByDescending(x => x.Value).Take(8)) { long m; Racine.TryGetValue(r.Key, out m); Console.WriteLine("  {0,-28} MFT {1,9:N0} MB   walk {2,9:N0} MB", r.Key, m >> 20, r.Value >> 20); }
    }

    static int Main(string[] a)
    {
        string l = a.Length > 0 ? a[0] : "C:";
        Console.WriteLine("=== {0} ({1} processors) ===", l, Environment.ProcessorCount);
        Table(l); if (a.Length > 1) return 0; Parcours(l); return 0;
    }
}
