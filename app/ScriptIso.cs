// Tweakium : les scripts PowerShell de « Créer ton ISO » (page Réinstallation), à part pour pouvoir les essayer seuls
// (Test Tweakium sur GitHub charge ce fichier et PackLangue.cs, refait un vrai ISO avec une langue, puis installe
// Windows depuis lui dans une machine virtuelle).
// IsoTweakium.cs les lance dans Tweakium, chaque Write-Host allant dans le journal du bas.
// Variables attendues par Code : $iso, $sortie, $xml, $tweakium (dossier préparé par CleReglee, ou vide), $pilotes,
// $langue (« fr-FR », ou vide), $paquets (fichiers de la langue, PackLangue.cs), $codeLangue (CodeLangue, avec une langue),
// $sauvegarde (dossiers et fichiers de ta sauvegarde à remettre), $tailleSauvegarde (octets), $dernier.
namespace Tweakium
{
    public static class ScriptIso
    {
        // Nouvel ISO « …-Tweakium.iso » : l'original, plus autounattend.xml, \Tweakium (Tweakium, ton profil, ta
        // sauvegarde), \$WinPEDriver$ (pilotes réseau) et, si demandé, \Tweakium\langue (ta langue, ajoutée par
        // l'installation de Windows). L'image de Windows (install.wim) n'est pas modifiée.
        // IMAPI2, fourni avec Windows : UDF comme les ISO de Microsoft, démarrage BIOS et UEFI repris de l'original.
        public const string Code = @"
$ErrorActionPreference = 'Stop'
$ouvert = $null
$part = $sortie + '.part'
$ajouts = Join-Path $env:TEMP 'Tweakium\iso-ajouts'
$sauvegarde = @($sauvegarde | Where-Object { $_ })
$dossiers = @()
try {
    if (-not (Test-Path -LiteralPath $iso)) { throw ""ISO introuvable : $iso"" }
    $taille = (Get-Item -LiteralPath $iso).Length
    $racine = [IO.Path]::GetPathRoot($sortie)
    $libre = (New-Object IO.DriveInfo($racine)).AvailableFreeSpace
    $besoin = $taille + [long]$tailleSauvegarde + $(if ($langue) { 500MB } else { 300MB })
    if ($libre -lt $besoin) { throw ('Pas assez de place sur {0} : il faut environ {1} Go libres, il y en a {2}.' -f $racine, [Math]::Ceiling($besoin / 1GB), [Math]::Floor($libre / 1GB)) }

    # Sans lettre de lecteur : l'ISO n'apparaît pas dans « Ce PC » pendant le travail (Open-TweakiumIso, CodeOuvrir).
    # Write-Progress : la barre de progression de Tweakium (étape, puis pourcentage et octets pendant l'écriture).
    Write-Progress -Activity 'Créer ton ISO' -Status 'Ouverture de l''ISO'
    Write-Host ""Ouverture de l'ISO..."" -ForegroundColor Cyan
    $ouvert = Open-TweakiumIso $iso 'source'
    $vol = $ouvert.Volume
    $src = $ouvert.Racine
    if (-not (Test-Path -LiteralPath ($src + 'sources\boot.wim'))) { throw ""Ce n'est pas un ISO d'installation de Windows (sources\boot.wim absent)."" }
    if (-not (Test-Path -LiteralPath ($src + 'efi\microsoft\boot\efisys.bin'))) { throw ""Fichier de démarrage UEFI absent de l'ISO (efi\microsoft\boot\efisys.bin)."" }
    # Ta langue : les fichiers de Microsoft déjà téléchargés par Tweakium (PackLangue.cs) dans $paquets.
    if ($langue) {
        if (-not $codeLangue) { throw 'Script d''ajout de la langue absent.' }
        $cabs = @(Get-ChildItem -LiteralPath $paquets -Filter '*.cab' -File -ErrorAction SilentlyContinue)
        if (-not @($cabs | Where-Object { $_.Name -like 'Microsoft-Windows-Client-Language-Pack_*' }).Count) { throw ""Pack de langue $langue absent de $paquets."" }
    }

    # Ce qui est ajouté à la racine de l'ISO.
    if (Test-Path -LiteralPath $ajouts) { Remove-Item -LiteralPath $ajouts -Recurse -Force }
    New-Item -ItemType Directory -Path $ajouts -Force | Out-Null
    Copy-Item -LiteralPath $xml -Destination (Join-Path $ajouts 'autounattend.xml')
    if ($tweakium) {
        Copy-Item -LiteralPath $tweakium -Destination (Join-Path $ajouts 'Tweakium') -Recurse
        Write-Host 'Tweakium, ton profil et autounattend.xml : prêts.'
    } else { Write-Host 'autounattend.xml : prêt.' }
    # Ta sauvegarde (seulement si tu as demandé de la copier dans l'ISO ; sinon elle reste sur son disque) : ses petits
    # fichiers (liste des applis, profil…) sont copiés ici, ses dossiers sont ajoutés tels quels dans \Tweakium\Sauvegarde
    # du nouvel ISO (sans copie sur le disque). Remise à ta première session.
    if ($sauvegarde.Count) {
        if (-not $tweakium) { throw 'La sauvegarde a besoin de Tweakium dans l''ISO : c''est lui qui la remet à ta première session.' }
        New-Item -ItemType Directory -Path (Join-Path $ajouts 'Tweakium\Sauvegarde') -Force | Out-Null
        foreach ($x in $sauvegarde) {
            if (-not (Test-Path -LiteralPath $x)) { throw ""Élément de la sauvegarde introuvable : $x"" }
            if (-not (Test-Path -LiteralPath $x -PathType Container)) { Copy-Item -LiteralPath $x -Destination (Join-Path $ajouts 'Tweakium\Sauvegarde') }
        }
        Write-Host ('Ta sauvegarde : {0} élément(s), {1:N1} Go.' -f $sauvegarde.Count, ([long]$tailleSauvegarde / 1GB))
        # Chemins trop longs (souvent dans un projet avec node_modules) : l'ISO et la copie pendant l'installation de Windows
        # s'arrêtent au-delà de 260 caractères. Un dossier qui en a reste sur ton disque de sauvegarde au lieu de faire
        # échouer l'ISO. Liste faite par robocopy, qui lit les chemins longs (une ligne par fichier).
        $liste = Join-Path $env:ProgramData 'Tweakium\liste-sauvegarde.txt'
        Write-Progress -Activity 'Créer ton ISO' -Status 'Lecture de ta sauvegarde'
        foreach ($x in @($sauvegarde | Where-Object { Test-Path -LiteralPath $_ -PathType Container })) {
            $nom = Split-Path $x -Leaf
            Remove-Item -LiteralPath $liste -Force -ErrorAction SilentlyContinue
            & robocopy.exe $x (Join-Path $env:ProgramData 'Tweakium\nulle-part') /L /E /XJ /FP /NC /NS /NDL /NJH /NJS /R:0 /W:0 ""/UNILOG:$liste"" | Out-Null
            $plus = ('C:\ProgramData\Tweakium\Cle\Sauvegarde\' + $nom).Length - $x.TrimEnd('\').Length
            $longs = 0
            if (Test-Path -LiteralPath $liste) {
                foreach ($l in [IO.File]::ReadLines($liste)) { $f = $l.Trim(); if ($f.Length -ge 250 -or $f.Length + $plus -ge 250) { $longs++ } }
                Remove-Item -LiteralPath $liste -Force -ErrorAction SilentlyContinue
            }
            if ($longs) { Write-Host (""« {0} » reste sur ton disque de sauvegarde : {1} fichier(s) aux chemins trop longs pour l'ISO. Remets-le avec la page Après réinstallation."" -f $nom, $longs) -ForegroundColor Yellow }
            else { $dossiers += $x }
        }
    }
    if ($pilotes) {
        Write-Progress -Activity 'Créer ton ISO' -Status 'Pilotes réseau de ce PC'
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

    # Ta langue : ses fichiers vont dans \Tweakium\langue avec le script qui les ajoute à Windows pendant son
    # installation (autounattend.xml le lance, CodeLangue). L'image de Windows n'est ni ouverte ni réenregistrée ici :
    # c'est ce qui rendait « Créer l'ISO » long (plusieurs minutes de DISM).
    if ($langue) {
        Write-Progress -Activity 'Créer ton ISO' -Status 'Fichiers de ta langue'
        $dl = Join-Path $ajouts 'Tweakium\langue'
        New-Item -ItemType Directory -Path $dl -Force | Out-Null
        $octets = 0L
        foreach ($c in $cabs) {
            $s = Get-AuthenticodeSignature -LiteralPath $c.FullName
            if ($s.Status -ne 'Valid' -or [string]$s.SignerCertificate.Subject -notmatch 'O=Microsoft Corporation') { throw ""$($c.Name) n'est pas signé par Microsoft ($($s.Status)) : rien n'est ajouté."" }
            Copy-Item -LiteralPath $c.FullName -Destination $dl
            $octets += $c.Length
        }
        [IO.File]::WriteAllText((Join-Path $dl 'langue.txt'), $langue)
        [IO.File]::WriteAllText((Join-Path $dl 'ajouter-langue.ps1'), $codeLangue, (New-Object Text.UTF8Encoding($true)))
        Write-Host (""{0} : {1} fichiers de Microsoft ({2} Mo). Windows les ajoute pendant son installation (environ 2 minutes de plus)."" -f $langue, $cabs.Count, [Math]::Round($octets / 1MB))
    }

    # Nouvel ISO : UDF seul (comme ceux de Microsoft, sans limite de 4 Go par fichier), démarrage BIOS puis UEFI.
    Write-Progress -Activity 'Créer ton ISO' -Status 'Préparation du nouvel ISO'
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
        # Un dossier qui ne passe pas (fichier disparu, nom refusé…) reste sur ton disque de sauvegarde : l'ISO se fait quand même.
        foreach ($x in $dossiers) {
            try { $dossierSauvegarde.AddTree($x, $true) }
            catch {
                $nom = Split-Path $x -Leaf
                try { if ($fsi.Exists('\Tweakium\Sauvegarde\' + $nom) -eq 1) { $dossierSauvegarde.RemoveTree($nom) } } catch { }
                Write-Host (""« {0} » reste sur ton disque de sauvegarde ({1}). Remets-le avec la page Après réinstallation."" -f $nom, $_.Exception.Message.Trim()) -ForegroundColor Yellow
            }
        }
    }
    $res = $fsi.CreateResultImage()
    $flux = $res.ImageStream
    $total = [long]$res.BlockSize * [long]$res.TotalBlocks

    # Flux d'écriture de l'ISO : la classe est dans Tweakium.exe (ScriptIso.cs), rien n'est compilé pendant le travail
    # (Add-Type lance le compilateur C# et écrit une DLL dans le dossier temporaire, ce que surveillent les antivirus).
    # Hors du .exe (essais qui chargent ce script tel quel) : compilée ici.
    if (-not ('TweakiumFluxIso' -as [type])) { Add-Type -TypeDefinition @'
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
'@ }
    Write-Host ('Écriture de {0} ({1} Go)...' -f (Split-Path $sortie -Leaf), [Math]::Round($total / 1GB, 1)) -ForegroundColor Cyan
    if (Test-Path -LiteralPath $part) { Remove-Item -LiteralPath $part -Force }
    $dest = [TweakiumFluxIso]::Creer($part)
    $fait = 0L; $palier = 0
    $etape = 'Écriture de ' + (Split-Path $sortie -Leaf)
    $chrono = [Diagnostics.Stopwatch]::StartNew()
    try {
        while ($fait -lt $total) {
            $n = [Math]::Min([long]16MB, $total - $fait)
            [TweakiumFluxIso]::Copier($flux, $dest, $n)
            $fait += $n
            $p = [int][Math]::Floor(100 * $fait / $total)
            if ($chrono.ElapsedMilliseconds -ge 200 -or $fait -ge $total) { $chrono.Restart(); Write-Progress -Activity 'Créer ton ISO' -Status $etape -PercentComplete $p -CurrentOperation ('{0}/{1}' -f $fait, $total) }
            if ($p -ge $palier + 10) { $palier = $p - ($p % 10); Write-Host ""  $palier %"" }
        }
    } finally { [TweakiumFluxIso]::Fermer($dest) }
    Write-Progress -Activity 'Créer ton ISO' -Status 'Vérification et rangement du nouvel ISO'
    if ((Get-Item -LiteralPath $part).Length -ne $total) { throw ""Le nouvel ISO n'a pas la bonne taille."" }
    Close-TweakiumIso $ouvert; $ouvert = $null
    # L'ISO à remplacer ne doit plus être ouvert (même par un double-clic dans l'Explorateur, ou si c'est l'ISO de départ).
    if (Test-Path -LiteralPath $sortie) {
        if ((Get-DiskImage -ImagePath $sortie).Attached) { Dismount-DiskImage -ImagePath $sortie | Out-Null }
        Remove-Item -LiteralPath $sortie -Force
    }
    Move-Item -LiteralPath $part -Destination $sortie
    Set-Content -LiteralPath $dernier -Value $sortie -Encoding UTF8
    Write-Host ""ISO prêt : $sortie"" -ForegroundColor Green
    if ($sortie -ne $iso) { Write-Host ""L'ISO d'origine est gardé à côté : tu peux le supprimer si tu n'en as plus besoin."" }
} catch {
    Write-Host ('Erreur : ' + $_.Exception.Message) -ForegroundColor Red
    if (Test-Path -LiteralPath $part) { Remove-Item -LiteralPath $part -Force -ErrorAction SilentlyContinue }
    Close-TweakiumIso $ouvert; $ouvert = $null
    exit 1
} finally {
    Close-TweakiumIso $ouvert
    # IMAPI garde les fichiers ajoutés ouverts tant que ses objets vivent : libérés avant d'effacer le dossier.
    foreach ($x in @($flux, $res, $dossierSauvegarde, $fsi)) { if ($x -is [System.__ComObject]) { try { [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($x) } catch { } } }
    $flux = $null; $res = $null; $dossierSauvegarde = $null; $fsi = $null; $demarrage = $null; $o = $null; $s = $null
    [GC]::Collect(); [GC]::WaitForPendingFinalizers()
    foreach ($d in @($ajouts)) { if ($d -and (Test-Path -LiteralPath $d)) { Remove-Item -LiteralPath $d -Recurse -Force -ErrorAction SilentlyContinue } }
}
";

        // Ouvrir un ISO sans lettre de lecteur (Open-TweakiumIso) et le refermer (Close-TweakiumIso) : il n'apparaît pas dans
        // « Ce PC » pendant le travail. Son volume est relié à un dossier vide, ProgramData\Tweakium\iso-ouvert\<nom> (point de
        // montage NTFS, mountvol), retiré à la fin. Une note <nom>.txt garde le chemin d'un ISO ouvert par Tweakium : si
        // Tweakium est fermé en plein travail, il est refermé à la prochaine ouverture ou au démarrage suivant (CodeNettoyer).
        // Utilisé par Code, ContenuIso et la clé USB (le moteur en a une copie dans engine\Tweakium.ps1, $Script:CodeCle).
        public const string CodeOuvrir = @"
function Open-TweakiumIso([string]$Chemin, [string]$Nom) {
    $base = Join-Path $env:ProgramData 'Tweakium\iso-ouvert'
    $o = @{ Iso = $Chemin; Monte = $false; Dossier = (Join-Path $base $Nom); Note = (Join-Path $base ($Nom + '.txt')); Volume = $null; Racine = $null }
    # Reste d'une fois où Tweakium a été fermé en plein travail : refermé d'abord.
    if (Test-Path -LiteralPath $o.Note) {
        $avant = ([IO.File]::ReadAllText($o.Note)).Trim()
        Close-TweakiumIso @{ Iso = $avant; Monte = [bool]$avant; Dossier = $o.Dossier; Note = $o.Note }
    }
    Close-TweakiumIso @{ Dossier = $o.Dossier }
    try {
        if (-not (Get-DiskImage -ImagePath $Chemin).Attached) {
            [void][IO.Directory]::CreateDirectory($base)
            [IO.File]::WriteAllText($o.Note, $Chemin)
            Mount-DiskImage -ImagePath $Chemin -Access ReadOnly -NoDriveLetter | Out-Null
            $o.Monte = $true
        }
        for ($i = 0; $i -lt 40 -and -not $o.Volume; $i++) {
            $o.Volume = @(Get-DiskImage -ImagePath $Chemin | Get-Volume -ErrorAction SilentlyContinue) | Select-Object -First 1
            if (-not $o.Volume) { Start-Sleep -Milliseconds 500 }
        }
        if (-not $o.Volume) { throw ""Windows n'arrive pas à ouvrir l'ISO."" }
        # Déjà ouvert avec une lettre (double-clic dans l'Explorateur) : lu tel quel, laissé ouvert s'il l'était.
        $l = [string]$o.Volume.DriveLetter
        if ($l -match '^[A-Za-z]$') { $o.Dossier = $null; $o.Racine = $l + ':\'; return $o }
        [void][IO.Directory]::CreateDirectory($o.Dossier)
        $r = @(& mountvol.exe ($o.Dossier + '\') ([string]$o.Volume.Path) 2>&1)
        if ($LASTEXITCODE -ne 0) { throw (""Windows n'arrive pas à ouvrir l'ISO (mountvol : "" + ((@($r) | ForEach-Object { [string]$_ }) -join ' ').Trim() + ').') }
        $o.Racine = $o.Dossier + '\'
        return $o
    } catch {
        Close-TweakiumIso $o
        throw
    }
}
function Close-TweakiumIso($O) {
    if (-not $O) { return }
    if ($O.Dossier -and (Test-Path -LiteralPath $O.Dossier)) {
        & mountvol.exe ($O.Dossier + '\') /D 2>&1 | Out-Null
        try { [IO.Directory]::Delete($O.Dossier) } catch { }
    }
    if ($O.Monte -and $O.Iso) { try { Dismount-DiskImage -ImagePath $O.Iso -ErrorAction Stop | Out-Null } catch { } }
    if ($O.Note -and (Test-Path -LiteralPath $O.Note)) { Remove-Item -LiteralPath $O.Note -Force -ErrorAction SilentlyContinue }
}
";

        // Au démarrage de Tweakium ($avant = heure de son lancement) : les ISO et l'exclusion Defender laissés par un travail
        // interrompu avant ce lancement sont refermés et retirés. Chaque ligne renvoyée dit ce qui a été fait.
        public const string CodeNettoyer = @"
$base = Join-Path $env:ProgramData 'Tweakium\iso-ouvert'
if (Test-Path -LiteralPath $base) {
    foreach ($f in @(Get-ChildItem -LiteralPath $base -File -Force -ErrorAction SilentlyContinue | Where-Object { $_.LastWriteTime -lt $avant })) {
        $t = ([IO.File]::ReadAllText($f.FullName)).Trim()
        if ($f.Extension -eq '.exclusion') {
            if ($t) { Remove-MpPreference -ExclusionPath $t -ErrorAction SilentlyContinue }
            Remove-Item -LiteralPath $f.FullName -Force -ErrorAction SilentlyContinue
            'exclusion Defender retirée : ' + $t
        } elseif ($f.Extension -eq '.txt') {
            Close-TweakiumIso @{ Iso = $t; Monte = [bool]$t; Dossier = (Join-Path $base $f.BaseName); Note = $f.FullName }
            'ISO refermé : ' + $t
        }
    }
    foreach ($d in @(Get-ChildItem -LiteralPath $base -Directory -Force -ErrorAction SilentlyContinue | Where-Object { $_.CreationTime -lt $avant })) {
        Close-TweakiumIso @{ Dossier = $d.FullName }
        'dossier retiré : ' + $d.Name
    }
}
# Ancienne façon d'ajouter la langue (dans l'image de Windows, jusqu'au 4 décembre 2026) : si Tweakium a été fermé pendant
# le travail, l'image reste ouverte par DISM dans son dossier de travail (plusieurs Go). Refermée sans rien enregistrer,
# puis le dossier est effacé.
$vieux = @(foreach ($d in [IO.DriveInfo]::GetDrives()) { if ($d.DriveType -eq 'Fixed') { Join-Path $d.RootDirectory.FullName 'Tweakium-langue' } }) + @(Join-Path $env:ProgramData 'Tweakium\langue-travail')
$vieux = @($vieux | Where-Object { Test-Path -LiteralPath $_ })
if ($vieux.Count) {
    foreach ($m in @(Get-WindowsImage -Mounted -ErrorAction SilentlyContinue)) {
        foreach ($v in $vieux) {
            if ($m.Path -and $m.Path.StartsWith($v, [StringComparison]::OrdinalIgnoreCase)) {
                try { Dismount-WindowsImage -Path $m.Path -Discard -ErrorAction Stop | Out-Null; 'image de Windows refermée : ' + $m.Path }
                catch { 'image de Windows pas refermée : ' + $_.Exception.Message }
            }
        }
    }
    try { Clear-WindowsCorruptMountPoint -ErrorAction SilentlyContinue | Out-Null } catch { }
    foreach ($v in $vieux) {
        Remove-Item -LiteralPath $v -Recurse -Force -ErrorAction SilentlyContinue
        if (Test-Path -LiteralPath $v) { 'dossier pas effacé : ' + $v } else { 'dossier effacé : ' + $v }
    }
}
";

        // Script mis dans \Tweakium\langue de l'ISO (ajouter-langue.ps1) : autounattend.xml le lance pendant
        // l'installation de Windows (passe specialize), il ajoute les paquets de la langue au Windows installé.
        public const string CodeLangue = @"
# Tweakium : ajoute ta langue à Windows PENDANT son installation. Ce script est mis par « Créer ton ISO » dans
# \Tweakium\langue de l'ISO, avec les fichiers de Microsoft (PackLangue.cs) et langue.txt. autounattend.xml le lance
# dans la passe « specialize » (compte SYSTEM, avant ta première session), puis met la langue par défaut (UILanguage).
# Le redémarrage qui suit cette passe termine l'ajout. Seuls les paquets signés par Microsoft sont ajoutés.
# Ne fait jamais échouer l'installation de Windows : en cas de problème, Windows reste dans la langue de l'ISO.
# Journal : C:\ProgramData\Tweakium\langue.log.
$ErrorActionPreference = 'Continue'
$ProgressPreference = 'SilentlyContinue'
$ici = Split-Path -Parent $MyInvocation.MyCommand.Path
$dossier = Join-Path $env:ProgramData 'Tweakium'
[void][IO.Directory]::CreateDirectory($dossier)
$journal = Join-Path $dossier 'langue.log'
$fait = Join-Path $dossier 'langue-ajoutee.txt'
function J([string]$t) { try { [IO.File]::AppendAllText($journal, (Get-Date -Format 'yyyy-MM-dd HH:mm:ss') + '  ' + $t + ""`r`n"") } catch { } }
# Deux disques avec \Tweakium\langue (clé et disque de sauvegarde…) : une seule fois.
if (Test-Path -LiteralPath $fait) { exit 0 }
try {
    $langue = ([IO.File]::ReadAllText((Join-Path $ici 'langue.txt'))).Trim()
    if ($langue -notmatch '^[a-z]{2,3}(-[A-Za-z0-9]+)+$') { J ""langue.txt illisible dans $ici""; exit 0 }
    J ""Ajout de $langue depuis $ici""
    $cabs = @(Get-ChildItem -LiteralPath $ici -Filter '*.cab' -File)
    $lp = @($cabs | Where-Object { $_.Name -like 'Microsoft-Windows-Client-Language-Pack_*' })
    if (-not $lp.Count) { J 'Pack de langue absent : rien n''est ajouté.'; exit 0 }
    # Fonctionnalités de la langue : Basic (orthographe, saisie) d'abord, les autres en dépendent ; Fonts quand la langue
    # en a ; OCR ; synthèse vocale (Narrateur). L'écriture au stylet et la reconnaissance vocale sont laissées à Windows,
    # qui les télécharge si on s'en sert.
    $ordre = 'basic', 'fonts', 'ocr', 'texttospeech'
    $fonctions = @($cabs | Where-Object { $_.Name -like 'Microsoft-Windows-LanguageFeatures-*' -and $ordre -contains $_.Name.Split('-')[3].ToLowerInvariant() } |
        Sort-Object { [array]::IndexOf($ordre, $_.Name.Split('-')[3].ToLowerInvariant()) }, Name)
    $autres = @($cabs | Where-Object { $_.Name -notlike 'Microsoft-Windows-Client-Language-Pack_*' -and $_.Name -notlike 'Microsoft-Windows-LanguageFeatures-*' })
    # Satellites : la langue des fonctionnalités de Windows présentes dans l'édition installée (Bloc-notes, Paint…),
    # d'après les paquets de Windows (noms des fichiers .mum).
    $installes = @(Get-ChildItem -LiteralPath (Join-Path $env:windir 'servicing\Packages') -Filter '*.mum' -File -ErrorAction SilentlyContinue | ForEach-Object { $_.BaseName })
    $satellites = @(foreach ($c in $autres) {
        $p = $c.Name.Split('~')
        if ($p.Count -lt 4) { continue }
        $prefixe = ($p[0..2] -join '~') + '~~'
        if (@($installes | Where-Object { $_.StartsWith($prefixe, [StringComparison]::OrdinalIgnoreCase) }).Count) { $c }
    })
    $tous = @()
    foreach ($c in @($lp[0]) + $fonctions + $satellites) {
        $s = Get-AuthenticodeSignature -LiteralPath $c.FullName
        if ($s.Status -eq 'Valid' -and [string]$s.SignerCertificate.Subject -match 'O=Microsoft Corporation') { $tous += $c }
        elseif ($c -eq $lp[0]) { J ""$($c.Name) n'est pas signé par Microsoft ($($s.Status)) : rien n'est ajouté.""; exit 0 }
        else { J ""$($c.Name) laissé de côté : pas signé par Microsoft ($($s.Status))."" }
    }
    J (""{0} paquets : pack de langue, {1} options, {2} fonctionnalités de Windows"" -f $tous.Count, $fonctions.Count, $satellites.Count)
    $t = [Diagnostics.Stopwatch]::StartNew()
    $r = @(& dism.exe /English /Online /Add-Package @($tous | ForEach-Object { '/PackagePath:' + $_.FullName }) /NoRestart)
    $code = $LASTEXITCODE
    J (""DISM : code {0} en {1:mm\:ss}. {2}"" -f $code, $t.Elapsed, ((@($r) | Where-Object { [string]$_ -match '\S' } | Select-Object -Last 3) -join ' '))
    if ($code -eq 0 -or $code -eq 3010) { [IO.File]::WriteAllText($fait, $langue) }
} catch { J ('Erreur : ' + $_.Exception.Message) }
exit 0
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

// Flux d'écriture du nouvel ISO (« Créer ton ISO », script ScriptIso.CodeCreer) : une copie exacte de la classe que le
// script compilait avec Add-Type. Elle est dans l'exe pour que rien ne soit compilé pendant le travail (pas de csc.exe
// lancé, pas de DLL écrite dans le dossier temporaire). Le script la trouve par son nom : [TweakiumFluxIso].
public static class TweakiumFluxIso
{
    [System.Runtime.InteropServices.DllImport("shlwapi.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern int SHCreateStreamOnFileEx(string fichier, uint mode, uint attributs, bool creer, System.Runtime.InteropServices.ComTypes.IStream modele, out System.Runtime.InteropServices.ComTypes.IStream flux);
    // Fichier ouvert en écriture (STGM_CREATE | STGM_WRITE), vu comme un flux COM.
    public static object Creer(string fichier)
    {
        System.Runtime.InteropServices.ComTypes.IStream f;
        int hr = SHCreateStreamOnFileEx(fichier, 0x1001, 0x80, true, null, out f);
        if (hr != 0) System.Runtime.InteropServices.Marshal.ThrowExceptionForHR(hr);
        return f;
    }
    public static void Copier(object source, object dest, long octets) { ((System.Runtime.InteropServices.ComTypes.IStream)source).CopyTo((System.Runtime.InteropServices.ComTypes.IStream)dest, octets, System.IntPtr.Zero, System.IntPtr.Zero); }
    public static void Fermer(object dest) { var d = (System.Runtime.InteropServices.ComTypes.IStream)dest; d.Commit(0); System.Runtime.InteropServices.Marshal.ReleaseComObject(d); }
}
