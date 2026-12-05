// Tweakium : page Menu clic droit. Tout ce que les applis ajoutent au clic droit, un interrupteur à côté de
// chaque entrée, et un avant / après du menu tel que Windows l'affichera.
// Trois sortes d'entrées : les commandes simples (registre « shell », masquées avec LegacyDisable), les extensions
// COM (« shellex », masquées en les mettant dans la liste « Blocked » de Windows) et les entrées des applis du
// Store / MSIX de Windows 11 (masquées de la même façon, par leur CLSID). 7-Zip et WinRAR ont en plus leurs propres
// options, réglées une par une dans leurs réglages. Rien n'est supprimé : chaque interrupteur remet l'entrée.
// La lecture se fait en arrière-plan (registre lu directement), une fois, à l'avance : la page s'ouvre tout de suite.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml;
using Microsoft.Win32;

namespace Tweakium
{
    public class EntreeMenu
    {
        public string Type = "", Nom = "", NomTechnique = "", Clsid = "", Fichier = "", Appli = "", Editeur = "", IconeSrc = "", CleRegistre = "", Parent = "", Valeur = "", Rare;
        public int IconeIdx, Bit = -1;
        public bool Masque, ParAppli, Etendu, SousMenu, Moderne, Reglage, Windows, Essentiel;
        public List<string> Lieux = new List<string>(), Cles = new List<string>();
        public ImageSource Icone;
        public string NomJournal { get { return string.IsNullOrEmpty(NomTechnique) ? Nom : NomTechnique; } }
        public string CleJournal { get { return Type + "|" + NomJournal + "|" + (Clsid ?? ""); } }
    }

    public static class MenuCD
    {
        public static readonly string[][] Emplacements =
        {
            new[] { "*", "Fichiers" }, new[] { "AllFilesystemObjects", "Fichiers et dossiers" }, new[] { "Directory", "Dossiers" }, new[] { "Folder", "Dossiers" },
            new[] { "Directory\\Background", "Fond d'un dossier" }, new[] { "DesktopBackground", "Fond du Bureau" }, new[] { "Drive", "Lecteurs" },
            new[] { "LibraryFolder\\background", "Bibliothèques" }, new[] { "SystemFileAssociations\\image", "Images" },
            new[] { "SystemFileAssociations\\video", "Vidéos" }, new[] { "SystemFileAssociations\\audio", "Musique" }
        };
        const string CleBloquees = @"HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked";
        const string CleBloqueesU = @"HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked";
        // Entrées de Windows qu'on déconseille de masquer.
        static readonly string[] Essentiels = { "{09799AFB-AD67-11D1-ABCD-00C04FC30936}", "{7BA4C740-9E81-11CF-99D3-00AA004AE837}", "{D969A300-E7FF-11D0-A93B-00A0C90F2719}", "{F3D06E7C-1E45-4A26-847E-F9FCDEE59BE0}", "{3DAD6C5D-2167-4CAE-9914-F99E41C12CFA}" };
        public static string FichierJournal { get { return Path.Combine(Programme.Dossier, "menu-clic-droit.json"); } }

