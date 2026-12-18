// Tweakium : ce que Tweakium sait de ton matériel en plus de Materiel (mémoire, écrans, processeur), et les conseils
// qui en découlent. Rien ne dépend du PC de quelqu'un en particulier : tout est lu sur le PC où Tweakium tourne.
// Sert à la page Diagnostic (« Ce qui freine ton PC ») et à cacher les réglages qui feraient du tort sur ce matériel.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace Tweakium
{
    public class Barrette { public double Go; public int Vitesse, VitesseReglee, Type; public string Emplacement = ""; }
    public class EcranPC { public string Nom = ""; public int Largeur, Hauteur, Hz, HzMax; }
    public class TemperatureGpu { public string Nom = ""; public double Degres; }

    // Une ligne de conseil : un titre, une phrase, l'importance (couleur) et un bouton facultatif.
    // Corriger (au lieu de Clic) : le bouton règle le problème hors du fil de la fenêtre ; réussi, la ligne passe au vert
    // avec TitreFait et TexteFait.
    public class Conseil
    {
        public string Titre, Texte, Couleur, TexteBouton, Glyphe;
        public Action Clic;
        public Func<bool> Corriger;
        public string TitreFait, TexteFait;
    }

    public static class PC
    {
        // ----- Mémoire, processeur (à partir de ce que Materiel a déjà lu) -----
        public static double MemoireGo
        {
            get
            {
                var m = Regex.Match(Materiel.Memoire ?? "", @"(\d+(?:[.,]\d+)?)");
                double v;
                return m.Success && double.TryParse(m.Groups[1].Value.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out v) ? v : 0;
            }
        }

        // Ryzen 9 X3D (7900X3D, 7950X3D, 9900X3D, 9950X3D) : deux blocs de cœurs, un seul a le grand cache.
        public static bool X3DDeuxBlocs { get { return Regex.IsMatch(Materiel.Processeur ?? "", @"Ryzen 9 \d{4}X3D", RegexOptions.IgnoreCase); } }
        public static bool X3D { get { return Regex.IsMatch(Materiel.Processeur ?? "", @"\d{4}X3D", RegexOptions.IgnoreCase); } }

        // Processeur à deux sortes de cœurs (Intel de 12e génération et plus, Core Ultra) : lu auprès de Windows.
        static int hybride = -1;
        public static bool CpuHybride
        {
            get
            {
                if (hybride < 0) { try { hybride = ClassesDeCoeurs() > 1 ? 1 : 0; } catch { hybride = 0; } }
                return hybride == 1;
            }
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool GetLogicalProcessorInformationEx(int relation, IntPtr buffer, ref uint longueur);

        // Nombre de classes d'efficacité différentes parmi les cœurs (1 = tous pareils, 2 = cœurs performance + économie).
        static int ClassesDeCoeurs()
        {
            uint lg = 0;
            GetLogicalProcessorInformationEx(0, IntPtr.Zero, ref lg);
            if (lg == 0) return 1;
            IntPtr buf = Marshal.AllocHGlobal((int)lg);
            try
            {
                if (!GetLogicalProcessorInformationEx(0, buf, ref lg)) return 1;
                var classes = new HashSet<byte>();
                int pos = 0;
                while (pos < lg)
                {
                    IntPtr p = new IntPtr(buf.ToInt64() + pos);
                    int taille = Marshal.ReadInt32(p, 4);
                    if (taille <= 0) break;
                    // PROCESSOR_RELATIONSHIP : Flags (octet 8), EfficiencyClass (octet 9).
                    classes.Add(Marshal.ReadByte(p, 9));
                    pos += taille;
                }
                return Math.Max(1, classes.Count);
            }
            finally { Marshal.FreeHGlobal(buf); }
        }

        // ----- Barrettes de mémoire (WMI) -----
        public static List<Barrette> Barrettes()
        {
            var l = new List<Barrette>();
            using (var s = new ManagementObjectSearcher("SELECT Capacity, Speed, ConfiguredClockSpeed, SMBIOSMemoryType, DeviceLocator FROM Win32_PhysicalMemory"))
            using (var res = s.Get())
                foreach (ManagementObject o in res)
                    using (o)
                    {
                        var b = new Barrette();
                        try { b.Go = Convert.ToDouble(o["Capacity"], CultureInfo.InvariantCulture) / 1073741824.0; } catch { }
                        try { b.Vitesse = Convert.ToInt32(o["Speed"], CultureInfo.InvariantCulture); } catch { }
                        try { b.VitesseReglee = Convert.ToInt32(o["ConfiguredClockSpeed"], CultureInfo.InvariantCulture); } catch { }
                        try { b.Type = Convert.ToInt32(o["SMBIOSMemoryType"], CultureInfo.InvariantCulture); } catch { }
                        try { b.Emplacement = Convert.ToString(o["DeviceLocator"]) ?? ""; } catch { }
                        if (b.Go > 0) l.Add(b);
                    }
            return l;
        }
        public static string NomType(int t) { return t == 26 ? "DDR4" : t == 34 ? "DDR5" : t == 24 ? "DDR3" : t == 35 ? "LPDDR5" : t == 30 ? "LPDDR4" : ""; }

        // ----- Écrans : fréquence actuelle et la plus haute possible à la même définition -----
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct DISPLAY_DEVICE
        {
            public int cb;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
            public int StateFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
        }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
            public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
            public int dmFields, dmPositionX, dmPositionY, dmDisplayOrientation, dmDisplayFixedOutput;
            public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
            public short dmLogPixels;
            public int dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
            public int dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
        }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern bool EnumDisplayDevices(string lpDevice, uint iDevNum, ref DISPLAY_DEVICE lpDisplayDevice, uint dwFlags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern bool EnumDisplaySettings(string deviceName, int modeNum, ref DEVMODE devMode);

        public static List<EcranPC> Ecrans()
        {
            var l = new List<EcranPC>();
            for (uint i = 0; i < 16; i++)
            {
                var d = new DISPLAY_DEVICE(); d.cb = Marshal.SizeOf(d);
                if (!EnumDisplayDevices(null, i, ref d, 0)) break;
                if ((d.StateFlags & 1) == 0) continue;   // pas relié au bureau
                var actuel = new DEVMODE(); actuel.dmSize = (short)Marshal.SizeOf(actuel);
                if (!EnumDisplaySettings(d.DeviceName, -1, ref actuel)) continue;   // -1 = réglage actuel
                var e = new EcranPC { Largeur = actuel.dmPelsWidth, Hauteur = actuel.dmPelsHeight, Hz = actuel.dmDisplayFrequency, HzMax = actuel.dmDisplayFrequency };
                var m = new DEVMODE(); m.dmSize = (short)Marshal.SizeOf(m);
                for (int k = 0; k < 2000 && EnumDisplaySettings(d.DeviceName, k, ref m); k++)
                    if (m.dmPelsWidth == e.Largeur && m.dmPelsHeight == e.Hauteur && m.dmDisplayFrequency > e.HzMax) e.HzMax = m.dmDisplayFrequency;
                var mon = new DISPLAY_DEVICE(); mon.cb = Marshal.SizeOf(mon);
                string nom = EnumDisplayDevices(d.DeviceName, 0, ref mon, 0) ? (mon.DeviceString ?? "") : "";
                e.Nom = "Écran " + (l.Count + 1) + (nom.Length > 0 && !Regex.IsMatch(nom, "Generic|générique", RegexOptions.IgnoreCase) ? " (" + nom + ")" : "");
                l.Add(e);
            }
            return l;
        }

        // ----- Température des cartes graphiques, comme le Gestionnaire des tâches (toutes marques, sans pilote en plus) -----
        [StructLayout(LayoutKind.Sequential)]
        struct D3DKMT_ENUMADAPTERS2 { public uint NumAdapters; public IntPtr pAdapters; }
        [StructLayout(LayoutKind.Sequential)]
        struct D3DKMT_QUERYADAPTERINFO { public uint hAdapter; public int Type; public IntPtr pPrivateDriverData; public uint PrivateDriverDataSize; }
        [StructLayout(LayoutKind.Sequential)]
        struct D3DKMT_CLOSEADAPTER { public uint hAdapter; }
        [DllImport("gdi32.dll")] static extern int D3DKMTEnumAdapters2(ref D3DKMT_ENUMADAPTERS2 p);
        [DllImport("gdi32.dll")] static extern int D3DKMTQueryAdapterInfo(ref D3DKMT_QUERYADAPTERINFO p);
        [DllImport("gdi32.dll")] static extern int D3DKMTCloseAdapter(ref D3DKMT_CLOSEADAPTER p);
        const int KMTQAITYPE_ADAPTERPERFDATA = 62;
        const int TailleAdapterInfo = 20;   // hAdapter, LUID, NumOfSources, bPrecisePresentRegionsPreferred

        public static List<TemperatureGpu> TemperaturesGpu()
        {
            var l = new List<TemperatureGpu>();
            // Cartes Nvidia : nvidia-smi est installé avec le pilote et donne le nom exact.
            try
            {
                string smi = System.IO.Path.Combine(Environment.SystemDirectory, "nvidia-smi.exe");
                if (Materiel.Nvidia && System.IO.File.Exists(smi))
                    foreach (string ligne in Silencieux.Executer(smi, "--query-gpu=name,temperature.gpu --format=csv,noheader,nounits", 8000))
                    {
                        var p = ligne.Split(',');
                        double t;
                        if (p.Length >= 2 && double.TryParse(p[1].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out t))
                            l.Add(new TemperatureGpu { Nom = p[0].Trim(), Degres = t });
                    }
            }
            catch { }
            if (l.Count > 0) return l;
            // Autres cartes (AMD, Intel) : la même lecture que le Gestionnaire des tâches.
            try
            {
                var e = new D3DKMT_ENUMADAPTERS2();
                if (D3DKMTEnumAdapters2(ref e) != 0 || e.NumAdapters == 0) return l;
                e.pAdapters = Marshal.AllocHGlobal((int)(e.NumAdapters * TailleAdapterInfo));
                try
                {
                    if (D3DKMTEnumAdapters2(ref e) != 0) return l;
                    var noms = Materiel.CartesGraphiques.Where(n => !Regex.IsMatch(n, "Basic|Remote|Virtual|Parsec|Meta", RegexOptions.IgnoreCase)).ToList();
                    for (int i = 0; i < e.NumAdapters; i++)
                    {
                        uint h = (uint)Marshal.ReadInt32(e.pAdapters, i * TailleAdapterInfo);
                        IntPtr donnees = Marshal.AllocHGlobal(64);
                        try
                        {
                            for (int k = 0; k < 64; k++) Marshal.WriteByte(donnees, k, 0);
                            var q = new D3DKMT_QUERYADAPTERINFO { hAdapter = h, Type = KMTQAITYPE_ADAPTERPERFDATA, pPrivateDriverData = donnees, PrivateDriverDataSize = 64 };
                            if (D3DKMTQueryAdapterInfo(ref q) == 0)
                            {
                                double t = Marshal.ReadInt32(donnees, 56) / 10.0;   // dixièmes de degré
                                if (t > 5 && t < 130) l.Add(new TemperatureGpu { Degres = t });
                            }
                        }
                        finally
                        {
                            Marshal.FreeHGlobal(donnees);
                            var c = new D3DKMT_CLOSEADAPTER { hAdapter = h };
                            try { D3DKMTCloseAdapter(ref c); } catch { }
                        }
                    }
                    for (int i = 0; i < l.Count; i++)
                        l[i].Nom = l.Count == noms.Count ? noms[i] : (l.Count == 1 ? "Carte graphique" : "Carte graphique " + (i + 1));
                }
                finally { Marshal.FreeHGlobal(e.pAdapters); }
            }
            catch (Exception ex) { Programme.Trace("Température de la carte graphique : " + ex.Message); }
            return l;
        }

        public static bool SurBatterie
        {
            get { try { return System.Windows.Forms.SystemInformation.PowerStatus.PowerLineStatus == System.Windows.Forms.PowerLineStatus.Offline; } catch { return false; } }
        }

        public static bool Windows10 { get { int b = Build; return b > 0 && b < 22000; } }
        public static int Build { get { int b; return int.TryParse(Reg.Chaine(@"HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuildNumber") ?? "", out b) ? b : 0; } }

        // Windows est-il installé sur un disque dur (et pas un SSD) ?
        public static bool SystemeSurDisqueDur()
        {
            try
            {
                string lettre = (Environment.GetEnvironmentVariable("SystemDrive") ?? "C:").TrimEnd(':', '\\');
                using (var s = new ManagementObjectSearcher(@"root\Microsoft\Windows\Storage", "SELECT DiskNumber FROM MSFT_Partition WHERE DriveLetter='" + lettre + "'"))
                using (var res = s.Get())
                    foreach (ManagementObject p in res)
                        using (p)
                        {
                            string num = Convert.ToString(p["DiskNumber"], CultureInfo.InvariantCulture);
                            using (var s2 = new ManagementObjectSearcher(@"root\Microsoft\Windows\Storage", "SELECT MediaType FROM MSFT_PhysicalDisk WHERE DeviceId='" + num + "'"))
                            using (var res2 = s2.Get())
                                foreach (ManagementObject d in res2) using (d) return Convert.ToString(d["MediaType"], CultureInfo.InvariantCulture) == "3";
                        }
            }
            catch { }
            return false;
        }
    }

    public static class Conseils
    {
        // Réglages qui feraient du tort sur ce matériel : cachés (comme « pas de carte Nvidia »), avec la raison.
        public static string Incompatibilite(Reglage t)
        {
            if (t == null) return null;
            string id = t.Id ?? "";
            if (PC.X3DDeuxBlocs)
            {
                if (id == "PlanUltime" || id == "CAP_PerfUltimes")
                    return "Sur un Ryzen 9 X3D (deux blocs de cœurs), le pilote d'AMD a besoin du plan « Équilibré » pour mettre les jeux sur les cœurs à grand cache. Ce plan l'en empêcherait.";
                if (id == "WU_WPFToggleGameMode")
                    return "Sur un Ryzen 9 X3D, le Mode Jeu sert au pilote d'AMD à repérer les jeux.";
                if ((t.Appx ?? "").IndexOf("XboxGamingOverlay", StringComparison.OrdinalIgnoreCase) >= 0)
                    return "Sur un Ryzen 9 X3D, la Game Bar sert au pilote d'AMD à repérer les jeux et à les mettre sur les bons cœurs.";
            }
            if (id == "JeuxFenetre" && PC.Build > 0 && PC.Build < 22621)
                return "Ce réglage existe à partir de Windows 11 22H2.";
            if (id == "TIW_PetiteBarre" && PC.Build > 0 && PC.Build < 26100)
                return "Les petits boutons de la barre des tâches existent à partir de Windows 11 24H2.";
            // Portable : la batterie et la veille prolongée comptent (les profils les laissent déjà de côté).
            if (Materiel.Portable)
            {
                if (id == "Hibernation" || id == "CAP_VeillePro")
                    return "Sur un PC portable, la veille prolongée protège ton travail quand la batterie est presque vide : garde-la.";
                if (id == "PlanUltime" || id == "CAP_PerfUltimes" || id == "EconomiesUSB" || id == "CAP_TIW_PowerThrottling")
                    return "Sur un PC portable, ce réglage vide la batterie plus vite et fait chauffer.";
            }
            double go = PC.MemoireGo;
            if (go > 0)
            {
                if (id == "CompressionMemoire" && go < 15)   // 16 Go affichent ~15,9 Go
                    return "Avec " + Math.Round(go) + " Go de mémoire, la compression aide Windows quand la mémoire se remplit : garde-la.";
                if (id == "WU_WPFTweaksSvcHostSplitting" && go >= 15)
                    return "Utile seulement avec 12 Go de mémoire ou moins.";
            }
            return null;
        }

        static Conseil C(string couleur, string glyphe, string titre, string texte) { return new Conseil { Couleur = couleur, Glyphe = glyphe, Titre = titre, Texte = texte }; }
        static Conseil C(string couleur, string glyphe, string titre, string texte, string bouton, Action clic) { var c = C(couleur, glyphe, titre, texte); c.TexteBouton = bouton; c.Clic = clic; return c; }

        // Conseils pour ce PC (à appeler hors du fil de la fenêtre : lectures WMI). Les plus utiles d'abord.
        public static List<Conseil> Calculer(List<EcranPC> ecrans, List<Barrette> barrettes)
        {
            var l = new List<Conseil>();
            // Écran réglé plus bas que ce qu'il sait faire : le cas le plus courant, et le plus gros gain visible.
            foreach (var e in ecrans)
                if (e.HzMax >= 75 && e.HzMax > e.Hz + 2)
                    l.Add(C(Coul.Orange, "E7F4", e.Nom + " : réglé sur " + e.Hz + " Hz, il peut aller jusqu'à " + e.HzMax + " Hz",
                        "Tu ne vois que " + e.Hz + " images par seconde à l'écran, même si ton jeu en calcule plus. Choisis " + e.HzMax + " Hz dans Paramètres > Affichage > Affichage avancé > Fréquence d'actualisation. Avec un câble HDMI ancien, passe en DisplayPort si la fréquence n'apparaît pas.",
                        "Ouvrir l'affichage avancé", delegate { U.Lancer("ms-settings:display-advanced", null); }));
            bool portable = Materiel.Portable;
            if (barrettes.Count > 0)
            {
                var b0 = barrettes[0];
                int reglee = barrettes.Max(b => b.VitesseReglee > 0 ? b.VitesseReglee : b.Vitesse);
                string type = PC.NomType(b0.Type);
                bool base_ = (b0.Type == 26 && reglee > 0 && reglee <= 2400) || (b0.Type == 34 && reglee > 0 && reglee <= 4800);
                if (base_ && !portable)
                    l.Add(C(Coul.Orange, "E950", "Mémoire à la vitesse de base (" + type + " à " + reglee + " MHz)",
                        "Si tes barrettes sont vendues pour plus (3200 ou 3600 en DDR4, 6000 en DDR5…), active le profil XMP (Intel) ou EXPO (AMD) dans le BIOS. C'est souvent un vrai gain dans les jeux limités par le processeur. Si le PC devient instable ensuite (gels, écrans bleus), remets le réglage d'avant."));
                if (barrettes.Count == 1)
                    l.Add(C(Coul.Orange, "E950", "Une seule barrette de mémoire",
                        "La mémoire tourne en « simple canal » : deux fois moins de débit qu'avec deux barrettes. Dans les jeux limités par le processeur, ça peut coûter beaucoup d'images par seconde. Ajouter une deuxième barrette identique est l'un des meilleurs gains pour le prix."));
            }
            double go = PC.MemoireGo;
            if (go > 0 && go < 12)
                l.Add(C(Coul.Orange, "E964", Math.Round(go) + " Go de mémoire : peu pour les jeux récents",
                    "Garde le fichier d'échange et la compression de la mémoire (Tweakium ne les coupe pas sur ce PC). Ferme le navigateur et Discord pendant les parties, et coupe ce qui démarre avec Windows (page Programmes au démarrage). Passer à 16 Go change vraiment les choses."));
            if (PC.SystemeSurDisqueDur())
                l.Add(C(Coul.Orange, "EDA2", "Windows est sur un disque dur",
                    "C'est le plus gros frein possible : démarrage, chargements et petites saccades. Un SSD, même d'entrée de gamme, change tout. En attendant, garde le service SysMain : il précharge tes applis."));
            // Minuteries du démarrage posées par un script ou un tweaker (bcdedit) : à remettre comme Windows d'origine.
            var minuteries = MinuteriesDemarrage.ConseilDiagnostic();
            if (minuteries != null) l.Add(minuteries);
            if (PC.X3DDeuxBlocs)
                l.Add(C(Coul.Sous, "E950", "Ryzen 9 X3D : aide Windows à mettre les jeux sur les bons cœurs",
                    "Seul un de tes deux blocs de cœurs a le grand cache qui accélère les jeux. Installe le pilote chipset d'AMD (il contient « 3D V-Cache Performance Optimizer »), garde le plan d'alimentation Équilibré, et laisse la Game Bar et le Mode Jeu activés : c'est ainsi que Windows reconnaît un jeu. Tweakium cache les réglages qui l'en empêcheraient.",
                    "Pilotes chipset d'AMD", delegate { U.Lien("https://www.amd.com/fr/support/download/drivers.html"); }));
            if (PC.CpuHybride)
                l.Add(C(Coul.Sous, "E950", "Processeur à deux sortes de cœurs (performance et économie)",
                    (PC.Windows10 ? "Windows 10 répartit mal le travail sur ce type de processeur : Windows 11 est nettement mieux adapté. " : "") +
                    "Laisse le Mode Jeu activé et ne force pas l'affinité ni la priorité des jeux : Windows met déjà le jeu sur les bons cœurs. Sur certains Intel de 12e à 14e génération, Intel APO (Application Optimization) ajoute des images par seconde dans quelques jeux pris en charge."));
            if (portable)
                l.Add(C(Coul.Sous, "E83F", PC.SurBatterie ? "Portable sur batterie en ce moment" : "PC portable",
                    "Pour jouer, branche le chargeur : sur batterie, le processeur et la carte graphique sont bridés. Choisis le mode d'alimentation « Performances optimales » dans Paramètres > Système > Alimentation. Si ton portable a deux cartes graphiques, vérifie que le jeu utilise la plus puissante (Paramètres > Affichage > Graphiques).",
                    "Ouvrir les paramètres graphiques", delegate { U.Lancer("ms-settings:display-advancedgraphics", null); }));
            return l;
        }
    }
}
