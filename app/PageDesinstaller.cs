// Tweakium : page « Désinstaller ».
// 1. Lance le désinstalleur officiel du logiciel et le suit jusqu'à sa vraie fin, même quand il se relance ailleurs ou passe la main
//    (SuiviDesinstalleur.cs) : dès qu'il a fini, la recherche des restes démarre toute seule.
// 2. Cherche ce qu'il a laissé : dossiers, raccourcis, registre, lancement auto, types de fichiers et liens, clic droit,
//    composants COM, tâches planifiées, services, règles du pare-feu.
// 3. Montre tout (coché = lié à coup sûr) et ne supprime qu'après confirmation :
//    fichiers et dossiers dans la Corbeille, registre / tâches / services sauvegardés avant dans C:\ProgramData\Tweakium\Desinstallations.
// Garde-fous : jamais un dossier de Windows, un dossier système connu, une racine de disque, un dossier qui contient un autre logiciel installé.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace Tweakium
{
    // ----- Un logiciel de la liste « Applications installées » -----
    public class LogicielInstalle
    {
        public string Nom, Editeur = "", Version = "", Dossier = "", FichierIcone, Commande = "", Cle, CleNom = "", CodeMsi;
        public int IconeIndex;
        public long Taille;
        public DateTime? Date;
        public bool Msi, Utilisateur, Bits32, DossierInstall, Casse;
        public System.Windows.Media.ImageSource Image;
        public string Cherche = "";
        // Pas de désinstalleur utilisable : on propose seulement de retirer ce qui reste.
        public bool SansDesinstalleur { get { return Casse || (string.IsNullOrEmpty(Commande) && string.IsNullOrEmpty(CodeMsi)); } }
    }

    public static class Installes
    {
        static readonly string[] Racines =
        {
            @"HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
            @"HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall",
            @"HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall"
        };

        // Fil de fond : lit la liste et prépare les icônes.
        public static List<LogicielInstalle> Lire()
        {
            var res = new List<LogicielInstalle>();
            var vus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string racine in Racines)
            {
                try
                {
                    using (var k = Reg.Ouvrir(racine))
                    {
                        if (k == null) continue;
                        foreach (string sc in k.GetSubKeyNames())
                        {
                            try
                            {
                                using (var s = k.OpenSubKey(sc))
                                {
                                    if (s == null) continue;
                                    var l = Depuis(s, racine, sc);
                                    if (l == null || !vus.Add(l.Nom + "|" + l.Version)) continue;
                                    res.Add(l);
                                }
                            }
                            catch { }
                        }
                    }
                }
                catch { }
            }
            foreach (var l in res)
            {
                try { l.Image = IconeFichier.Lire(l.FichierIcone, l.IconeIndex); } catch { }
            }
            return res;
        }

        static string S(RegistryKey k, string n)
        {
            try { object o = k.GetValue(n); return o == null ? "" : Convert.ToString(o, CultureInfo.InvariantCulture).Trim(); }
            catch { return ""; }
        }
        static int? I(RegistryKey k, string n)
        {
            try { object o = k.GetValue(n); if (o is int) return (int)o; return null; }
            catch { return null; }
        }

        static LogicielInstalle Depuis(RegistryKey s, string racine, string sc)
        {
            string nom = Texte.Lire(S(s, "DisplayName"));
            if (string.IsNullOrEmpty(nom)) return null;
            if (I(s, "SystemComponent") == 1) return null;
            if (S(s, "ParentKeyName").Length > 0) return null;
            if (Regex.IsMatch(S(s, "ReleaseType"), "Update|Hotfix|Service Pack", RegexOptions.IgnoreCase)) return null;
            if (Regex.IsMatch(nom, @"\(KB\d{6,}\)|^KB\d{6,}$", RegexOptions.IgnoreCase)) return null;

            var l = new LogicielInstalle();
            l.Nom = nom;
            l.Editeur = Texte.Lire(S(s, "Publisher"));
            l.Version = S(s, "DisplayVersion");
            l.Cle = racine + "\\" + sc;
            l.CleNom = sc;
            l.Utilisateur = racine.StartsWith("HKCU", StringComparison.OrdinalIgnoreCase);
            l.Bits32 = racine.IndexOf("WOW6432Node", StringComparison.OrdinalIgnoreCase) >= 0;
            l.Commande = S(s, "UninstallString");
            l.Msi = I(s, "WindowsInstaller") == 1;
            if (l.Msi && Regex.IsMatch(sc, @"^\{[0-9A-Fa-f\-]{36}\}$")) l.CodeMsi = sc;
            else
            {
                var m = Regex.Match(l.Commande, @"msiexec(\.exe)?\s.*?/[IX]\s*(\{[0-9A-Fa-f\-]{36}\})", RegexOptions.IgnoreCase);
                if (m.Success) { l.CodeMsi = m.Groups[2].Value; l.Msi = true; }
            }
            if (string.IsNullOrEmpty(l.CodeMsi) && l.Commande.Length > 0)
            {
                // Désinstalleur introuvable sur le disque : entrée « cassée ».
                string exe = Desinstalleur.Fichier(l.Commande);
                if (exe != null && Path.IsPathRooted(exe) && !File.Exists(exe)) l.Casse = true;
            }
            int? t = I(s, "EstimatedSize");
            if (t.HasValue && t.Value > 0) l.Taille = (long)t.Value * 1024;
            string d = S(s, "InstallDate");
            DateTime dt;
            if (d.Length == 8 && DateTime.TryParseExact(d, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dt)) l.Date = dt;

            // Icône : « chemin,numéro ».
            string ic = Environment.ExpandEnvironmentVariables(S(s, "DisplayIcon"));
            int idx = 0;
            var mi = Regex.Match(ic, @"^(.*?),\s*(-?\d+)$");
            if (mi.Success) { ic = mi.Groups[1].Value; int.TryParse(mi.Groups[2].Value, out idx); }
            ic = ic.Trim().Trim('"');
            l.FichierIcone = ic.Length > 0 ? ic : null;
            l.IconeIndex = idx;

            // Dossier d'installation : celui indiqué par le logiciel, sinon celui de son icône ou de son désinstalleur
            // (dans ce cas seulement s'il porte le nom du logiciel, pour ne jamais viser un dossier partagé).
            string loc = S(s, "InstallLocation").Trim('"');
            if (loc.Length > 0 && Restes.DossierAppli(loc)) { l.Dossier = Restes.Plein(loc); l.DossierInstall = true; }
            else
            {
                var mots = Restes.MotsCles(l);
                foreach (string f in new[] { l.FichierIcone, Desinstalleur.Fichier(l.Commande) })
                {
                    string dd = Restes.DossierDe(f);
                    if (dd != null && Restes.Correspond(Restes.Norm(Path.GetFileName(dd)), mots) > 0) { l.Dossier = dd; break; }
                }
            }
            if (!l.Date.HasValue && !string.IsNullOrEmpty(l.Dossier))
            {
                try { if (Directory.Exists(l.Dossier)) l.Date = Directory.GetCreationTime(l.Dossier); } catch { }
            }
            l.Cherche = (l.Nom + " " + l.Editeur).ToLowerInvariant();
            return l;
        }
    }

    // ----- Lancer le désinstalleur officiel -----
    public static class Desinstalleur
    {
        public static bool Separer(string commande, out string exe, out string args)
        {
            exe = null; args = "";
            string c = Environment.ExpandEnvironmentVariables(commande ?? "").Trim();
            if (c.Length == 0) return false;
            var m = Regex.Match(c, "^\"([^\"]+)\"\\s*(.*)$");
            if (m.Success) { exe = m.Groups[1].Value; args = m.Groups[2].Value.Trim(); return true; }
            m = Regex.Match(c, @"^(.+?\.exe)(\s+.*)?$", RegexOptions.IgnoreCase);
            if (m.Success) { exe = m.Groups[1].Value; args = m.Groups[2].Value.Trim(); return true; }
            int i = c.IndexOf(' ');
            exe = i < 0 ? c : c.Substring(0, i);
            args = i < 0 ? "" : c.Substring(i + 1).Trim();
            return true;
        }
        public static string Fichier(string commande)
        {
            string e, a;
            return Separer(commande, out e, out a) ? e : null;
        }
        public static bool Commande(LogicielInstalle l, out string exe, out string args)
        {
            exe = null; args = "";
            if (!string.IsNullOrEmpty(l.CodeMsi))
            {
                exe = Path.Combine(Environment.SystemDirectory, "msiexec.exe");
                args = "/x " + l.CodeMsi;
                return true;
            }
            return Separer(l.Commande, out exe, out args);
        }

    }

    // ----- Un reste trouvé -----
    public class Reste
    {
        public string Type;          // Dossier, Raccourci, Clé, Valeur, Tâche, Service, Pare-feu
        public string Chemin;        // chemin du fichier, de la clé, de la tâche, ou programme de la règle
        public string Nom = "";      // nom de la valeur, du service ou de la règle
        public string Brut = "";     // programme de la règle du pare-feu tel qu'il est écrit
        public string Affiche, Info = "";
        public bool Sur, Perso;
        public long Taille = -1;
        public CheckBox Case;
    }

    public class Bilan
    {
        public int Ok;
        public long Libere;
        public bool Simulation;
        public string Sauvegarde;
        public List<string> Echecs = new List<string>();
    }

    public static class Restes
    {
        const StringComparison OIC = StringComparison.OrdinalIgnoreCase;
        public static string DossierSauvegardes { get { return Path.Combine(Programme.Dossier, "Desinstallations"); } }

        // Mots trop vagues pour reconnaître un logiciel.
        static readonly HashSet<string> Generiques = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "app","apps","application","applications","bin","client","common","current","data","default","desktop","driver","drivers",
            "edition","files","free","game","games","install","installer","launcher","live","main","plugin","plugins","portable","pro",
            "program","programs","release","runtime","service","services","setup","shared","software","stable","system","temp","tools",
            "uninstall","update","updater","user","users","version","windows","microsoft","x64","x86","64bit","32bit","the","and","for",
            "beta","lite","home","standard","professional","premium","plus","studio","helper","manager","center","centre","suite"
        };
        // Noms de dossiers et de clés qu'on ne supprime jamais (partagés par plusieurs logiciels ou par Windows).
        static readonly HashSet<string> Interdits = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "microsoft","windows","windowsnt","commonfiles","packages","programs","temp","tmp","windowsapps","installer","packagecache",
            "google","mozilla","nvidia","nvidiacorporation","intel","intelcorporation","amd","realtek","adobe","apple","appleinc",
            "applecomputerinc","oracle","javasoft","users","public","default","defaultuser","startmenu","programdata","appdata","local",
            "locallow","roaming","desktop","documents","downloads","onedrive","system32","syswow64","windowspowershell","microsoftnet",
            "dotnet","nuget","crashdumps","virtualstore","d3dscache","programfiles","programfilesx86","classes","policies","wow6432node",
            "clients","registeredapplications","odbc","description","hardware","sam","security","system","setup","khronos","fonts"
        };

        // ---------- Mots-clés ----------
        public static string Norm(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder();
            foreach (char c in s.Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                char x = char.ToLowerInvariant(c);
                if ((x >= 'a' && x <= 'z') || (x >= '0' && x <= '9')) sb.Append(x);
            }
            return sb.ToString();
        }

        // « Mozilla Firefox 133.0 (x64 fr) » -> « Mozilla Firefox ».
        public static string SansVersion(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            string t = Regex.Replace(s, @"\([^)]*\)|\[[^\]]*\]", " ");
            t = Regex.Replace(t, @"\b(x64|x86|amd64|arm64|64[- ]?bits?|32[- ]?bits?|version)\b", " ", RegexOptions.IgnoreCase);
            t = Regex.Replace(t, @"(?<=^|\s)[vV]?\d+([.,_\-]\d+)*[a-z]?(?=\s|$)", " ");
            t = Regex.Replace(t, @"\s+", " ").Trim(' ', '-', '–', '—', ':', ',');
            return t;
        }

        public static List<string> MotsCles(LogicielInstalle l)
        {
            var r = new List<string>();
            Action<string> aj = delegate (string s)
            {
                s = Norm(s);
                if (s.Length >= 3 && !Generiques.Contains(s) && !Interdits.Contains(s) && !r.Contains(s)) r.Add(s);
            };
            string sv = SansVersion(l.Nom);
            aj(sv);
            aj(l.Nom);
            // « Google Chrome » par « Google LLC » -> aussi « Chrome ».
            string ed = (l.Editeur ?? "").Trim();
            int esp = ed.IndexOf(' ');
            string premier = esp > 0 ? ed.Substring(0, esp) : ed;
            if (premier.Length >= 2 && sv.StartsWith(premier + " ", OIC)) aj(sv.Substring(premier.Length + 1));
            if (l.DossierInstall && !string.IsNullOrEmpty(l.Dossier)) aj(Path.GetFileName(l.Dossier.TrimEnd('\\')));
            string cn = l.CleNom ?? "";
            if (cn.EndsWith("_is1", OIC)) cn = cn.Substring(0, cn.Length - 4);
            if (!Regex.IsMatch(cn, @"^\{?[0-9A-Fa-f\-]{32,36}\}?$")) aj(SansVersion(cn));
            return r;
        }

        // Dossiers ou clés « éditeur » où chercher le logiciel (C:\Program Files\Google\Chrome…).
        public static List<string> MotsEditeur(string editeur)
        {
            var r = new List<string>();
            if (string.IsNullOrEmpty(editeur)) return r;
            Action<string> aj = delegate (string s) { s = Norm(s); if (s.Length >= 3 && !r.Contains(s)) r.Add(s); };
            aj(editeur);
            string sans = Regex.Replace(editeur, @"[,.]?\s*\b(inc|llc|ltd|limited|corp|corporation|co|company|gmbh|ag|ab|bv|sa|sas|sarl|srl|plc|software|technologies|technology|games|entertainment|studios?|group|interactive)\b\.?", " ", RegexOptions.IgnoreCase);
            aj(sans);
            string premier = editeur.Trim().Split(' ', ',')[0];
            if (Norm(premier).Length >= 4) aj(premier);
            return r;
        }

        // 2 = même nom, 1 = nom proche (même nom suivi d'un numéro ou d'un mot comme « data »), 0 = rien à voir.
        static readonly Regex SuiteProche = new Regex("^(\\d+|x64|x86|64|32|bit|64bit|32bit|beta|data|userdata|user|launcher|updater|update|cache|setup|installer|helper|service)$");
        public static int Correspond(string n, List<string> K)
        {
            if (string.IsNullOrEmpty(n)) return 0;
            int r = 0;
            foreach (string k in K)
            {
                if (n == k) return 2;
                if (k.Length >= 4 && n.Length > k.Length && n.StartsWith(k, StringComparison.Ordinal) && SuiteProche.IsMatch(n.Substring(k.Length))) r = 1;
            }
            return r;
        }
        static int CorrespondDebut(string n, List<string> K)
        {
            if (string.IsNullOrEmpty(n)) return 0;
            foreach (string k in K) if (n == k || (k.Length >= 4 && n.StartsWith(k, StringComparison.Ordinal))) return 1;
            return 0;
        }

        // ---------- Chemins ----------
        public static string Plein(string p)
        {
            if (string.IsNullOrEmpty(p)) return null;
            try
            {
                p = Environment.ExpandEnvironmentVariables(p.Trim().Trim('"').Trim());
                if (p.Length < 3 || !Path.IsPathRooted(p)) return null;
                return Path.GetFullPath(p).TrimEnd('\\');
            }
            catch { return null; }
        }
        public static bool Dans(string chemin, string dossier)
        {
            string c = Plein(chemin), d = Plein(dossier);
            if (c == null || d == null || d.Length <= 3) return false;
            return string.Equals(c, d, OIC) || c.StartsWith(d + "\\", OIC);
        }

        static List<string> proteges, interieurs;
        static readonly object verrou = new object();
        static void Preparer()
        {
            lock (verrou)
            {
                if (proteges != null) return;
                var p = new List<string>();
                var i = new List<string>();
                Action<string> P = delegate (string s) { s = Plein(s); if (s != null && !p.Contains(s, StringComparer.OrdinalIgnoreCase)) p.Add(s); };
                Action<string> I = delegate (string s) { s = Plein(s); if (s != null && !i.Contains(s, StringComparer.OrdinalIgnoreCase)) i.Add(s); };
                // Tous les dossiers spéciaux de Windows (Bureau, Documents, Program Files, AppData, menu Démarrer…).
                foreach (Environment.SpecialFolder f in Enum.GetValues(typeof(Environment.SpecialFolder)))
                {
                    try { P(Environment.GetFolderPath(f)); } catch { }
                }
                string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string profil = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                try { P(Path.Combine(Path.GetDirectoryName(local), "LocalLow")); } catch { }
                try { P(Path.GetDirectoryName(profil)); } catch { }
                P(Path.Combine(profil, "Saved Games"));
                P(Path.Combine(profil, "Downloads"));
                P(Path.Combine(local, "Programs"));
                P(Path.Combine(local, "Temp"));
                P(Path.GetTempPath());
                P(Path.Combine(roaming, @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar"));
                P(Environment.GetEnvironmentVariable("OneDrive"));
                P(Environment.GetEnvironmentVariable("PUBLIC"));
                // Jamais rien à l'intérieur de ces dossiers.
                I(Environment.GetFolderPath(Environment.SpecialFolder.Windows));
                I(Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFiles));
                I(Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFilesX86));
                I(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "WindowsApps"));
                I(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Windows Defender"));
                I(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Microsoft\Windows Defender"));
                I(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Package Cache"));
                I(Environment.GetEnvironmentVariable("OneDrive"));
                I(Programme.Dossier);
                try { if (!string.IsNullOrEmpty(Programme.Exe)) { string d = Path.GetDirectoryName(Programme.Exe); P(d); I(d); } } catch { }
                string sys = Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows)) ?? "C:\\";
                I(Path.Combine(sys, "$Recycle.Bin"));
                I(Path.Combine(sys, "System Volume Information"));
                I(Path.Combine(sys, "Recovery"));
                proteges = p;
                interieurs = i;
            }
        }

        // Garde-fou commun à tout ce qui touche au disque.
        public static bool CheminSur(string chemin)
        {
            Preparer();
            string f = Plein(chemin);
            if (f == null || f.Length <= 3) return false;
            if (!Regex.IsMatch(f, @"^[A-Za-z]:\\[^\\]")) return false;            // pas de chemin réseau
            foreach (string p in proteges)
                if (string.Equals(f, p, OIC) || p.StartsWith(f + "\\", OIC)) return false;   // dossier spécial, ou un de ses parents
            foreach (string i in interieurs)
                if (string.Equals(f, i, OIC) || f.StartsWith(i + "\\", OIC)) return false;
            if (Regex.IsMatch(f, @"\\(WindowsApps|WinSxS|System32|SysWOW64)(\\|$)", RegexOptions.IgnoreCase)) return false;
            if (Interdits.Contains(Norm(Path.GetFileName(f)))) return false;
            try { if ((File.GetAttributes(f) & FileAttributes.ReparsePoint) != 0) return false; } catch { }
            return true;
        }

        public static bool DossierAppli(string d)
        {
            string f = Plein(d);
            if (f == null) return false;
            try { if (!Directory.Exists(f)) return false; } catch { return false; }
            if (!CheminSur(f)) return false;
            return !Regex.IsMatch(f, @"\\(Package Cache|InstallShield Installation Information|Installer|Temp|Downloads)(\\|$)", RegexOptions.IgnoreCase);
        }

        // Dossier d'un exe (en remontant d'un sous-dossier « uninstall », « bin », « app-1.2.3 »…).
        public static string DossierDe(string fichier)
        {
            string f = Plein(fichier);
            if (f == null || !Regex.IsMatch(f, @"\.(exe|ico|dll)$", RegexOptions.IgnoreCase)) return null;
            string d;
            try { d = Path.GetDirectoryName(f); } catch { return null; }
            for (int i = 0; i < 2 && !string.IsNullOrEmpty(d); i++)
            {
                if (Regex.IsMatch(Path.GetFileName(d), @"^(_?uninst.*|uninstall.*|bin|bin64|x64|x86|win64|win32|app-[\d.]+|current)$", RegexOptions.IgnoreCase))
                    d = Path.GetDirectoryName(d);
                else break;
            }
            return DossierAppli(d) ? Plein(d) : null;
        }

        static long TailleDossier(string d)
        {
            long t = 0;
            int budget = 150000;
            var pile = new Stack<string>();
            pile.Push(d);
            while (pile.Count > 0 && budget > 0)
            {
                string c = pile.Pop();
                try { foreach (var f in new DirectoryInfo(c).EnumerateFiles()) { t += f.Length; budget--; } } catch { }
                try
                {
                    foreach (var s in new DirectoryInfo(c).EnumerateDirectories())
                        if ((s.Attributes & FileAttributes.ReparsePoint) == 0) pile.Push(s.FullName);
                }
                catch { }
            }
            return t;
        }

        static IEnumerable<string> SousDossiers(string d)
        {
            try
            {
                return new DirectoryInfo(d).GetDirectories()
                    .Where(x => (x.Attributes & FileAttributes.ReparsePoint) == 0)
                    .Select(x => x.FullName).ToList();
            }
            catch { return new string[0]; }
        }

        static string Lisible(string cle) { return Regex.Replace(cle ?? "", @"^(HK\w+):\\", "$1\\"); }

        // ---------- Recherche (fil STA : raccourcis, tâches et pare-feu passent par COM) ----------
        // autres = { dossier, nom } des autres logiciels installés.
        public static List<Reste> Chercher(LogicielInstalle l, List<string[]> autres, bool force, bool toutDecocher)
        {
            Preparer();
            var res = new List<Reste>();
            var K = MotsCles(l);
            var KP = MotsEditeur(l.Editeur);
            string dossier = Plein(l.Dossier);
            if (dossier != null && !CheminSur(dossier)) dossier = null;
            var sw = Stopwatch.StartNew();

            // 1. Dossier d'installation.
            if (dossier != null && Directory.Exists(dossier)) AjouterDossier(res, dossier, true, "Dossier d'installation", false, autres);

            // 2. Dossiers qui portent le nom du logiciel (directement, ou dans le dossier de l'éditeur).
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string profil = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var racines = new List<string[]>
            {
                new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "" },
                new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "" },
                new[] { Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "" },
                new[] { Path.Combine(local, "Programs"), "" },
                new[] { Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "perso" },
                new[] { local, "perso" },
                new[] { Path.Combine(Path.GetDirectoryName(local) ?? local, "LocalLow"), "perso" },
                new[] { Environment.GetFolderPath(Environment.SpecialFolder.Programs), "menu" },
                new[] { Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), "menu" },
                new[] { Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "doc" },
                new[] { Path.Combine(profil, "Saved Games"), "doc" }
            };
            foreach (var r in racines)
            {
                if (string.IsNullOrEmpty(r[0]) || !Directory.Exists(r[0])) continue;
                string info = r[1] == "menu" ? "Dossier du menu Démarrer" : (r[1] == "perso" ? "Réglages et données du logiciel" : (r[1] == "doc" ? "Dans tes documents (réglages, sauvegardes de jeu…)" : "Porte le nom du logiciel"));
                bool perso = r[1] == "perso" || r[1] == "doc";
                foreach (string sd in SousDossiers(r[0]))
                {
                    string n = Norm(Path.GetFileName(sd));
                    int m = Correspond(n, K);
                    if (m > 0) { AjouterDossier(res, sd, m == 2 && r[1] != "doc", info, perso, autres); continue; }
                    if (!KP.Contains(n)) continue;
                    bool chezMicrosoft = n == "microsoft";
                    foreach (string sd2 in SousDossiers(sd))
                    {
                        int m2 = Correspond(Norm(Path.GetFileName(sd2)), K);
                        if (m2 > 0) AjouterDossier(res, sd2, m2 == 2 && r[1] != "doc" && !chezMicrosoft, info, perso, autres);
                    }
                }
            }

            // 3. Raccourcis (Bureau, menu Démarrer, barre des tâches).
            Raccourcis(res, K, dossier);

            // 4. Registre : clés au nom du logiciel, lancement automatique, chemins d'applis, entrée de désinstallation ;
            //    puis types de fichiers, liens, clic droit et composants qui lancent un programme de son dossier.
            Registre(res, l, K, KP, dossier, force);
            if (dossier != null) Classes(res, dossier, autres);

            // 5. Tâches planifiées, services, pare-feu (seulement ceux qui pointent vers le dossier du logiciel, ou à son nom).
            Taches(res, K, dossier);
            Services(res, K, dossier);
            if (dossier != null) PareFeu(res, dossier);

            // Rien en double, et rien qui soit déjà dans un dossier ou une clé proposés (et cochés d'office).
            var final = new List<Reste>();
            var cles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var dossiersSurs = res.Where(x => x.Type == "Dossier" && x.Sur).Select(x => x.Chemin).ToList();
            var clesSures = res.Where(x => x.Type == "Clé" && x.Sur).Select(x => x.Chemin).ToList();
            foreach (var r in res)
            {
                if (!cles.Add(r.Type + "|" + r.Chemin + "|" + r.Nom)) continue;
                if ((r.Type == "Dossier" || r.Type == "Raccourci") && dossiersSurs.Any(d => r.Chemin.StartsWith(d + "\\", OIC))) continue;
                if ((r.Type == "Clé" || r.Type == "Valeur") && clesSures.Any(c => r.Chemin.StartsWith(c + "\\", OIC) || (r.Type == "Valeur" && string.Equals(r.Chemin, c, OIC)))) continue;
                if (toutDecocher) r.Sur = false;
                final.Add(r);
            }
            Programme.Trace("restes de « " + l.Nom + " » : " + final.Count + " en " + sw.ElapsedMilliseconds + " ms (mots : " + string.Join(", ", K) + ")");
            return final;
        }

        static void AjouterDossier(List<Reste> res, string chemin, bool sur, string info, bool perso, List<string[]> autres)
        {
            string f = Plein(chemin);
            if (f == null || !CheminSur(f)) return;
            if (res.Any(x => x.Type == "Dossier" && string.Equals(x.Chemin, f, OIC))) return;
            foreach (var a in autres)
            {
                if (string.Equals(a[0], f, OIC)) { sur = false; info = "Aussi le dossier de « " + a[1] + " » : vérifie avant de cocher"; }
                else if (a[0].StartsWith(f + "\\", OIC)) { sur = false; info = "Contient aussi « " + a[1] + " » : vérifie avant de cocher"; }
            }
            if (f.Split('\\').Length <= 2) { sur = false; info += " · à la racine du disque : vérifie qu'il ne contient que ce logiciel"; }
            try
            {
                string parent = Path.GetFileName(Path.GetDirectoryName(f) ?? "");
                if (string.Equals(parent, "Microsoft", OIC)) sur = false;
            }
            catch { }
            res.Add(new Reste { Type = "Dossier", Chemin = f, Affiche = f, Sur = sur, Info = info, Perso = perso, Taille = TailleDossier(f) });
        }

        static void Raccourcis(List<Reste> res, List<string> K, string dossier)
        {
            dynamic shell = null;
            try { shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); } catch { }
            if (shell == null) return;
            string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var lieux = new[]
            {
                new object[] { Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), 0 },
                new object[] { Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), 0 },
                new object[] { Environment.GetFolderPath(Environment.SpecialFolder.Programs), 3 },
                new object[] { Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), 3 },
                new object[] { Path.Combine(roaming, @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar"), 0 },
                new object[] { Path.Combine(roaming, @"Microsoft\Internet Explorer\Quick Launch"), 0 }
            };
            foreach (var li in lieux)
            {
                string racine = (string)li[0];
                if (string.IsNullOrEmpty(racine) || !Directory.Exists(racine)) continue;
                foreach (string f in Fichiers(racine, "*.lnk", (int)li[1]))
                {
                    string cible = "";
                    try { object o = shell.CreateShortcut(f).TargetPath; cible = o == null ? "" : o.ToString(); } catch { }
                    bool dans = dossier != null && cible.Length > 0 && Dans(cible, dossier);
                    int m = Correspond(Norm(Path.GetFileNameWithoutExtension(f)), K);
                    bool casse = false;
                    try { casse = cible.Length > 0 && !File.Exists(cible) && !Directory.Exists(cible); } catch { }
                    // Un raccourci qui marche vers un programme hors du dossier du logiciel n'est pas à lui, même s'il porte
                    // un nom proche (« Notepad » de Windows pour « Notepad++ », une copie portable…).
                    if (!dans && !casse && cible.Length > 0) continue;
                    if (dans) res.Add(new Reste { Type = "Raccourci", Chemin = f, Affiche = f, Sur = true, Info = "Raccourci vers le dossier du logiciel" });
                    else if (m == 2 && casse) res.Add(new Reste { Type = "Raccourci", Chemin = f, Affiche = f, Sur = true, Info = "Raccourci cassé au nom du logiciel" });
                    else if (m == 2) res.Add(new Reste { Type = "Raccourci", Chemin = f, Affiche = f, Sur = false, Info = "Raccourci au nom du logiciel" + (cible.Length > 0 ? " (vers " + cible + ")" : "") });
                }
            }
        }

        static List<string> Fichiers(string d, string motif, int profondeur)
        {
            var r = new List<string>();
            try { r.AddRange(Directory.GetFiles(d, motif)); } catch { }
            if (profondeur > 0) foreach (string s in SousDossiers(d)) r.AddRange(Fichiers(s, motif, profondeur - 1));
            return r;
        }

        static void Registre(List<Reste> res, LogicielInstalle l, List<string> K, List<string> KP, string dossier, bool force)
        {
            foreach (string rr in new[] { @"HKCU:\Software", @"HKLM:\SOFTWARE", @"HKLM:\SOFTWARE\WOW6432Node" })
            {
                foreach (string nom in Reg.SousCles(rr))
                {
                    string n = Norm(nom);
                    int m = Interdits.Contains(n) ? 0 : Correspond(n, K);
                    if (m > 0)
                    {
                        res.Add(new Reste { Type = "Clé", Chemin = rr + "\\" + nom, Affiche = Lisible(rr + "\\" + nom), Sur = m == 2, Info = "Réglages du logiciel dans le registre" });
                        continue;
                    }
                    if (!KP.Contains(n)) continue;
                    bool chezMicrosoft = n == "microsoft";
                    foreach (string nom2 in Reg.SousCles(rr + "\\" + nom))
                    {
                        string n2 = Norm(nom2);
                        if (Interdits.Contains(n2)) continue;
                        int m2 = Correspond(n2, K);
                        if (m2 > 0) res.Add(new Reste { Type = "Clé", Chemin = rr + "\\" + nom + "\\" + nom2, Affiche = Lisible(rr + "\\" + nom + "\\" + nom2), Sur = m2 == 2 && !chezMicrosoft, Info = "Réglages du logiciel dans le registre" });
                    }
                }
            }

            // Lancement automatique avec Windows.
            foreach (string rk in new[]
            {
                @"HKCU:\Software\Microsoft\Windows\CurrentVersion\Run", @"HKCU:\Software\Microsoft\Windows\CurrentVersion\RunOnce",
                @"HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Run", @"HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\RunOnce",
                @"HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Run", @"HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\RunOnce"
            })
            {
                try
                {
                    using (var k = Reg.Ouvrir(rk))
                    {
                        if (k == null) continue;
                        foreach (string v in k.GetValueNames())
                        {
                            if (v.Length == 0) continue;
                            string donnee = Reg.EnTexte(k.GetValue(v, null, RegistryValueOptions.DoNotExpandEnvironmentNames));
                            bool dans = dossier != null && Dans(Desinstalleur.Fichier(donnee), dossier);
                            int m = Correspond(Norm(v), K);
                            if (dans || m == 2)
                                res.Add(new Reste { Type = "Valeur", Chemin = rk, Nom = v, Affiche = Lisible(rk) + "  ›  " + v, Sur = dans, Info = "Se lance avec Windows : " + U.Resume(donnee, 90) });
                        }
                    }
                }
                catch { }
            }

            // Chemins d'applis (permettent de taper le nom du programme dans Exécuter).
            if (dossier != null)
            {
                foreach (string ap in new[] { @"HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths", @"HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\App Paths", @"HKCU:\Software\Microsoft\Windows\CurrentVersion\App Paths" })
                {
                    foreach (string sc in Reg.SousCles(ap))
                    {
                        string c = ap + "\\" + sc;
                        if (Dans(Reg.Chaine(c, ""), dossier))
                            res.Add(new Reste { Type = "Clé", Chemin = c, Affiche = Lisible(c), Sur = true, Info = "Chemin d'appli vers le dossier du logiciel" });
                    }
                }
            }

            // Entrée de la liste des logiciels installés (si le désinstalleur l'a laissée).
            if (!string.IsNullOrEmpty(l.Cle) && Reg.Existe(l.Cle))
                res.Add(new Reste { Type = "Clé", Chemin = l.Cle, Affiche = Lisible(l.Cle), Sur = force, Info = force ? "Entrée de la liste des logiciels installés" : "Entrée de la liste des logiciels installés (toujours là)" });
        }

        // ---------- Classes : types de fichiers, liens « xxx: », clic droit, composants COM ----------
        // Seulement ce qui lance un programme du dossier du logiciel (jamais du dossier d'un autre logiciel installé),
        // et jamais les types partagés de Windows (http, mailto, Directory, CLSID…) : on n'y retire que l'entrée du logiciel.
        static readonly Regex ClassesPartagees = new Regex(@"^(\*|CLSID|Interface|TypeLib|AppID|Record|Directory|Drive|Folder|AllFilesystemObjects|DesktopBackground|Applications|SystemFileAssociations|Unknown|Network|Printers|exefile|lnkfile|batfile|cmdfile|comfile|regfile|piffile|scrfile|htmlfile|mhtmlfile|txtfile|InternetShortcut|http|https|ftp|file|mailto|news|nntp|snews|telnet|tel|callto|sms|mms|rtsp|ldap|res|about|javascript|vbscript|search|search-ms|shell|read|microsoft-edge.*|ms-.*|microsoft.*|windows.*|wmp.*|appx.*)$", RegexOptions.IgnoreCase);
        static readonly string[] TypesClicDroit = { "*", "Directory", @"Directory\Background", "Folder", "Drive", "AllFilesystemObjects", "DesktopBackground" };

        static void Classes(List<Reste> res, string dossier, List<string[]> autres)
        {
            var sw = Stopwatch.StartNew();
            Func<string, bool> chezLui = delegate (string commande)
            {
                if (string.IsNullOrEmpty(commande)) return false;
                string f = Desinstalleur.Fichier(commande);
                if (string.IsNullOrEmpty(f)) return false;
                if (f.StartsWith("\\??\\", StringComparison.Ordinal)) f = f.Substring(4);
                if (!Dans(f, dossier)) return false;
                foreach (var a in autres) if (Dans(f, a[0])) return false;
                return true;
            };
            var composants = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string rc in new[] { @"HKCU:\Software\Classes", @"HKLM:\SOFTWARE\Classes" })
            {
                try
                {
                    using (var k = Reg.Ouvrir(rc))
                    {
                        if (k == null) continue;
                        // 1. Types de fichiers et liens (« steam: », « discord: »…) que le logiciel ouvrait.
                        foreach (string nom in k.GetSubKeyNames())
                        {
                            if (nom.StartsWith(".", StringComparison.Ordinal) || ClassesPartagees.IsMatch(nom)) continue;
                            bool lien;
                            if (!chezLui(Commande(k, nom, out lien))) continue;
                            res.Add(new Reste { Type = "Clé", Chemin = rc + "\\" + nom, Affiche = Lisible(rc + "\\" + nom), Sur = true, Info = lien ? "Liens « " + nom + ": » ouverts par le logiciel" : "Type de fichier ouvert par le logiciel" });
                        }
                        // 2. « Ouvrir avec » : Applications\programme.exe.
                        foreach (string nom in Reg.SousCles(rc + @"\Applications"))
                        {
                            bool lien;
                            if (chezLui(Commande(k, @"Applications\" + nom, out lien)))
                                res.Add(new Reste { Type = "Clé", Chemin = rc + @"\Applications\" + nom, Affiche = Lisible(rc + @"\Applications\" + nom), Sur = true, Info = "« Ouvrir avec » vers le logiciel" });
                        }
                        // 3. Entrées du clic droit (« Ouvrir avec Code », « Scanner avec… ») qui lancent le logiciel.
                        foreach (string type in TypesClicDroit)
                        {
                            foreach (string verbe in Reg.SousCles(rc + "\\" + type + @"\shell"))
                            {
                                string c = Reg.Chaine(rc + "\\" + type + @"\shell\" + verbe + @"\command", "");
                                if (!chezLui(c)) continue;
                                string chemin = rc + "\\" + type + @"\shell\" + verbe;
                                res.Add(new Reste { Type = "Clé", Chemin = chemin, Affiche = Lisible(chemin), Sur = true, Info = "Entrée du clic droit vers le logiciel" });
                            }
                        }
                    }
                }
                catch { }
            }
            // 4. Composants COM (extensions de l'Explorateur, du clic droit…) dont le fichier est dans le dossier du logiciel.
            foreach (string rc in new[] { @"HKCU:\Software\Classes\CLSID", @"HKLM:\SOFTWARE\Classes\CLSID", @"HKLM:\SOFTWARE\WOW6432Node\Classes\CLSID" })
            {
                try
                {
                    using (var k = Reg.Ouvrir(rc))
                    {
                        if (k == null) continue;
                        foreach (string id in k.GetSubKeyNames())
                        {
                            string f = null;
                            foreach (string serveur in new[] { "InprocServer32", "LocalServer32" })
                            {
                                try { using (var s = k.OpenSubKey(id + "\\" + serveur)) if (s != null) f = Reg.EnTexte(s.GetValue("")); } catch { }
                                if (!string.IsNullOrEmpty(f)) break;
                            }
                            // InprocServer32 : un chemin seul, souvent avec des espaces et sans guillemets.
                            string brut = Environment.ExpandEnvironmentVariables(f ?? "").Trim().Trim('"');
                            if (Regex.IsMatch(brut, @"^[A-Za-z]:\\.*\.(dll|exe|ocx|ax|cpl)$", RegexOptions.IgnoreCase)) f = "\"" + brut + "\"";
                            if (!chezLui(f)) continue;
                            composants.Add(id);
                            string nomC = "";
                            try { using (var s = k.OpenSubKey(id)) if (s != null) nomC = Reg.EnTexte(s.GetValue("")); } catch { }
                            res.Add(new Reste { Type = "Clé", Chemin = rc + "\\" + id, Affiche = Lisible(rc + "\\" + id) + (nomC.Length > 0 ? "  (" + nomC + ")" : ""), Sur = true, Info = "Composant du logiciel : " + Path.GetFileName(Desinstalleur.Fichier(f) ?? f) });
                        }
                    }
                }
                catch { }
            }
            // 5. Ce qui appelle ces composants : extensions du clic droit, du glisser-déposer, des propriétés, superpositions d'icônes.
            if (composants.Count > 0)
            {
                foreach (string rc in new[] { @"HKCU:\Software\Classes", @"HKLM:\SOFTWARE\Classes" })
                    foreach (string type in TypesClicDroit)
                        foreach (string sorte in new[] { "ContextMenuHandlers", "DragDropHandlers", "PropertySheetHandlers", "CopyHookHandlers" })
                            Appels(res, rc + "\\" + type + @"\shellex\" + sorte, composants, "Extension du clic droit du logiciel");
                foreach (string rc in new[] { @"HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\ShellIconOverlayIdentifiers", @"HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Explorer\ShellIconOverlayIdentifiers" })
                    Appels(res, rc, composants, "Superposition d'icônes du logiciel (Explorateur)");
            }
            Programme.Trace("restes, classes : " + sw.ElapsedMilliseconds + " ms, " + composants.Count + " composant(s)");
        }

        // Commande « ouvrir » (ou du verbe par défaut) d'un type de fichier ou d'un lien.
        static string Commande(RegistryKey k, string nom, out bool lien)
        {
            lien = false;
            try
            {
                using (var t = k.OpenSubKey(nom))
                {
                    if (t == null) return null;
                    lien = t.GetValue("URL Protocol") != null;
                    string verbe = "open";
                    using (var sh = t.OpenSubKey("shell"))
                    {
                        if (sh == null) return null;
                        string d = Reg.EnTexte(sh.GetValue(""));
                        if (d.Length > 0 && d.IndexOf(',') < 0) verbe = d;
                        using (var c = sh.OpenSubKey(verbe + @"\command") ?? sh.OpenSubKey(@"open\command"))
                            return c == null ? null : Reg.EnTexte(c.GetValue(""));
                    }
                }
            }
            catch { return null; }
        }

        static void Appels(List<Reste> res, string cle, HashSet<string> composants, string info)
        {
            foreach (string nom in Reg.SousCles(cle))
            {
                string id = Reg.Chaine(cle + "\\" + nom, "") ?? "";
                if (!composants.Contains(id) && !composants.Contains(nom)) continue;
                res.Add(new Reste { Type = "Clé", Chemin = cle + "\\" + nom, Affiche = Lisible(cle + "\\" + nom), Sur = true, Info = info });
            }
        }

        static void Taches(List<Reste> res, List<string> K, string dossier)
        {
            try
            {
                dynamic ts = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
                ts.Connect();
                var pile = new Stack<object>();
                pile.Push(ts.GetFolder("\\"));
                int tours = 0;
                while (pile.Count > 0 && tours++ < 500)
                {
                    dynamic f = pile.Pop();
                    string chemin = f.Path;
                    if (chemin.StartsWith("\\Microsoft", OIC)) continue;
                    try
                    {
                        dynamic sous = f.GetFolders(0);
                        int ns = sous.Count;
                        for (int i = 1; i <= ns; i++) pile.Push(sous[i]);
                    }
                    catch { }
                    dynamic taches = f.GetTasks(1);
                    int nt = taches.Count;
                    for (int i = 1; i <= nt; i++)
                    {
                        try
                        {
                            dynamic t = taches[i];
                            string nom = t.Name, tp = t.Path, xml = "";
                            try { xml = Environment.ExpandEnvironmentVariables((string)t.Xml ?? ""); } catch { }
                            bool dans = dossier != null && xml.IndexOf(dossier, OIC) >= 0;
                            int m = CorrespondDebut(Norm(nom), K);
                            if (dans || m > 0)
                                res.Add(new Reste { Type = "Tâche", Chemin = tp, Affiche = tp, Sur = dans, Info = dans ? "Lance un programme du dossier du logiciel" : "Nom proche du logiciel" });
                        }
                        catch { }
                    }
                }
            }
            catch (Exception e) { Programme.Trace("restes, tâches : " + e.Message); }
        }

        static void Services(List<Reste> res, List<string> K, string dossier)
        {
            string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            try
            {
                using (var k = Reg.Ouvrir(@"HKLM:\SYSTEM\CurrentControlSet\Services"))
                {
                    if (k == null) return;
                    foreach (string nom in k.GetSubKeyNames())
                    {
                        try
                        {
                            using (var s = k.OpenSubKey(nom))
                            {
                                if (s == null) continue;
                                string img = Reg.EnTexte(s.GetValue("ImagePath"));
                                if (img.Length == 0) continue;
                                string exe = Desinstalleur.Fichier(img.StartsWith("\\??\\") ? img.Substring(4) : img);
                                if (exe != null && exe.StartsWith("\\SystemRoot", OIC)) continue;
                                if (exe == null || !Path.IsPathRooted(exe) || Dans(exe, windows)) continue;   // services de Windows : jamais
                                bool dans = dossier != null && Dans(exe, dossier);
                                string affiche = Texte.Lire(Reg.EnTexte(s.GetValue("DisplayName")));
                                int m = Math.Max(Correspond(Norm(nom), K), Correspond(Norm(affiche), K));
                                object ty = s.GetValue("Type");
                                bool pilote = ty is int && ((int)ty == 1 || (int)ty == 2);
                                if (dans || m == 2)
                                    res.Add(new Reste { Type = "Service", Chemin = exe, Nom = nom, Affiche = (affiche.Length > 0 && affiche != nom ? affiche + "  (" + nom + ")" : nom), Sur = dans && !pilote, Info = (pilote ? "Pilote" : "Service") + " : " + exe });
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }
        }

        static void PareFeu(List<Reste> res, string dossier)
        {
            try
            {
                dynamic pol = Activator.CreateInstance(Type.GetTypeFromProgID("HNetCfg.FwPolicy2"));
                var vus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (dynamic r in pol.Rules)
                {
                    try
                    {
                        object o = r.ApplicationName;
                        string brut = o == null ? "" : o.ToString();
                        if (brut.Length == 0 || !Dans(brut, dossier)) continue;
                        string nom = (string)r.Name ?? "";
                        if (nom.Length == 0 || !vus.Add(nom + "|" + brut)) continue;
                        res.Add(new Reste { Type = "Pare-feu", Chemin = Plein(brut) ?? brut, Brut = brut, Nom = nom, Affiche = nom + "  (" + Path.GetFileName(brut) + ")", Sur = true, Info = "Règle du pare-feu pour " + brut });
                    }
                    catch { }
                }
            }
            catch (Exception e) { Programme.Trace("restes, pare-feu : " + e.Message); }
        }

        // ---------- Suppression (fil STA) ----------
        public static int Ordre(string type)
        {
            switch (type)
            {
                case "Service": return 0;
                case "Tâche": return 1;
                case "Pare-feu": return 2;
                case "Valeur": return 3;
                case "Clé": return 4;
                case "Raccourci": return 5;
                default: return 6;
            }
        }
        static string Propre(string s)
        {
            string t = Regex.Replace(s ?? "", @"[^\w\-. ]", "_").Trim();
            return t.Length > 50 ? t.Substring(0, 50) : t;
        }

        public static Bilan Supprimer(LogicielInstalle l, List<Reste> choix)
        {
            var b = new Bilan();
            b.Sauvegarde = Path.Combine(DossierSauvegardes, Propre(l.Nom) + "_" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            if (Programme.Simulation)
            {
                b.Simulation = true;
                foreach (var r in choix) Journal.Ecrire("(simulation) serait supprimé (" + r.Type + ") : " + r.Affiche, "Attention");
                b.Ok = choix.Count;
                return b;
            }
            Directory.CreateDirectory(b.Sauvegarde);
            var liste = new StringBuilder();
            liste.AppendLine("Tweakium : restes de « " + l.Nom + " » supprimés le " + DateTime.Now.ToString("dd/MM/yyyy à HH:mm"));
            liste.AppendLine("Fichiers et dossiers : dans la Corbeille. Registre et services : fichiers .reg (double-clic pour les remettre).");
            liste.AppendLine("Tâches planifiées : fichiers .xml (Planificateur de tâches > Importer). Pare-feu : pare-feu.txt.");
            liste.AppendLine();
            var parents = new List<string>();
            int num = 0;
            foreach (var r in choix.OrderBy(x => Ordre(x.Type)))
            {
                num++;
                string err;
                try { err = SupprimerUn(r, b.Sauvegarde, num, parents); }
                catch (Exception e) { err = e.Message; }
                if (err == null)
                {
                    b.Ok++;
                    if (r.Taille > 0) b.Libere += r.Taille;
                    liste.AppendLine("OK      " + r.Type + " : " + r.Affiche);
                    Journal.Ecrire("Supprimé (" + r.Type + ") : " + r.Affiche);
                }
                else
                {
                    b.Echecs.Add(r.Affiche + " : " + err);
                    liste.AppendLine("ÉCHEC   " + r.Type + " : " + r.Affiche + " (" + err + ")");
                    Journal.Ecrire("Pas supprimé (" + r.Type + ") : " + r.Affiche + " : " + err, "Attention");
                }
            }
            foreach (string p in parents.Distinct(StringComparer.OrdinalIgnoreCase)) RetirerSiVide(p, liste);
            try { File.WriteAllText(Path.Combine(b.Sauvegarde, "liste.txt"), liste.ToString(), new UTF8Encoding(true)); } catch { }
            Journal.Ecrire("Désinstallation de « " + l.Nom + " » : " + U.Pluriel(b.Ok, "reste supprimé", "restes supprimés") + (b.Echecs.Count > 0 ? ", " + U.Pluriel(b.Echecs.Count, "échec", "échecs") : "") + ". Sauvegarde : " + b.Sauvegarde);
            return b;
        }

        static string SupprimerUn(Reste r, string sauvegarde, int num, List<string> parents)
        {
            string pre = Path.Combine(sauvegarde, num.ToString("00") + "-");
            switch (r.Type)
            {
                case "Dossier":
                case "Raccourci":
                    {
                        if (!File.Exists(r.Chemin) && !Directory.Exists(r.Chemin)) return null;    // déjà parti
                        if (!CheminSur(r.Chemin)) return "chemin protégé, laissé en place";
                        string e = Corbeille(r.Chemin);
                        if (e == null) parents.Add("F|" + Path.GetDirectoryName(r.Chemin));
                        return e;
                    }
                case "Clé":
                    {
                        string sous;
                        using (var rac = Reg.Racine(r.Chemin, out sous))
                        {
                            if (rac == null || sous.Split('\\').Length < 2) return "clé protégée, laissée en place";
                            using (var k = rac.OpenSubKey(sous)) { if (k == null) return null; }
                            if (!Exporter(r.Chemin, pre + "cle.reg")) return "sauvegarde impossible, rien n'a été touché";
                            rac.DeleteSubKeyTree(sous, false);
                        }
                        int i = r.Chemin.LastIndexOf('\\');
                        if (i > 0) parents.Add("R|" + r.Chemin.Substring(0, i));
                        return null;
                    }
                case "Valeur":
                    {
                        using (var k = Reg.Ouvrir(r.Chemin, true))
                        {
                            if (k == null || k.GetValue(r.Nom) == null) return null;
                            if (!Exporter(r.Chemin, pre + "valeur.reg")) return "sauvegarde impossible, rien n'a été touché";
                            k.DeleteValue(r.Nom, false);
                        }
                        return null;
                    }
                case "Tâche":
                    {
                        dynamic ts = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
                        ts.Connect();
                        int i = r.Chemin.LastIndexOf('\\');
                        string dossierT = i <= 0 ? "\\" : r.Chemin.Substring(0, i);
                        string nomT = r.Chemin.Substring(i + 1);
                        dynamic f;
                        string xml;
                        try { f = ts.GetFolder(dossierT); xml = f.GetTask(nomT).Xml; }
                        catch { return null; }   // n'existe plus
                        try { File.WriteAllText(pre + "tache-" + Propre(nomT) + ".xml", xml, Encoding.Unicode); }
                        catch { return "sauvegarde impossible, rien n'a été touché"; }
                        f.DeleteTask(nomT, 0);
                        return null;
                    }
                case "Service":
                    {
                        string cle = @"HKLM:\SYSTEM\CurrentControlSet\Services\" + r.Nom;
                        if (!Reg.Existe(cle)) return null;
                        if (!Exporter(cle, pre + "service-" + Propre(r.Nom) + ".reg")) return "sauvegarde impossible, rien n'a été touché";
                        Executer("sc.exe", "stop \"" + r.Nom + "\"", null);
                        System.Threading.Thread.Sleep(1500);
                        int code = Executer("sc.exe", "delete \"" + r.Nom + "\"", null);
                        return code == 0 || code == 1072 ? null : "sc.exe a répondu " + code;
                    }
                case "Pare-feu":
                    {
                        var s = new StringBuilder();
                        Executer("netsh.exe", "advfirewall firewall show rule name=\"" + r.Nom + "\" verbose", s);
                        try { File.AppendAllText(Path.Combine(sauvegarde, "pare-feu.txt"), s.ToString() + "\r\n", new UTF8Encoding(true)); }
                        catch { return "sauvegarde impossible, rien n'a été touché"; }
                        int code = Executer("netsh.exe", "advfirewall firewall delete rule name=\"" + r.Nom + "\" program=\"" + r.Brut + "\"", null);
                        if (code != 0 && r.Brut != r.Chemin) code = Executer("netsh.exe", "advfirewall firewall delete rule name=\"" + r.Nom + "\" program=\"" + r.Chemin + "\"", null);
                        return code == 0 ? null : "netsh a répondu " + code;
                    }
            }
            return "type inconnu";
        }

        static void RetirerSiVide(string p, StringBuilder liste)
        {
            try
            {
                string c = p.Substring(2);
                if (p.StartsWith("F|"))
                {
                    if (!CheminSur(c) || !Directory.Exists(c) || Directory.EnumerateFileSystemEntries(c).Any()) return;
                    Directory.Delete(c, false);
                    liste.AppendLine("OK      Dossier resté vide : " + c);
                }
                else
                {
                    string sous;
                    using (var rac = Reg.Racine(c, out sous))
                    {
                        if (rac == null) return;
                        // Seulement une clé « éditeur » : Software\Éditeur (ou SOFTWARE\WOW6432Node\Éditeur).
                        string[] parts = sous.Split('\\');
                        bool editeur = parts.Length == 2 || (parts.Length == 3 && string.Equals(parts[1], "WOW6432Node", OIC));
                        if (!editeur || Interdits.Contains(Norm(parts[parts.Length - 1]))) return;
                        using (var k = rac.OpenSubKey(sous)) { if (k == null || k.SubKeyCount > 0 || k.ValueCount > 0) return; }
                        rac.DeleteSubKey(sous, false);
                    }
                    liste.AppendLine("OK      Clé restée vide : " + Lisible(c));
                }
            }
            catch { }
        }

        static bool Exporter(string cle, string fichier)
        {
            int code = Executer("reg.exe", "export \"" + Lisible(cle) + "\" \"" + fichier + "\" /y", null);
            return code == 0 && File.Exists(fichier);
        }

        static int Executer(string exe, string args, StringBuilder sortie)
        {
            try
            {
                var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, exe), args);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                if (sortie != null)
                {
                    psi.RedirectStandardOutput = true;
                    try { psi.StandardOutputEncoding = Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage); } catch { }
                }
                using (var p = Process.Start(psi))
                {
                    if (sortie != null) sortie.Append(p.StandardOutput.ReadToEnd());
                    if (!p.WaitForExit(30000)) { try { p.Kill(); } catch { } return -1; }
                    return p.ExitCode;
                }
            }
            catch { return -1; }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct SHFILEOPSTRUCT
        {
            public IntPtr hwnd;
            public uint wFunc;
            [MarshalAs(UnmanagedType.LPWStr)] public string pFrom;
            [MarshalAs(UnmanagedType.LPWStr)] public string pTo;
            public ushort fFlags;
            [MarshalAs(UnmanagedType.Bool)] public bool fAnyOperationsAborted;
            public IntPtr hNameMappings;
            [MarshalAs(UnmanagedType.LPWStr)] public string lpszProgressTitle;
        }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern int SHFileOperation(ref SHFILEOPSTRUCT op);

        // Vers la Corbeille (Windows prévient si un élément est trop gros pour y aller).
        static string Corbeille(string chemin)
        {
            string e = VersCorbeille(chemin);
            return e == null || e == "annulé" ? e : e + " (fichier ouvert ? redémarre le PC puis relance la désinstallation)";
        }
        // null : parti. Sinon « annulé » (la question de Windows), ou « encore là ».
        public static string VersCorbeille(string chemin)
        {
            var op = new SHFILEOPSTRUCT();
            op.wFunc = 3;                                       // FO_DELETE
            op.pFrom = chemin + "\0";                           // double zéro final
            op.fFlags = 0x40 | 0x10 | 0x4 | 0x400 | 0x4000;     // corbeille, sans question, silencieux, sans fenêtre d'erreur, avertir si suppression définitive
            int r = SHFileOperation(ref op);
            if (op.fAnyOperationsAborted) return "annulé";
            if (File.Exists(chemin) || Directory.Exists(chemin)) return "encore là, code " + r;
            return null;
        }
    }

    // ----- Fenêtre de désinstallation : 1 désinstalleur, 2 recherche, 3 suppression -----
    public class FenetreDesinstallation
    {
        readonly LogicielInstalle L;
        readonly List<string[]> autres;
        bool force, encoreInstalle, occupe, ferme, passe;
        bool change;
        readonly Window w;
        readonly StackPanel corps;
        readonly Border[] etapes = new Border[3];
        List<Reste> restes = new List<Reste>();
        DateTime debut;
        int tour;                    // numéro du lancement du désinstalleur (un « Relancer » oublie l'attente précédente)
        Button boutonSupprimer;

        // Renvoie true si quelque chose a changé (la liste des logiciels est alors relue).
        public static bool Ouvrir(LogicielInstalle l, List<LogicielInstalle> tous, bool force)
        {
            var f = new FenetreDesinstallation(l, tous, force);
            f.w.ShowDialog();
            return f.change;
        }

        FenetreDesinstallation(LogicielInstalle l, List<LogicielInstalle> tous, bool forcer)
        {
            L = l;
            force = forcer;
            string base_ = Restes.SansVersion(l.Nom);
            autres = tous.Where(x => !ReferenceEquals(x, l) && !string.IsNullOrEmpty(x.Dossier) && !string.Equals(Restes.SansVersion(x.Nom), base_, StringComparison.OrdinalIgnoreCase))
                         .Select(x => new[] { x.Dossier, x.Nom }).ToList();

            w = U.NouvelleFenetre((force ? "Retirer " : "Désinstaller ") + l.Nom, 800);
            w.Closing += delegate (object s, System.ComponentModel.CancelEventArgs e) { if (occupe) e.Cancel = true; else ferme = true; };
            w.Closed += delegate { Liberer(suivi); suivi = null; };
            var racine = new StackPanel();
            racine.Margin = new Thickness(28, 24, 28, 24);

            // En-tête : icône, nom, éditeur.
            var haut = U.Grille("Auto", "*");
            UIElement ic;
            if (l.Image != null)
            {
                var img = new Image();
                img.Source = l.Image; img.Width = 32; img.Height = 32;
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                ic = img;
            }
            else ic = U.Icone("E74D", Coul.Sous, 40, 20, 18);
            ((FrameworkElement)ic).Margin = new Thickness(0, 0, 14, 0);
            ((FrameworkElement)ic).VerticalAlignment = VerticalAlignment.Center;
            var tx = new StackPanel();
            var titre = U.Titre(l.Nom, Police.Section);
            titre.TextWrapping = TextWrapping.Wrap;
            tx.Children.Add(titre);
            string sous = string.Join("  ·  ", new[] { l.Editeur, l.Version, l.Taille > 0 ? U.Taille(l.Taille) : "" }.Where(x => !string.IsNullOrEmpty(x)));
            if (sous.Length > 0) tx.Children.Add(U.Texte(sous, Coul.Discret, Police.Petit, new Thickness(0, 4, 0, 0)));
            U.Cellule(haut, ic, 0); U.Cellule(haut, tx, 1);
            racine.Children.Add(haut);

            // Étapes.
            var ligneEtapes = U.Pile(Orientation.Horizontal);
            ligneEtapes.Margin = new Thickness(0, 20, 0, 18);
            string[] noms = { force ? "Pas de désinstalleur" : "Désinstalleur du logiciel", "Recherche des restes", "Suppression" };
            for (int i = 0; i < 3; i++)
            {
                etapes[i] = Etape(i + 1, noms[i]);
                ligneEtapes.Children.Add(etapes[i]);
            }
            racine.Children.Add(ligneEtapes);

            corps = new StackPanel();
            racine.Children.Add(corps);
            w.Content = racine;

            if (force) { Etat(0); AccueilForce(); }
            else { Etat(0); Accueil(); }
        }

        // ----- Captures d'écran (-Captures) : la fenêtre dans un état d'exemple. Rien n'est lancé, lu ni supprimé. -----
        public static Window Exemple(string quoi)
        {
            var l = new LogicielInstalle { Nom = "Contoso Player", Editeur = "Contoso", Version = "4.2.1", Taille = 327155712, Commande = "-",
                                           Cle = @"HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\ContosoPlayer_is1" };
            var f = new FenetreDesinstallation(l, new List<LogicielInstalle>(), false);
            f.debut = DateTime.Now.AddSeconds(-38);
            f.tour = -1;
            f.phase = Phase.Aucune;
            if (quoi == "encore") f.MontrerPhase(Phase.EncoreLa, null, true);
            else if (quoi == "restes") { f.restes = ExemplesRestes(); f.AfficherRestes(); }
            else
            {
                var e = new SuiviDesinstalleur.Etat();
                e.Actifs = new[] { "_iu14D2N" };
                f.MontrerPhase(Phase.Attente, e, false);
            }
            return f.w;
        }

        static List<Reste> ExemplesRestes()
        {
            const string prog = @"C:\Program Files\Contoso Player", profil = @"C:\Users\Alex";
            return new List<Reste>
            {
                new Reste { Type = "Dossier", Chemin = prog, Affiche = prog, Sur = true, Info = "Dossier d'installation", Taille = 18874368 },
                new Reste { Type = "Dossier", Chemin = profil + @"\AppData\Roaming\Contoso Player", Affiche = profil + @"\AppData\Roaming\Contoso Player", Sur = true, Perso = true, Info = "Réglages et données du logiciel", Taille = 5452595 },
                new Reste { Type = "Dossier", Chemin = profil + @"\Documents\Contoso Player", Affiche = profil + @"\Documents\Contoso Player", Sur = false, Perso = true, Info = "Dans tes documents (réglages, sauvegardes de jeu…)", Taille = 1258291 },
                new Reste { Type = "Raccourci", Chemin = @"C:\ProgramData\Microsoft\Windows\Start Menu\Programs\Contoso Player.lnk", Affiche = @"C:\ProgramData\Microsoft\Windows\Start Menu\Programs\Contoso Player.lnk", Sur = true, Info = "Raccourci cassé au nom du logiciel" },
                new Reste { Type = "Clé", Chemin = @"HKCU:\Software\Contoso\Contoso Player", Affiche = @"HKCU\Software\Contoso\Contoso Player", Sur = true, Info = "Réglages du logiciel dans le registre" },
                new Reste { Type = "Clé", Chemin = @"HKCU:\Software\Classes\contosoplayer", Affiche = @"HKCU\Software\Classes\contosoplayer", Sur = true, Info = "Liens « contosoplayer: » ouverts par le logiciel" },
                new Reste { Type = "Clé", Chemin = @"HKLM:\SOFTWARE\Classes\Directory\shell\ContosoPlayer.Play", Affiche = @"HKLM\SOFTWARE\Classes\Directory\shell\ContosoPlayer.Play", Sur = true, Info = "Entrée du clic droit vers le logiciel" },
                new Reste { Type = "Clé", Chemin = @"HKLM:\SOFTWARE\Classes\CLSID\{6F2C1E4A-3B7D-4C9E-9A51-2D8E7F4B1C30}", Affiche = @"HKLM\SOFTWARE\Classes\CLSID\{6F2C1E4A-3B7D-4C9E-9A51-2D8E7F4B1C30}  (Contoso Player Shell)", Sur = true, Info = "Composant du logiciel : ContosoShell.dll" },
                new Reste { Type = "Valeur", Chemin = @"HKCU:\Software\Microsoft\Windows\CurrentVersion\Run", Nom = "Contoso Player Helper", Affiche = @"HKCU\Software\Microsoft\Windows\CurrentVersion\Run  ›  Contoso Player Helper", Sur = true, Info = "Se lance avec Windows : \"" + prog + "\\helper.exe\" --tray" },
                new Reste { Type = "Tâche", Chemin = @"\Contoso Player Update", Affiche = @"\Contoso Player Update", Sur = true, Info = "Lance un programme du dossier du logiciel" }
            };
        }

        Border Etape(int n, string texte)
        {
            var b = new Border();
            b.CornerRadius = new CornerRadius(8);
            b.Padding = new Thickness(14, 8, 16, 8);
            b.Margin = new Thickness(0, 0, 8, 0);
            b.BorderThickness = new Thickness(1);
            var sp = U.Pile(Orientation.Horizontal);
            var coche = U.Glyphe("E73E", 11, Coul.Vert);
            coche.Margin = new Thickness(0, 0, 8, 0);
            coche.VerticalAlignment = VerticalAlignment.Center;
            var num = U.Gras(n.ToString(), Coul.Discret, Police.Petit);
            num.Margin = new Thickness(0, 0, 8, 0);
            var t = U.Texte(texte, Coul.Discret, Police.Petit);
            sp.Children.Add(coche); sp.Children.Add(num); sp.Children.Add(t);
            b.Child = sp;
            return b;
        }

        // actif = numéro (0, 1, 2) de l'étape en cours ; 3 = tout est fini.
        void Etat(int actif)
        {
            for (int i = 0; i < 3; i++)
            {
                var b = etapes[i];
                var sp = (StackPanel)b.Child;
                var coche = (TextBlock)sp.Children[0];
                var num = (TextBlock)sp.Children[1];
                var t = (TextBlock)sp.Children[2];
                if (i < actif)
                {
                    b.Background = Coul.P(Coul.Carte); b.BorderBrush = Coul.P(Coul.Bord);
                    coche.Visibility = Visibility.Visible; num.Visibility = Visibility.Collapsed;
                    t.Foreground = Coul.P(Coul.Sous);
                }
                else if (i == actif)
                {
                    b.Background = Coul.P(Coul.Texte); b.BorderBrush = Coul.P(Coul.Texte);
                    coche.Visibility = Visibility.Collapsed; num.Visibility = Visibility.Visible;
                    num.Foreground = Coul.P(Coul.Noir); t.Foreground = Coul.P(Coul.Noir);
                }
                else
                {
                    b.Background = Brushes.Transparent; b.BorderBrush = Coul.P(Coul.Bord);
                    coche.Visibility = Visibility.Collapsed; num.Visibility = Visibility.Visible;
                    num.Foreground = Coul.P(Coul.Discret); t.Foreground = Coul.P(Coul.Discret);
                }
            }
        }

        TextBlock Para(string texte, string couleur, double taille)
        {
            var t = U.Texte(texte, couleur, taille, new Thickness(0, 0, 0, 10));
            t.TextWrapping = TextWrapping.Wrap;
            t.LineHeight = taille + 7;
            return t;
        }

        StackPanel Boutons(params Button[] b)
        {
            var sp = U.Pile(Orientation.Horizontal);
            sp.HorizontalAlignment = HorizontalAlignment.Right;
            sp.Margin = new Thickness(0, 16, 0, 0);
            for (int i = 0; i < b.Length; i++)
            {
                b[i].Margin = new Thickness(i == 0 ? 0 : 8, 0, 0, 0);
                sp.Children.Add(b[i]);
            }
            return sp;
        }

        Button Fermer(string texte, string style)
        {
            return U.Bouton(texte, delegate { w.Close(); }, style, null);
        }

        void NoteSimulation()
        {
            if (Programme.Simulation)
                corps.Children.Add(Para("Mode simulation : le désinstalleur ne sera pas lancé et rien ne sera supprimé. Tu verras seulement ce que Tweakium trouverait.", Coul.Orange, Police.Petit));
        }

        void Accueil()
        {
            corps.Children.Clear();
            corps.Children.Add(Para("Tweakium lance le désinstalleur officiel de ce logiciel : suis ses étapes jusqu'au bout. Ensuite, Tweakium cherche ce qui reste sur le PC (dossiers, raccourcis, registre, lancement avec Windows, tâches planifiées, services, pare-feu) et te montre tout avant de supprimer quoi que ce soit.", Coul.Sous, Police.Corps));
            NoteSimulation();
            corps.Children.Add(Boutons(Fermer("Annuler", null), U.Bouton("Lancer le désinstalleur", LancerDesinstalleur, "BoutonAccent", "E768")));
        }

        void AccueilForce()
        {
            corps.Children.Clear();
            corps.Children.Add(Para(L.Casse
                ? "Le désinstalleur de ce logiciel n'existe plus sur le disque : il a sans doute déjà été supprimé à la main. Tweakium peut chercher ce qui reste (dossiers, registre, raccourcis, tâches, services, pare-feu) et retirer le logiciel de la liste."
                : "Ce logiciel n'a pas de désinstalleur. Tweakium peut chercher ce qui reste (dossiers, registre, raccourcis, tâches, services, pare-feu) et le retirer de la liste.", Coul.Sous, Police.Corps));
            NoteSimulation();
            corps.Children.Add(Boutons(Fermer("Annuler", null), U.Bouton("Chercher les restes", Chercher, "BoutonAccent", "E721")));
        }

        // ----- 1. Le désinstalleur officiel : lancé, puis suivi jusqu'à sa vraie fin (SuiviDesinstalleur.cs) -----
        // Attente : un de ses programmes tourne encore. Verification : tout est fermé, on regarde quelques secondes si le
        // logiciel quitte la liste. EncoreLa : il y est toujours (annulé, ou fini ailleurs, dans Steam par exemple) : on continue
        // de surveiller. Parti : il a quitté la liste et plus rien ne tourne : la recherche des restes démarre toute seule.
        enum Phase { Aucune, Attente, Verification, EncoreLa, Parti }
        SuiviDesinstalleur suivi;
        Phase phase;
        TextBlock ligneSuivi;
        readonly List<string> suivis = new List<string>();   // programmes du désinstalleur vus (pour le journal)

        void LancerDesinstalleur()
        {
            if (Programme.Simulation)
            {
                Journal.Ecrire("(simulation) désinstalleur de « " + L.Nom + " » non lancé.", "Attention");
                encoreInstalle = true;
                Chercher();
                return;
            }
            string exe, args;
            if (!Desinstalleur.Commande(L, out exe, out args)) { force = true; Chercher(); return; }
            debut = DateTime.Now;
            Liberer(suivi);
            var s = new SuiviDesinstalleur(L);   // avant le lancement : ce qui tournait déjà n'est jamais attendu
            suivi = s;
            Process p;
            try
            {
                var psi = new ProcessStartInfo(exe, args);
                psi.UseShellExecute = true;
                try { string d = Path.GetDirectoryName(exe); if (!string.IsNullOrEmpty(d) && Directory.Exists(d)) psi.WorkingDirectory = d; } catch { }
                p = Process.Start(psi);
                s.Suivre(p);
                Journal.Ecrire("Désinstalleur de « " + L.Nom + " » lancé : " + exe + (args.Length > 0 ? " " + args : ""));
            }
            catch (Exception e)
            {
                Journal.Ecrire("Impossible de lancer le désinstalleur de « " + L.Nom + " » : " + e.Message, "Erreur");
                corps.Children.Clear();
                corps.Children.Add(Para("Le désinstalleur n'a pas pu être lancé (" + e.Message + "). Tweakium peut quand même chercher ce qui reste et le retirer.", Coul.Orange, Police.Corps));
                force = true;
                corps.Children.Add(Boutons(Fermer("Fermer", null), U.Bouton("Chercher les restes", Chercher, "BoutonAccent", "E721")));
                return;
            }
            change = true;
            passe = false;
            suivis.Clear();
            phase = Phase.Aucune;
            int moi = ++tour;
            MontrerPhase(Phase.Attente, null, false);
            U.Fond(delegate { Surveiller(s, moi, false); }, null);
        }

        // Le suivi d'avant est lâché un peu plus tard : son fil de fond peut être au milieu d'un tour.
        static void Liberer(SuiviDesinstalleur s)
        {
            if (s != null) U.Fond(delegate { System.Threading.Thread.Sleep(2500); s.Dispose(); }, null);
        }

        // Fil de fond : un tour toutes les 0,7 s (1,5 s quand on ne fait plus que guetter la liste), jusqu'à la vraie fin,
        // ou jusqu'à « Relancer », « C'est fini » ou la fermeture de la fenêtre.
        // guetter = on ne fait plus que guetter la liste (après « C'est fini » alors que le logiciel y est encore).
        void Surveiller(SuiviDesinstalleur s, int moi, bool guetter)
        {
            DateTime calmeDepuis = DateTime.MinValue, partiLe = DateTime.MinValue, premierCalme = DateTime.MinValue;
            Phase montree = guetter ? Phase.EncoreLa : Phase.Attente;
            while (moi == tour && !passe && !ferme)
            {
                System.Threading.Thread.Sleep(montree == Phase.EncoreLa ? 1500 : 700);
                if (moi != tour || passe || ferme) return;
                SuiviDesinstalleur.Etat e;
                try { e = s.Lire(); }
                catch (Exception x)
                {
                    Programme.Trace("Suivi du désinstalleur : " + x.Message);
                    e = new SuiviDesinstalleur.Etat();
                    e.Installe = Reg.Existe(L.Cle);
                }
                DateTime now = DateTime.Now;
                if (e.Occupe) calmeDepuis = DateTime.MinValue;
                else if (calmeDepuis == DateTime.MinValue) { calmeDepuis = now; if (premierCalme == DateTime.MinValue) premierCalme = now; }
                if (e.Installe) partiLe = DateTime.MinValue;
                else if (partiLe == DateTime.MinValue) partiLe = now;
                double calme = calmeDepuis == DateTime.MinValue ? 0 : (now - calmeDepuis).TotalSeconds;
                // Parti de la liste : on laisse 1,5 s de calme au désinstalleur pour finir de retirer ses fichiers.
                // S'il garde une fenêtre ouverte (« Terminer »), on n'attend pas plus de 45 s : le travail est fait.
                bool fini = !e.Installe && (calme >= 1.5 || (now - partiLe).TotalSeconds >= 45);
                Phase ph;
                if (fini) ph = Phase.Parti;
                else if (guetter && e.Installe) ph = Phase.EncoreLa;
                else if (e.Occupe || !e.Installe) ph = Phase.Attente;
                else if (calme < 8 && montree != Phase.EncoreLa) ph = Phase.Verification;
                else ph = Phase.EncoreLa;
                montree = ph;
                // Fermé en moins de 6 s : il a sans doute passé la main à un autre programme (Steam, Epic…).
                bool rapide = premierCalme != DateTime.MinValue && (premierCalme - debut).TotalSeconds < 6;
                var etat = e;
                U.SurUI(delegate { if (moi == tour && !passe && !ferme) MontrerPhase(ph, etat, rapide); });
                if (fini) return;
            }
        }

        void MontrerPhase(Phase ph, SuiviDesinstalleur.Etat e, bool rapide)
        {
            if (e != null) foreach (string n in e.Actifs) if (!suivis.Contains(n, StringComparer.OrdinalIgnoreCase)) suivis.Add(n);
            if (ph == Phase.Parti) { Parti(); return; }
            bool attente = ph == Phase.Attente || ph == Phase.Verification;
            bool avant = phase == Phase.Attente || phase == Phase.Verification;
            if (ligneSuivi == null || phase == Phase.Aucune || attente != avant)
            {
                Etat(0);
                corps.Children.Clear();
                if (attente) ConstruireAttente(); else ConstruireEncoreLa(rapide);
            }
            phase = ph;
            ligneSuivi.Text = TexteSuivi(ph, e);
        }

        void ConstruireAttente()
        {
            corps.Children.Add(Para("Le désinstalleur de « " + L.Nom + " » est ouvert. Suis ses étapes : Tweakium attend qu'il ait vraiment fini, puis cherche les restes tout seul.", Coul.Texte, Police.Nom));
            corps.Children.Add(LigneSuivi());
            corps.Children.Add(Para("Sa fenêtre n'apparaît pas ? Regarde dans la barre des tâches, elle est peut-être derrière.", Coul.Discret, Police.Petit));
            corps.Children.Add(Boutons(U.Bouton("C'est fini, chercher les restes", delegate { passe = true; Apres(); }, null, "E721")));
        }

        void ConstruireEncoreLa(bool rapide)
        {
            corps.Children.Add(Para(rapide
                ? "Le désinstalleur s'est fermé tout de suite : la désinstallation continue sans doute dans un autre programme (Steam, Epic Games, Battle.net…). Termine-la là-bas."
                : "« " + L.Nom + " » est toujours dans la liste des logiciels installés : la désinstallation a peut-être été annulée, ou elle n'est pas finie.", Coul.Orange, Police.Nom));
            corps.Children.Add(LigneSuivi());
            corps.Children.Add(Para("Si tu cherches maintenant, rien ne sera coché d'office : le logiciel est peut-être encore là.", Coul.Discret, Police.Petit));
            corps.Children.Add(Boutons(Fermer("Fermer", null),
                                       U.Bouton("Relancer le désinstalleur", LancerDesinstalleur, null, "E72C"),
                                       U.Bouton("Chercher quand même", delegate { passe = true; Apres(); }, "BoutonAccent", "E721")));
        }

        // Ligne vivante : ce que Tweakium attend en ce moment.
        UIElement LigneSuivi()
        {
            var sp = U.Pile(Orientation.Horizontal);
            sp.Margin = new Thickness(0, 2, 0, 12);
            var g = U.Glyphe("E916", 13, Coul.Sous);
            g.Margin = new Thickness(0, 0, 10, 0);
            g.VerticalAlignment = VerticalAlignment.Center;
            sp.Children.Add(g);
            ligneSuivi = U.Texte("", Coul.Sous, Police.Corps);
            ligneSuivi.VerticalAlignment = VerticalAlignment.Center;
            sp.Children.Add(ligneSuivi);
            return sp;
        }

        string TexteSuivi(Phase ph, SuiviDesinstalleur.Etat e)
        {
            string duree = Progression.Duree((DateTime.Now - debut).TotalSeconds);
            if (ph == Phase.EncoreLa)
                return Tweakium.L.T("Tweakium surveille la liste : dès que « " + L.Nom + " » en disparaît, la recherche des restes démarre toute seule.");
            if (ph == Phase.Verification)
                return Tweakium.L.T("Le désinstalleur s'est fermé. Je vérifie que « " + L.Nom + " » a bien disparu…");
            string noms = e == null ? "" : string.Join(", ", e.Actifs.Take(3)) + (e.Actifs.Length > 3 ? "…" : "");
            if (e != null && !e.Installe && noms.Length > 0)
                return Tweakium.L.T("« " + L.Nom + " » n'est plus dans la liste. J'attends que " + noms + " se ferme…");
            if (noms.Length > 0)
                return Tweakium.L.T("En cours : " + noms) + "  ·  " + duree;
            if (e != null && e.Msi)
                return Tweakium.L.T("Windows Installer termine la désinstallation…") + "  ·  " + duree;
            return Tweakium.L.T("Désinstalleur en cours") + "  ·  " + duree;
        }

        // Désinstallation finie, détectée toute seule : on passe aux restes (la fenêtre revient devant).
        void Parti()
        {
            encoreInstalle = false;
            double s = (DateTime.Now - debut).TotalSeconds;
            Journal.Ecrire("« " + L.Nom + " » désinstallé par son désinstalleur (fini au bout de " + Progression.Duree(s) + (suivis.Count > 0 ? ", suivi : " + string.Join(", ", suivis.Take(6)) : "") + "). Recherche des restes…");
            try { if (w.WindowState == WindowState.Minimized) w.WindowState = WindowState.Normal; w.Activate(); } catch { }
            Chercher();
        }

        // « C'est fini » ou « Chercher quand même » : l'utilisateur ne veut plus attendre.
        void Apres()
        {
            if (ferme) return;
            encoreInstalle = Reg.Existe(L.Cle);
            if (encoreInstalle && phase != Phase.EncoreLa)
            {
                // Toujours installé : on le dit, et on continue de guetter la liste (la recherche partira toute seule).
                passe = false;
                int moi = ++tour;
                var s = suivi;
                phase = Phase.Aucune;
                MontrerPhase(Phase.EncoreLa, null, false);
                if (s != null) U.Fond(delegate { Surveiller(s, moi, true); }, null);
                return;
            }
            Journal.Ecrire("« " + L.Nom + " » : recherche des restes" + (encoreInstalle ? " alors qu'il est toujours dans la liste des logiciels installés." : " (désinstalleur fini)."));
            Chercher();
        }

        void Chercher()
        {
            Etat(1);
            corps.Children.Clear();
            corps.Children.Add(Para("Recherche de ce que « " + L.Nom + " » a laissé sur le PC…", Coul.Texte, Police.Nom));
            corps.Children.Add(Para("Dossiers, raccourcis, registre, lancement avec Windows, tâches planifiées, services et pare-feu.", Coul.Discret, Police.Petit));
            List<Reste> r = null;
            bool decocher = encoreInstalle && !Programme.Simulation && !force;
            bool cleSure = force;
            U.FondSta(delegate { r = Restes.Chercher(L, autres, cleSure, decocher); }, delegate
            {
                restes = r ?? new List<Reste>();
                if (!ferme) AfficherRestes();
            });
        }

        static string Pluriel(string type, int n)
        {
            switch (type)
            {
                case "Dossier": return n > 1 ? "Dossiers" : "Dossier";
                case "Raccourci": return n > 1 ? "Raccourcis" : "Raccourci";
                case "Clé": return n > 1 ? "Clés du registre" : "Clé du registre";
                case "Valeur": return "Lancement avec Windows";
                case "Tâche": return n > 1 ? "Tâches planifiées" : "Tâche planifiée";
                case "Service": return n > 1 ? "Services" : "Service";
                case "Pare-feu": return n > 1 ? "Règles du pare-feu" : "Règle du pare-feu";
            }
            return type;
        }
        static string GlypheType(string type)
        {
            switch (type)
            {
                case "Dossier": return "E8B7";
                case "Raccourci": return "E71B";
                case "Clé": return "E8D7";
                case "Valeur": return "E7E8";
                case "Tâche": return "E787";
                case "Service": return "E713";
                case "Pare-feu": return "EA18";
            }
            return "E8A5";
        }

        void AfficherRestes()
        {
            Etat(1);
            corps.Children.Clear();
            if (restes.Count == 0)
            {
                Etat(3);
                var ok = U.Pile(Orientation.Horizontal);
                var g = U.Glyphe("E73E", 16, Coul.Vert);
                g.Margin = new Thickness(0, 0, 10, 0);
                ok.Children.Add(g);
                ok.Children.Add(U.Gras("Aucun reste trouvé : « " + L.Nom + " » est parti proprement.", Coul.Texte, Police.Nom));
                corps.Children.Add(ok);
                corps.Children.Add(Boutons(Fermer("Fermer", "BoutonAccent")));
                return;
            }

            corps.Children.Add(U.Gras(restes.Count + (restes.Count > 1 ? " restes trouvés" : " reste trouvé"), Coul.Texte, Police.Nom));
            corps.Children.Add(Para("Coché = sera supprimé. Les fichiers vont dans la Corbeille ; le registre, les tâches et les services sont sauvegardés avant.", Coul.Sous, Police.Petit));
            var leg = U.Pile(Orientation.Horizontal);
            leg.Margin = new Thickness(0, 0, 0, 12);
            foreach (var x in new[] { new[] { Coul.Vert, "Lié à coup sûr (coché)" }, new[] { Coul.Orange, "Peut-être lié : vérifie avant de cocher" } })
            {
                var pt = new Border();
                pt.Width = 8; pt.Height = 8; pt.CornerRadius = new CornerRadius(2); pt.Background = Coul.P(x[0]); pt.Margin = new Thickness(0, 0, 8, 0); pt.VerticalAlignment = VerticalAlignment.Center;
                leg.Children.Add(pt);
                var t = U.Texte(x[1], Coul.Discret, Police.Petit, new Thickness(0, 0, 18, 0));
                leg.Children.Add(t);
            }
            corps.Children.Add(leg);
            if (restes.Any(r => r.Perso))
                corps.Children.Add(Para("Les dossiers « réglages et données » gardent les réglages du logiciel, et parfois des sauvegardes de jeu. Décoche-les si tu comptes le réinstaller.", Coul.Discret, Police.Petit));

            var liste = new StackPanel();
            foreach (var grp in restes.GroupBy(r => r.Type).OrderBy(g => Restes.Ordre(g.Key)))
            {
                var tg = U.Pile(Orientation.Horizontal);
                tg.Margin = new Thickness(0, liste.Children.Count == 0 ? 0 : 14, 0, 6);
                var gl = U.Glyphe(GlypheType(grp.Key), 13, Coul.Discret);
                gl.Margin = new Thickness(0, 0, 8, 0);
                gl.VerticalAlignment = VerticalAlignment.Center;
                tg.Children.Add(gl);
                tg.Children.Add(U.Gras(Pluriel(grp.Key, grp.Count()) + "  ·  " + grp.Count(), Coul.Sous, Police.Petit));
                liste.Children.Add(tg);
                foreach (var r in grp.OrderByDescending(x => x.Sur).ThenBy(x => x.Affiche, StringComparer.CurrentCultureIgnoreCase))
                    liste.Children.Add(LigneReste(r));
            }
            var defile = new ScrollViewer();
            defile.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            defile.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            defile.MaxHeight = 360;
            defile.Content = liste;
            var cadre = U.Carte(new Thickness(0), new Thickness(14, 12, 8, 12));
            cadre.Child = defile;
            corps.Children.Add(cadre);

            // Bas : tout cocher / décocher, garder, supprimer.
            var bas = U.Grille("*", "Auto");
            bas.Margin = new Thickness(0, 16, 0, 0);
            var gauche = U.Pile(Orientation.Horizontal);
            gauche.VerticalAlignment = VerticalAlignment.Center;
            gauche.Children.Add(U.Bouton("Tout cocher", delegate { foreach (var r in restes) r.Case.IsChecked = true; }, "BoutonLien", null));
            gauche.Children.Add(U.Bouton("Tout décocher", delegate { foreach (var r in restes) r.Case.IsChecked = false; }, "BoutonLien", null));
            boutonSupprimer = U.Bouton("Supprimer", Supprimer, "BoutonAccent", "E74D");
            var droite = Boutons(Fermer("Tout garder", null), boutonSupprimer);
            droite.Margin = new Thickness(0);
            U.Cellule(bas, gauche, 0); U.Cellule(bas, droite, 1);
            corps.Children.Add(bas);
            MajBouton();
        }

        UIElement LigneReste(Reste r)
        {
            var g = U.Grille("Auto", "Auto", "*", "Auto");
            g.Margin = new Thickness(0, 4, 0, 4);
            var cb = new CheckBox();
            var stc = U.Style("Case");   // une vraie case à cocher (« sera supprimé »), pas un interrupteur
            if (stc != null) cb.Style = stc;
            cb.IsChecked = r.Sur;
            cb.Margin = new Thickness(0, 0, 12, 0);
            cb.VerticalAlignment = VerticalAlignment.Center;
            cb.Checked += delegate { MajBouton(); };
            cb.Unchecked += delegate { MajBouton(); };
            r.Case = cb;
            var pt = new Border();
            pt.Width = 8; pt.Height = 8; pt.CornerRadius = new CornerRadius(2); pt.Background = Coul.P(r.Sur ? Coul.Vert : Coul.Orange);
            pt.Margin = new Thickness(0, 0, 10, 0); pt.VerticalAlignment = VerticalAlignment.Center;
            var tx = new StackPanel();
            tx.VerticalAlignment = VerticalAlignment.Center;
            var nom = U.Texte(r.Affiche, Coul.Texte, Police.Petit);
            nom.TextTrimming = TextTrimming.CharacterEllipsis;
            nom.TextWrapping = TextWrapping.NoWrap;
            tx.Children.Add(nom);
            var info = U.Texte(r.Info, Coul.Discret, Police.Petit, new Thickness(0, 1, 0, 0));
            info.TextTrimming = TextTrimming.CharacterEllipsis;
            info.TextWrapping = TextWrapping.NoWrap;
            tx.Children.Add(info);
            var taille = U.Texte(r.Taille > 0 ? U.Taille(r.Taille) : "", Coul.Sous, Police.Petit, new Thickness(12, 0, 6, 0));
            taille.VerticalAlignment = VerticalAlignment.Center;
            g.ToolTip = r.Affiche + "\n" + r.Info;
            g.Background = Brushes.Transparent;
            g.Cursor = Cursors.Hand;
            g.MouseLeftButtonUp += delegate (object s, MouseButtonEventArgs e)
            {
                try
                {
                    var src = e.OriginalSource as DependencyObject;
                    while (src != null && !ReferenceEquals(src, g)) { if (src is CheckBox) return; src = src is Visual ? VisualTreeHelper.GetParent(src) : null; }
                }
                catch { }
                cb.IsChecked = cb.IsChecked != true;
            };
            U.Cellule(g, cb, 0); U.Cellule(g, pt, 1); U.Cellule(g, tx, 2); U.Cellule(g, taille, 3);
            return g;
        }

        void MajBouton()
        {
            if (boutonSupprimer == null) return;
            var choix = restes.Where(r => r.Case != null && r.Case.IsChecked == true).ToList();
            long t = choix.Where(r => r.Taille > 0).Sum(r => r.Taille);
            var sp = boutonSupprimer.Content as StackPanel;
            string texte = choix.Count == 0 ? "Rien de coché" : "Supprimer " + choix.Count + (choix.Count > 1 ? " éléments" : " élément") + (t > 0 ? "  ·  " + U.Taille(t) : "");
            if (sp != null && sp.Children.Count > 1) ((TextBlock)sp.Children[1]).Text = Tweakium.L.T(texte);
            boutonSupprimer.IsEnabled = choix.Count > 0;
        }

        void Supprimer()
        {
            var choix = restes.Where(r => r.Case != null && r.Case.IsChecked == true).ToList();
            if (choix.Count == 0) return;
            long t = choix.Where(r => r.Taille > 0).Sum(r => r.Taille);
            string q = "Supprimer " + choix.Count + (choix.Count > 1 ? " éléments laissés" : " élément laissé") + " par « " + L.Nom + " »" + (t > 0 ? " (" + U.Taille(t) + ")" : "") + " ?\n\n" +
                       "Les fichiers et dossiers vont dans la Corbeille. Le registre, les tâches, les services et les règles du pare-feu sont sauvegardés avant dans :\n" + Restes.DossierSauvegardes;
            if (choix.Any(r => !r.Sur)) q += "\n\nAttention : tu as coché des éléments « peut-être liés ». Vérifie qu'ils ne servent pas à un autre logiciel.";
            if (Boite.Question(q, "Tweakium", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

            occupe = true;
            Etat(2);
            corps.Children.Clear();
            corps.Children.Add(Para("Suppression en cours…", Coul.Texte, Police.Nom));
            Bilan b = null;
            U.FondSta(delegate { b = Restes.Supprimer(L, choix); }, delegate
            {
                occupe = false;
                change = true;
                AfficherBilan(b);
            });
        }

        void AfficherBilan(Bilan b)
        {
            Etat(3);
            corps.Children.Clear();
            if (b == null)
            {
                corps.Children.Add(Para("La suppression s'est arrêtée sur une erreur : regarde le journal en bas de la fenêtre principale.", Coul.Rouge, Police.Corps));
                corps.Children.Add(Boutons(Fermer("Fermer", "BoutonAccent")));
                return;
            }
            if (b.Simulation)
            {
                corps.Children.Add(Para("Simulation : rien n'a été supprimé. " + b.Ok + (b.Ok > 1 ? " éléments l'auraient été" : " élément l'aurait été") + " (la liste est dans le journal).", Coul.Orange, Police.Nom));
                corps.Children.Add(Boutons(Fermer("Fermer", "BoutonAccent")));
                return;
            }
            var ok = U.Pile(Orientation.Horizontal);
            var g = U.Glyphe("E73E", 16, Coul.Vert);
            g.Margin = new Thickness(0, 0, 10, 0);
            ok.Children.Add(g);
            ok.Children.Add(U.Gras("« " + L.Nom + " » est désinstallé et nettoyé.", Coul.Texte, Police.Nom));
            ok.Margin = new Thickness(0, 0, 0, 10);
            corps.Children.Add(ok);
            corps.Children.Add(Para(b.Ok + (b.Ok > 1 ? " éléments supprimés" : " élément supprimé") + (b.Libere > 0 ? ", " + U.Taille(b.Libere) + " libérés (dans la Corbeille tant que tu ne la vides pas)" : "") + ".", Coul.Sous, Police.Corps));
            if (b.Echecs.Count > 0)
            {
                corps.Children.Add(Para(b.Echecs.Count + (b.Echecs.Count > 1 ? " éléments n'ont pas pu être supprimés" : " élément n'a pas pu être supprimé") + " (souvent un fichier encore ouvert : redémarre le PC puis relance la désinstallation) :", Coul.Orange, Police.Petit));
                foreach (string e in b.Echecs.Take(8)) corps.Children.Add(Para("•  " + e, Coul.Discret, Police.Petit));
                if (b.Echecs.Count > 8) corps.Children.Add(Para("… et " + U.Pluriel(b.Echecs.Count - 8, "autre", "autres") + ", voir liste.txt dans la sauvegarde.", Coul.Discret, Police.Petit));
            }
            string dossier = b.Sauvegarde;
            corps.Children.Add(Boutons(U.Bouton("Ouvrir la sauvegarde", delegate { if (Directory.Exists(dossier)) U.Explorer(dossier); }, null, "E838"), Fermer("Fermer", "BoutonAccent")));
        }
    }

    // ----- La page -----
    // Les logiciels sont rangés par type (Jeux, Navigateurs, Pilotes… : voir TypesLogiciels.cs), un bloc par type.
    // Les blocs sont fermés d'office : un clic ouvre un bloc et ses logiciels s'affichent collés dessous (ceux ouverts
    // sont retenus). Le tri choisi range les logiciels dans chaque bloc. Pendant une recherche, tout ce qui correspond est ouvert.
    // Clic droit sur un logiciel : le ranger dans un autre type.
    public class PageDesinstaller : Page
    {
        class Ligne { public LogicielInstalle L; public Rangement R; public Border Carte; public BlocsTypes.Element E; public bool Visible { get { return E.Visible; } } }
        readonly List<Ligne> lignes = new List<Ligne>();
        List<LogicielInstalle> tous = new List<LogicielInstalle>();
        BlocsTypes blocs;
        bool lecture;
        DateTime lu = DateTime.MinValue;
        string signature = "";
        string tri = "Nom";

        bool Fige { get { return TexteRecherche.Length > 0; } }

        public PageDesinstaller()
        {
            Cle = "Désinstaller"; Titre = "Désinstaller des logiciels"; TitreNav = "Désinstaller"; Glyphe = "E74D";
            SousTitre = "Lance le désinstalleur du logiciel, puis cherche ce qu'il oublie (dossiers, raccourcis, registre, tâches, services). Tu vois tout avant : les fichiers vont dans la Corbeille, le reste est sauvegardé.";
            AvecRecherche = true;
        }

        protected override void Remplir()
        {
            blocs = new BlocsTypes("ouverts");
            blocs.Couleur = Couleur;
            blocs.Fige = delegate { return Fige; };
            blocs.TexteCompte = delegate (BlocsTypes.Bloc g, bool fige)
            {
                int n = g.Elements.Count, vis = g.Elements.Count(x => x.Visible);
                long taille = g.Elements.Where(x => !fige || x.Visible).Sum(x => ((Ligne)x.Objet).L.Taille);
                string compte = fige && vis < n ? vis + " sur " + U.Pluriel(n, "logiciel", "logiciels") : U.Pluriel(n, "logiciel", "logiciels");
                return L.T(compte) + (taille > 0 ? "  ·  " + U.Taille(taille) : "");
            };
            AjouterBouton(U.Bouton("Relire la liste", delegate { Lire(true); }, null, "E72C"));
            AjouterBouton(blocs.CreerBoutonTout());
            AjouterBouton(U.Bouton("Applis du Store", delegate { U.Lancer("explorer.exe", "ms-settings:appsfeatures"); }, null, "E719"));
            AjouterBouton(U.Bouton("Sauvegardes", delegate
            {
                try { Directory.CreateDirectory(Restes.DossierSauvegardes); } catch { }
                U.Explorer(Restes.DossierSauvegardes);
            }, null, "E838"));

            // Tri (dans chaque bloc) et, à droite, la recherche sur internet des logiciels inconnus.
            var rang = new DockPanel();
            rang.Margin = new Thickness(0, 0, 0, 12);
            var net = blocs.CaseInternet(ChercherInconnus);
            net.Margin = new Thickness(16, 0, 0, 0);
            DockPanel.SetDock(net, Dock.Right);
            rang.Children.Add(net);

            var puces = U.Pile(Orientation.Horizontal);
            puces.Children.Add(U.Texte("Trier par", Coul.Discret, Police.Petit, new Thickness(2, 0, 10, 0)));
            ((TextBlock)puces.Children[0]).VerticalAlignment = VerticalAlignment.Center;
            string groupe = "Tri" + Guid.NewGuid().ToString("N");
            foreach (var t in new[] { new[] { "Nom", "Nom" }, new[] { "Taille", "Taille" }, new[] { "Date", "Date d'installation" }, new[] { "Editeur", "Éditeur" } })
            {
                var rb = new RadioButton();
                var st = U.Style("Puce");
                if (st != null) rb.Style = st;
                rb.GroupName = groupe;
                rb.Content = L.T(t[1]);
                rb.FontSize = Police.Petit;
                rb.Margin = new Thickness(0, 0, 6, 0);
                if (t[0] == "Nom") rb.IsChecked = true;
                string cle = t[0];
                rb.Checked += delegate { tri = cle; Placer(); };
                puces.Children.Add(rb);
            }
            rang.Children.Add(puces);
            Liste.Children.Add(rang);

            Liste.Children.Add(blocs.Zone);
            Lire(false);
        }

        public override void Affichee()
        {
            if (blocs == null) return;
            if (!lecture && (DateTime.Now - lu).TotalSeconds > 30) Lire(false);
        }

        void Lire(bool forcer)
        {
            if (lecture) return;
            lecture = true;
            lu = DateTime.Now;
            if (lignes.Count == 0) blocs.Vider(U.Texte("Lecture des logiciels installés…", Coul.Discret, Police.Petit));
            List<LogicielInstalle> res = null;
            List<Rangement> rangs = null;
            var sw = Stopwatch.StartNew();
            U.Fond(delegate
            {
                res = Installes.Lire();
                rangs = res.Select(x => TypesLogiciels.Classer(x)).ToList();
            }, delegate
            {
                lecture = false;
                Programme.Trace("logiciels installés lus et rangés par type en " + sw.ElapsedMilliseconds + " ms");
                res = res ?? new List<LogicielInstalle>();
                string sig = string.Join("\n", res.Select(x => x.Cle + "|" + x.Version + "|" + x.Nom).OrderBy(x => x, StringComparer.Ordinal));
                if (!forcer && sig == signature && lignes.Count > 0) return;
                signature = sig;
                tous = res;
                Construire_(rangs);
            });
        }

        void Construire_(List<Rangement> rangs)
        {
            lignes.Clear();
            if (tous.Count == 0)
            {
                blocs.Vider(U.Texte("Aucun logiciel trouvé dans la liste de Windows.", Coul.Discret, Police.Petit));
                MajCompteur();
                return;
            }
            for (int i = 0; i < tous.Count; i++)
            {
                var li = new Ligne { L = tous[i], R = rangs != null && i < rangs.Count && rangs[i] != null ? rangs[i] : TypesLogiciels.Classer(tous[i]) };
                li.Carte = Carte(li);
                li.E = new BlocsTypes.Element { Carte = li.Carte, Objet = li, Type = li.R.Type };
                lignes.Add(li);
            }
            blocs.Construire(TypesLogiciels.Liste);
            Placer();
            ChercherInconnus();
        }

        // Range chaque logiciel dans le bloc de son type, dans l'ordre du tri choisi.
        void Placer()
        {
            if (blocs == null || blocs.Blocs.Count == 0) return;
            IEnumerable<Ligne> o;
            switch (tri)
            {
                case "Taille": o = lignes.OrderByDescending(x => x.L.Taille).ThenBy(x => x.L.Nom, StringComparer.CurrentCultureIgnoreCase); break;
                case "Date": o = lignes.OrderByDescending(x => x.L.Date ?? DateTime.MinValue).ThenBy(x => x.L.Nom, StringComparer.CurrentCultureIgnoreCase); break;
                case "Editeur": o = lignes.OrderBy(x => string.IsNullOrEmpty(x.L.Editeur) ? "\uffff" : x.L.Editeur, StringComparer.CurrentCultureIgnoreCase).ThenBy(x => x.L.Nom, StringComparer.CurrentCultureIgnoreCase); break;
                default: o = lignes.OrderBy(x => x.L.Nom, StringComparer.CurrentCultureIgnoreCase); break;
            }
            foreach (var l in lignes) l.E.Type = l.R.Type;
            blocs.Placer(o.Select(x => x.E));
            Filtrer();
        }

        // Recherche : le nom, l'éditeur ou le type (« jeux » montre tous les jeux).
        void Filtrer()
        {
            if (blocs == null) return;
            string q = TexteRecherche.ToLowerInvariant();
            foreach (var l in lignes)
            {
                l.E.Visible = q.Length == 0 || l.L.Cherche.Contains(q) || (l.R.Type + " " + L.T(l.R.Type)).ToLowerInvariant().Contains(q);
                l.Carte.Visibility = l.E.Visible ? Visibility.Visible : Visibility.Collapsed;
            }
            blocs.Maj();
            MajCompteur();
        }

        void ChercherInconnus()
        {
            if (blocs == null) return;
            blocs.ChercherInconnus(lignes.Where(x => x.R.Inconnu).Select(x => x.L.Nom), Reclasser);
        }

        void Reclasser()
        {
            foreach (var l in lignes) l.R = TypesLogiciels.Classer(l.L);
            Placer();
        }

        // ---------- Une ligne ----------
        Border Carte(Ligne li)
        {
            var l = li.L;
            var carte = new Border();
            carte.Background = Coul.P(Coul.Carte);
            carte.BorderBrush = Coul.P(Coul.Bord);
            carte.BorderThickness = new Thickness(0, 1, 0, 0);
            carte.Padding = new Thickness(22, 10, 12, 10);   // l'icône du logiciel tombe sous celle du bloc
            var g = U.Grille("Auto", "*", "Auto", "Auto", "Auto");
            UIElement ic;
            if (l.Image != null)
            {
                var img = new Image();
                img.Source = l.Image; img.Width = 24; img.Height = 24;
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                ic = img;
            }
            else
            {
                // Pas d'icône dans le registre (Chrome ou Edge installés par MSI, par exemple) : le logo de la page Installer
                // du logiciel au nom le plus proche (« Google Chrome » → Chrome), sinon le glyphe gris.
                var a = LogicielDuCatalogue(l.Nom);
                var logo = a == null ? null : IconesSites.Logo(a.Lien, a.Winget);
                if (logo != null)
                {
                    var img = new Image();
                    img.Source = logo; img.Width = 24; img.Height = 24;
                    RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                    ic = img;
                }
                else ic = U.Icone("E71D", Coul.Sous, 26, 13, 12);
            }
            ((FrameworkElement)ic).Margin = new Thickness(0, 0, 12, 0);
            ((FrameworkElement)ic).VerticalAlignment = VerticalAlignment.Center;

            var tx = new StackPanel();
            tx.VerticalAlignment = VerticalAlignment.Center;
            var nom = U.Gras(l.Nom, Coul.Texte, Police.Corps);
            nom.TextTrimming = TextTrimming.CharacterEllipsis;
            tx.Children.Add(nom);
            string sous = string.Join("  ·  ", new[] { l.Editeur, l.Version }.Where(x => !string.IsNullOrEmpty(x)));
            if (l.Casse) sous = (sous.Length > 0 ? sous + "  ·  " : "") + "désinstalleur introuvable";
            if (sous.Length > 0)
            {
                var st = U.Texte(sous, l.Casse ? Coul.Orange : Coul.Discret, Police.Petit, new Thickness(0, 2, 0, 0));
                st.TextTrimming = TextTrimming.CharacterEllipsis;
                tx.Children.Add(st);
            }

            var taille = U.Texte(l.Taille > 0 ? U.Taille(l.Taille) : "", Coul.Sous, Police.Petit, new Thickness(12, 0, 0, 0));
            taille.Width = 70; taille.TextAlignment = TextAlignment.Right; taille.VerticalAlignment = VerticalAlignment.Center;
            var date = U.Texte(l.Date.HasValue ? l.Date.Value.ToString("dd/MM/yyyy") : "", Coul.Discret, Police.Petit, new Thickness(12, 0, 0, 0));
            date.Width = 76; date.TextAlignment = TextAlignment.Right; date.VerticalAlignment = VerticalAlignment.Center;

            bool force = l.SansDesinstalleur;
            var bouton = U.Bouton(force ? "Retirer" : "Désinstaller", delegate { Desinstaller(l); }, force ? "BoutonDanger" : null, "E74D");
            bouton.Margin = new Thickness(16, 0, 0, 0);
            bouton.VerticalAlignment = VerticalAlignment.Center;
            bouton.ToolTip = L.T(force ? "Pas de désinstalleur utilisable : chercher ce qui reste et le retirer" : "Lancer le désinstalleur, puis chercher ce qui reste");
            if (!force)
            {
                // Une corbeille discrète sur chaque ligne ; le bouton complet n'apparaît qu'au survol de la ligne (ou au clavier).
                // Sa place reste réservée : rien ne bouge quand il apparaît.
                bouton.Padding = new Thickness(12, 6, 12, 6);
                var sp = bouton.Content as StackPanel;
                var libelle = sp != null && sp.Children.Count > 1 ? sp.Children[1] : null;
                var discret = U.Style("BoutonLien");
                var plein = U.Style("Bouton");
                Action<bool> montrer = delegate (bool v)
                {
                    if (discret != null && plein != null) bouton.Style = v ? plein : discret;
                    if (libelle != null) libelle.Opacity = v ? 1 : 0;
                };
                montrer(false);
                carte.MouseEnter += delegate { montrer(true); };
                carte.MouseLeave += delegate { montrer(bouton.IsKeyboardFocused); };
                bouton.GotKeyboardFocus += delegate { montrer(true); };
                bouton.LostKeyboardFocus += delegate { montrer(carte.IsMouseOver); };
            }

            U.Cellule(g, ic, 0); U.Cellule(g, tx, 1); U.Cellule(g, taille, 2); U.Cellule(g, date, 3); U.Cellule(g, bouton, 4);
            carte.Child = g;
            carte.MouseEnter += delegate { carte.Background = Coul.P(Coul.Survol); };
            carte.MouseLeave += delegate { carte.Background = Coul.P(Coul.Carte); };
            // Fiche du logiciel (type, éditeur, dossier, désinstalleur) : dans une infobulle sur son nom.
            Detail.InfoBulle(tx, l.Nom, delegate { return Expliquer(li); });
            // Clic droit : le ranger dans un autre type.
            carte.MouseRightButtonUp += delegate (object s, MouseButtonEventArgs e) { e.Handled = true; Ranger(li); };
            return carte;
        }

        // Logiciel de la page Installer dont le nom est dans celui du logiciel installé, mot pour mot (le plus long gagne :
        // « Mozilla Firefox ESR » → Firefox ESR plutôt que Firefox).
        static Logiciel LogicielDuCatalogue(string nom)
        {
            var cat = Cat.Logiciels;
            if (cat == null || string.IsNullOrEmpty(nom)) return null;
            string n = " " + Regex.Replace(nom.ToLowerInvariant(), @"[()\[\],]", " ") + " ";
            Logiciel meilleur = null;
            foreach (var a in cat)
            {
                if (string.IsNullOrEmpty(a.Nom) || a.Nom.Length < 4) continue;
                if (n.IndexOf(" " + a.Nom.ToLowerInvariant() + " ", StringComparison.Ordinal) < 0) continue;
                if (meilleur == null || a.Nom.Length > meilleur.Nom.Length) meilleur = a;
            }
            return meilleur;
        }

        UIElement Expliquer(Ligne li)
        {
            var l = li.L;
            var p = new List<string[]>();
            var t = TypesLogiciels.De(li.R.Type);
            p.Add(Detail.P(li.R.Type, t != null ? t.Couleur : Coul.Neutre));
            p.Add(Detail.P(l.Utilisateur ? "Pour ton compte" : "Pour tout le PC", Coul.Neutre));
            if (l.Msi) p.Add(Detail.P("Windows Installer", Coul.Neutre));
            if (l.Bits32) p.Add(Detail.P("32 bits", Coul.Neutre));
            if (l.Casse) p.Add(Detail.P("Désinstalleur introuvable", Coul.Orange));
            else if (l.SansDesinstalleur) p.Add(Detail.P("Pas de désinstalleur", Coul.Orange));
            var sb = new StringBuilder();
            sb.AppendLine("Type : " + li.R.Type + " (" + li.R.Pourquoi + ")");
            if (!string.IsNullOrEmpty(l.Editeur)) sb.AppendLine("Éditeur : " + l.Editeur);
            if (!string.IsNullOrEmpty(l.Version)) sb.AppendLine("Version : " + l.Version);
            if (l.Taille > 0) sb.AppendLine("Taille : " + U.Taille(l.Taille));
            if (l.Date.HasValue) sb.AppendLine("Installé le " + l.Date.Value.ToString("dd/MM/yyyy"));
            sb.AppendLine();
            sb.AppendLine("Dossier : " + (string.IsNullOrEmpty(l.Dossier) ? "inconnu (les restes sont cherchés par le nom)" : l.Dossier));
            sb.AppendLine();
            sb.AppendLine("Clic droit : le ranger dans un autre type.");
            string texte = sb.ToString().TrimEnd();
            string extra = "Désinstalleur : " + (!string.IsNullOrEmpty(l.CodeMsi) ? "msiexec /x " + l.CodeMsi : (string.IsNullOrEmpty(l.Commande) ? "aucun" : l.Commande)) + "\nClé : " + Regex.Replace(l.Cle ?? "", @"^(HK\w+):\\", "$1\\");
            return Detail.Carte(l.Nom, p, texte, "", extra);
        }

        // Clic droit : choisir le type d'un logiciel. Retenu sur le PC, avant tout le reste.
        void Ranger(Ligne li)
        {
            if (BlocsTypes.Ranger(li.L.Nom, li.R.Type, li.R.ParToi, TypesLogiciels.Liste, Couleur)) Reclasser();
        }

        void Desinstaller(LogicielInstalle l)
        {
            if (FenetreDesinstallation.Ouvrir(l, tous, l.SansDesinstalleur)) Lire(true);
        }

        public override void QuandFiltre()
        {
            Filtrer();
        }

        public override void MajCompteur()
        {
            if (Compteur == null) return;
            int n = lignes.Count;
            if (n == 0) { Compteur.Text = ""; return; }
            int vis = lignes.Count(l => l.Visible);
            long t = tous.Sum(l => l.Taille);
            Compteur.Text = L.T((vis < n ? vis + " sur " : "") + U.Pluriel(n, "logiciel installé", "logiciels installés")) + (t > 0 ? "  " + L.T("·  " + U.Taille(t) + " au total") : "");
        }
    }
}