        // Options du menu de 7-Zip : bits de HKCU\Software\7-Zip\Options\ContextMenu.
        static readonly object[][] Options7z =
        {
            new object[] { 5, "Ouvrir l'archive", "Fichiers" }, new object[] { 6, "Ouvrir l'archive ›", "Fichiers" }, new object[] { 0, "Extraire les fichiers…", "Fichiers" },
            new object[] { 1, "Extraire ici", "Fichiers" }, new object[] { 2, "Extraire vers « dossier\\ »", "Fichiers" }, new object[] { 4, "Tester l'archive", "Fichiers" },
            new object[] { 8, "Ajouter à l'archive…", "Fichiers et dossiers" }, new object[] { 10, "Compresser et envoyer par e-mail…", "Fichiers et dossiers" },
            new object[] { 9, "Ajouter à « nom.7z »", "Fichiers et dossiers" }, new object[] { 11, "Compresser en « nom.7z » et envoyer par e-mail", "Fichiers et dossiers" },
            new object[] { 12, "Ajouter à « nom.zip »", "Fichiers et dossiers" }, new object[] { 13, "Compresser en « nom.zip » et envoyer par e-mail", "Fichiers et dossiers" },
            new object[] { 31, "CRC SHA ›", "Fichiers et dossiers" }
        };
        const long Defaut7z = 2147499895L;   // 0x80003F77 : ce que 7-Zip affiche quand rien n'a été réglé
        static readonly Dictionary<string, string> NomsWinRar = new Dictionary<string, string>
        {
            { "OpenArc", "Ouvrir avec WinRAR" }, { "Extr", "Extraire les fichiers…" }, { "ExtrHere", "Extraire ici" }, { "ExtrTo", "Extraire vers « dossier\\ »" },
            { "Test", "Tester l'archive" }, { "AddArc", "Ajouter à l'archive…" }, { "AddTo", "Ajouter à « nom.rar »" }, { "EmailArc", "Compresser et envoyer par e-mail…" },
            { "EmailOpt", "Compresser en « nom.rar » et envoyer par e-mail" }, { "OpenSFX", "Ouvrir les archives auto-extractibles" }, { "Convert", "Convertir les archives" }
        };
        // Les extensions de Windows portent un nom interne de développeur, en anglais : on montre le vrai libellé français.
        static readonly Dictionary<string, string> Traductions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Open With Context Menu Handler", "Ouvrir avec" }, { "Microsoft SendTo Service", "Envoyer vers" }, { "Copy as Path Menu", "Copier en tant que chemin d'accès" },
            { "Start Menu Pin", "Épingler au menu Démarrer" }, { "Taskband Pin", "Épingler à la barre des tâches" }, { "Play To menu", "Caster sur un appareil" },
            { "Previous Versions Property Page", "Restaurer les versions précédentes" }, { "Shell extensions for sharing", "Accorder l'accès à" },
            { "Ribbon Modern Share Verb", "Partager" }, { "ModernSharing", "Partager" }, { "EPP", "Analyser avec Microsoft Defender" },
            { "Encryption Context Menu", "Chiffrer (EFS)" }, { "Work Folders Context Menu Handler", "Dossiers de travail" }, { "Library Location", "Inclure dans la bibliothèque" },
            { "DriveFS ContextMenu Handler", "Google Drive" },
            { "edit", "Modifier" }, { "print", "Imprimer" }, { "printto", "Imprimer vers" }, { "open", "Ouvrir" }, { "runas", "Exécuter en tant qu'administrateur" },
            { "find", "Rechercher" }, { "play", "Lire" }, { "setdesktopwallpaper", "Choisir comme arrière-plan du Bureau" }
        };
        static readonly Dictionary<string, string> ParClsid = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { "{474C98EE-CF3D-41F5-80E3-4AAB0AB04301}", "Toujours disponible hors connexion" } };
        // Entrées que Windows n'affiche que dans des cas précis : listées pour pouvoir les masquer, mais pas dans l'aperçu.
        static readonly Dictionary<string, string> Rares = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Encryption Context Menu", "N'apparaît que sur les fichiers chiffrés avec EFS (Windows Pro)." },
            { "Work Folders Context Menu Handler", "N'apparaît que si les Dossiers de travail d'une entreprise sont configurés." },
            { "{474C98EE-CF3D-41F5-80E3-4AAB0AB04301}", "N'apparaît que pour les dossiers réseau, si les Fichiers hors connexion sont activés." }
        };
        static readonly Regex Guid_ = new Regex("^\\{[0-9A-Fa-f-]{36}\\}$");

        public static List<EntreeMenu> Donnees;
        static bool lecture;
        static readonly List<Action<List<EntreeMenu>>> enAttente = new List<Action<List<EntreeMenu>>>();

        // Lecture en arrière-plan (une seule à la fois), gardée ensuite. fin est appelé sur le fil de la fenêtre.
        public static void Lire(bool relire, Action<List<EntreeMenu>> fin)
        {
            if (relire) Donnees = null;
            if (Donnees != null) { if (fin != null) fin(Donnees); return; }
            if (fin != null) enAttente.Add(fin);
            if (lecture) return;
            lecture = true;
            List<EntreeMenu> res = null;
            var sw = Stopwatch.StartNew();
            U.Fond(delegate { res = new Lecteur().Tout(); }, delegate
            {
                lecture = false;
                Donnees = res ?? new List<EntreeMenu>();
                Programme.Trace("menu clic droit lu en " + sw.ElapsedMilliseconds + " ms (" + Donnees.Count + " entrées)");
                var l = enAttente.ToList();
                enAttente.Clear();
                foreach (var f in l) { var g = f; U.Proteger(delegate { g(Donnees); }); }
            });
        }

        public static bool MenuClassique() { return Reg.Existe(@"HKCU:\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32"); }

        // ----- Lecture du menu (fil d'arrière-plan) -----
        class Lecteur
        {
            readonly Dictionary<string, EntreeMenu> entrees = new Dictionary<string, EntreeMenu>(StringComparer.OrdinalIgnoreCase);
            readonly List<string> ordre = new List<string>();
            readonly Dictionary<string, string[]> cacheInfo = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
            readonly Dictionary<string, ImageSource> cacheIcones = new Dictionary<string, ImageSource>(StringComparer.OrdinalIgnoreCase);
            readonly HashSet<string> bloques = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            readonly RegistryKey cr = Registry.ClassesRoot;

            void Ajouter(string cle, EntreeMenu e, string lieu)
            {
                EntreeMenu x;
                if (!entrees.TryGetValue(cle, out x)) { entrees[cle] = e; ordre.Add(cle); x = e; }
                if (!x.Lieux.Contains(lieu)) x.Lieux.Add(lieu);
                if (!string.IsNullOrEmpty(e.CleRegistre) && !x.Cles.Contains(e.CleRegistre)) x.Cles.Add(e.CleRegistre);
            }

            static string LireTexte(object s)
            {
                string t = s == null ? "" : s.ToString();
                return t.StartsWith("@") ? Texte.Lire(t) : t;
            }

            // Sépare « chemin,numéro » et retrouve le fichier (variables d'environnement, guillemets, System32).
            static string Decouper(string chemin, out int idx)
            {
                idx = 0;
                string brut = chemin ?? "";
                string f = Environment.ExpandEnvironmentVariables(brut).Trim();
                var m = Regex.Match(f, "^\"([^\"]+)\"");
                if (m.Success) f = m.Groups[1].Value;
                else
                {
                    m = Regex.Match(f, @"^(.+?\.(exe|dll|ico|cpl|ocx))(,\s*(-?\d+))?", RegexOptions.IgnoreCase);
                    if (m.Success) { if (m.Groups[4].Success && m.Groups[4].Value.Length > 0) idx = int.Parse(m.Groups[4].Value); f = m.Groups[1].Value; }
                }
                var m2 = Regex.Match(brut, @",\s*(-?\d+)\s*$");
                if (m2.Success) { int v; if (int.TryParse(m2.Groups[1].Value, out v)) idx = v; }
                f = Regex.Replace(f, @",\s*-?\d+\s*$", "");
                try
                {
                    if (f.Length > 0 && !Path.IsPathRooted(f))
                    {
                        string win = Environment.GetEnvironmentVariable("SystemRoot") ?? @"C:\Windows";
                        foreach (string d in new[] { Path.Combine(win, "System32"), win })
                        {
                            string c = Path.Combine(d, f);
                            if (File.Exists(c) || Directory.Exists(c)) { f = c; break; }
                        }
                    }
                }
                catch { }
                return f;
            }

            string[] Info(string f)
            {
                if (string.IsNullOrEmpty(f)) return new[] { "", "" };
                string[] r;
                if (cacheInfo.TryGetValue(f, out r)) return r;
                r = new[] { "", "" };
                try
                {
                    if (File.Exists(f))
                    {
                        var v = FileVersionInfo.GetVersionInfo(f);
                        r[0] = (v.ProductName ?? "").Trim();
                        r[1] = (v.CompanyName ?? "").Trim();
                        if (r[0].Length == 0) r[0] = (v.FileDescription ?? "").Trim();
                    }
                }
                catch { }
                cacheInfo[f] = r;
                return r;
            }

            // Icône d'une entrée, préparée ici (en arrière-plan) : la page n'a plus qu'à l'afficher.
            ImageSource Icone(string src, int idx)
            {
                if (string.IsNullOrEmpty(src)) return null;
                string k = src + "|" + idx;
                ImageSource r;
                if (cacheIcones.TryGetValue(k, out r)) return r;
                r = null;
                try
                {
                    if (File.Exists(src))
                    {
                        if (Regex.IsMatch(src, @"\.(png|jpg|jpeg|bmp)$", RegexOptions.IgnoreCase))
                        {
                            var bi = new BitmapImage();
                            bi.BeginInit(); bi.UriSource = new Uri(src); bi.DecodePixelWidth = 32; bi.CacheOption = BitmapCacheOption.OnLoad; bi.EndInit(); bi.Freeze();
                            r = bi;
                        }
                        else
                        {
                            var grand = new IntPtr[1]; var petit = new IntPtr[1];
                            int n = Tweakium.Icones.ExtractIconEx(src, idx, grand, petit, 1);
                            IntPtr h = grand[0] != IntPtr.Zero ? grand[0] : petit[0];
                            try
                            {
                                if (n > 0 && h != IntPtr.Zero)
                                {
                                    using (var ico = System.Drawing.Icon.FromHandle(h))
                                    using (var bmp = ico.ToBitmap())
                                    using (var ms = new MemoryStream())
                                    {
                                        bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                                        ms.Position = 0;
                                        var bi = new BitmapImage();
                                        bi.BeginInit(); bi.StreamSource = ms; bi.DecodePixelWidth = 32; bi.CacheOption = BitmapCacheOption.OnLoad; bi.EndInit(); bi.Freeze();
                                        r = bi;
                                    }
                                }
                            }
                            finally
                            {
                                if (grand[0] != IntPtr.Zero) Tweakium.Icones.DestroyIcon(grand[0]);
                                if (petit[0] != IntPtr.Zero) Tweakium.Icones.DestroyIcon(petit[0]);
                            }
                        }
                    }
                }
                catch { r = null; }
                cacheIcones[k] = r;
                return r;
            }

            string Defaut(string sous)
            {
                try { using (var k = cr.OpenSubKey(sous)) { if (k == null) return null; object v = k.GetValue(""); return v == null ? null : v.ToString(); } }
                catch { return null; }
            }

            // Une commande « shell » (et ses sous-commandes, pour les sous-menus en cascade).
            void LireVerbe(RegistryKey rk, string chemin, string lieu, string parent)
            {
                var noms = new HashSet<string>(rk.GetValueNames(), StringComparer.OrdinalIgnoreCase);
                object mui = rk.GetValue("MUIVerb"), def = rk.GetValue("");
                string nom = mui != null && mui.ToString().Length > 0 ? LireTexte(mui) : (def != null && def.ToString().Length > 0 ? LireTexte(def) : chemin.Substring(chemin.LastIndexOf('\\') + 1));
                nom = (nom ?? "").Replace("&", "").Trim();
                string cmd = null;
                using (var kc = rk.OpenSubKey("command")) { if (kc != null) { object c = kc.GetValue(""); if (c != null) cmd = c.ToString(); } }
                RegistryKey ks = null;
                try { ks = rk.OpenSubKey("shell"); } catch { }
                string[] enfants = ks != null ? ks.GetSubKeyNames() : new string[0];
                try
                {
                    if (string.IsNullOrEmpty(cmd) && enfants.Length == 0 && !noms.Contains("ExplorerCommandHandler") && !noms.Contains("ExtendedSubCommandsKey")) return;
                    int i0;
                    string exe = string.IsNullOrEmpty(cmd) ? "" : Decouper(cmd, out i0);
                    object icone = rk.GetValue("Icon");
                    string icSrc = exe; int icIdx = 0;
                    if (icone != null && icone.ToString().Length > 0) icSrc = Decouper(icone.ToString(), out icIdx);
                    var inf = Info(exe.Length > 0 ? exe : icSrc);
                    var e = new EntreeMenu
                    {
                        Type = "Commande", Nom = nom, Fichier = exe, Appli = inf[0], Editeur = inf[1], IconeSrc = icSrc, IconeIdx = icIdx,
                        Masque = noms.Contains("LegacyDisable") || noms.Contains("ProgrammaticAccessOnly"), ParAppli = noms.Contains("ProgrammaticAccessOnly"),
                        CleRegistre = chemin, Etendu = noms.Contains("Extended"), Parent = parent, SousMenu = enfants.Length > 0
                    };
                    Ajouter(("C|" + parent + ">" + nom + "|" + exe).ToUpperInvariant(), e, lieu);
                    foreach (string n in enfants)
                    {
                        RegistryKey sk = null;
                        try { sk = ks.OpenSubKey(n); } catch { }
                        if (sk == null) continue;
                        try { LireVerbe(sk, chemin + "\\shell\\" + n, lieu, nom); } catch { }
                        finally { sk.Close(); }
                    }
                }
                finally { if (ks != null) ks.Close(); }
            }

            public List<EntreeMenu> Tout()
            {
                foreach (RegistryKey b in new[] { Registry.LocalMachine, Registry.CurrentUser })
                {
                    try
                    {
                        using (var k = b.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked"))
                            if (k != null) foreach (string n in k.GetValueNames()) bloques.Add(n.ToUpperInvariant());
                    }
                    catch { }
                }
                var racines = new[] { new object[] { Registry.LocalMachine, @"SOFTWARE\Classes", "HKEY_LOCAL_MACHINE" }, new object[] { Registry.CurrentUser, @"Software\Classes", "HKEY_CURRENT_USER" } };
                foreach (var r in racines)
                {
                    var racine = (RegistryKey)r[0];
                    foreach (var emp in Emplacements)
                    {
                        string lieu = emp[1];
                        string bas = (string)r[1] + "\\" + emp[0];
                        try
                        {
                            using (var ks = racine.OpenSubKey(bas + "\\shell"))
                            {
                                if (ks != null)
                                    foreach (string n in ks.GetSubKeyNames())
                                    {
                                        RegistryKey sk = null;
                                        try { sk = ks.OpenSubKey(n); } catch { }
                                        if (sk == null) continue;
                                        try { LireVerbe(sk, "Registry::" + (string)r[2] + "\\" + bas + "\\shell\\" + n, lieu, ""); } catch { }
                                        finally { sk.Close(); }
                                    }
                            }
                        }
                        catch { }
                        RegistryKey kh = null;
                        try { kh = racine.OpenSubKey(bas + "\\shellex\\ContextMenuHandlers"); } catch { }
                        if (kh == null) continue;
                        using (kh)
                        {
                            foreach (string n in kh.GetSubKeyNames())
                            {
                                try { Extension(kh, n, lieu); } catch { }
                            }
                        }
                    }
                }
                try { Appx(); } catch (Exception e) { Programme.Trace("Menu, applis du Store : " + e.Message); }
                try { SeptZip(); } catch { }
                try { WinRar(); } catch { }

                string win = Environment.GetEnvironmentVariable("SystemRoot") ?? @"C:\Windows";
                var res = new List<EntreeMenu>();
                foreach (string cle in ordre)
                {
                    var e = entrees[cle];
                    e.NomTechnique = e.Nom;
                    string rare;
                    if (e.Clsid.Length > 0 && Rares.TryGetValue(e.Clsid, out rare)) e.Rare = rare;
                    else if (Rares.TryGetValue(e.Nom ?? "", out rare)) e.Rare = rare;
                    string tr;
                    if (e.Clsid.Length > 0 && ParClsid.TryGetValue(e.Clsid, out tr)) e.Nom = tr;
                    else if (Traductions.TryGetValue(e.Nom ?? "", out tr)) e.Nom = tr;
                    e.Windows = Regex.IsMatch(e.Editeur ?? "", "Microsoft", RegexOptions.IgnoreCase) &&
                                ((e.Fichier ?? "").StartsWith(win, StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(e.Fichier));
                    e.Essentiel = Essentiels.Contains(e.Clsid, StringComparer.OrdinalIgnoreCase);
                    if (string.IsNullOrEmpty(e.Appli)) e.Appli = e.Windows ? "Windows" : (!string.IsNullOrEmpty(e.Editeur) ? e.Editeur : "Inconnu");
                    if (e.Windows) e.Appli = "Windows";
                    // Le menu principal de 7-Zip (son extension) est rangé avec ses options.
                    if (e.Clsid == "{23170F69-40C1-278A-1000-000100020000}" || e.Clsid == "{23170F69-20BB-278A-1000-000100020000}") { e.Appli = "7-Zip"; e.Nom = "Tout le menu 7-Zip"; }
                    e.Icone = Icone(e.IconeSrc, e.IconeIdx);
                    res.Add(e);
                }
                return res;
            }

            void Extension(RegistryKey kh, string n, string lieu)
            {
                string clsid = "";
                try { using (var sk = kh.OpenSubKey(n)) if (sk != null) { object v = sk.GetValue(""); clsid = v == null ? "" : v.ToString(); } } catch { }
                if (!Guid_.IsMatch(clsid)) clsid = n;
                if (!Guid_.IsMatch(clsid)) return;
                clsid = clsid.ToUpperInvariant();
                EntreeMenu deja;
                // Déjà vue à un autre endroit : on ajoute seulement cet endroit.
                if (entrees.TryGetValue("X|" + clsid, out deja)) { Ajouter("X|" + clsid, deja, lieu); return; }
                string nomC = Defaut("CLSID\\" + clsid);
                int i0;
                string dll = Decouper(Defaut("CLSID\\" + clsid + "\\InprocServer32"), out i0);
                string di = Defaut("CLSID\\" + clsid + "\\DefaultIcon");
                string icSrc = dll; int icIdx = 0;
                if (!string.IsNullOrEmpty(di)) icSrc = Decouper(di, out icIdx);
                var inf = Info(dll);
                // Pour les extensions d'une appli, l'icône de son programme principal est plus parlante que celle de la DLL.
                if (string.IsNullOrEmpty(di) && dll.Length > 0 && !Regex.IsMatch(inf[1], "Microsoft", RegexOptions.IgnoreCase))
                {
                    try
                    {
                        string exeAppli = Directory.GetFiles(Path.GetDirectoryName(dll), "*.exe").OrderByDescending(f => new FileInfo(f).Length).FirstOrDefault();
                        if (exeAppli != null) { icSrc = exeAppli; icIdx = 0; }
                    }
                    catch { }
                }
                string nom = !string.IsNullOrEmpty(nomC) ? LireTexte(nomC) : n;
                var e = new EntreeMenu
                {
                    Type = "Extension", Nom = nom, Clsid = clsid, Fichier = dll, Appli = inf[0], Editeur = inf[1], IconeSrc = icSrc, IconeIdx = icIdx,
                    Masque = bloques.Contains(clsid)
                };
                Ajouter("X|" + clsid, e, lieu);
            }

            static string Noeud(XmlNode n, string chemin)
            {
                var x = n.SelectSingleNode(chemin);
                return x == null ? "" : (x.InnerText ?? "").Trim();
            }

            // Applis du Store / MSIX : ce sont elles qui apparaissent dans le nouveau menu de Windows 11.
            void Appx()
            {
                const string depot = @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages";
                using (var k = Registry.CurrentUser.OpenSubKey(depot))
                {
                    if (k == null) return;
                    foreach (string complet in k.GetSubKeyNames())
                    {
                        try
                        {
                            string racine, nomAffiche;
                            using (var sk = k.OpenSubKey(complet))
                            {
                                if (sk == null) continue;
                                racine = Convert.ToString(sk.GetValue("PackageRootFolder"));
                                nomAffiche = Convert.ToString(sk.GetValue("DisplayName"));
                            }
                            if (string.IsNullOrEmpty(racine)) continue;
                            string man = Path.Combine(racine, "AppxManifest.xml");
                            if (!File.Exists(man)) continue;
                            string txt = File.ReadAllText(man);
                            if (txt.IndexOf("FileExplorerContextMenus", StringComparison.Ordinal) < 0) continue;
                            var x = new XmlDocument();
                            x.LoadXml(txt);
                            var props = x.SelectSingleNode("/*[local-name()='Package']/*[local-name()='Properties']");
                            string nomAppli = props == null ? "" : Noeud(props, "*[local-name()='DisplayName']");
                            if (nomAppli.Length == 0 || nomAppli.StartsWith("ms-resource", StringComparison.OrdinalIgnoreCase))
                            {
                                string lu = !string.IsNullOrEmpty(nomAffiche) && nomAffiche.StartsWith("@") ? Texte.Lire(nomAffiche) : "";
                                nomAppli = !string.IsNullOrEmpty(lu) && !lu.StartsWith("@") ? lu : complet.Split('_')[0];
                            }
                            string editeur = props == null ? "" : Noeud(props, "*[local-name()='PublisherDisplayName']");
                            string logo = "";
                            string rel = props == null ? "" : Noeud(props, "*[local-name()='Logo']");
                            if (rel.Length > 0)
                            {
                                string p = Path.Combine(racine, rel);
                                if (File.Exists(p)) logo = p;
                                else
                                {
                                    try
                                    {
                                        string bas = Path.GetFileNameWithoutExtension(p);
                                        var c = Directory.GetFiles(Path.GetDirectoryName(p), bas + "*").OrderBy(f => new FileInfo(f).Length).FirstOrDefault();
                                        if (c != null) logo = c;
                                    }
                                    catch { }
                                }
                            }
                            foreach (XmlNode v in x.SelectNodes("//*[local-name()='Verb']"))
                            {
                                var ve = v as XmlElement;
                                if (ve == null) continue;
                                string clsid = ve.GetAttribute("Clsid").ToUpperInvariant();
                                if (!clsid.StartsWith("{")) clsid = "{" + clsid + "}";
                                if (!Guid_.IsMatch(clsid)) continue;
                                var parentE = ve.ParentNode as XmlElement;
                                string type = parentE == null ? "" : parentE.GetAttribute("Type");
                                string lieu = type == "Directory" ? "Dossiers" : (type == "Directory\\Background" ? "Fond d'un dossier" : (type == "*" ? "Fichiers" : "Fichiers " + type));
                                var e = new EntreeMenu
                                {
                                    Type = "Appli", Nom = nomAppli, Clsid = clsid, Fichier = racine, Appli = nomAppli, Editeur = editeur, IconeSrc = logo,
                                    Masque = bloques.Contains(clsid), Moderne = true
                                };
                                Ajouter("X|" + clsid, e, lieu);
                            }
                        }
                        catch { }
                    }
                }
            }

            // 7-Zip : chaque option de son sous-menu.
            void SeptZip()
            {
                string dossier7z = Reg.Chaine(@"HKLM:\SOFTWARE\7-Zip", "Path");
                if (string.IsNullOrEmpty(dossier7z)) dossier7z = Reg.Chaine(@"HKCU:\SOFTWARE\7-Zip", "Path");
                if (string.IsNullOrEmpty(dossier7z) && !Reg.Existe(@"HKCU:\Software\7-Zip")) return;
                const string opt = @"HKCU:\Software\7-Zip\Options";
                object cm = Reg.Valeur(opt, "ContextMenu");
                long masque7z = cm != null ? (Convert.ToInt64(cm) & 0xFFFFFFFFL) : Defaut7z;
                object cas = Reg.Valeur(opt, "CascadedMenu");
                bool cascade = cas == null || Convert.ToInt32(cas) != 0;
                object mi = Reg.Valeur(opt, "MenuIcons");
                string exe7z = string.IsNullOrEmpty(dossier7z) ? "" : Path.Combine(dossier7z, "7zFM.exe");
                foreach (var o in Options7z)
                {
                    int bit = (int)o[0];
                    var e = new EntreeMenu
                    {
                        Type = "Option7z", Nom = (string)o[1], Bit = bit, Fichier = exe7z, Appli = "7-Zip", Editeur = "Igor Pavlov", IconeSrc = exe7z,
                        Masque = (masque7z & (1L << bit)) == 0, Parent = cascade ? "7-Zip" : ""
                    };
                    Ajouter("7|" + bit, e, (string)o[2]);
                }
                Ajouter("7|CASCADE", new EntreeMenu { Type = "Reglage7z", Nom = "Regrouper dans un sous-menu « 7-Zip »", Valeur = "CascadedMenu", Fichier = exe7z, Appli = "7-Zip", Editeur = "Igor Pavlov", IconeSrc = exe7z, Masque = !cascade, Reglage = true }, "Fichiers et dossiers");
                Ajouter("7|ICONES", new EntreeMenu { Type = "Reglage7z", Nom = "Icônes dans le menu 7-Zip", Valeur = "MenuIcons", Fichier = exe7z, Appli = "7-Zip", Editeur = "Igor Pavlov", IconeSrc = exe7z, Masque = mi != null && Convert.ToInt32(mi) == 0, Reglage = true }, "Fichiers et dossiers");
            }

            // WinRAR : ses options de menu.
            void WinRar()
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\WinRAR\Setup\MenuItems"))
                {
                    if (k == null) return;
                    string exeRar = "";
                    string d = Reg.Chaine(@"HKLM:\SOFTWARE\WinRAR", "exe64");
                    string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                    if (!string.IsNullOrEmpty(d) && File.Exists(d)) exeRar = d;
                    else if (File.Exists(Path.Combine(pf, @"WinRAR\WinRAR.exe"))) exeRar = Path.Combine(pf, @"WinRAR\WinRAR.exe");
                    object c = k.GetValue("Cascaded");
                    bool cascadeRar = c is int && (int)c != 0;
                    foreach (string nomV in k.GetValueNames())
                    {
                        object v = k.GetValue(nomV);
                        if (!(v is int)) continue;
                        if (nomV == "Cascaded" || nomV == "ShowIcons" || nomV == "Icons") continue;
                        string lib;
                        if (!NomsWinRar.TryGetValue(nomV, out lib)) lib = nomV;
                        var e = new EntreeMenu
                        {
                            Type = "OptionRar", Nom = lib, Valeur = nomV, Fichier = exeRar, Appli = "WinRAR", Editeur = "win.rar GmbH", IconeSrc = exeRar,
                            Masque = (int)v == 0, Parent = cascadeRar ? "WinRAR" : ""
                        };
                        Ajouter("R|" + nomV, e, "Fichiers et dossiers");
                    }
                }
            }
        }

        // ----- Journal de ce que l'outil a masqué (menu-clic-droit.json, même format qu'avant) -----
        public static List<object> LireJournal()
        {
            var l = new List<object>();
            try
            {
                if (File.Exists(FichierJournal))
                {
                    object o = J.Lire(J.LireFichier(FichierJournal));
                    var tab = o as IList;
                    if (tab != null) { foreach (object x in tab) if (x is IDictionary<string, object>) l.Add(x); }
                    else if (o is IDictionary<string, object>) l.Add(o);
                }
            }
            catch (Exception e) { Programme.Trace("menu-clic-droit.json illisible : " + e.Message); }
            return l;
        }
        static void EcrireJournal(List<object> l)
        {
            try { File.WriteAllText(FichierJournal, J.Ecrire(l), new UTF8Encoding(true)); } catch (Exception e) { Programme.Trace("menu-clic-droit.json : " + e.Message); }
        }
        static EntreeMenu DepuisJournal(object x)
        {
            var e = new EntreeMenu { Type = J.S(x, "Type"), Nom = J.S(x, "Nom"), Clsid = J.S(x, "Clsid"), Valeur = J.S(x, "Valeur") };
            e.Cles = J.L(x, "Cles");
            e.Bit = J.V(x, "Bit") != null ? (int)J.N(x, "Bit") : -1;
            return e;
        }

        // Applique le choix d'une ligne : visible = true pour réafficher.
        public static bool Appliquer(EntreeMenu e, bool visible)
        {
            if (Programme.Simulation)
            {
                Journal.Ecrire("(simulation) Clic droit « " + e.Nom + " » : " + (visible ? "réaffiché" : "masqué") + " seulement à l'écran.", "Attention");
                return true;
            }
            try
            {
                switch (e.Type)
                {
                    case "Commande":
                        foreach (string k in e.Cles)
                        {
                            using (var rk = Reg.Ouvrir(k, true))
                            {
                                if (rk == null) throw new Exception("clé introuvable ou protégée : " + k);
                                if (visible) rk.DeleteValue("LegacyDisable", false);
                                else rk.SetValue("LegacyDisable", "", RegistryValueKind.String);
                            }
                        }
                        break;
                    case "Option7z":
                        {
                            using (var rk = Reg.Creer(@"HKCU:\Software\7-Zip\Options"))
                            {
                                object v = rk.GetValue("ContextMenu");
                                long m = v != null ? (Convert.ToInt64(v) & 0xFFFFFFFFL) : Defaut7z;
                                long b = 1L << e.Bit;
                                m = visible ? (m | b) : (m & (0xFFFFFFFFL - b));
                                rk.SetValue("ContextMenu", unchecked((int)(uint)m), RegistryValueKind.DWord);
                            }
                            break;
                        }
                    case "Reglage7z":
                        using (var rk = Reg.Creer(@"HKCU:\Software\7-Zip\Options")) rk.SetValue(e.Valeur, visible ? 1 : 0, RegistryValueKind.DWord);
                        break;
                    case "OptionRar":
                        using (var rk = Reg.Ouvrir(@"HKCU:\Software\WinRAR\Setup\MenuItems", true))
                        {
                            if (rk == null) throw new Exception("réglages de WinRAR introuvables");
                            rk.SetValue(e.Valeur, visible ? 1 : 0, RegistryValueKind.DWord);
                        }
                        break;
                    default:
                        if (visible)
                        {
                            foreach (string c in new[] { CleBloquees, CleBloqueesU })
                                using (var rk = Reg.Ouvrir(c, true)) if (rk != null) rk.DeleteValue(e.Clsid, false);
                        }
                        else
                        {
                            using (var rk = Reg.Creer(CleBloquees))
                            {
                                if (rk == null) throw new Exception("liste « Blocked » inaccessible");
                                rk.SetValue(e.Clsid, "Tweakium : " + e.Nom, RegistryValueKind.String);
                            }
                        }
                        break;
                }
                // Le journal garde le nom interne (il ne change pas si la traduction change).
                string nomJ = e.NomJournal;
                var j = LireJournal().Where(x => !(string.Equals(J.S(x, "Type"), e.Type, StringComparison.OrdinalIgnoreCase) &&
                                                   string.Equals(J.S(x, "Nom"), nomJ, StringComparison.OrdinalIgnoreCase) &&
                                                   string.Equals(J.S(x, "Clsid"), e.Clsid ?? "", StringComparison.OrdinalIgnoreCase))).ToList();
                if (!visible)
                {
                    var d = new Dictionary<string, object>();
                    d["Type"] = e.Type; d["Nom"] = nomJ; d["Clsid"] = e.Clsid ?? ""; d["Cles"] = e.Cles.ToArray();
                    d["Bit"] = e.Bit >= 0 ? (object)e.Bit : null;
                    d["Valeur"] = string.IsNullOrEmpty(e.Valeur) ? null : e.Valeur;
                    j.Add(d);
                }
                EcrireJournal(j);
                Journal.Ecrire("Clic droit : « " + e.Nom + " » " + (visible ? "réaffiché" : "masqué") + ".", "OK");
                return true;
            }
            catch (Exception x) { Journal.Ecrire("Clic droit « " + e.Nom + " » : " + x.Message, "Erreur"); return false; }
        }

        // Profil chargé : masque les mêmes entrées que sur l'ancien PC.
        public static void MasquerDepuisProfil(IList menu)
        {
            foreach (object x in menu) if (x is IDictionary<string, object>) Appliquer(DepuisJournal(x), false);
            Relire();
        }

        public static void ToutReafficher()
        {
            var j = LireJournal();
            if (j.Count == 0) { Journal.Ecrire("Rien à réafficher : l'outil n'a masqué aucune entrée."); return; }
            if (!U.Oui("Réafficher " + (j.Count > 1 ? "les " + j.Count + " entrées masquées" : "l'entrée masquée") + " par Tweakium ?")) return;
            foreach (object x in j) Appliquer(DepuisJournal(x), true);
            RedemarrerExplorateur();
            Relire();
        }

        static void Relire()
        {
            Donnees = null;
            var p = FenetrePrincipale.Instance == null ? null : FenetrePrincipale.Instance.PageDe("Menu clic droit") as PageMenu;
            if (p != null && p.Construite) p.Charger(true);
        }

        public static void RedemarrerExplorateur()
        {
            if (Programme.Simulation) { Journal.Ecrire("(simulation) L'explorateur n'est pas redémarré.", "Attention"); return; }
            Journal.Ecrire("Redémarrage de l'explorateur pour afficher les changements...");
            try { foreach (var p in Process.GetProcessesByName("explorer")) { try { p.Kill(); } catch { } } }
            catch (Exception e) { Journal.Ecrire("Explorateur : " + e.Message, "Erreur"); }
        }
    }

    // ----- La page -----
    public class PageMenu : Page
    {
        string lieu = "Fichier";
        StackPanel zoneApercu, zoneAvantApres;
        Cartes.Bandeau bandeau;
        TextBlock noteMenu;
        ScrollChangedEventHandler suiviApercu;   // garde l'avant / après visible pendant le défilement
        List<EntreeMenu> entrees = new List<EntreeMenu>();

        static readonly string[] OrdreLieux = { "Fichier", "Dossier", "Fond", "Bureau", "Lecteur" };
        static readonly Dictionary<string, string> NomsLieux = new Dictionary<string, string>
        {
            { "Fichier", "Un fichier" }, { "Dossier", "Un dossier" }, { "Fond", "Fond d'un dossier" }, { "Bureau", "Bureau" }, { "Lecteur", "Un lecteur" }
        };
        static readonly Dictionary<string, string[]> LieuxApercu = new Dictionary<string, string[]>
        {
            { "Fichier", new[] { "Fichiers", "Fichiers et dossiers", "Images", "Vidéos", "Musique" } },
            { "Dossier", new[] { "Dossiers", "Fichiers et dossiers" } },
            { "Fond", new[] { "Fond d'un dossier", "Bibliothèques" } },
            { "Bureau", new[] { "Fond du Bureau", "Fond d'un dossier" } },
            { "Lecteur", new[] { "Lecteurs", "Dossiers" } }
        };
        // Lignes de Windows toujours là (non modifiables ici), comme dans le vrai menu de Windows 11.
        static readonly Dictionary<string, string[][]> BaseApercu = new Dictionary<string, string[][]>
        {
            { "Fichier", new[] { new[] { "E8E5", "Ouvrir" }, new[] { "E7AC", "Ouvrir avec", "›" }, new[] { "E734", "Ajouter aux favoris" }, new[] { "E7B8", "Compresser en fichier ZIP" }, new[] { "E8C8", "Copier en tant que chemin d'accès" }, new[] { "E946", "Propriétés" } } },
            { "Dossier", new[] { new[] { "E8A7", "Ouvrir dans un nouvel onglet" }, new[] { "E8A7", "Ouvrir dans une nouvelle fenêtre" }, new[] { "E718", "Épingler à Accès rapide" }, new[] { "E718", "Épingler au menu Démarrer" }, new[] { "E7B8", "Compresser en fichier ZIP" }, new[] { "E8C8", "Copier en tant que chemin d'accès" }, new[] { "E946", "Propriétés" } } },
            { "Fond", new[] { new[] { "E8A9", "Affichage", "›" }, new[] { "E8CB", "Trier par", "›" }, new[] { "E8FD", "Regrouper par", "›" }, new[] { "E7A7", "Annuler" }, new[] { "E710", "Nouveau", "›" }, new[] { "E946", "Propriétés" } } },
            { "Bureau", new[] { new[] { "E8A9", "Affichage", "›" }, new[] { "E8CB", "Trier par", "›" }, new[] { "E72C", "Actualiser" }, new[] { "E710", "Nouveau", "›" }, new[] { "E7F4", "Paramètres d'affichage" }, new[] { "E771", "Personnaliser" } } },
            { "Lecteur", new[] { new[] { "E8E5", "Ouvrir" }, new[] { "E8A7", "Ouvrir dans un nouvel onglet" }, new[] { "EDA2", "Formater…" }, new[] { "E946", "Propriétés" } } }
        };

        public PageMenu()
        {
            Cle = "Menu clic droit"; Titre = "Menu clic droit"; Glyphe = "E8C1";
            SousTitre = "Éteins une entrée pour la masquer : rien n'est supprimé. L'avant / après montre le menu tel que Windows l'affichera.";
        }

        protected override void Remplir() { Charger(false); }

        // Lecture faite à l'avance, en arrière-plan, quelques secondes après l'ouverture de l'outil.
        public override void PreparerEnAvance() { MenuCD.Lire(false, null); }

        public void Charger(bool relire)
        {
            if (relire || MenuCD.Donnees == null)
            {
                Liste.Children.Clear();
                Liste.Children.Add(Cartes.NouvelEtat(Coul.Discret, "E72C", "Lecture du menu clic droit…", "").Cadre);
            }
            MenuCD.Lire(relire, Afficher);
        }

        // Même présentation que les pages refaites : un bandeau de la couleur de la page (combien d'entrées sont masquées,
        // « Redémarrer l'explorateur » en bouton plein), le choix de l'endroit du clic droit, puis à gauche les entrées
        // rangées par appli dans des blocs repliables (un interrupteur par entrée), à droite l'avant / après.
        void Afficher(List<EntreeMenu> l)
        {
            entrees = l;
            Liste.Children.Clear();
            bandeau = Cartes.NouveauBandeau(Couleur, "", "");
            bandeau.Boutons.Children.Add(Cartes.Lien("Relire", delegate { Charger(true); }, "E72C"));
            bandeau.Boutons.Children.Add(Cartes.Lien("Tout réafficher", MenuCD.ToutReafficher, "E7A7"));
            bandeau.Boutons.Children.Add(Cartes.Plein("Redémarrer l'explorateur", MenuCD.RedemarrerExplorateur, "E72C", Couleur));
            Liste.Children.Add(bandeau.Cadre);
            var puces = new WrapPanel();
            puces.Margin = new Thickness(0, 0, 0, 8);
            string groupe = "ApercuMenu" + Guid.NewGuid().ToString("N");
            foreach (string cle in OrdreLieux)
            {
                var rb = new RadioButton();
                var st = U.Style("Puce");
                if (st != null) rb.Style = st;
                rb.GroupName = groupe;
                rb.Margin = new Thickness(0, 0, 6, 6);
                rb.Content = L.T("Clic droit sur " + NomsLieux[cle].ToLower());
                if (cle == lieu) rb.IsChecked = true;
                string c = cle;
                rb.Checked += delegate { lieu = c; U.Proteger(Redessiner); };
                puces.Children.Add(rb);
            }
            Liste.Children.Add(puces);
            noteMenu = Etapes.Note("");
            noteMenu.Margin = new Thickness(2, 0, 0, 10);
            Liste.Children.Add(noteMenu);

            // Deux colonnes : les entrées à gauche, l'aperçu à droite (l'un sous l'autre quand la fenêtre est étroite).
            var deux = new Grid();
            deux.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            deux.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            deux.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            deux.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            zoneApercu = new StackPanel();
            zoneApercu.MinWidth = 420;
            StackPanel corps;
            var carteApercu = Cartes.Carte("E7B3", Couleur, "Avant / après", "Le menu tel que Windows l'affichera.", null, out corps);
            carteApercu.Margin = new Thickness(16, 0, 0, 12);
            carteApercu.VerticalAlignment = VerticalAlignment.Top;
            zoneAvantApres = U.Pile(Orientation.Horizontal);
            corps.Children.Add(zoneAvantApres);
            Grid.SetColumn(zoneApercu, 0);
            Grid.SetColumn(carteApercu, 1);
            deux.Children.Add(zoneApercu);
            deux.Children.Add(carteApercu);
            deux.SizeChanged += delegate
            {
                bool etroit = deux.ActualWidth < 1080;
                Grid.SetColumn(carteApercu, etroit ? 0 : 1);
                Grid.SetRow(carteApercu, etroit ? 1 : 0);
                Grid.SetColumnSpan(carteApercu, etroit ? 2 : 1);
                carteApercu.Margin = etroit ? new Thickness(0, 2, 0, 12) : new Thickness(16, 0, 0, 12);
                carteApercu.HorizontalAlignment = etroit ? HorizontalAlignment.Left : HorizontalAlignment.Stretch;
                SuivreApercu(deux, carteApercu);
            };
            // L'avant / après reste à l'écran quand on fait défiler la liste (comme collé en haut de la page) ;
            // plus haut que la fenêtre, il défile d'abord jusqu'à montrer son bas, puis reste collé en bas.
            carteApercu.RenderTransform = new TranslateTransform();
            carteApercu.SizeChanged += delegate { SuivreApercu(deux, carteApercu); };
            deux.Loaded += delegate { SuivreApercu(deux, carteApercu); };
            if (suiviApercu != null) Defile.ScrollChanged -= suiviApercu;
            suiviApercu = delegate { SuivreApercu(deux, carteApercu); };
            Defile.ScrollChanged += suiviApercu;
            Liste.Children.Add(deux);
            Redessiner();
            MajCompteur();
        }

        void SuivreApercu(Grid deux, Border carte)
        {
            var decale = carte.RenderTransform as TranslateTransform;
            if (decale == null) return;
            double y = 0;
            try
            {
                // Seulement quand l'aperçu est à droite de la liste (fenêtre large), pas quand il passe dessous.
                // Pas de test IsLoaded : le défilement d'une page à peine remplie arrive avant l'événement Loaded.
                if (Grid.GetColumn(carte) == 1 && Defile.IsAncestorOf(deux))
                {
                    double passe = -deux.TransformToAncestor(Defile).Transform(new Point(0, 0)).Y;   // haut de la liste déjà sorti de l'écran
                    double vue = Defile.ViewportHeight, h = carte.ActualHeight;
                    y = h + 16 <= vue ? passe + 8 : passe - (h + 16 - vue);
                    y = Math.Max(0, Math.Min(y, deux.ActualHeight - h - 12));
                }
            }
            catch (Exception ex) { y = 0; if (BlocsTypes.EnCaptures) Programme.Trace("Menu clic droit : aperçu non suivi : " + ex.Message); }
            if (BlocsTypes.EnCaptures && Math.Abs(decale.Y - y) > 0.5)
                Programme.Trace(string.Format("Menu clic droit : aperçu décalé de {0:0} (colonne {1}, liste {2:0}, carte {3:0}, vue {4:0}, défilement {5:0})",
                    y, Grid.GetColumn(carte), deux.ActualHeight, carte.ActualHeight, Defile.ViewportHeight, Defile.VerticalOffset));
            if (Math.Abs(decale.Y - y) > 0.5) decale.Y = y;
        }

        public override void MajCompteur()
        {
            if (bandeau == null) return;
            int n = entrees.Count(e => !e.Reglage), m = entrees.Count(e => !e.Reglage && e.Masque);
            if (n == 0) bandeau.Poser("", "Aucune entrée ajoutée par une appli.");
            else if (m == 0) bandeau.Poser(U.Pluriel(n, "entrée trouvée", "entrées trouvées"), "Éteins celles qui ne te servent pas.");
            else bandeau.Poser(U.Pluriel(m, "entrée masquée", "entrées masquées"), "sur " + n + ". Certaines ne partent qu'après « Redémarrer l'explorateur ».");
        }

        // ----- Liste : les entrées rangées par appli, un interrupteur par entrée -----
        static UIElement IconeEntree(EntreeMenu e, string glypheDefaut)
        {
            if (e != null && e.Icone != null)
            {
                var i = new Image();
                i.Source = e.Icone;
                i.Width = 16; i.Height = 16;
                RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality);
                return i;
            }
            var g = U.Glyphe(glypheDefaut ?? "E71D", 13, "#BDBDBE");
            g.Width = 16;
            g.TextAlignment = TextAlignment.Center;
            return g;
        }
        static UIElement IconeEntree(EntreeMenu e) { return IconeEntree(e, "E71D"); }

        // Où l'entrée apparaît, en morceaux courts (chacun traduit à part).
        string PhraseEntree(EntreeMenu e, bool classique)
        {
            var p = new List<string>();
            if (e.Nom == "Tout le menu 7-Zip") p.Add("Coupe tout le menu de 7-Zip d'un coup");
            else if (e.Reglage) p.Add("Réglage du menu de l'appli");
            else if (!string.IsNullOrEmpty(e.Parent)) p.Add("Dans le sous-menu « " + e.Parent + " »");
            else if (classique) p.Add("Dans le menu clic droit");
            else p.Add(e.Moderne ? "Dans le menu de Windows 11" : "Dans « Afficher plus d'options »");
            if (e.Etendu) p.Add("Avec Maj + clic droit");
            if (e.Rare != null) p.Add("Rare");
            if (e.Essentiel) p.Add("Fonction de base de Windows");
            else if (e.Windows) p.Add("Fait partie de Windows");
            if (e.ParAppli) p.Add("Masquée par l'appli elle-même");
            return string.Join("  ·  ", p.ToArray());
        }

        Border LigneEntree(EntreeMenu e, string nom, bool classique)
        {
            var g = U.Grille("Auto", "*", "Auto", "Auto");
            g.MinHeight = 40;
            var ic = new Border();
            ic.Width = 28; ic.Height = 28;
            ic.CornerRadius = new CornerRadius(7);
            ic.Background = Coul.PA(Couleur, 0x14);
            ic.Margin = new Thickness(!string.IsNullOrEmpty(e.Parent) && e.Type != "Option7z" ? 18 : 0, 0, 12, 0);
            ic.VerticalAlignment = VerticalAlignment.Center;
            var image = IconeEntree(e) as FrameworkElement;
            if (image != null) { image.HorizontalAlignment = HorizontalAlignment.Center; image.VerticalAlignment = VerticalAlignment.Center; }
            ic.Child = image;
            if (e.Masque) ic.Opacity = 0.45;
            var textes = new StackPanel();
            textes.VerticalAlignment = VerticalAlignment.Center;
            // Nom déjà traduit : posé tel quel.
            var t = U.Texte("", e.Masque ? Coul.Discret : Coul.Texte, Police.Corps);
            t.Text = nom;
            t.TextWrapping = TextWrapping.NoWrap;
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            textes.Children.Add(t);
            var ph = U.Texte(PhraseEntree(e, classique), Coul.Sous, Police.Petit, new Thickness(0, 1, 0, 0));
            ph.TextWrapping = TextWrapping.NoWrap;
            ph.TextTrimming = TextTrimming.CharacterEllipsis;
            textes.Children.Add(ph);
            var tip = new StringBuilder(e.Appli);
            if (!string.IsNullOrEmpty(e.Fichier)) tip.Append("\n" + e.Fichier);
            if (e.Rare != null) tip.Append("\n" + e.Rare);
            if (!string.IsNullOrEmpty(e.NomTechnique) && e.NomTechnique != e.Nom) tip.Append("\n" + L.T("Nom interne") + " : " + e.NomTechnique);
            textes.ToolTip = tip.ToString();
            // Comme sur les pages de réglages : « Prudence » quand masquer l'entrée peut gêner au quotidien.
            UIElement risque = null;
            if (e.Essentiel) { var r = U.Risque("A"); r.Margin = new Thickness(12, 0, 4, 0); risque = r; }
            var cb = Interrupteur.Creer("Masqué", "Affiché");
            cb.Margin = new Thickness(12, 0, 0, 0);
            cb.VerticalAlignment = VerticalAlignment.Center;
            cb.IsChecked = !e.Masque;
            if (e.ParAppli) cb.IsEnabled = false;
            System.Windows.Automation.AutomationProperties.SetName(cb, nom);
            cb.Click += delegate { U.Proteger(delegate { Basculer(e, cb); }); };
            U.Cellule(g, ic, 0); U.Cellule(g, textes, 1);
            if (risque != null) U.Cellule(g, risque, 2);
            U.Cellule(g, cb, 3);
            return Cartes.LigneBloc(g);
        }

        void Basculer(EntreeMenu e, CheckBox cb)
        {
            bool visible = cb.IsChecked == true;
            if (!visible && (e.Essentiel || e.Windows))
            {
                string m = e.Essentiel ? "« " + e.Nom + " » est une fonction de base de Windows. La masquer peut te gêner au quotidien.\n\nMasquer quand même ?"
                                       : "« " + e.Nom + " » fait partie de Windows.\n\nLa masquer ?";
                if (!U.Oui(m, e.Essentiel ? MessageBoxImage.Warning : MessageBoxImage.Question)) { cb.IsChecked = true; return; }
            }
            if (MenuCD.Appliquer(e, visible)) e.Masque = !visible;
            else cb.IsChecked = !visible;
            // On redessine après le clic (pas pendant), sinon la ligne cliquée disparaît sous la souris.
            U.Plus_tard(delegate { Redessiner(); MajCompteur(); });
        }

        static void Separateur(Panel p)
        {
            var s = new Border();
            s.Height = 1;
            s.Margin = new Thickness(0, 4, 0, 4);
            s.Background = Coul.P("#4A4A4B");
            p.Children.Add(s);
        }

        EntreeMenu Maitre7z() { return entrees.FirstOrDefault(e => e.Nom == "Tout le menu 7-Zip"); }

        List<EntreeMenu> DuLieu(bool sansRares)
        {
            var lieux = LieuxApercu[lieu];
            return entrees.Where(e => !e.Reglage && (!sansRares || e.Rare == null) && e.Lieux.Any(x => lieux.Contains(x)))
                          .OrderBy(e => e.Appli == "Windows" ? 1 : 0)
                          .ThenBy(e => e.Appli, StringComparer.CurrentCultureIgnoreCase)
                          .ThenBy(e => e.Nom, StringComparer.CurrentCultureIgnoreCase).ToList();
        }
        List<string[]> Base(List<EntreeMenu> tout)
        {
            var noms = new HashSet<string>(tout.Select(e => e.Nom));
            return BaseApercu[lieu].Where(l => !noms.Contains(l[1])).ToList();
        }

        void Redessiner()
        {
            if (zoneApercu == null) return;
            zoneApercu.Children.Clear();
            var tout = DuLieu(false);
            bool classique = MenuCD.MenuClassique();
            if (noteMenu != null) noteMenu.Text = L.T(classique ? "Menu classique activé : toutes les entrées sont dans un seul menu." : "Windows 11 : les entrées des anciennes applis sont dans « Afficher plus d'options ».");
            var m7 = Maitre7z();
            // Un bloc par appli (Windows à la fin), puis les réglages du menu des applis (7-Zip, WinRAR…).
            var groupes = tout.Where(e => e.Nom != "Tout le menu 7-Zip").GroupBy(e => string.IsNullOrEmpty(e.Appli) ? "Autres" : e.Appli)
                              .OrderBy(g => g.Key == "Windows" ? 1 : 0).ThenBy(g => g.Key, StringComparer.CurrentCultureIgnoreCase).ToList();
            bool premier = true;
            foreach (var g in groupes)
            {
                var liste = g.OrderBy(e => string.IsNullOrEmpty(e.Parent) ? e.Nom : e.Parent + " " + e.Nom, StringComparer.CurrentCultureIgnoreCase).ToList();
                if (m7 != null && liste.Any(e => e.Type == "Option7z" || e.Parent == "7-Zip")) liste.Insert(0, m7);
                Ajouter(g.Key, liste, premier, classique, false);
                premier = false;
            }
            var reglages = entrees.Where(e => e.Reglage).ToList();
            if (reglages.Count > 0) Ajouter("Réglages du menu des applis", reglages, premier && groupes.Count == 0, classique, true);
            if (groupes.Count == 0)
                zoneApercu.Children.Insert(0, Cartes.NouvelEtat(Coul.Discret, "E8C1", "Aucune entrée ajoutée par une appli ici", "Le menu de cet endroit n'a que les entrées de Windows.").Cadre);
            AvantApres();
        }

        void Ajouter(string appli, List<EntreeMenu> liste, bool premier, bool classique, bool reglages)
        {
            var icone = Cartes.IconeImage(reglages ? null : liste.Select(e => e.Icone).FirstOrDefault(i => i != null), Couleur, 40, 22, reglages ? "E713" : "E8C1");
            int n = liste.Count, masques = liste.Count(e => e.Masque);
            // Les trois premières entrées, sans leurs points de suspension (« Ajouter à l'archive... »), puis « … » s'il y en a d'autres.
            var noms = liste.Where(e => e.Nom != "Tout le menu 7-Zip").Select(e => L.T(e.Nom).TrimEnd('.', '…', ' ')).ToList();
            string phrase = string.Join(", ", noms.Take(3).ToArray()) + (noms.Count > 3 ? "…" : "");
            // Nom de l'appli tel que Windows le donne ; noms des entrées déjà traduits.
            var bloc = Cartes.NouveauPliable(icone, "", null, Repli.Cle("Menu clic droit", appli));
            bloc.Titre.Text = reglages || appli == "Autres" ? L.T(appli) : appli;
            bloc.Phrase.Text = phrase;
            bloc.Phrase.Visibility = string.IsNullOrEmpty(phrase) ? Visibility.Collapsed : Visibility.Visible;
            bloc.Compte.Text = masques == 0 ? L.T(U.Pluriel(n, reglages ? "réglage" : "entrée affichée", reglages ? "réglages" : "entrées affichées"))
                                            : L.T(U.Pluriel(masques, reglages ? "éteint" : "masquée", reglages ? "éteints" : "masquées")) + "  ·  " + L.T(U.Pluriel(n, reglages ? "réglage" : "entrée", reglages ? "réglages" : "entrées"));
            if (masques > 0) bloc.Compte.Foreground = Coul.P(Couleur);
            // Captures d'écran : le premier bloc ouvert, pour montrer ses lignes.
            if (premier && BlocsTypes.EnCaptures) Repli.Mettre(bloc.Cle, false);
            foreach (var e in liste)
            {
                // Les noms écrits par Tweakium (7-Zip, WinRAR, réglages) sont traduits ; ceux lus dans Windows restent tels quels.
                string nom = L.T(e.Nom);
                bloc.Lignes.Children.Add(LigneEntree(e, reglages ? e.Appli + " : " + nom : nom, classique));
            }
            bloc.Maj();
            zoneApercu.Children.Add(bloc.Racine);
        }

        // Captures d'écran : ouvre aussi le bloc de cette appli (la page devient plus longue que l'avant / après).
        public void Deplier(string appli)
        {
            Repli.Mettre(Repli.Cle("Menu clic droit", appli), false);
            if (zoneApercu != null && entrees.Count > 0) Afficher(entrees);
        }

        // ----- Avant / après : le menu tel que Windows l'affiche, sans les réglages de Tweakium puis avec -----
        static UIElement LigneRendu(UIElement icone, string texte, string fin, int retrait)
        {
            var g = U.Grille("Auto", "*", "Auto");
            g.Margin = new Thickness(2 + 18 * retrait, 0, 4, 0);
            g.MinHeight = 26;
            var fe = icone as FrameworkElement;
            if (fe != null) { fe.Margin = new Thickness(8, 0, 10, 0); fe.VerticalAlignment = VerticalAlignment.Center; }
            var t = U.Texte(texte, "#F2F2F3", Police.Petit);
            t.VerticalAlignment = VerticalAlignment.Center;
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            t.TextWrapping = TextWrapping.NoWrap;
            t.ToolTip = texte;
            U.Cellule(g, icone, 0);
            U.Cellule(g, t, 1);
            if (!string.IsNullOrEmpty(fin))
            {
                var f = U.Texte(fin, "#BDBDBE", Police.Petit);
                f.Margin = new Thickness(6, 0, 6, 0);
                f.VerticalAlignment = VerticalAlignment.Center;
                U.Cellule(g, f, 2);
            }
            return g;
        }
        static Border CadreRendu(out StackPanel lignes)
        {
            var b = new Border();
            b.CornerRadius = new CornerRadius(8);
            b.Padding = new Thickness(0, 4, 0, 4);
            b.Margin = new Thickness(0, 0, 0, 8);
            b.Background = Coul.P("#2C2C2D");
            b.BorderBrush = Coul.P("#4A4A4B");
            b.BorderThickness = new Thickness(1);
            lignes = new StackPanel();
            b.Child = lignes;
            return b;
        }

        void EntreesRendu(Panel panneau, List<EntreeMenu> liste, Func<EntreeMenu, bool> vis)
        {
            var m7 = Maitre7z();
            bool sans7z = m7 != null && !vis(m7);
            var parents = new Dictionary<string, List<EntreeMenu>>();
            var ordreParents = new List<string>();
            foreach (var e in liste)
            {
                if (sans7z && (e.Type == "Option7z" || e.Parent == "7-Zip")) continue;
                if (!string.IsNullOrEmpty(e.Parent))
                {
                    if (!parents.ContainsKey(e.Parent)) { parents[e.Parent] = new List<EntreeMenu>(); ordreParents.Add(e.Parent); }
                    parents[e.Parent].Add(e);
                }
            }
            var faits = new HashSet<string>();
            foreach (var e in liste)
            {
                if (!string.IsNullOrEmpty(e.Parent) || e.Reglage || e.Nom == "Tout le menu 7-Zip") continue;
                if (sans7z && e.Type == "Option7z") continue;
                panneau.Children.Add(LigneRendu(IconeEntree(e), e.Nom, e.SousMenu || parents.ContainsKey(e.Nom) ? "›" : "", 0));
                if (parents.ContainsKey(e.Nom))
                {
                    foreach (var s in parents[e.Nom]) panneau.Children.Add(LigneRendu(IconeEntree(s), s.Nom, "", 1));
                    faits.Add(e.Nom);
                }
            }
            foreach (string p in ordreParents)
            {
                if (faits.Contains(p)) continue;
                panneau.Children.Add(LigneRendu(IconeEntree(parents[p][0]), p, "›", 0));
                foreach (var s in parents[p]) panneau.Children.Add(LigneRendu(IconeEntree(s), s.Nom, "", 1));
            }
        }

        UIElement ColonneRendu(string titre, string sous, List<EntreeMenu> tout, Func<EntreeMenu, bool> vis)
        {
            var sp = new StackPanel();
            sp.Width = 250;
            sp.Margin = new Thickness(0, 0, 14, 10);
            var tt = U.Texte(titre, Coul.Texte, Police.Nom);
            tt.FontWeight = FontWeights.SemiBold;
            sp.Children.Add(tt);
            sp.Children.Add(U.Texte(sous, Coul.Discret, Police.Petit, new Thickness(0, 2, 0, 8)));
            var visibles = tout.Where(vis).ToList();
            var bas = Base(tout);
            StackPanel lignes;
            var c = CadreRendu(out lignes);
            if (MenuCD.MenuClassique())
            {
                foreach (var l in bas) lignes.Children.Add(LigneRendu(U.Glyphe(l[0], 13, "#E0E0E1"), l[1], l.Length > 2 ? l[2] : "", 0));
                if (visibles.Count > 0) { Separateur(lignes); EntreesRendu(lignes, visibles, vis); }
                sp.Children.Add(c);
                return sp;
            }
            if (lieu == "Fichier" || lieu == "Dossier")
            {
                var haut = U.Pile(Orientation.Horizontal);
                haut.Margin = new Thickness(12, 5, 0, 5);
                foreach (string gl in new[] { "E8C6", "E8C8", "E8AC", "E72D", "E74D" }) { var x = U.Glyphe(gl, 14, "#E0E0E1"); x.Margin = new Thickness(0, 0, 18, 0); haut.Children.Add(x); }
                lignes.Children.Add(haut);
                Separateur(lignes);
            }
            foreach (var l in bas) lignes.Children.Add(LigneRendu(U.Glyphe(l[0], 13, "#E0E0E1"), l[1], l.Length > 2 ? l[2] : "", 0));
            var modernes = visibles.Where(e => e.Moderne).ToList();
            if (modernes.Count > 0) { Separateur(lignes); EntreesRendu(lignes, modernes, vis); }
            Separateur(lignes);
            lignes.Children.Add(LigneRendu(U.Glyphe("E712", 13, "#E0E0E1"), "Afficher plus d'options", "", 0));
            sp.Children.Add(c);
            sp.Children.Add(U.Texte("« Afficher plus d'options »", Coul.Discret, Police.Petit, new Thickness(2, 2, 0, 4)));
            StackPanel lignes2;
            var c2 = CadreRendu(out lignes2);
            var anciens = visibles.Where(e => !e.Moderne).ToList();
            if (anciens.Count > 0) EntreesRendu(lignes2, anciens, vis);
            else lignes2.Children.Add(LigneRendu(U.Glyphe("E946", 13, "#9E9E9F"), "Rien d'autre ici", "", 0));
            sp.Children.Add(c2);
            return sp;
        }

        void AvantApres()
        {
            if (zoneAvantApres == null) return;
            zoneAvantApres.Children.Clear();
            var tout = DuLieu(true);
            // « Avant » = sans ce que Tweakium a masqué (d'après son journal) ; « Après » = l'état choisi.
            var parTweakium = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (object x in MenuCD.LireJournal()) parTweakium.Add(J.S(x, "Type") + "|" + J.S(x, "Nom") + "|" + J.S(x, "Clsid"));
            Func<EntreeMenu, bool> visAvant = e => !e.Masque || parTweakium.Contains(e.CleJournal);
            Func<EntreeMenu, bool> visApres = e => !e.Masque;
            int ecart = tout.Count(visAvant) - tout.Count(visApres);
            zoneAvantApres.Children.Add(ColonneRendu("Avant", "Windows sans Tweakium", tout, visAvant));
            zoneAvantApres.Children.Add(ColonneRendu("Après", ecart > 0 ? "Avec tes choix : " + U.Pluriel(ecart, "entrée", "entrées") + " en moins" : "Avec tes choix", tout, visApres));
        }
    }
}
