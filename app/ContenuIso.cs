// Tweakium : ce que contient un ISO de Windows (langues, éditions), lu en l'ouvrant quelques secondes en lecture seule.
// Sert à l'étape « Créer ton ISO » : dire dans quelle langue sera Windows, et proposer l'édition IoT quand l'ISO est
// un Entreprise LTSC (même Windows, choisi par sources\PID.txt).
// L'ISO n'est refermé que si c'est cette lecture qui l'a ouvert. Pendant la lecture, la clé et l'ISO avec ton profil
// attendent (ils ouvrent le même fichier).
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
        public string[] Ids = new string[0];         // EditionId (« EnterpriseS », « IoTEnterpriseS », « Professional »…)
        public string Erreur;

        // Entreprise LTSC sans IoT : l'édition IoT peut être choisie à l'installation (sources\PID.txt).
        public bool LtscSansIot { get { return Ids.Any(i => string.Equals(i, "EnterpriseS", StringComparison.OrdinalIgnoreCase)) && !Ids.Any(i => i.StartsWith("IoT", StringComparison.OrdinalIgnoreCase)); } }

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
                    ps.AddScript(Code);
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
                            case "IDS": c.Ids = v; break;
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
$monte = $false
try {
    if (-not (Get-DiskImage -ImagePath $iso).Attached) { [void](Mount-DiskImage -ImagePath $iso -Access ReadOnly); $monte = $true }
    $lettre = $null
    for ($i = 0; $i -lt 20 -and -not $lettre; $i++) {
        $l = @(Get-DiskImage -ImagePath $iso | Get-Volume -ErrorAction SilentlyContinue | ForEach-Object { [string]$_.DriveLetter } | Where-Object { $_ -match '^[A-Za-z]$' })
        if ($l.Count) { $lettre = $l[0] } else { Start-Sleep -Milliseconds 500 }
    }
    if (-not $lettre) { throw ""pas de lettre de lecteur"" }
    $src = $lettre + ':\sources\'
    $langues = @()
    if (Test-Path -LiteralPath ($src + 'lang.ini')) {
        $dans = $false
        foreach ($ligne in [IO.File]::ReadAllLines($src + 'lang.ini')) {
            if ($ligne -match '^\s*\[(.+)\]') { $dans = $Matches[1].Trim() -eq 'Available UI Languages'; continue }
            if ($dans -and $ligne -match '^\s*([A-Za-z]{2,3}(-[A-Za-z0-9]+)+)\s*=') { $langues += $Matches[1] }
        }
    }
    $image = @('install.wim', 'install.esd', 'install.swm') | ForEach-Object { $src + $_ } | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    $noms = @(); $ids = @()
    if ($image) {
        # Le détail de chaque édition est lent : lu seulement pour un ISO à peu d'éditions (les LTSC en ont 2 à 4).
        $liste = @(Get-WindowsImage -ImagePath $image)
        foreach ($e in $liste) {
            $noms += [string]$e.ImageName
            if ($liste.Count -gt 4 -and $langues.Count) { continue }
            $d = Get-WindowsImage -ImagePath $image -Index $e.ImageIndex
            if ($liste.Count -le 4) { $ids += [string]$d.EditionId }
            if (-not $langues.Count) { $langues = @($d.Languages) }
        }
    }
    'LANGUES=' + (($langues | Select-Object -Unique) -join '|')
    'EDITIONS=' + ($noms -join '|')
    'IDS=' + ($ids -join '|')
} catch {
    'ERREUR=' + $_.Exception.Message
} finally {
    if ($monte) { Dismount-DiskImage -ImagePath $iso -ErrorAction SilentlyContinue | Out-Null }
}
";

        // Auto-test : le script se lit sans erreur.
        public static IEnumerable<KeyValuePair<bool, string>> Verifications()
        {
            System.Management.Automation.Language.Token[] jetons;
            System.Management.Automation.Language.ParseError[] erreurs;
            System.Management.Automation.Language.Parser.ParseInput(Code, out jetons, out erreurs);
            yield return new KeyValuePair<bool, string>(erreurs.Length == 0, "Contenu d'un ISO : script lisible" + (erreurs.Length > 0 ? " (" + erreurs[0].Message + ")" : ""));
            var c = new ContenuIso { Ids = new[] { "EnterpriseS", "EnterpriseSN" } };
            var d = new ContenuIso { Ids = new[] { "IoTEnterpriseS" } };
            yield return new KeyValuePair<bool, string>(c.LtscSansIot && !d.LtscSansIot, "Contenu d'un ISO : Entreprise LTSC reconnu pour l'édition IoT");
        }
    }
}
