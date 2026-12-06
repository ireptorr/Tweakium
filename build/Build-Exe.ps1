# Builds Tweakium.exe, the whole app in a single file: the interface is written in C# (WPF), and the tool's files
# (PowerShell engine, catalogs, scripts, translations) are packed into an archive embedded in the .exe.
# Only uses the C# compiler that ships with Windows (.NET Framework 4). Nothing is downloaded.
# build\webview2 holds Microsoft's WebView2 libraries (BSD license, see its LICENSE.txt): the window where a file host's
# page opens inside Tweakium (app\FenetreWeb.cs). They are embedded in the .exe too.
# Started by Build-Exe.cmd. The .exe is created in the repository root (parent folder), or where -Sortie says.
param([string]$Sortie)   # path of the .exe to create (default: repository root)
$ErrorActionPreference = 'Stop'
$ici    = $PSScriptRoot
$racine = Split-Path $ici -Parent
$sortie = if ($Sortie) { $Sortie } else { Join-Path $racine 'Tweakium.exe' }

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path -LiteralPath $csc)) { throw 'C# compiler not found: is .NET Framework 4 installed?' }
$net = Split-Path $csc -Parent
$wpf = Join-Path $net 'WPF'

$app = Join-Path $racine 'app'
$sources = @(Get-ChildItem -LiteralPath $app -Filter '*.cs' | Sort-Object Name | ForEach-Object { $_.FullName })
if ($sources.Count -eq 0) { throw "No C# file in $app" }
$xaml = Join-Path $app 'Fenetre.xaml'
if (-not (Test-Path -LiteralPath $xaml)) { throw "Missing file: $xaml" }

