// Tweakium : redémarrer une seule fois sur la clé USB (page Réinstallation, étape « Démarrer sur la clé »).
// PC en UEFI : Windows voit les entrées de démarrage du microprogramme (bcdedit /enum firmware). Tweakium cherche celle
// de la clé (même volume, sinon même nom de modèle, et une seule) et la met en « démarrage suivant » (bcdedit /set
// {fwbootmgr} bootsequence = la variable BootNext de l'UEFI) : le PC démarre une fois sur la clé, son ordre habituel ne
// change pas. Clé introuvable (souvent branchée après l'allumage : le microprogramme ne l'a pas encore listée) : Tweakium
// propose d'ouvrir le BIOS/UEFI (shutdown /r /fw). PC en mode BIOS ancien : la touche du menu de démarrage de sa marque.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;

namespace Tweakium
{
    public static class DemarrageCle
    {
        public class Entree { public string Id, Description, Peripherique; }

        const string GestionnaireFirmware = "{a5a30fa2-3d06-4e9f-b5f4-a01df9d1fcba}";   // {fwbootmgr}
        const string GestionnaireWindows = "{9dea862c-5cdd-4e70-acc1-f32b344d4795}";    // {bootmgr}

        [DllImport("kernel32.dll")] static extern bool GetFirmwareType(out int type);
        [DllImport("kernel32.dll")] static extern int GetOEMCP();
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern uint QueryDosDevice(string nom, StringBuilder cible, int taille);

        public static bool Uefi { get { try { int t; return GetFirmwareType(out t) && t == 2; } catch { return false; } } }

