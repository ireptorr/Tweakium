# Fabrique Tweakium.exe, l'application complète en un seul fichier : tout l'outil est rangé dans une
# archive intégrée au .exe et exécuté en mémoire par le moteur PowerShell de Windows (aucune console).
# Utilise uniquement le compilateur C# fourni avec Windows (.NET Framework 4). Rien n'est téléchargé.
# Lancé par Compiler-Exe.cmd. Le .exe est créé dans le dossier de Tweakium (dossier parent).
param([string]$Sortie)   # chemin du .exe à créer (par défaut : dossier de Tweakium)
$ErrorActionPreference = 'Stop'
$ici    = $PSScriptRoot
$racine = Split-Path $ici -Parent
$sortie = if ($Sortie) { $Sortie } else { Join-Path $racine 'Tweakium.exe' }

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path -LiteralPath $csc)) { throw 'Compilateur introuvable : .NET Framework 4 est-il installé ?' }
$net = Split-Path $csc -Parent

# 1. Copie des fichiers de l'outil dans un dossier temporaire (sans journaux, outils téléchargés ni lanceur).
$temp = Join-Path $env:TEMP ('Tweakium-construction-' + [guid]::NewGuid().ToString('N').Substring(0, 8))
$contenu = Join-Path $temp 'contenu'
New-Item -ItemType Directory -Path $contenu -Force | Out-Null
try {
    foreach ($f in 'Tweakium.ps1', 'LICENCES-TIERS.txt', 'depot-github.txt') {
        $p = Join-Path $racine $f
        if (Test-Path -LiteralPath $p) { Copy-Item -LiteralPath $p -Destination $contenu }
        elseif ($f -eq 'Tweakium.ps1') { throw "Fichier manquant : $p" }
    }
    foreach ($d in 'catalogue', 'Ultimate') {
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

    # 3. Compilation avec l'archive en ressource.
    $arguments = @('/nologo', '/target:winexe', '/platform:anycpu', '/optimize+',
        "/out:$sortie", "/win32manifest:$(Join-Path $ici 'Tweakium.manifest')",
        "/resource:$zip,Tweakium.zip",
        '/reference:System.Windows.Forms.dll', '/reference:System.Drawing.dll',
        "/reference:$([psobject].Assembly.Location)",
        "/reference:$(Join-Path $net 'System.IO.Compression.dll')",
        "/reference:$(Join-Path $net 'System.IO.Compression.FileSystem.dll')")
    $icone = Join-Path $ici 'Tweakium.ico'
    if (Test-Path -LiteralPath $icone) { $arguments += "/win32icon:$icone" }
    $arguments += (Join-Path $ici 'Tweakium.cs')
    & $csc @arguments
    if ($LASTEXITCODE -ne 0) { throw "La compilation a échoué (code $LASTEXITCODE)." }
    $taille = [math]::Round((Get-Item -LiteralPath $sortie).Length / 1KB)
    Write-Host ''
    Write-Host "Tweakium.exe créé ($taille Ko) : $sortie" -ForegroundColor Green
    Write-Host 'Ce .exe suffit tout seul : tu peux le déplacer où tu veux.'
} finally {
    Remove-Item -LiteralPath $temp -Recurse -Force -ErrorAction SilentlyContinue
}
