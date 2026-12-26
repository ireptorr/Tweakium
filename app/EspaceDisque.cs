// Tweakium : moteur de la page « Espace disque ». Lit la taille de tous les fichiers d'un disque, en lecture seule.
// - Disque NTFS (presque tous les disques internes) : sa table des fichiers (la « MFT ») est lue d'un bloc, comme WizTree :
//   quelques secondes, même avec un million de fichiers. Seule cette table est lue sur le disque brut, jamais le contenu d'un
//   fichier. Il faut les droits administrateur, que Tweakium a déjà.
// - Autres disques (exFAT, FAT32, ReFS) ou table illisible : parcours normal des dossiers, plus lent.
// La place comptée est celle vraiment prise sur le disque (un fichier OneDrive resté en ligne compte pour 0, un fichier
// à plusieurs noms une seule fois).
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace Tweakium
{
    // ----- Types de fichiers : la couleur des blocs. L'ordre est celui de la légende et ne change jamais. -----
    public static class TypesFichiers
    {
        public const int Autres = 6, Nombre = 7;
        // Teintes choisies parmi celles de DESIGN.md pour rester distinctes deux à deux, daltonisme compris.
        public static readonly string[] Couleurs = { Teinte.VertNvidia, Teinte.Corail, Teinte.Ambre, Teinte.Menthe, Teinte.Bleu, Teinte.Orchidee, Teinte.Ardoise };
        public static readonly string[] Noms = { "Jeux", "Vidéos", "Photos et images", "Musique", "Programmes", "Archives", "Autres" };
        public static readonly string[] Glyphes = { "E7FC", "E714", "EB9F", "E8D6", "E756", "E7B8", "E8A5" };

        static readonly string[] extensions =
        {
            "pak vpk ucas utoc uasset umap ubulk bundle assets ress resource unity3d bsa ba2 esm wad client rpf forge cas toc sb arc big gcf ncf pck psarc dds ktx bnk wem rgssad gpk mpq casc idx1 pkg2 archive streamed fsb bik bk2 usm",
            "mp4 mkv avi mov wmv webm flv m4v mpg mpeg m2ts mts ts vob 3gp ogv insv lrv braw mxf",
            "jpg jpeg png gif bmp tif tiff webp heic heif avif raw cr2 cr3 nef arw dng orf rw2 raf psd psb ai svg ico xcf kra clip exr hdr tga",
            "mp3 flac wav m4a aac ogg opus wma aif aiff alac ape mid midi flp als cpr",
            "exe dll msi msp msix appx msixbundle appxbundle cab ocx drv com scr mui jar apk pdb lib obj o a so pyd pyc node nupkg whl class winmd efi cat manifest",
            "zip rar 7z gz tgz tar bz2 xz zst lz4 iso img wim esd swm vhd vhdx avhdx vmdk vdi qcow2 vmem bak old dmp mdmp sys_ tib gho ghs mdf nrg bin_ cue"
        };
        static readonly Dictionary<CleExtension, byte> parExtension = Construire();

        static Dictionary<CleExtension, byte> Construire()
        {
            var d = new Dictionary<CleExtension, byte>();
            for (int t = 0; t < extensions.Length; t++)
                foreach (string e in extensions[t].Split(' '))
                {
                    var k = new CleExtension();
                    if (k.Lire(e.ToCharArray(), 0, e.Length) && !d.ContainsKey(k)) d[k] = (byte)t;
                }
            return d;
        }

        public static byte De(CleExtension k)
        {
            byte t;
            return parExtension.TryGetValue(k, out t) ? t : (byte)Autres;
        }
        public static byte De(string nom)
        {
            var k = new CleExtension();
            return k.LireNom(nom.ToCharArray(), 0, nom.Length) ? De(k) : (byte)Autres;
        }
    }

    // Une extension de 1 à 16 lettres tient dans deux nombres : pas de texte à créer pour chaque fichier.
    public struct CleExtension : IEquatable<CleExtension>
    {
        const int Max = 16;
        ulong a, b;
        // Plus longue, avec un espace ou des lettres accentuées : c'est la fin d'une phrase, pas une extension.
        public bool Lire(char[] c, long debut, int n)
        {
            a = b = 0;
            if (n < 1 || n > Max) return false;
            for (int i = 0; i < n; i++)
            {
                char x = c[debut + i];
                if (x <= ' ' || x > 126) return false;
                if (x >= 'A' && x <= 'Z') x = (char)(x + 32);
                if (i < 8) a = (a << 8) | x; else b = (b << 8) | x;
            }
            return true;
        }
        // Ce qui suit le dernier point d'un nom de fichier (« .gitignore » n'a pas d'extension).
        public bool LireNom(char[] noms, long debut, int n)
        {
            for (int i = n - 1; i > 0 && i >= n - 1 - Max; i--)
                if (noms[debut + i] == '.') return Lire(noms, debut + i + 1, n - i - 1);
            return false;
        }
        public bool Equals(CleExtension x) { return a == x.a && b == x.b; }
        public override bool Equals(object o) { return o is CleExtension && Equals((CleExtension)o); }
        public override int GetHashCode() { return a.GetHashCode() * 31 + b.GetHashCode(); }
        public override string ToString()
        {
            string t = "";
            foreach (ulong k in new[] { a, b })
                for (int d = 56; d >= 0; d -= 8) { char x = (char)((k >> d) & 0xFF); if (x != 0) t += x; }
            return t;
        }
    }

    // Une extension présente sur le disque : sa place et son nombre de fichiers.
    public class ExtensionDisque
    {
        public string Nom;                  // « .mkv » ; vide : les fichiers sans extension
        public int Type;
        public long Place;
        public int Nombre;
        string description;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct InfosFichier
        {
            public IntPtr Icone;
            public int NumeroIcone;
            public uint Attributs;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string NomAffiche;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string NomType;
        }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SHGetFileInfoW(string chemin, uint attributs, ref InfosFichier i, int taille, uint options);

        // Comment Windows appelle ce type de fichier (« Fichier MKV », « Extension de l'application »). Aucun fichier n'est ouvert :
        // Windows répond d'après l'extension seule. Demandé seulement pour les lignes affichées.
        public string Description
        {
            get
            {
                if (description != null) return description;
                description = "";
                if (Nom.Length == 0) return description;
                var i = new InfosFichier();
                if (SHGetFileInfoW(Nom, 0x80 /* fichier ordinaire */, ref i, Marshal.SizeOf(typeof(InfosFichier)), 0x410 /* le nom du type, d'après l'extension */) != IntPtr.Zero) description = i.NomType ?? "";
                return description;
            }
        }
    }

    // ----- Un disque du PC -----
    public class DisquePC
    {
        public string Lettre;               // « C: »
        public string Nom, Format;          // nom donné au disque (vide sinon), « NTFS »
        public long Total, Libre;
        public bool Amovible, Systeme;
        public string Racine { get { return Lettre + "\\"; } }
        public long Pris { get { return Math.Max(0, Total - Libre); } }
        public bool Rapide { get { return string.Equals(Format, "NTFS", StringComparison.OrdinalIgnoreCase); } }
        public string Titre { get { return Lettre + (string.IsNullOrEmpty(Nom) ? "" : "  " + Nom); } }
    }

    // ----- L'arbre d'un disque analysé : des tableaux de nombres (un million de fichiers tient en moins de 200 Mo) -----
    public class ArbreDisque
    {
        public const byte Existe = 1, Dossier = 2, Lien = 4, Interne = 8;
        public string Lecteur;              // « C: »
        public string Format;
        public int R;                       // numéro de la racine
        public int N;                       // nombre de cases des tableaux
        public bool Rapide;                 // lu dans la table des fichiers
        public long Pris, Taille;           // place prise selon Windows, taille du disque
        public double Secondes;
        public int Refuses;                 // dossiers que Windows n'a pas laissé lire (parcours normal)
        internal byte[] etat, type, lgNom;
        internal int[] parent, enfant, suivant, fichiers, dossiers;
        internal uint[] modifie;            // secondes depuis 1970 (heure universelle), 0 : inconnu
        internal ushort[] extension;
        internal long[] place, total, posNom;
        internal char[] noms;
        public readonly long[] PlaceType = new long[TypesFichiers.Nombre];
        public readonly int[] NombreType = new int[TypesFichiers.Nombre];
        public readonly List<ExtensionDisque> Extensions = new List<ExtensionDisque>();   // la première : sans extension

        public bool EstDossier(int i) { return (etat[i] & Dossier) != 0; }
        public bool EstLien(int i) { return (etat[i] & Lien) != 0; }
        public bool EstInterne(int i) { return (etat[i] & Interne) != 0; }
        public bool Vivant(int i) { return i >= 0 && i < N && (etat[i] & Existe) != 0; }
        public long Octets(int i) { return total[i]; }
        public int Fichiers(int i) { return fichiers[i]; }
        public int Dossiers(int i) { return dossiers[i]; }            // tous ceux qu'il contient, à tous les étages
        public bool Vide(int i) { return enfant[i] < 0; }
        public int Extension(int i) { return extension[i]; }
        // Dernière modification (heure du PC). Pour un dossier : celle de son fichier modifié en dernier, comme WizTree.
        public DateTime? Modifie(int i)
        {
            if (modifie[i] == 0) return null;
            return Depart.AddSeconds(modifie[i]).ToLocalTime();
        }
        static readonly DateTime Depart = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        // Une date de Windows (dixièmes de microseconde depuis 1601).
        internal static uint EnSecondes(long date)
        {
            long s = (date - 116444736000000000L) / 10000000L;
            return s <= 0 || s > uint.MaxValue ? 0 : (uint)s;
        }
        public int Parent(int i) { return i == R ? -1 : parent[i]; }
        public int Type(int i) { return type[i]; }
        public string Nom(int i) { return i == R ? Lecteur + "\\" : new string(noms, (int)posNom[i], lgNom[i]); }

        public string Chemin(int i)
        {
            if (i == R) return Lecteur + "\\";
            var morceaux = new Stack<string>();
            while (i != R) { morceaux.Push(Nom(i)); i = parent[i]; }
            return Lecteur + "\\" + string.Join("\\", morceaux.ToArray());
        }

        // Ce que contient un dossier, du plus gros au plus petit.
        public List<int> Enfants(int d)
        {
            var l = new List<int>();
            for (int e = enfant[d]; e >= 0; e = suivant[e]) l.Add(e);
            l.Sort(delegate (int a, int b) { int c = total[b].CompareTo(total[a]); return c != 0 ? c : a.CompareTo(b); });
            return l;
        }
        public int EnfantNomme(int d, string nom)
        {
            for (int e = enfant[d]; e >= 0; e = suivant[e])
                if (lgNom[e] == nom.Length && string.Equals(Nom(e), nom, StringComparison.OrdinalIgnoreCase)) return e;
            return -1;
        }
        // Le numéro d'un chemin (« C:\Windows »), -1 s'il n'est pas dans l'arbre.
        public int Trouver(string chemin)
        {
            if (chemin == null || !chemin.StartsWith(Lecteur, StringComparison.OrdinalIgnoreCase)) return -1;
            int i = R;
            foreach (string m in chemin.Substring(Lecteur.Length).Split(new[] { '\\' }, StringSplitOptions.RemoveEmptyEntries))
            {
                i = EnfantNomme(i, m);
                if (i < 0) return -1;
            }
            return i;
        }
        public bool Dans(int i, int dossier)
        {
            while (i >= 0) { if (i == dossier) return true; i = Parent(i); }
            return false;
        }

        // Le plus gros fichier d'un dossier (-1 : vide). Son type est la couleur d'un dossier trop petit pour montrer ses fichiers.
        public int FichierDominant(int i)
        {
            while (i >= 0 && EstDossier(i))
            {
                int gros = -1;
                for (int e = enfant[i]; e >= 0; e = suivant[e]) if (gros < 0 || total[e] > total[gros]) gros = e;
                i = gros;
            }
            return i;
        }
        public int TypeDominant(int i) { i = FichierDominant(i); return i < 0 ? TypesFichiers.Autres : type[i]; }

        // Le numéro de l'extension d'un fichier, ajoutée à la liste la première fois.
        ushort NumeroExtension(Dictionary<CleExtension, ushort> connues, int i)
        {
            var k = new CleExtension();
            ushort x;
            if ((etat[i] & Interne) != 0 || !k.LireNom(noms, posNom[i], lgNom[i])) return 0;
            if (connues.TryGetValue(k, out x)) return x;
            if (Extensions.Count >= ushort.MaxValue) return 0;
            x = (ushort)Extensions.Count;
            Extensions.Add(new ExtensionDisque { Nom = "." + k, Type = TypesFichiers.De(k) });
            connues[k] = x;
            return x;
        }

        // Une date dans le futur (horloge déréglée, fichier mal daté) ne compte pas pour son dossier : elle cacherait les vraies.
        static uint Demain { get { return EnSecondes(DateTime.UtcNow.AddDays(1).ToFileTimeUtc()); } }

        // Une fois tous les éléments posés : les enfants de chaque dossier, puis les totaux des dossiers.
        internal void Relier()
        {
            enfant = new int[N]; suivant = new int[N]; total = new long[N]; fichiers = new int[N]; dossiers = new int[N]; type = new byte[N]; extension = new ushort[N];
            for (int i = 0; i < N; i++) { enfant[i] = -1; suivant[i] = -1; }
            for (int i = 0; i < N; i++)
            {
                if ((etat[i] & Existe) == 0 || i == R) continue;
                int p = parent[i];
                // Sans nom ou sans dossier au-dessus (fichier effacé pendant la lecture) : pas dans l'arbre.
                if (lgNom[i] == 0 || p < 0 || p >= N || (etat[p] & (Existe | Dossier)) != (Existe | Dossier)) { etat[i] = 0; continue; }
                suivant[i] = enfant[p];
                enfant[p] = i;
            }
            // Du haut vers le bas (chaque élément après son dossier), puis les totaux du bas vers le haut. Un élément qu'on
            // n'atteint pas depuis la racine n'est pas compté.
            var ordre = new int[N];
            int fin = 0;
            ordre[fin++] = R;
            for (int k = 0; k < fin; k++)
                for (int e = enfant[ordre[k]]; e >= 0; e = suivant[e]) ordre[fin++] = e;
            var atteint = new bool[N];
            var recent = new uint[N];       // par dossier : son fichier modifié en dernier
            var connues = new Dictionary<CleExtension, ushort>();
            Extensions.Clear();
            Extensions.Add(new ExtensionDisque { Nom = "", Type = TypesFichiers.Autres });
            uint demain = Demain;
            for (int k = fin - 1; k >= 0; k--)
            {
                int i = ordre[k];
                atteint[i] = true;
                total[i] += place[i];
                if ((etat[i] & Dossier) == 0)
                {
                    fichiers[i] = 1;
                    extension[i] = NumeroExtension(connues, i);
                    var x = Extensions[extension[i]];
                    x.Place += place[i];
                    x.Nombre++;
                    type[i] = (byte)x.Type;
                    PlaceType[x.Type] += place[i];
                    NombreType[x.Type]++;
                    if (modifie[i] < demain) recent[i] = modifie[i];
                }
                else if (recent[i] != 0) modifie[i] = recent[i];      // sinon (aucun fichier dedans) : sa propre date
                if (i == R) continue;
                int p = parent[i];
                total[p] += total[i];
                fichiers[p] += fichiers[i];
                if ((etat[i] & Dossier) != 0) dossiers[p] += dossiers[i] + 1;
                if (recent[i] > recent[p]) recent[p] = recent[i];
            }
            for (int i = 0; i < N; i++) if (!atteint[i]) etat[i] = 0;
        }

        // Les plus gros fichiers du disque (ou d'un type, ou d'une extension), ou tout ce dont le nom contient le texte, du plus gros
        // au plus petit.
        public List<int> PlusGros(int typeVoulu, string texte, int combien, out int trouves, int extensionVoulue = -1)
        {
            string q = string.IsNullOrEmpty(texte) ? null : texte.ToLowerInvariant();
            var tas = new SortedSet<long[]>(Comparer<long[]>.Create(delegate (long[] a, long[] b) { int c = a[0].CompareTo(b[0]); return c != 0 ? c : b[1].CompareTo(a[1]); }));
            trouves = 0;
            for (int i = 0; i < N; i++)
            {
                byte e = etat[i];
                if ((e & Existe) == 0 || i == R || (e & Interne) != 0) continue;
                bool dossier = (e & Dossier) != 0;
                if (q == null && dossier) continue;
                if (typeVoulu >= 0 && (dossier || type[i] != typeVoulu)) continue;
                if (extensionVoulue >= 0 && (dossier || extension[i] != extensionVoulue)) continue;
                if (q != null && !Contient(i, q)) continue;
                trouves++;
                if (tas.Count >= combien)
                {
                    if (total[i] <= tas.Min[0]) continue;
                    tas.Remove(tas.Min);
                }
                tas.Add(new[] { total[i], (long)i });
            }
            return tas.Reverse().Select(x => (int)x[1]).ToList();
        }
        bool Contient(int i, string q)
        {
            long d = posNom[i];
            int n = lgNom[i] - q.Length;
            for (int k = 0; k <= n; k++)
            {
                int j = 0;
                while (j < q.Length)
                {
                    char c = noms[d + k + j];
                    if (c >= 'A' && c <= 'Z') c = (char)(c + 32);
                    else if (c > 127) c = char.ToLowerInvariant(c);
                    if (c != q[j]) break;
                    j++;
                }
                if (j == q.Length) return true;
            }
            return false;
        }

        // Un élément parti (Corbeille, suppression) : retiré de l'arbre sans tout relire. versCorbeille : sa place est toujours
        // prise, mais dans la Corbeille du disque.
        public void Retirer(int i, bool versCorbeille)
        {
            if (!Vivant(i) || i == R) return;
            int p = parent[i];
            if (enfant[p] == i) enfant[p] = suivant[i];
            else for (int e = enfant[p]; e >= 0; e = suivant[e]) if (suivant[e] == i) { suivant[e] = suivant[i]; break; }
            int d = EstDossier(i) ? dossiers[i] + 1 : 0;
            Ajouter(p, -total[i], -fichiers[i], -d);
            int corbeille = versCorbeille ? EnfantNomme(R, "$Recycle.Bin") : -1;
            if (corbeille >= 0) Ajouter(corbeille, total[i], fichiers[i], d);
            // Le disque entier : ses fichiers ne sont plus trouvés par la recherche ni par type.
            var pile = new Stack<int>();
            pile.Push(i);
            while (pile.Count > 0)
            {
                int x = pile.Pop();
                for (int e = enfant[x]; e >= 0; e = suivant[e]) pile.Push(e);
                if ((etat[x] & Dossier) == 0)
                {
                    PlaceType[type[x]] -= place[x];
                    NombreType[type[x]]--;
                    Extensions[extension[x]].Place -= place[x];
                    Extensions[extension[x]].Nombre--;
                }
                etat[x] = 0;
            }
            Redater(p);
            if (!versCorbeille) Pris = Math.Max(0, Pris - total[i]);
        }
        void Ajouter(int d, long octets, int f, int sous)
        {
            while (d >= 0) { total[d] += octets; fichiers[d] += f; dossiers[d] += sous; d = Parent(d); }
        }
        // Un fichier est parti : la dernière modification de ses dossiers est peut-être plus ancienne.
        void Redater(int d)
        {
            uint demain = Demain;
            for (; d >= 0; d = Parent(d))
            {
                uint m = 0;
                for (int e = enfant[d]; e >= 0; e = suivant[e])
                    if (modifie[e] > m && modifie[e] < demain && (!EstDossier(e) || fichiers[e] > 0)) m = modifie[e];
                if (m != 0) modifie[d] = m;
            }
        }
        // La Corbeille vient d'être vidée.
        public void ViderCorbeille()
        {
            int c = EnfantNomme(R, "$Recycle.Bin");
            if (c < 0) return;
            long avant = total[c];
            while (enfant[c] >= 0) Retirer(enfant[c], false);
            // Ce qui y était arrivé depuis la lecture (Retirer(…, true)) n'a pas d'élément : le reste part d'un coup.
            Pris = Math.Max(0, Pris - total[c]);
            Ajouter(c, -total[c], -fichiers[c], -dossiers[c]);
            Programme.Trace("Espace disque : Corbeille vidée, " + U.Taille(avant));
        }
    }

    // ----- Où en est une analyse (lu par la page pendant qu'elle avance) -----
    public class SuiviAnalyse
    {
        public volatile bool Arreter;
        public volatile int Elements;       // fichiers et dossiers déjà lus
        long octets;
        public long But;                    // octets attendus (table des fichiers, ou place prise)
        public long Octets { get { return Interlocked.Read(ref octets); } }
        public void Ajouter(long n) { Interlocked.Add(ref octets, n); }
        public void Recommencer(long but) { Interlocked.Exchange(ref octets, 0); But = but; Elements = 0; }
        public double Part { get { return But <= 0 ? -1 : Math.Min(1, Octets / (double)But); } }
    }

    public static class EspaceDisque
    {
        public const string Cle = "Espace disque", Glyphe = "EDA2";

        // ===================== Les disques du PC =====================
        // Disques internes et clés USB prêts. Pas les lecteurs réseau ni les CD.
        public static List<DisquePC> Disques()
        {
            var l = new List<DisquePC>();
            string sys = LecteurSysteme;
            foreach (var d in DriveInfo.GetDrives())
            {
                try
                {
                    if (d.DriveType != DriveType.Fixed && d.DriveType != DriveType.Removable) continue;
                    if (!d.IsReady || d.TotalSize <= 0) continue;
                    l.Add(new DisquePC
                    {
                        Lettre = d.Name.Substring(0, 2), Nom = d.VolumeLabel, Format = d.DriveFormat, Total = d.TotalSize, Libre = d.TotalFreeSpace,
                        Amovible = d.DriveType == DriveType.Removable, Systeme = string.Equals(d.Name.Substring(0, 2), sys, StringComparison.OrdinalIgnoreCase)
                    });
                }
                catch (Exception e) { Programme.Trace("Espace disque : " + d.Name + " ignoré : " + e.Message); }
            }
            return l.OrderBy(x => x.Systeme ? 0 : 1).ThenBy(x => x.Lettre, StringComparer.OrdinalIgnoreCase).ToList();
        }
        public static string LecteurSysteme { get { return Environment.GetFolderPath(Environment.SpecialFolder.Windows).Substring(0, 2); } }

        // ===================== Analyse =====================
        // null si l'analyse a été arrêtée.
        public static ArbreDisque Analyser(DisquePC d, SuiviAnalyse s)
        {
            var t = Stopwatch.StartNew();
            ArbreDisque a = null;
            if (d.Rapide)
            {
                try { using (var v = new Volume(d.Lettre)) a = LireTable(v, d.Lettre, s); }
                catch (Exception e)
                {
                    a = null;
                    Programme.Trace("Espace disque : table des fichiers de " + d.Lettre + " illisible (" + e.Message + "), parcours normal des dossiers");
                }
            }
            if (s.Arreter) return null;
            if (a == null) { s.Recommencer(d.Pris); a = Parcourir(d.Lettre, d.Lettre, s); }
            if (a == null || s.Arreter) return null;
            a.Format = d.Format;
            a.Pris = d.Pris;
            a.Taille = d.Total;
            a.Secondes = t.Elapsed.TotalSeconds;
            Programme.Trace("Espace disque : " + d.Lettre + " (" + d.Format + ") " + (a.Rapide ? "par la table des fichiers" : "par les dossiers") + " en " + t.ElapsedMilliseconds + " ms, "
                            + a.Fichiers(a.R) + " fichiers, " + U.Taille(a.Octets(a.R)) + " trouvés sur " + U.Taille(a.Pris) + (a.Refuses > 0 ? ", " + a.Refuses + " dossiers refusés" : ""));
            return a;
        }

        // ===================== Lecture de la table des fichiers (NTFS) =====================
        // D'où viennent les octets : le disque, ou une image de disque pour les essais.
        public interface IVolume
        {
            void Infos(out int cluster, out int fiche, out long longueurTable, out long debutTable);
            void Lire(long position, byte[] tampon, int n);
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern SafeFileHandle CreateFileW(string nom, uint acces, uint partage, IntPtr securite, uint creation, uint options, IntPtr modele);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool DeviceIoControl(SafeFileHandle h, uint code, IntPtr entree, int tailleEntree, byte[] sortie, int tailleSortie, out int rendu, IntPtr o);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool ReadFile(SafeFileHandle h, IntPtr tampon, int taille, out int lu, IntPtr o);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool SetFilePointerEx(SafeFileHandle h, long position, IntPtr nouvelle, int mode);

        const int Bloc = 4 << 20;

        // Le disque lui-même, ouvert en lecture seule et sans passer par le cache de Windows (qui serait rempli pour rien).
        class Volume : IVolume, IDisposable
        {
            readonly SafeFileHandle h;
            IntPtr brut, aligne;            // sans le cache, Windows veut une mémoire alignée

            public Volume(string lettre)
            {
                h = CreateFileW(@"\\.\" + lettre, 0x80000000 /* GENERIC_READ */, 7 /* partagé avec tous */, IntPtr.Zero, 3 /* OPEN_EXISTING */, 0x20000000 /* NO_BUFFERING */, IntPtr.Zero);
                if (h.IsInvalid) throw new System.ComponentModel.Win32Exception();
                brut = Marshal.AllocHGlobal(Bloc + 4096);
                aligne = new IntPtr((brut.ToInt64() + 4095) & ~4095L);
            }
            public void Infos(out int cluster, out int fiche, out long longueurTable, out long debutTable)
            {
                var o = new byte[128];
                int rendu;
                if (!DeviceIoControl(h, 0x90064 /* FSCTL_GET_NTFS_VOLUME_DATA */, IntPtr.Zero, 0, o, o.Length, out rendu, IntPtr.Zero)) throw new System.ComponentModel.Win32Exception();
                cluster = BitConverter.ToInt32(o, 44);
                fiche = BitConverter.ToInt32(o, 48);
                longueurTable = BitConverter.ToInt64(o, 56);
                debutTable = BitConverter.ToInt64(o, 64) * cluster;
            }
            public void Lire(long position, byte[] tampon, int n)
            {
                int lu;
                if (!SetFilePointerEx(h, position, IntPtr.Zero, 0)) throw new System.ComponentModel.Win32Exception();
                if (!ReadFile(h, aligne, n, out lu, IntPtr.Zero)) throw new System.ComponentModel.Win32Exception();
                if (lu != n) throw new EndOfStreamException("lecture incomplète");
                Marshal.Copy(aligne, tampon, 0, n);
            }
            public void Dispose()
            {
                h.Dispose();
                if (brut != IntPtr.Zero) { Marshal.FreeHGlobal(brut); brut = IntPtr.Zero; }
            }
        }

        // Les morceaux de disque où est rangé un fichier : { position, longueur } en octets. Une liste de « tailles » compactes :
        // un octet dit combien d'octets font la longueur (à droite) et le déplacement (à gauche, signé).
        static List<long[]> Morceaux(byte[] t, int p, int fin, int cluster)
        {
            var l = new List<long[]>();
            long position = 0;
            while (p < fin && t[p] != 0)
            {
                int nl = t[p] & 15, nd = t[p] >> 4;
                p++;
                if (nl == 0 || nl > 8 || nd == 0 || nd > 8 || p + nl + nd > fin) throw new InvalidDataException("morceaux illisibles");
                long n = 0, d = 0;
                for (int i = 0; i < nl; i++) n |= (long)t[p + i] << (8 * i);
                p += nl;
                for (int i = 0; i < nd; i++) d |= (long)t[p + i] << (8 * i);
                if (nd < 8 && (t[p + nd - 1] & 0x80) != 0) d |= -1L << (8 * nd);
                p += nd;
                position += d;
                if (n <= 0 || position < 0) throw new InvalidDataException("morceaux illisibles");
                l.Add(new[] { position * cluster, n * cluster });
            }
            return l;
        }

        // Chaque secteur d'une fiche finit par un numéro de contrôle à la place de ses deux derniers octets : on les remet.
        static bool Reparer(byte[] t, int o, int fiche)
        {
            int u = o + BitConverter.ToUInt16(t, o + 4), n = BitConverter.ToUInt16(t, o + 6) - 1;
            if (n < 1 || u + 2 * n + 2 > o + fiche || fiche % n != 0) return false;
            int pas = fiche / n;
            byte a = t[u], b = t[u + 1];
            for (int i = 1; i <= n; i++)
            {
                int f = o + i * pas - 2;
                if (t[f] != a || t[f + 1] != b) return false;
                t[f] = t[u + 2 * i];
                t[f + 1] = t[u + 2 * i + 1];
            }
            return true;
        }

        class Lecture
        {
            public ArbreDisque A;
            public long FinNoms;
            public int Cluster, Fiche;
            // Suites de la table quand elle est en beaucoup de morceaux : numéro du 1er bloc -> morceaux.
            public readonly Dictionary<long, List<long[]>> Suites = new Dictionary<long, List<long[]>>();
            public readonly List<AutreNom> AutresNoms = new List<AutreNom>();
        }
        // Un fichier à plusieurs noms (liens physiques) : les noms après le premier.
        struct AutreNom { public int I, Parent; public long Pos; public byte Lg; }

        // Presque tous les fichiers de Windows ont deux noms : un dans WinSxS (la réserve de composants), un là où il sert (System32,
        // Fonts…). Un fichier n'est compté qu'une fois : là où il sert, sinon ces dossiers paraîtraient vides et WinSxS énorme.
        static void ChoisirNoms(Lecture x)
        {
            var a = x.A;
            foreach (var n in x.AutresNoms)
            {
                if ((a.etat[n.I] & ArbreDisque.Existe) == 0 || !DansWinSxS(a, a.parent[n.I]) || DansWinSxS(a, n.Parent)) continue;
                a.parent[n.I] = n.Parent; a.posNom[n.I] = n.Pos; a.lgNom[n.I] = n.Lg;
            }
        }
        static bool DansWinSxS(ArbreDisque a, int d)
        {
            for (int tours = 0; d >= 0 && d < a.N && d != a.R && tours < 64; d = a.parent[d], tours++)
                if (EstNomme(a, d, "WinSxS") && a.parent[d] >= 0 && a.parent[a.parent[d]] == a.R) return true;
            return false;
        }
        static bool EstNomme(ArbreDisque a, int i, string nom)
        {
            if (a.lgNom[i] != nom.Length) return false;
            for (int k = 0; k < nom.Length; k++) if (char.ToUpperInvariant(a.noms[a.posNom[i] + k]) != char.ToUpperInvariant(nom[k])) return false;
            return true;
        }

        public static ArbreDisque LireTable(IVolume v, string lettre, SuiviAnalyse s)
        {
            int cluster, fiche;
            long longueur, debut;
            v.Infos(out cluster, out fiche, out longueur, out debut);
            if (fiche < 512 || cluster < fiche || cluster % fiche != 0 || longueur / fiche > 200000000) throw new InvalidDataException("table inattendue (bloc " + cluster + ", fiche " + fiche + ")");
            int n = (int)(longueur / fiche);
            s.Recommencer(longueur);
            var a = new ArbreDisque { Lecteur = lettre, R = 5, N = n, Rapide = true };
            a.etat = new byte[n]; a.lgNom = new byte[n]; a.parent = new int[n]; a.place = new long[n]; a.posNom = new long[n]; a.modifie = new uint[n];
            a.noms = new char[Math.Max(1 << 16, Math.Min(n, 40000000) * 24)];
            var x = new Lecture { A = a, Cluster = cluster, Fiche = fiche };
            var t = new byte[Bloc];

            // La fiche 0 est celle de la table elle-même : où sont ses morceaux.
            v.Lire(debut, t, Math.Max(cluster, 4096));
            if (BitConverter.ToInt32(t, 0) != 0x454C4946 || !Reparer(t, 0, fiche)) throw new InvalidDataException("1re fiche illisible");
            List<long[]> morceaux = null;
            for (int o = BitConverter.ToUInt16(t, 0x14); o + 8 < fiche && BitConverter.ToInt32(t, o) != -1; )
            {
                int lg = BitConverter.ToInt32(t, o + 4);
                if (lg <= 0) break;
                if (BitConverter.ToInt32(t, o) == 0x80 && t[o + 9] == 0 && t[o + 8] != 0) morceaux = Morceaux(t, o + BitConverter.ToUInt16(t, o + 0x20), Math.Min(o + lg, fiche), cluster);
                o += lg;
            }
            if (morceaux == null || morceaux.Count == 0) throw new InvalidDataException("table introuvable");

            int num = 0;
            long lus = 0;                   // octets de la table déjà lus : le numéro du bloc suivant
            while (num < n)
            {
                foreach (var m in morceaux)
                    for (long fait = 0; fait < m[1] && num < n; )
                    {
                        if (s.Arreter) return null;
                        int q = (int)Math.Min(Bloc, m[1] - fait);
                        v.Lire(m[0] + fait, t, q);
                        for (int o = 0; o + fiche <= q && num < n; o += fiche, num++)
                        {
                            if (BitConverter.ToInt32(t, o) != 0x454C4946) continue;    // « FILE » ; sinon fiche jamais servie
                            try { if (Reparer(t, o, fiche)) LireFiche(x, t, o, num); }
                            catch (ArgumentException) { }                             // fiche abîmée : sautée
                            catch (IndexOutOfRangeException) { }
                        }
                        fait += q;
                        s.Ajouter(q);
                        s.Elements = num;
                    }
                lus += morceaux.Sum(m => m[1]);
                if (num >= n) break;
                // Table en très nombreux morceaux : la suite était décrite dans une fiche déjà lue.
                if (!x.Suites.TryGetValue(lus / cluster, out morceaux) || morceaux.Count == 0) throw new InvalidDataException("table incomplète (" + num + " fiches sur " + n + ")");
            }
            a.etat[5] |= ArbreDisque.Existe | ArbreDisque.Dossier;
            ChoisirNoms(x);
            a.Relier();
            return a;
        }

        static void LireFiche(Lecture x, byte[] t, int o, int num)
        {
            var a = x.A;
            int drapeaux = BitConverter.ToUInt16(t, o + 0x16);
            if ((drapeaux & 1) == 0) return;                                          // fichier effacé
            // Un fichier très morcelé ou à beaucoup de noms déborde sur d'autres fiches, qui disent à quelle fiche elles appartiennent.
            // (Numéro de fiche sur 6 octets, puis numéro de version : la fiche 0, celle de la table, n'est donc jamais un 0 tout court.)
            long reference = BitConverter.ToInt64(t, o + 0x20), principale = reference & 0xFFFFFFFFFFFFL;
            bool suite = reference != 0;
            int i = !suite ? num : principale < a.N ? (int)principale : -1;
            if (i < 0) return;
            if (!suite)
            {
                // Les 24 premières fiches sont celles de Windows ($MFT, $LogFile…). La 5 est la racine du disque.
                a.etat[i] |= (byte)(ArbreDisque.Existe | ((drapeaux & 2) != 0 ? ArbreDisque.Dossier : 0) | (num < 24 && num != 5 ? ArbreDisque.Interne : 0));
            }
            int fin = o + Math.Min(BitConverter.ToInt32(t, o + 0x18), x.Fiche);
            for (int p = o + BitConverter.ToUInt16(t, o + 0x14); p + 0x18 <= fin; )
            {
                int genre = BitConverter.ToInt32(t, p), lg = BitConverter.ToInt32(t, p + 4);
                if (genre == -1 || lg < 0x18 || p + lg > o + x.Fiche) break;
                if (t[p + 8] != 0)
                {
                    // Rangé hors de la fiche : sa place, écrite une fois, dans son premier morceau.
                    long premier = BitConverter.ToInt64(t, p + 0x10);
                    if (premier == 0)
                    {
                        // Compressé ou creux : la place vraiment prise est à part. Fiche 8 : la liste des blocs abîmés, un fichier creux
                        // aussi grand que le disque.
                        bool creux = (BitConverter.ToUInt16(t, p + 0x0C) & 0x8001) != 0 && BitConverter.ToUInt16(t, p + 0x20) >= 0x48;
                        if (i != 8) a.place[i] += Math.Max(0, BitConverter.ToInt64(t, p + (creux ? 0x40 : 0x28)));
                    }
                    else if (i == 0 && genre == 0x80 && t[p + 9] == 0)
                    {
                        x.Suites[premier] = Morceaux(t, p + BitConverter.ToUInt16(t, p + 0x20), p + lg, x.Cluster);
                    }
                }
                else if (genre == 0x10)
                {
                    // Ses dates : création, puis dernière modification du contenu.
                    if (!suite) a.modifie[i] = ArbreDisque.EnSecondes(BitConverter.ToInt64(t, p + BitConverter.ToUInt16(t, p + 0x14) + 8));
                }
                else if (genre == 0x30)
                {
                    int f = p + BitConverter.ToUInt16(t, p + 0x14);
                    byte lgNom = t[f + 0x40];
                    // 2 : nom court du temps de MS-DOS, le vrai nom est à côté. Un fichier à plusieurs noms (liens physiques) n'est
                    // compté qu'une fois : ChoisirNoms garde le bon.
                    if (t[f + 0x41] != 2 && lgNom > 0)
                    {
                        long pr = BitConverter.ToInt64(t, f) & 0xFFFFFFFFFFFFL;
                        int pere = pr < a.N ? (int)pr : -1;
                        if (x.FinNoms + lgNom > a.noms.Length) Array.Resize(ref a.noms, (int)Math.Min(2000000000L / 2, a.noms.Length * 3L / 2));
                        for (int k = 0, c = f + 0x42; k < lgNom; k++, c += 2) a.noms[x.FinNoms + k] = (char)(t[c] | t[c + 1] << 8);
                        if (a.lgNom[i] == 0) { a.parent[i] = pere; a.posNom[i] = x.FinNoms; a.lgNom[i] = lgNom; }
                        else x.AutresNoms.Add(new AutreNom { I = i, Parent = pere, Pos = x.FinNoms, Lg = lgNom });
                        x.FinNoms += lgNom;
                    }
                }
                else if (genre == 0xC0)
                {
                    // Lien vers un autre endroit (jonction, lien symbolique). Les autres marques de ce genre (OneDrive, compression de
                    // Windows) ne changent rien ici.
                    int m = p + BitConverter.ToUInt16(t, p + 0x14);
                    uint marque = BitConverter.ToUInt32(t, m);
                    if (marque == 0xA0000003 || marque == 0xA000000C) a.etat[i] |= ArbreDisque.Lien;
                }
                p += lg;
            }
        }

        // ===================== Parcours normal des dossiers =====================
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode, Pack = 4)]
        struct ElementTrouve
        {
            public uint Attributs;
            public long Cree, Lu, Ecrit;
            public uint TailleHaut, TailleBas, Marque, Reserve;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string Nom;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 14)] public string NomCourt;
        }
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern IntPtr FindFirstFileExW(string chemin, int niveau, out ElementTrouve d, int operation, IntPtr filtre, int options);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool FindNextFileW(IntPtr h, out ElementTrouve d);
        [DllImport("kernel32.dll")] static extern bool FindClose(IntPtr h);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern uint GetCompressedFileSizeW(string chemin, out uint haut);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool GetDiskFreeSpaceW(string racine, out uint secteurs, out uint octets, out uint libres, out uint total);

        // Tableaux qui grandissent : on ne sait pas d'avance combien de fichiers il y a.
        class Recolte
        {
            public readonly List<byte> Etat = new List<byte>(), LgNom = new List<byte>();
            public readonly List<int> Parent = new List<int>();
            public readonly List<long> Place = new List<long>(), PosNom = new List<long>();
            public readonly List<uint> Modifie = new List<uint>();
            public char[] Noms = new char[1 << 16];
            public int FinNoms;
            public int Ajouter(string nom, int parent, byte etat, long place, uint modifie)
            {
                int n = Math.Min(255, nom.Length);
                if (FinNoms + n > Noms.Length) Array.Resize(ref Noms, Noms.Length * 2);
                nom.CopyTo(0, Noms, FinNoms, n);
                Etat.Add(etat); LgNom.Add((byte)n); Parent.Add(parent); Place.Add(place); PosNom.Add(FinNoms); Modifie.Add(modifie);
                FinNoms += n;
                return Etat.Count - 1;
            }
        }

        // racine : « D: », ou un dossier (essais). Plusieurs dossiers à la fois.
        public static ArbreDisque Parcourir(string racine, string lecteur, SuiviAnalyse s)
        {
            uint a1, b1, c1, d1;
            long bloc = 4096;
            if (GetDiskFreeSpaceW(Path.GetPathRoot(racine + "\\"), out a1, out b1, out c1, out d1) && a1 > 0 && b1 > 0) bloc = (long)a1 * b1;
            var r = new Recolte();
            r.Ajouter("", -1, ArbreDisque.Existe | ArbreDisque.Dossier, 0, 0);
            var file = new BlockingCollection<KeyValuePair<int, string>>(new ConcurrentStack<KeyValuePair<int, string>>());
            int reste = 1, refuses = 0;
            file.Add(new KeyValuePair<int, string>(0, @"\\?\" + racine));
            var fils = new List<Thread>();
            for (int k = 0; k < Math.Max(4, Math.Min(12, Environment.ProcessorCount)); k++)
            {
                var th = new Thread(delegate ()
                {
                    var trouves = new List<ElementTrouve>();
                    var places = new List<long>();
                    foreach (var dossier in file.GetConsumingEnumerable())
                    {
                        try
                        {
                            trouves.Clear(); places.Clear();
                            if (!s.Arreter && !Lister(dossier.Value, bloc, trouves, places)) Interlocked.Increment(ref refuses);
                            var sous = new List<KeyValuePair<int, string>>();
                            long somme = 0;
                            lock (r)
                            {
                                for (int i = 0; i < trouves.Count; i++)
                                {
                                    var e = trouves[i];
                                    bool estDossier = (e.Attributs & 0x10) != 0;
                                    // Un lien (jonction, lien symbolique) n'est pas suivi : ce qu'il montre est compté ailleurs.
                                    bool lien = (e.Attributs & 0x400) != 0 && (e.Marque == 0xA0000003 || e.Marque == 0xA000000C);
                                    int num = r.Ajouter(e.Nom, dossier.Key, (byte)(ArbreDisque.Existe | (estDossier ? ArbreDisque.Dossier : 0) | (lien ? ArbreDisque.Lien : 0)), places[i], ArbreDisque.EnSecondes(e.Ecrit));
                                    somme += places[i];
                                    if (estDossier && !lien) sous.Add(new KeyValuePair<int, string>(num, dossier.Value + "\\" + e.Nom));
                                }
                                s.Elements = r.Etat.Count;
                            }
                            s.Ajouter(somme);
                            Interlocked.Add(ref reste, sous.Count);
                            foreach (var x in sous) file.Add(x);
                        }
                        catch (Exception e) { Programme.Trace("Espace disque : " + dossier.Value + " : " + e.Message); }
                        finally { if (Interlocked.Decrement(ref reste) == 0) file.CompleteAdding(); }
                    }
                });
                th.IsBackground = true;
                th.Start();
                fils.Add(th);
            }
            foreach (var th in fils) th.Join();
            if (s.Arreter) return null;
            var a = new ArbreDisque { Lecteur = lecteur, R = 0, N = r.Etat.Count, Refuses = refuses };
            a.etat = r.Etat.ToArray(); a.lgNom = r.LgNom.ToArray(); a.parent = r.Parent.ToArray(); a.place = r.Place.ToArray(); a.posNom = r.PosNom.ToArray(); a.modifie = r.Modifie.ToArray(); a.noms = r.Noms;
            a.Relier();
            return a;
        }

        static bool Lister(string dossier, long bloc, List<ElementTrouve> trouves, List<long> places)
        {
            ElementTrouve d;
            IntPtr h = FindFirstFileExW(dossier + "\\*", 1 /* sans le nom court */, out d, 0, IntPtr.Zero, 2 /* gros paquets */);
            if (h == new IntPtr(-1)) return Marshal.GetLastWin32Error() == 2;          // racine vide d'une clé USB
            try
            {
                do
                {
                    if (d.Nom == "." || d.Nom == "..") continue;
                    trouves.Add(d);
                    long taille = ((long)d.TailleHaut << 32) | d.TailleBas, place = 0;
                    if ((d.Attributs & 0x10) == 0 && taille > 0)
                    {
                        if ((d.Attributs & 0x401000) != 0) place = 0;                  // resté en ligne (OneDrive)
                        else if ((d.Attributs & 0xA00) != 0)                          // compressé ou creux
                        {
                            uint haut, bas = GetCompressedFileSizeW(dossier + "\\" + d.Nom, out haut);
                            place = bas == 0xFFFFFFFF && Marshal.GetLastWin32Error() != 0 ? taille : ((long)haut << 32) | bas;
                        }
                        else place = (taille + bloc - 1) / bloc * bloc;
                    }
                    places.Add(place);
                } while (FindNextFileW(h, out d));
            }
            finally { FindClose(h); }
            return true;
        }
    }
}
