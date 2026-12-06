// Tweakium : état RÉEL de chaque réglage, lu sur le PC sans PowerShell, au lancement (premier compris) et quand la
// fenêtre revient au premier plan. Un réglage est « Déjà fait » dès que Windows est réglé ainsi : de base, par
// l'utilisateur dans Paramètres, par un autre outil ou un script. Ce qu'il faut lire vient du catalogue (« Verifier »,
// voir « 4 bis. Vérifications » dans engine\Tweakium.ps1) : valeurs du registre, services, plan et réglages
// d'alimentation, fonctions de Windows, tâches planifiées, fichier hosts, pare-feu, démarrage (BCD), WMI…
// Chaque lecture répond oui, non, ou « je ne sais pas » (null) : une lecture impossible n'affiche jamais « Déjà fait ».
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Tweakium
{
    // ----- Registre lu par la détection : le vrai, ou un registre en mémoire pour l'autotest -----
    public class LecteurRegistre
    {
        public static readonly LecteurRegistre Reel = new LecteurRegistre();

        // Clé ouverte en lecture ; null si elle n'existe pas. Un refus d'accès remonte (lecture « inconnue »).
        // Les clés de Microsoft Defender ne sont JAMAIS lues : un programme inconnu qui lit les réglages de l'antivirus au
        // démarrage est pris pour un logiciel malveillant (Bearfoos.A!ml, vu quand Tweakium lisait « Accès contrôlé aux dossiers »).
        // Ces lignes restent « je ne sais pas » ; leur état vient seulement de ce que Tweakium a lui-même fait.
        static RegistryKey Ouvrir(string chemin)
        {
            if (CleDefender(chemin)) throw new UnauthorizedAccessException("réglage de Microsoft Defender : jamais lu par Tweakium");
            string sous;
            RegistryKey r = Reg.Racine(chemin, out sous);
            if (r == null) throw new ArgumentException("racine de registre inconnue : " + chemin);
            if (sous.Length == 0) return r;
            try { return r.OpenSubKey(sous, false); }
            finally { r.Dispose(); }
        }

        public static bool CleDefender(string chemin)
        {
            return chemin != null && (chemin.IndexOf(@"\Windows Defender", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                      chemin.IndexOf(@"\Microsoft Antimalware", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        public virtual bool CleExiste(string chemin)
        {
            using (var k = Ouvrir(chemin)) return k != null;
        }

        // false si la valeur (ou la clé) n'existe pas.
        public virtual bool Lire(string chemin, string nom, out object valeur, out RegistryValueKind type)
        {
            valeur = null; type = RegistryValueKind.Unknown;
            using (var k = Ouvrir(chemin))
            {
                if (k == null || !Reg.AValeur(k, nom)) return false;
                type = k.GetValueKind(nom);
                valeur = k.GetValue(nom, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                return valeur != null;
            }
        }

        public virtual string[] NomsValeurs(string chemin)
        {
            using (var k = Ouvrir(chemin)) return k == null ? new string[0] : k.GetValueNames();
        }

        // Toutes les valeurs d'une clé, la clé ouverte une seule fois (règles du pare-feu : des centaines, voire des milliers ;
        // les lire une par une avec Lire rouvrait la clé et relisait tous ses noms à chaque fois).
        public virtual List<object> Valeurs(string chemin)
        {
            var l = new List<object>();
            using (var k = Ouvrir(chemin))
            {
                if (k == null) return l;
                foreach (string nom in k.GetValueNames())
                {
                    object v = k.GetValue(nom, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                    if (v != null) l.Add(v);
                }
            }
            return l;
        }
    }

    // Registre en mémoire (autotest) : rien n'est lu ni écrit sur le PC. Les vérifications qui ne passent pas par le
    // registre (fichiers, tâches, WMI…) répondent ce que « Sortes » leur fait répondre (absent = « je ne sais pas »).
    public class RegistreSimule : LecteurRegistre
    {
        class Valeur { public object Donnee; public RegistryValueKind Type; }
        readonly Dictionary<string, Dictionary<string, Valeur>> cles = new Dictionary<string, Dictionary<string, Valeur>>(StringComparer.OrdinalIgnoreCase);
        public readonly Dictionary<string, bool> Sortes = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        public int Souris = -1;   // accélération lue en direct : -1 = selon Sortes, 0 = coupée, 1 = active

        public static string Normaliser(string chemin)
        {
            string c = (chemin ?? "").Trim();
            if (c.StartsWith("Microsoft.PowerShell.Core\\Registry::", StringComparison.OrdinalIgnoreCase)) c = c.Substring(37);
            if (c.StartsWith("Registry::", StringComparison.OrdinalIgnoreCase)) c = c.Substring(10);
            int i = c.IndexOf('\\');
            string tete = (i < 0 ? c : c.Substring(0, i)).TrimEnd(':').ToUpperInvariant();
            string reste = i < 0 ? "" : c.Substring(i + 1).Trim('\\');
            switch (tete)
            {
                case "HKLM": tete = "HKEY_LOCAL_MACHINE"; break;
                case "HKCU": tete = "HKEY_CURRENT_USER"; break;
                case "HKCR": tete = "HKEY_CLASSES_ROOT"; break;
                case "HKU": tete = "HKEY_USERS"; break;
                case "HKCC": tete = "HKEY_CURRENT_CONFIG"; break;
            }
            while (reste.Contains("\\\\")) reste = reste.Replace("\\\\", "\\");
            return reste.Length == 0 ? tete : tete + "\\" + reste;
        }

        public void CreerCle(string chemin)
        {
            string c = Normaliser(chemin);
            while (true)
            {
                if (!cles.ContainsKey(c)) cles[c] = new Dictionary<string, Valeur>(StringComparer.OrdinalIgnoreCase);
                int i = c.LastIndexOf('\\');
                if (i < 0) break;
                c = c.Substring(0, i);
            }
        }
        public void Ecrire(string chemin, string nom, object donnee, RegistryValueKind type)
        {
            CreerCle(chemin);
            cles[Normaliser(chemin)][nom ?? ""] = new Valeur { Donnee = donnee, Type = type };
        }
        public void Supprimer(string chemin, string nom)
        {
            Dictionary<string, Valeur> d;
            if (cles.TryGetValue(Normaliser(chemin), out d)) d.Remove(nom ?? "");
        }
        public void SupprimerCle(string chemin)
        {
            string c = Normaliser(chemin);
            foreach (string k in cles.Keys.Where(x => string.Equals(x, c, StringComparison.OrdinalIgnoreCase) || x.StartsWith(c + "\\", StringComparison.OrdinalIgnoreCase)).ToList()) cles.Remove(k);
        }

        public override bool CleExiste(string chemin) { return cles.ContainsKey(Normaliser(chemin)); }
        public override bool Lire(string chemin, string nom, out object valeur, out RegistryValueKind type)
        {
            valeur = null; type = RegistryValueKind.Unknown;
            Dictionary<string, Valeur> d; Valeur v;
            if (!cles.TryGetValue(Normaliser(chemin), out d) || !d.TryGetValue(nom ?? "", out v)) return false;
            valeur = v.Donnee; type = v.Type;
            return true;
        }
        public override string[] NomsValeurs(string chemin)
        {
            Dictionary<string, Valeur> d;
            return cles.TryGetValue(Normaliser(chemin), out d) ? d.Keys.ToArray() : new string[0];
        }
        public override List<object> Valeurs(string chemin)
        {
            Dictionary<string, Valeur> d;
            return cles.TryGetValue(Normaliser(chemin), out d) ? d.Values.Where(v => v.Donnee != null).Select(v => v.Donnee).ToList() : new List<object>();
        }
    }

    public static class Detection
    {
        // Ce qu'un calcul des états partage : lectures faites une fois (hosts, pare-feu, tâches…) et erreurs.
        public class Contexte
        {
            public LecteurRegistre Registre = LecteurRegistre.Reel;
            public HashSet<string> Appx;                     // applis installées (null = pas encore lues)
            public long RamKo = -1;                          // mémoire du PC en Ko (-1 = lue au besoin)
            public readonly List<string> Erreurs = new List<string>();
            public readonly Dictionary<string, int> Comptes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            public string Id;                                // réglage en cours (pour les erreurs)
            public bool Attendre;                            // lectures lentes faites tout de suite (autotest, surveillance)
            public readonly HashSet<string> Perimes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);   // réglages lus avec une lecture lente ancienne, refaite à côté
            internal readonly Dictionary<string, object> Cache = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            public RegistreSimule Simule { get { return Registre as RegistreSimule; } }
        }

        public const string CleServices = @"HKLM:\SYSTEM\CurrentControlSet\Services\";

        // Le réglage est-il déjà en place sur ce PC ? null = rien à lire, ou lecture impossible.
        public static bool? Evaluer(Reglage t, Contexte c)
        {
            if (t.Verifier == null || t.Verifier.Count == 0) return null;
            c.Id = t.Id;
            return Tous(t.Verifier, c);
        }

        static bool? Tous(IList liste, Contexte c)
        {
            bool inconnu = false;
            foreach (object v in liste)
            {
                bool? r = Un(v, c);
                if (r == false) return false;
                if (r == null) inconnu = true;
            }
            return inconnu ? (bool?)null : true;
        }
        static bool? Une(IList liste, Contexte c)
        {
            bool inconnu = false;
            foreach (object v in liste)
            {
                bool? r = Un(v, c);
                if (r == true) return true;
                if (r == null) inconnu = true;
            }
            return inconnu ? (bool?)null : false;
        }

        public static string Sorte(object v) { string s = J.S(v, "Sorte"); return s.Length == 0 ? "Registre" : s; }

        static bool? Un(object v, Contexte c)
        {
            string sorte = Sorte(v);
            // Réglage de Microsoft Defender : pas lu (voir LecteurRegistre.Ouvrir), « je ne sais pas » sans erreur.
            if (c.Simule == null && LecteurRegistre.CleDefender(J.S(v, "Chemin"))) return null;
            int n; c.Comptes.TryGetValue(sorte, out n); c.Comptes[sorte] = n + 1;
            try
            {
                switch (sorte)
                {
                    case "Registre": return Registre(v, c);
                    case "Valeur": { object x; RegistryValueKind k; return c.Registre.Lire(J.S(v, "Chemin"), J.S(v, "Nom"), out x, out k); }
                    case "Cle": return c.Registre.CleExiste(J.S(v, "Chemin")) == J.B(v, "Existe");
                    case "Bits": return Bits(v, c);
                    case "Octet": return Octet(v, c);
                    case "Service": return Service(J.S(v, "Nom"), (int)J.N(v, "Start"), J.B(v, "SiAbsente"), c);
                    case "Liste": return Liste(v, c);
                    case "PareFeu": return PareFeu(J.S(v, "Texte"), c);
                    case "Bcd": return Bcd(v, c);
                    case "Plan": return Plan(J.S(v, "Base"), c);
                    case "Ou": return Une(J.A(v, "Liste"), c);
                    case "Tous": return Tous(J.A(v, "Liste"), c);
                    case "Appx":
                        if (c.Simule != null) { bool r; return c.Simule.Sortes.TryGetValue("Appx", out r) ? r : (bool?)null; }
                        if (c.Appx == null) return null;
                        { string motif = J.S(v, "Motif"); return c.Appx.Any(a => Comme(a, motif)) == J.B(v, "Presente"); }
                }
                // Lectures hors registre : en simulation, la réponse vient de l'autotest.
                var sim = c.Simule;
                if (sim != null)
                {
                    if (sorte == "Souris" && sim.Souris >= 0) return sim.Souris == 0;
                    bool r;
                    return sim.Sortes.TryGetValue(sorte, out r) ? r : (bool?)null;
                }
                switch (sorte)
                {
                    case "Alim": return Alim(J.S(v, "SousGroupe"), J.S(v, "Reglage"), (int)J.N(v, "Valeur"));
                    case "Fonction": return Fonction(J.S(v, "Nom"), J.B(v, "Active"), c);
                    case "Tache": return Tache(J.S(v, "Chemin"), J.B(v, "Active"), c);
                    case "Fichier": { string f = Environment.ExpandEnvironmentVariables(J.S(v, "Chemin")); return (File.Exists(f) || Directory.Exists(f)) == J.B(v, "Existe"); }
                    case "Hosts": return Hosts(v, c);
                    case "Wmi": return Wmi(v, c);
                    case "Acl": return Acl(Environment.ExpandEnvironmentVariables(J.S(v, "Chemin")));
                    case "Processus":
                        {
                            var l = System.Diagnostics.Process.GetProcessesByName(J.S(v, "Nom"));
                            foreach (var p in l) p.Dispose();
                            return (l.Length > 0) == J.B(v, "Existe");
                        }
                    case "Dns": return Dns(J.S(v, "Primaire"), c);
                    case "Flags": return Flags(v, c);
                    case "Souris": { var p = new int[3]; if (!Natif.SystemParametersInfo(0x0003, 0, p, 0)) return null; return p[2] == 0; }   // SPI_GETMOUSE : [2] = accélération
                }
                Erreur(c, "sorte de vérification inconnue : " + sorte);
                return null;
            }
            catch (Exception e)
            {
                Erreur(c, sorte + " : " + e.GetType().Name + " : " + e.Message);
                return null;
            }
        }

        static void Erreur(Contexte c, string texte)
        {
            if (c.Erreurs.Count < 200) c.Erreurs.Add(c.Id + " — " + texte);
        }

        // ----- Registre -----
        // Une valeur : égale à celle de l'outil (DWORD ou texte, peu importe le type écrit), parmi plusieurs, entre
        // un minimum et un maximum, ou contenant un texte. « Supprimer » : déjà fait si elle n'existe pas.
        static bool? Registre(object v, Contexte c)
        {
            string chemin = J.S(v, "Chemin"), nom = J.S(v, "Nom");
            object x; RegistryValueKind type;
            bool existe = c.Registre.Lire(chemin, nom, out x, out type);
            if (string.Equals(J.S(v, "Type"), "Supprimer", StringComparison.OrdinalIgnoreCase)) return !existe;
            if (!existe) return J.B(v, "SiAbsente");
            string contient = J.S(v, "Contient");
            if (contient.Length > 0) return Reg.EnTexte(x).IndexOf(contient, StringComparison.OrdinalIgnoreCase) >= 0;
            string min = J.S(v, "Min"), max = J.S(v, "Max");
            if (min.Length > 0 || max.Length > 0)
            {
                long? n = Nombre(x, type);
                if (n == null) return false;
                if (min.Length > 0)
                {
                    long? m = min == "RAMKO" ? RamKo(c) : Reg.Nombre(min);
                    if (m == null) return null;
                    if (n.Value < m.Value) return false;
                }
                if (max.Length > 0)
                {
                    long? m = Reg.Nombre(max);
                    if (m == null) return null;
                    if (n.Value > m.Value) return false;
                }
                return true;
            }
            IList parmi = J.V(v, "Parmi") as IList;
            if (parmi != null && !(J.V(v, "Parmi") is string))
            {
                foreach (object p in parmi) if (Egale(x, type, p)) return true;
                return false;
            }
            return Egale(x, type, J.V(v, "Valeur"));
        }

        // Valeur lue = valeur voulue, convertie dans le type trouvé (« 0 » en texte = 0 en DWORD).
        public static bool Egale(object lue, RegistryValueKind type, object voulue)
        {
            string attendu = Reg.Attendu(voulue, type);
            if (attendu == null) return false;
            if (type == RegistryValueKind.DWord || type == RegistryValueKind.QWord)
            {
                long? a = Reg.Nombre(attendu), b = Nombre(lue, type);
                if (a != null && b != null) return Sans(a.Value, type) == Sans(b.Value, type);
            }
            return string.Equals(Reg.EnTexte(lue), attendu, StringComparison.OrdinalIgnoreCase);
        }
        // DWORD lu comme un nombre sans signe (0xFFFFFFFF = 4294967295, pas -1).
        static long Sans(long n, RegistryValueKind type) { return type == RegistryValueKind.DWord ? (long)unchecked((uint)n) : n; }

        static long? Nombre(object x, RegistryValueKind type)
        {
            if (x is int) return type == RegistryValueKind.DWord ? (long)unchecked((uint)(int)x) : (int)x;
            if (x is long) return (long)x;
            if (x is uint) return (uint)x;
            if (x is ulong) return unchecked((long)(ulong)x);
            var s = x as string;
            if (s != null) return Reg.Nombre(s);
            return null;
        }

        static bool? Bits(object v, Contexte c)
        {
            object x; RegistryValueKind type;
            if (!c.Registre.Lire(J.S(v, "Chemin"), J.S(v, "Nom"), out x, out type)) return false;
            long? n = Nombre(x, type);
            if (n == null) return false;
            long? m = Reg.Nombre(J.S(v, "Masque")), val = Reg.Nombre(J.S(v, "Valeur"));
            if (m == null || val == null) return null;
            return (n.Value & m.Value) == (val.Value & m.Value);
        }

        static bool? Octet(object v, Contexte c)
        {
            object x; RegistryValueKind type;
            if (!c.Registre.Lire(J.S(v, "Chemin"), J.S(v, "Nom"), out x, out type)) return false;
            var b = x as byte[];
            int i = (int)J.N(v, "Octet"), m = (int)J.N(v, "Masque"), val = (int)J.N(v, "Valeur");
            if (b == null || i < 0 || i >= b.Length) return false;
            return (b[i] & m) == (val & m);
        }

        // Service : couper (4) = désactivé ; « Manuel » (3) est aussi fait s'il est désactivé ; sinon la valeur exacte.
        // Absent de ce Windows : compte comme fait (sauf SiAbsente = $false, ex. un service à installer).
        public static bool? Service(string nom, int start, bool siAbsent, Contexte c)
        {
            string cle = CleServices + nom;
            if (!c.Registre.CleExiste(cle)) return siAbsent;
            object x; RegistryValueKind type;
            if (!c.Registre.Lire(cle, "Start", out x, out type)) return false;
            long? n = Nombre(x, type);
            if (n == null) return false;
            if (start == 3) return n.Value == 3 || n.Value == 4;
            return n.Value == start;
        }

        // Une valeur de la clé ressemble au motif (* accepté) : liste d'extensions forcées, par exemple.
        static bool? Liste(object v, Contexte c)
        {
            string chemin = J.S(v, "Chemin"), motif = J.S(v, "Motif");
            foreach (string nom in c.Registre.NomsValeurs(chemin))
            {
                object x; RegistryValueKind type;
                if (c.Registre.Lire(chemin, nom, out x, out type) && Comme(Reg.EnTexte(x), motif)) return true;
            }
            return false;
        }

        // Règles du pare-feu de Windows (lues une fois par calcul) : une règle contient ce texte (son nom, en général).
        static bool? PareFeu(string texte, Contexte c)
        {
            object o;
            if (!c.Cache.TryGetValue("PareFeu", out o))
            {
                const string cle = @"HKLM:\SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallPolicy\FirewallRules";
                var l = new List<string>();
                foreach (object x in c.Registre.Valeurs(cle)) l.Add(Reg.EnTexte(x));
                o = l; c.Cache["PareFeu"] = o;
            }
            return ((List<string>)o).Any(r => r.IndexOf(texte, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        // Démarrage (ce que bcdedit écrit) : lu dans le magasin BCD, chargé par Windows dans HKLM\BCD00000000.
        // « current » = l'entrée démarrée par défaut, « globalsettings » = les réglages communs.
        const string Bcdmgr = "{9dea862c-5cdd-4e70-acc1-f32b344d4795}", BcdGlobal = "{7ea2e1ac-2e61-4728-aaa3-896d9d0a9f0e}";
        static bool? Bcd(object v, Contexte c)
        {
            const string racine = @"HKLM:\BCD00000000\Objects\";
            if (!c.Registre.CleExiste(@"HKLM:\BCD00000000")) return null;
            string objet = J.S(v, "Objet");
            if (string.Equals(objet, "current", StringComparison.OrdinalIgnoreCase) || string.Equals(objet, "default", StringComparison.OrdinalIgnoreCase))
            {
                object x; RegistryValueKind type;
                if (!c.Registre.Lire(racine + Bcdmgr + @"\Elements\23000003", "Element", out x, out type)) return null;
                objet = Reg.EnTexte(x).Trim();
            }
            else if (string.Equals(objet, "globalsettings", StringComparison.OrdinalIgnoreCase)) objet = BcdGlobal;
            else if (string.Equals(objet, "bootmgr", StringComparison.OrdinalIgnoreCase)) objet = Bcdmgr;
            if (!objet.StartsWith("{")) objet = "{" + objet + "}";
            object e; RegistryValueKind te;
            long? voulu = Reg.Nombre(J.S(v, "Valeur"));
            if (voulu == null) return null;
            if (!c.Registre.Lire(racine + objet + @"\Elements\" + J.S(v, "Element"), "Element", out e, out te)) return false;   // jamais réglé : valeur de Windows
            long lu = 0;
            var b = e as byte[];
            if (b != null) { for (int i = Math.Min(b.Length, 8) - 1; i >= 0; i--) lu = (lu << 8) | b[i]; }
            else { long? n = Nombre(e, te); if (n == null) return null; lu = n.Value; }
            return lu == voulu.Value;
        }

        // Plan d'alimentation actif : celui-là, ou une copie (même description ou même nom d'origine que lui).
        static bool? Plan(string base_, Contexte c)
        {
            const string schemas = @"HKLM:\SYSTEM\CurrentControlSet\Control\Power\User\PowerSchemes";
            string actif = null;
            object x; RegistryValueKind type;
            if (c.Registre.Lire(@"HKLM:\SOFTWARE\Policies\Microsoft\Power\PowerSettings", "ActivePowerScheme", out x, out type)) actif = Reg.EnTexte(x);
            if (string.IsNullOrEmpty(actif) && c.Registre.Lire(schemas, "ActivePowerScheme", out x, out type)) actif = Reg.EnTexte(x);
            if (string.IsNullOrEmpty(actif)) return null;
            actif = actif.Trim().Trim('{', '}');
            string b = base_.Trim().Trim('{', '}');
            if (string.Equals(actif, b, StringComparison.OrdinalIgnoreCase)) return true;
            foreach (string champ in new[] { "Description", "FriendlyName" })
            {
                string mien = null, origine = null;
                if (c.Registre.Lire(schemas + "\\" + actif, champ, out x, out type)) mien = Reg.EnTexte(x);
                if (c.Registre.Lire(@"HKLM:\SYSTEM\CurrentControlSet\Control\Power\User\Default\PowerSchemes\" + b, champ, out x, out type)) origine = Reg.EnTexte(x);
                else if (c.Registre.Lire(schemas + "\\" + b, champ, out x, out type)) origine = Reg.EnTexte(x);
                if (!string.IsNullOrEmpty(mien) && string.Equals(mien, origine, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        // ----- Hors registre -----
        [DllImport("powrprof.dll")] static extern uint PowerGetActiveScheme(IntPtr racine, out IntPtr plan);
        [DllImport("powrprof.dll")] static extern uint PowerReadACValueIndex(IntPtr racine, ref Guid plan, ref Guid sousGroupe, ref Guid reglage, out uint valeur);
        [DllImport("kernel32.dll")] static extern IntPtr LocalFree(IntPtr p);

        // Réglage d'alimentation du plan actif, sur secteur. Une stratégie de groupe passe avant le plan.
        static bool? Alim(string sousGroupe, string reglage, int voulu)
        {
            object x; RegistryValueKind type;
            if (LecteurRegistre.Reel.Lire(@"HKLM:\SOFTWARE\Policies\Microsoft\Power\PowerSettings\" + reglage, "ACSettingIndex", out x, out type))
            {
                long? n = Nombre(x, type);
                if (n != null) return n.Value == voulu;
            }
            IntPtr p;
            if (PowerGetActiveScheme(IntPtr.Zero, out p) != 0 || p == IntPtr.Zero) return null;
            Guid plan;
            try { plan = (Guid)Marshal.PtrToStructure(p, typeof(Guid)); }
            finally { LocalFree(p); }
            Guid sg = new Guid(sousGroupe), r = new Guid(reglage);
            uint val;
            uint err = PowerReadACValueIndex(IntPtr.Zero, ref plan, ref sg, ref r, out val);
            if (err == 2) return false;   // réglage absent de ce plan : valeur de Windows
            if (err != 0) return null;
            return val == voulu;
        }

        // Lectures lentes (WMI, une à trois secondes) : faites à côté, pour ne pas retarder l'affichage des autres états.
        // En attendant la première, la ligne n'affiche rien ; une fois lue, les états sont recalculés. Gardées une minute,
        // pour qu'un retour au premier plan reste instantané (l'ancienne lecture sert pendant qu'on la refait).
        class Lecture { public DateTime Quand = DateTime.MinValue; public object Valeur; public bool EnCours; }
        static readonly Dictionary<string, Lecture> lents = new Dictionary<string, Lecture>(StringComparer.OrdinalIgnoreCase);
        static object Lent(string cle, Func<object> lire, Contexte c)
        {
            Lecture l;
            lock (lents)
            {
                if (!lents.TryGetValue(cle, out l)) { l = new Lecture(); lents[cle] = l; }
                if ((DateTime.Now - l.Quand).TotalSeconds < 60) return l.Valeur;
                if (!c.Attendre)
                {
                    if (!l.EnCours)
                    {
                        l.EnCours = true;
                        System.Threading.ThreadPool.QueueUserWorkItem(delegate
                        {
                            object o = null;
                            try { o = lire(); } catch (Exception e) { Programme.Trace("Détection, lecture lente " + cle + " : " + e.Message); }
                            lock (lents) { if (o != null) l.Valeur = o; l.Quand = DateTime.Now; l.EnCours = false; }
                            if (o != null) U.Plus_tard(delegate { Statuts.Rafraichir(true); });
                        });
                    }
                    if (c.Id != null) c.Perimes.Add(c.Id);
                    return l.Valeur;
                }
            }
            object v = lire();
            lock (lents) { l.Valeur = v; l.Quand = DateTime.Now; }
            return v;
        }
        // Après un réglage fait par Tweakium : les lectures lentes sont refaites au prochain calcul.
        public static void Oublier() { lock (lents) foreach (var l in lents.Values) l.Quand = DateTime.MinValue; }

        // Fonctions facultatives de Windows (InstallState 1 = activée).
        static bool? Fonction(string nom, bool active, Contexte c)
        {
            var d = (Dictionary<string, int>)Lent("Fonctions", delegate
            {
                var r = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                using (var s = new ManagementObjectSearcher("root\\cimv2", "SELECT Name, InstallState FROM Win32_OptionalFeature"))
                    foreach (ManagementObject o in s.Get())
                        using (o) { try { r[Convert.ToString(o["Name"])] = Convert.ToInt32(o["InstallState"]); } catch { } }
                return r;
            }, c);
            if (d == null) return null;   // pas encore lues
            int etat;
            if (!d.TryGetValue(nom, out etat)) return active ? false : true;   // absente de ce Windows : ni activée, ni à couper
            return (etat == 1) == active;
        }

        // Tâche planifiée (absente = ne tourne pas).
        static bool? Tache(string chemin, bool active, Contexte c)
        {
            object o;
            if (!c.Cache.TryGetValue("Planificateur", out o))
            {
                Type t = Type.GetTypeFromProgID("Schedule.Service");
                o = t == null ? null : Activator.CreateInstance(t);
                if (o != null) ((dynamic)o).Connect();
                c.Cache["Planificateur"] = o;
            }
            if (o == null) return null;
            int i = chemin.LastIndexOf('\\');
            string dossier = i <= 0 ? "\\" : chemin.Substring(0, i), nom = chemin.Substring(i + 1);
            bool enMarche;
            try
            {
                dynamic tache = ((dynamic)o).GetFolder(dossier).GetTask(nom);
                enMarche = (bool)tache.Enabled;
            }
            catch (Exception e)
            {
                Exception x = e is System.Reflection.TargetInvocationException && e.InnerException != null ? e.InnerException : e;
                uint h = unchecked((uint)Marshal.GetHRForException(x));
                if (x is FileNotFoundException || x is DirectoryNotFoundException || h == 0x80070002 || h == 0x80070003) enMarche = false;   // tâche ou dossier introuvable
                else throw;
            }
            return enMarche == active;
        }

        // Fichier hosts (lu une fois par calcul) : part des domaines envoyés nulle part (0.0.0.0, 127.0.0.1…).
        static bool? Hosts(object v, Contexte c)
        {
            object o;
            if (!c.Cache.TryGetValue("Hosts", out o))
            {
                var bloques = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                string f = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"drivers\etc\hosts");
                if (File.Exists(f))
                    foreach (string brute in File.ReadAllLines(f))
                    {
                        string l = brute; int d = l.IndexOf('#'); if (d >= 0) l = l.Substring(0, d);
                        string[] m = l.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                        if (m.Length < 2) continue;
                        if (m[0] != "0.0.0.0" && m[0] != "127.0.0.1" && m[0] != "::1" && m[0] != "::" && m[0] != "0") continue;
                        for (int k = 1; k < m.Length; k++) bloques.Add(m[k].TrimEnd('.'));
                    }
                o = bloques; c.Cache["Hosts"] = o;
            }
            var b = (HashSet<string>)o;
            var domaines = J.L(v, "Domaines");
            if (domaines.Count == 0) return null;
            double part;
            if (!double.TryParse(J.S(v, "Part"), NumberStyles.Float, CultureInfo.InvariantCulture, out part) || part <= 0) part = 0.8;
            int faits = domaines.Count(x => b.Contains(x));
            return faits > 0 && faits >= Math.Ceiling(part * domaines.Count - 1e-9);
        }

        // Requête WMI : toutes les réponses ont cette valeur (aucune réponse : SiAucun).
        static bool? Wmi(object v, Contexte c)
        {
            string espace = J.S(v, "Espace"), requete = J.S(v, "Requete"), prop = J.S(v, "Propriete"), voulu = J.S(v, "Valeur");
            string lecteur = Environment.GetEnvironmentVariable("SystemDrive") ?? "C:";
            requete = Regex.Replace(requete, "%SystemDrive%", lecteur, RegexOptions.IgnoreCase);
            var valeurs = (List<string>)Lent("Wmi|" + espace + "|" + requete + "|" + prop, delegate
            {
                var l = new List<string>();
                using (var s = new ManagementObjectSearcher(espace, requete))
                    foreach (ManagementObject o in s.Get())
                        using (o) l.Add(Convert.ToString(o[prop], CultureInfo.InvariantCulture));
                return l;
            }, c);
            if (valeurs == null) return null;   // pas encore lue
            if (valeurs.Count == 0) return J.B(v, "SiAucun");
            return valeurs.All(x => string.Equals(x, voulu, StringComparison.OrdinalIgnoreCase));
        }

        // Accès refusé à « Tout le monde » sur ce fichier ou ce dossier (icacls /deny Everyone).
        static bool? Acl(string chemin)
        {
            FileSystemSecurity sec;
            try
            {
                if (File.Exists(chemin)) sec = File.GetAccessControl(chemin, AccessControlSections.Access);
                else if (Directory.Exists(chemin)) sec = Directory.GetAccessControl(chemin, AccessControlSections.Access);
                else return false;
            }
            catch (UnauthorizedAccessException) { return true; }   // même l'administrateur ne peut pas lire ses droits : verrouillé
            var tous = new SecurityIdentifier(WellKnownSidType.WorldSid, null);
            foreach (FileSystemAccessRule r in sec.GetAccessRules(true, true, typeof(SecurityIdentifier)))
                if (r.AccessControlType == AccessControlType.Deny && tous.Equals(r.IdentityReference)) return true;
            return false;
        }

        // Premier DNS de la carte réseau qui mène à Internet (celle qui a une passerelle).
        // DNS de la carte qui sort sur Internet, lu une fois par calcul (une dizaine de réglages DNS : relire toutes les cartes
        // réseau pour chacun prenait ~20 ms à chaque fois). "" = pas de DNS IPv4 ; null = aucune carte reliée.
        static bool? Dns(string primaire, Contexte c)
        {
            object o;
            if (!c.Cache.TryGetValue("Dns", out o))
            {
                o = DnsActuel();
                c.Cache["Dns"] = o;
            }
            string actuel = o as string;
            if (actuel == null) return null;
            return actuel == primaire;
        }

        static string DnsActuel()
        {
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback || ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                var p = ni.GetIPProperties();
                if (p.GatewayAddresses.Count == 0 || !p.GatewayAddresses.Any(g => g.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && !g.Address.Equals(System.Net.IPAddress.Any))) continue;
                var dns = p.DnsAddresses.FirstOrDefault(a => a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork);
                return dns == null ? "" : dns.ToString();
            }
            return null;
        }

        // Flags d'un navigateur (Local State, liste browser.enabled_labs_experiments), lus une fois par calcul.
        static bool? Flags(object v, Contexte c)
        {
            string f = Environment.ExpandEnvironmentVariables(J.S(v, "Fichier"));
            object o;
            if (!c.Cache.TryGetValue("Flags|" + f, out o))
            {
                var l = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (File.Exists(f))
                {
                    string texte;
                    using (var fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    using (var sr = new StreamReader(fs, System.Text.Encoding.UTF8)) texte = sr.ReadToEnd();
                    foreach (object x in J.A(J.V(J.Lire(texte), "browser"), "enabled_labs_experiments")) if (x != null) l.Add(Convert.ToString(x, CultureInfo.InvariantCulture));
                }
                o = l; c.Cache["Flags|" + f] = o;
            }
            var actifs = (HashSet<string>)o;
            var voulus = J.L(v, "Flags");
            return voulus.Count > 0 && voulus.All(x => actifs.Contains(x));
        }

        [StructLayout(LayoutKind.Sequential)]
        class EtatMemoire { public uint dwLength = 64; public uint dwMemoryLoad; public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile, ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual; }
        [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In, Out] EtatMemoire m);
        static long? RamKo(Contexte c)
        {
            if (c.RamKo > 0) return c.RamKo;
            var m = new EtatMemoire();
            if (!GlobalMemoryStatusEx(m)) return null;
            c.RamKo = (long)(m.ullTotalPhys / 1024);
            return c.RamKo;
        }

        // -like de PowerShell : * et ? jokers, sans tenir compte de la casse ; plusieurs motifs séparés par des virgules.
        static readonly Dictionary<string, Regex> motifs = new Dictionary<string, Regex>();
        public static bool Comme(string texte, string motif)
        {
            Regex rx;
            lock (motifs)
            {
                if (!motifs.TryGetValue(motif ?? "", out rx))
                {
                    var parties = (motif ?? "").Split(',').Select(m => m.Trim()).Where(m => m.Length > 0)
                                       .Select(m => Regex.Escape(m).Replace("\\*", ".*").Replace("\\?", "."));
                    rx = new Regex("^(?:" + string.Join("|", parties.ToArray()) + ")$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Singleline);
                    motifs[motif ?? ""] = rx;
                }
            }
            return rx.IsMatch(texte ?? "");
        }

        // ----- Pour l'autotest : écrire dans un registre simulé l'état voulu (fait) ou son contraire -----
        // Ou : « branche » = celle à écrire (-1 = toutes). Les lectures hors registre répondent selon « Sortes ».
        public static void Ecrire(IList liste, RegistreSimule r, bool fait, int branche)
        {
            foreach (object v in liste) EcrireUn(v, r, fait, branche);
        }
        static void EcrireUn(object v, RegistreSimule r, bool fait, int branche)
        {
            string sorte = Sorte(v), chemin = J.S(v, "Chemin"), nom = J.S(v, "Nom");
            switch (sorte)
            {
                case "Registre":
                    {
                        if (string.Equals(J.S(v, "Type"), "Supprimer", StringComparison.OrdinalIgnoreCase))
                        {
                            if (fait) r.Supprimer(chemin, nom); else r.Ecrire(chemin, nom, "1", RegistryValueKind.String);
                            return;
                        }
                        string contient = J.S(v, "Contient"), min = J.S(v, "Min"), max = J.S(v, "Max");
                        IList parmi = J.V(v, "Parmi") as IList;
                        if (contient.Length > 0) { r.Ecrire(chemin, nom, fait ? "x;" + contient + ";y" : "rien", RegistryValueKind.String); return; }
                        if (min.Length > 0 || max.Length > 0)
                        {
                            long ram = 32L * 1024 * 1024;
                            long? lo = min.Length == 0 ? (long?)null : (min == "RAMKO" ? ram : Reg.Nombre(min));
                            long? hi = max.Length == 0 ? (long?)null : Reg.Nombre(max);
                            long val = fait ? (lo ?? hi ?? 0) : (lo != null ? lo.Value - 1 : hi.Value + 1);
                            r.Ecrire(chemin, nom, unchecked((int)val), RegistryValueKind.DWord);
                            return;
                        }
                        if (parmi != null && !(J.V(v, "Parmi") is string))
                        {
                            object p = parmi.Count > 0 ? parmi[0] : null;
                            if (fait) EcrireValeur(r, chemin, nom, p, J.S(v, "Type"));
                            else r.Ecrire(chemin, nom, 987654, RegistryValueKind.DWord);
                            return;
                        }
                        if (fait) EcrireValeur(r, chemin, nom, J.V(v, "Valeur"), J.S(v, "Type"));
                        else if (J.B(v, "SiAbsente")) r.Ecrire(chemin, nom, 987654, RegistryValueKind.DWord);
                        else EcrireAutre(r, chemin, nom, J.V(v, "Valeur"), J.S(v, "Type"));
                        return;
                    }
                case "Valeur": if (fait) r.Ecrire(chemin, nom, "1", RegistryValueKind.String); else r.Supprimer(chemin, nom); return;
                case "Cle": if (fait == J.B(v, "Existe")) r.CreerCle(chemin); else r.SupprimerCle(chemin); return;
                case "Bits":
                    {
                        long m = Reg.Nombre(J.S(v, "Masque")) ?? 0, val = Reg.Nombre(J.S(v, "Valeur")) ?? 0;
                        long x = fait ? (val & m) : ((~val) & m);
                        r.Ecrire(chemin, nom, unchecked((int)x), RegistryValueKind.DWord);
                        return;
                    }
                case "Octet":
                    {
                        int i = (int)J.N(v, "Octet"), m = (int)J.N(v, "Masque"), val = (int)J.N(v, "Valeur");
                        var b = new byte[Math.Max(8, i + 1)];
                        b[i] = (byte)(fait ? (val & m) : ((~val) & m));
                        r.Ecrire(chemin, nom, b, RegistryValueKind.Binary);
                        return;
                    }
                case "Service":
                    {
                        int start = (int)J.N(v, "Start");
                        int x = fait ? start : (start == 4 || start == 3 ? 2 : (start == 2 ? 3 : 2));
                        r.Ecrire(CleServices + J.S(v, "Nom"), "Start", x, RegistryValueKind.DWord);
                        return;
                    }
                case "Liste":
                    {
                        if (fait) r.Ecrire(chemin, "1", J.S(v, "Motif").Replace("*", "x").Replace("?", "x"), RegistryValueKind.String);
                        else foreach (string n in r.NomsValeurs(chemin)) r.Supprimer(chemin, n);
                        return;
                    }
                case "PareFeu":
                    {
                        const string cle = @"HKLM:\SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallPolicy\FirewallRules";
                        if (fait) r.Ecrire(cle, "Test-" + J.S(v, "Texte"), "v2.30|Action=Block|Active=TRUE|Dir=Out|Name=" + J.S(v, "Texte") + "|", RegistryValueKind.String);
                        else r.SupprimerCle(cle);
                        return;
                    }
                case "Bcd":
                    {
                        string objet = J.S(v, "Objet");
                        const string racine = @"HKLM:\BCD00000000\Objects\";
                        string guid = "{11111111-2222-3333-4444-555555555555}";
                        if (string.Equals(objet, "globalsettings", StringComparison.OrdinalIgnoreCase)) guid = BcdGlobal;
                        else r.Ecrire(racine + Bcdmgr + @"\Elements\23000003", "Element", guid, RegistryValueKind.String);
                        long val = Reg.Nombre(J.S(v, "Valeur")) ?? 0;
                        if (!fait) val = val == 0 ? 1 : 0;
                        r.Ecrire(racine + guid + @"\Elements\" + J.S(v, "Element"), "Element", BitConverter.GetBytes(val), RegistryValueKind.Binary);
                        return;
                    }
                case "Plan":
                    {
                        const string schemas = @"HKLM:\SYSTEM\CurrentControlSet\Control\Power\User\PowerSchemes";
                        r.Ecrire(schemas, "ActivePowerScheme", fait ? J.S(v, "Base") : "381b4222-f694-41f0-9685-ff5bb260df2e", RegistryValueKind.String);
                        return;
                    }
                case "Ou":
                    {
                        IList l = J.A(v, "Liste");
                        if (!fait || branche < 0) { Ecrire(l, r, fait, branche); return; }
                        if (l.Count > 0) EcrireUn(l[Math.Min(branche, l.Count - 1)], r, true, -1);
                        return;
                    }
                case "Tous": Ecrire(J.A(v, "Liste"), r, fait, branche); return;
            }
            r.Sortes[sorte] = fait;
        }

        static void EcrireValeur(RegistreSimule r, string chemin, string nom, object valeur, string type)
        {
            switch ((type ?? "").ToLowerInvariant())
            {
                case "string": case "expandstring": r.Ecrire(chemin, nom, Convert.ToString(valeur, CultureInfo.InvariantCulture), RegistryValueKind.String); return;
                case "qword": r.Ecrire(chemin, nom, Reg.Nombre(Convert.ToString(valeur, CultureInfo.InvariantCulture)) ?? 0, RegistryValueKind.QWord); return;
                case "binary":
                    {
                        var l = new List<byte>();
                        var tab = valeur as IList;
                        if (tab != null && !(valeur is string)) foreach (object x in tab) l.Add((byte)(Reg.Nombre(Convert.ToString(x, CultureInfo.InvariantCulture)) ?? 0));
                        else l.Add((byte)(Reg.Nombre(Convert.ToString(valeur, CultureInfo.InvariantCulture)) ?? 0));
                        r.Ecrire(chemin, nom, l.ToArray(), RegistryValueKind.Binary);
                        return;
                    }
                case "multistring":
                    {
                        var tab = valeur as IList;
                        var l = new List<string>();
                        if (tab != null && !(valeur is string)) foreach (object x in tab) l.Add(Convert.ToString(x, CultureInfo.InvariantCulture));
                        else l.Add(Convert.ToString(valeur, CultureInfo.InvariantCulture));
                        r.Ecrire(chemin, nom, l.ToArray(), RegistryValueKind.MultiString);
                        return;
                    }
                default:
                    {
                        long? n = Reg.Nombre(Convert.ToString(valeur, CultureInfo.InvariantCulture));
                        if (n == null) r.Ecrire(chemin, nom, Convert.ToString(valeur, CultureInfo.InvariantCulture), RegistryValueKind.String);
                        else r.Ecrire(chemin, nom, unchecked((int)n.Value), RegistryValueKind.DWord);
                        return;
                    }
            }
        }
        // Une autre valeur que celle voulue, du même type.
        static void EcrireAutre(RegistreSimule r, string chemin, string nom, object valeur, string type)
        {
            switch ((type ?? "").ToLowerInvariant())
            {
                case "string": case "expandstring": case "multistring": r.Ecrire(chemin, nom, "zz-autre-" + Reg.EnTexte(valeur), RegistryValueKind.String); return;
                case "binary": r.Ecrire(chemin, nom, new byte[] { 0xAB, 0xCD, 0xEF, 0x12, 0x34 }, RegistryValueKind.Binary); return;
                default:
                    {
                        long n = Reg.Nombre(Convert.ToString(valeur, CultureInfo.InvariantCulture)) ?? 0;
                        r.Ecrire(chemin, nom, unchecked((int)(n == 987654 ? 987655 : 987654)), RegistryValueKind.DWord);
                        return;
                    }
            }
        }
    }
}