        internal static string Bcdedit(string arguments, out int code)
        {
            code = -1;
            var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "bcdedit.exe"), arguments);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            try { psi.StandardOutputEncoding = Encoding.GetEncoding(GetOEMCP()); } catch { }
            using (var p = Process.Start(psi))
            {
                string s = p.StandardOutput.ReadToEnd();
                if (!p.WaitForExit(20000)) { try { p.Kill(); } catch { } return s; }
                code = p.ExitCode;
                return s;
            }
        }

        // Entrées du microprogramme (hors du fil de la fenêtre). Vide si le PC n'est pas en UEFI ou si bcdedit refuse.
        public static List<Entree> Entrees()
        {
            if (!Uefi) return new List<Entree>();
            try
            {
                int code;
                string s = Bcdedit("/enum firmware /v", out code);
                if (code != 0) { Programme.Trace("bcdedit /enum firmware : code " + code + " " + s.Trim()); return new List<Entree>(); }
                return Lire(s);
            }
            catch (Exception e) { Programme.Trace("bcdedit /enum firmware : " + e.Message); return new List<Entree>(); }
        }

        // Blocs séparés par une ligne vide. Dans chaque bloc, la 1re ligne avec un {…} est l'identifiant (son mot,
        // « identifier », est traduit dans la langue de Windows ; « description » et « device » ne le sont pas).
        public static List<Entree> Lire(string sortie)
        {
            var liste = new List<Entree>();
            foreach (string bloc in Regex.Split((sortie ?? "").Replace("\r\n", "\n"), @"\n[ \t]*\n"))
            {
                Entree e = null;
                foreach (string brut in bloc.Split('\n'))
                {
                    string l = brut.Trim();
                    if (e == null)
                    {
                        var m = Regex.Match(l, @"^\S+\s+(\{[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\}|\{[a-z]+\})$");
                        if (m.Success) e = new Entree { Id = m.Groups[1].Value.ToLowerInvariant() };
                        continue;
                    }
                    var d = Regex.Match(l, @"^description\s+(.+)$", RegexOptions.IgnoreCase);
                    if (d.Success) { e.Description = d.Groups[1].Value.Trim(); continue; }
                    var p = Regex.Match(l, @"^device\s+(.+)$", RegexOptions.IgnoreCase);
                    if (p.Success) e.Peripherique = p.Groups[1].Value.Trim();
                }
                if (e != null && e.Id != GestionnaireFirmware && e.Id != "{fwbootmgr}") liste.Add(e);
            }
            return liste;
        }

        // Volumes de la clé tels que bcdedit les écrit : « F: » et « \Device\HarddiskVolume12 » (partitions sans lettre comprises).
        public static List<string> Volumes(int disque)
        {
            var v = new List<string>();
            try
            {
                var portee = new ManagementScope(@"\\.\root\Microsoft\Windows\Storage");
                using (var s = new ManagementObjectSearcher(portee, new ObjectQuery("SELECT DriveLetter, AccessPaths FROM MSFT_Partition WHERE DiskNumber = " + disque)))
                    foreach (ManagementObject p in s.Get())
                        using (p)
                        {
                            object l = p["DriveLetter"];
                            char c = l is char ? (char)l : l == null ? '\0' : (char)Convert.ToInt32(l);
                            if (char.IsLetter(c)) v.Add(char.ToUpperInvariant(c) + ":");
                            foreach (string chemin in (p["AccessPaths"] as string[]) ?? new string[0])
                            {
                                var m = Regex.Match(chemin ?? "", @"(Volume\{[0-9a-fA-F-]+\})");
                                if (!m.Success) continue;
                                var sb = new StringBuilder(512);
                                if (QueryDosDevice(m.Groups[1].Value, sb, sb.Capacity) > 0) v.Add(sb.ToString());
                            }
                        }
            }
            catch (Exception e) { Programme.Trace("Volumes de la clé : " + e.Message); }
            return v;
        }

        static readonly HashSet<string> MotsCommuns = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "uefi", "efi", "usb", "disk", "device", "partition", "boot", "drive", "flash", "storage", "mass", "generic", "windows", "manager",
            "hdd", "ssd", "nvme", "sata", "media", "removable", "external", "network", "ipv4", "ipv6", "pxe", "shell", "card", "reader",
            "port", "hard", "key", "pen", "stick", "lan", "the", "and", "for", "scsi", "ata", "ahci", "raid", "controller"
        };
        static HashSet<string> Mots(string s)
        {
            return new HashSet<string>(Regex.Split((s ?? "").ToLowerInvariant(), "[^a-z0-9]+").Where(w => w.Length >= 3 && !w.All(char.IsDigit) && !MotsCommuns.Contains(w)));
        }

        // L'entrée de la clé : d'abord celle qui pointe sur un de ses volumes ; sinon la seule dont la description partage
        // deux mots rares avec le nom du modèle (un seul si le nom n'en a qu'un) : « SanDisk Cruzer Blade » ↔ « UEFI: SanDisk
        // Cruzer Blade 1.00, Partition 1 ». La marque seule ne suffit pas (le SSD interne peut être de la même marque), et
        // celles qui pointent sur un autre disque sont écartées. Plusieurs ou aucune : null (le BIOS/UEFI est proposé).
        public static Entree Trouver(List<Entree> entrees, string nom, List<string> volumes)
        {
            var candidats = (entrees ?? new List<Entree>()).Where(e => e.Id != GestionnaireWindows && e.Id != "{bootmgr}").ToList();
            Func<Entree, string> volume = delegate (Entree e)
            {
                var m = Regex.Match(e.Peripherique ?? "", @"partition=(.+)$", RegexOptions.IgnoreCase);
                return m.Success ? m.Groups[1].Value.Trim().TrimEnd('\\') : null;
            };
            var vols = (volumes ?? new List<string>()).Select(x => x.TrimEnd('\\')).ToList();
            var parVolume = candidats.FirstOrDefault(e => volume(e) != null && vols.Any(x => string.Equals(x, volume(e), StringComparison.OrdinalIgnoreCase)));
            if (parVolume != null) return parVolume;
            var mots = Mots(nom);
            if (mots.Count == 0) return null;
            int requis = Math.Min(2, mots.Count);
            var memes = candidats.Where(e => volume(e) == null && Mots(e.Description).Count(w => mots.Contains(w)) >= requis).ToList();
            return memes.Count == 1 ? memes[0] : null;
        }

        // Démarrage suivant (une seule fois) sur cette entrée.
        public static bool DemarrerUneFois(string id, out string erreur)
        {
            erreur = null;
            try
            {
                int code;
                string s = Bcdedit("/set {fwbootmgr} bootsequence " + id, out code);
                if (code == 0) return true;
                erreur = s.Trim().Length > 0 ? s.Trim() : "code " + code;
            }
            catch (Exception e) { erreur = e.Message; }
            return false;
        }

        static void Redemarrer(bool microprogramme)
        {
            if (Programme.Simulation) { Journal.Ecrire("(simulation) Le PC n'est pas redémarré.", "Attention"); return; }
            U.Lancer(Path.Combine(Environment.SystemDirectory, "shutdown.exe"), microprogramme ? "/r /fw /t 0" : "/r /t 0");
        }

        // Touche du menu de démarrage selon la marque de la carte mère (ou du PC portable) ; null = marque inconnue.
        static readonly string[][] Touches =
        {
            new[] { "asus", "ASUS", "F8" }, new[] { "asustek", "ASUS", "F8" }, new[] { "micro-star", "MSI", "F11" }, new[] { "msi", "MSI", "F11" },
            new[] { "gigabyte", "Gigabyte", "F12" }, new[] { "asrock", "ASRock", "F11" }, new[] { "biostar", "Biostar", "F9" },
            new[] { "dell", "Dell", "F12" }, new[] { "hp", "HP", "F9" }, new[] { "hewlett", "HP", "F9" }, new[] { "lenovo", "Lenovo", "F12" },
            new[] { "acer", "Acer", "F12" }, new[] { "toshiba", "Toshiba", "F12" }, new[] { "dynabook", "Dynabook", "F12" }, new[] { "intel", "Intel", "F10" }
        };
        public static string[] MenuDemarrage()
        {
            foreach (string requete in new[] { "SELECT Manufacturer FROM Win32_BaseBoard", "SELECT Manufacturer FROM Win32_ComputerSystem" })
            {
                try
                {
                    using (var s = new ManagementObjectSearcher(requete))
                        foreach (ManagementObject o in s.Get())
                            using (o)
                            {
                                var mots = Regex.Split(Convert.ToString(o["Manufacturer"]).ToLowerInvariant(), "[^a-z0-9-]+");
                                var t = Touches.FirstOrDefault(x => mots.Contains(x[0]));
                                if (t != null) return new[] { t[1], t[2] };
                            }
                }
                catch { }
            }
            return null;
        }

        // En français : les fenêtres et le journal traduisent eux-mêmes (le motif « … ({*}) : touche {*} … » compris).
        static string MenuFr(string[] menu)
        {
            return menu != null ? string.Format("Menu de démarrage de ce PC ({0}) : touche {1} dès l'allumage.", menu[0], menu[1])
                                : "Menu de démarrage : souvent F8, F11, F12 ou Échap dès l'allumage, selon la marque du PC.";
        }
        public static string TexteMenu(string[] menu) { return L.T(MenuFr(menu)); }
        public const string Coupure = "Attention : une opération de Tweakium est encore en cours (voir le menu de gauche). Elle serait coupée.";

        // Après la recherche (fil de la fenêtre) : redémarrer sur la clé, ou proposer le BIOS/UEFI.
        public static void Proposer(string nomCle, bool uefi, Entree trouvee, string[] menu)
        {
            string coupe = Progression.Actives ? "\n\n" + Coupure : "";
            if (trouvee != null)
            {
                string msg = string.Format("Redémarrer maintenant sur la clé « {0} » ?", nomCle) + "\n\n" +
                             "Le PC démarre une seule fois sur la clé et l'installation de Windows commence. Au démarrage suivant, son ordre habituel revient tout seul.\n\n" +
                             "Enregistre ton travail et ferme tes programmes : le PC redémarre tout de suite." + coupe;
                if (!U.Oui(msg)) return;
                if (Programme.Simulation) { Journal.Ecrire(string.Format("(simulation) Le PC ne redémarre pas. Démarrage suivant prévu : {0}.", trouvee.Description ?? trouvee.Id), "Attention"); return; }
                string erreur;
                if (DemarrerUneFois(trouvee.Id, out erreur))
                {
                    Journal.Ecrire(string.Format("Démarrage suivant : {0}. Le PC redémarre.", trouvee.Description ?? trouvee.Id), "OK");
                    Redemarrer(false);
                    return;
                }
                Journal.Ecrire("bcdedit : " + erreur, "Erreur");
            }
            if (Boite.Montrer(uefi ? ContenuBios(menu, coupe) : ContenuAncienBios(menu, coupe)) != MessageBoxResult.Yes) return;
            Redemarrer(uefi);
        }

        // Clé pas encore vue par le microprogramme : ouvrir le BIOS/UEFI, ou le menu de démarrage avec sa touche.
        public static ContenuBoite ContenuBios(string[] menu, string coupe)
        {
            var c = new ContenuBoite();
            c.Barre = "Tweakium : réinstallation";
            c.Glyphe = "E7E8";
            c.Couleur = PageReinstallation.CouleurEtapes;
            c.CouleurPrincipal = PageReinstallation.CouleurEtapes;
            c.Largeur = 620;
            c.Titre = "Ton PC ne propose pas encore la clé à Windows";
            c.Intro = "Elle a sans doute été branchée après l'allumage du PC. Deux solutions :" + (coupe ?? "");
            c.Blocs.Add(new[] { "Ouvrir le BIOS/UEFI", "Le PC redémarre dans les réglages de sa carte mère : choisis la clé dans le menu de démarrage (« Boot Override », « Boot Menu »…). Enregistre ton travail avant." });
            c.Blocs.Add(new[] { "Menu de démarrage", "Redémarre normalement et appuie sur la touche du menu de démarrage dès l'allumage, puis choisis la clé.\n" + MenuFr(menu) });
            c.Choix.Add(new Choix("Annuler", MessageBoxResult.Cancel));
            c.Choix.Add(new Choix("Ouvrir le BIOS/UEFI", MessageBoxResult.Yes) { Principal = true });
            c.SiFerme = MessageBoxResult.Cancel;
            return c;
        }

        static ContenuBoite ContenuAncienBios(string[] menu, string coupe)
        {
            var c = new ContenuBoite();
            c.Barre = "Tweakium : réinstallation";
            c.Glyphe = "E7E8";
            c.Couleur = PageReinstallation.CouleurEtapes;
            c.CouleurPrincipal = PageReinstallation.CouleurEtapes;
            c.Largeur = 620;
            c.Titre = "Ton PC démarre en mode BIOS (ancien)";
            c.Intro = "Windows ne peut pas choisir la clé à sa place : redémarre et appuie sur la touche du menu de démarrage dès l'allumage, puis choisis la clé.\n\n" + MenuFr(menu) + (coupe ?? "");
            c.Choix.Add(new Choix("Annuler", MessageBoxResult.Cancel));
            c.Choix.Add(new Choix("Redémarrer", MessageBoxResult.Yes) { Principal = true });
            c.SiFerme = MessageBoxResult.Cancel;
            return c;
        }

        // Auto-test : lecture de bcdedit en anglais et en français, choix de l'entrée de la clé, puis ce PC (lecture seule).
        public static IEnumerable<KeyValuePair<bool, string>> Verifications()
        {
            const string anglais = "Firmware Boot Manager\r\n---------------------\r\nidentifier              {a5a30fa2-3d06-4e9f-b5f4-a01df9d1fcba}\r\ndisplayorder            {9dea862c-5cdd-4e70-acc1-f32b344d4795}\r\n                        {0c6ba8b5-1111-11ef-a3e1-806e6f6e6963}\r\ntimeout                 1\r\n\r\n" +
                                   "Windows Boot Manager\r\n--------------------\r\nidentifier              {9dea862c-5cdd-4e70-acc1-f32b344d4795}\r\ndevice                  partition=\\Device\\HarddiskVolume1\r\ndescription             Windows Boot Manager\r\n\r\n" +
                                   "Firmware Application (101fffff)\r\n-------------------------------\r\nidentifier              {0c6ba8b5-1111-11ef-a3e1-806e6f6e6963}\r\ndescription             UEFI: Samsung SSD 980 PRO 1TB\r\n\r\n" +
                                   "Firmware Application (101fffff)\r\n-------------------------------\r\nidentifier              {0c6ba8b6-2222-11ef-a3e1-806e6f6e6963}\r\ndevice                  partition=F:\r\npath                    \\EFI\\BOOT\\BOOTX64.EFI\r\ndescription             UEFI: SanDisk Cruzer Blade 1.00, Partition 1\r\n";
            const string francais = "Gestionnaire de démarrage du microprogramme\r\n--------------------------------\r\nidentificateur          {a5a30fa2-3d06-4e9f-b5f4-a01df9d1fcba}\r\ndisplayorder            {9dea862c-5cdd-4e70-acc1-f32b344d4795}\r\n\r\n" +
                                    "Application du microprogramme (101fffff)\r\n-------------------------------\r\nidentificateur          {0C6BA8B7-3333-11EF-A3E1-806E6F6E6963}\r\ndescription             UEFI: Samsung PSSD T9 0, Partition 2\r\n";
            var en = Lire(anglais);
            var fr = Lire(francais);
            yield return new KeyValuePair<bool, string>(en.Count == 3 && en[2].Description.StartsWith("UEFI: SanDisk") && en[2].Peripherique == "partition=F:" && fr.Count == 1 && fr[0].Id == "{0c6ba8b7-3333-11ef-a3e1-806e6f6e6963}",
                "Démarrer sur la clé : bcdedit lu en anglais (" + en.Count + " entrées) et en français (" + fr.Count + ")");
            var parVolume = Trouver(en, "Generic Flash Disk", new List<string> { "F:" });
            var parNom = Trouver(fr, "Samsung PSSD T9 SCSI Disk Device", new List<string>());
            var aucune = Trouver(en, "USB DISK 3.0", new List<string> { "G:" });
            yield return new KeyValuePair<bool, string>(parVolume != null && parVolume.Id == "{0c6ba8b6-2222-11ef-a3e1-806e6f6e6963}" && parNom != null && aucune == null,
                "Démarrer sur la clé : entrée trouvée par son volume, par le nom du modèle, et aucune quand rien ne correspond");
            yield return new KeyValuePair<bool, string>(Trouver(en, "Samsung Portable SSD T7", new List<string>()) == null && Trouver(en, "Samsung SSD 980 PRO", new List<string>()) != null,
                "Démarrer sur la clé : la marque seule ne suffit pas (SSD interne de la même marque)");
            int n = -1;
            string info = "";
            try { var e = Entrees(); n = e.Count; info = string.Join(" | ", e.Select(x => x.Description ?? x.Id).ToArray()); } catch (Exception x) { info = x.Message; }
            var menu = MenuDemarrage();
            yield return new KeyValuePair<bool, string>(true, "Démarrer sur la clé, sur ce PC : " + (Uefi ? "UEFI" : "BIOS") + ", " + n + " entrée(s) du microprogramme" + (info.Length > 0 ? " (" + info + ")" : "") +
                ", menu de démarrage : " + (menu != null ? menu[0] + " " + menu[1] : "marque inconnue"));
        }
    }
}
