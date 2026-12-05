// Tweakium : ce que contient un ISO de Windows (langues, éditions), lu en l'ouvrant quelques secondes en lecture seule.
// Sert à l'étape « Créer ton ISO » : dire dans quelle langue sera Windows, et proposer d'y ajouter la tienne
// (seulement pour Windows 11 24H2 et 25H2 : le pack de langues de Microsoft est fait pour eux, PackLangue.cs).
// L'ISO est ouvert sans lettre de lecteur (ScriptIso.CodeOuvrir) et refermé seulement si c'est cette lecture qui l'a
// ouvert. Pendant la lecture, la clé et l'ISO avec ton profil attendent (ils ouvrent le même fichier).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace Tweakium
{
    public class ContenuIso
    {
        public string Iso;
        public string[] Langues = new string[0];     // « fr-FR », « en-US »…
        public string[] Editions = new string[0];    // noms affichés par Windows (« Windows 11 Enterprise LTSC »)
        public string Version;                       // « 10.0.26100.1742 » (première édition)
        public bool Esd;                             // image install.esd (pas install.wim)
        public bool Decoupee;                        // image découpée (install.swm)
        public string Erreur;

        // Windows 11 24H2 (26100) ou 25H2 (26200) : le pack de langues de Microsoft leur convient. L'image n'est pas
        // modifiée (la langue est ajoutée pendant l'installation), donc une image découpée convient aussi.
        public bool LangueAjoutable
        {
            get
            {
                if (string.IsNullOrEmpty(Version)) return false;
                string[] v = Version.Split('.');
                return v.Length >= 3 && (v[2] == "26100" || v[2] == "26200");
            }
        }

        static readonly object verrou = new object();
        static readonly Dictionary<string, ContenuIso> cache = new Dictionary<string, ContenuIso>(StringComparer.OrdinalIgnoreCase);
        static int lectures;
        public static bool LectureEnCours { get { return lectures > 0; } }

        static string Signature(string iso)
        {
            try { var f = new FileInfo(iso); return f.FullName + "|" + f.Length + "|" + f.LastWriteTimeUtc.Ticks; } catch { return null; }
        }

        // Déjà lu (même fichier, même taille, même date) : renvoyé tout de suite, sinon null.
        public static ContenuIso Connu(string iso)
        {
            string s = Signature(iso);
            if (s == null) return null;
            lock (verrou) { ContenuIso c; return cache.TryGetValue(s, out c) ? c : null; }
        }

        // Lecture en arrière-plan ; fin(contenu) sur le fil de la fenêtre. À ne pas lancer pendant une clé ou un ISO en cours.
        public static void Lire(string iso, Action<ContenuIso> fin)
        {
            var connu = Connu(iso);
            if (connu != null) { if (fin != null) fin(connu); return; }
            string sig = Signature(iso);
            var c = new ContenuIso { Iso = iso };
            System.Threading.Interlocked.Increment(ref lectures);
            U.Fond(delegate
            {
                try { Lire(c); }
                catch (Exception e) { c.Erreur = e.Message; }
                finally { System.Threading.Interlocked.Decrement(ref lectures); }
                if (c.Erreur == null && sig != null) lock (verrou) cache[sig] = c;
            }, delegate { if (fin != null) fin(c); });
        }

        static void Lire(ContenuIso c)
        {
            var iss = System.Management.Automation.Runspaces.InitialSessionState.CreateDefault2();
            iss.ExecutionPolicy = Microsoft.PowerShell.ExecutionPolicy.Bypass;
            using (var rs = System.Management.Automation.Runspaces.RunspaceFactory.CreateRunspace(iss))
            {
                rs.Open();
                rs.SessionStateProxy.SetVariable("ProgressPreference", "SilentlyContinue");
                rs.SessionStateProxy.SetVariable("iso", c.Iso);
                using (var ps = System.Management.Automation.PowerShell.Create())
                {
                    ps.Runspace = rs;
                    ps.AddScript(ScriptIso.CodeOuvrir + Code);
                    var ar = ps.BeginInvoke();
                    // Un disque qui ne répond plus peut bloquer l'ouverture : on abandonne au bout d'une minute.
                    if (!ar.AsyncWaitHandle.WaitOne(TimeSpan.FromSeconds(60))) { try { ps.Stop(); } catch { } c.Erreur = L.T("lecture trop longue"); return; }
                    foreach (var o in ps.EndInvoke(ar))
                    {
                        string l = o == null ? "" : o.ToString();
                        int i = l.IndexOf('=');
                        if (i < 0) continue;
                        string[] v = l.Substring(i + 1).Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries);
                        switch (l.Substring(0, i))
                        {
                            case "LANGUES": c.Langues = v; break;
                            case "EDITIONS": c.Editions = v; break;
                            case "VERSION": c.Version = v.Length > 0 ? v[0] : null; break;
                            case "IMAGE": c.Esd = v.Length > 0 && v[0].EndsWith(".esd", StringComparison.OrdinalIgnoreCase); c.Decoupee = v.Length > 0 && v[0].EndsWith(".swm", StringComparison.OrdinalIgnoreCase); break;
                            case "ERREUR": c.Erreur = l.Substring(i + 1); break;
                        }
                    }
                }
            }
        }

        // Langue d'affichage de Windows sur ce PC (pas celle choisie pour Tweakium).
        [DllImport("kernel32.dll")]
        static extern ushort GetUserDefaultUILanguage();
        public static CultureInfo LangueDuPc
        {
            get
            {
                try { return new CultureInfo(GetUserDefaultUILanguage()); }
                catch { return CultureInfo.InstalledUICulture; }
            }
        }

        // Langue de la personne, pour proposer celle du futur Windows (page Réinstallation) : celle de l'affichage de Windows,
        // sauf quand Windows s'affiche en anglais avec des formats régionaux d'une autre langue (IoT LTSC n'existe qu'en
        // anglais, par exemple) : c'est alors la langue de ces formats. LangueDuPc reste la langue affichée.
        [DllImport("kernel32.dll")]
        static extern int GetUserDefaultLCID();
        public static CultureInfo LanguePersonne
        {
            get
            {
                var ui = LangueDuPc;
                try
                {
                    if (ui == null || ui.TwoLetterISOLanguageName == "en")
                    {
                        var region = new CultureInfo(GetUserDefaultLCID());
                        string l = region.TwoLetterISOLanguageName;
                        if (!region.IsNeutralCulture && l != "en" && l != "iv") return region;
                    }
                }
                catch { }
                return ui;
            }
        }

        // « fr-FR » -> « français (France) » : chaque langue dans sa propre langue, lisible par tous.
        public static string NomLangue(string code)
        {
            try { return new CultureInfo(code).NativeName; } catch { return code; }
        }

        // La langue de ce PC est-elle dans l'ISO ? (fr-FR suffit pour fr-FR ; fr-CA ne compte pas pour fr-FR.)
        public bool AUneLangue(CultureInfo c)
        {
            return c != null && Langues.Any(l => string.Equals(l, c.Name, StringComparison.OrdinalIgnoreCase));
        }

        const string Code = @"
$ErrorActionPreference = 'Stop'
$ouvert = $null
try {
    $ouvert = Open-TweakiumIso $iso 'lecture'
    $src = $ouvert.Racine + 'sources\'
    $langues = @()
    if (Test-Path -LiteralPath ($src + 'lang.ini')) {
        $dans = $false
        foreach ($ligne in [IO.File]::ReadAllLines($src + 'lang.ini')) {
            if ($ligne -match '^\s*\[(.+)\]') { $dans = $Matches[1].Trim() -eq 'Available UI Languages'; continue }
            if ($dans -and $ligne -match '^\s*([A-Za-z]{2,3}(-[A-Za-z0-9]+)+)\s*=') { $langues += $Matches[1] }
        }
    }
    $image = @('install.wim', 'install.esd', 'install.swm') | ForEach-Object { $src + $_ } | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    $noms = @(); $version = ''
    if ($image) {
        # Noms des éditions (dans l'ordre de leurs numéros) ; le détail, plus lent, seulement pour la première.
        $liste = @(Get-WindowsImage -ImagePath $image | Sort-Object ImageIndex)
        foreach ($e in $liste) { $noms += [string]$e.ImageName }
        if ($liste.Count) {
            $d = Get-WindowsImage -ImagePath $image -Index $liste[0].ImageIndex
            $version = [string]$d.Version
            if (-not $langues.Count) { $langues = @($d.Languages) }
        }
    }
    'LANGUES=' + (($langues | Select-Object -Unique) -join '|')
    'EDITIONS=' + ($noms -join '|')
    'VERSION=' + $version
    'IMAGE=' + $(if ($image) { [IO.Path]::GetFileName($image) } else { '' })
} catch {
    'ERREUR=' + $_.Exception.Message
} finally {
    Close-TweakiumIso $ouvert
}
";

        // Au démarrage : les ISO restés ouverts et l'exclusion Defender laissés par un travail interrompu (Tweakium fermé
        // pendant « Créer l'ISO », une clé ou une lecture) sont refermés et retirés (ScriptIso.CodeNettoyer). Rien à faire
        // (cas normal) : le dossier iso-ouvert n'existe pas ou est vide.
        public static void NettoyerAuDemarrage()
        {
            string b = Path.Combine(Programme.Dossier, "iso-ouvert");
            try { if ((!Directory.Exists(b) || !Directory.EnumerateFileSystemEntries(b).Any()) && !AncienTravailLangue()) return; } catch { return; }
            DateTime avant;
            try { avant = System.Diagnostics.Process.GetCurrentProcess().StartTime; } catch { avant = DateTime.Now; }
            U.Fond(delegate
            {
                var iss = System.Management.Automation.Runspaces.InitialSessionState.CreateDefault2();
                iss.ExecutionPolicy = Microsoft.PowerShell.ExecutionPolicy.Bypass;
                using (var rs = System.Management.Automation.Runspaces.RunspaceFactory.CreateRunspace(iss))
                {
                    rs.Open();
                    rs.SessionStateProxy.SetVariable("avant", avant);
                    using (var ps = System.Management.Automation.PowerShell.Create())
                    {
                        ps.Runspace = rs;
                        ps.AddScript(ScriptIso.CodeOuvrir + ScriptIso.CodeNettoyer);
                        foreach (var o in ps.Invoke()) Programme.Trace("Démarrage : " + o);
                    }
                }
            }, null);
        }

        // Dossier de travail de l'ancienne façon d'ajouter la langue (dans l'image de Windows, jusqu'au 4 décembre 2026) :
        // s'il reste, CodeNettoyer referme l'image laissée ouverte et l'efface.
        static bool AncienTravailLangue()
        {
            try
            {
                if (Directory.Exists(Path.Combine(Programme.Dossier, "langue-travail"))) return true;
                foreach (var d in DriveInfo.GetDrives())
                    if (d.DriveType == DriveType.Fixed && Directory.Exists(Path.Combine(d.RootDirectory.FullName, "Tweakium-langue"))) return true;
            }
            catch { }
            return false;
        }

        // Auto-test : le script se lit sans erreur.
        public static IEnumerable<KeyValuePair<bool, string>> Verifications()
        {
            System.Management.Automation.Language.Token[] jetons;
            System.Management.Automation.Language.ParseError[] erreurs;
            System.Management.Automation.Language.Parser.ParseInput(Code, out jetons, out erreurs);
            yield return new KeyValuePair<bool, string>(erreurs.Length == 0, "Contenu d'un ISO : script lisible" + (erreurs.Length > 0 ? " (" + erreurs[0].Message + ")" : ""));
            var c = new ContenuIso { Version = "10.0.26100.1742" };
            var d = new ContenuIso { Version = "10.0.19045.2965" };
            var e = new ContenuIso { Version = "10.0.26200.6584", Decoupee = true };
            yield return new KeyValuePair<bool, string>(c.LangueAjoutable && !d.LangueAjoutable && e.LangueAjoutable, "Contenu d'un ISO : langue ajoutable seulement à Windows 11 24H2 et 25H2 (image découpée comprise)");
        }
    }
}
