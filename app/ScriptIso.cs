// Tweakium : les scripts PowerShell de « Créer ton ISO » (page Réinstallation), à part pour pouvoir les essayer seuls
// (Test Tweakium sur GitHub charge ce fichier et PackLangue.cs, puis refait un vrai ISO avec une langue ajoutée).
// IsoTweakium.cs les lance dans Tweakium, chaque Write-Host allant dans le journal du bas.
// Variables attendues par Code : $iso, $sortie, $xml, $tweakium (dossier préparé par CleReglee, ou vide), $pilotes,
// $langue (« fr-FR », ou vide), $paquets (fichiers de la langue, PackLangue.cs), $edition (numéro de l'édition gardée),
// $sauvegarde (dossiers et fichiers de ta sauvegarde à remettre), $tailleSauvegarde (octets), $dernier.
namespace Tweakium
{
    public static class ScriptIso
    {
        // Nouvel ISO « …-Tweakium.iso » : l'original, plus autounattend.xml, \Tweakium (Tweakium, ton profil, ta
        // sauvegarde), \$WinPEDriver$ (pilotes réseau) et, si demandé, l'image de Windows avec ta langue.
        // IMAPI2, fourni avec Windows : UDF comme les ISO de Microsoft, démarrage BIOS et UEFI repris de l'original.
        public const string Code = @"
$ErrorActionPreference = 'Stop'
$monte = $false
$part = $sortie + '.part'
$ajouts = Join-Path $env:TEMP 'Tweakium\iso-ajouts'
$travail = $null
$sauvegarde = @($sauvegarde | Where-Object { $_ })
try {
    if (-not (Test-Path -LiteralPath $iso)) { throw ""ISO introuvable : $iso"" }
    $taille = (Get-Item -LiteralPath $iso).Length
    $racine = [IO.Path]::GetPathRoot($sortie)
    $libre = (New-Object IO.DriveInfo($racine)).AvailableFreeSpace
    $besoin = $taille + [long]$tailleSauvegarde + $(if ($langue) { 2GB } else { 300MB })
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
    if ($langue) {
        $image = @('install.wim', 'install.esd') | ForEach-Object { $src + 'sources\' + $_ } | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
        if (-not $image) { throw ""Image de Windows introuvable (sources\install.wim ou install.esd) : une image découpée (install.swm) ne peut pas recevoir de langue."" }
        # Dossier de travail : DISM y ouvre l'édition en entier (sa taille une fois installée), plus le nouvel install.wim.
        # Sur le disque du nouvel ISO s'il est en NTFS et assez grand, sinon dans ProgramData. Chemin sans espace pour DISM.
        $besoinTravail = [long](Get-WindowsImage -ImagePath $image -Index ([int]$edition)).ImageSize + (Get-Item -LiteralPath $image).Length + 2GB
        foreach ($d in @(($racine.TrimEnd('\') + '\Tweakium-langue'), (Join-Path $env:ProgramData 'Tweakium\langue-travail'))) {
            try {
                $r = [IO.Path]::GetPathRoot($d)
                $di = New-Object IO.DriveInfo($r)
                $place = $di.AvailableFreeSpace - $(if ($r -eq $racine) { $besoin } else { 0 })
                if ($di.DriveFormat -eq 'NTFS' -and $place -gt $besoinTravail -and $d -notmatch ' ') { $travail = $d; break }
            } catch { }
        }
        if (-not $travail) { throw ('Pas assez de place pour ajouter la langue : il faut environ {0} Go libres sur un disque NTFS pendant le travail (en plus de {1} Go pour le nouvel ISO).' -f [Math]::Ceiling($besoinTravail / 1GB), [Math]::Ceiling($besoin / 1GB)) }
    }

    # Ce qui est ajouté à la racine de l'ISO.
    if (Test-Path -LiteralPath $ajouts) { Remove-Item -LiteralPath $ajouts -Recurse -Force }
    New-Item -ItemType Directory -Path $ajouts -Force | Out-Null
    Copy-Item -LiteralPath $xml -Destination (Join-Path $ajouts 'autounattend.xml')
    if ($tweakium) {
        Copy-Item -LiteralPath $tweakium -Destination (Join-Path $ajouts 'Tweakium') -Recurse
        Write-Host 'Tweakium, ton profil et autounattend.xml : prêts.'
    } else { Write-Host 'autounattend.xml : prêt.' }
    # Ta sauvegarde : ses petits fichiers (liste des applis, profil…) sont copiés ici, ses dossiers sont ajoutés
    # tels quels dans \Tweakium\Sauvegarde du nouvel ISO (sans copie sur le disque). Remise à ta première session.
    if ($sauvegarde.Count) {
        if (-not $tweakium) { throw 'La sauvegarde a besoin de Tweakium dans l''ISO : c''est lui qui la remet à ta première session.' }
        New-Item -ItemType Directory -Path (Join-Path $ajouts 'Tweakium\Sauvegarde') -Force | Out-Null
        foreach ($x in $sauvegarde) {
            if (-not (Test-Path -LiteralPath $x)) { throw ""Élément de la sauvegarde introuvable : $x"" }
            if (-not (Test-Path -LiteralPath $x -PathType Container)) { Copy-Item -LiteralPath $x -Destination (Join-Path $ajouts 'Tweakium\Sauvegarde') }
        }
        Write-Host ('Ta sauvegarde : {0} élément(s), {1:N1} Go.' -f $sauvegarde.Count, ([long]$tailleSauvegarde / 1GB))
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

    # Ta langue dans l'image de Windows (fichiers de Microsoft déjà téléchargés par Tweakium dans $paquets).
    if ($langue) {
        Write-Host ""Ajout de $langue à Windows : 10 à 20 minutes selon le PC. Les écrans de l'installation restent dans la langue de l'ISO."" -ForegroundColor Cyan
        Add-TweakiumLangue -Image $image -Index ([int]$edition) -Langue $langue -Paquets $paquets -Travail $travail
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
    if ($sauvegarde.Count) {
        $dossierSauvegarde = $fsi.Root.Item('Tweakium').Item('Sauvegarde')
        foreach ($x in $sauvegarde) { if (Test-Path -LiteralPath $x -PathType Container) { $dossierSauvegarde.AddTree($x, $true) } }
    }
    if ($langue) {
        # L'image de Windows avec ta langue, et le lang.ini qui va avec, remplacent ceux de l'ISO d'origine.
        $sources = $null
        try { $sources = $fsi.Root.Item('sources') } catch { }
        if (-not $sources) { foreach ($x in $fsi.Root) { if ($x.Name -eq 'sources') { $sources = $x; break } } }
        if (-not $sources) { throw ""Dossier sources introuvable dans le nouvel ISO."" }
        foreach ($n in 'install.wim', 'install.esd', 'lang.ini') { if ($fsi.Exists('\sources\' + $n) -eq 2) { $sources.Remove($n) } }
        $sources.AddTree((Join-Path $travail 'sources'), $false)
        if ($fsi.Exists('\sources\install.wim') -ne 2 -or $fsi.Exists('\sources\lang.ini') -ne 2) { throw ""L'image de Windows avec ta langue n'a pas pu être mise dans le nouvel ISO."" }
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
    foreach ($x in @($flux, $res, $sources, $dossierSauvegarde, $fsi)) { if ($x -is [System.__ComObject]) { try { [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($x) } catch { } } }
    $flux = $null; $res = $null; $sources = $null; $dossierSauvegarde = $null; $fsi = $null; $demarrage = $null; $o = $null; $s = $null
    [GC]::Collect(); [GC]::WaitForPendingFinalizers()
    foreach ($d in @($ajouts, $travail)) { if ($d -and (Test-Path -LiteralPath $d)) { Remove-Item -LiteralPath $d -Recurse -Force -ErrorAction SilentlyContinue } }
}
";

        // Fonction Add-TweakiumLangue, utilisée par Code quand une langue est ajoutée.
        public const string CodeLangue = @"
# Ajoute une langue à une édition de Windows : l'édition est copiée seule dans un nouvel install.wim, qui reçoit le pack
# de langue, ses fonctionnalités et la langue des fonctionnalités déjà présentes ; la langue devient celle par défaut et
# lang.ini est refait. Résultat : $Travail\sources\install.wim et $Travail\sources\lang.ini.
function Add-TweakiumLangue([string]$Image, [int]$Index, [string]$Langue, [string]$Paquets, [string]$Travail) {
    $ProgressPreference = 'SilentlyContinue'
    $montage = Join-Path $Travail 'montage'
    $sources = Join-Path $Travail 'sources'
    $wim = Join-Path $sources 'install.wim'
    $satellites = Join-Path $Travail 'satellites'
    # Un montage resté d'un essai interrompu (Tweakium fermé pendant le travail) est abandonné.
    $cible = [IO.Path]::GetFullPath($montage).TrimEnd('\')
    foreach ($m in @(Get-WindowsImage -Mounted -ErrorAction SilentlyContinue)) {
        if ($m.Path -and [IO.Path]::GetFullPath($m.Path).TrimEnd('\') -eq $cible) { Dismount-WindowsImage -Path $m.Path -Discard -ErrorAction SilentlyContinue | Out-Null }
    }
    if (Test-Path -LiteralPath $Travail) { Remove-Item -LiteralPath $Travail -Recurse -Force }
    New-Item -ItemType Directory -Path $montage, $sources, $satellites -Force | Out-Null

    # Seulement des fichiers de Microsoft : chaque .cab doit porter une signature valide de Microsoft.
    $cabs = @(Get-ChildItem -LiteralPath $Paquets -Filter '*.cab' | Where-Object { -not $_.PSIsContainer })
    foreach ($c in $cabs) {
        $s = Get-AuthenticodeSignature -LiteralPath $c.FullName
        if ($s.Status -ne 'Valid' -or [string]$s.SignerCertificate.Subject -notmatch 'O=Microsoft Corporation') { throw ""$($c.Name) n'est pas signé par Microsoft ($($s.Status)) : rien n'est ajouté."" }
    }
    $lp = @($cabs | Where-Object { $_.Name -like 'Microsoft-Windows-Client-Language-Pack_*' })
    if (-not $lp.Count) { throw ""Pack de langue $Langue absent de $Paquets."" }
    # « Basic » d'abord (les autres en dépendent), la synthèse vocale avant la reconnaissance vocale.
    $ordre = 'basic', 'fonts', 'handwriting', 'ocr', 'texttospeech', 'speech'
    $fonctions = @($cabs | Where-Object { $_.Name -like 'Microsoft-Windows-LanguageFeatures-*' } | Sort-Object { $n = $_.Name.Split('-')[3].ToLowerInvariant(); $i = [array]::IndexOf($ordre, $n); if ($i -lt 0) { 9 } else { $i } }, Name)
    $autres = @($cabs | Where-Object { $_.Name -notlike 'Microsoft-Windows-Client-Language-Pack_*' -and $_.Name -notlike 'Microsoft-Windows-LanguageFeatures-*' })

    Write-Host ""Copie de l'édition choisie dans un nouvel install.wim (quelques minutes)..."" -ForegroundColor Cyan
    Export-WindowsImage -SourceImagePath $Image -SourceIndex $Index -DestinationImagePath $wim -CompressionType Maximum | Out-Null
    $monte = $false
    try {
        Write-Host ""Ouverture de l'image de Windows..."" -ForegroundColor Cyan
        Mount-WindowsImage -ImagePath $wim -Index 1 -Path $montage | Out-Null
        $monte = $true
        Write-Host ""Pack de langue $Langue (quelques minutes)..."" -ForegroundColor Cyan
        Add-WindowsPackage -Path $montage -PackagePath $lp[0].FullName | Out-Null
        foreach ($f in $fonctions) {
            Write-Host ('  ' + $f.Name.Split('-')[3])
            Add-WindowsPackage -Path $montage -PackagePath $f.FullName | Out-Null
        }
        # Satellites : la langue des fonctionnalités déjà dans cette édition (Bloc-notes, Paint, Lecteur Windows Media…).
        $installes = @(Get-WindowsPackage -Path $montage | ForEach-Object { [string]$_.PackageName })
        $n = 0
        foreach ($c in $autres) {
            $p = $c.Name.Split('~')
            if ($p.Count -lt 4) { continue }
            $prefixe = ($p[0..2] -join '~') + '~~'
            if (@($installes | Where-Object { $_.StartsWith($prefixe, [StringComparison]::OrdinalIgnoreCase) }).Count) {
                Copy-Item -LiteralPath $c.FullName -Destination $satellites
                $n++
            }
        }
        if ($n) {
            Write-Host ""$n fonctionnalités de Windows en $Langue..."" -ForegroundColor Cyan
            Add-WindowsPackage -Path $montage -PackagePath $satellites | Out-Null
        }
        Write-Host ""$Langue par défaut..."" -ForegroundColor Cyan
        $r = @(& dism.exe /English ""/Image:$montage"" ""/Set-AllIntl:$Langue"")
        if ($LASTEXITCODE -ne 0) { throw ""DISM /Set-AllIntl : code $LASTEXITCODE. "" + (($r | Select-Object -Last 3) -join ' ') }
        $r = @(& dism.exe /English ""/Image:$montage"" /Gen-LangINI ""/Distribution:$Travail"")
        if ($LASTEXITCODE -ne 0) { throw ""DISM /Gen-LangINI : code $LASTEXITCODE. "" + (($r | Select-Object -Last 3) -join ' ') }
        Write-Host ""Enregistrement de l'image (quelques minutes)..."" -ForegroundColor Cyan
        Dismount-WindowsImage -Path $montage -Save | Out-Null
        $monte = $false
    } finally {
        if ($monte) { Dismount-WindowsImage -Path $montage -Discard -ErrorAction SilentlyContinue | Out-Null }
    }
    Remove-Item -LiteralPath $montage, $satellites -Recurse -Force -ErrorAction SilentlyContinue
    $info = Get-WindowsImage -ImagePath $wim -Index 1
    $langues = @($info.Languages)
    if ($langues -notcontains $Langue) { throw ""$Langue n'apparaît pas dans la nouvelle image de Windows."" }
    if (-not (Test-Path -LiteralPath (Join-Path $sources 'lang.ini'))) { throw ""sources\lang.ini n'a pas été refait."" }
    Write-Host (""Langues de Windows : "" + ($langues -join ', ') + "" (par défaut : "" + $langues[[int]$info.DefaultLanguageIndex] + "")."") -ForegroundColor Green
}
";

        // Auto-test : IMAPI sait remplacer sources\install.wim et lang.ini, et ajouter un dossier de sauvegarde
        // (mini dossier dans TEMP, effacé ensuite ; aucun ISO n'est écrit).
        public const string CodeEssai = @"
$ErrorActionPreference = 'Stop'
$base = Join-Path $env:TEMP ('Tweakium\essai-iso-' + [guid]::NewGuid().ToString('N'))
$fsi = $null; $sources = $null; $dossier = $null; $res = $null
try {
    foreach ($d in 'iso\sources', 'iso\Tweakium\Sauvegarde', 'nouveau', 'sauvegarde\Documents\Documents') { New-Item -ItemType Directory -Path (Join-Path $base $d) -Force | Out-Null }
    foreach ($f in 'iso\sources\install.wim', 'iso\sources\lang.ini', 'iso\sources\setup.txt', 'nouveau\install.wim', 'nouveau\lang.ini', 'sauvegarde\Documents\Documents\a.txt') { [IO.File]::WriteAllText((Join-Path $base $f), $f) }
    $fsi = New-Object -ComObject IMAPI2FS.MsftFileSystemImage
    $fsi.FileSystemsToCreate = 4
    $fsi.Root.AddTree((Join-Path $base 'iso'), $false)
    $sources = $fsi.Root.Item('sources')
    foreach ($n in 'install.wim', 'lang.ini') { $sources.Remove($n) }
    if ($fsi.Exists('\sources\install.wim') -ne 0) { throw 'ancien install.wim pas retiré' }
    $sources.AddTree((Join-Path $base 'nouveau'), $false)
    if ($fsi.Exists('\sources\install.wim') -ne 2 -or $fsi.Exists('\sources\lang.ini') -ne 2 -or $fsi.Exists('\sources\setup.txt') -ne 2) { throw 'install.wim ou lang.ini pas remplacé' }
    $dossier = $fsi.Root.Item('Tweakium').Item('Sauvegarde')
    $dossier.AddTree((Join-Path $base 'sauvegarde\Documents'), $true)
    if ($fsi.Exists('\Tweakium\Sauvegarde\Documents\Documents\a.txt') -ne 2) { throw 'dossier de la sauvegarde pas ajouté' }
    $res = $fsi.CreateResultImage()
    'OK, ' + $res.TotalBlocks + ' blocs'
} catch {
    'ERREUR ' + $_.Exception.Message
} finally {
    foreach ($x in @($res, $dossier, $sources, $fsi)) { if ($x -is [System.__ComObject]) { try { [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($x) } catch { } } }
    $res = $null; $dossier = $null; $sources = $null; $fsi = $null
    [GC]::Collect(); [GC]::WaitForPendingFinalizers()
    Remove-Item -LiteralPath $base -Recurse -Force -ErrorAction SilentlyContinue
}
";
    }
}