# 1. Copy the tool's files to a temporary folder (no logs, downloaded tools or interface sources).
$temp = Join-Path $env:TEMP ('Tweakium-construction-' + [guid]::NewGuid().ToString('N').Substring(0, 8))
$contenu = Join-Path $temp 'contenu'
New-Item -ItemType Directory -Path $contenu -Force | Out-Null
try {
    # engine\ (PowerShell engine, catalogue, scripts, software icons) and languages\ go to the root of the archive.
    $moteur = Join-Path $racine 'engine'
    foreach ($p in (Join-Path $moteur 'Tweakium.ps1'), (Join-Path $moteur 'github-repo.txt'), (Join-Path $racine 'THIRD-PARTY-LICENSES.txt')) {
        if (-not (Test-Path -LiteralPath $p)) { throw "Missing file: $p" }
        Copy-Item -LiteralPath $p -Destination $contenu
    }
    foreach ($p in (Join-Path $moteur 'catalogue'), (Join-Path $moteur 'Ultimate'), (Join-Path $moteur 'nvidia'), (Join-Path $moteur 'icons'), (Join-Path $moteur 'nettoyage'), (Join-Path $racine 'languages')) {
        if (-not (Test-Path -LiteralPath $p)) { throw "Missing folder: $p" }
        Copy-Item -LiteralPath $p -Destination $contenu -Recurse
    }
    # The folders' README files are for GitHub only.
    Get-ChildItem -LiteralPath $contenu -Recurse -File -Filter '*.md' | Remove-Item -Force
    $nb = @(Get-ChildItem -LiteralPath $contenu -Recurse -File).Count
    Write-Host "$nb files packed into the archive." -ForegroundColor Cyan

    # Syntax check here, once and for all (the .exe does not check it again at startup).
    $erreurs = @()
    foreach ($f in Get-ChildItem -LiteralPath $contenu -Recurse -Filter '*.ps1' | Where-Object { $_.FullName -notlike '*\Ultimate\*' }) {
        $jetons = $null; $errs = $null
        [void][System.Management.Automation.Language.Parser]::ParseFile($f.FullName, [ref]$jetons, [ref]$errs)
        foreach ($e in $errs) { $erreurs += "$($f.Name), line $($e.Extent.StartLineNumber): $($e.Message)" }
    }
    if ($erreurs.Count) { $erreurs | ForEach-Object { Write-Host $_ -ForegroundColor Red }; throw "$($erreurs.Count) syntax error(s): .exe not created." }
    Write-Host 'Script syntax checked.' -ForegroundColor Cyan

    # 2. .zip archive.
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = Join-Path $temp 'Tweakium.zip'
    [IO.Compression.ZipFile]::CreateFromDirectory($contenu, $zip, [IO.Compression.CompressionLevel]::Optimal, $false)

    # 3. Compile the interface, with the archive and the window as resources.
    $references = @(
        (Join-Path $wpf 'PresentationFramework.dll'), (Join-Path $wpf 'PresentationCore.dll'), (Join-Path $wpf 'WindowsBase.dll'),
        (Join-Path $wpf 'UIAutomationClient.dll'), (Join-Path $wpf 'UIAutomationTypes.dll'),
        (Join-Path $net 'System.Xaml.dll'), ([psobject].Assembly.Location),
        (Join-Path $net 'System.Management.dll'), (Join-Path $net 'System.ServiceProcess.dll'), (Join-Path $net 'System.Web.Extensions.dll'),
        (Join-Path $net 'System.IO.Compression.dll'), (Join-Path $net 'System.IO.Compression.FileSystem.dll'),
        (Join-Path $net 'System.Windows.Forms.dll'), (Join-Path $net 'System.Drawing.dll'), (Join-Path $net 'Microsoft.CSharp.dll'),
        (Join-Path $net 'System.Xml.dll'), (Join-Path $net 'System.Core.dll'), (Join-Path $net 'System.dll'))
    $webview2 = Join-Path $ici 'webview2'
    foreach ($f in 'Microsoft.Web.WebView2.Core.dll', 'Microsoft.Web.WebView2.Wpf.dll', 'WebView2Loader.dll') {
        if (-not (Test-Path -LiteralPath (Join-Path $webview2 $f))) { throw "Missing file: $(Join-Path $webview2 $f)" }
    }
    $arguments = @('/nologo', '/noconfig', '/target:winexe', '/platform:x64', '/optimize+', '/codepage:65001', '/warn:1',
        "/out:$sortie", "/win32manifest:$(Join-Path $ici 'Tweakium.manifest')",
        "/resource:$zip,Tweakium.zip", "/resource:$xaml,Fenetre.xaml",
        "/reference:$(Join-Path $webview2 'Microsoft.Web.WebView2.Core.dll')", "/reference:$(Join-Path $webview2 'Microsoft.Web.WebView2.Wpf.dll')")
    foreach ($f in 'Microsoft.Web.WebView2.Core.dll', 'Microsoft.Web.WebView2.Wpf.dll', 'WebView2Loader.dll') { $arguments += "/resource:$(Join-Path $webview2 $f),WebView2.$f" }
    foreach ($r in $references) {
        if (-not (Test-Path -LiteralPath $r)) {
            # Depending on the Windows version, the WPF libraries are in the framework folder or in WPF\.
            $autre = if ((Split-Path $r -Parent) -eq $wpf) { Join-Path $net (Split-Path $r -Leaf) } else { Join-Path $wpf (Split-Path $r -Leaf) }
            if (Test-Path -LiteralPath $autre) { $r = $autre } else { throw "Library not found: $r" }
        }
        $arguments += "/reference:$r"
    }
    $icone = Join-Path $ici 'Tweakium.ico'
    if (Test-Path -LiteralPath $icone) { $arguments += "/win32icon:$icone"; $arguments += "/resource:$icone,Tweakium.ico" }
    $arguments += $sources
    Write-Host "Compiling $($sources.Count) C# files..." -ForegroundColor Cyan
    & $csc @arguments
    if ($LASTEXITCODE -ne 0) { throw "Compilation failed (code $LASTEXITCODE)." }
    $taille = [math]::Round((Get-Item -LiteralPath $sortie).Length / 1KB)
    Write-Host ''
    Write-Host "Tweakium built ($taille KB): $sortie" -ForegroundColor Green
    Write-Host 'This .exe works on its own: you can move it anywhere.'
} finally {
    Remove-Item -LiteralPath $temp -Recurse -Force -ErrorAction SilentlyContinue
}
