# Lanceur de diagnostic de Tweakium : vérifie le script, garde la fenêtre ouverte en cas
# d'erreur et écrit tout dans « dernier-lancement.txt » à côté de ce fichier.
param([switch]$Simulation, [switch]$Console)

# Lancé depuis Tweakium.exe (fichiers extraits dans ProgramData) : le journal va dans ProgramData\Tweakium.
$modeExe = [bool]$env:TWEAKIUM_EXE
$journal = if ($modeExe) { Join-Path $env:ProgramData 'Tweakium\dernier-lancement.txt' } else { Join-Path $PSScriptRoot 'dernier-lancement.txt' }
try { $d = Split-Path $journal; if (-not (Test-Path -LiteralPath $d)) { New-Item -ItemType Directory -Path $d -Force | Out-Null } } catch { }
$script  = Join-Path $PSScriptRoot 'Tweakium.ps1'
try { Start-Transcript -LiteralPath $journal -Force | Out-Null } catch { }
Write-Host "Tweakium : démarrage ($(Get-Date -Format 'dd/MM/yyyy HH:mm:ss'))" -ForegroundColor Cyan
Write-Host "PowerShell $($PSVersionTable.PSVersion) ($($PSVersionTable.PSEdition)), dossier : $PSScriptRoot"
Write-Host 'Laisse cette fenêtre ouverte : elle affichera les erreurs éventuelles.' -ForegroundColor DarkGray

$code = 0
try {
    if (-not (Test-Path -LiteralPath $script)) { throw "Fichier introuvable : $script" }
    # 1. Vérification de la syntaxe, seulement si un fichier a changé depuis la dernière vérification réussie.
    $fichiers = @($script) + @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'catalogue') -Filter '*.ps1' -ErrorAction SilentlyContinue | ForEach-Object { $_.FullName })
    $dossierEtat = Join-Path $env:ProgramData 'Tweakium'
    $fichierVerif = Join-Path $dossierEtat 'verification.txt'
    $empreinte = ($fichiers | ForEach-Object { $i = Get-Item -LiteralPath $_; '{0}|{1}|{2}' -f $i.Name, $i.Length, $i.LastWriteTimeUtc.Ticks }) -join ';'
    $dejaVerifie = $false
    try { $dejaVerifie = (Test-Path -LiteralPath $fichierVerif) -and ((Get-Content -LiteralPath $fichierVerif -Raw).Trim() -eq $empreinte) } catch { }
    $erreursSyntaxe = 0
    if ($dejaVerifie) { Write-Host 'Fichiers inchangés depuis la dernière vérification : contrôle de syntaxe sauté.' -ForegroundColor DarkGray; $fichiers = @() }
    else {
        # Nouveaux fichiers copiés : on retire aussi le blocage « fichier téléchargé », une seule fois.
        Get-ChildItem -LiteralPath $PSScriptRoot -Recurse -File -ErrorAction SilentlyContinue | Unblock-File -ErrorAction SilentlyContinue
    }
    foreach ($f in $fichiers) {
        $jetons = $null; $erreurs = $null
        [void][System.Management.Automation.Language.Parser]::ParseFile($f, [ref]$jetons, [ref]$erreurs)
        foreach ($e in $erreurs) {
            $erreursSyntaxe++
            Write-Host ("ERREUR DE SYNTAXE  {0}, ligne {1} : {2}" -f (Split-Path $f -Leaf), $e.Extent.StartLineNumber, $e.Message) -ForegroundColor Red
        }
    }
    if ($erreursSyntaxe) { throw "$erreursSyntaxe erreur(s) de syntaxe, lancement impossible." }
    if (-not $dejaVerifie) {
        try { if (-not (Test-Path -LiteralPath $dossierEtat)) { New-Item -ItemType Directory -Path $dossierEtat -Force | Out-Null }; Set-Content -LiteralPath $fichierVerif -Value $empreinte -Encoding UTF8 } catch { }
    }

    # 2. Lancement de l'outil.
    $parametres = @{}
    if ($Simulation) { $parametres.Simulation = $true }
    if ($Console)    { $parametres.Console = $true }
    & $script @parametres
    Write-Host 'Tweakium fermé normalement.' -ForegroundColor Green
} catch {
    $code = 1
    $messageErreur = $_.Exception.Message
    Write-Host ''
    Write-Host '==================== ERREUR ====================' -ForegroundColor Red
    Write-Host $_.Exception.Message -ForegroundColor Red
    if ($_.InvocationInfo) { Write-Host ("Fichier : {0}, ligne {1}" -f $_.InvocationInfo.ScriptName, $_.InvocationInfo.ScriptLineNumber) -ForegroundColor Yellow; Write-Host $_.InvocationInfo.Line.Trim() }
    if ($_.ScriptStackTrace) { Write-Host $_.ScriptStackTrace -ForegroundColor DarkGray }
    $ex = $_.Exception.InnerException
    while ($ex) { Write-Host ("Détail : " + $ex.Message) -ForegroundColor Yellow; $ex = $ex.InnerException }
    Write-Host '================================================' -ForegroundColor Red
    Write-Host "Tout est enregistré dans : $journal"
}
try { Stop-Transcript | Out-Null } catch { }
# Avec le .exe, PowerShell tourne sans fenêtre : l'erreur s'affiche dans une boîte de dialogue.
if ($code -and $modeExe) {
    try {
        Add-Type -AssemblyName PresentationFramework
        $texte = "Tweakium n'a pas pu démarrer.`n`n$messageErreur`n`nLe détail complet est dans :`n$journal"
        [void][System.Windows.MessageBox]::Show($texte, 'Tweakium', 'OK', 'Error')
    } catch { }
}
exit $code
