# Fabrique Tweakium.exe, l'application complète en un seul fichier : l'interface est écrite en C# (WPF),
# et les fichiers de l'outil (moteur PowerShell, catalogues, scripts) sont rangés dans une archive intégrée au .exe.
# Utilise uniquement le compilateur C# fourni avec Windows (.NET Framework 4). Rien n'est téléchargé.
# Lancé par Compiler-Exe.cmd. Le .exe est créé dans le dossier de Tweakium (dossier parent), ou là où -Sortie l'indique.
param([string]$Sortie)   # chemin du .exe à créer (par défaut : dossier de Tweakium)
$ErrorActionPreference = 'Stop'
$ici    = $PSScriptRoot
$racine = Split-Path $ici -Parent
$sortie = if ($Sortie) { $Sortie } else { Join-Path $racine 'Tweakium.exe' }

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path -LiteralPath $csc)) { throw 'Compilateur introuvable : .NET Framework 4 est-il installé ?' }
$net = Split-Path $csc -Parent
$wpf = Join-Path $net 'WPF'

$app = Join-Path $racine 'app'
$sources = @(Get-ChildItem -LiteralPath $app -Filter '*.cs' | Sort-Object Name | ForEach-Object { $_.FullName })
if ($sources.Count -eq 0) { throw "Aucun fichier C# dans $app" }
$xaml = Join-Path $app 'Fenetre.xaml'
if (-not (Test-Path -LiteralPath $xaml)) { throw "Fichier manquant : $xaml" }

# 1. Copie des fichiers de l'outil dans un dossier temporaire (sans journaux, outils téléchargés ni interface).
$temp = Join-Path $env:TEMP ('Tweakium-construction-' + [guid]::NewGuid().ToString('N').Substring(0, 8))
$contenu = Join-Path $temp 'contenu'
New-Item -ItemType Directory -Path $contenu -Force | Out-Null
try {
    foreach ($f in 'Tweakium.ps1', 'LICENCES-TIERS.txt', 'depot-github.txt') {
        $p = Join-Path $racine $f
        if (Test-Path -LiteralPath $p) { Copy-Item -LiteralPath $p -Destination $contenu }
        elseif ($f -eq 'Tweakium.ps1') { throw "Fichier manquant : $p" }
    }
    foreach ($d in 'catalogue', 'Ultimate', 'nvidia', 'langues') {
        $p = Join-Path $racine $d
        if (-not (Test-Path -LiteralPath $p)) { throw "Dossier manquant : $p" }
        Copy-Item -LiteralPath $p -Destination $contenu -Recurse
    }
    $nb = @(Get-ChildItem -LiteralPath $contenu -Recurse -File).Count
    Write-Host "$nb fichiers rangés dans l'archive." -ForegroundColor Cyan

    # Vérification de la syntaxe ici, une fois pour toutes (le .exe ne la refait pas au démarrage).
    $erreurs = @()
    foreach ($f in Get-ChildItem -LiteralPath $contenu -Recurse -Filter '*.ps1' | Where-Object { $_.FullName -notlike '*\Ultimate\*' }) {
        $jetons = $null; $errs = $null
        [void][System.Management.Automation.Language.Parser]::ParseFile($f.FullName, [ref]$jetons, [ref]$errs)
        foreach ($e in $errs) { $erreurs += "$($f.Name), ligne $($e.Extent.StartLineNumber) : $($e.Message)" }
    }
    if ($erreurs.Count) { $erreurs | ForEach-Object { Write-Host $_ -ForegroundColor Red }; throw "$($erreurs.Count) erreur(s) de syntaxe : .exe non créé." }
    Write-Host 'Syntaxe des scripts vérifiée.' -ForegroundColor Cyan

    # 2. Archive .zip.
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = Join-Path $temp 'Tweakium.zip'
    [IO.Compression.ZipFile]::CreateFromDirectory($contenu, $zip, [IO.Compression.CompressionLevel]::Optimal, $false)

    # 3. Compilation de l'interface, avec l'archive et la fenêtre en ressources.
    $references = @(
        (Join-Path $wpf 'PresentationFramework.dll'), (Join-Path $wpf 'PresentationCore.dll'), (Join-Path $wpf 'WindowsBase.dll'),
        (Join-Path $net 'System.Xaml.dll'), ([psobject].Assembly.Location),
        (Join-Path $net 'System.Management.dll'), (Join-Path $net 'System.ServiceProcess.dll'), (Join-Path $net 'System.Web.Extensions.dll'),
        (Join-Path $net 'System.IO.Compression.dll'), (Join-Path $net 'System.IO.Compression.FileSystem.dll'),
        (Join-Path $net 'System.Windows.Forms.dll'), (Join-Path $net 'System.Drawing.dll'), (Join-Path $net 'Microsoft.CSharp.dll'),
        (Join-Path $net 'System.Xml.dll'), (Join-Path $net 'System.Core.dll'), (Join-Path $net 'System.dll'))
    $arguments = @('/nologo', '/noconfig', '/target:winexe', '/platform:x64', '/optimize+', '/codepage:65001', '/warn:1',
        "/out:$sortie", "/win32manifest:$(Join-Path $ici 'Tweakium.manifest')",
        "/resource:$zip,Tweakium.zip", "/resource:$xaml,Fenetre.xaml")
    foreach ($r in $references) {
        if (-not (Test-Path -LiteralPath $r)) {
            # Selon les versions de Windows, les bibliothèques WPF sont dans le dossier du framework ou dans WPF\.
            $autre = if ((Split-Path $r -Parent) -eq $wpf) { Join-Path $net (Split-Path $r -Leaf) } else { Join-Path $wpf (Split-Path $r -Leaf) }
            if (Test-Path -LiteralPath $autre) { $r = $autre } else { throw "Bibliothèque introuvable : $r" }
        }
        $arguments += "/reference:$r"
    }
    $icone = Join-Path $ici 'Tweakium.ico'
    if (Test-Path -LiteralPath $icone) { $arguments += "/win32icon:$icone"; $arguments += "/resource:$icone,Tweakium.ico" }
    $arguments += $sources
    Write-Host "Compilation de $($sources.Count) fichiers C#…" -ForegroundColor Cyan
    & $csc @arguments
    if ($LASTEXITCODE -ne 0) { throw "La compilation a échoué (code $LASTEXITCODE)." }
    $taille = [math]::Round((Get-Item -LiteralPath $sortie).Length / 1KB)
    Write-Host ''
    Write-Host "Tweakium créé ($taille Ko) : $sortie" -ForegroundColor Green
    Write-Host 'Ce .exe suffit tout seul : tu peux le déplacer où tu veux.'
} finally {
    Remove-Item -LiteralPath $temp -Recurse -Force -ErrorAction SilentlyContinue
}
