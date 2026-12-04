// Tweakium : met ton profil, tes réglages d'installation et Tweakium lui-même DANS l'ISO de Windows.
// Le nouvel ISO (« …-Tweakium.iso », à côté de l'original, qui est gardé) contient en plus, à sa racine :
//   autounattend.xml : les réponses de l'étape 3 (compte local, sans TPM…) et les commandes qui recopient Tweakium ;
//   \Tweakium : Tweakium.exe, ton profil et le petit script des applis retirées (préparés par CleReglee.cs) ;
//   \$WinPEDriver$ : les pilotes réseau de ce PC, si l'option est cochée (Windows les installe pendant l'installation) ;
//   \sources\PID.txt : l'édition IoT Entreprise LTSC, quand l'ISO est un Entreprise LTSC et qu'elle est cochée.
// L'image de Windows (install.wim / install.esd) n'est pas modifiée. L'ISO est refait avec IMAPI2, fourni avec Windows :
// UDF comme les ISO de Microsoft, démarrage BIOS (etfsboot.com) et UEFI (efisys.bin) repris de l'ISO d'origine.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace Tweakium
{
    public static class IsoTweakium
    {
        static Func<Hashtable> optionsXml;
        static Func<string> compte;
        static Action<string> isoFait;
        static bool enCours;
        public static event Action EtatChange;   // début et fin de la préparation (sur le fil de la fenêtre)
        public static bool EnCours
        {
            get { return enCours; }
            set { enCours = value; U.SurUI(delegate { if (EtatChange != null) EtatChange(); }); }
        }
        public const string Titre = "ISO avec ton profil";
        // Clé générique publique de Microsoft (GVLK) de Windows IoT Entreprise LTSC. Dans sources\PID.txt, elle fait installer
        // l'édition IoT depuis un ISO Entreprise LTSC (même Windows, même version) ; elle n'active pas Windows.
        public const string CleIot = "KBN8V-HFGQ4-MGXVD-347P6-PDQGT";

        // Appelé une fois par la page Réinstallation : options de l'étape 3, nom du compte, ISO prêt pour la clé.
        public static void Brancher(FrameworkElement etape3, Func<Hashtable> options, Func<string> nomCompte, Action<string> fait)
        {
            optionsXml = options; compte = nomCompte; isoFait = fait;
            CleProfil.Etape3 = etape3;
            CleProfil.Appliquer();
        }

        // « Windows-11.iso » -> « Windows-11-Tweakium.iso » (un ISO déjà fait est refait sous le même nom).
        public static string Sortie(string iso)
        {
            string nom = Path.GetFileNameWithoutExtension(iso);
            if (nom.EndsWith("-Tweakium", StringComparison.OrdinalIgnoreCase)) nom = nom.Substring(0, nom.Length - 9);
            return Path.Combine(Path.GetDirectoryName(iso), nom + "-Tweakium.iso");
        }

        // Bouton « Créer l'ISO » de l'étape 3 : tout ce qui est coché part d'un coup dans un nouvel ISO.
        public static void Proposer(string iso)
        {
            if (string.IsNullOrEmpty(iso) || !File.Exists(iso))
            {
                U.Question("Aucun ISO : télécharge-le à l'étape 2, ou clique « Choisir un autre ISO ».", "Tweakium", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (EnCours) { Journal.Ecrire("Un ISO est déjà en préparation : suis-le dans le journal en bas.", "Attention"); return; }
            // Une clé en cours lit peut-être cet ISO : le refaire maintenant la casserait.
            if (Silencieux.EnCours(PageReinstallation.TitreCle))
            {
                U.Question("Une clé USB est en cours de création : attends qu'elle soit finie avant de refaire l'ISO.", "Tweakium", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (ContenuIso.LectureEnCours) { Journal.Ecrire("Lecture de l'ISO en cours : réessaie dans quelques secondes.", "Attention"); return; }
            var h = optionsXml != null ? optionsXml() : new Hashtable();
            string quoi = "";
            if (Etapes.O("TweakiumSurCle")) quoi += "\n    •  " + L.T("Tweakium et ton profil");
            if (Etapes.O("PiloteReseau")) quoi += "\n    •  " + L.T("les pilotes réseau de ce PC");
            if (h["EditionIot"] is bool && (bool)h["EditionIot"]) quoi += "\n    •  " + L.T("l'édition IoT Entreprise LTSC (sources\\PID.txt)");
            quoi += "\n    •  " + L.T("les réponses d'installation (autounattend.xml)");
            string msg = L.F("Créer « {0} » à côté de l'ISO d'origine, qui est gardé ?", Path.GetFileName(Sortie(iso))) + "\n\n" + L.T("Avec :") + quoi +
                         "\n\n" + L.T("Il faut autant de place libre que la taille de l'ISO. Quelques minutes : suis-le dans le journal en bas.");
            if (U.Question(msg, "Tweakium : créer l'ISO", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            Lancer(iso);
        }

        public static void Lancer(string iso)
        {
            string sortie = Sortie(iso);
            var h = optionsXml != null ? optionsXml() : new Hashtable();
            bool pilotes = Etapes.O("PiloteReseau");
            bool tweakium = Etapes.O("TweakiumSurCle");
            bool iot = h["EditionIot"] is bool && (bool)h["EditionIot"];
            if (Programme.Simulation)
            {
                U.Question("Mode simulation : aucun ISO n'est écrit.\n\nISO prévu : " + sortie + (tweakium ? "\n" + CleProfil.Resume() : "") + (pilotes ? "\nAvec les pilotes réseau de ce PC." : "") + (iot ? "\nÉdition IoT Entreprise LTSC (sources\\PID.txt)." : ""), "Tweakium", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            string dossier = CleReglee.Preparer(false, iot);
            if (tweakium && string.IsNullOrEmpty(dossier)) { Journal.Ecrire("Tweakium n'a pas pu être préparé : l'ISO n'est pas modifié.", "Erreur"); return; }
            EnCours = true;
            Moteur.Appeler("Save-XmlInstallation", Moteur.P("OptionsXml", h, "CompteSaisi", compte != null ? compte() : ""), delegate (List<object> r)
            {
                string xml = r.Count > 0 && r[r.Count - 1] != null ? r[r.Count - 1].ToString() : null;
                if (xml == null || !File.Exists(xml)) { EnCours = false; Journal.Ecrire("autounattend.xml n'a pas pu être écrit : l'ISO n'est pas modifié.", "Erreur"); return; }
                // Copie à part : créer une clé entre-temps réécrit autounattend.xml.
                string xmlIso = Path.Combine(Programme.Dossier, "autounattend-iso.xml");
                try { File.Copy(xml, xmlIso, true); }
                catch (Exception e) { EnCours = false; Journal.Ecrire("autounattend.xml : " + e.Message, "Erreur"); return; }
                string entete = "$iso = " + U.PSChaine(iso) + "\r\n$sortie = " + U.PSChaine(sortie) + "\r\n$xml = " + U.PSChaine(xmlIso) +
                                "\r\n$tweakium = " + U.PSChaine(dossier ?? "") + "\r\n$pilotes = $" + pilotes + "\r\n$editionIot = $" + iot + "\r\n$cleIot = " + U.PSChaine(CleIot) +
                                "\r\n$dernier = " + U.PSChaine(PageReinstallation.FichierDernierIso) + "\r\n";
                Silencieux.Lancer(Titre, entete + Code, null, null, delegate (int code)
                {
                    EnCours = false;
                    if (code == 0 && File.Exists(sortie))
                    {
                        Journal.Ecrire("ISO prêt : " + sortie + ". L'étape 4 le reprend pour la clé.", "OK");
                        if (isoFait != null) isoFait(sortie);
                    }
                    else if (code != -2) Journal.Ecrire("L'ISO n'a pas pu être refait (voir les lignes au-dessus). L'ISO d'origine n'a pas bougé.", "Erreur");
                });
            }, false);
        }

        // Vérifications de l'auto-test : le script se lit sans erreur, et IMAPI sait remplacer sources\PID.txt
        // (essai sur un mini dossier dans TEMP, effacé ensuite ; aucun ISO n'est écrit).
        public static IEnumerable<KeyValuePair<bool, string>> Verifications()
        {
            System.Management.Automation.Language.Token[] jetons;
            System.Management.Automation.Language.ParseError[] erreurs;
            System.Management.Automation.Language.Parser.ParseInput("$iso = 'a'\r\n" + Code, out jetons, out erreurs);
            yield return new KeyValuePair<bool, string>(erreurs.Length == 0, "ISO avec ton profil : script lisible" + (erreurs.Length > 0 ? " (" + erreurs[0].Message + ", ligne " + erreurs[0].Extent.StartLineNumber + ")" : ""));
            yield return new KeyValuePair<bool, string>(Sortie(@"C:\x\Win11_24H2.iso") == @"C:\x\Win11_24H2-Tweakium.iso" && Sortie(@"C:\x\Win11_24H2-Tweakium.iso") == @"C:\x\Win11_24H2-Tweakium.iso", "ISO avec ton profil : nom du nouvel ISO");
            string r = EssaiPid();
            yield return new KeyValuePair<bool, string>(r.StartsWith("OK", StringComparison.Ordinal), "ISO avec ton profil : sources\\PID.txt remplacé par IMAPI (" + r + ")");
        }

        // Mêmes appels IMAPI que Code (dossier sources, Remove, AddTree), dans un PowerShell sur un fil STA comme Silencieux.
        static string EssaiPid()
        {
            string r = "pas de réponse";
            var fil = new System.Threading.Thread(delegate ()
            {
                try
                {
                    var iss = System.Management.Automation.Runspaces.InitialSessionState.CreateDefault2();
                    iss.ExecutionPolicy = Microsoft.PowerShell.ExecutionPolicy.Bypass;
                    iss.ApartmentState = System.Threading.ApartmentState.STA;
                    iss.ThreadOptions = System.Management.Automation.Runspaces.PSThreadOptions.UseCurrentThread;
                    using (var rs = System.Management.Automation.Runspaces.RunspaceFactory.CreateRunspace(iss))
                    {
                        rs.Open();
                        using (var ps = System.Management.Automation.PowerShell.Create())
                        {
                            ps.Runspace = rs;
                            ps.AddScript(CodeEssaiPid);
                            foreach (var o in ps.Invoke()) if (o != null) r = o.ToString();
                        }
                    }
                }
                catch (Exception e) { r = "ERREUR " + e.Message; }
            });
            fil.SetApartmentState(System.Threading.ApartmentState.STA);
            fil.IsBackground = true;
            fil.Start();
            if (!fil.Join(TimeSpan.FromSeconds(60))) r = "ERREUR trop long";
            return r;
        }

        const string CodeEssaiPid = @"
$ErrorActionPreference = 'Stop'
$base = Join-Path $env:TEMP ('Tweakium\essai-pid-' + [guid]::NewGuid().ToString('N'))
$fsi = $null; $sources = $null; $res = $null
try {
    New-Item -ItemType Directory -Path (Join-Path $base 'iso\sources') -Force | Out-Null
    New-Item -ItemType Directory -Path (Join-Path $base 'pid') -Force | Out-Null
    [IO.File]::WriteAllText((Join-Path $base 'iso\sources\setup.txt'), 'x')
    [IO.File]::WriteAllText((Join-Path $base 'iso\sources\PID.txt'), ""[PID]`r`nValue=ANCIENNE`r`n"")
    [IO.File]::WriteAllText((Join-Path $base 'pid\PID.txt'), ""[PID]`r`nValue=NOUVELLE`r`n"", [Text.Encoding]::ASCII)
    $fsi = New-Object -ComObject IMAPI2FS.MsftFileSystemImage
    $fsi.FileSystemsToCreate = 4
    $fsi.Root.AddTree((Join-Path $base 'iso'), $false)
    $par = 'Item'
    try { $sources = $fsi.Root.Item('sources') } catch { }
    if (-not $sources) { $par = 'liste'; foreach ($x in $fsi.Root) { if ($x.Name -eq 'sources') { $sources = $x; break } } }
    if (-not $sources) { throw 'dossier sources introuvable' }
    if ($fsi.Exists('\sources\PID.txt') -eq 2) { $sources.Remove('PID.txt') }
    if ($fsi.Exists('\sources\PID.txt') -ne 0) { throw 'ancien PID.txt pas retiré' }
    $sources.AddTree((Join-Path $base 'pid'), $false)
    if ($fsi.Exists('\sources\PID.txt') -ne 2 -or $fsi.Exists('\sources\setup.txt') -ne 2) { throw 'PID.txt pas ajouté' }
    $res = $fsi.CreateResultImage()
    'OK, dossier par ' + $par + ', ' + $res.TotalBlocks + ' blocs'
} catch {
    'ERREUR ' + $_.Exception.Message
} finally {
    foreach ($x in @($res, $sources, $fsi)) { if ($x -is [System.__ComObject]) { try { [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($x) } catch { } } }
    $res = $null; $sources = $null; $fsi = $null
    [GC]::Collect(); [GC]::WaitForPendingFinalizers()
    Remove-Item -LiteralPath $base -Recurse -Force -ErrorAction SilentlyContinue
}
";

        // Lancé sans fenêtre (Silencieux) ; chaque Write-Host va dans le journal du bas.
        const string Code = @"
$ErrorActionPreference = 'Stop'
$monte = $false
$part = $sortie + '.part'
$ajouts = Join-Path $env:TEMP 'Tweakium\iso-ajouts'
$ajoutsPid = Join-Path $env:TEMP 'Tweakium\iso-pid'
try {
    if (-not (Test-Path -LiteralPath $iso)) { throw ""ISO introuvable : $iso"" }
    $taille = (Get-Item -LiteralPath $iso).Length
    $racine = [IO.Path]::GetPathRoot($sortie)
    $libre = (New-Object IO.DriveInfo($racine)).AvailableFreeSpace
    $besoin = $taille + 300MB
    if ($libre -lt $besoin) { throw ('Pas assez de place sur {0} : il faut environ {1} Go libres, il y en a {2}.' -f $racine, [Math]::Ceiling($besoin / 1GB), [Math]::Floor($libre / 1GB)) }

    Write-Host ""Ouverture de l'ISO..."" -ForegroundColor Cyan
    $img = Get-DiskImage -ImagePath $iso
    if (-not $img.Attached) { $img = Mount-DiskImage -ImagePath $iso -Access ReadOnly -PassThru; $monte = $true; Start-Sleep -Seconds 2 }
    $vol = $img | Get-Volume
    $lettre = [string]$vol.DriveLetter
    if (-not $lettre -or $lettre -eq [string][char]0) { throw ""L'ISO n'a pas reçu de lettre de lecteur."" }
    $src = $lettre + ':\'
    if (-not (Test-Path -LiteralPath ($src + 'sources\boot.wim'))) { throw ""Ce n'est pas un ISO d'installation de Windows (sources\boot.wim absent)."" }
    if (-not (Test-Path -LiteralPath ($src + 'efi\microsoft\boot\efisys.bin'))) { throw ""Fichier de démarrage UEFI absent de l'ISO (efi\microsoft\boot\efisys.bin)."" }

    # Ce qui est ajouté à la racine de l'ISO.
    foreach ($d in $ajouts, $ajoutsPid) { if (Test-Path -LiteralPath $d) { Remove-Item -LiteralPath $d -Recurse -Force } }
    New-Item -ItemType Directory -Path $ajouts -Force | Out-Null
    Copy-Item -LiteralPath $xml -Destination (Join-Path $ajouts 'autounattend.xml')
    if ($tweakium) {
        Copy-Item -LiteralPath $tweakium -Destination (Join-Path $ajouts 'Tweakium') -Recurse
        Write-Host 'Tweakium, ton profil et autounattend.xml : prêts.'
    } else { Write-Host 'autounattend.xml : prêt.' }
    # Édition IoT Entreprise LTSC depuis un ISO Entreprise LTSC : sources\PID.txt, avec la clé générique publique de Microsoft.
    # Elle choisit l'édition à l'installation, elle n'active pas Windows. Un PID.txt mis avant par Tweakium est retiré si on ne veut plus d'IoT.
    $pidActuel = $src + 'sources\PID.txt'
    $pidDeTweakium = (Test-Path -LiteralPath $pidActuel) -and ([IO.File]::ReadAllText($pidActuel) -match [regex]::Escape($cleIot))
    if ($editionIot) {
        New-Item -ItemType Directory -Path $ajoutsPid -Force | Out-Null
        [IO.File]::WriteAllText((Join-Path $ajoutsPid 'PID.txt'), ""[PID]`r`nValue=$cleIot`r`n"", [Text.Encoding]::ASCII)
        Write-Host 'Édition IoT Entreprise LTSC : choisie à l''installation (sources\PID.txt).'
    }
    if ($pilotes) {
        try {
            $infs = @(Get-CimInstance Win32_PnPSignedDriver -Filter ""DeviceClass='NET'"" | Where-Object { $_.InfName -like 'oem*.inf' } | ForEach-Object { $_.InfName } | Sort-Object -Unique)
            foreach ($inf in $infs) {
                $d = Join-Path (Join-Path $ajouts '$WinPEDriver$') ([IO.Path]::GetFileNameWithoutExtension($inf))
                New-Item -ItemType Directory -Path $d -Force | Out-Null
                pnputil.exe /export-driver $inf $d | Out-Null
            }
            if ($infs.Count -gt 1) { Write-Host ""$($infs.Count) pilotes réseau de ce PC ajoutés."" } elseif ($infs.Count) { Write-Host '1 pilote réseau de ce PC ajouté.' } else { Write-Host 'Aucun pilote réseau à ajouter : ceux de ce PC sont déjà dans Windows.' }
        } catch { Write-Host ('Pilotes réseau non ajoutés : ' + $_.Exception.Message) -ForegroundColor Yellow }
    }

    # Nouvel ISO : UDF seul (comme ceux de Microsoft, sans limite de 4 Go par fichier), démarrage BIOS puis UEFI.
    Write-Host ""Préparation du nouvel ISO..."" -ForegroundColor Cyan
    $fsi = New-Object -ComObject IMAPI2FS.MsftFileSystemImage
    $fsi.FileSystemsToCreate = 4
    $fsi.FreeMediaBlocks = 0
    $nomVol = [string]$vol.FileSystemLabel
    if (-not $nomVol) { $nomVol = 'WINSTALL' }
    try { $fsi.VolumeName = $nomVol } catch { $fsi.VolumeName = $nomVol.Substring(0, [Math]::Min(15, $nomVol.Length)) }
    $demarrage = @()
    foreach ($b in @(@{ F = 'boot\etfsboot.com'; P = 0 }, @{ F = 'efi\microsoft\boot\efisys.bin'; P = 0xEF })) {
        $f = $src + $b.F
        if (-not (Test-Path -LiteralPath $f)) { Write-Host ""$($b.F) absent : l'ISO ne démarrera pas en mode BIOS (ancien PC)."" -ForegroundColor Yellow; continue }
        $s = New-Object -ComObject ADODB.Stream
        $s.Open(); $s.Type = 1; $s.LoadFromFile($f)
        $o = New-Object -ComObject IMAPI2FS.BootOptions
        $o.AssignBootImage($s.psobject.BaseObject)
        $o.PlatformId = $b.P
        $o.Emulation = 0
        $o.Manufacturer = 'Microsoft'
        $demarrage += $o.psobject.BaseObject
    }
    $fsi.BootImageOptionsArray = $demarrage
    $fsi.Root.AddTree($src, $false)
    # ISO déjà refait par Tweakium : l'ancien profil est remplacé.
    foreach ($n in 'autounattend.xml', 'Tweakium', '$WinPEDriver$') {
        $t = $fsi.Exists('\' + $n)
        if ($t -eq 1) { $fsi.Root.RemoveTree($n) } elseif ($t -eq 2) { $fsi.Root.Remove($n) }
    }
    $fsi.Root.AddTree($ajouts, $false)
    if ($editionIot -or $pidDeTweakium) {
        $sources = $null
        try { $sources = $fsi.Root.Item('sources') } catch { }
        if (-not $sources) { foreach ($x in $fsi.Root) { if ($x.Name -eq 'sources') { $sources = $x; break } } }
        if (-not $sources) { throw ""Dossier sources introuvable dans le nouvel ISO."" }
        if ($fsi.Exists('\sources\PID.txt') -eq 2) { $sources.Remove('PID.txt') }
        if ($editionIot) {
            $sources.AddTree($ajoutsPid, $false)
            if ($fsi.Exists('\sources\PID.txt') -ne 2) { throw ""sources\PID.txt n'a pas pu être ajouté au nouvel ISO."" }
        }
    }
    $res = $fsi.CreateResultImage()
    $flux = $res.ImageStream
    $total = [long]$res.BlockSize * [long]$res.TotalBlocks

    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
public static class TweakiumFluxIso
{
    [DllImport(""shlwapi.dll"", CharSet = CharSet.Unicode)]
    static extern int SHCreateStreamOnFileEx(string fichier, uint mode, uint attributs, bool creer, IStream modele, out IStream flux);
    // Fichier ouvert en écriture (STGM_CREATE | STGM_WRITE), vu comme un flux COM.
    public static object Creer(string fichier)
    {
        IStream f;
        int hr = SHCreateStreamOnFileEx(fichier, 0x1001, 0x80, true, null, out f);
        if (hr != 0) Marshal.ThrowExceptionForHR(hr);
        return f;
    }
    public static void Copier(object source, object dest, long octets) { ((IStream)source).CopyTo((IStream)dest, octets, IntPtr.Zero, IntPtr.Zero); }
    public static void Fermer(object dest) { var d = (IStream)dest; d.Commit(0); Marshal.ReleaseComObject(d); }
}
'@
    Write-Host ('Écriture de {0} ({1} Go)...' -f (Split-Path $sortie -Leaf), [Math]::Round($total / 1GB, 1)) -ForegroundColor Cyan
    if (Test-Path -LiteralPath $part) { Remove-Item -LiteralPath $part -Force }
    $dest = [TweakiumFluxIso]::Creer($part)
    $fait = 0L; $palier = 0
    try {
        while ($fait -lt $total) {
            $n = [Math]::Min([long]64MB, $total - $fait)
            [TweakiumFluxIso]::Copier($flux, $dest, $n)
            $fait += $n
            $p = [int][Math]::Floor(100 * $fait / $total)
            if ($p -ge $palier + 10) { $palier = $p - ($p % 10); Write-Host ""  $palier %"" }
        }
    } finally { [TweakiumFluxIso]::Fermer($dest) }
    if ((Get-Item -LiteralPath $part).Length -ne $total) { throw ""Le nouvel ISO n'a pas la bonne taille."" }
    # Si on refait le même ISO, il ne doit plus être monté pour être remplacé (même s'il l'était déjà avant).
    if ($monte -or $sortie -eq $iso) { Dismount-DiskImage -ImagePath $iso | Out-Null; $monte = $false }
    if (Test-Path -LiteralPath $sortie) { Remove-Item -LiteralPath $sortie -Force }
    Move-Item -LiteralPath $part -Destination $sortie
    Set-Content -LiteralPath $dernier -Value $sortie -Encoding UTF8
    Write-Host ""ISO prêt : $sortie"" -ForegroundColor Green
    if ($sortie -ne $iso) { Write-Host ""L'ISO d'origine est gardé à côté : tu peux le supprimer si tu n'en as plus besoin."" }
} catch {
    Write-Host ('Erreur : ' + $_.Exception.Message) -ForegroundColor Red
    if (Test-Path -LiteralPath $part) { Remove-Item -LiteralPath $part -Force -ErrorAction SilentlyContinue }
    if ($monte) { Dismount-DiskImage -ImagePath $iso -ErrorAction SilentlyContinue | Out-Null; $monte = $false }
    exit 1
} finally {
    if ($monte) { Dismount-DiskImage -ImagePath $iso -ErrorAction SilentlyContinue | Out-Null }
    # IMAPI garde les fichiers ajoutés ouverts tant que ses objets vivent : libérés avant d'effacer le dossier.
    foreach ($x in @($flux, $res, $sources, $fsi)) { if ($x -is [System.__ComObject]) { try { [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($x) } catch { } } }
    $flux = $null; $res = $null; $sources = $null; $fsi = $null; $demarrage = $null; $o = $null; $s = $null
    [GC]::Collect(); [GC]::WaitForPendingFinalizers()
    foreach ($d in $ajouts, $ajoutsPid) { if (Test-Path -LiteralPath $d) { Remove-Item -LiteralPath $d -Recurse -Force -ErrorAction SilentlyContinue } }
}
";
    }
}
