<#
.SYNOPSIS
    Tweakium 3 : WinUtil, Ultimate, CAPET et Winaero Tweaker, en français, avec annulation.

.DESCRIPTION
    Outil de réglages pour Windows 11 (pensé pour LTSC 2024, PC fixe de jeu, GPU Nvidia).
    Tout est rangé PAR THÈME, toutes sources mélangées (Ma sélection, WinUtil, Ultimate, CAPET,
    Winaero) : Jeu et performances, Graphismes, Alimentation et démarrage, Confidentialité,
    Interface, Explorateur, Réseau, Mises à jour, Sécurité, Applis Windows, Services, Logiciels, Outils.
    Un réglage présent dans plusieurs outils n'apparaît qu'une fois (badges = ses sources).
    Profils en un clic sur l'Accueil : Recommandé, Gamer, Stream / Gaming, Bureautique, Minimal.
    Classement, doublons et profils : catalogue\Themes.ps1.

    Sécurité :
      - Les éléments « Attention » (orange) et « Risqué » (rouge) ne sont jamais cochés d'avance
        et l'outil demande confirmation pour CHACUN avant de l'appliquer.
      - Un point de restauration est créé avant chaque série de modifications.
      - Chaque réglage de registre ou de service sauvegarde la valeur d'origine et peut être
        annulé seul. Ce qui ne peut pas être annulé est signalé.
      - Aucun .exe n'est téléchargé depuis le GitHub d'Ultimate : l'outil ouvre le site officiel.

    Code repris ou adapté de deux projets sous licence MIT (voir LICENCES-TIERS.txt) :
      - ChrisTitusTech/winutil   (Copyright (c) 2022 CT Tech Group LLC)
      - FR33THYFR33THY/Ultimate  (Copyright (c) FR33THY)

.PARAMETER Console
    Menu texte au lieu de la fenêtre graphique.

.PARAMETER Simulation
    N'écrit rien : affiche seulement ce qui serait fait.
#>
[CmdletBinding()]
param(
    [switch]$Console,
    [switch]$Simulation
)

$Script:Version = '3.4'

# ---------------------------------------------------------------------------
# 1. Démarrage : Windows PowerShell 5.1, en administrateur
#    (Checkpoint-Computer n'existe pas dans PowerShell 7, d'où la relance.)
# ---------------------------------------------------------------------------
$principal = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
$estAdmin  = $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)

if ($PSVersionTable.PSEdition -eq 'Core' -or -not $estAdmin) {
    $ps = Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
    # Relance via Demarrer.ps1 : la fenêtre reste ouverte et affiche l'erreur si quelque chose plante.
    $lanceur = Join-Path $PSScriptRoot 'Demarrer.ps1'
    if (-not (Test-Path -LiteralPath $lanceur)) { $lanceur = $PSCommandPath }
    $arguments = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-STA', '-File', "`"$lanceur`"")
    if ($Console)    { $arguments += '-Console' }
    if ($Simulation) { $arguments += '-Simulation' }
    try {
        if ($estAdmin) { Start-Process -FilePath $ps -ArgumentList $arguments }
        else           { Start-Process -FilePath $ps -ArgumentList $arguments -Verb RunAs }
    } catch {
        Write-Host "Le Tweaker a besoin des droits administrateur. Lancement annulé." -ForegroundColor Red
        Start-Sleep -Seconds 4
    }
    exit
}

$ErrorActionPreference = 'Stop'
$Script:Chrono = [System.Diagnostics.Stopwatch]::StartNew()
function Write-Chrono([string]$Etape) { Write-Host ('  [{0,6} ms] {1}' -f $Script:Chrono.ElapsedMilliseconds, $Etape) -ForegroundColor DarkGray }
$Script:Simulation = [bool]$Simulation
# Vrai quand l'outil est lancé par Tweakium.exe.
$Script:ModeExe    = [bool]$env:TWEAKIUM_EXE
# Version « tout dans le .exe » : le .exe fournit les fichiers de l'outil en mémoire (chemin relatif -> octets),
# rien n'est extrait sur le disque. Sinon (version dossier), les fichiers sont lus à côté du script.
$Script:FichiersInternes = $null
if ((Get-Variable -Name TweakiumFichiers -Scope Global -ErrorAction SilentlyContinue) -and $Global:TweakiumFichiers -is [System.Collections.IDictionary]) { $Script:FichiersInternes = $Global:TweakiumFichiers }
$Script:Integre    = [bool]$Script:FichiersInternes
$Script:Dossier    = Join-Path $env:ProgramData 'Tweakium'
# L'outil s'appelait « Tweaker Abel » : ses données (état, profils, journaux) sont reprises telles quelles.
$ancienDossier = Join-Path $env:ProgramData 'TweakerAbel'
if ((Test-Path -LiteralPath $ancienDossier) -and -not (Test-Path -LiteralPath $Script:Dossier)) { try { Move-Item -LiteralPath $ancienDossier -Destination $Script:Dossier -ErrorAction Stop } catch { } }
$Script:Racine     = if ($Script:Integre) { $Script:Dossier } else { $PSScriptRoot }
# Texte d'un fichier de l'outil (en mémoire si intégré, sinon sur le disque), ou $null.
function Get-TexteInterne([string]$Relatif) {
    if ($Script:Integre) {
        $o = $Script:FichiersInternes[$Relatif]
        if ($null -eq $o) { return $null }
        $t = [System.Text.Encoding]::UTF8.GetString([byte[]]$o)
        if ($t.Length -and $t[0] -eq [char]0xFEFF) { $t = $t.Substring(1) }
        return $t
    }
    $f = Join-Path $Script:Racine $Relatif
    if (Test-Path -LiteralPath $f) { return [System.IO.File]::ReadAllText($f) }
    return $null
}
# Scripts Ultimate : en version intégrée, copiés dans un dossier temporaire seulement quand on en a besoin.
$Script:DossierUltimateTemp = Join-Path $env:TEMP 'Tweakium-Ultimate'
function Get-DossierUltimate {
    if (-not $Script:Integre) { return (Join-Path $Script:Racine 'Ultimate') }
    foreach ($cle in @($Script:FichiersInternes.Keys)) {
        if ($cle -notlike 'Ultimate\*') { continue }
        $f = Join-Path $env:TEMP ('Tweakium-' + $cle)
        $d = Split-Path $f -Parent
        if (-not (Test-Path -LiteralPath $d)) { New-Item -ItemType Directory -Path $d -Force | Out-Null }
        [System.IO.File]::WriteAllBytes($f, [byte[]]$Script:FichiersInternes[$cle])
    }
    return $Script:DossierUltimateTemp
}
# Copie temporaire d'un lancement précédent : supprimée au démarrage.
if ($Script:Integre -and (Test-Path -LiteralPath $Script:DossierUltimateTemp)) { Remove-Item -LiteralPath $Script:DossierUltimateTemp -Recurse -Force -ErrorAction SilentlyContinue }
$Script:FichierEtat    = Join-Path $Script:Dossier 'etat.json'
$Script:FichierJournal = Join-Path $Script:Dossier 'journal.txt'
$Script:RegexGuid = '[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}'
$Script:SurJournal = $null          # rempli par l'interface graphique
$Script:ExplorateurDemande = $false # mis à $true par les scripts WinUtil qui redémarrent l'explorateur
$Script:AppxListe = $null           # cache des applis installées

if (-not (Test-Path -LiteralPath $Script:Dossier)) { New-Item -ItemType Directory -Path $Script:Dossier -Force | Out-Null }

# Le retrait du blocage « fichier téléchargé » est fait par Demarrer.ps1, seulement quand les fichiers changent.

# ---------------------------------------------------------------------------
# 2. Journal
# ---------------------------------------------------------------------------
function Write-Journal {
    param([string]$Message, [ValidateSet('Info', 'OK', 'Attention', 'Erreur')][string]$Niveau = 'Info')
    $ligne = '{0}  [{1}]  {2}' -f (Get-Date -Format 'HH:mm:ss'), $Niveau, $Message
    try { Add-Content -LiteralPath $Script:FichierJournal -Value ((Get-Date -Format 'yyyy-MM-dd ') + $ligne) -Encoding UTF8 } catch { }
    if ($Script:SurJournal) { & $Script:SurJournal $ligne $Niveau }
    else {
        $couleur = @{ Info = 'Gray'; OK = 'Green'; Attention = 'Yellow'; Erreur = 'Red' }[$Niveau]
        Write-Host $ligne -ForegroundColor $couleur
    }
}

# ---------------------------------------------------------------------------
# 3. État : ce que l'outil a appliqué et les valeurs d'origine à remettre
# ---------------------------------------------------------------------------
function Read-Etat {
    $etat = @{}
    if (Test-Path -LiteralPath $Script:FichierEtat) {
        try {
            $json = Get-Content -LiteralPath $Script:FichierEtat -Raw -Encoding UTF8 | ConvertFrom-Json
            foreach ($p in $json.PSObject.Properties) { $etat[$p.Name] = $p.Value }
        } catch {
            Write-Journal "Fichier d'état illisible ($($_.Exception.Message)). Une copie est gardée à côté." 'Attention'
            Copy-Item -LiteralPath $Script:FichierEtat -Destination ($Script:FichierEtat + '.illisible') -Force
        }
    }
    return $etat
}

function Save-Etat {
    if ($Script:Simulation) { return }
    $Script:Etat | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $Script:FichierEtat -Encoding UTF8
}

# ---------------------------------------------------------------------------
# 4. Registre : lecture, écriture, sauvegarde, restauration
#    Type 'Supprimer' = la valeur doit être supprimée (au lieu d'être écrite).
# ---------------------------------------------------------------------------
function RegVal([string]$Chemin, [string]$Nom, $Valeur, [string]$Type = 'DWord') {
    @{ Chemin = $Chemin; Nom = $Nom; Valeur = $Valeur; Type = $Type }
}

function Get-SauvegardeRegistre([string]$Chemin, [string]$Nom) {
    $s = [ordered]@{ Chemin = $Chemin; Nom = $Nom; Existait = $false; Type = $null; Valeur = $null }
    if (Test-Path -LiteralPath $Chemin) {
        $cle = Get-Item -LiteralPath $Chemin
        if ($cle.GetValueNames() -contains $Nom) {
            $s.Existait = $true
            $s.Type     = $cle.GetValueKind($Nom).ToString()
            $s.Valeur   = $cle.GetValue($Nom, $null, 'DoNotExpandEnvironmentNames')
        }
    }
    return [pscustomobject]$s
}

function ConvertTo-ValeurTypee($Valeur, [string]$Type) {
    switch ($Type) {
        'DWord'       { return [int]$Valeur }
        'QWord'       { return [long]$Valeur }
        'Binary'      { return [byte[]]@($Valeur) }
        'MultiString' { return [string[]]@($Valeur) }
        default       { return [string]$Valeur }
    }
}

function Set-ValeurRegistre([string]$Chemin, [string]$Nom, $Valeur, [string]$Type) {
    if ($Script:Simulation) { Write-Journal "  (simulation) $Chemin  ->  $Nom = $Valeur [$Type]"; return }
    if (-not (Test-Path -LiteralPath $Chemin)) { New-Item -Path $Chemin -Force | Out-Null }
    New-ItemProperty -LiteralPath $Chemin -Name $Nom -Value (ConvertTo-ValeurTypee $Valeur $Type) -PropertyType $Type -Force | Out-Null
}

function Remove-ValeurRegistre([string]$Chemin, [string]$Nom) {
    if ($Script:Simulation) { Write-Journal "  (simulation) suppression de $Chemin\$Nom"; return }
    if (Test-Path -LiteralPath $Chemin) {
        Remove-ItemProperty -LiteralPath $Chemin -Name $Nom -ErrorAction SilentlyContinue
    }
}

function Restore-ValeurRegistre($Sauvegarde) {
    if ($Sauvegarde.Existait) {
        if (-not (Test-Path -LiteralPath $Sauvegarde.Chemin)) {
            Write-Journal "  Clé disparue, rien à remettre : $($Sauvegarde.Chemin)" 'Attention'
            return
        }
        Set-ValeurRegistre $Sauvegarde.Chemin $Sauvegarde.Nom $Sauvegarde.Valeur $Sauvegarde.Type
    } else {
        Remove-ValeurRegistre $Sauvegarde.Chemin $Sauvegarde.Nom
    }
}

function Test-ValeurRegistre([string]$Chemin, [string]$Nom, $Valeur) {
    if (-not (Test-Path -LiteralPath $Chemin)) { return $false }
    $cle = Get-Item -LiteralPath $Chemin
    if (-not ($cle.GetValueNames() -contains $Nom)) { return $false }
    return ([string]$cle.GetValue($Nom) -eq [string](ConvertTo-ValeurTypee $Valeur $cle.GetValueKind($Nom).ToString()))
}

function Test-Operation($o) {
    if ($o.Type -eq 'Supprimer') {
        if (-not (Test-Path -LiteralPath $o.Chemin)) { return $true }
        return -not ((Get-Item -LiteralPath $o.Chemin).GetValueNames() -contains $o.Nom)
    }
    return (Test-ValeurRegistre $o.Chemin $o.Nom $o.Valeur)
}

# Services protégés : Windows refuse parfois même à un administrateur de changer leur démarrage.
# On passe alors par le compte TrustedInstaller, comme le fait Ultimate (Run-Trusted) :
# on remplace un instant la commande du service TrustedInstaller par « reg add », on le lance,
# puis on remet sa commande d'origine.
function Set-DemarrageServiceTI([string]$Service, [int]$Valeur) {
    if ($Script:Simulation) { return $true }
    if ($Service -notmatch '^[\w\.\-]+$') { return $false }
    $cleTI = 'HKLM:\SYSTEM\CurrentControlSet\Services\TrustedInstaller'
    $origine = (Get-Item -LiteralPath $cleTI).GetValue('ImagePath', $null, 'DoNotExpandEnvironmentNames')
    if (-not $origine) { $origine = '%SystemRoot%\servicing\TrustedInstaller.exe' }
    $commande = "cmd.exe /c reg.exe add HKLM\SYSTEM\CurrentControlSet\Services\$Service /v Start /t REG_DWORD /d $Valeur /f"
    try {
        Stop-Service -Name TrustedInstaller -Force -ErrorAction SilentlyContinue
        & sc.exe config TrustedInstaller binPath= $commande | Out-Null
        & sc.exe start TrustedInstaller 2>&1 | Out-Null   # « échoue » toujours : cmd n'est pas un vrai service, mais la commande s'exécute
        Start-Sleep -Seconds 2
    } finally {
        & sc.exe config TrustedInstaller binPath= $origine | Out-Null
    }
    $ok = Test-ValeurRegistre "HKLM:\SYSTEM\CurrentControlSet\Services\$Service" 'Start' $Valeur
    if ($ok) { Write-Journal "  $Service modifié via TrustedInstaller." }
    return $ok
}

# ---------------------------------------------------------------------------
# 5. Petits utilitaires Windows
# ---------------------------------------------------------------------------
$Script:Natif = $null
function Update-ParametresSouris {
    # Applique tout de suite les valeurs du registre (sinon il faut se reconnecter).
    if ($Script:Simulation) { return }
    if (-not $Script:Natif) {
        $Script:Natif = Add-Type -Namespace Tweakium -Name Natif -PassThru -MemberDefinition @'
[DllImport("user32.dll", SetLastError = true)]
public static extern bool SystemParametersInfo(uint uiAction, uint uiParam, int[] pvParam, uint fWinIni);
'@
    }
    $m = Get-ItemProperty -LiteralPath 'HKCU:\Control Panel\Mouse'
    $valeurs = [int[]]@([int]$m.MouseThreshold1, [int]$m.MouseThreshold2, [int]$m.MouseSpeed)
    [void]$Script:Natif::SystemParametersInfo(0x0004, 0, $valeurs, 3)   # SPI_SETMOUSE
}

function Get-PlanActif {
    $sortie = (powercfg /getactivescheme) -join ' '
    return [regex]::Match($sortie, $Script:RegexGuid).Value
}

function Get-ValeurAlimentation([string]$Plan, [string]$SousGroupe, [string]$Reglage) {
    # Les deux dernières valeurs hexadécimales de « powercfg /query » sont : secteur, puis batterie.
    $sortie = (powercfg /query $Plan $SousGroupe $Reglage) -join "`n"
    $m = [regex]::Matches($sortie, '0x[0-9a-fA-F]{8}')
    if ($m.Count -ge 2) { return [Convert]::ToInt32($m[$m.Count - 2].Value.Substring(2), 16) }
    return $null
}

function Invoke-Externe([string]$Fichier, [string[]]$Arguments) {
    & $Fichier @Arguments | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "$Fichier $($Arguments -join ' ') a échoué (code $LASTEXITCODE)." }
}

function Open-Lien([string]$Url) {
    # Passe par l'explorateur pour que le navigateur s'ouvre SANS les droits administrateur.
    Start-Process -FilePath 'explorer.exe' -ArgumentList $Url
}

# Lance du code PowerShell dans une fenêtre séparée (l'outil ne se fige pas, et on voit tout).
# -Toujours : actions qui ne touchent pas aux réglages de Windows (téléchargement, sauvegarde, lecture
# d'état, Rufus…) : elles marchent aussi en mode simulation.
function Start-FenetrePowerShell([string]$Titre, [string]$Code, [switch]$Toujours) {
    if ($Script:Simulation -and -not $Toujours) { Write-Journal "(simulation) « $Titre » non lancé : cette action modifie Windows. Relance avec Lancer.cmd pour la faire vraiment." 'Attention'; return }
    $complet = "`$Host.UI.RawUI.WindowTitle = '" + ($Titre -replace "'", "''") + "'`r`n" + $Code +
               "`r`nWrite-Host ''`r`nRead-Host 'Appuie sur Entrée pour fermer cette fenêtre' | Out-Null"
    $encode = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($complet))
    Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-EncodedCommand', $encode)
    Write-Journal "Fenêtre ouverte : $Titre"
}

# La liste des applis installées est lue en arrière-plan (Get-AppxPackage prend plusieurs secondes).
$Script:TacheAppx = $null
function Start-LectureAppx {
    if ($Script:TacheAppx) { return }
    $ps = [PowerShell]::Create()
    [void]$ps.AddScript({ try { @(Get-AppxPackage -AllUsers -ErrorAction SilentlyContinue | ForEach-Object { $_.Name }) } catch { @() } })
    $Script:TacheAppx = @{ PS = $ps; Async = $ps.BeginInvoke() }
}
# Renvoie $true quand la liste est prête (sans jamais bloquer la fenêtre).
function Test-AppxPrete {
    if ($null -ne $Script:AppxListe) { return $true }
    if (-not $Script:TacheAppx) { Start-LectureAppx; return $false }
    if (-not $Script:TacheAppx.Async.IsCompleted) { return $false }
    try { $Script:AppxListe = @($Script:TacheAppx.PS.EndInvoke($Script:TacheAppx.Async) | ForEach-Object { [string]$_ }) } catch { $Script:AppxListe = @() }
    try { $Script:TacheAppx.PS.Dispose() } catch { }
    $Script:TacheAppx = $null
    return $true
}
function Test-AppxPresente([string]$Nom) {
    if ($null -eq $Script:AppxListe) {
        # Mode console ou application d'un réglage : lecture directe.
        try { $Script:AppxListe = @(Get-AppxPackage -AllUsers | ForEach-Object { $_.Name }) } catch { $Script:AppxListe = @() }
    }
    return (@($Script:AppxListe | Where-Object { $_ -like $Nom }).Count -gt 0)
}

# ---------------------------------------------------------------------------
# 6. Catalogues (dossier « catalogue »)
# ---------------------------------------------------------------------------
$fichiersCatalogue = 'MesReglages', 'WinUtil-Fonctions', 'WinUtil', 'DNS', 'WinUtil-Extras', 'Capet', 'Winaero', 'Services', 'Ultimate', 'Logiciels', 'Themes', 'Apercus'
foreach ($nomFichier in $fichiersCatalogue) {
    $chemin = "catalogue\$nomFichier.ps1"
    try {
        if ($Script:Integre) {
            $texte = Get-TexteInterne $chemin
            if ($null -eq $texte) { throw 'fichier absent du .exe' }
            . ([scriptblock]::Create($texte))
        } else { $chemin = Join-Path $Script:Racine $chemin; . $chemin }
    }
    catch {
        Write-Host "Impossible de charger $chemin : $($_.Exception.Message)" -ForegroundColor Red
        Write-Host 'Vérifie que le dossier « catalogue » est bien à côté de Tweakium.ps1.' -ForegroundColor Yellow
        # Lancé par le .exe : pas de console visible, l'erreur remonte à Demarrer.ps1 qui l'affiche dans une fenêtre.
        if ($Script:ModeExe) { throw "Impossible de charger $chemin : $($_.Exception.Message)" }
        Read-Host 'Entrée pour quitter' | Out-Null
        exit 1
    }
}

Write-Chrono 'catalogues chargés'
foreach ($t in $Script:Tweaks) { if (-not $t.Niveau) { $t.Niveau = 'S' } }

# Les services deviennent des réglages comme les autres (sauvegarde + annulation).
$Script:TweaksServices = @(
    foreach ($s in ($Script:CatalogueServices | Where-Object { $_.Niveau -ne 'C' } | Sort-Object { $_.Affiche })) {
        $action = if ($s.Cible -eq 4) { 'Désactiver' } elseif ($s.Cible -eq 3) { 'Manuel' } else { "Démarrage $($s.Cible)" }
        $risque = switch ($s.Niveau) {
            'S' { 'Sans risque pour ton usage.' }
            'A' { 'À ne couper que si tu n''utilises pas ce qui est décrit.' }
            default { 'Risqué : peut casser une fonction importante de Windows. Lis bien la description.' }
        }
        @{
            Id = 'SVC_' + $s.Nom; Categorie = 'Services'; Niveau = $s.Niveau; Impact = $action
            Nom = "$($s.Affiche)  ($($s.Nom))"
            Description = $s.Description + "`n`nAction : " + $(if ($s.Cible -eq 4) { 'démarrage Désactivé.' } else { 'démarrage Manuel (il ne démarre que si une appli en a besoin).' })
            Risque = $risque + $(if ($s.Casse) { "`nCe que ça casse : $($s.Casse)" } else { '' })
            Presets = @()
            Usages = @($s.Usages | Where-Object { $_ })
            Services = @(@{ Nom = $s.Nom; Start = $s.Cible })
            Redemarrage = $true
        }
    }
)

# Services indispensables : affichés pour information, jamais modifiables.
$Script:ServicesAGarder = @($Script:CatalogueServices | Where-Object { $_.Niveau -eq 'C' } | Sort-Object { $_.Affiche })
$Script:ParNomService = @{}
foreach ($s in $Script:CatalogueServices) { $Script:ParNomService[$s.Nom] = $s }

# ----- Classement par thème (catalogue\Themes.ps1) -----
# Chaque réglage garde sa source (pour la page Crédits) et est rangé par thème, toutes sources mélangées.
foreach ($t in $Script:Tweaks)           { $t.Source = 'Ma sélection' }
foreach ($t in $Script:CatalogueWinUtil) { $t.Source = 'WinUtil' }
foreach ($t in $Script:CatalogueCapet)   { $t.Source = 'CAPET' }
foreach ($t in $Script:CatalogueWinaero) { $t.Source = 'Winaero' }
foreach ($t in $Script:TweaksServices)   { $t.Source = 'Services' }
$Script:TousReglages = @(@($Script:Tweaks) + @($Script:CatalogueWinUtil) + @($Script:CatalogueCapet) + @($Script:CatalogueWinaero) | Where-Object { $_ -is [hashtable] -and $_.Id })
# Garde-fou : un réglage sans niveau valide passe en orange (confirmation demandée).
foreach ($t in ($Script:TousReglages + @($Script:TweaksServices))) { if (@('S', 'A', 'C') -notcontains [string]$t.Niveau) { $t.Niveau = 'A' } }
foreach ($u in $Script:CatalogueUltimate) { if (@('S', 'A', 'C') -notcontains [string]$u.Niveau) { $u.Niveau = 'A' } }
$Script:ParId = @{}
foreach ($t in ($Script:TousReglages + @($Script:TweaksServices))) { $t.Sources = @($t.Source); $Script:ParId[$t.Id] = $t }
# Les sources ne s'affichent plus à l'écran (elles sont dans la page Crédits).
$Script:MotifSource = '\s*\((Winaero|CAPET|WinUtil|Ultimate)\)\s*$'
foreach ($t in $Script:TousReglages) { if ($t.Nom) { $t.Nom = $t.Nom -replace $Script:MotifSource, '' } }

# ----- Détection du PC (lancée en arrière-plan dès le démarrage) ---------------------------
$Script:CodeDetection = {
    $m = @{}
    try { $gpu = @(Get-CimInstance -ClassName Win32_VideoController -ErrorAction Stop | ForEach-Object { [string]$_.Name }) } catch { $gpu = @() }
    $m.CartesGraphiques = $gpu
    $m.Nvidia = [bool]($gpu -match 'NVIDIA'); $m.AmdGpu = [bool]($gpu -match 'AMD|Radeon'); $m.IntelGpu = [bool]($gpu -match 'Intel')
    try { $cpu = Get-CimInstance -ClassName Win32_Processor -ErrorAction Stop | Select-Object -First 1 } catch { $cpu = $null }
    $m.Processeur = if ($cpu) { ([string]$cpu.Name).Trim() } else { '' }
    $m.IntelCpu = [bool]($m.Processeur -match 'Intel'); $m.AmdCpu = [bool]($m.Processeur -match 'AMD|Ryzen')
    $m.Portable = $false
    try { if (@(Get-CimInstance -ClassName Win32_Battery -ErrorAction Stop).Count) { $m.Portable = $true } } catch { }
    try { foreach ($t in @((Get-CimInstance -ClassName Win32_SystemEnclosure -ErrorAction Stop).ChassisTypes)) { if (@(8, 9, 10, 14, 30, 31, 32) -contains [int]$t) { $m.Portable = $true } } } catch { }
    try { $m.Bluetooth = [bool](@(Get-CimInstance -ClassName Win32_PnPEntity -Filter "PNPClass='Bluetooth'" -ErrorAction Stop).Count) } catch { $m.Bluetooth = $true }
    try { $m.Wifi = [bool](@(Get-NetAdapter -Physical -ErrorAction Stop | Where-Object { $_.PhysicalMediaType -match '802\.11' -or $_.InterfaceDescription -match 'Wi-?Fi|Wireless|WLAN' }).Count) } catch { $m.Wifi = $true }
    try { $m.Imprimante = [bool](@(Get-CimInstance -ClassName Win32_Printer -ErrorAction Stop | Where-Object { $_.Name -notmatch 'PDF|XPS|OneNote|Fax' }).Count) } catch { $m.Imprimante = $true }
    try { $m.Disques = @(Get-PhysicalDisk -ErrorAction Stop | ForEach-Object { "$($_.FriendlyName) ($($_.MediaType), $([Math]::Round($_.Size / 1GB)) Go)" }); $m.Hdd = [bool](@(Get-PhysicalDisk | Where-Object { $_.MediaType -eq 'HDD' }).Count) } catch { $m.Disques = @(); $m.Hdd = $true }
    try { $m.Edition = [string](Get-CimInstance -ClassName Win32_OperatingSystem -ErrorAction Stop).Caption } catch { $m.Edition = '' }
    $noms = New-Object System.Collections.Generic.List[string]
    foreach ($k in 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*', 'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*', 'HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*') {
        try { foreach ($x in @(Get-ItemProperty -Path $k -ErrorAction SilentlyContinue)) { if ($x.DisplayName) { $noms.Add([string]$x.DisplayName) } } } catch { }
    }
    $m.Applis = $noms.ToArray()
    return $m
}
$Script:TacheDetection = $null
$Script:Materiel = $null
function Start-DetectionMateriel {
    $ps = [PowerShell]::Create(); [void]$ps.AddScript($Script:CodeDetection)
    $Script:TacheDetection = @{ PS = $ps; Async = $ps.BeginInvoke() }
}
# Attend la détection si besoin (elle a presque toujours fini avant l'ouverture de la première page).
function Get-Materiel {
    if ($Script:Materiel) { return $Script:Materiel }
    if (-not $Script:TacheDetection) { Start-DetectionMateriel }
    try {
        $res = @($Script:TacheDetection.PS.EndInvoke($Script:TacheDetection.Async))
        if ($res.Count) { $o = $res[0]; if ($o.PSObject.BaseObject -is [hashtable]) { $o = $o.PSObject.BaseObject }; if ($o -is [hashtable]) { $Script:Materiel = $o } }
    } catch { }
    try { $Script:TacheDetection.PS.Dispose() } catch { }
    if (-not $Script:Materiel) { $Script:Materiel = @{ Nvidia = $true; AmdGpu = $true; IntelGpu = $true; IntelCpu = $true; AmdCpu = $true; Portable = $true; Bluetooth = $true; Wifi = $true; Imprimante = $true; Hdd = $true; Applis = @(); Inconnu = $true } }
    return $Script:Materiel
}
function Test-AppliInstallee([string]$Motif) { return [bool](@((Get-Materiel).Applis) -match $Motif) }

# Un réglage qui ne concerne pas ce PC renvoie la raison ; sinon $null. Les services ne sont jamais masqués :
# sans le matériel, les couper est justement sans risque.
$Script:CacheCompat = @{}
function Get-Incompatibilite($T) {
    if (-not $T -or $T.Id -like 'SVC_*') { return $null }
    if ($Script:CacheCompat.ContainsKey($T.Id)) { return $Script:CacheCompat[$T.Id] }
    $m = Get-Materiel
    $raison = $null
    $txt = "$($T.Id) $($T.Nom)"
    if ($m.Inconnu) { $raison = $null }
    elseif ($txt -match 'nvidia|nvcpl|geforce' -and -not $m.Nvidia) { $raison = 'Pas de carte graphique Nvidia sur ce PC.' }
    elseif ($txt -match 'radeon|adrenalin|\bAMD GPU\b' -and -not $m.AmdGpu) { $raison = 'Pas de carte graphique AMD sur ce PC.' }
    elseif ($txt -match 'ryzen' -and -not $m.AmdCpu) { $raison = 'Pas de processeur AMD Ryzen sur ce PC.' }
    elseif ($txt -match 'batterie|battery' -and -not $m.Portable) { $raison = 'Ce PC n''est pas un portable (pas de batterie).' }
    elseif ($txt -match 'bluetooth' -and -not $m.Bluetooth) { $raison = 'Pas de Bluetooth sur ce PC.' }
    elseif ($txt -match 'wi-?fi|wlan' -and -not $m.Wifi) { $raison = 'Pas de Wi-Fi sur ce PC.' }
    elseif ($txt -match 'chrome' -and -not (Test-AppliInstallee 'Google Chrome')) { $raison = 'Google Chrome n''est pas installé.' }
    elseif ($txt -match 'firefox' -and -not (Test-AppliInstallee 'Firefox')) { $raison = 'Firefox n''est pas installé.' }
    elseif ($txt -match '\bOffice\b|Microsoft 365' -and $txt -notmatch 'OfficeHub' -and -not (Test-AppliInstallee 'Microsoft (Office|365)')) { $raison = 'Microsoft Office n''est pas installé.' }
    elseif ($txt -match 'Logi' -and $txt -match 'Logi(tech|Block)' -and -not (Test-AppliInstallee 'Logi')) { $raison = 'Aucun logiciel Logitech installé.' }
    $Script:CacheCompat[$T.Id] = $raison
    return $raison
}
$Script:ToutAfficher = $false
function Set-ToutAfficher([bool]$Oui) {
    $Script:ToutAfficher = $Oui
    foreach ($pk in @($Script:PacksParNom.Values)) { Update-EtatPack $pk }
    foreach ($pg in $Script:Pages.Values) { if ($pg.Construite -and $pg.Lignes) { Update-Filtre $pg } }
}

Start-DetectionMateriel

# Doublons : on garde une seule ligne, qui affiche toutes les sources.
foreach ($id in $Script:Doublons.Keys) {
    $masque = $Script:ParId[$id]; $garde = $Script:ParId[$Script:Doublons[$id]]
    if (-not $masque -or -not $garde) { continue }
    $masque.Masque = $true
    if ($garde.Sources -notcontains $masque.Source) { $garde.Sources += $masque.Source }
}

# Moins de pages : Explorateur rejoint Interface, Réseau rejoint Confidentialité.
$Script:FusionsThemes = @{ 'Explorateur' = 'Interface'; 'Réseau' = 'Confidentialité et réseau'; 'Confidentialité' = 'Confidentialité et réseau' }
$Script:IntrosFusion = @{ 'Interface' = 'Apparence, barre des tâches, menu Démarrer, explorateur de fichiers et clic droit.'; 'Confidentialité et réseau' = 'Télémétrie, pubs, pistage, connexion et DNS.' }
$nouveauxThemes = [ordered]@{}
foreach ($k in $Script:Themes.Keys) {
    $cible = if ($Script:FusionsThemes.ContainsKey($k)) { $Script:FusionsThemes[$k] } else { $k }
    $th = $Script:Themes[$k]
    if (-not $nouveauxThemes.Contains($cible)) { $nouveauxThemes[$cible] = @{ Glyphe = $th.Glyphe; Intro = $(if ($Script:IntrosFusion.ContainsKey($cible)) { $Script:IntrosFusion[$cible] } else { $th.Intro }); Sections = [ordered]@{} } }
    foreach ($sec in $th.Sections.Keys) { $nouveauxThemes[$cible].Sections[$sec] = $th.Sections[$sec] }
}
$Script:Themes = $nouveauxThemes
function Get-Classement([string]$Id) {
    $c = Get-ClassementBrut $Id
    $th, $sec = $c -split '\|', 2
    if ($Script:FusionsThemes.ContainsKey($th)) { return "$($Script:FusionsThemes[$th])|$sec" }
    return $c
}
function Get-ClassementBrut([string]$Id) {
    if ($Script:ThemeParId.ContainsKey($Id)) { return $Script:ThemeParId[$Id] }
    if ($Id -like 'WU_DNS_*') { return 'Réseau|DNS' }
    if ($Id -like 'WU_WPFAppx*' -or $Id -like 'CAP_Appx_*') { return 'Applis Windows|Supprimer des applis' }
    if ($Id -like 'WA_Retirer*') { return 'Explorateur|Menu clic droit' }
    return 'Applis Windows|Divers'
}

$Script:Catalogues = [ordered]@{}
foreach ($th in $Script:Themes.Keys) { $Script:Catalogues[$th] = New-Object System.Collections.ArrayList }
foreach ($t in $Script:TousReglages) {
    $theme, $section = (Get-Classement $t.Id) -split '\|', 2
    $t.Theme = $theme; $t.Section = $section; $t.CleSection = "$theme|$section"
    if ($t.Masque) { continue }
    if (-not $Script:Catalogues.Contains($theme)) { $Script:Catalogues[$theme] = New-Object System.Collections.ArrayList }
    [void]$Script:Catalogues[$theme].Add($t)
}
$Script:Catalogues['Services'] = $Script:TweaksServices

# Scripts Ultimate : rangés eux aussi par thème (ou dans Outils).
foreach ($u in $Script:CatalogueUltimate) {
    $theme, $section = (Get-Classement ('ULT:' + $u.Fichier)) -split '\|', 2
    if ($theme -eq 'Applis Windows' -and $section -eq 'Divers') { $theme = 'Outils'; $section = 'Divers' }
    $u.Theme = $theme; $u.Section = $section; $u.CleSection = "$theme|$section"; $u.Source = 'Ultimate'
}

$Script:NomsNiveau    = @{ S = 'Sûr'; A = 'Attention'; C = 'Risqué' }
$Script:CouleursNiveau = @{ S = '#7FD1B9'; A = '#F2C14E'; C = '#F28B82' }

# ---------------------------------------------------------------------------
# 7. Moteur : appliquer, annuler, statut
# ---------------------------------------------------------------------------
function Get-OperationsRegistre($T) {
    $ops = @()
    if ($T.Registre) { $ops += $T.Registre }
    if ($T.RegistreDynamique) {
        foreach ($o in @(& $T.RegistreDynamique)) { $o.Tolerant = $true; $ops += $o }
    }
    foreach ($s in @($T.Services)) {
        if (-not $s) { continue }
        $cle = "HKLM:\SYSTEM\CurrentControlSet\Services\$($s.Nom)"
        if (Test-Path -LiteralPath $cle) {
            $o = RegVal $cle 'Start' $s.Start; $o.Tolerant = $true; $o.Service = $s.Nom; $ops += $o
        } else { Write-Journal "  Service $($s.Nom) absent de ce Windows, ignoré." }
    }
    return $ops
}

function Set-Operation($o) {
    try {
        if ($o.Type -eq 'Supprimer') { Remove-ValeurRegistre $o.Chemin $o.Nom }
        else { Set-ValeurRegistre $o.Chemin $o.Nom $o.Valeur $o.Type }
    } catch {
        if ($o.Service) {
            try { if (Set-DemarrageServiceTI $o.Service ([int]$o.Valeur)) { return } } catch { }
        }
        # Un périphérique ou un service protégé ne doit pas bloquer tout le réglage.
        if ($o.Tolerant) { Write-Journal "  Ignoré (accès refusé) : $($o.Chemin)\$($o.Nom)" 'Attention' }
        else { throw }
    }
}

function Get-StatutTweak($T) {
    if ($Script:Etat.ContainsKey($T.Id)) { return 'Appliqué' }
    if ($T.Appx) { if (Test-AppxPresente $T.Appx) { return 'Installée' } else { return 'Absente' } }
    if ($T.Irreversible) { return '' }
    $statiques = @()
    if ($T.Registre) { $statiques += $T.Registre }
    $servicesPresents = 0
    foreach ($s in @($T.Services)) {
        if (-not $s) { continue }
        $cle = "HKLM:\SYSTEM\CurrentControlSet\Services\$($s.Nom)"
        if (Test-Path -LiteralPath $cle) { $servicesPresents++; $statiques += (RegVal $cle 'Start' $s.Start) }
    }
    if (@($T.Services | Where-Object { $_ }).Count -gt 0 -and $servicesPresents -eq 0 -and -not $T.Registre) { return 'Absent' }
    if ($statiques.Count -gt 0 -and -not $T.Appliquer -and -not $T.RegistreDynamique -and -not $T.Fonctions) {
        $tous = $true
        foreach ($o in $statiques) { if (-not (Test-Operation $o)) { $tous = $false; break } }
        if ($tous) { return 'Déjà en place' }
    }
    return 'Non appliqué'
}

function Enable-Fonctions($T, $Donnees) {
    $Donnees.Activees = @()
    foreach ($f in @($T.Fonctions)) {
        if (-not $f) { continue }
        if ($Script:Simulation) { Write-Journal "  (simulation) activation de la fonction Windows $f"; continue }
        $etatF = $null
        try { $etatF = Get-WindowsOptionalFeature -Online -FeatureName $f -ErrorAction SilentlyContinue } catch { }
        if (-not $etatF) { Write-Journal "  Fonction $f absente de ce Windows, ignorée." 'Attention'; continue }
        if ($etatF.State -eq 'Enabled') { Write-Journal "  $f est déjà active."; continue }
        Write-Journal "  Activation de $f (peut prendre plusieurs minutes)..."
        Enable-WindowsOptionalFeature -Online -FeatureName $f -All -NoRestart | Out-Null
        $Donnees.Activees += $f
        Save-Etat
    }
}

function Disable-Fonctions($Donnees) {
    foreach ($f in @($Donnees.Activees)) {
        if (-not $f) { continue }
        if ($Script:Simulation) { Write-Journal "  (simulation) désactivation de $f"; continue }
        Write-Journal "  Désactivation de $f..."
        try { Disable-WindowsOptionalFeature -Online -FeatureName $f -NoRestart | Out-Null }
        catch { Write-Journal "  Impossible de désactiver $f : $($_.Exception.Message)" 'Attention' }
    }
}

function Remove-ApplisAppx([string]$Nom) {
    if ($Script:Simulation) { Write-Journal "  (simulation) désinstallation de $Nom"; return }
    $paquets = @(Get-AppxPackage -AllUsers -Name $Nom -ErrorAction SilentlyContinue)
    if ($paquets.Count -eq 0) { Write-Journal "  $Nom n'est pas installée." }
    foreach ($p in $paquets) {
        try { Remove-AppxPackage -Package $p.PackageFullName -AllUsers -ErrorAction Stop; Write-Journal "  Supprimée : $($p.Name)" }
        catch { Write-Journal "  $($p.Name) : $($_.Exception.Message)" 'Attention' }
    }
    # Empêche aussi sa réinstallation automatique pour les nouveaux comptes.
    foreach ($p in @(Get-AppxProvisionedPackage -Online -ErrorAction SilentlyContinue | Where-Object { $_.DisplayName -like $Nom })) {
        try { Remove-AppxProvisionedPackage -Online -PackageName $p.PackageName -ErrorAction Stop | Out-Null } catch { }
    }
    $Script:AppxListe = $null
}

function Invoke-Tweak($T) {
    if ($Script:Etat.ContainsKey($T.Id)) {
        Write-Journal "« $($T.Nom) » est déjà appliqué par l'outil. Annule-le d'abord pour le refaire." 'Attention'
        return
    }
    if ($T.Fournisseur) {
        $autre = @($Script:Etat.Keys | Where-Object { $_ -like 'WU_DNS_*' })
        if ($autre.Count) { throw "Un autre DNS est déjà appliqué par l'outil ($($autre -join ', ')). Annule-le d'abord." }
    }
    Write-Journal "Application : $($T.Nom)"
    $ops = @(Get-OperationsRegistre $T)

    # 1) On sauvegarde tout AVANT d'écrire, et on enregistre l'état tout de suite :
    #    même si une étape plante au milieu, « Annuler » saura tout remettre.
    $donnees = @{}
    if (-not $T.Irreversible) {
        $sauvegardes = @()
        foreach ($o in $ops) { $sauvegardes += (Get-SauvegardeRegistre $o.Chemin $o.Nom) }
        $Script:Etat[$T.Id] = [pscustomobject]@{ Date = (Get-Date).ToString('s'); Registre = $sauvegardes; Donnees = $donnees }
        Save-Etat
    }

    # 2) Écritures
    foreach ($o in $ops) { Set-Operation $o }
    if (-not $Script:Simulation) {
        foreach ($s in @($T.Services)) {
            if ($s -and $s.Start -eq 4) { Stop-Service -Name $s.Nom -Force -ErrorAction SilentlyContinue }
        }
    }
    if ($T.Fonctions) { Enable-Fonctions $T $donnees }
    if ($T.Appx) { Remove-ApplisAppx $T.Appx }
    if ($T.Appliquer) {
        if ($Script:Simulation) { Write-Journal "  (simulation) script : $($T.Nom)" }
        else {
            # Les scripts de WinUtil sont écrits pour continuer malgré les petites erreurs.
            if ($T.Id -like 'WU_*') { $ErrorActionPreference = 'Continue' }
            $null = & $T.Appliquer $donnees
            $ErrorActionPreference = 'Stop'
        }
    }
    if (-not $T.Irreversible) { Save-Etat }
    Write-Journal "OK : $($T.Nom)" 'OK'
}

function Undo-Tweak($T) {
    if (-not $Script:Etat.ContainsKey($T.Id)) {
        Write-Journal "« $($T.Nom) » n'a pas été appliqué par l'outil : rien à annuler." 'Attention'
        return
    }
    Write-Journal "Annulation : $($T.Nom)"
    $entree = $Script:Etat[$T.Id]
    $sauvegardes = @($entree.Registre)
    [array]::Reverse($sauvegardes)
    foreach ($s in $sauvegardes) {
        if (-not $s) { continue }
        try { Restore-ValeurRegistre $s }
        catch {
            $service = if ($s.Nom -eq 'Start' -and $s.Existait -and $s.Chemin -like '*\Services\*') { Split-Path -Leaf $s.Chemin } else { $null }
            $fait = $false
            if ($service) { try { $fait = Set-DemarrageServiceTI $service ([int]$s.Valeur) } catch { } }
            if (-not $fait) { Write-Journal "  Impossible de remettre $($s.Chemin)\$($s.Nom) : $($_.Exception.Message)" 'Attention' }
        }
    }
    if ($T.Annuler) {
        if ($Script:Simulation) { Write-Journal "  (simulation) script d'annulation : $($T.Nom)" }
        else {
            if ($T.Id -like 'WU_*') { $ErrorActionPreference = 'Continue' }
            $null = & $T.Annuler $entree.Donnees
            $ErrorActionPreference = 'Stop'
        }
    }
    if ($T.Fonctions -and $entree.Donnees) { Disable-Fonctions $entree.Donnees }
    if (-not $Script:Simulation) {
        foreach ($s in $sauvegardes) {
            if ($s -and $s.Nom -eq 'Start' -and $s.Chemin -like '*\Services\*' -and $s.Existait -and [int]$s.Valeur -eq 2) {
                Start-Service -Name (Split-Path -Leaf $s.Chemin) -ErrorAction SilentlyContinue
            }
        }
    }
    $Script:Etat.Remove($T.Id)
    Save-Etat
    Write-Journal "Annulé : $($T.Nom)" 'OK'
}

function New-PointRestauration {
    if ($Script:Simulation) { Write-Journal '(simulation) Point de restauration non créé.'; return $true }
    Write-Journal 'Création du point de restauration (jusqu''à une minute)...'
    $cle = 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore'
    $frequence = Get-SauvegardeRegistre $cle 'SystemRestorePointCreationFrequency'
    try {
        Enable-ComputerRestore -Drive "$env:SystemDrive\"
        # Windows refuse plus d'un point par 24 h par défaut : on lève la limite le temps de la création.
        Set-ValeurRegistre $cle 'SystemRestorePointCreationFrequency' 0 'DWord'
        Checkpoint-Computer -Description ("Tweakium " + (Get-Date -Format 'yyyy-MM-dd HH:mm')) -RestorePointType MODIFY_SETTINGS
        Write-Journal 'Point de restauration créé.' 'OK'
        return $true
    } catch {
        Write-Journal "Point de restauration impossible : $($_.Exception.Message)" 'Erreur'
        return $false
    } finally {
        try { Restore-ValeurRegistre $frequence } catch { }
    }
}

function Restart-Explorateur {
    if ($Script:Simulation) { return }
    Write-Journal 'Redémarrage de l''explorateur pour afficher les changements...'
    Stop-Process -Name explorer -Force -ErrorAction SilentlyContinue
}

# Texte de la question posée pour chaque élément orange ou rouge.
function Get-TexteConfirmation($T) {
    $titre = if ($T.Niveau -eq 'C') { 'RISQUÉ' } else { 'ATTENTION' }
    $txt = "[$titre]  $($T.Nom)`n`n$($T.Description)`n`nRisque : $($T.Risque)"
    if ($T.Irreversible) { $txt += "`n`nCe réglage NE PEUT PAS être annulé par l'outil (le point de restauration reste possible)." }
    else { $txt += "`n`nAnnulable ensuite avec le bouton « Annuler »." }
    $txt += "`n`nOui = l'appliquer     Non = le passer     Annuler = tout arrêter"
    return $txt
}

# $Confirmer : question oui/non.  $Choisir : renvoie 'Oui', 'Non' ou 'Stop' pour un élément risqué.
function Invoke-Selection([object[]]$Liste, [scriptblock]$Confirmer, [scriptblock]$Choisir) {
    $Liste = @($Liste | Where-Object { -not $Script:Etat.ContainsKey($_.Id) -or $_.Irreversible })
    if ($Liste.Count -eq 0) { Write-Journal 'Rien de nouveau à appliquer.' 'Attention'; return }

    # Chaque élément « Attention » ou « Risqué » est proposé un par un.
    $retenus = @()
    foreach ($t in $Liste) {
        if ($t.Niveau -eq 'A' -or $t.Niveau -eq 'C') {
            $reponse = & $Choisir $t
            if ($reponse -eq 'Stop') { Write-Journal 'Arrêt demandé : rien n''a été modifié.' 'Attention'; return }
            if ($reponse -ne 'Oui') { Write-Journal "Passé (tu as répondu non) : $($t.Nom)"; continue }
        }
        $retenus += $t
    }
    $Liste = $retenus
    if ($Liste.Count -eq 0) { Write-Journal 'Rien à appliquer.' 'Attention'; return }

    if (-not (New-PointRestauration)) {
        if (-not (& $Confirmer "Le point de restauration n'a pas pu être créé.`nLes réglages annulables le restent un par un.`n`nContinuer quand même ?")) {
            Write-Journal 'Arrêt : rien n''a été modifié.' 'Attention'
            return
        }
    }
    $Script:ExplorateurDemande = $false
    $erreurs = 0; $redemarrage = $false; $explorateur = $false
    foreach ($t in $Liste) {
        try {
            Invoke-Tweak $t
            if ($t.Redemarrage) { $redemarrage = $true }
            if ($t.Explorateur) { $explorateur = $true }
        } catch {
            $erreurs++
            Write-Journal "ÉCHEC : $($t.Nom) : $($_.Exception.Message). Tu peux cliquer sur Annuler pour remettre ce qui a été modifié." 'Erreur'
        }
    }
    if ($explorateur -or $Script:ExplorateurDemande) { Restart-Explorateur }
    Write-Journal ("Terminé : {0} réglage(s), {1} erreur(s)." -f $Liste.Count, $erreurs) $(if ($erreurs) { 'Attention' } else { 'OK' })
    if ($redemarrage) { Write-Journal 'Redémarre le PC pour que tout soit pris en compte.' 'Attention' }
}

function Undo-Selection([object[]]$Liste) {
    $Liste = @($Liste)
    [array]::Reverse($Liste)   # ordre inverse : USB/PCIe avant le plan d'alimentation, etc.
    $explorateur = $false
    foreach ($t in $Liste) {
        try { Undo-Tweak $t; if ($t.Explorateur) { $explorateur = $true } }
        catch { Write-Journal "ÉCHEC de l'annulation : $($t.Nom) : $($_.Exception.Message)" 'Erreur' }
    }
    if ($explorateur) { Restart-Explorateur }
    Write-Journal 'Annulation terminée. Redémarre le PC si un des réglages le demandait.' 'OK'
}

function Start-ScriptUltimate($U) {
    $chemin = Join-Path (Get-DossierUltimate) $U.Fichier
    if (-not (Test-Path -LiteralPath $chemin)) { Write-Journal "Script introuvable : $chemin" 'Erreur'; return }
    if ($Script:Simulation) { Write-Journal "(simulation) Ultimate non lancé : $($U.Nom)"; return }
    Write-Journal "Ultimate : $($U.Nom) s'ouvre dans une fenêtre à part. Suis son menu."
    Start-Process -FilePath 'powershell.exe' -WorkingDirectory (Split-Path -Parent $chemin) `
        -ArgumentList @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$chemin`"")
}

function Get-CommandeWinget([string[]]$Ids, [string]$Verbe) {
    $liste = ($Ids | ForEach-Object { "'" + ($_ -replace "'", "''") + "'" }) -join ', '
    $extra = if ($Verbe -eq 'install') { '--accept-package-agreements' } else { '' }
    $code = @'
if (-not (Get-Command winget.exe -ErrorAction SilentlyContinue)) {
    Write-Host "winget est introuvable. Onglet Outils : « Installer ou réparer winget »." -ForegroundColor Red
} else {
    foreach ($i in @(__IDS__)) {
        Write-Host "`n=== $i ===" -ForegroundColor Cyan
        # Les applis du Microsoft Store ont un identifiant « msstore:XXXX » dans le catalogue.
        if ($i -like 'msstore:*') { winget __VERBE__ --id $i.Substring(8) -e --source msstore --accept-source-agreements __EXTRA__ }
        else { winget __VERBE__ --id $i -e --source winget --accept-source-agreements __EXTRA__ }
    }
    Write-Host "`nTerminé." -ForegroundColor Green
}
'@
    return $code.Replace('__IDS__', $liste).Replace('__VERBE__', $Verbe).Replace('__EXTRA__', $extra)
}

$Script:Etat = Read-Etat

# ---------------------------------------------------------------------------
# 8. Mode console
# ---------------------------------------------------------------------------
function Start-ListeConsole([string]$Titre, [object[]]$Liste) {
    $confirmer = { param($msg) (Read-Host "$msg (o/n)") -match '^[oOyY]' }
    $choisir = {
        param($t)
        Write-Host ''
        Write-Host (Get-TexteConfirmation $t) -ForegroundColor $(if ($t.Niveau -eq 'C') { 'Red' } else { 'Yellow' })
        $r = Read-Host 'o = oui, n = non, s = tout arrêter'
        if ($r -match '^[oOyY]') { 'Oui' } elseif ($r -match '^[sS]') { 'Stop' } else { 'Non' }
    }
    while ($true) {
        Clear-Host
        Write-Host "TWEAKIUM $Script:Version : $Titre" -ForegroundColor Cyan -NoNewline
        if ($Script:Simulation) { Write-Host '   [SIMULATION : rien n''est écrit]' -ForegroundColor Yellow } else { Write-Host '' }
        $categorie = ''
        for ($i = 0; $i -lt $Liste.Count; $i++) {
            $t = $Liste[$i]
            $groupe = if ($t.Section) { $t.Section } else { $t.Categorie }
            if ($groupe -ne $categorie) { $categorie = $groupe; Write-Host "`n  $categorie" -ForegroundColor Cyan }
            $statut = Get-StatutTweak $t
            $couleur = switch ($t.Niveau) { 'A' { 'Yellow' } 'C' { 'Red' } default { 'Gray' } }
            if ($statut -eq 'Appliqué') { $couleur = 'Green' }
            Write-Host ('  {0,3}. {1,-58} {2,-10} {3,-14} {4}' -f ($i + 1), $t.Nom, $Script:NomsNiveau[$t.Niveau], ($t.Sources -join '+'), $statut) -ForegroundColor $couleur
        }
        Write-Host "`n  a 1,3,5  appliquer     u 2,4  annuler     i 7  explications     q  retour"
        Write-Host '  r  cocher le profil Recommandé de cette page   g  profil Agressif'
        $saisie = (Read-Host '>').Trim()
        if ($saisie -eq 'q') { return }
        $choix = @()
        if ($saisie -match '^[aui]\s+([\d,\s]+)$') {
            foreach ($n in ($Matches[1] -split '[,\s]+' | Where-Object { $_ })) {
                $k = [int]$n - 1
                if ($k -ge 0 -and $k -lt $Liste.Count) { $choix += $Liste[$k] }
            }
        }
        switch -Regex ($saisie) {
            '^a\s' { Invoke-Selection $choix $confirmer $choisir; Read-Host 'Entrée pour continuer' | Out-Null }
            '^u\s' { Undo-Selection $choix; Read-Host 'Entrée pour continuer' | Out-Null }
            '^i\s' {
                foreach ($t in $choix) {
                    Write-Host "`n$($t.Nom)  [$($Script:NomsNiveau[$t.Niveau])]" -ForegroundColor Cyan
                    Write-Host $t.Description
                    Write-Host "Risque : $($t.Risque)" -ForegroundColor Yellow
                }
                Read-Host "`nEntrée pour continuer" | Out-Null
            }
            '^[rg]$' {
                $nom = if ($saisie -eq 'r') { 'Recommande' } else { 'Agressif' }
                $sel = @($Liste | Where-Object { $_.Presets -contains $nom })
                if ($sel.Count -and (& $confirmer "Appliquer les $($sel.Count) réglages du preset $nom ?")) { Invoke-Selection $sel $confirmer $choisir }
                Read-Host 'Entrée pour continuer' | Out-Null
            }
        }
    }
}

function Start-ModeConsole {
    while ($true) {
        Clear-Host
        Write-Host "TWEAKIUM $Script:Version" -ForegroundColor Cyan
        $cles = @($Script:Catalogues.Keys)
        for ($i = 0; $i -lt $cles.Count; $i++) { Write-Host ('  {0,2}. {1} ({2})' -f ($i + 1), $cles[$i], @($Script:Catalogues[$cles[$i]]).Count) }
        Write-Host "  (Scripts Ultimate, Logiciels et Outils : utilise la fenêtre graphique.)"
        Write-Host "`n  q. Quitter"
        $r = (Read-Host '>').Trim()
        if ($r -eq 'q') { return }
        if ($r -match '^\d+$' -and [int]$r -ge 1 -and [int]$r -le $cles.Count) { Start-ListeConsole $cles[[int]$r - 1] @($Script:Catalogues[$cles[[int]$r - 1]]) }
    }
}

if ($Console) { Start-ModeConsole; exit }

# ---------------------------------------------------------------------------
# 9. Interface graphique (WPF) : barre latérale, pages, cartes, interrupteurs
# ---------------------------------------------------------------------------
try {
    Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase
} catch {
    Write-Host 'Interface graphique indisponible, passage en mode console.' -ForegroundColor Yellow
    Start-ModeConsole; exit
}

$Script:C = @{
    Fond = '#0E1014'; Barre = '#12151B'; Surface = '#171A21'; Carte = '#1B1F27'; Survol = '#222733'; Bord = '#272D39'
    Texte = '#E9EBF1'; Sous = '#B6BDCA'; Discret = '#8C95A8'; Accent = '#7C6CFF'; Vert = '#3DDC97'; Orange = '#FFB547'; Rouge = '#FF6B6B'; Bleu = '#6CB4FF'
}
$Script:CouleursNiveau = @{ S = $Script:C.Vert; A = $Script:C.Orange; C = $Script:C.Rouge }

[xml]$xaml = @'
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Tweakium" Width="1440" Height="900" MinWidth="1100" MinHeight="680"
        WindowStartupLocation="CenterScreen" Background="#0E1014" Foreground="#E9EBF1"
        FontFamily="Segoe UI Variable Text, Segoe UI" FontSize="13" UseLayoutRounding="True"
        TextOptions.TextFormattingMode="Display">
  <Window.Resources>
    <FontFamily x:Key="Icones">Segoe Fluent Icons, Segoe MDL2 Assets</FontFamily>

    <!-- Boutons -->
    <Style x:Key="Bouton" TargetType="Button">
      <Setter Property="Foreground" Value="#F1F3F8"/>
      <Setter Property="Background" Value="#2C3342"/>
      <Setter Property="BorderBrush" Value="#454E63"/>
      <Setter Property="Padding" Value="14,7"/>
      <Setter Property="Margin" Value="0,0,8,0"/>
      <Setter Property="Cursor" Value="Hand"/>
      <Setter Property="FontSize" Value="13"/>
      <Setter Property="Template">
        <Setter.Value>
          <ControlTemplate TargetType="Button">
            <Grid>
              <Border x:Name="b" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="1" CornerRadius="8"/>
              <Border x:Name="h" Background="White" CornerRadius="8" Opacity="0"/>
              <ContentPresenter Margin="{TemplateBinding Padding}" HorizontalAlignment="Center" VerticalAlignment="Center"/>
            </Grid>
            <ControlTemplate.Triggers>
              <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="h" Property="Opacity" Value="0.07"/></Trigger>
              <Trigger Property="IsPressed" Value="True"><Setter TargetName="h" Property="Opacity" Value="0.14"/></Trigger>
              <Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value="0.35"/></Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
    <Style TargetType="Button" BasedOn="{StaticResource Bouton}"/>
    <Style x:Key="BoutonAccent" TargetType="Button" BasedOn="{StaticResource Bouton}">
      <Setter Property="Background" Value="#7C6CFF"/>
      <Setter Property="BorderBrush" Value="#8F81FF"/>
      <Setter Property="Foreground" Value="White"/>
      <Setter Property="FontWeight" Value="SemiBold"/>
    </Style>
    <Style x:Key="BoutonDanger" TargetType="Button" BasedOn="{StaticResource Bouton}">
      <Setter Property="Background" Value="#3A1E24"/>
      <Setter Property="BorderBrush" Value="#6A3440"/>
      <Setter Property="Foreground" Value="#FFA3A3"/>
    </Style>
    <Style x:Key="BoutonIcone" TargetType="Button" BasedOn="{StaticResource Bouton}">
      <Setter Property="Background" Value="Transparent"/>
      <Setter Property="BorderBrush" Value="Transparent"/>
      <Setter Property="Foreground" Value="#C9CFDB"/>
      <Setter Property="Padding" Value="8"/>
      <Setter Property="Margin" Value="0"/>
      <Setter Property="FontFamily" Value="{StaticResource Icones}"/>
      <Setter Property="FontSize" Value="14"/>
    </Style>

    <!-- Interrupteur (CheckBox) -->
    <Style TargetType="CheckBox">
      <Setter Property="Cursor" Value="Hand"/>
      <Setter Property="Foreground" Value="#E9EBF1"/>
      <Setter Property="VerticalAlignment" Value="Center"/>
      <Setter Property="Template">
        <Setter.Value>
          <ControlTemplate TargetType="CheckBox">
            <Grid Background="Transparent">
              <Grid.ColumnDefinitions><ColumnDefinition Width="Auto"/><ColumnDefinition Width="*"/></Grid.ColumnDefinitions>
              <Border x:Name="piste" Width="40" Height="22" CornerRadius="11" Background="#232833" BorderBrush="#3A4252" BorderThickness="1" VerticalAlignment="Center">
                <Ellipse x:Name="pouce" Width="12" Height="12" Fill="#8A93A6" HorizontalAlignment="Left" Margin="5,0,0,0"/>
              </Border>
              <ContentPresenter Grid.Column="1" Margin="10,0,0,0" VerticalAlignment="Center"/>
            </Grid>
            <ControlTemplate.Triggers>
              <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="piste" Property="BorderBrush" Value="#5A647C"/></Trigger>
              <Trigger Property="IsChecked" Value="True">
                <Setter TargetName="piste" Property="Background" Value="#7C6CFF"/>
                <Setter TargetName="piste" Property="BorderBrush" Value="#7C6CFF"/>
                <Setter TargetName="pouce" Property="Fill" Value="White"/>
                <Setter TargetName="pouce" Property="Width" Value="14"/>
                <Setter TargetName="pouce" Property="Height" Value="14"/>
                <Setter TargetName="pouce" Property="HorizontalAlignment" Value="Right"/>
                <Setter TargetName="pouce" Property="Margin" Value="0,0,4,0"/>
              </Trigger>
              <Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value="0.35"/></Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>

    <!-- Navigation -->
    <Style x:Key="Nav" TargetType="RadioButton">
      <Setter Property="Foreground" Value="#C2C8D4"/>
      <Setter Property="Cursor" Value="Hand"/>
      <Setter Property="Margin" Value="0,1"/>
      <Setter Property="GroupName" Value="Navigation"/>
      <Setter Property="Template">
        <Setter.Value>
          <ControlTemplate TargetType="RadioButton">
            <Grid>
              <Border x:Name="b" Background="Transparent" CornerRadius="8" Padding="12,9">
                <ContentPresenter/>
              </Border>
              <Border x:Name="barre" Width="3" Height="16" CornerRadius="2" Background="#7C6CFF" HorizontalAlignment="Left" Visibility="Hidden"/>
            </Grid>
            <ControlTemplate.Triggers>
              <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="b" Property="Background" Value="#1A1E26"/></Trigger>
              <Trigger Property="IsChecked" Value="True">
                <Setter TargetName="b" Property="Background" Value="#1F2330"/>
                <Setter TargetName="barre" Property="Visibility" Value="Visible"/>
                <Setter Property="Foreground" Value="#FFFFFF"/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>

    <!-- Puces de filtre -->
    <Style x:Key="Puce" TargetType="RadioButton">
      <Setter Property="Foreground" Value="#C2C8D4"/>
      <Setter Property="Cursor" Value="Hand"/>
      <Setter Property="Margin" Value="0,0,6,0"/>
      <Setter Property="Template">
        <Setter.Value>
          <ControlTemplate TargetType="RadioButton">
            <Border x:Name="b" Background="#181C23" BorderBrush="#2A303C" BorderThickness="1" CornerRadius="14" Padding="12,5">
              <ContentPresenter VerticalAlignment="Center"/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="b" Property="BorderBrush" Value="#4A5266"/></Trigger>
              <Trigger Property="IsChecked" Value="True">
                <Setter TargetName="b" Property="Background" Value="#2A2550"/>
                <Setter TargetName="b" Property="BorderBrush" Value="#7C6CFF"/>
                <Setter Property="Foreground" Value="#FFFFFF"/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>

    <!-- Recherche -->
    <Style x:Key="Recherche" TargetType="TextBox">
      <Setter Property="Foreground" Value="#E9EBF1"/>
      <Setter Property="CaretBrush" Value="#E9EBF1"/>
      <Setter Property="FontSize" Value="13"/>
      <Setter Property="Template">
        <Setter.Value>
          <ControlTemplate TargetType="TextBox">
            <Border x:Name="b" Background="#171A21" BorderBrush="#2A303C" BorderThickness="1" CornerRadius="9" Padding="10,0">
              <Grid>
                <Grid.ColumnDefinitions><ColumnDefinition Width="Auto"/><ColumnDefinition Width="*"/></Grid.ColumnDefinitions>
                <TextBlock Text="&#xE721;" FontFamily="{StaticResource Icones}" Foreground="#8C95A8" VerticalAlignment="Center" Margin="0,0,8,0"/>
                <TextBlock x:Name="indice" Grid.Column="1" Text="{TemplateBinding Tag}" Foreground="#8C95A8" VerticalAlignment="Center" IsHitTestVisible="False" Visibility="Collapsed"/>
                <ScrollViewer x:Name="PART_ContentHost" Grid.Column="1" VerticalAlignment="Center"/>
              </Grid>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property="Text" Value=""><Setter TargetName="indice" Property="Visibility" Value="Visible"/></Trigger>
              <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="b" Property="BorderBrush" Value="#7C6CFF"/></Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>

    <!-- Barres de défilement fines -->
    <Style TargetType="ScrollBar">
      <Setter Property="Width" Value="8"/>
      <Setter Property="MinWidth" Value="8"/>
      <Setter Property="Background" Value="Transparent"/>
      <Setter Property="Template">
        <Setter.Value>
          <ControlTemplate TargetType="ScrollBar">
            <Track x:Name="PART_Track" IsDirectionReversed="True">
              <Track.Thumb>
                <Thumb>
                  <Thumb.Template>
                    <ControlTemplate TargetType="Thumb"><Border CornerRadius="4" Background="#343B4A" Margin="1,2"/></ControlTemplate>
                  </Thumb.Template>
                </Thumb>
              </Track.Thumb>
            </Track>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
      <Style.Triggers>
        <Trigger Property="Orientation" Value="Horizontal">
          <Setter Property="Width" Value="Auto"/>
          <Setter Property="MinWidth" Value="0"/>
          <Setter Property="Height" Value="8"/>
          <Setter Property="Template">
            <Setter.Value>
              <ControlTemplate TargetType="ScrollBar">
                <Track x:Name="PART_Track">
                  <Track.Thumb>
                    <Thumb>
                      <Thumb.Template>
                        <ControlTemplate TargetType="Thumb"><Border CornerRadius="4" Background="#343B4A" Margin="2,1"/></ControlTemplate>
                      </Thumb.Template>
                    </Thumb>
                  </Track.Thumb>
                </Track>
              </ControlTemplate>
            </Setter.Value>
          </Setter>
        </Trigger>
      </Style.Triggers>
    </Style>

    <Style TargetType="ToolTip">
      <Setter Property="Background" Value="#232833"/>
      <Setter Property="Foreground" Value="#E9EBF1"/>
      <Setter Property="BorderBrush" Value="#3A4252"/>
    </Style>
  </Window.Resources>

  <Grid>
    <Grid.ColumnDefinitions>
      <ColumnDefinition Width="256"/>
      <ColumnDefinition Width="*"/>
      <ColumnDefinition x:Name="ColonneDetail" Width="370"/>
    </Grid.ColumnDefinitions>

    <!-- Barre latérale -->
    <Border Grid.Column="0" Background="#12151B" BorderBrush="#1F242E" BorderThickness="0,0,1,0">
      <DockPanel Margin="14,18,14,14">
        <StackPanel DockPanel.Dock="Top" Orientation="Horizontal" Margin="6,0,0,22">
          <Border Width="38" Height="38" CornerRadius="11">
            <Border.Background>
              <LinearGradientBrush StartPoint="0,0" EndPoint="1,1">
                <GradientStop Color="#8F7CFF" Offset="0"/>
                <GradientStop Color="#3FB6FF" Offset="1"/>
              </LinearGradientBrush>
            </Border.Background>
            <TextBlock Text="&#xE945;" FontFamily="{StaticResource Icones}" FontSize="18" Foreground="White" HorizontalAlignment="Center" VerticalAlignment="Center"/>
          </Border>
          <StackPanel Margin="11,0,0,0" VerticalAlignment="Center">
            <TextBlock Text="Tweakium" FontSize="16" FontWeight="SemiBold" FontFamily="Segoe UI Variable Display, Segoe UI"/>
            <TextBlock x:Name="TexteVersion" FontSize="11.5" Foreground="#8C95A8"/>
          </StackPanel>
        </StackPanel>
        <StackPanel DockPanel.Dock="Bottom">
          <Border x:Name="BadgeSimulation" Background="#2B2412" BorderBrush="#5C4A1E" BorderThickness="1" CornerRadius="8" Padding="10,7" Margin="0,0,0,8" Visibility="Collapsed">
            <StackPanel Orientation="Horizontal">
              <TextBlock Text="&#xE7BA;" FontFamily="{StaticResource Icones}" Foreground="#FFB547" VerticalAlignment="Center"/>
              <TextBlock Text="  Simulation : rien n'est écrit" Foreground="#FFB547" FontSize="12"/>
            </StackPanel>
          </Border>
          <RadioButton x:Name="BoutonJournal" Style="{StaticResource Nav}" GroupName="Journal">
            <StackPanel Orientation="Horizontal">
              <TextBlock Text="&#xE81C;" FontFamily="{StaticResource Icones}" FontSize="15" VerticalAlignment="Center" Width="26"/>
              <TextBlock Text="Journal" VerticalAlignment="Center"/>
            </StackPanel>
          </RadioButton>
        </StackPanel>
        <ScrollViewer VerticalScrollBarVisibility="Auto">
          <StackPanel x:Name="Navigation"/>
        </ScrollViewer>
      </DockPanel>
    </Border>

    <!-- Pages -->
    <Grid Grid.Column="1">
      <Grid.RowDefinitions>
        <RowDefinition Height="*"/>
        <RowDefinition Height="Auto"/>
      </Grid.RowDefinitions>
      <Grid x:Name="ZonePages" Margin="28,22,20,16"/>
      <Border x:Name="PanneauProfil" VerticalAlignment="Bottom" HorizontalAlignment="Center" Margin="20,0,20,22" Padding="18,12"
              Background="#221F3D" BorderBrush="#7C6CFF" BorderThickness="1" CornerRadius="14" Visibility="Collapsed">
        <Border.Effect><DropShadowEffect BlurRadius="24" ShadowDepth="4" Opacity="0.55" Color="Black"/></Border.Effect>
        <Grid>
          <Grid.ColumnDefinitions><ColumnDefinition Width="Auto"/><ColumnDefinition Width="*"/><ColumnDefinition Width="Auto"/></Grid.ColumnDefinitions>
          <TextBlock Text="&#xE716;" FontFamily="{StaticResource Icones}" FontSize="18" Foreground="#A99DFF" VerticalAlignment="Center" Margin="0,0,14,0"/>
          <StackPanel Grid.Column="1" VerticalAlignment="Center" Margin="0,0,18,0">
            <TextBlock x:Name="ProfilTitre" FontSize="14" FontWeight="SemiBold" Foreground="#FFFFFF" TextWrapping="Wrap"/>
            <TextBlock x:Name="ProfilDetail" FontSize="12" Foreground="#C9C3FF" TextWrapping="Wrap" Margin="0,2,0,0"/>
          </StackPanel>
          <WrapPanel x:Name="ProfilBoutons" Grid.Column="2" VerticalAlignment="Center"/>
        </Grid>
      </Border>
      <Border x:Name="ZoneJournal" Grid.Row="1" Height="150" Background="#0B0D11" BorderBrush="#1F242E" BorderThickness="0,1,0,0" Visibility="Collapsed">
        <TextBox x:Name="Journal" IsReadOnly="True" Background="Transparent" Foreground="#B9C0CC" BorderThickness="0" Padding="18,10"
                 FontFamily="Cascadia Mono, Consolas" FontSize="12" VerticalScrollBarVisibility="Auto" TextWrapping="Wrap"/>
      </Border>
    </Grid>

    <!-- Détail -->
    <Border x:Name="PanneauDetail" Grid.Column="2" Background="#12151B" BorderBrush="#1F242E" BorderThickness="1,0,0,0">
      <ScrollViewer VerticalScrollBarVisibility="Auto">
        <StackPanel Margin="22,24,22,22">
          <Border x:Name="DescIcone" Width="44" Height="44" CornerRadius="12" Background="#221F3D" HorizontalAlignment="Left">
            <TextBlock x:Name="DescGlyphe" Text="&#xE946;" FontFamily="{StaticResource Icones}" FontSize="20" Foreground="#A99DFF" HorizontalAlignment="Center" VerticalAlignment="Center"/>
          </Border>
          <TextBlock x:Name="DescTitre" Margin="0,14,0,0" FontSize="19" FontWeight="SemiBold" TextWrapping="Wrap" FontFamily="Segoe UI Variable Display, Segoe UI" Text="Survole une ligne"/>
          <WrapPanel x:Name="DescPastilles" Margin="0,10,0,0"/>
          <TextBlock x:Name="DescTexte" Margin="0,14,0,0" TextWrapping="Wrap" LineHeight="21" Foreground="#C9CED8"
                     Text="Passe la souris sur un réglage, un service, un script ou un logiciel : son explication complète s'affiche ici, avec son niveau de risque et la façon de revenir en arrière."/>
          <ContentControl x:Name="DescApercu" Margin="0,6,0,0" Visibility="Collapsed"/>
          <Border x:Name="DescRisqueCadre" Margin="0,16,0,0" Background="#221C12" BorderBrush="#4A3A1C" BorderThickness="1" CornerRadius="10" Padding="12,10" Visibility="Collapsed">
            <Grid>
              <Grid.ColumnDefinitions><ColumnDefinition Width="Auto"/><ColumnDefinition Width="*"/></Grid.ColumnDefinitions>
              <TextBlock Text="&#xE7BA;" FontFamily="{StaticResource Icones}" Foreground="#FFB547" Margin="0,2,10,0"/>
              <TextBlock x:Name="DescRisque" Grid.Column="1" TextWrapping="Wrap" Foreground="#F3D9A6" LineHeight="19"/>
            </Grid>
          </Border>
          <TextBlock x:Name="DescExtra" Margin="0,14,0,0" TextWrapping="Wrap" Foreground="#7F889A" FontSize="12" LineHeight="18"/>
        </StackPanel>
      </ScrollViewer>
    </Border>
  </Grid>
</Window>
'@

Write-Chrono 'données prêtes, bibliothèques WPF chargées'
$Script:Fenetre = [Windows.Markup.XamlReader]::Load((New-Object System.Xml.XmlNodeReader $xaml))
Write-Chrono 'fenêtre XAML chargée'
function Get-Ctrl([string]$Nom) { $Script:Fenetre.FindName($Nom) }
$Script:Pinceau = New-Object System.Windows.Media.BrushConverter
function Get-Couleur([string]$Hex) {
    # Couleur invalide ou vide : gris, au lieu d'une erreur.
    try { $Script:Pinceau.ConvertFromString($Hex) } catch { $Script:Pinceau.ConvertFromString('#8A93A6') }
}
function Get-CouleurAlpha([string]$Hex, [int]$Alpha) { Get-Couleur ('#{0:X2}{1}' -f $Alpha, $Hex.TrimStart('#')) }
$Script:PoliceIcones = $Script:Fenetre.FindResource('Icones')

# Barre de titre sombre (Windows 11).
try {
    Add-Type -Namespace Tweakium -Name Dwm -MemberDefinition '[DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);'
    $Script:Fenetre.Add_SourceInitialized({
        $h = (New-Object System.Windows.Interop.WindowInteropHelper $Script:Fenetre).Handle
        $v = 1; [void][Tweakium.Dwm]::DwmSetWindowAttribute($h, 20, [ref]$v, 4)
        $c = 0x001B1512; [void][Tweakium.Dwm]::DwmSetWindowAttribute($h, 35, [ref]$c, 4)
    })
} catch { }

$Script:Fenetre.Add_SizeChanged({
    $panneau = Get-Ctrl 'PanneauDetail'; $colonne = Get-Ctrl 'ColonneDetail'
    if (-not $panneau -or -not $colonne) { return }
    $l = $Script:Fenetre.ActualWidth
    if ($l -lt 1240) { $colonne.Width = New-Object System.Windows.GridLength 0; $panneau.Visibility = 'Collapsed' }
    else { $colonne.Width = New-Object System.Windows.GridLength $(if ($l -lt 1500) { 320 } else { 370 }); $panneau.Visibility = 'Visible' }
})

(Get-Ctrl 'TexteVersion').Text = "Version $Script:Version  ·  WinUtil + Ultimate + CAPET + Winaero"
if ($Script:Simulation) { (Get-Ctrl 'BadgeSimulation').Visibility = 'Visible' }

$Script:JournalBox = Get-Ctrl 'Journal'
$Script:SurJournal = {
    param($ligne, $niveau)
    $Script:JournalBox.AppendText($ligne + [Environment]::NewLine)
    $Script:JournalBox.ScrollToEnd()
    if ($niveau -eq 'Erreur' -or $niveau -eq 'Attention') { (Get-Ctrl 'ZoneJournal').Visibility = 'Visible'; (Get-Ctrl 'BoutonJournal').IsChecked = $true }
    # Laisse la fenêtre se redessiner pendant les opérations longues.
    $Script:Fenetre.Dispatcher.Invoke([Action] {}, [System.Windows.Threading.DispatcherPriority]::Background)
}
(Get-Ctrl 'BoutonJournal').Add_Click({
    $z = Get-Ctrl 'ZoneJournal'
    if ($z.Visibility -eq 'Visible') { $z.Visibility = 'Collapsed'; $this.IsChecked = $false } else { $z.Visibility = 'Visible'; $this.IsChecked = $true }
})

$Script:ConfirmerGUI = { param($m) [System.Windows.MessageBox]::Show($m, 'Tweakium', 'YesNo', 'Warning') -eq 'Yes' }
$Script:ChoisirGUI = {
    param($t)
    $icone = if ($t.Niveau -eq 'C') { 'Stop' } else { 'Warning' }
    switch ([System.Windows.MessageBox]::Show((Get-TexteConfirmation $t), "Tweakium : $($Script:NomsNiveau[$t.Niveau])", 'YesNoCancel', $icone)) {
        'Yes' { 'Oui' }
        'No' { 'Non' }
        default { 'Stop' }
    }
}

# ----- Petits constructeurs -------------------------------------------------
function New-Texte([string]$Texte, [string]$Couleur = $Script:C.Sous, [double]$Taille = 13, [string]$Marge = '0') {
    $tb = New-Object System.Windows.Controls.TextBlock
    $tb.Text = $Texte; $tb.TextWrapping = 'Wrap'; $tb.Foreground = Get-Couleur $Couleur; $tb.FontSize = $Taille; $tb.Margin = $Marge
    return $tb
}

function New-Glyphe([string]$Code, [double]$Taille = 16, [string]$Couleur = $Script:C.Sous) {
    $tb = New-Object System.Windows.Controls.TextBlock
    $tb.Text = [string][char][Convert]::ToInt32($Code, 16)
    $tb.FontFamily = $Script:PoliceIcones; $tb.FontSize = $Taille; $tb.Foreground = Get-Couleur $Couleur
    $tb.VerticalAlignment = 'Center'
    return $tb
}

function New-Pastille([string]$Texte, [string]$Couleur) {
    $b = New-Object System.Windows.Controls.Border
    $b.CornerRadius = '10'; $b.Padding = '8,2,9,2'; $b.Margin = '0,0,6,4'; $b.Background = Get-CouleurAlpha $Couleur 0x24
    $b.VerticalAlignment = 'Center'; $b.HorizontalAlignment = 'Left'
    $sp = New-Object System.Windows.Controls.StackPanel; $sp.Orientation = 'Horizontal'
    $point = New-Object System.Windows.Shapes.Ellipse; $point.Width = 6; $point.Height = 6; $point.Fill = Get-Couleur $Couleur; $point.Margin = '0,0,6,0'; $point.VerticalAlignment = 'Center'
    $tb = New-Texte $Texte $Couleur 11.5; $tb.FontWeight = 'SemiBold'; $tb.TextWrapping = 'NoWrap'
    [void]$sp.Children.Add($point); [void]$sp.Children.Add($tb)
    $b.Child = $sp
    return $b
}

function New-Bouton([string]$Texte, [scriptblock]$Clic, $Tag = $null, [string]$Style = $null, [string]$Glyphe = $null) {
    $b = New-Object System.Windows.Controls.Button
    if ($Style) { $b.Style = $Script:Fenetre.FindResource($Style) }
    if ($Glyphe) {
        $sp = New-Object System.Windows.Controls.StackPanel; $sp.Orientation = 'Horizontal'
        $g = New-Glyphe $Glyphe 13 '#FFFFFF'; $g.Margin = '0,0,8,0'
        $t = New-Texte $Texte '#FFFFFF' 13
        # Le texte et l'icône prennent la couleur du bouton (le style n'est appliqué qu'à l'affichage).
        $g.ClearValue([System.Windows.Controls.TextBlock]::ForegroundProperty); $t.ClearValue([System.Windows.Controls.TextBlock]::ForegroundProperty)
        [void]$sp.Children.Add($g); [void]$sp.Children.Add($t)
        $b.Content = $sp
    } else { $b.Content = $Texte }
    $b.Tag = $Tag
    $b.Add_Click($Clic)
    return $b
}

function New-BoutonIcone([string]$Glyphe, [string]$Infobulle, [scriptblock]$Clic, $Tag) {
    $b = New-Object System.Windows.Controls.Button
    $b.Style = $Script:Fenetre.FindResource('BoutonIcone')
    $b.Content = [string][char][Convert]::ToInt32($Glyphe, 16)
    $b.ToolTip = $Infobulle; $b.Tag = $Tag
    $b.Add_Click($Clic)
    return $b
}

function New-Carte([string]$Marge = '0,0,0,6', [string]$Rembourrage = '14,10') {
    $c = New-Object System.Windows.Controls.Border
    $c.Background = Get-Couleur $Script:C.Carte; $c.BorderBrush = Get-Couleur $Script:C.Bord; $c.BorderThickness = '1'
    $c.CornerRadius = '10'; $c.Padding = $Rembourrage; $c.Margin = $Marge
    return $c
}

function Add-Survol($Element) {
    $Element.Add_MouseEnter({ $this.Background = Get-Couleur $Script:C.Survol })
    $Element.Add_MouseLeave({ $this.Background = Get-Couleur $Script:C.Carte })
}

function New-Grille([string[]]$Colonnes) {
    $g = New-Object System.Windows.Controls.Grid
    foreach ($l in $Colonnes) { $c = New-Object System.Windows.Controls.ColumnDefinition; $c.Width = $l; [void]$g.ColumnDefinitions.Add($c) }
    return $g
}

function Add-Cellule($Grille, $Element, [int]$Colonne) {
    [System.Windows.Controls.Grid]::SetColumn($Element, $Colonne)
    [void]$Grille.Children.Add($Element)
}

function Get-Resume([string]$Texte, [int]$Max = 120) {
    if (-not $Texte) { return '' }
    $t = ($Texte -split "`n")[0]
    if ($t.Length -gt $Max) { $t = $t.Substring(0, $Max).TrimEnd() + '…' }
    return $t
}

# ----- Panneau de détail -----------------------------------------------------
function Set-Description([string]$Titre, [string]$Glyphe, [object[]]$Pastilles, [string]$Texte, [string]$Risque, [string]$Extra) {
    (Get-Ctrl 'DescTitre').Text = $Titre
    if ($Glyphe) { (Get-Ctrl 'DescGlyphe').Text = [string][char][Convert]::ToInt32($Glyphe, 16) }
    $wp = Get-Ctrl 'DescPastilles'; $wp.Children.Clear()
    foreach ($p in @($Pastilles)) { if ($p) { [void]$wp.Children.Add((New-Pastille $p[0] $p[1])) } }
    (Get-Ctrl 'DescTexte').Text = $Texte
    (Get-Ctrl 'DescRisque').Text = $Risque
    (Get-Ctrl 'DescRisqueCadre').Visibility = if ($Risque) { 'Visible' } else { 'Collapsed' }
    (Get-Ctrl 'DescExtra').Text = $Extra
    $ap = Get-Ctrl 'DescApercu'; $ap.Content = $null; $ap.Visibility = 'Collapsed'
}

$Script:NomsDemarrage = @{ 0 = 'Démarrage du noyau'; 1 = 'Système'; 2 = 'Automatique'; 3 = 'Manuel'; 4 = 'Désactivé' }
function Show-DescriptionTweak($T) {
    $pastilles = @( , @($Script:NomsNiveau[$T.Niveau], $Script:CouleursNiveau[$T.Niveau]) )
    $s = Get-StatutTweak $T
    $et = $Script:Etiquettes[[string]$s]
    if ($et) { $pastilles += , @($et[0], $et[1]) }
    $extra = if ($T.Theme) { "Rangé dans : $($T.Theme) › $($T.Section)." } else { "Catégorie : $($T.Categorie)." }
    foreach ($svc in @($T.Services)) {
        if (-not $svc) { continue }
        $v = (Get-ItemProperty -LiteralPath "HKLM:\SYSTEM\CurrentControlSet\Services\$($svc.Nom)" -Name Start -ErrorAction SilentlyContinue).Start
        $extra += "`nService $($svc.Nom) : actuellement " + $(if ($null -ne $v) { $Script:NomsDemarrage[[int]$v] } else { 'absent de ce Windows' }) + '.'
    }
    if ($T.Presets -and @($T.Presets).Count) { $extra += "`nPreset : " + ((@($T.Presets) | ForEach-Object { if ($_ -eq 'Recommande') { 'Recommandé' } else { $_ } }) -join ', ') + '.' }
    if ($T.Redemarrage) { $extra += "`nRedémarrage nécessaire." }
    if ($T.Explorateur) { $extra += "`nL'explorateur redémarre (la barre des tâches clignote)." }
    if ($T.Irreversible) { $extra += "`nPAS D'ANNULATION par l'outil : seul le point de restauration permet de revenir." }
    else { $extra += "`nAnnulable avec le bouton ↶ de la ligne." }
    Set-Description $T.Nom $(if ($T.Theme) { Get-GlypheSection $T } else { $Script:PageCourante.Glyphe }) $pastilles $T.Description "Risque : $($T.Risque)" $extra
    $vue = New-Apercu $T.Id
    if ($vue) { $ap = Get-Ctrl 'DescApercu'; $ap.Content = $vue; $ap.Visibility = 'Visible' }
}
# ----- Aperçus « sans / avec » (mini-maquettes dessinées, données dans catalogue\Apercus.ps1) -----
function Add-ApRect($Cv, [double]$X, [double]$Y, [double]$W, [double]$H, [string]$Fond, [double]$Rayon = 0, [string]$Trait = $null, [double]$Opacite = 1) {
    $r = New-Object System.Windows.Shapes.Rectangle
    $r.Width = [Math]::Max(0, $W); $r.Height = [Math]::Max(0, $H); $r.RadiusX = $Rayon; $r.RadiusY = $Rayon
    if ($Fond) { $r.Fill = Get-Couleur $Fond }
    if ($Trait) { $r.Stroke = Get-Couleur $Trait; $r.StrokeThickness = 1 }
    $r.Opacity = $Opacite
    [System.Windows.Controls.Canvas]::SetLeft($r, $X); [System.Windows.Controls.Canvas]::SetTop($r, $Y)
    [void]$Cv.Children.Add($r)
    return $r
}
function Add-ApTexte($Cv, [double]$X, [double]$Y, [string]$Texte, [double]$Taille = 9, [string]$Couleur = '#E9EBF1', [switch]$Gras, [double]$Largeur = 0) {
    $t = New-Object System.Windows.Controls.TextBlock
    $t.Text = $Texte; $t.FontSize = $Taille; $t.Foreground = Get-Couleur $Couleur
    if ($Gras) { $t.FontWeight = 'SemiBold' }
    if ($Largeur -gt 0) { $t.Width = $Largeur; $t.TextTrimming = 'CharacterEllipsis' }
    [System.Windows.Controls.Canvas]::SetLeft($t, $X); [System.Windows.Controls.Canvas]::SetTop($t, $Y)
    [void]$Cv.Children.Add($t)
    return $t
}
function Add-ApGlyphe($Cv, [double]$X, [double]$Y, [string]$Code, [double]$Taille = 12, [string]$Couleur = '#E9EBF1') {
    $g = New-Glyphe $Code $Taille $Couleur
    [System.Windows.Controls.Canvas]::SetLeft($g, $X); [System.Windows.Controls.Canvas]::SetTop($g, $Y)
    [void]$Cv.Children.Add($g)
    return $g
}
function Add-ApPhoto($Cv, [bool]$Flou) {
    $groupe = New-Object System.Windows.Controls.Canvas; $groupe.Width = 280; $groupe.Height = 110
    $grad = New-Object System.Windows.Media.LinearGradientBrush; $grad.StartPoint = '0,0'; $grad.EndPoint = '0,1'
    [void]$grad.GradientStops.Add((New-Object System.Windows.Media.GradientStop ([System.Windows.Media.ColorConverter]::ConvertFromString('#3B6FB6')), 0))
    [void]$grad.GradientStops.Add((New-Object System.Windows.Media.GradientStop ([System.Windows.Media.ColorConverter]::ConvertFromString('#F2B36B')), 1))
    $ciel = New-Object System.Windows.Shapes.Rectangle; $ciel.Width = 280; $ciel.Height = 110; $ciel.Fill = $grad
    [void]$groupe.Children.Add($ciel)
    foreach ($m in @(@('#2E3B55', '0,110 70,40 130,110'), @('#24304A', '90,110 170,30 250,110'), @('#1B2438', '180,110 240,55 300,110'))) {
        $p = New-Object System.Windows.Shapes.Polygon; $p.Fill = Get-Couleur $m[0]; $p.Points = [System.Windows.Media.PointCollection]::Parse($m[1])
        [void]$groupe.Children.Add($p)
    }
    if ($Flou) { $e = New-Object System.Windows.Media.Effects.BlurEffect; $e.Radius = 12; $groupe.Effect = $e }
    [void]$Cv.Children.Add($groupe)
}

function Show-ApFichiers($Cv, $P, $A, [bool]$EstApres) {
    Add-ApRect $Cv 0 0 280 110 '#1B1F27' | Out-Null
    $pas = if ($EstApres -and $A.EspaceApres) { $A.EspaceApres } else { 72 }
    $x = 14
    foreach ($f in @($P)) {
        $op = if ($f.Pale) { 0.45 } else { 1 }
        Add-ApRect $Cv ($x + 12) 14 36 40 '#2A3140' 6 '#3A4252' $op | Out-Null
        $g = Add-ApGlyphe $Cv ($x + 20) 24 $f.Glyphe 20 '#A99DFF'; $g.Opacity = $op
        if ($f.Fleche) { Add-ApRect $Cv ($x + 10) 42 15 15 '#FFFFFF' 2 '#8A93A6' | Out-Null; Add-ApGlyphe $Cv ($x + 12) 43 'E8AD' 10 '#1F6FD1' | Out-Null }
        if ($f.Zip) { Add-ApGlyphe $Cv ($x + 38) 10 'E96D' 11 '#4A9BFF' | Out-Null; Add-ApGlyphe $Cv ($x + 38) 6 'E96D' 11 '#4A9BFF' | Out-Null }
        $coul = if ($f.Rouge) { '#FF6B6B' } else { '#E9EBF1' }
        $t = Add-ApTexte $Cv ($x - 4) 62 $f.Nom 9 $coul -Largeur ($pas + 4); $t.TextAlignment = 'Center'; $t.Opacity = $op
        if ($f.Rouge) { $t.FontWeight = 'SemiBold' }
        $x += $pas
    }
}
function Show-ApVolet($Cv, $P) {
    Add-ApRect $Cv 0 0 280 110 '#1B1F27' | Out-Null
    Add-ApRect $Cv 0 0 120 110 '#161A21' | Out-Null
    $y = 6
    foreach ($e in @($P.Liste)) {
        $nouveau = @($P.Nouveau) -contains $e[1]
        $sel = ($P.Selection -eq $e[1])
        if ($sel) { Add-ApRect $Cv 4 ($y - 1) 112 15 '#2D2A55' 4 | Out-Null }
        $c = if ($nouveau) { '#B9AFFF' } else { '#C9CED8' }
        Add-ApGlyphe $Cv 8 ($y + 1) $e[0] 9 $c | Out-Null
        $t = Add-ApTexte $Cv 22 $y $e[1].Trim() 9 $c -Largeur 94
        if ($e[1].StartsWith(' ')) { [System.Windows.Controls.Canvas]::SetLeft($t, 30) }
        if ($nouveau) { $t.FontWeight = 'SemiBold' }
        $y += 15
        if ($y -gt 100) { break }
    }
    if ($P.Contenu) { Add-ApTexte $Cv 130 12 $P.Contenu 9 '#A4ACBB' -Largeur 145 | Out-Null }
    else { for ($i = 0; $i -lt 4; $i++) { Add-ApRect $Cv 132 (10 + $i * 18) (90 + ($i % 2) * 30) 8 '#2A3140' 3 | Out-Null } }
}
function Show-ApMenu($Cv, $P) {
    Add-ApRect $Cv 0 0 280 110 '#20242C' | Out-Null
    $liste = @($P.Liste)
    $h = [Math]::Min(104, 6 + $liste.Count * 11)
    Add-ApRect $Cv 50 3 180 $h '#2B2F38' 6 '#3A4050' | Out-Null
    $y = 6
    foreach ($e in $liste) {
        $nouveau = @($P.Nouveau) -contains $e
        if ($nouveau) { Add-ApRect $Cv 54 ($y) 172 11 '#3B3570' 3 | Out-Null }
        $c = if ($nouveau) { '#D9D3FF' } elseif ($e -like 'Afficher plus*') { '#9AA3B5' } else { '#E9EBF1' }
        $t = Add-ApTexte $Cv 62 ($y - 1) $e 8.5 $c -Largeur 160
        if ($nouveau) { $t.FontWeight = 'SemiBold' }
        $y += 11
        if ($y -gt 100) { break }
    }
}
function Show-ApBarre($Cv, $P, $A) {
    if ($A.Fond) { Add-ApPhoto $Cv $false } else { Add-ApRect $Cv 0 0 280 110 '#2A3B5C' | Out-Null; Add-ApRect $Cv 30 18 120 54 '#1B1F27' 4 | Out-Null }
    Add-ApRect $Cv 0 86 280 24 '#1C1F26' 0 $null $P.Opacite | Out-Null
    $icones = New-Object System.Collections.ArrayList
    [void]$icones.Add(@('E782', '#4CC2FF'))
    if ($P.Recherche) { [void]$icones.Add(@('RECH', '')) }
    if ($P.VueTaches) { [void]$icones.Add(@('E7C4', '#C9CED8')) }
    if ($P.Chat) { [void]$icones.Add(@('E8BD', '#8C8CFF')) }
    foreach ($ic in @(@('E8B7', '#FFCC4D'), @('E774', '#3DDC97'), @('E7FC', '#C9CED8'))) { [void]$icones.Add($ic) }
    $largeurs = 0; foreach ($ic in $icones) { $largeurs += $(if ($ic[0] -eq 'RECH') { 58 } else { 18 }) }
    $x = if ($P.Align -eq 'G') { 8 } else { [Math]::Round((280 - $largeurs) / 2) }
    if ($P.Widgets -and $P.Align -ne 'G') { Add-ApGlyphe $Cv 6 92 'E706' 10 '#FFB547' | Out-Null; Add-ApTexte $Cv 19 92 '12°C' 8 '#C9CED8' | Out-Null }
    if ($P.Widgets -and $P.Align -eq 'G') { $x += 0 }
    foreach ($ic in $icones) {
        if ($ic[0] -eq 'RECH') { Add-ApRect $Cv $x 91 54 14 '#2B2F38' 7 | Out-Null; Add-ApGlyphe $Cv ($x + 5) 93 'E721' 8 '#9AA3B5' | Out-Null; Add-ApTexte $Cv ($x + 16) 92 'Rechercher' 7.5 '#9AA3B5' | Out-Null; $x += 58 }
        else { Add-ApGlyphe $Cv $x 92 $ic[0] 11 $ic[1] | Out-Null; $x += 18 }
    }
    if ($P.Widgets -and $P.Align -eq 'G') { Add-ApGlyphe $Cv ($x + 2) 92 'E706' 10 '#FFB547' | Out-Null }
    $xd = 268
    $heure = if ($P.Secondes) { '14:32:07' } else { '14:32' }
    $th = Add-ApTexte $Cv 0 88 $heure 8 '#E9EBF1'; $th.Width = 42; $th.TextAlignment = 'Right'; [System.Windows.Controls.Canvas]::SetLeft($th, $xd - 42)
    $td = Add-ApTexte $Cv 0 98 '02/12/2026' 7 '#C9CED8'; $td.Width = 42; $td.TextAlignment = 'Right'; [System.Windows.Controls.Canvas]::SetLeft($td, $xd - 42)
    $xi = $xd - 58
    if ($P.Batterie) { Add-ApTexte $Cv ($xi - 14) 93 '76 %' 7.5 '#E9EBF1' | Out-Null; Add-ApGlyphe $Cv $xi 93 'E859' 9 '#E9EBF1' | Out-Null; $xi -= 30 }
    Add-ApGlyphe $Cv $xi 93 'E767' 9 '#E9EBF1' | Out-Null; $xi -= 13
    Add-ApGlyphe $Cv $xi 93 'E839' 9 '#E9EBF1' | Out-Null; $xi -= 13
    if ($P.Bouclier) { Add-ApGlyphe $Cv $xi 93 'EA18' 9 '#3DDC97' | Out-Null }
}
function Show-ApEcran($Cv, $P) {
    if ($P.Photo) { Add-ApPhoto $Cv ([bool]$P.Flou) } else { Add-ApRect $Cv 0 0 280 110 $(if ($P.Fond) { $P.Fond } else { '#0B2A4A' }) | Out-Null }
    if ($P.Heure) {
        $t = Add-ApTexte $Cv 0 22 '14:32' 30 '#FFFFFF' -Gras; $t.Width = 280; $t.TextAlignment = 'Center'
        $t2 = Add-ApTexte $Cv 0 62 'mercredi 2 décembre' 9 '#FFFFFF'; $t2.Width = 280; $t2.TextAlignment = 'Center'
    }
    if ($P.Connexion) {
        $rond = New-Object System.Windows.Shapes.Ellipse; $rond.Width = 30; $rond.Height = 30; $rond.Fill = Get-Couleur '#D5D9E3'
        [System.Windows.Controls.Canvas]::SetLeft($rond, 125); [System.Windows.Controls.Canvas]::SetTop($rond, 14); [void]$Cv.Children.Add($rond)
        Add-ApGlyphe $Cv 133 21 'E77B' 14 '#6C7487' | Out-Null
        $nom = if ($P.Anonyme) { '' } else { 'Ton compte' }
        if ($nom) { $t = Add-ApTexte $Cv 0 47 $nom 9 '#FFFFFF' -Gras; $t.Width = 280; $t.TextAlignment = 'Center' }
        $yChamp = if ($P.Anonyme) { 50 } else { 62 }
        if ($P.Anonyme) { Add-ApRect $Cv 95 ($yChamp - 2) 90 14 '#FFFFFF' 3 $null 0.85 | Out-Null; Add-ApTexte $Cv 99 ($yChamp - 1) 'Nom d''utilisateur' 7.5 '#6C7487' | Out-Null; $yChamp += 16 }
        Add-ApRect $Cv 95 $yChamp 90 14 '#FFFFFF' 3 $null 0.85 | Out-Null
        Add-ApTexte $Cv 99 ($yChamp + 1) '••••••' 7.5 '#3A4252' | Out-Null
        if ($P.Oeil) { Add-ApGlyphe $Cv 172 ($yChamp + 2) 'E7B3' 8 '#3A4252' | Out-Null }
    }
    if ($P.Reseau) { Add-ApGlyphe $Cv 236 94 'E839' 10 '#FFFFFF' | Out-Null }
    if ($P.Arret) { Add-ApGlyphe $Cv 256 94 'E7E8' 10 '#FFFFFF' | Out-Null }
    if ($P.Rond) { Add-ApGlyphe $Cv 133 30 'E895' 14 '#FFFFFF' | Out-Null }
    if ($P.Lignes) {
        $y = if ($P.Grand) { 10 } else { 22 }
        $premier = $true
        foreach ($l in @($P.Lignes)) {
            $taille = if ($P.Grand -and $premier) { 26 } elseif ($premier -and -not $P.Rond) { 10 } else { 9 }
            $t = Add-ApTexte $Cv 16 $y $l $taille '#FFFFFF' -Largeur 250
            if ($P.Rond -or $P.Photo) { $t.Width = 280; [System.Windows.Controls.Canvas]::SetLeft($t, 0); $t.TextAlignment = 'Center' }
            if ($premier -and -not $P.Rond) { $t.FontWeight = 'SemiBold' }
            $y += $(if ($P.Grand -and $premier) { 36 } else { 15 })
            $premier = $false
        }
    }
}
function Show-ApFenetre($Cv, $P) {
    Add-ApRect $Cv 0 0 280 110 '#2A3B5C' | Out-Null
    $fond = if ($P.Sombre) { '#20242C' } else { '#F3F3F3' }
    $texte = if ($P.Sombre) { '#E9EBF1' } else { '#1B1B1B' }
    $titre = if ($P.Titre) { $P.Titre } else { $fond }
    $ray = if ($P.Arrondi) { 6 } else { 0 }
    if ($P.Inactive) {
        Add-ApRect $Cv 12 8 150 70 $fond 0 '#555B66' | Out-Null
        Add-ApRect $Cv 12 8 150 14 $P.Inactive 0 | Out-Null
        Add-ApTexte $Cv 18 9 'Fenêtre inactive' 8 $(if ($P.Inactive -eq '#E8E8E8') { '#6B6B6B' } else { '#A4ACBB' }) | Out-Null
    }
    $x = if ($P.Inactive) { 90 } else { 40 }; $y = if ($P.Inactive) { 34 } else { 12 }
    if ($P.Ombre) { $o = Add-ApRect $Cv ($x + 4) ($y + 5) 180 86 '#000000' $ray $null 0.45; $b = New-Object System.Windows.Media.Effects.BlurEffect; $b.Radius = 8; $o.Effect = $b }
    $bord = if ($P.Bordure) { [double]$P.Bordure } else { 1 }
    Add-ApRect $Cv ($x - $bord) ($y - $bord) (180 + 2 * $bord) (86 + 2 * $bord) '#7A8296' $ray | Out-Null
    Add-ApRect $Cv $x $y 180 86 $fond $ray | Out-Null
    Add-ApRect $Cv $x $y 180 16 $titre $ray | Out-Null
    $ct = if ($P.Titre) { '#FFFFFF' } else { $texte }
    Add-ApTexte $Cv ($x + 7) ($y + 2) 'Explorateur de fichiers' 8.5 $ct | Out-Null
    Add-ApTexte $Cv ($x + 140) ($y + 1) '—  ▢  ✕' 8.5 $ct | Out-Null
    for ($i = 0; $i -lt 4; $i++) { Add-ApRect $Cv ($x + 8) ($y + 24 + $i * 14) (100 + ($i % 2) * 40) 7 $(if ($P.Sombre) { '#323845' } else { '#D9D9D9' }) 3 | Out-Null }
    $ld = if ($P.Defilement) { [double]$P.Defilement } else { 8 }
    Add-ApRect $Cv ($x + 180 - $ld - 1) ($y + 17) $ld 68 $(if ($P.Sombre) { '#2A2F3A' } else { '#E6E6E6' }) | Out-Null
    Add-ApRect $Cv ($x + 180 - $ld) ($y + 22) ($ld - 2) 24 $(if ($P.Sombre) { '#5A6275' } else { '#A0A0A0' }) 2 | Out-Null
}
function Show-ApDemarrer($Cv, $P) {
    Add-ApRect $Cv 0 0 280 110 '#2A3B5C' | Out-Null
    Add-ApRect $Cv 60 4 160 102 '#22262E' 8 '#363C49' | Out-Null
    Add-ApRect $Cv 70 10 140 10 '#2E333D' 5 | Out-Null
    Add-ApTexte $Cv 72 23 'Épinglé' 7.5 '#E9EBF1' -Gras | Out-Null
    $cs = @('#4CC2FF', '#3DDC97', '#FFB547', '#FF6BA8', '#A99DFF', '#6CB4FF')
    $lignes = if ($P.Recommandes) { 1 } else { 3 }
    for ($r = 0; $r -lt $lignes; $r++) { for ($i = 0; $i -lt 6; $i++) { Add-ApRect $Cv (74 + $i * 22) (36 + $r * 20) 12 12 $cs[($i + $r) % 6] 3 | Out-Null } }
    if ($P.Recommandes) {
        Add-ApTexte $Cv 72 54 'Recommandé' 7.5 '#E9EBF1' -Gras | Out-Null
        foreach ($k in 0..2) { Add-ApRect $Cv 74 (67 + $k * 11) 8 8 '#5A6275' 2 | Out-Null; Add-ApTexte $Cv 86 (65 + $k * 11) (@('Appli récemment ajoutée', 'Essayez Microsoft 365', 'rapport.docx')[$k]) 7 '#C9CED8' | Out-Null }
    }
}
function Show-ApRecherche($Cv, $P) {
    Add-ApRect $Cv 0 0 280 110 '#22262E' | Out-Null
    Add-ApRect $Cv 10 6 260 14 '#2E333D' 7 | Out-Null
    Add-ApGlyphe $Cv 16 8 'E721' 8 '#9AA3B5' | Out-Null
    Add-ApTexte $Cv 28 7 'bloc' 8 '#E9EBF1' | Out-Null
    Add-ApTexte $Cv 12 26 'Meilleur résultat' 7.5 '#9AA3B5' | Out-Null
    Add-ApGlyphe $Cv 14 39 'E70B' 12 '#6CB4FF' | Out-Null; Add-ApTexte $Cv 32 40 'Bloc-notes (application)' 8.5 '#E9EBF1' | Out-Null
    if ($P.Web) {
        Add-ApTexte $Cv 12 60 'Rechercher sur le web' 7.5 '#9AA3B5' | Out-Null
        foreach ($k in 0..2) { Add-ApGlyphe $Cv 14 (72 + $k * 12) 'E721' 8 '#9AA3B5' | Out-Null; Add-ApTexte $Cv 28 (71 + $k * 12) (@('bloc - Voir les résultats web', 'bloc notes en ligne', 'bloc de béton prix')[$k]) 8 '#C9CED8' | Out-Null }
    } else { Add-ApTexte $Cv 12 60 'Documents' 7.5 '#9AA3B5' | Out-Null; Add-ApGlyphe $Cv 14 72 'E8A5' 9 '#C9CED8' | Out-Null; Add-ApTexte $Cv 28 71 'bloc-config.txt' 8 '#C9CED8' | Out-Null }
}
function Show-ApAltTab($Cv, $P) {
    Add-ApRect $Cv 0 0 280 110 '#2A3B5C' | Out-Null
    if ($P.Classique) {
        Add-ApRect $Cv 80 30 120 50 '#1E2229' 4 '#3A4252' | Out-Null
        $gs = @('E8B7', 'E774', 'E7FC', 'E8BD')
        for ($i = 0; $i -lt 4; $i++) { if ($i -eq 1) { Add-ApRect $Cv (88 + $i * 27) 38 22 22 '#3B3570' 3 | Out-Null }; Add-ApGlyphe $Cv (92 + $i * 27) 42 $gs[$i] 13 '#E9EBF1' | Out-Null }
        Add-ApTexte $Cv 88 64 'Microsoft Edge' 8 '#E9EBF1' | Out-Null
    } else {
        Add-ApRect $Cv 0 0 280 110 '#000000' 0 $null 0.35 | Out-Null
        for ($i = 0; $i -lt 3; $i++) {
            $x = 18 + $i * 86
            if ($i -eq 1) { Add-ApRect $Cv ($x - 3) 22 82 64 $null 6 '#FFFFFF' | Out-Null }
            Add-ApTexte $Cv $x 25 (@('Explorateur', 'Edge', 'Steam')[$i]) 7.5 '#FFFFFF' | Out-Null
            Add-ApRect $Cv $x 36 76 46 (@('#F3F3F3', '#20242C', '#1B2838')[$i]) 4 | Out-Null
        }
    }
}
function Show-ApBureau($Cv, $P) {
    Add-ApPhoto $Cv $false
    if ($P.Version) {
        $t = Add-ApTexte $Cv 0 70 'Windows 11 IoT Entreprise LTSC' 7.5 '#FFFFFF'; $t.Width = 274; $t.TextAlignment = 'Right'
        $t2 = Add-ApTexte $Cv 0 80 'Build 26100.ge_release.240331-1435' 7.5 '#FFFFFF'; $t2.Width = 274; $t2.TextAlignment = 'Right'
    }
    Add-ApRect $Cv 0 94 280 16 '#1C1F26' 0 $null 0.9 | Out-Null
}

function New-VueApercu($A, $P, [bool]$EstApres) {
    $cv = New-Object System.Windows.Controls.Canvas; $cv.Width = 280; $cv.Height = 110; $cv.ClipToBounds = $true
    switch ($A.Type) {
        'Fichiers'  { Show-ApFichiers $cv $P $A $EstApres }
        'Volet'     { Show-ApVolet $cv $P }
        'Menu'      { Show-ApMenu $cv $P }
        'Barre'     { Show-ApBarre $cv $P $A }
        'Ecran'     { Show-ApEcran $cv $P }
        'Fenetre'   { Show-ApFenetre $cv $P }
        'Demarrer'  { Show-ApDemarrer $cv $P }
        'Recherche' { Show-ApRecherche $cv $P }
        'AltTab'    { Show-ApAltTab $cv $P }
        'Bureau'    { Show-ApBureau $cv $P }
    }
    $cadre = New-Object System.Windows.Controls.Border; $cadre.CornerRadius = '8'; $cadre.BorderThickness = '1'
    $cadre.BorderBrush = Get-Couleur $(if ($EstApres) { $Script:C.Accent } else { $Script:C.Bord })
    $cadre.ClipToBounds = $true
    $vb = New-Object System.Windows.Controls.Viewbox; $vb.Stretch = 'Uniform'; $vb.Child = $cv
    $cadre.Child = $vb
    return $cadre
}
# Renvoie le bloc « Sans ce réglage / Avec ce réglage », ou $null s'il n'y a pas d'aperçu pour ce réglage.
function New-Apercu([string]$Id, [double]$Largeur = 0) {
    $A = $Script:Apercus[$Id]
    if (-not $A) { foreach ($m in @($Script:Doublons.Keys)) { if ($Script:Doublons[$m] -eq $Id -and $Script:Apercus[$m]) { $A = $Script:Apercus[$m]; break } } }
    if (-not $A) { return $null }
    $sp = New-Object System.Windows.Controls.StackPanel
    if ($Largeur -gt 0) { $sp.Width = $Largeur }
    try {
        foreach ($cas in @(@('Sans ce réglage', $A.Avant, $false), @('Avec ce réglage', $A.Apres, $true))) {
            $lib = New-Texte $cas[0] $(if ($cas[2]) { '#B9AFFF' } else { $Script:C.Discret }) 11.5 '0,8,0,4'; $lib.FontWeight = 'SemiBold'
            [void]$sp.Children.Add($lib)
            [void]$sp.Children.Add((New-VueApercu $A $cas[1] $cas[2]))
        }
        if ($A.Note) { [void]$sp.Children.Add((New-Texte $A.Note $Script:C.Sous 11.5 '0,8,0,0')) }
        [void]$sp.Children.Add((New-Texte 'Dessin simplifié pour montrer la différence, pas une capture de ton écran.' $Script:C.Discret 10.5 '0,6,0,0'))
    } catch { return $null }
    return $sp
}
function Test-Apercu([string]$Id) {
    if ($Script:Apercus[$Id]) { return $true }
    foreach ($m in @($Script:Doublons.Keys)) { if ($Script:Doublons[$m] -eq $Id -and $Script:Apercus[$m]) { return $true } }
    return $false
}



# ----- Pages et navigation ---------------------------------------------------
$Script:Pages = [ordered]@{}
$Script:Nav = @{}
$Script:Lignes = @{}
$Script:PageCourante = $null

# Panneau de détail : affiché 120 ms après le survol, pour ne pas lire le registre à chaque carte traversée.
$Script:DescAction = $null; $Script:DescArg = $null
$Script:MinuteurDesc = New-Object System.Windows.Threading.DispatcherTimer
$Script:MinuteurDesc.Interval = [TimeSpan]::FromMilliseconds(120)
$Script:MinuteurDesc.Add_Tick({
    $Script:MinuteurDesc.Stop()
    try { & $Script:DescAction $Script:DescArg } catch { }
})
function Request-Description([scriptblock]$Action, $Argument) {
    $Script:DescAction = $Action; $Script:DescArg = $Argument
    $Script:MinuteurDesc.Stop(); $Script:MinuteurDesc.Start()
}

function New-Page([string]$Cle, [string]$Titre, [string]$SousTitre, [string]$Glyphe, $Nombre, [scriptblock]$Construire, [switch]$Filtres, [switch]$Recherche) {
    $grille = New-Object System.Windows.Controls.Grid
    $grille.Visibility = 'Collapsed'
    foreach ($h in 'Auto', 'Auto', '*', 'Auto') { $r = New-Object System.Windows.Controls.RowDefinition; $r.Height = $h; [void]$grille.RowDefinitions.Add($r) }

    $entete = New-Object System.Windows.Controls.StackPanel
    $texteTitre = New-Texte $Titre $Script:C.Texte 26; $texteTitre.FontWeight = 'SemiBold'; $texteTitre.FontFamily = 'Segoe UI Variable Display, Segoe UI'
    [void]$entete.Children.Add($texteTitre)
    if ($SousTitre) { [void]$entete.Children.Add((New-Texte $SousTitre $Script:C.Sous 13 '0,4,0,14')) }
    [System.Windows.Controls.Grid]::SetRow($entete, 0)

    $outils = New-Object System.Windows.Controls.DockPanel
    $outils.Margin = '0,0,0,12'
    $boiteRecherche = $null
    if ($Recherche) {
        $boiteRecherche = New-Object System.Windows.Controls.TextBox
        $boiteRecherche.Style = $Script:Fenetre.FindResource('Recherche')
        $boiteRecherche.Tag = 'Rechercher…'; $boiteRecherche.Width = 300; $boiteRecherche.Height = 34
        $boiteRecherche.Name = 'R' + [Math]::Abs($Cle.GetHashCode())
        $boiteRecherche.Add_TextChanged({ Update-Filtre $Script:ParNomRecherche[$this.Name] })
        [System.Windows.Controls.DockPanel]::SetDock($boiteRecherche, 'Left')
        [void]$outils.Children.Add($boiteRecherche)
    }
    if ($Filtres) {
        $puces = New-Object System.Windows.Controls.StackPanel
        $puces.Orientation = 'Horizontal'; $puces.Margin = '12,0,0,0'; $puces.VerticalAlignment = 'Center'
        foreach ($f in @(@('Tous', 'Tous', $Script:C.Sous), @('S', 'Sûr', $Script:C.Vert), @('A', 'Attention', $Script:C.Orange), @('C', 'Risqué', $Script:C.Rouge))) {
            $rb = New-Object System.Windows.Controls.RadioButton
            $rb.Style = $Script:Fenetre.FindResource('Puce')
            $rb.GroupName = 'Filtre' + $Cle
            $sp = New-Object System.Windows.Controls.StackPanel; $sp.Orientation = 'Horizontal'
            if ($f[0] -ne 'Tous') { $pt = New-Object System.Windows.Shapes.Ellipse; $pt.Width = 7; $pt.Height = 7; $pt.Fill = Get-Couleur $f[2]; $pt.Margin = '0,0,7,0'; $pt.VerticalAlignment = 'Center'; [void]$sp.Children.Add($pt) }
            $lib = New-Object System.Windows.Controls.TextBlock; $lib.Text = $f[1]; $lib.FontSize = 12.5
            [void]$sp.Children.Add($lib)
            $rb.Content = $sp
            $rb.Tag = "$Cle|$($f[0])"
            if ($f[0] -eq 'Tous') { $rb.IsChecked = $true }
            $rb.Add_Checked({ $p = $this.Tag.Split('|'); $Script:Pages[$p[0]].Filtre = $p[1]; Update-Filtre $Script:Pages[$p[0]] })
            [void]$puces.Children.Add($rb)
        }
        [void]$outils.Children.Add($puces)
    } else { [void]$outils.Children.Add((New-Object System.Windows.Controls.Border)) }
    [System.Windows.Controls.Grid]::SetRow($outils, 1)
    if (-not $Recherche -and -not $Filtres) { $outils.Visibility = 'Collapsed' }

    $defile = New-Object System.Windows.Controls.ScrollViewer
    $defile.VerticalScrollBarVisibility = 'Auto'; $defile.HorizontalScrollBarVisibility = 'Disabled'
    $liste = New-Object System.Windows.Controls.StackPanel
    $liste.Margin = '0,0,10,0'
    $defile.Content = $liste
    [System.Windows.Controls.Grid]::SetRow($defile, 2)

    $barre = New-Object System.Windows.Controls.Border
    $barre.Margin = '0,12,0,0'; $barre.Padding = '14,10'; $barre.CornerRadius = '12'
    $barre.Background = Get-Couleur $Script:C.Surface; $barre.BorderBrush = Get-Couleur $Script:C.Bord; $barre.BorderThickness = '1'
    $dockBarre = New-Grille @('*', 'Auto')
    $compteur = New-Texte '' $Script:C.Sous 12.5; $compteur.VerticalAlignment = 'Center'; $compteur.TextWrapping = 'NoWrap'; $compteur.TextTrimming = 'CharacterEllipsis'; $compteur.Margin = '0,0,12,0'
    $boutons = New-Object System.Windows.Controls.StackPanel; $boutons.Orientation = 'Horizontal'
    $boutons.HorizontalAlignment = 'Right'
    Add-Cellule $dockBarre $compteur 0; Add-Cellule $dockBarre $boutons 1
    $barre.Child = $dockBarre
    $barre.Tag = $Cle
    $barre.Add_SizeChanged({ Update-BarreCompacte $Script:Pages[$this.Tag] })
    $barre.Visibility = 'Collapsed'
    [System.Windows.Controls.Grid]::SetRow($barre, 3)

    foreach ($e in $entete, $outils, $defile, $barre) { [void]$grille.Children.Add($e) }
    [void](Get-Ctrl 'ZonePages').Children.Add($grille)

    $page = @{
        Cle = $Cle; Grille = $grille; Liste = $liste; Defile = $defile; Barre = $barre; Boutons = $boutons; Compteur = $compteur
        Recherche = $boiteRecherche; Filtre = 'Tous'; Lignes = New-Object System.Collections.ArrayList; Titres = @{}
        Construite = $false; Construire = $Construire; Glyphe = $Glyphe
    }
    if ($boiteRecherche) { $Script:ParNomRecherche[$boiteRecherche.Name] = $page }
    $Script:Pages[$Cle] = $page

    # Entrée de navigation
    $rb = New-Object System.Windows.Controls.RadioButton
    $rb.Style = $Script:Fenetre.FindResource('Nav')
    $g = New-Grille @('26', '*', 'Auto')
    # Icône et libellé héritent de la couleur du bouton (gris, blanc quand la page est active).
    $ic = New-Glyphe $Glyphe 15; $ic.ClearValue([System.Windows.Controls.TextBlock]::ForegroundProperty)
    Add-Cellule $g $ic 0
    $lib = New-Object System.Windows.Controls.TextBlock; $lib.Text = $Titre; $lib.VerticalAlignment = 'Center'
    $lib.TextTrimming = 'CharacterEllipsis'; $lib.ToolTip = $Titre
    Add-Cellule $g $lib 1
    $rb.HorizontalContentAlignment = 'Stretch'
    if ($null -ne $Nombre) {
        $nb = New-Texte ([string]$Nombre) $Script:C.Discret 11.5; $nb.VerticalAlignment = 'Center'; $nb.Margin = '8,0,0,0'
        Add-Cellule $g $nb 2
    }
    $rb.Content = $g
    $rb.Tag = $Cle
    $rb.Add_Checked({ Show-Page $this.Tag })
    [void](Get-Ctrl 'Navigation').Children.Add($rb)
    $Script:Nav[$Cle] = $rb
    return $page
}
$Script:ParNomRecherche = @{}

function Build-Page([string]$Cle) {
    $page = $Script:Pages[$Cle]
    if (-not $page -or $page.Construite) { return }
    $Script:Fenetre.Cursor = 'Wait'
    try { & $page.Construire $page; $page.Construite = $true; if ($page.Lignes.Count) { Update-Filtre $page }; Update-Statuts $Cle; Update-Compteur $Cle }
    catch {
        # La page reste affichée telle quelle : on ne réessaie pas en boucle.
        $page.Construite = $true
        Write-Journal "Erreur à l'ouverture de la page $Cle : $($_.Exception.Message) (ligne $($_.InvocationInfo.ScriptLineNumber))" 'Erreur'
    }
    finally { $Script:Fenetre.Cursor = $null }
}
function Show-Page([string]$Cle) {
    foreach ($p in $Script:Pages.Values) { $p.Grille.Visibility = 'Collapsed' }
    $page = $Script:Pages[$Cle]
    $Script:PageCourante = $page
    Build-Page $Cle
    $page.Grille.Visibility = 'Visible'
}

function Select-Page([string]$Cle) { $Script:Nav[$Cle].IsChecked = $true }

function Add-Section($Page, [string]$Texte, [string]$Categorie = $null, [string]$Glyphe = $null) {
    $sp = New-Object System.Windows.Controls.StackPanel; $sp.Orientation = 'Horizontal'; $sp.Margin = '4,20,0,8'
    if ($Glyphe) { $gl = New-Glyphe $Glyphe 13 $Script:C.Accent; $gl.Margin = '0,0,9,0'; [void]$sp.Children.Add($gl) }
    $t = New-Texte $Texte.ToUpper() $Script:C.Discret 11.5
    $t.FontWeight = 'SemiBold'; $t.VerticalAlignment = 'Center'
    [void]$sp.Children.Add($t)
    [void]$Page.Liste.Children.Add($sp)
    if ($Categorie) { $Page.Titres[$Categorie] = $sp }
    return $sp
}

function Get-GlypheSection($T) {
    if (-not $T.Theme) { return $(if ($T.Id -like 'SVC_*') { 'E912' } else { 'E713' }) }
    $th = $Script:Themes[$T.Theme]
    if ($th -and $th.Sections.Contains($T.Section)) { return $th.Sections[$T.Section] }
    if ($T.Theme -eq 'Outils' -and $Script:SectionsOutils.Contains($T.Section)) { return $Script:SectionsOutils[$T.Section] }
    if ($th) { return $th.Glyphe }
    return 'E713'
}

# Ajoute une ligne à la page (ou dans le pack en cours de remplissage). Avec un Id, on retient si elle concerne ce PC.
function Add-Ligne($Page, $Element, [string]$Texte, [string]$Niveau, [string]$Categorie, $Case = $null, [string]$Id = '') {
    $cible = if ($Page.ConteneurCourant) { $Page.ConteneurCourant } else { $Page.Liste }
    [void]$cible.Children.Add($Element)
    $inc = $null
    if ($Id -and $Script:ParId.ContainsKey($Id)) { $inc = Get-Incompatibilite $Script:ParId[$Id] }
    [void]$Page.Lignes.Add(@{ Element = $Element; Texte = $Texte; Niveau = $Niveau; Categorie = $Categorie; Case = $Case; Id = $Id; Incompatible = $inc })
}

# ----- Packs : les réglages sûrs d'une même section regroupés en une ligne qu'on peut déplier -----
$Script:PacksParNom = @{}
$Script:PackDeLigne = @{}
$Script:SyncPack = $false
function Update-EtatPack($Pk) {
    if (-not $Pk -or $Script:SyncPack) { return }
    $cases = @($Pk.Membres | Where-Object { -not $_.Incompatible -or $Script:ToutAfficher } | ForEach-Object { $_.Case })
    $n = @($cases | Where-Object { $_.IsChecked }).Count
    $Script:SyncPack = $true
    try {
        if ($n -eq 0) { $Pk.Case.IsChecked = $false }
        elseif ($n -eq $cases.Count) { $Pk.Case.IsChecked = $true }
        else { $Pk.Case.IsChecked = $null }
    } finally { $Script:SyncPack = $false }
    $Pk.Info.Text = if ($n -eq 0) { "$($cases.Count) réglages" } else { "$n / $($cases.Count) cochés" }
}
function Add-Pack($Page, [string]$Section, [string]$Categorie, [object[]]$Reglages, [string]$CleCatalogue) {
    $cle = "$Categorie#pack"
    $titre = "Pack sûr : $Section"
    $carte = New-Carte
    $carte.Tag = $cle
    $g = New-Grille @('Auto', 'Auto', '*', 'Auto')
    $case = New-Object System.Windows.Controls.CheckBox; $case.Margin = '0,0,12,0'; $case.Tag = $cle
    Set-LibelleCase $case 'Ne rien faire' 'Appliquer tout'
    $case.Add_Indeterminate({ $x = $this.Content; $x.Text = 'En partie'; $x.Foreground = Get-Couleur '#B9AFFF' })
    $case.ToolTip = 'Allumé = tous les réglages de ce pack seront faits quand tu cliqueras sur Appliquer.'
    $icone = New-Object System.Windows.Controls.Border; $icone.Width = 32; $icone.Height = 32; $icone.CornerRadius = '9'; $icone.Margin = '0,0,12,0'
    $icone.Background = Get-CouleurAlpha $Script:C.Vert 0x1E
    $gi = New-Glyphe 'E8F1' 14 $Script:C.Vert; $gi.HorizontalAlignment = 'Center'; $icone.Child = $gi
    $textes = New-Object System.Windows.Controls.StackPanel; $textes.VerticalAlignment = 'Center'
    $nom = New-Texte $titre $Script:C.Texte 13.5; $nom.FontWeight = 'SemiBold'
    [void]$textes.Children.Add($nom)
    $apercuNoms = @($Reglages | Select-Object -First 3 | ForEach-Object { $_.Nom }) -join ', '
    if ($Reglages.Count -gt 3) { $apercuNoms += " et $($Reglages.Count - 3) autres" }
    $resume = New-Texte $apercuNoms $Script:C.Discret 12 '0,2,12,0'
    $resume.TextTrimming = 'CharacterEllipsis'; $resume.TextWrapping = 'NoWrap'
    [void]$textes.Children.Add($resume)
    $bas = New-Object System.Windows.Controls.WrapPanel; $bas.Margin = '0,6,0,0'
    $info = New-Pastille "$($Reglages.Count) réglages" $Script:C.Vert
    [void]$bas.Children.Add($info)
    [void]$textes.Children.Add($bas)
    $fleche = New-BoutonIcone 'E70D' 'Voir les réglages du pack un par un' { Switch-Pack $this.Tag } $cle
    Add-Cellule $g $case 0; Add-Cellule $g $icone 1; Add-Cellule $g $textes 2; Add-Cellule $g $fleche 3
    $carte.Child = $g
    $zone = New-Object System.Windows.Controls.StackPanel; $zone.Margin = '28,0,0,6'; $zone.Visibility = 'Collapsed'
    $pk = @{
        Element = $carte; Zone = $zone; Texte = ''; Niveau = 'S'; Categorie = $Categorie; Case = $case; EstPack = $true
        Membres = (New-Object System.Collections.ArrayList); Ouvert = $false; Page = $Page; Info = $info.Child.Children[1]
        Fleche = $fleche; Titre = $titre; CleCatalogue = $CleCatalogue; Correspond = $true
    }
    $Script:PacksParNom[$cle] = $pk
    $case.Add_Click({
        $pk = $Script:PacksParNom[$this.Tag]
        $oui = [bool]$this.IsChecked
        $Script:SyncPack = $true
        try { foreach ($mb in $pk.Membres) { if ((-not $mb.Incompatible -or $Script:ToutAfficher) -and $mb.Case.IsEnabled) { $mb.Case.IsChecked = $oui } } } finally { $Script:SyncPack = $false }
        Update-EtatPack $pk
        Update-Compteur $pk.CleCatalogue
    })
    $carte.Add_MouseEnter({
        $this.Background = Get-Couleur $Script:C.Survol
        $pk = $Script:PacksParNom[$this.Tag]
        $noms = (@($pk.Membres) | ForEach-Object { '•  ' + $Script:ParId[$_.Id].Nom }) -join "`n"
        Request-Description { param($x) Set-Description $x[0] 'E8F1' @( , @('Sûr', $Script:C.Vert)) "Les réglages sans risque de cette section, en un seul interrupteur. Clique sur la ligne pour les voir un par un et en retirer si tu veux.`n`n$($x[1])" '' 'Chaque réglage reste annulable un par un.' } @($pk.Titre, $noms)
    })
    $carte.Add_MouseLeave({ $this.Background = Get-Couleur $Script:C.Carte })
    $carte.Add_MouseLeftButtonUp({ Switch-Pack $this.Tag })
    [void]$Page.Liste.Children.Add($carte)
    [void]$Page.Liste.Children.Add($zone)
    [void]$Page.Lignes.Add($pk)
    $Page.ConteneurCourant = $zone
    try {
        foreach ($t in $Reglages) {
            try {
                Add-LigneTweak $Page $t $CleCatalogue
                $r = $Page.Lignes[$Page.Lignes.Count - 1]
                $r.Pack = $pk; [void]$pk.Membres.Add($r); $Script:PackDeLigne[$t.Id] = $pk
            } catch { Write-Journal "Réglage $($t.Id) ignoré : $($_.Exception.Message)" 'Erreur' }
        }
    } finally { $Page.ConteneurCourant = $null }
    $pk.Texte = $titre + ' ' + (@($pk.Membres | ForEach-Object { $_.Texte }) -join ' ')
    Update-EtatPack $pk
}
function Switch-Pack([string]$Cle) {
    $pk = $Script:PacksParNom[$Cle]
    if (-not $pk) { return }
    $pk.Ouvert = -not $pk.Ouvert
    $pk.Fleche.Content = [string][char][Convert]::ToInt32($(if ($pk.Ouvert) { 'E70E' } else { 'E70D' }), 16)
    Update-Filtre $pk.Page
}

function Update-Filtre($Page) {
    $q = if ($Page.Recherche) { $Page.Recherche.Text.Trim() } else { '' }
    $visibles = @{}
    foreach ($r in $Page.Lignes) { if ($r.EstPack) { $r.Correspond = $false } }
    foreach ($r in $Page.Lignes) {
        if ($r.EstPack) { continue }
        $ok = ((-not $q) -or ($r.Texte.IndexOf($q, [StringComparison]::OrdinalIgnoreCase) -ge 0)) -and
              ($Page.Filtre -eq 'Tous' -or -not $r.Niveau -or $r.Niveau -eq $Page.Filtre) -and
              ($Script:ToutAfficher -or -not $r.Incompatible)
        $montre = $ok
        if ($r.Pack) { if ($ok) { $r.Pack.Correspond = $true }; $montre = $ok -and ($r.Pack.Ouvert -or $q) }
        $r.Element.Visibility = if ($montre) { 'Visible' } else { 'Collapsed' }
        if ($ok -and $r.Categorie) { $visibles[$r.Categorie] = $true }
    }
    foreach ($r in $Page.Lignes) {
        if (-not $r.EstPack) { continue }
        $r.Element.Visibility = if ($r.Correspond) { 'Visible' } else { 'Collapsed' }
        $r.Zone.Visibility = if ($r.Correspond -and ($r.Ouvert -or $q)) { 'Visible' } else { 'Collapsed' }
    }
    foreach ($c in @($Page.Titres.Keys)) { $Page.Titres[$c].Visibility = if ($visibles[$c]) { 'Visible' } else { 'Collapsed' } }
}

function Update-Compteur([string]$Cle) {
    $page = $Script:Pages[$Cle]
    if (-not $page -or -not $page.Compteur -or $page.SansCompteur) { return }
    $coches = @($page.Lignes | Where-Object { $_.Case -and -not $_.EstPack -and $_.Case.IsChecked })
    $risques = @($coches | Where-Object { $_.Niveau -eq 'A' -or $_.Niveau -eq 'C' }).Count
    $page.Compteur.Text = if ($coches.Count -eq 0) { 'Rien de sélectionné' }
        elseif ($risques) { "$($coches.Count) sélectionné(s), dont $risques orange ou rouge (confirmation pour chacun)" }
        else { "$($coches.Count) sélectionné(s)" }
}

# ----- Lignes de réglages ------------------------------------------------------
$Script:ClicAnnulerUn = {
    $tw = $Script:ParId[$this.Tag]
    $rep = [System.Windows.MessageBox]::Show("Annuler « $($tw.Nom) » et remettre les valeurs d'origine ?", 'Tweakium', 'YesNo', 'Question')
    if ($rep -eq 'Yes') {
        try { Undo-Tweak $tw; if ($tw.Explorateur) { Restart-Explorateur } } catch { Write-Journal "ÉCHEC de l'annulation : $($_.Exception.Message)" 'Erreur' }
        Update-Statuts
    }
}

# Libellé collé à l'interrupteur : dit en clair ce qui se passera (allumé) ou pas (éteint).
function Set-LibelleCase($Case, [string]$Eteint, [string]$Allume) {
    $lib = New-Object System.Windows.Controls.TextBlock
    $lib.FontSize = 11.5; $lib.Width = 78; $lib.FontWeight = 'SemiBold'; $lib.TextWrapping = 'NoWrap'
    $lib.Tag = @($Eteint, $Allume)
    $lib.Text = $Eteint; $lib.Foreground = Get-Couleur $Script:C.Discret
    $Case.Content = $lib
    $Case.Add_Checked({ $x = $this.Content; $x.Text = $x.Tag[1]; $x.Foreground = Get-Couleur '#B9AFFF' })
    $Case.Add_Unchecked({ $x = $this.Content; $x.Text = $x.Tag[0]; $x.Foreground = Get-Couleur $Script:C.Discret })
}
# Bandeau d'aide en haut des pages : ce que veut dire l'interrupteur, et où lire l'état actuel.
function Add-Aide($Page, [string]$Texte) {
    $c = New-Carte '0,0,0,12' '14,10'
    $c.Background = Get-CouleurAlpha $Script:C.Accent 0x14; $c.BorderBrush = Get-CouleurAlpha $Script:C.Accent 0x55
    $g = New-Grille @('Auto', '*')
    $gl = New-Glyphe 'E946' 15 '#B9AFFF'; $gl.Margin = '0,1,12,0'; $gl.VerticalAlignment = 'Top'
    $tb = New-Texte $Texte $Script:C.Sous 12.5; $tb.LineHeight = 19
    Add-Cellule $g $gl 0; Add-Cellule $g $tb 1
    $c.Child = $g
    [void]$Page.Liste.Children.Add($c)
}
$Script:AideReglages = "Allumé = sera fait quand tu cliques sur Appliquer. Éteint = on n'y touche pas. L'état de ton PC, c'est l'étiquette : « Déjà actif » ou « Fait par l'outil » (↶ pour annuler)."
$Script:AideServices = "Allumé (« Couper ») = le service sera arrêté quand tu cliques sur Appliquer. Éteint (« Laisser ») = on n'y touche pas. « Maintenant : … » = son état actuel."

function Add-LigneTweak($Page, $t, [string]$CleCatalogue) {
    $carte = New-Carte
    $carte.Tag = $t.Id
    $g = New-Grille @('Auto', 'Auto', '*', 'Auto', 'Auto')
    $case = New-Object System.Windows.Controls.CheckBox
    $case.Tag = $CleCatalogue; $case.Margin = '0,0,12,0'
    $icone = New-Object System.Windows.Controls.Border; $icone.Width = 32; $icone.Height = 32; $icone.CornerRadius = '9'; $icone.Margin = '0,0,12,0'
    $couleurIcone = $Script:CouleursNiveau[$t.Niveau]
    $icone.Background = Get-CouleurAlpha $couleurIcone 0x1E
    $gi = New-Glyphe (Get-GlypheSection $t) 14 $couleurIcone; $gi.HorizontalAlignment = 'Center'; $icone.Child = $gi
    $case.Uid = $t.Id
    $case.Add_Checked({ Update-Compteur $this.Tag; Update-EtatPack $Script:PackDeLigne[$this.Uid] })
    $case.Add_Unchecked({ Update-Compteur $this.Tag; Update-EtatPack $Script:PackDeLigne[$this.Uid] })
    $estService = ($t.Id -like 'SVC_*')
    if ($estService) { Set-LibelleCase $case 'Laisser' 'Couper'; $case.ToolTip = 'Allumé = ce service sera coupé quand tu cliqueras sur Appliquer. Éteint = on n''y touche pas.' }
    else { Set-LibelleCase $case 'Ne rien faire' 'Appliquer'; $case.ToolTip = 'Allumé = ce réglage sera fait quand tu cliqueras sur Appliquer. Éteint = on n''y touche pas.' }
    $textes = New-Object System.Windows.Controls.StackPanel; $textes.VerticalAlignment = 'Center'
    $nom = New-Texte $t.Nom $Script:C.Texte 13.5; $nom.FontWeight = 'SemiBold'
    [void]$textes.Children.Add($nom)
    [void]$textes.Children.Add((New-Texte (Get-Resume $t.Description) $Script:C.Discret 12 '0,2,12,0'))
    $pastilles = New-Object System.Windows.Controls.WrapPanel; $pastilles.Orientation = 'Horizontal'; $pastilles.Margin = '0,6,0,0'
    $actuel = $null
    if ($estService) {
        $actuel = New-Pastille 'Maintenant : …' $Script:C.Discret
        $actuel.ToolTip = 'État actuel de ce service sur ton PC (ce n''est pas un bouton).'
        [void]$pastilles.Children.Add($actuel)
    }
    $statut = New-Pastille 'Appliqué' $Script:C.Accent; $statut.Visibility = 'Collapsed'
    [void]$pastilles.Children.Add($statut)
    if ($t.Presets -contains 'Recommande') { [void]$pastilles.Children.Add((New-Pastille 'Recommandé' '#C08CFF')) }
    if (Test-Apercu $t.Id) {
        $pa = New-Pastille 'Aperçu' '#FF8FC7'; $pa.Tag = $t.Id; $pa.ToolTip = 'Aperçu'
        [System.Windows.Controls.ToolTipService]::SetShowDuration($pa, 60000)
        $pa.Add_ToolTipOpening({ $v = New-Apercu $this.Tag 300; if ($v) { $this.ToolTip = $v } })
        [void]$pastilles.Children.Add($pa)
    }
    foreach ($us in @($t.Usages)) { if ($us) { [void]$pastilles.Children.Add((New-Pastille $us $Script:C.Bleu)) } }
    [void]$pastilles.Children.Add((New-Pastille $Script:NomsNiveau[$t.Niveau] $Script:CouleursNiveau[$t.Niveau]))
    $raisonInc = Get-Incompatibilite $t
    if ($raisonInc) { $pi = New-Pastille 'Pas pour ce PC' $Script:C.Discret; $pi.ToolTip = $raisonInc; [void]$pastilles.Children.Add($pi) }
    $annuler = New-BoutonIcone 'E7A7' 'Annuler ce réglage (remettre les valeurs d''origine)' $Script:ClicAnnulerUn $t.Id
    $annuler.Margin = '4,0,0,0'
    [void]$textes.Children.Add($pastilles)
    Add-Cellule $g $case 0; Add-Cellule $g $icone 1; Add-Cellule $g $textes 2; Add-Cellule $g $annuler 4
    $carte.Child = $g
    if ($Script:CochesEnAttente.Contains($t.Id)) { $case.IsChecked = $true }
    $carte.Add_MouseEnter({ $this.Background = Get-Couleur $Script:C.Survol; Request-Description { param($x) Show-DescriptionTweak $x } $Script:ParId[$this.Tag] })
    $carte.Add_MouseLeave({ $this.Background = Get-Couleur $Script:C.Carte })
    $carte.Add_MouseLeftButtonUp({ $l = $Script:Lignes[$this.Tag]; if ($l -and $l.Case.IsEnabled) { $l.Case.IsChecked = -not $l.Case.IsChecked } })
    $cleSection = if ($t.CleSection -and $CleCatalogue -ne 'Services') { $t.CleSection } else { $t.Categorie }
    Add-Ligne $Page $carte "$($t.Nom) $($t.Description) $($t.Categorie) $($t.Id)" $t.Niveau $cleSection $case $t.Id
    $Script:Lignes[$t.Id] = @{ Case = $case; Statut = $statut; Bouton = $annuler; Actuel = $actuel }
    if ($null -eq $Page.Ids) { $Page.Ids = New-Object System.Collections.ArrayList }
    [void]$Page.Ids.Add($t.Id)
}

# Met à jour les pastilles d'état. Avec une clé de page : seulement les lignes de cette page (plus rapide).
# Les états sont vérifiés par petits paquets pendant que la fenêtre est libre : elle ne fige jamais.
$Script:FileStatuts = New-Object 'System.Collections.Generic.Queue[string]'
$Script:EnFileStatuts = New-Object 'System.Collections.Generic.HashSet[string]'
$Script:AttenteAppx = New-Object 'System.Collections.Generic.List[string]'
$Script:CacheServices = $null
function Get-EtatServiceActuel([string]$Nom) {
    if ($null -eq $Script:CacheServices) {
        $Script:CacheServices = @{}
        try { Add-Type -AssemblyName System.ServiceProcess -ErrorAction SilentlyContinue } catch { }
        try { foreach ($sc in [System.ServiceProcess.ServiceController]::GetServices()) { $Script:CacheServices[$sc.ServiceName.ToLower()] = $sc } } catch { }
    }
    $sc = $Script:CacheServices[$Nom.ToLower()]
    if (-not $sc) {
        # Services « par utilisateur » (ex. CDPUserSvc_1a2b3) : on cherche par préfixe.
        $cleSvc = @($Script:CacheServices.Keys | Where-Object { $_ -like ($Nom.ToLower() + '_*') })[0]
        if ($cleSvc) { $sc = $Script:CacheServices[$cleSvc] }
    }
    if (-not $sc) { return @('Maintenant : absent', $Script:C.Discret, 'Ce service n''existe pas sur ton Windows.') }
    $demarrage = ''
    try { $demarrage = [string]$sc.StartType } catch { }
    if ($demarrage -eq 'Disabled') { return @('Maintenant : désactivé', $Script:C.Discret, 'Le service est désactivé : il ne démarre jamais.') }
    if ([string]$sc.Status -eq 'Running') {
        $plus = if ($demarrage -eq 'Manual') { ' Il est en Manuel : une appli l''a démarré.' } else { ' Il démarre avec Windows.' }
        return @('Maintenant : en marche', $Script:C.Vert, "Le service tourne en ce moment.$plus")
    }
    if ($demarrage -eq 'Manual') { return @('Maintenant : arrêté (manuel)', $Script:C.Sous, 'Arrêté, mais une appli peut le démarrer si elle en a besoin.') }
    return @('Maintenant : arrêté', $Script:C.Sous, 'Le service est arrêté en ce moment.')
}
$Script:EtiquettesServices = @{
    'Appliqué'      = @('Coupé par l''outil', $Script:C.Accent, 'Tweakium a coupé ce service. Le bouton ↶ de la ligne le remet comme avant.')
    'Déjà en place' = @('Déjà réglé ainsi', $Script:C.Bleu, 'Le démarrage de ce service est déjà réglé comme l''outil le ferait. Rien à faire.')
}
function Update-Statuts([string]$Cle) {
    $Script:CacheServices = $null
    $ids = if ($Cle -and $Script:Pages[$Cle] -and $Script:Pages[$Cle].Ids) { @($Script:Pages[$Cle].Ids) } else { @($Script:Lignes.Keys) }
    foreach ($idLigne in $ids) { if ($Script:EnFileStatuts.Add([string]$idLigne)) { $Script:FileStatuts.Enqueue([string]$idLigne) } }
    if ($Script:MinuteurStatuts) { $Script:MinuteurStatuts.Start() }
    Update-Accueil
}
function Step-Statuts {
    $chrono = [System.Diagnostics.Stopwatch]::StartNew()
    # Les applis attendent la liste lue en arrière-plan, puis repassent dans la file.
    if ($Script:AttenteAppx.Count -and (Test-AppxPrete)) {
        foreach ($id in @($Script:AttenteAppx)) { if ($Script:EnFileStatuts.Add($id)) { $Script:FileStatuts.Enqueue($id) } }
        $Script:AttenteAppx.Clear()
    }
    while ($Script:FileStatuts.Count -and $chrono.ElapsedMilliseconds -lt 25) {
        $id = $Script:FileStatuts.Dequeue(); [void]$Script:EnFileStatuts.Remove($id)
        $t = $Script:ParId[$id]
        if ($t -and $t.Appx -and -not $Script:Etat.ContainsKey($t.Id) -and -not (Test-AppxPrete)) {
            if (-not $Script:AttenteAppx.Contains($id)) { $Script:AttenteAppx.Add($id) }
            continue
        }
        try { Set-StatutLigne $id } catch { }
    }
    if (-not $Script:FileStatuts.Count -and -not $Script:AttenteAppx.Count) { $Script:MinuteurStatuts.Stop() }
}
function Set-StatutLigne([string]$idLigne) {
        $t = $Script:ParId[$idLigne]
        $l = $Script:Lignes[$idLigne]
        if (-not $t -or -not $l) { return }
        $s = Get-StatutTweak $t
        $et = $Script:Etiquettes[[string]$s]
        if ($t.Id -like 'SVC_*' -and $Script:EtiquettesServices[[string]$s] -and -not ($Script:Simulation -and $s -eq 'Appliqué')) { $et = $Script:EtiquettesServices[[string]$s] }
        if ($l.Actuel -and @($t.Services).Count -and $t.Services[0].Nom) {
            $ea = Get-EtatServiceActuel $t.Services[0].Nom
            $l.Actuel.ToolTip = $ea[2]
            $l.Actuel.Background = Get-CouleurAlpha $ea[1] 0x24
            $l.Actuel.Child.Children[0].Fill = Get-Couleur $ea[1]
            $l.Actuel.Child.Children[1].Text = $ea[0]
            $l.Actuel.Child.Children[1].Foreground = Get-Couleur $ea[1]
        }
        if ($et) {
            $couleur = $et[1]
            $l.Statut.Visibility = 'Visible'
            $l.Statut.ToolTip = $et[2]
            $l.Statut.Background = Get-CouleurAlpha $couleur 0x24
            $l.Statut.Child.Children[0].Fill = Get-Couleur $couleur
            $l.Statut.Child.Children[1].Text = $et[0]
            $l.Statut.Child.Children[1].Foreground = Get-Couleur $couleur
        } else { $l.Statut.Visibility = 'Collapsed' }
        $l.Bouton.IsEnabled = $Script:Etat.ContainsKey($t.Id)
        $l.Bouton.Visibility = if ($t.Irreversible) { 'Hidden' } else { 'Visible' }
}
$Script:MinuteurStatuts = New-Object System.Windows.Threading.DispatcherTimer ([System.Windows.Threading.DispatcherPriority]::Background)
$Script:MinuteurStatuts.Interval = [TimeSpan]::FromMilliseconds(15)
$Script:MinuteurStatuts.Add_Tick({ Step-Statuts })

# Étiquettes d'état affichées (le moteur garde ses valeurs internes).
$Script:Etiquettes = @{
    'Appliqué'      = @('Fait par l''outil', $Script:C.Accent, 'Tweakium a fait ce réglage. Le bouton ↶ de la ligne remet exactement comme avant.')
    'Déjà en place' = @('Déjà actif', $Script:C.Bleu, 'Windows est déjà réglé comme ça (de base, ou par un autre outil). Rien à faire.')
    'Installée'     = @('Appli présente', $Script:C.Discret, 'Cette appli est installée sur ton PC.')
    'Absente'       = @('Déjà supprimée', $Script:C.Bleu, 'Cette appli n''est pas (ou plus) installée. Rien à faire.')
    'Absent'        = @('Absent de ce Windows', $Script:C.Discret, 'Ce service n''existe pas sur ton Windows. Rien à faire.')
}
if ($Script:Simulation) {
    # En simulation rien n'est écrit : on ne fait pas croire que le réglage est fait.
    $Script:Etiquettes['Appliqué'] = @('Simulé (rien écrit)', $Script:C.Orange, 'Mode simulation : l''outil a fait semblant. Rien n''a été changé sur ton PC, et ça disparaît à la fermeture.')
}
$Script:CochesEnAttente = New-Object 'System.Collections.Generic.HashSet[string]'
function Get-ClesCatalogue([string]$Catalogue) { if ($Catalogue -eq '*') { @($Script:Catalogues.Keys) } else { @($Catalogue) } }
function Set-Coches([string]$Catalogue, [scriptblock]$Filtre) {
    foreach ($cle in (Get-ClesCatalogue $Catalogue)) {
        foreach ($t in $Script:Catalogues[$cle]) {
            $oui = [bool](& $Filtre $t)
            if ($oui -and -not $Script:ToutAfficher -and (Get-Incompatibilite $t)) { $oui = $false }
            $l = $Script:Lignes[$t.Id]
            if ($l) { $l.Case.IsChecked = $oui }
            elseif ($oui) { [void]$Script:CochesEnAttente.Add($t.Id) } else { [void]$Script:CochesEnAttente.Remove($t.Id) }
        }
    }
}

function Get-Coches([string]$Catalogue) {
    foreach ($cle in (Get-ClesCatalogue $Catalogue)) {
        foreach ($t in $Script:Catalogues[$cle]) {
            $l = $Script:Lignes[$t.Id]
            if (($l -and $l.Case.IsChecked) -or (-not $l -and $Script:CochesEnAttente.Contains($t.Id))) { $t }
        }
    }
}

$Script:ClicAppliquer = {
    $liste = @(Get-Coches $this.Tag)
    $scripts = @(Get-ScriptsCoches $this.Tag)
    if ($liste.Count -eq 0 -and $scripts.Count -eq 0) { Write-Journal 'Coche au moins un réglage ou un script.' 'Attention'; return }
    $risques = @($liste | Where-Object { $_.Niveau -ne 'S' }).Count
    $msg = "Appliquer $($liste.Count) réglage(s)"
    if ($scripts.Count) { $msg += " et lancer $($scripts.Count) script(s) Ultimate" }
    $msg += " ?`n`nUn point de restauration sera créé d'abord.`nLes réglages déjà appliqués par l'outil sont ignorés."
    if ($risques) { $msg += "`n`n$risques élément(s) orange ou rouge : je te demanderai pour chacun." }
    if ($scripts.Count) { $msg += "`n`nScripts (chacun s'ouvre dans sa fenêtre, avec son menu, après les réglages) :`n" + (($scripts | ForEach-Object { "  •  $($_.Nom)" }) -join "`n") }
    if ([System.Windows.MessageBox]::Show($msg, 'Tweakium', 'YesNo', 'Question') -ne 'Yes') { return }
    $Script:Fenetre.Cursor = 'Wait'
    try {
        if ($liste.Count) { Invoke-Selection $liste $Script:ConfirmerGUI $Script:ChoisirGUI }
        elseif ($scripts.Count) { [void](New-PointRestauration) }
        foreach ($u in $scripts) {
            if ($u.Niveau -ne 'S') {
                $rep = [System.Windows.MessageBox]::Show("$($Script:NomsNiveau[$u.Niveau]) : lancer « $($u.Nom) » ?`n`n$($u.Description)", 'Tweakium : script Ultimate', 'YesNo', $(if ($u.Niveau -eq 'C') { 'Stop' } else { 'Warning' }))
                if ($rep -ne 'Yes') { continue }
            }
            Start-ScriptUltimate $u
            $Script:LignesUltimate[$u.Fichier].Case.IsChecked = $false
        }
    }
    finally { $Script:Fenetre.Cursor = $null; Update-Statuts }
}

$Script:ClicAnnulerSel = {
    $liste = @(Get-Coches $this.Tag | Where-Object { $Script:Etat.ContainsKey($_.Id) })
    if ($liste.Count -eq 0) { Write-Journal 'Aucun réglage coché n''a été appliqué par l''outil.' 'Attention'; return }
    if ([System.Windows.MessageBox]::Show("Annuler $($liste.Count) réglage(s) et remettre les valeurs d'origine ?", 'Tweakium', 'YesNo', 'Question') -ne 'Yes') { return }
    $Script:Fenetre.Cursor = 'Wait'
    try { Undo-Selection $liste } finally { $Script:Fenetre.Cursor = $null; Update-Statuts }
}

function Update-BarreCompacte($Page) {
    if (-not $Page -or $Page.Barre.ActualWidth -le 0) { return }
    $liste = @($Page.Boutons.Children)
    if ($liste.Count -lt 2) { return }
    if (-not $Page.LargeurPleine) {
        $Page.Boutons.Measure((New-Object System.Windows.Size ([double]::PositiveInfinity), ([double]::PositiveInfinity)))
        $Page.LargeurPleine = $Page.Boutons.DesiredSize.Width
    }
    $compact = ($Page.Barre.ActualWidth - 260) -lt $Page.LargeurPleine
    for ($i = 0; $i -lt $liste.Count - 1; $i++) {
        $b = $liste[$i]
        if ($b.Content -is [System.Windows.Controls.StackPanel] -and $b.Content.Children.Count -ge 2) {
            $b.Content.Children[1].Visibility = if ($compact) { 'Collapsed' } else { 'Visible' }
            $b.Content.Children[0].Margin = if ($compact) { '0' } else { '0,0,8,0' }
            if (-not $b.ToolTip) { $b.ToolTip = $b.Content.Children[1].Text }
        }
    }
}

function Add-BarreReglages($Page, [string]$Cle, [object[]]$Extras) {
    foreach ($e in @($Extras)) { if ($e) { [void]$Page.Boutons.Children.Add($e) } }
    [void]$Page.Boutons.Children.Add((New-Bouton 'Tout décocher' { Set-Coches $this.Tag { param($t) $false }; Clear-CochesScripts $this.Tag } $Cle $null 'E894'))
    [void]$Page.Boutons.Children.Add((New-Bouton 'Annuler la sélection' $Script:ClicAnnulerSel $Cle 'BoutonDanger' 'E7A7'))
    $app = New-Bouton 'Appliquer la sélection' $Script:ClicAppliquer $Cle 'BoutonAccent' 'E73E'
    $app.Margin = '0'
    [void]$Page.Boutons.Children.Add($app)
    $Page.Barre.Visibility = 'Visible'
}

function Build-PageTheme($Page, [string]$Cle) {
    if ($Cle -ne 'Outils') { Add-Aide $Page $Script:AideReglages }
    $sections = [ordered]@{}
    $def = if ($Script:Themes.Contains($Cle)) { $Script:Themes[$Cle].Sections } elseif ($Cle -eq 'Outils') { $Script:SectionsOutils } else { @{} }
    foreach ($nom in $def.Keys) { $sections[$nom] = $def[$nom] }
    $reglages = @($Script:Catalogues[$Cle] | Where-Object { $_ })
    $scripts = @($Script:CatalogueUltimate | Where-Object { $_.Theme -eq $Cle } | Sort-Object { $_.Niveau }, { $_.Nom })
    foreach ($x in ($reglages + $scripts)) { if (-not $sections.Contains($x.Section)) { $sections[$x.Section] = 'E713' } }
    $ordreNiveau = @{ S = 0; A = 1; C = 2 }
    foreach ($nom in $sections.Keys) {
        $r = @($reglages | Where-Object { $_.Section -eq $nom } | Sort-Object { $ordreNiveau[[string]$_.Niveau] }, { -[int]($_.Presets -contains 'Recommande') }, { $_.Nom })
        $u = @($scripts | Where-Object { $_.Section -eq $nom })
        if (($r.Count + $u.Count) -eq 0) { continue }
        [void](Add-Section $Page "$nom  ·  $($r.Count + $u.Count)" "$Cle|$nom" $sections[$nom])
        # Les réglages sûrs (et annulables) d'une section sont regroupés en un pack dépliable : moins de lignes à lire.
        if ($Cle -ne 'Outils') {
            $surs = @($r | Where-Object { $_.Niveau -eq 'S' -and -not $_.Irreversible -and -not $_.Console -and -not (Get-Incompatibilite $_) })
            if ($surs.Count -ge 3) {
                try { Add-Pack $Page $nom "$Cle|$nom" $surs $Cle } catch { Write-Journal "Pack $nom ignoré : $($_.Exception.Message) (ligne $($_.InvocationInfo.ScriptLineNumber))" 'Erreur' }
                $r = @($r | Where-Object { $surs -notcontains $_ })
            }
        }
        foreach ($t in $r) {
            try { Add-LigneTweak $Page $t $Cle } catch { Write-Journal "Réglage $($t.Id) ignoré : $($_.Exception.Message) (ligne $($_.InvocationInfo.ScriptLineNumber))" 'Erreur' }
        }
        foreach ($x in $u) {
            try { Add-LigneUltimate $Page $x } catch { Write-Journal "Script $($x.Fichier) ignoré : $($_.Exception.Message) (ligne $($_.InvocationInfo.ScriptLineNumber))" 'Erreur' }
        }
    }
}

# ----- Page Accueil ------------------------------------------------------------
$Script:Accueil = @{}
function Update-Accueil {
    if (-not $Script:Accueil.Appliques) { return }
    $n = $Script:Etat.Count
    $Script:Accueil.Appliques.Text = [string]$n
    $sp = $Script:Accueil.Liste; $sp.Children.Clear()
    if ($n -eq 0) { [void]$sp.Children.Add((New-Texte 'Aucun réglage appliqué par l''outil pour l''instant.' $Script:C.Discret 12.5)) }
    else {
        $i = 0
        foreach ($id in @($Script:Etat.Keys)) {
            if ($i -ge 10) { [void]$sp.Children.Add((New-Texte "… et $($n - 10) autre(s)." $Script:C.Discret 12.5)); break }
            $t = $Script:ParId[$id]
            $nom = if ($t) { $t.Nom } else { $id }
            $ligne = New-Object System.Windows.Controls.StackPanel; $ligne.Orientation = 'Horizontal'; $ligne.Margin = '0,3'
            [void]$ligne.Children.Add((New-Glyphe 'E73E' 12 $Script:C.Vert)); $ligne.Children[0].Margin = '0,0,8,0'
            [void]$ligne.Children.Add((New-Texte $nom $Script:C.Texte 12.5))
            [void]$sp.Children.Add($ligne); $i++
        }
    }
    $Script:Accueil.ToutAnnuler.IsEnabled = ($n -gt 0)
}

function New-Statistique([string]$Glyphe, [string]$Valeur, [string]$Libelle, [string]$Couleur) {
    $c = New-Carte '0,0,12,12' '18,16'
    $c.Width = 190
    $sp = New-Object System.Windows.Controls.StackPanel
    $ic = New-Object System.Windows.Controls.Border; $ic.Width = 34; $ic.Height = 34; $ic.CornerRadius = '10'; $ic.HorizontalAlignment = 'Left'
    $ic.Background = Get-CouleurAlpha $Couleur 0x26; $gl = New-Glyphe $Glyphe 16 $Couleur; $gl.HorizontalAlignment = 'Center'; $ic.Child = $gl
    $v = New-Texte $Valeur $Script:C.Texte 26 '0,12,0,0'; $v.FontWeight = 'SemiBold'; $v.FontFamily = 'Segoe UI Variable Display, Segoe UI'
    [void]$sp.Children.Add($ic); [void]$sp.Children.Add($v); [void]$sp.Children.Add((New-Texte $Libelle $Script:C.Sous 12.5))
    $c.Child = $sp
    return @{ Carte = $c; Valeur = $v }
}

# ----- Création des pages -----------------------------------------------------
$nbTweaks = @($Script:TousReglages | Where-Object { -not $_.Masque }).Count

# Profils : cochent les réglages du profil sur toutes les pages (les cases des pages pas encore ouvertes sont mémorisées).
# Questions posées au choix d'un profil : ce que tu utilises est gardé, le reste peut être coupé.
$Script:QuestionsProfil = @(
    @{ Cle = 'Xbox'; Texte = 'Xbox, Game Pass ou Microsoft Store'; Aide = 'Garde les services et applis Xbox (connexion, Game Pass, multijoueur) et le Store.'; Usages = @('Xbox', 'Store', 'Multijoueur'); Exclure = @('*Xbox*', '*GamingApp*') }
    @{ Cle = 'Manette'; Texte = 'Une manette (Xbox, PlayStation, Switch…)'; Aide = 'Garde ce qui sert aux manettes.'; Usages = @('Manette'); Exclure = @() }
    @{ Cle = 'Bluetooth'; Texte = 'Du Bluetooth (casque, manette ou souris sans fil)'; Aide = 'Garde le Bluetooth et l''appairage des appareils.'; Usages = @('Bluetooth', 'Appairage'); Exclure = @() }
    @{ Cle = 'Imprimante'; Texte = 'Une imprimante ou un scanner'; Aide = 'Garde l''impression et la numérisation.'; Usages = @('Imprimante', 'Scanner'); Exclure = @() }
    @{ Cle = 'VPN'; Texte = 'Un VPN (NordVPN, Proton, VPN du travail…)'; Aide = 'Garde les services dont les VPN ont besoin.'; Usages = @('VPN'); Exclure = @() }
    @{ Cle = 'AntiTriche'; Texte = 'Des jeux avec anti-triche (Valorant/Vanguard, FACEIT, ESEA…)'; Aide = 'Garde la sécurité du noyau et la virtualisation que certains anti-triche vérifient.'; Usages = @('Virtualisation'); Exclure = @('HVCI', '*VBS*') }
    @{ Cle = 'Stream'; Texte = 'Tu streames ou tu enregistres (OBS, ShadowPlay, Discord en live)'; Aide = 'Garde la capture et l''enregistrement, et ne met pas le jeu en priorité absolue (ça fait saccader l''encodage d''OBS).'; Usages = @('Stream', 'Capture', 'Enregistrement'); Exclure = @('ProfilMultimedia') }
    @{ Cle = 'Webcam'; Texte = 'Une webcam ou un micro pour les appels'; Aide = 'Garde la webcam et le son des appels.'; Usages = @('Webcam'); Exclure = @() }
    @{ Cle = 'Wifi'; Texte = 'Le Wi-Fi (pas seulement un câble réseau)'; Aide = 'Garde le Wi-Fi.'; Usages = @('Wi-Fi'); Exclure = @() }
    @{ Cle = 'Reseau'; Texte = 'Le partage de fichiers en réseau (NAS, autre PC) ou de connexion'; Aide = 'Garde le réseau local et le partage de connexion.'; Usages = @('Réseau local', 'Partage de connexion'); Exclure = @() }
    @{ Cle = 'Telephone'; Texte = 'Ton téléphone relié au PC (Mobile connecté)'; Aide = 'Garde Mobile connecté et les appareils connectés.'; Usages = @('Téléphone', 'Appareils connectés'); Exclure = @('*YourPhone*', '*CrossDevice*') }
    @{ Cle = 'Hello'; Texte = 'Windows Hello (visage, empreinte, code PIN)'; Aide = 'Garde Windows Hello.'; Usages = @('Windows Hello'); Exclure = @() }
    @{ Cle = 'CastVR'; Texte = 'Caster l''écran (Miracast) ou un casque VR'; Aide = 'Garde le cast et la réalité virtuelle.'; Usages = @('Cast', 'VR'); Exclure = @() }
    @{ Cle = 'Distance'; Texte = 'Le bureau à distance ou des machines virtuelles (WSL, Hyper-V)'; Aide = 'Garde le bureau à distance et la virtualisation.'; Usages = @('Bureau à distance', 'Virtualisation'); Exclure = @('HVCI', '*VBS*', 'WU_WPFFeatureshyperv') }
    @{ Cle = 'Portable'; Texte = 'C''est un PC portable (sur batterie)'; Aide = 'Ne touche pas à la batterie : pas de plan Performances ultimes, veille prolongée et économies USB gardées.'; Usages = @(); Exclure = @('PlanUltime', 'Hibernation', 'EconomiesUSB', 'CAP_TIW_PowerThrottling', 'CAP_PerfUltimes', 'CAP_VeillePro') }
)
$Script:FichierReponses = Join-Path $Script:Dossier 'reponses-profil.json'
$Script:Reponses = $null
$Script:NomProfilChoisi = $null
$Script:CartesProfils = @{}

function Get-ReponsesParDefaut {
    $r = @{}
    foreach ($q in $Script:QuestionsProfil) { $r[$q.Cle] = $true }
    $r['Portable'] = $false
    # Réponses proposées d'après le matériel détecté (tu peux toujours les changer).
    $m = Get-Materiel
    if (-not $m.Inconnu) { $r['Portable'] = [bool]$m.Portable; $r['Bluetooth'] = [bool]$m.Bluetooth; $r['Wifi'] = [bool]$m.Wifi; $r['Imprimante'] = [bool]$m.Imprimante }
    if (Test-Path -LiteralPath $Script:FichierReponses) {
        try { $lu = Get-Content -LiteralPath $Script:FichierReponses -Raw -Encoding UTF8 | ConvertFrom-Json; foreach ($q in $Script:QuestionsProfil) { if ($null -ne $lu.($q.Cle)) { $r[$q.Cle] = [bool]$lu.($q.Cle) } } } catch { }
    }
    return $r
}

# Petite fenêtre de questions. Renvoie les réponses, ou $null si on ferme sans valider.
function Show-QuestionsProfil([string]$NomP) {
    if (-not $Script:Reponses) { $Script:Reponses = Get-ReponsesParDefaut }
    $w = New-Object System.Windows.Window
    $w.Title = "Profil « $NomP » : ce que tu utilises"
    $w.Owner = $Script:Fenetre; $w.WindowStartupLocation = 'CenterOwner'
    $w.Width = 640; $w.SizeToContent = 'Height'; $w.MaxHeight = [Math]::Max(500, $Script:Fenetre.ActualHeight - 40); $w.ResizeMode = 'NoResize'
    $w.Background = Get-Couleur $Script:C.Fond; $w.Foreground = Get-Couleur $Script:C.Texte
    $w.FontFamily = 'Segoe UI Variable Text, Segoe UI'; $w.FontSize = 13
    try { [void]$w.Resources.MergedDictionaries.Add($Script:Fenetre.Resources) } catch { }
    $racine = New-Grille @('*')
    foreach ($h in 'Auto', '*', 'Auto') { $r = New-Object System.Windows.Controls.RowDefinition; $r.Height = $h; [void]$racine.RowDefinitions.Add($r) }
    $haut = New-Object System.Windows.Controls.StackPanel; $haut.Margin = '24,20,24,10'
    $t1 = New-Texte "Avant de cocher le profil « $NomP »" $Script:C.Texte 19; $t1.FontWeight = 'SemiBold'
    [void]$haut.Children.Add($t1)
    [void]$haut.Children.Add((New-Texte "Allume ce que tu utilises : l'outil n'y touchera pas. Éteins ce dont tu ne te sers jamais : ce qui va avec pourra être coupé (les éléments orange restent à confirmer un par un au moment d'appliquer). Tes réponses sont gardées pour la prochaine fois." $Script:C.Sous 12.5 '0,6,0,0'))
    [void]$racine.Children.Add($haut)
    $defile = New-Object System.Windows.Controls.ScrollViewer; $defile.VerticalScrollBarVisibility = 'Auto'; $defile.Padding = '24,0,18,0'
    [System.Windows.Controls.Grid]::SetRow($defile, 1)
    $liste = New-Object System.Windows.Controls.StackPanel
    $cases = @{}
    foreach ($q in $Script:QuestionsProfil) {
        $c = New-Carte '0,0,0,6' '14,9'
        $g = New-Grille @('Auto', '*')
        $cb = New-Object System.Windows.Controls.CheckBox; $cb.Margin = '0,0,12,0'
        Set-LibelleCase $cb 'Non' 'Oui'
        $cb.IsChecked = [bool]$Script:Reponses[$q.Cle]
        $tx = New-Object System.Windows.Controls.StackPanel; $tx.VerticalAlignment = 'Center'
        $tq = New-Texte $q.Texte $Script:C.Texte 13.5; $tq.FontWeight = 'SemiBold'
        [void]$tx.Children.Add($tq)
        [void]$tx.Children.Add((New-Texte ('Si oui : ' + $q.Aide) $Script:C.Discret 12 '0,2,0,0'))
        Add-Cellule $g $cb 0; Add-Cellule $g $tx 1
        $c.Child = $g
        $c.Tag = $cb
        $c.Add_MouseLeftButtonUp({ $this.Tag.IsChecked = -not $this.Tag.IsChecked })
        [void]$liste.Children.Add($c)
        $cases[$q.Cle] = $cb
    }
    $defile.Content = $liste
    [void]$racine.Children.Add($defile)
    $bas = New-Object System.Windows.Controls.StackPanel; $bas.Orientation = 'Horizontal'; $bas.HorizontalAlignment = 'Right'; $bas.Margin = '24,12,24,20'
    $bAnnuler = New-Bouton 'Annuler' { [System.Windows.Window]::GetWindow($this).DialogResult = $false } $null $null 'E711'
    $bOk = New-Bouton 'Cocher le profil' { [System.Windows.Window]::GetWindow($this).DialogResult = $true } $null 'BoutonAccent' 'E73E'
    $bAnnuler.Margin = '0,0,8,0'
    [void]$bas.Children.Add($bAnnuler); [void]$bas.Children.Add($bOk)
    [System.Windows.Controls.Grid]::SetRow($bas, 2)
    [void]$racine.Children.Add($bas)
    $w.Content = $racine
    if (-not $w.ShowDialog()) { return $null }
    $rep = @{}
    foreach ($q in $Script:QuestionsProfil) { $rep[$q.Cle] = [bool]$cases[$q.Cle].IsChecked }
    $Script:Reponses = $rep
    try { $rep | ConvertTo-Json | Set-Content -LiteralPath $Script:FichierReponses -Encoding UTF8 } catch { }
    return $rep
}

# Profils : cochent les réglages du profil sur toutes les pages (les cases des pages pas encore ouvertes sont mémorisées).
function Get-ReglesProfil($Profil, $Rep) {
    $utilises = New-Object 'System.Collections.Generic.HashSet[string]'
    $inutiles = New-Object 'System.Collections.Generic.HashSet[string]'
    $exclus = @()
    foreach ($q in $Script:QuestionsProfil) {
        $oui = $Rep -and [bool]$Rep[$q.Cle]
        if ($oui) { foreach ($u in $q.Usages) { [void]$utilises.Add($u) }; $exclus += $q.Exclure }
        else { foreach ($u in $q.Usages) { [void]$inutiles.Add($u) } }
    }
    $couper = New-Object 'System.Collections.Generic.HashSet[string]'
    foreach ($u in @($Profil.CouperUsages)) { if ($u) { [void]$couper.Add($u) } }
    foreach ($u in $inutiles) { [void]$couper.Add($u) }
    foreach ($u in $utilises) { [void]$couper.Remove($u) }
    return @{ Couper = $couper; Inutiles = $inutiles; Utilises = $utilises; Exclus = $exclus }
}
function Test-DansProfil($T, $Profil, $Regles) {
    if (-not $Regles) { $Regles = @{ Couper = @($Profil.CouperUsages); Inutiles = @(); Utilises = @(); Exclus = @() } }
    if ($T.Id -like 'SVC_*') {
        $us = @($T.Usages | Where-Object { $_ })
        foreach ($u in $us) { if ($Regles.Utilises -contains $u) { return $false } }
        if ($T.Niveau -eq 'S') {
            foreach ($u in $us) { if (-not ($Regles.Couper -contains $u)) { return $false } }
            return $true
        }
        # Orange : seulement si tu as répondu que tu n'utilises rien de ce qu'il fait (confirmé un par un ensuite).
        if ($T.Niveau -eq 'A' -and $us.Count) {
            foreach ($u in $us) { if (-not ($Regles.Inutiles -contains $u)) { return $false } }
            return $true
        }
        return $false
    }
    if (-not $Script:ToutAfficher -and (Get-Incompatibilite $T)) { return $false }
    foreach ($motif in $Regles.Exclus) { if ($T.Id -like $motif) { return $false } }
    if ($Profil.Preset -and @($T.Presets) -contains $Profil.Preset) { return $true }
    return (@($Profil.Reglages) -contains $T.Id)
}
function Update-CartesProfils {
    foreach ($nomC in @($Script:CartesProfils.Keys)) {
        $x = $Script:CartesProfils[$nomC]
        $actif = ($nomC -eq $Script:NomProfilChoisi)
        $x.Carte.BorderBrush = if ($actif) { Get-Couleur $Script:C.Accent } else { Get-Couleur $Script:C.Bord }
        $x.Carte.BorderThickness = if ($actif) { '2' } else { '1' }
        $x.Carte.Background = if ($actif) { Get-CouleurAlpha $Script:C.Accent 0x22 } else { Get-Couleur $Script:C.Carte }
        $x.Pastille.Visibility = if ($actif) { 'Visible' } else { 'Collapsed' }
    }
}
function Hide-PanneauProfil { $Script:PanneauProfil.Visibility = 'Collapsed' }
function Show-PanneauProfil {
    $liste = @(Get-Coches '*')
    $scripts = @(Get-ScriptsCoches '*')
    $risques = @($liste | Where-Object { $_.Niveau -ne 'S' }).Count
    $Script:ProfilTitre.Text = "Profil « $($Script:NomProfilChoisi) » : $($liste.Count) élément(s) cochés"
    $parPage = @($liste | Group-Object { if ($_.Theme) { $_.Theme } else { 'Services' } } | ForEach-Object { "$($_.Name) $($_.Count)" })
    $d = ($parPage -join ' · ')
    if ($risques) { $d += "`n$risques orange ou rouge : je te demanderai pour chacun." }
    if ($scripts.Count) { $d += "`n+ $($scripts.Count) script(s) Ultimate cochés." }
    $Script:ProfilDetail.Text = $d
    $Script:PanneauProfil.Visibility = 'Visible'
}
function Select-Profil([string]$Nom) {
    $rep = Show-QuestionsProfil $Nom
    if ($null -eq $rep) { return }
    $Script:ProfilChoisi = $Script:Profils[$Nom]
    $Script:NomProfilChoisi = $Nom
    $Script:ReglesProfil = Get-ReglesProfil $Script:ProfilChoisi $rep
    Set-Coches '*' { param($t) Test-DansProfil $t $Script:ProfilChoisi $Script:ReglesProfil }
    foreach ($cle in @($Script:Pages.Keys)) { Update-Compteur $cle }
    Update-CartesProfils
    $n = @(Get-Coches '*').Count
    $non = @($Script:QuestionsProfil | Where-Object { -not $rep[$_.Cle] -and $_.Cle -ne 'Portable' } | ForEach-Object { $_.Cle })
    Write-Journal "Profil $Nom : $n élément(s) cochés. Pas utilisé : $(if ($non.Count) { $non -join ', ' } else { 'rien' })." 'OK'
    Show-PanneauProfil
}

# Revenir à Windows d'origine : annule tout ce que l'outil a fait, ou ouvre la restauration du système.
function Reset-Origine {
    $faits = @($Script:Etat.Keys | ForEach-Object { $Script:ParId[$_] } | Where-Object { $_ })
    $msg = "Revenir aux réglages d'origine :`n`n"
    if ($faits.Count) { $msg += "OUI = annuler les $($faits.Count) réglage(s) faits par l'outil. Chaque valeur d'origine (registre, services, tâches…) est remise exactement comme avant. Les applis supprimées ne reviennent pas (réinstalle-les depuis le Store).`n`n" }
    else { $msg += "L'outil n'a encore rien changé sur ce PC : OUI décoche simplement tout.`n`n" }
    $msg += "NON = ouvrir la Restauration du système, pour revenir à un point de restauration (créé par l'outil avant chaque série). C'est ce qu'il faut pour défaire aussi les scripts Ultimate et ce qui a été fait hors de l'outil.`n`nANNULER = ne rien faire."
    $r = [System.Windows.MessageBox]::Show($msg, 'Tweakium : revenir à l''origine', 'YesNoCancel', 'Question')
    if ($r -eq 'No') { try { Start-Process 'rstrui.exe' } catch { Write-Journal "Impossible d'ouvrir la restauration du système : $($_.Exception.Message)" 'Erreur' }; return }
    if ($r -ne 'Yes') { return }
    Set-Coches '*' { param($t) $false }; Clear-CochesScripts '*'
    $Script:ProfilChoisi = $null; $Script:NomProfilChoisi = $null
    Update-CartesProfils; Hide-PanneauProfil
    foreach ($cle in @($Script:Pages.Keys)) { Update-Compteur $cle }
    if (-not $faits.Count) { return }
    $Script:Fenetre.Cursor = 'Wait'
    try { Undo-Selection $faits } finally { $Script:Fenetre.Cursor = $null; Update-Statuts }
    Write-Journal 'Retour à l''origine terminé : tout ce que l''outil avait fait est annulé.' 'OK'
}

function Update-TextePC {
    $m = Get-Materiel
    if ($m.Inconnu) { $Script:TextePC.Text = 'Le matériel n''a pas pu être lu : tout est affiché.'; return }
    $oui = { param($b) if ($b) { 'oui' } else { 'non' } }
    $l = @()
    if ($m.Processeur) { $l += "Processeur : $($m.Processeur)" }
    if (@($m.CartesGraphiques).Count) { $l += "Carte graphique : $(@($m.CartesGraphiques) -join ', ')" }
    if (@($m.Disques).Count) { $l += "Disques : $(@($m.Disques) -join ', ')" }
    $l += ("{0}  ·  Bluetooth : {1}  ·  Wi-Fi : {2}  ·  Imprimante : {3}" -f $(if ($m.Portable) { 'PC portable' } else { 'PC fixe' }), (& $oui $m.Bluetooth), (& $oui $m.Wifi), (& $oui $m.Imprimante))
    $n = @($Script:TousReglages | Where-Object { -not $_.Masque -and (Get-Incompatibilite $_) }).Count
    if ($n) { $l += "$n réglage(s) masqué(s) car ils ne concernent pas ce PC." }
    $Script:TextePC.Text = $l -join "`n"
}

[void](New-Page 'Accueil' 'Accueil' $null 'E80F' $null {
    param($p)
    $hero = New-Object System.Windows.Controls.Border
    $hero.CornerRadius = '16'; $hero.Padding = '28,26'; $hero.Margin = '0,0,0,16'
    $grad = New-Object System.Windows.Media.LinearGradientBrush
    $grad.StartPoint = '0,0'; $grad.EndPoint = '1,1'
    [void]$grad.GradientStops.Add((New-Object System.Windows.Media.GradientStop ([System.Windows.Media.ColorConverter]::ConvertFromString('#2D2470')), 0))
    [void]$grad.GradientStops.Add((New-Object System.Windows.Media.GradientStop ([System.Windows.Media.ColorConverter]::ConvertFromString('#123247')), 1))
    $hero.Background = $grad
    $sp = New-Object System.Windows.Controls.StackPanel
    $t1 = New-Texte 'Ton Windows, à ta façon.' '#FFFFFF' 28; $t1.FontWeight = 'SemiBold'; $t1.FontFamily = 'Segoe UI Variable Display, Segoe UI'
    [void]$sp.Children.Add($t1)
    [void]$sp.Children.Add((New-Texte "Les réglages risqués ne sont jamais cochés d'avance, et presque tout s'annule en un clic." '#D5D9F5' 14 '0,8,0,18'))
    $wp = New-Object System.Windows.Controls.WrapPanel
    [void]$wp.Children.Add((New-Bouton 'Appliquer tout ce qui est coché' $Script:ClicAppliquer '*' 'BoutonAccent' 'E73E'))
    [void]$wp.Children.Add((New-Bouton 'Tout décocher' { Set-Coches '*' { param($t) $false }; Clear-CochesScripts '*'; $Script:NomProfilChoisi = $null; $Script:ProfilChoisi = $null; Update-CartesProfils; Hide-PanneauProfil; foreach ($cle in @($Script:Pages.Keys)) { Update-Compteur $cle } } $null $null 'E894'))
    [void]$wp.Children.Add((New-Bouton 'Revenir à Windows d''origine' { Reset-Origine } $null $null 'E777'))
    [void]$wp.Children.Add((New-Bouton 'Enregistrer mon profil' { Export-ProfilComplet } $null $null 'E74E'))
    [void]$wp.Children.Add((New-Bouton 'Charger un profil' { Import-ProfilComplet $null } $null $null 'E8E5'))
    [void]$wp.Children.Add((New-Bouton 'Créer un point de restauration' { $Script:Fenetre.Cursor = 'Wait'; try { [void](New-PointRestauration) } finally { $Script:Fenetre.Cursor = $null } } $null $null 'E81C'))
    [void]$sp.Children.Add($wp)
    $hero.Child = $sp
    [void]$p.Liste.Children.Add($hero)

    [void](Add-Section $p 'Choisis ton profil : il coche tout ce qui va avec, dans toutes les pages' $null 'E716')
    $wpProfils = New-Object System.Windows.Controls.WrapPanel
    $couleursProfils = @('#C08CFF', $Script:C.Vert, '#FF6BA8', $Script:C.Bleu, $Script:C.Orange)
    $iProfil = 0
    foreach ($nomProfil in $Script:Profils.Keys) {
        $pr = $Script:Profils[$nomProfil]
        $b = New-Bouton 'Cocher ce profil' { Select-Profil $this.Tag } $nomProfil $(if ($iProfil -eq 0) { 'BoutonAccent' } else { $null }) 'E73E'
        $cp = New-CarteOutil $pr.Glyphe $couleursProfils[$iProfil % $couleursProfils.Count] $nomProfil $pr.Description $b
        $cp.Width = 260
        $pa = New-Pastille 'Profil actif' $Script:C.Accent; $pa.Visibility = 'Collapsed'; $pa.Margin = '0,0,0,8'
        $cp.Child.Children[1].Children.Insert(0, $pa)
        $Script:CartesProfils[$nomProfil] = @{ Carte = $cp; Pastille = $pa }
        [void]$wpProfils.Children.Add($cp)
        $iProfil++
    }
    [void]$p.Liste.Children.Add($wpProfils)
    Update-CartesProfils

    [void](Add-Section $p 'Ton PC' $null 'E7F8')
    $cpc = New-Carte '0,0,0,6' '18,14'
    $gpc = New-Grille @('*', 'Auto')
    $Script:TextePC = New-Texte 'Lecture du matériel…' $Script:C.Sous 12.5
    $Script:TextePC.LineHeight = 20
    $droite = New-Object System.Windows.Controls.StackPanel; $droite.VerticalAlignment = 'Center'; $droite.Margin = '16,0,0,0'
    [void]$droite.Children.Add((New-Texte 'Ce qui ne concerne pas ce PC' $Script:C.Discret 12 '0,0,0,6'))
    $bascule = New-Object System.Windows.Controls.CheckBox
    Set-LibelleCase $bascule 'Masqué' 'Affiché'
    $bascule.ToolTip = 'Allumé = les réglages pour du matériel ou des logiciels absents de ce PC sont aussi affichés (marqués « Pas pour ce PC »).'
    $bascule.Add_Checked({ Set-ToutAfficher $true }); $bascule.Add_Unchecked({ Set-ToutAfficher $false })
    [void]$droite.Children.Add($bascule)
    Add-Cellule $gpc $Script:TextePC 0; Add-Cellule $gpc $droite 1
    $cpc.Child = $gpc
    [void]$p.Liste.Children.Add($cpc)
    $Script:MinuteurPC = New-Object System.Windows.Threading.DispatcherTimer
    $Script:MinuteurPC.Interval = [TimeSpan]::FromMilliseconds(300)
    $Script:MinuteurPC.Add_Tick({
        if (-not $Script:Materiel -and $Script:TacheDetection -and -not $Script:TacheDetection.Async.IsCompleted) { return }
        $Script:MinuteurPC.Stop(); Update-TextePC
    })
    $Script:MinuteurPC.Start()

    $stats = New-Object System.Windows.Controls.WrapPanel
    $s1 = New-Statistique 'E713' ([string]$nbTweaks) 'réglages expliqués' $Script:C.Accent
    $s2 = New-Statistique 'E73E' ([string]$Script:Etat.Count) 'appliqués par l''outil' $Script:C.Vert
    $s3 = New-Statistique 'E770' ([string]$Script:TweaksServices.Count) 'services au choix' $Script:C.Bleu
    $s4 = New-Statistique 'E945' ([string]$Script:CatalogueUltimate.Count) 'scripts' $Script:C.Orange
    $s5 = New-Statistique 'E896' ([string]@($Script:CatalogueLogiciels | Where-Object { $_.Winget }).Count) 'logiciels via winget' '#C08CFF'
    foreach ($s in $s1, $s2, $s3, $s4, $s5) { [void]$stats.Children.Add($s.Carte) }
    [void]$p.Liste.Children.Add($stats)

    $deux = New-Grille @('*', '16', '*')
    $c1 = New-Carte '0' '18,16'
    $sp1 = New-Object System.Windows.Controls.StackPanel
    $tt = New-Texte 'Appliqué par l''outil' $Script:C.Texte 15; $tt.FontWeight = 'SemiBold'
    [void]$sp1.Children.Add($tt)
    $liste = New-Object System.Windows.Controls.StackPanel; $liste.Margin = '0,10,0,12'
    [void]$sp1.Children.Add($liste)
    $tout = New-Bouton 'Tout annuler' {
        $liste = @($Script:Etat.Keys | ForEach-Object { $Script:ParId[$_] } | Where-Object { $_ })
        if (-not $liste.Count) { return }
        if ([System.Windows.MessageBox]::Show("Annuler les $($liste.Count) réglage(s) appliqués par l'outil et remettre Windows comme avant ?", 'Tweakium', 'YesNo', 'Warning') -ne 'Yes') { return }
        $Script:Fenetre.Cursor = 'Wait'
        try { Undo-Selection $liste } finally { $Script:Fenetre.Cursor = $null; Update-Statuts }
    } $null 'BoutonDanger' 'E7A7'
    $tout.HorizontalAlignment = 'Left'
    [void]$sp1.Children.Add($tout)
    $c1.Child = $sp1
    Add-Cellule $deux $c1 0

    $c2 = New-Carte '0' '18,16'
    $sp2 = New-Object System.Windows.Controls.StackPanel
    $tt2 = New-Texte 'Comment lire les couleurs' $Script:C.Texte 15; $tt2.FontWeight = 'SemiBold'
    [void]$sp2.Children.Add($tt2)
    foreach ($l in @(@('Sûr', $Script:C.Vert, 'Sans risque pour ton usage.'), @('Attention', $Script:C.Orange, 'Coupe quelque chose que tu pourrais utiliser. Confirmation demandée.'), @('Risqué', $Script:C.Rouge, 'Peut casser une fonction importante. Confirmation demandée.'))) {
        $lg = New-Grille @('100', '*'); $lg.Margin = '0,10,0,0'
        Add-Cellule $lg (New-Pastille $l[0] $l[1]) 0
        Add-Cellule $lg (New-Texte $l[2] $Script:C.Sous 12.5) 1
        [void]$sp2.Children.Add($lg)
    }
    $tt3 = New-Texte 'Les étiquettes sur les lignes' $Script:C.Texte 15 '0,16,0,0'; $tt3.FontWeight = 'SemiBold'
    [void]$sp2.Children.Add($tt3)
    foreach ($cleEt in 'Appliqué', 'Déjà en place', 'Absente') {
        $et = $Script:Etiquettes[$cleEt]
        $lg = New-Grille @('140', '*'); $lg.Margin = '0,10,0,0'
        Add-Cellule $lg (New-Pastille $et[0] $et[1]) 0
        Add-Cellule $lg (New-Texte $et[2] $Script:C.Sous 12.5) 1
        [void]$sp2.Children.Add($lg)
    }
    [void]$sp2.Children.Add((New-Texte "Un point de restauration est créé avant chaque série. Le journal (en bas à gauche) montre tout ce que fait l'outil ; il est aussi enregistré dans $Script:FichierJournal." $Script:C.Discret 12 '0,14,0,0'))
    $c2.Child = $sp2
    Add-Cellule $deux $c2 2
    [void]$p.Liste.Children.Add($deux)

    $Script:Accueil = @{ Appliques = $s2.Valeur; Liste = $liste; ToutAnnuler = $tout }
})

# Une page par thème : réglages et scripts de toutes les sources mélangés.
foreach ($th in $Script:Themes.Keys) {
    $info = $Script:Themes[$th]
    $nb = @($Script:Catalogues[$th]).Count + @($Script:CatalogueUltimate | Where-Object { $_.Theme -eq $th }).Count
    [void](New-Page $th $th $info.Intro $info.Glyphe $nb {
        param($p)
        Build-PageTheme $p $p.Cle
        Add-BarreReglages $p $p.Cle @(
            (New-Bouton 'Cocher les sûrs' { Set-Coches $this.Tag { param($t) $t.Niveau -eq 'S' } } $p.Cle $null 'E8FB'),
            (New-Bouton 'Cocher le recommandé' { Set-Coches $this.Tag { param($t) $t.Presets -contains 'Recommande' } } $p.Cle $null 'E734'))
    } -Filtres -Recherche)
}

[void](New-Page 'Services' 'Services' 'Seulement les services qu''on peut couper sans casser Windows. Ceux à garder sont à la fin.' 'E770' $Script:TweaksServices.Count {
    param($p)
    Add-Aide $p $Script:AideServices
    [void](Add-Section $p 'Sans risque pour toi' 'Services : S')
    foreach ($t in @($Script:TweaksServices | Where-Object { $_.Niveau -eq 'S' })) { $t.Categorie = 'Services : S'; Add-LigneTweak $p $t 'Services' }
    [void](Add-Section $p 'À couper seulement si tu n''utilises pas ce qui est décrit' 'Services : A')
    foreach ($t in @($Script:TweaksServices | Where-Object { $_.Niveau -eq 'A' })) { $t.Categorie = 'Services : A'; Add-LigneTweak $p $t 'Services' }
    [void](Add-Section $p 'À garder : ne pas couper' 'Services : C')
    foreach ($s in $Script:ServicesAGarder) {
        $carte = New-Carte
        $carte.Tag = $s.Nom
        $g = New-Grille @('Auto', '*', 'Auto')
        $ic = New-Object System.Windows.Controls.Border; $ic.Width = 40; $ic.Margin = '0,0,14,0'
        $gl = New-Glyphe 'E72E' 14 $Script:C.Discret; $gl.HorizontalAlignment = 'Center'; $ic.Child = $gl
        $textes = New-Object System.Windows.Controls.StackPanel
        $nom = New-Texte "$($s.Affiche)  ($($s.Nom))" $Script:C.Sous 13.5; $nom.FontWeight = 'SemiBold'
        [void]$textes.Children.Add($nom)
        [void]$textes.Children.Add((New-Texte (Get-Resume $s.Description 140) $Script:C.Discret 12 '0,2,12,0'))
        Add-Cellule $g $ic 0; Add-Cellule $g $textes 1; Add-Cellule $g (New-Pastille 'À garder' $Script:C.Rouge) 2
        $carte.Child = $g
        $carte.Add_MouseEnter({
            $this.Background = Get-Couleur $Script:C.Survol
            $x = $Script:ParNomService[$this.Tag]
            $v = (Get-ItemProperty -LiteralPath "HKLM:\SYSTEM\CurrentControlSet\Services\$($x.Nom)" -Name Start -ErrorAction SilentlyContinue).Start
            $etat = if ($null -ne $v) { $Script:NomsDemarrage[[int]$v] } else { 'absent de ce Windows' }
            Set-Description "$($x.Affiche)  ($($x.Nom))" 'E72E' @( , @('À garder', $Script:C.Rouge)) $x.Description "Ce service n'est pas proposé : le couper casse une fonction importante de Windows (d'autres outils le font quand même).`nCe que ça casse : $($x.Casse)" "Actuellement : $etat."
        })
        $carte.Add_MouseLeave({ $this.Background = Get-Couleur $Script:C.Carte })
        Add-Ligne $p $carte "$($s.Affiche) $($s.Nom) $($s.Description)" 'C' 'Services : C'
    }
    Add-BarreReglages $p 'Services' @( (New-Bouton 'Cocher les sûrs' { Set-Coches 'Services' { param($t) $t.Niveau -eq 'S' } } $null $null 'E8FB') )
} -Filtres -Recherche)

# ----- Scripts Ultimate (rangés dans les pages par thème) -----
$Script:ParFichier = @{}
function Show-DescriptionUltimate($U) {
    $extra = "Fichier : Ultimate\$($U.Fichier)"
    if ($U.Bloques) { $extra += "`n`nTéléchargements bloqués (venaient du GitHub de l'auteur) : $($U.Bloques). Le script ouvre le site officiel à la place et s'arrête." }
    $texte = $U.Description
    if ($U.Options) { $texte += "`n`nMenu du script : $($U.Options)" }
    $risque = if ($U.Annulation) { "Pour revenir en arrière : $($U.Annulation)" } else { '' }
    $extra = "Rangé dans : $($U.Theme) › $($U.Section).`n" + $extra
    Set-Description $U.Nom 'E756' @( @($Script:NomsNiveau[$U.Niveau], $Script:CouleursNiveau[$U.Niveau]), @('Script', $Script:C.Bleu) ) $texte $risque $extra
}

$Script:ClicLancerUltimate = {
    $u = $Script:ParFichier[$this.Tag]
    $msg = ''
    if ($u.Niveau -eq 'C') { $msg += "RISQUÉ`n`n" } elseif ($u.Niveau -eq 'A') { $msg += "ATTENTION`n`n" }
    $msg += "Lancer « $($u.Nom) » (Ultimate) ?`n`n$($u.Description)"
    if ($u.Options) { $msg += "`n`nMenu : $($u.Options)" }
    if ($u.Annulation) { $msg += "`n`nPour revenir en arrière : $($u.Annulation)" }
    $msg += "`n`nUn point de restauration est créé d'abord. Le script s'ouvre dans une fenêtre à part, avec son propre menu (certains textes restent en anglais)."
    $icone = if ($u.Niveau -eq 'C') { 'Stop' } elseif ($u.Niveau -eq 'A') { 'Warning' } else { 'Question' }
    if ([System.Windows.MessageBox]::Show($msg, 'Tweakium : Ultimate', 'YesNo', $icone) -ne 'Yes') { return }
    $Script:Fenetre.Cursor = 'Wait'
    try {
        if (-not (New-PointRestauration)) {
            if (-not (& $Script:ConfirmerGUI "Le point de restauration n'a pas pu être créé.`n`nLancer le script quand même ?")) { return }
        }
        Start-ScriptUltimate $u
    } finally { $Script:Fenetre.Cursor = $null }
}

$Script:ClicSiteUltimate = {
    $u = $Script:ParFichier[$this.Tag]
    if ($u.SiteUrl -eq 'LOGICIELS') {
        Select-Page 'Logiciels'
        if ($u.SiteNom) { $Script:Pages['Logiciels'].Recherche.Text = $u.SiteNom }
        Write-Journal "Ce logiciel s'installe depuis la page Logiciels (winget, source officielle)."
    } elseif ($u.SiteUrl) { Open-Lien $u.SiteUrl }
}

$Script:LignesUltimate = @{}
function Get-ScriptsCoches([string]$Cle) {
    foreach ($x in $Script:LignesUltimate.Values) {
        if ($x.Case.IsChecked -and ($Cle -eq '*' -or $x.U.Theme -eq $Cle)) { $x.U }
    }
}
function Clear-CochesScripts([string]$Cle) {
    foreach ($x in $Script:LignesUltimate.Values) { if ($Cle -eq '*' -or $x.U.Theme -eq $Cle) { $x.Case.IsChecked = $false } }
}

function Add-LigneUltimate($Page, $u) {
    $Script:ParFichier[$u.Fichier] = $u
    $carte = New-Carte
    $carte.Tag = $u.Fichier
    $g = New-Grille @('Auto', 'Auto', '*', 'Auto', 'Auto')
    $case = New-Object System.Windows.Controls.CheckBox; $case.Margin = '0,0,12,0'; $case.Tag = $u.Theme
    $case.ToolTip = 'Allumé = ce script sera lancé quand tu cliqueras sur Appliquer (ou clique « Lancer » pour le lancer tout de suite)'
    Set-LibelleCase $case 'Ne pas lancer' 'Lancer'
    $case.Add_Checked({ Update-Compteur $this.Tag }); $case.Add_Unchecked({ Update-Compteur $this.Tag })
    $icone = New-Object System.Windows.Controls.Border; $icone.Width = 32; $icone.Height = 32; $icone.CornerRadius = '9'; $icone.Margin = '0,0,12,0'
    $icone.Background = Get-CouleurAlpha '#FF9F6B' 0x1E
    $gi = New-Glyphe 'E756' 14 '#FF9F6B'; $gi.HorizontalAlignment = 'Center'; $icone.Child = $gi
    $icone.ToolTip = 'Script : s''ouvre dans sa propre fenêtre avec son menu'
    $textes = New-Object System.Windows.Controls.StackPanel; $textes.VerticalAlignment = 'Center'
    $nom = New-Texte $u.Nom $Script:C.Texte 13.5; $nom.FontWeight = 'SemiBold'
    [void]$textes.Children.Add($nom)
    [void]$textes.Children.Add((New-Texte (Get-Resume $u.Description) $Script:C.Discret 12 '0,2,12,0'))
    $pastilles = New-Object System.Windows.Controls.WrapPanel; $pastilles.Orientation = 'Horizontal'; $pastilles.Margin = '0,6,0,0'
    [void]$pastilles.Children.Add((New-Pastille 'Script' '#FF9F6B'))
    [void]$pastilles.Children.Add((New-Pastille $Script:NomsNiveau[$u.Niveau] $Script:CouleursNiveau[$u.Niveau]))
    $boutons = New-Object System.Windows.Controls.StackPanel; $boutons.Orientation = 'Horizontal'; $boutons.VerticalAlignment = 'Center'
    if ($u.SiteUrl) {
        $infoSite = if ($u.SiteUrl -eq 'LOGICIELS') { 'Voir dans Logiciels' } else { 'Ouvrir le site officiel' }
        [void]$boutons.Children.Add((New-BoutonIcone 'E8A7' $infoSite $Script:ClicSiteUltimate $u.Fichier))
    }
    if (-not $u.SiteSeul) {
        $b = New-Bouton 'Lancer' $Script:ClicLancerUltimate $u.Fichier $null 'E768'
        $b.Padding = '12,5'; $b.Margin = '6,0,0,0'
        [void]$boutons.Children.Add($b)
    }
    if ($u.SiteSeul) { $case.IsEnabled = $false; $case.ToolTip = 'Ce script ouvre seulement un site officiel : utilise le bouton à droite.' }
    [void]$textes.Children.Add($pastilles)
    Add-Cellule $g $case 0; Add-Cellule $g $icone 1; Add-Cellule $g $textes 2; Add-Cellule $g $boutons 4
    $carte.Child = $g
    $Script:LignesUltimate[$u.Fichier] = @{ Case = $case; U = $u }
    $carte.Add_MouseEnter({ $this.Background = Get-Couleur $Script:C.Survol; Request-Description { param($x) Show-DescriptionUltimate $x } $Script:ParFichier[$this.Tag] })
    $carte.Add_MouseLeave({ $this.Background = Get-Couleur $Script:C.Carte })
    Add-Ligne $Page $carte "$($u.Nom) $($u.Description) $($u.Fichier) Ultimate script" $u.Niveau $u.CleSection $case
}

# ----- Icônes officielles (favicon du site de l'éditeur, téléchargé à l'exécution et gardé en cache) -----
$Script:DossierIcones = Join-Path $Script:Dossier 'icones'
$Script:ImagesIcones = New-Object System.Collections.ArrayList   # @{ Hote; Image; Glyphe }
$Script:TachesIcones = @()

function Get-HoteSite([string]$Url) {
    try {
        $u = [uri]$Url
        $h = $u.Host.ToLower() -replace '^www\.', ''
        # Projets GitHub : l'avatar du projet plutôt que le logo de GitHub.
        if ($h -eq 'github.com' -and $u.Segments.Count -ge 2) { $h += '_' + $u.Segments[1].Trim('/').ToLower() }
        return $h
    } catch { return $null }
}
# Cache disque (ProgramData\Tweakium\icones) lu en une seule fois, et images déjà décodées gardées en mémoire.
$Script:IconesDisque = $null
$Script:ImagesDecodees = @{}
function Update-IconesDisque {
    $Script:IconesDisque = @{}
    try { foreach ($f in [System.IO.Directory]::GetFiles($Script:DossierIcones)) { $Script:IconesDisque[[System.IO.Path]::GetFileNameWithoutExtension($f).ToLower()] = $f } } catch { }
}
function Get-FichierIcone([string]$Hote) {
    if (-not $Hote) { return $null }
    if ($null -eq $Script:IconesDisque) { Update-IconesDisque }
    return $Script:IconesDisque[$Hote.ToLower()]
}
function Set-ImageIcone($Entree) {
    $f = Get-FichierIcone $Entree.Hote
    if (-not $f) { return $false }
    try {
        $bi = $Script:ImagesDecodees[$f]
        if (-not $bi) {
            $bi = New-Object System.Windows.Media.Imaging.BitmapImage
            $bi.BeginInit(); $bi.CacheOption = 'OnLoad'; $bi.DecodePixelWidth = 40; $bi.UriSource = New-Object System.Uri $f; $bi.EndInit(); $bi.Freeze()
            $Script:ImagesDecodees[$f] = $bi
        }
        $Entree.Image.Source = $bi; $Entree.Image.Visibility = 'Visible'; $Entree.Glyphe.Visibility = 'Collapsed'
    } catch { }
    return $true
}
# Petite case d'icône : glyphe gris en attendant, remplacé par l'icône officielle dès qu'elle est en cache.
function New-IconeSite([string]$Url, [string]$GlypheDefaut = 'E71D', [double]$Taille = 20) {
    $grille = New-Object System.Windows.Controls.Grid; $grille.Width = $Taille; $grille.Height = $Taille
    $gl = New-Glyphe $GlypheDefaut ($Taille * 0.7) $Script:C.Discret; $gl.HorizontalAlignment = 'Center'
    $img = New-Object System.Windows.Controls.Image; $img.Width = $Taille; $img.Height = $Taille; $img.Visibility = 'Collapsed'
    [System.Windows.Media.RenderOptions]::SetBitmapScalingMode($img, 'HighQuality')
    [void]$grille.Children.Add($gl); [void]$grille.Children.Add($img)
    $e = @{ Hote = (Get-HoteSite $Url); Image = $img; Glyphe = $gl; Url = $Url }
    if ($e.Hote -and -not (Set-ImageIcone $e)) { [void]$Script:ImagesIcones.Add($e) }
    return $grille
}

# Téléchargement en arrière-plan (8 fils), sans bloquer la fenêtre.
$Script:CodeIcones = {
    param([object[]]$Liste, [string]$Dossier)
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    foreach ($x in $Liste) {
        try {
            $base = [uri]$x.Url
            $candidats = New-Object System.Collections.ArrayList
            if ($base.Host -match 'github\.com$' -and $base.Segments.Count -ge 2) {
                [void]$candidats.Add("https://github.com/$($base.Segments[1].Trim('/')).png?size=64")
            }
            try {
                $page = Invoke-WebRequest -Uri $base -UseBasicParsing -TimeoutSec 8 -UserAgent 'Mozilla/5.0 (Windows NT 10.0; Win64; x64)'
                try { if ($page.BaseResponse.ResponseUri) { $base = $page.BaseResponse.ResponseUri } } catch { }
                $liens = [regex]::Matches($page.Content, '<link[^>]+>', 'IgnoreCase')
                $tries = foreach ($l in $liens) {
                    $t = $l.Value
                    if ($t -notmatch 'rel\s*=\s*["''][^"'']*icon') { continue }
                    if ($t -notmatch 'href\s*=\s*["'']([^"'']+)["'']') { continue }
                    $h = $Matches[1]
                    if ($h -match '\.svg($|\?)') { continue }
                    $score = if ($t -match 'apple-touch-icon') { 0 } elseif ($t -match '(\d{2,3})x\1' -and [int]$Matches[1] -ge 32) { 1 } else { 2 }
                    [pscustomobject]@{ Score = $score; Url = (New-Object System.Uri($base, [System.Net.WebUtility]::HtmlDecode($h))).AbsoluteUri }
                }
                foreach ($c in ($tries | Sort-Object Score)) { [void]$candidats.Add($c.Url) }
            } catch { }
            [void]$candidats.Add((New-Object System.Uri($base, '/favicon.ico')).AbsoluteUri)
            # Dernier recours : le favicon du site, tel que mis en cache par DuckDuckGo.
            [void]$candidats.Add("https://icons.duckduckgo.com/ip3/$($base.Host).ico")
            foreach ($c in $candidats) {
                try {
                    $wc = New-Object System.Net.WebClient
                    $wc.Headers['User-Agent'] = 'Mozilla/5.0 (Windows NT 10.0; Win64; x64)'
                    $o = $wc.DownloadData($c)
                    if ($o.Length -lt 64 -or $o.Length -gt 1MB) { continue }
                    $ext = if ($o[0] -eq 0x89 -and $o[1] -eq 0x50) { 'png' } elseif ($o[0] -eq 0 -and $o[1] -eq 0 -and $o[2] -eq 1) { 'ico' } elseif ($o[0] -eq 0xFF -and $o[1] -eq 0xD8) { 'png' } else { $null }
                    if (-not $ext) { continue }
                    [System.IO.File]::WriteAllBytes((Join-Path $Dossier "$($x.Hote).$ext"), $o)
                    break
                } catch { }
            }
        } catch { }
    }
}

function Start-TelechargementIcones {
    if (@($Script:TachesIcones | Where-Object { -not $_.Async.IsCompleted }).Count) { return }
    if (-not (Test-Path -LiteralPath $Script:DossierIcones)) { New-Item -ItemType Directory -Path $Script:DossierIcones -Force | Out-Null }
    Update-IconesDisque
    $vus = @{}
    $liste = foreach ($e in $Script:ImagesIcones) {
        if ($vus[$e.Hote] -or (Get-FichierIcone $e.Hote)) { continue }
        $vus[$e.Hote] = $true
        @{ Hote = $e.Hote; Url = $e.Url }
    }
    $liste = @($liste)
    if (-not $liste.Count) { return }
    Write-Journal "Icônes officielles : téléchargement de $($liste.Count) favicon(s) depuis les sites des éditeurs, en arrière-plan." 'Info'
    $nbFils = [Math]::Min(8, $liste.Count)
    $Script:TachesIcones = for ($i = 0; $i -lt $nbFils; $i++) {
        $part = @(for ($k = $i; $k -lt $liste.Count; $k += $nbFils) { $liste[$k] })
        $ps = [PowerShell]::Create()
        [void]$ps.AddScript($Script:CodeIcones).AddArgument($part).AddArgument($Script:DossierIcones)
        @{ PS = $ps; Async = $ps.BeginInvoke() }
    }
    $Script:MinuteurIcones.Start()
}

$Script:MinuteurIcones = New-Object System.Windows.Threading.DispatcherTimer
$Script:MinuteurIcones.Interval = [TimeSpan]::FromMilliseconds(1500)
$Script:MinuteurIcones.Add_Tick({
    Update-IconesDisque
    foreach ($e in @($Script:ImagesIcones)) { if (Set-ImageIcone $e) { [void]$Script:ImagesIcones.Remove($e) } }
    if (-not @($Script:TachesIcones | Where-Object { -not $_.Async.IsCompleted }).Count) {
        $Script:MinuteurIcones.Stop()
        foreach ($t in $Script:TachesIcones) { try { $t.PS.Dispose() } catch { } }
        $Script:TachesIcones = @()
        Write-Journal 'Icônes officielles : terminé (celles introuvables gardent une icône générique).' 'OK'
    }
})
$Script:Fenetre.Add_Closed({ foreach ($t in $Script:TachesIcones) { try { $t.PS.Stop() } catch { } } })

# ----- Page Logiciels (présentation façon WinUtil : une colonne par catégorie) -----
# Répartit les catégories sur autant de colonnes que la largeur le permet, chacune dans la colonne la moins remplie.
function Update-ColonnesLogiciels($Page) {
    if (-not $Page -or -not $Page.Colonnes) { return }
    $largeur = $Page.Defile.ActualWidth - 20
    if ($largeur -le 0) { return }
    $n = [Math]::Max(1, [Math]::Min(5, [Math]::Floor($largeur / 300)))
    if ($Page.NbColonnes -eq $n) { return }
    $Page.NbColonnes = $n
    $grille = $Page.Colonnes
    foreach ($col in @($grille.Children)) { $col.Children.Clear() }
    $grille.Children.Clear(); $grille.ColumnDefinitions.Clear()
    $piles = @(); $hauteurs = @()
    for ($i = 0; $i -lt $n; $i++) {
        $cd = New-Object System.Windows.Controls.ColumnDefinition; $cd.Width = '*'; [void]$grille.ColumnDefinitions.Add($cd)
        $pile = New-Object System.Windows.Controls.StackPanel
        [System.Windows.Controls.Grid]::SetColumn($pile, $i)
        [void]$grille.Children.Add($pile)
        $piles += $pile; $hauteurs += 0
    }
    foreach ($c in $Page.CartesLogiciels) {
        $k = 0
        for ($i = 1; $i -lt $n; $i++) { if ($hauteurs[$i] -lt $hauteurs[$k]) { $k = $i } }
        [void]$piles[$k].Children.Add($c.Carte)
        $hauteurs[$k] += $c.Poids
    }
}

$Script:ParWinget = @{}
$Script:ClicSiteLogiciel = { $a = $Script:ParWinget[$this.Tag]; if ($a.Lien) { Open-Lien $a.Lien } }
function Get-LogicielsCoches { @($Script:Pages['Logiciels'].Lignes | Where-Object { $_.Case -and $_.Case.IsChecked } | ForEach-Object { $_.Element.Tag }) }
$Script:GlyphesLogiciels = @{ 'Auto-hébergement' = 'E968'; 'Communication' = 'E8BD'; 'Documents' = 'E8A5'; 'Développement' = 'E943'; 'Jeux' = 'E7FC'; 'Multimédia' = 'E8B2'; 'Navigateurs' = 'E774'; 'Outils Microsoft' = 'E713'; 'Outils pro' = 'E821'; 'Utilitaires' = 'E90F' }

[void](New-Page 'Logiciels' 'Logiciels' 'Coche les applis puis « Installer ». Tout vient du site officiel de l''éditeur.' 'E896' @($Script:CatalogueLogiciels | Where-Object { $_.Winget }).Count {
    param($p)
    $p.CartesLogiciels = New-Object System.Collections.ArrayList
    foreach ($groupe in ($Script:CatalogueLogiciels | Where-Object { $_.Winget } | Group-Object { $_.Categorie } | Sort-Object Name)) {
        $carte = New-Carte '0,0,12,12' '14,12'
        $carte.VerticalAlignment = 'Top'
        $sp = New-Object System.Windows.Controls.StackPanel
        $entete = New-Object System.Windows.Controls.StackPanel; $entete.Orientation = 'Horizontal'; $entete.Margin = '2,0,0,8'
        $ge = New-Glyphe $(if ($Script:GlyphesLogiciels[$groupe.Name]) { $Script:GlyphesLogiciels[$groupe.Name] } else { 'E71D' }) 14 $Script:C.Accent; $ge.Margin = '0,0,9,0'
        $te = New-Texte "$($groupe.Name)  ·  $($groupe.Count)" $Script:C.Texte 13.5; $te.FontWeight = 'SemiBold'
        [void]$entete.Children.Add($ge); [void]$entete.Children.Add($te)
        [void]$sp.Children.Add($entete)
        foreach ($a in ($groupe.Group | Sort-Object { $_.Nom })) {
            $Script:ParWinget[$a.Winget] = $a
            $ligne = New-Grille @('Auto', 'Auto', '*', 'Auto')
            $ligne.Tag = $a.Winget; $ligne.Background = Get-Couleur '#00000000'; $ligne.Margin = '0,1'; $ligne.MinHeight = 32; $ligne.Cursor = 'Hand'
            $case = New-Object System.Windows.Controls.CheckBox; $case.Tag = 'Logiciels'; $case.Margin = '0,0,10,0'; $case.LayoutTransform = New-Object System.Windows.Media.ScaleTransform 0.8, 0.8
            $case.Add_Checked({ Update-Compteur 'Logiciels' }); $case.Add_Unchecked({ Update-Compteur 'Logiciels' })
            $ic = New-IconeSite $a.Lien 'E71D' 20; $ic.Margin = '0,0,10,0'
            $nom = New-Texte $a.Nom $Script:C.Texte 13; $nom.TextWrapping = 'NoWrap'; $nom.TextTrimming = 'CharacterEllipsis'; $nom.VerticalAlignment = 'Center'
            $lien = New-BoutonIcone 'E8A7' 'Site officiel' $Script:ClicSiteLogiciel $a.Winget
            Add-Cellule $ligne $case 0; Add-Cellule $ligne $ic 1; Add-Cellule $ligne $nom 2; Add-Cellule $ligne $lien 3
            $ligne.Add_MouseEnter({
                $this.Background = Get-Couleur $Script:C.Survol
                $x = $Script:ParWinget[$this.Tag]
                Set-Description $x.Nom 'E896' @( , @($x.Categorie, $Script:C.Bleu)) $x.Description '' "Identifiant winget : $($x.Winget)`nSite officiel : $($x.Lien)"
            })
            $ligne.Add_MouseLeave({ $this.Background = Get-Couleur '#00000000' })
            $ligne.Add_MouseLeftButtonUp({ $l = @($Script:Pages['Logiciels'].Lignes | Where-Object { $_.Element -eq $this })[0]; if ($l) { $l.Case.IsChecked = -not $l.Case.IsChecked } })
            [void]$sp.Children.Add($ligne)
            [void]$p.Lignes.Add(@{ Element = $ligne; Texte = "$($a.Nom) $($a.Winget) $($a.Categorie) $($a.Description)"; Niveau = $null; Categorie = $groupe.Name; Case = $case })
        }
        $carte.Child = $sp
        [void]$p.CartesLogiciels.Add(@{ Carte = $carte; Poids = $groupe.Count + 2 })
        $p.Titres[$groupe.Name] = $carte
    }
    $p.Colonnes = New-Object System.Windows.Controls.Grid
    [void]$p.Liste.Children.Add($p.Colonnes)
    $p.Defile.Tag = 'Logiciels'
    $p.Defile.Add_SizeChanged({ Update-ColonnesLogiciels $Script:Pages[$this.Tag] })
    $p.Barre.Visibility = 'Visible'
    [void]$p.Boutons.Children.Add((New-Bouton 'Recharger les icônes' { Start-TelechargementIcones } $null $null 'E8B9'))
    [void]$p.Boutons.Children.Add((New-Bouton 'winget est-il là ?' {
        $w = Get-Command winget.exe -ErrorAction SilentlyContinue
        if ($w) { Write-Journal "winget trouvé : $($w.Source)" 'OK' } else { Write-Journal 'winget introuvable. Outils : « Installer ou réparer winget ».' 'Attention' }
    } $null $null 'E9CE'))
    [void]$p.Boutons.Children.Add((New-Bouton 'Tout mettre à jour' { Start-FenetrePowerShell 'Mises à jour (winget)' 'winget upgrade --all --accept-source-agreements --accept-package-agreements' } $null $null 'E895'))
    [void]$p.Boutons.Children.Add((New-Bouton 'Désinstaller' {
        $ids = @(Get-LogicielsCoches)
        if ($ids.Count -eq 0) { Write-Journal 'Coche au moins un logiciel.' 'Attention'; return }
        if ([System.Windows.MessageBox]::Show("Désinstaller $($ids.Count) logiciel(s) ?`n`n$($ids -join "`n")", 'Tweakium', 'YesNo', 'Warning') -ne 'Yes') { return }
        Start-FenetrePowerShell 'Désinstallation (winget)' (Get-CommandeWinget $ids 'uninstall')
    } $null 'BoutonDanger' 'E74D'))
    $inst = New-Bouton 'Installer' {
        $ids = @(Get-LogicielsCoches)
        if ($ids.Count -eq 0) { Write-Journal 'Coche au moins un logiciel.' 'Attention'; return }
        if ([System.Windows.MessageBox]::Show("Installer $($ids.Count) logiciel(s) avec winget ?`n`n$($ids -join "`n")", 'Tweakium', 'YesNo', 'Question') -ne 'Yes') { return }
        Start-FenetrePowerShell 'Installation (winget)' (Get-CommandeWinget $ids 'install')
    } $null 'BoutonAccent' 'E896'
    $inst.Margin = '0'
    [void]$p.Boutons.Children.Add($inst)
    Start-TelechargementIcones
} -Recherche)

# ----- Page Outils -----
$Script:Outils = @(
    @{ Nom = 'OCCT'; Glyphe = 'E9D9'; Info = 'Priorité n°1 : teste la RAM 30 à 60 min avec l''XMP activé. Une erreur = la cause de tes freezes.'; Url = 'https://www.ocbase.com/download' }
    @{ Nom = 'CPU-Z'; Glyphe = 'E950'; Info = 'Vérifie la fréquence de la RAM et que l''XMP est bien actif.'; Url = 'https://www.cpuid.com/softwares/cpu-z.html' }
    @{ Nom = 'GPU-Z'; Glyphe = 'E7F4'; Info = 'État et capteurs de la carte graphique.'; Url = 'https://www.techpowerup.com/gpuz/' }
    @{ Nom = 'DDU'; Glyphe = 'E74D'; Info = 'Désinstalle proprement le pilote graphique, en mode sans échec.'; Url = 'https://www.guru3d.com/download/display-driver-uninstaller-download/' }
    @{ Nom = 'Pilotes Nvidia'; Glyphe = 'E896'; Info = 'Installation personnalisée > propre. Garde HD Audio et PhysX.'; Url = 'https://www.nvidia.com/fr-fr/drivers/' }
    @{ Nom = 'Autoruns'; Glyphe = 'E7E8'; Info = 'Tout ce qui démarre avec Windows (Microsoft Sysinternals).'; Url = 'https://learn.microsoft.com/fr-fr/sysinternals/downloads/autoruns' }
    @{ Nom = 'DirectX'; Glyphe = 'E7FC'; Info = 'Anciennes DLL DirectX 9 à 11 pour les vieux jeux.'; Url = 'https://www.microsoft.com/fr-fr/download/details.aspx?id=35' }
    @{ Nom = 'Visual C++'; Glyphe = 'E943'; Info = 'Redistribuables dont beaucoup de jeux ont besoin.'; Url = 'https://learn.microsoft.com/fr-fr/cpp/windows/latest-supported-vc-redist' }
    @{ Nom = 'Winaero Tweaker'; Glyphe = 'E771'; Info = 'L''outil d''origine (freeware), pour les réglages qui demandent un choix personnel.'; Url = 'https://winaero.com/winaero-tweaker/' }
    @{ Nom = 'WinUtil sur GitHub'; Glyphe = 'E90F'; Info = 'Le projet d''origine de Chris Titus.'; Url = 'https://github.com/ChrisTitusTech/winutil' }
    @{ Nom = 'Ultimate sur GitHub'; Glyphe = 'E945'; Info = 'Le projet d''origine de FR33THY.'; Url = 'https://github.com/FR33THYFR33THY/Ultimate' }
) + @($Script:OutilsCapet | ForEach-Object { $o = $_.Clone(); $o.Glyphe = 'E7FC'; $o.Nom = $o.Nom; $o })
$Script:ActionsToutes = @($Script:ActionsWinUtil) + @($Script:ActionsCapet) + @($Script:ActionsWinaero)
foreach ($x in $Script:ActionsToutes) { if ($x -is [hashtable] -and $x.Nom) { $x.Nom = $x.Nom -replace $Script:MotifSource, '' } }
$Script:PanneauxTous = @($Script:PanneauxWindows) + @($Script:PanneauxCapet) + @(@{ Nom = 'Gestionnaire des tâches classique'; Cmd = 'taskmgr.exe'; Args = '-d' }, @{ Nom = 'Optimiser les lecteurs (TRIM)'; Cmd = 'dfrgui.exe' }, @{ Nom = 'Paramètres graphiques'; Cmd = 'ms-settings:display-advancedgraphics' }, @{ Nom = 'Isolation du noyau'; Cmd = 'windowsdefender://coreisolation' })
$Script:ParOutil = @{}; $Script:ParAction = @{}; $Script:ParPanneau = @{}

function New-CarteOutil([string]$Glyphe, [string]$Couleur, [string]$Titre, [string]$Texte, $Bouton, $Pastille = $null) {
    $c = New-Carte '0,0,12,12' '16,14'
    $c.Width = 300
    $g = New-Object System.Windows.Controls.Grid
    foreach ($h in 'Auto', '*', 'Auto') { $r = New-Object System.Windows.Controls.RowDefinition; $r.Height = $h; [void]$g.RowDefinitions.Add($r) }
    $haut = New-Grille @('Auto', '*')
    $ic = New-Object System.Windows.Controls.Border; $ic.Width = 34; $ic.Height = 34; $ic.CornerRadius = '10'; $ic.Margin = '0,0,12,0'
    $ic.Background = Get-CouleurAlpha $Couleur 0x26; $gl = New-Glyphe $Glyphe 15 $Couleur; $gl.HorizontalAlignment = 'Center'; $ic.Child = $gl
    $tt = New-Texte $Titre $Script:C.Texte 14; $tt.FontWeight = 'SemiBold'; $tt.VerticalAlignment = 'Center'
    Add-Cellule $haut $ic 0; Add-Cellule $haut $tt 1
    $corps = New-Object System.Windows.Controls.StackPanel; $corps.Margin = '0,10,0,12'
    if ($Pastille) { [void]$corps.Children.Add((New-Pastille $Pastille[0] $Pastille[1])) }
    [void]$corps.Children.Add((New-Texte $Texte $Script:C.Sous 12.5))
    [System.Windows.Controls.Grid]::SetRow($corps, 1)
    $Bouton.HorizontalAlignment = 'Left'; $Bouton.Margin = '0'
    [System.Windows.Controls.Grid]::SetRow($Bouton, 2)
    [void]$g.Children.Add($haut); [void]$g.Children.Add($corps); [void]$g.Children.Add($Bouton)
    $c.Child = $g
    return $c
}

$Script:ClicAction = {
    $a = $Script:ParAction[$this.Tag]
    $icone = if ($a.Niveau -eq 'C') { 'Stop' } elseif ($a.Niveau -eq 'A') { 'Warning' } else { 'Question' }
    $msg = "$($a.Nom)`n`n$($a.Info)`n`nLancer dans une fenêtre PowerShell séparée ?"
    if ([System.Windows.MessageBox]::Show($msg, "Tweakium : $($Script:NomsNiveau[$a.Niveau])", 'YesNo', $icone) -ne 'Yes') { return }
    Start-FenetrePowerShell $a.Nom $a.Code
}

# ----- Page Réinstallation de Windows ------------------------------------------------------
# Choix sous forme de puces (même style que les filtres) : renvoie le panneau, la valeur choisie est dans $Etat[$Cle].
$Script:ChoixReinst = @{}
$Script:PucesLangue = @()
# Langues réellement proposées par massgrave.dev pour chaque produit ($null = toutes celles de la liste).
$Script:LanguesParProduit = @{ 'IOTLTSC' = @('English') }
function Update-LanguesDispo {
    $ok = $Script:LanguesParProduit[$Script:ChoixReinst['ProduitMG']]
    foreach ($rb in $Script:PucesLangue) {
        $code = ([string]$rb.Tag).Split('|', 2)[1]
        $rb.IsEnabled = (-not $ok) -or ($ok -contains $code)
        $rb.ToolTip = if ($rb.IsEnabled) { $null } else { 'Pas proposé pour cette édition sur massgrave.dev (anglais seulement). Ajoute le français après l''installation, étape 4.' }
    }
    if ($ok -and ($ok -notcontains $Script:ChoixReinst['Langue'])) {
        foreach ($rb in $Script:PucesLangue) { if (([string]$rb.Tag) -eq ('Langue|' + $ok[0])) { $rb.IsChecked = $true } }
    }
}
function New-Puces([string]$Groupe, [object[]]$Options, [string]$Defaut) {
    $wp = New-Object System.Windows.Controls.WrapPanel; $wp.Margin = '0,4,0,10'
    foreach ($o in $Options) {
        $rb = New-Object System.Windows.Controls.RadioButton
        $rb.Style = $Script:Fenetre.FindResource('Puce'); $rb.GroupName = 'Reinst' + $Groupe; $rb.Margin = '0,0,6,6'
        $rb.Content = $o[1]; $rb.Tag = "$Groupe|$($o[0])"
        if ($o.Count -ge 3 -and $o[2]) { $rb.ToolTip = $o[2] }
        $rb.Add_Checked({ $x = ([string]$this.Tag).Split('|', 2); $Script:ChoixReinst[$x[0]] = $x[1]; if ($x[0] -eq 'ProduitMG') { Update-LanguesDispo }; if ($Script:ApresPuce.ContainsKey($x[0])) { & $Script:ApresPuce[$x[0]] } })
        if ($Groupe -eq 'Langue') { $Script:PucesLangue += $rb }
        if ($o[0] -eq $Defaut) { $rb.IsChecked = $true }
        [void]$wp.Children.Add($rb)
    }
    if (-not $Script:ChoixReinst.ContainsKey($Groupe)) { $Script:ChoixReinst[$Groupe] = $Defaut }
    return $wp
}
function New-CarteEtape([string]$Glyphe, [string]$Couleur, [string]$Titre, [string]$Texte) {
    $c = New-Carte '0,0,0,12' '18,16'
    $sp = New-Object System.Windows.Controls.StackPanel
    $haut = New-Grille @('Auto', '*')
    $ic = New-Object System.Windows.Controls.Border; $ic.Width = 34; $ic.Height = 34; $ic.CornerRadius = '10'; $ic.Margin = '0,0,12,0'
    $ic.Background = Get-CouleurAlpha $Couleur 0x26; $gl = New-Glyphe $Glyphe 15 $Couleur; $gl.HorizontalAlignment = 'Center'; $ic.Child = $gl
    $tt = New-Texte $Titre $Script:C.Texte 15; $tt.FontWeight = 'SemiBold'; $tt.VerticalAlignment = 'Center'
    Add-Cellule $haut $ic 0; Add-Cellule $haut $tt 1
    [void]$sp.Children.Add($haut)
    if ($Texte) { [void]$sp.Children.Add((New-Texte $Texte $Script:C.Sous 12.5 '0,10,0,8')) }
    $c.Child = $sp
    return @{ Carte = $c; Corps = $sp }
}
function Add-Boutons($Corps, [object[]]$Boutons) {
    $wp = New-Object System.Windows.Controls.WrapPanel; $wp.Margin = '0,4,0,0'
    foreach ($b in $Boutons) { $b.Margin = '0,0,8,8'; [void]$wp.Children.Add($b) }
    [void]$Corps.Children.Add($wp)
}

# Dossiers proposés pour la sauvegarde avant formatage.
$Script:ElementsSauvegarde = @(
    @{ Cle = 'Bureau'; Nom = 'Bureau'; Dossier = { [Environment]::GetFolderPath('Desktop') }; Defaut = $true }
    @{ Cle = 'Documents'; Nom = 'Documents (dont les sauvegardes de beaucoup de jeux, dans « My Games »)'; Dossier = { [Environment]::GetFolderPath('MyDocuments') }; Defaut = $true }
    @{ Cle = 'Images'; Nom = 'Images'; Dossier = { [Environment]::GetFolderPath('MyPictures') }; Defaut = $true }
    @{ Cle = 'Videos'; Nom = 'Vidéos (dont les clips de jeu)'; Dossier = { [Environment]::GetFolderPath('MyVideos') }; Defaut = $true }
    @{ Cle = 'Musique'; Nom = 'Musique'; Dossier = { [Environment]::GetFolderPath('MyMusic') }; Defaut = $true }
    @{ Cle = 'Telechargements'; Nom = 'Téléchargements'; Dossier = { Join-Path $env:USERPROFILE 'Downloads' }; Defaut = $false }
    @{ Cle = 'JeuxSauv'; Nom = 'Sauvegardes de jeux (« Parties enregistrées » et AppData\LocalLow)'; Dossier = { Join-Path $env:USERPROFILE 'Saved Games' }; Extra = { Join-Path $env:USERPROFILE 'AppData\LocalLow' }; Defaut = $true }
    @{ Cle = 'Roaming'; Nom = 'Réglages des applis (AppData\Roaming : Discord, OBS, navigateurs…)'; Dossier = { $env:APPDATA }; Defaut = $false }
)
$Script:CasesSauvegarde = @{}
$Script:TacheTaille = $null

function Get-DisquesCibles {
    $sys = $env:SystemDrive.TrimEnd('\')
    @(Get-CimInstance -ClassName Win32_LogicalDisk -ErrorAction SilentlyContinue | Where-Object { $_.DeviceID -ne $sys -and ($_.DriveType -eq 3 -or $_.DriveType -eq 2) -and $_.Size } |
        ForEach-Object { $libre = [Math]::Round($_.FreeSpace / 1GB); $nom = if ($_.VolumeName) { $_.VolumeName } else { 'Disque' }; , @($_.DeviceID, "$($_.DeviceID) $nom ($libre Go libres)") })
}
function Get-ElementsSauvegardeCoches { @($Script:ElementsSauvegarde | Where-Object { $Script:CasesSauvegarde[$_.Cle] -and $Script:CasesSauvegarde[$_.Cle].IsChecked }) }

$Script:CodeTaille = {
    param([string[]]$Dossiers)
    $total = 0L
    foreach ($d in $Dossiers) {
        if (-not $d -or -not (Test-Path -LiteralPath $d)) { continue }
        try { foreach ($f in [System.IO.Directory]::EnumerateFiles($d, '*', [System.IO.SearchOption]::AllDirectories)) { try { $total += (New-Object System.IO.FileInfo $f).Length } catch { } } } catch { }
    }
    return $total
}
function Start-EstimationTaille {
    if ($Script:TacheTaille) { return }
    $dossiers = @(foreach ($e in (Get-ElementsSauvegardeCoches)) { & $e.Dossier; if ($e.Extra) { & $e.Extra } })
    $Script:TexteTaille.Text = 'Calcul de la taille en cours…'
    $ps = [PowerShell]::Create(); [void]$ps.AddScript($Script:CodeTaille).AddArgument([string[]]$dossiers)
    $Script:TacheTaille = @{ PS = $ps; Async = $ps.BeginInvoke() }
    $Script:MinuteurTaille.Start()
}
$Script:MinuteurTaille = New-Object System.Windows.Threading.DispatcherTimer
$Script:MinuteurTaille.Interval = [TimeSpan]::FromMilliseconds(500)
$Script:MinuteurTaille.Add_Tick({
    if (-not $Script:TacheTaille -or -not $Script:TacheTaille.Async.IsCompleted) { return }
    $Script:MinuteurTaille.Stop()
    $octets = 0L
    try { $octets = [long](@($Script:TacheTaille.PS.EndInvoke($Script:TacheTaille.Async))[0]) } catch { }
    try { $Script:TacheTaille.PS.Dispose() } catch { }
    $Script:TacheTaille = $null
    $go = [Math]::Round($octets / 1GB, 1)
    $txt = "Taille à copier : environ $go Go (sans compter la liste des applis et les pilotes, quelques centaines de Mo)."
    $cible = $Script:ChoixReinst['Disque']
    if ($cible) {
        $d = Get-CimInstance -ClassName Win32_LogicalDisk -Filter "DeviceID='$cible'" -ErrorAction SilentlyContinue
        if ($d) { $libre = [Math]::Round($d.FreeSpace / 1GB, 1); $txt += " Place libre sur $cible : $libre Go." + $(if ($libre -lt $go) { ' PAS ASSEZ DE PLACE.' } else { ' C''est bon.' }) }
    }
    $Script:TexteTaille.Text = $txt
})
$Script:Fenetre.Add_Closed({ if ($Script:TacheTaille) { try { $Script:TacheTaille.PS.Stop() } catch { } } })

function Start-Sauvegarde {
    $cible = $Script:ChoixReinst['Disque']
    if (-not $cible) { [System.Windows.MessageBox]::Show('Choisis d''abord le disque de destination (un autre disque que celui de Windows).', 'Tweakium', 'OK', 'Warning') | Out-Null; return }
    $elements = @(Get-ElementsSauvegardeCoches)
    $options = @{ Applis = [bool]$Script:CasesSauvegarde['_Applis'].IsChecked; Pilotes = [bool]$Script:CasesSauvegarde['_Pilotes'].IsChecked; Wifi = [bool]$Script:CasesSauvegarde['_Wifi'].IsChecked }
    if (-not $elements.Count -and -not ($options.Applis -or $options.Pilotes -or $options.Wifi)) { Write-Journal 'Coche au moins un élément à sauvegarder.' 'Attention'; return }
    $dest = Join-Path ($cible + '\') ('Sauvegarde-PC-' + (Get-Date -Format 'yyyy-MM-dd_HH-mm'))
    $msg = "Copier vers $dest :`n`n" + (($elements | ForEach-Object { "  •  $($_.Nom)" }) -join "`n")
    if ($options.Applis) { $msg += "`n  •  Liste des applis installées (+ fichier pour les réinstaller avec winget)" }
    if ($options.Pilotes) { $msg += "`n  •  Pilotes installés (hors Windows)" }
    if ($options.Wifi) { $msg += "`n  •  Réseaux Wi-Fi enregistrés (mots de passe en clair dans le fichier : garde ce disque pour toi)" }
    $msg += "`n`nRien n'est supprimé sur ce PC : c'est une copie. Une fenêtre montre la progression."
    if ([System.Windows.MessageBox]::Show($msg, 'Tweakium : sauvegarde', 'YesNo', 'Question') -ne 'Yes') { return }
    # Ton profil Tweakium part avec la sauvegarde (rechargé par la page « Après réinstallation »).
    try { New-Item -ItemType Directory -Path $dest -Force | Out-Null; Save-ProfilComplet (Join-Path $dest 'profil-tweakium.json') } catch { Write-Journal "Profil non enregistré dans la sauvegarde : $($_.Exception.Message)" 'Attention' }
    $l = New-Object System.Text.StringBuilder
    [void]$l.AppendLine("`$dest = '$($dest -replace "'", "''")'")
    [void]$l.AppendLine('New-Item -ItemType Directory -Path $dest -Force | Out-Null')
    [void]$l.AppendLine('Write-Host "Sauvegarde vers $dest" -ForegroundColor Cyan')
    foreach ($e in $elements) {
        foreach ($src in @((& $e.Dossier), $(if ($e.Extra) { & $e.Extra }))) {
            if (-not $src) { continue }
            $nomDossier = Split-Path $src -Leaf
            [void]$l.AppendLine("Write-Host ''; Write-Host '== $($e.Nom -replace "'", "''") : $($src -replace "'", "''")' -ForegroundColor Yellow")
            [void]$l.AppendLine("if (Test-Path -LiteralPath '$($src -replace "'", "''")') { robocopy '$($src -replace "'", "''")' (Join-Path `$dest '$($e.Cle)\$($nomDossier -replace "'", "''")') /E /XJ /R:1 /W:1 /MT:8 /NDL /NFL /NJH /XD 'Cache' 'Code Cache' 'GPUCache' 'CachedData' 'Temp' | Out-Host }")
        }
    }
    if ($options.Applis) {
        [void]$l.AppendLine('Write-Host ""; Write-Host "== Liste des applis" -ForegroundColor Yellow')
        [void]$l.AppendLine('$cles = "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*", "HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*", "HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*"')
        [void]$l.AppendLine('Get-ItemProperty $cles -ErrorAction SilentlyContinue | Where-Object { $_.DisplayName -and -not $_.SystemComponent } | Sort-Object DisplayName -Unique | Select-Object DisplayName, DisplayVersion, Publisher | Format-Table -AutoSize | Out-String -Width 300 | Set-Content (Join-Path $dest "applis-installees.txt") -Encoding UTF8')
        [void]$l.AppendLine('if (Get-Command winget -ErrorAction SilentlyContinue) { winget export -o (Join-Path $dest "applis-winget.json") --accept-source-agreements | Out-Host } else { Write-Host "winget absent : seule la liste texte est faite." -ForegroundColor DarkYellow }')
    }
    if ($options.Pilotes) {
        [void]$l.AppendLine('Write-Host ""; Write-Host "== Pilotes (peut prendre quelques minutes)" -ForegroundColor Yellow')
        [void]$l.AppendLine('New-Item -ItemType Directory -Path (Join-Path $dest "Pilotes") -Force | Out-Null; try { Export-WindowsDriver -Online -Destination (Join-Path $dest "Pilotes") | Out-Null; Write-Host "Pilotes exportés." -ForegroundColor Green } catch { Write-Host $_.Exception.Message -ForegroundColor Red }')
    }
    if ($options.Wifi) {
        [void]$l.AppendLine('Write-Host ""; Write-Host "== Réseaux Wi-Fi" -ForegroundColor Yellow')
        [void]$l.AppendLine('New-Item -ItemType Directory -Path (Join-Path $dest "Wi-Fi") -Force | Out-Null; netsh wlan export profile key=clear folder="$(Join-Path $dest "Wi-Fi")" | Out-Host')
    }
    [void]$l.AppendLine(@'
$aide = @"
Comment tout remettre après la réinstallation
=============================================
1. Tes dossiers : copie le contenu de chaque dossier de cette sauvegarde à sa place (Bureau, Documents...).
2. Tes applis : ouvre PowerShell et tape :  winget import -i "<ce dossier>\applis-winget.json"
   (applis-installees.txt liste aussi celles que winget ne connaît pas.)
3. Tes pilotes : PowerShell en administrateur :  pnputil /add-driver "<ce dossier>\Pilotes\*.inf" /subdirs /install
4. Wi-Fi : netsh wlan add profile filename="<ce dossier>\Wi-Fi\<fichier>.xml"
"@
Set-Content -LiteralPath (Join-Path $dest 'COMMENT-RESTAURER.txt') -Value $aide -Encoding UTF8
Write-Host ''; Write-Host "Sauvegarde terminée : $dest" -ForegroundColor Green
Start-Process explorer.exe $dest
'@)
    Start-FenetrePowerShell 'Sauvegarde avant formatage' $l.ToString() -Toujours
}

# Téléchargement d'un ISO directement depuis les serveurs de Microsoft, avec Fido (script officiel de l'auteur de Rufus).
function Start-TelechargementIso {
    $win = $Script:ChoixReinst['Windows']; $langue = $Script:ChoixReinst['LangueMS']
    $dossier = Join-Path $env:USERPROFILE 'Downloads'
    if ($Script:ChoixReinst['Disque']) { $dossier = $Script:ChoixReinst['Disque'] + '\ISO' }
    $msg = "Télécharger Windows $win ($langue, 64 bits) depuis les serveurs de Microsoft vers :`n$dossier`n`nEnviron 6 à 7 Go. Le lien est obtenu avec Fido (script officiel de l'auteur de Rufus, github.com/pbatard/Fido), puis le fichier vient directement de Microsoft. À la fin, l'empreinte SHA-256 s'affiche : compare-la avec celle publiée par Microsoft sur sa page de téléchargement."
    if ([System.Windows.MessageBox]::Show($msg, 'Tweakium : ISO Windows', 'YesNo', 'Question') -ne 'Yes') { return }
    $code = @"
try {
`$ErrorActionPreference = 'Stop'
`$dossier = '$($dossier -replace "'", "''")'
New-Item -ItemType Directory -Path `$dossier -Force | Out-Null
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
`$fido = Join-Path `$env:TEMP 'Fido.ps1'
Write-Host 'Récupération de Fido (github.com/pbatard/Fido)...' -ForegroundColor Cyan
Invoke-WebRequest -UseBasicParsing -Uri 'https://raw.githubusercontent.com/pbatard/Fido/master/Fido.ps1' -OutFile `$fido
Write-Host 'Demande du lien à Microsoft (Windows $win, $langue, x64)...' -ForegroundColor Cyan
`$url = (& powershell.exe -NoProfile -ExecutionPolicy Bypass -File `$fido -Win '$win' -Rel Latest -Ed Pro -Lang '$langue' -Arch x64 -GetUrl | Select-Object -Last 1)
if (-not `$url -or `$url -notmatch '^https://[^/]*\.microsoft\.com/') {
    Write-Host "Microsoft n'a pas donné de lien direct (réponse : `$url)." -ForegroundColor Red
    Write-Host 'Microsoft bloque parfois ces demandes. Solution : Rufus > bouton flèche à côté de SÉLECTION > TÉLÉCHARGER, ou la page officielle qui s''ouvre.' -ForegroundColor Yellow
    Start-Process 'https://www.microsoft.com/fr-fr/software-download/windows$win'
    throw 'Pas de lien direct : la page officielle de Microsoft vient de s''ouvrir.'
}
`$nom = ([uri]`$url).Segments[-1]
if (`$nom -notlike '*.iso') { `$nom = 'Windows$win-$langue-x64.iso' }
`$fichier = Join-Path `$dossier `$nom
Write-Host "Téléchargement depuis `$(([uri]`$url).Host) vers `$fichier" -ForegroundColor Cyan
try { Start-BitsTransfer -Source `$url -Destination `$fichier -DisplayName 'ISO Windows' -Description `$nom }
catch { Write-Host 'BITS indisponible, téléchargement classique...' -ForegroundColor DarkYellow; `$ProgressPreference = 'Continue'; Invoke-WebRequest -UseBasicParsing -Uri `$url -OutFile `$fichier }
Write-Host 'Calcul de l''empreinte SHA-256...' -ForegroundColor Cyan
`$h = (Get-FileHash -LiteralPath `$fichier -Algorithm SHA256).Hash
Set-Content -LiteralPath (`$fichier + '.sha256.txt') -Value "`$h  `$nom"
Set-Content -LiteralPath '$($Script:FichierDernierIso -replace "'", "''")' -Value `$fichier
Write-Host ''; Write-Host "Terminé : `$fichier" -ForegroundColor Green
Write-Host "SHA-256 : `$h" -ForegroundColor Green
Write-Host 'Compare avec la liste officielle de Microsoft (page de téléchargement, section « Vérifier votre téléchargement »).'
Start-Process explorer.exe -ArgumentList ('/select,"' + `$fichier + '"')
} catch { Write-Host ("Erreur : " + `$_.Exception.Message) -ForegroundColor Red }
"@
    Start-FenetrePowerShell "Téléchargement de Windows $win" $code -Toujours
}

# Source alternative choisie par l'auteur : les ISO listés sur massgrave.dev (hébergeurs tiers, pas d'empreinte officielle).
$Script:ProduitsMassgrave = @{
    'W11'     = @{ Page = 'https://massgrave.dev/windows_11_links'; Motif = '_windows_11_consumer_editions_version_*_x64_dvd_*.iso'; Nom = 'Windows 11 grand public' }
    'LTSC'    = @{ Page = 'https://massgrave.dev/windows_ltsc_links'; Motif = '_windows_11_enterprise_ltsc_2024_x64_dvd_*.iso'; Nom = 'Windows 11 Entreprise LTSC 2024' }
    'IOTLTSC' = @{ Page = 'https://massgrave.dev/windows_ltsc_links'; Motif = '_windows_11_iot_enterprise_ltsc_2024_x64_dvd_*.iso'; Nom = 'Windows 11 IoT Entreprise LTSC 2024' }
    'W10'     = @{ Page = 'https://massgrave.dev/windows_10_links'; Motif = '_windows_10_consumer_editions_version_22h2_*x64_dvd_*.iso'; Nom = 'Windows 10 22H2' }
}
$Script:CodesLangue = @{ 'French' = 'fr-fr'; 'French Canadian' = 'fr-ca'; 'English' = 'en-us'; 'English International' = 'en-gb'; 'German' = 'de-de'; 'Spanish' = 'es-es'; 'Italian' = 'it-it'; 'Portuguese' = 'pt-pt'; 'Brazilian Portuguese' = 'pt-br'; 'Arabic' = 'ar-sa' }
function Start-TelechargementMassgrave {
    $prod = $Script:ProduitsMassgrave[$Script:ChoixReinst['ProduitMG']]
    $code = $Script:CodesLangue[$Script:ChoixReinst['Langue']]
    if (-not $prod -or -not $code) { return }
    $dossier = Join-Path $env:USERPROFILE 'Downloads'
    if ($Script:ChoixReinst['Disque']) { $dossier = $Script:ChoixReinst['Disque'] + '\ISO' }
    $msg = "ATTENTION (source orange) : $($prod.Nom), langue $code.`n`nLes liens de massgrave.dev ne mènent pas chez Microsoft mais vers des hébergeurs de fichiers tiers (buzzheavier.com, zerofs.link…), et aucune empreinte officielle n'est publiée avec. Personne ne garantit que le fichier n'a pas été modifié.`n`nÀ la fin, l'outil calcule le SHA-256 : compare-le avec une empreinte publique (Microsoft, MVS, sites de vérification) avant d'installer.`n`nLa source Microsoft (carte « 2 bis ») est la plus sûre. Continuer ?"
    if ([System.Windows.MessageBox]::Show($msg, 'Tweakium : ISO depuis massgrave.dev', 'YesNo', 'Warning') -ne 'Yes') { return }
    Write-Journal "ISO massgrave.dev : $($prod.Nom) $code (choisi par l'utilisateur, source tierce)." 'Attention'
    $c = @"
try {
`$ErrorActionPreference = 'Stop'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
`$dossier = '$($dossier -replace "'", "''")'
New-Item -ItemType Directory -Path `$dossier -Force | Out-Null
Write-Host 'Lecture de la liste sur $($prod.Page)...' -ForegroundColor Cyan
`$html = (Invoke-WebRequest -UseBasicParsing -Uri '$($prod.Page)').Content
`$motif = '$code' + '$($prod.Motif)'
`$noms = @([regex]::Matches(`$html, '[a-z]{2}-[a-z]{2}_windows_[a-z0-9_.\-]+?\.iso') | ForEach-Object { `$_.Value } | Where-Object { `$_ -like `$motif } | Select-Object -Unique)
if (-not `$noms.Count) { Start-Process '$($prod.Page)'; throw "Pas d'ISO `$motif sur la page (cette langue n'existe peut-être pas pour ce produit). La page vient de s'ouvrir." }
`$nom = `$noms[0]
`$pos = `$html.IndexOf(`$nom)
`$autour = `$html.Substring([Math]::Max(0, `$pos - 1500), [Math]::Min(3000, `$html.Length - [Math]::Max(0, `$pos - 1500)))
`$liens = @([regex]::Matches(`$autour, 'href="(https?://[^"]+)"') | ForEach-Object { `$_.Groups[1].Value } | Where-Object { `$_ -notmatch 'massgrave\.dev|github\.com|microsoft\.com/.*/evalcenter' })
if (-not `$liens.Count) { Start-Process '$($prod.Page)'; throw "Lien introuvable pour `$nom. La page vient de s'ouvrir." }
`$lien = `$liens | Sort-Object { [Math]::Abs(`$autour.IndexOf(`$_) - 1500) } | Select-Object -First 1
Write-Host "Fichier : `$nom" -ForegroundColor Cyan
Write-Host "Hébergeur : `$(([uri]`$lien).Host)  (`$lien)" -ForegroundColor DarkYellow
`$fichier = Join-Path `$dossier `$nom
`$ProgressPreference = 'Continue'
Invoke-WebRequest -UseBasicParsing -Uri `$lien -OutFile `$fichier -MaximumRedirection 10
`$debut = New-Object byte[] 8; `$fs = [IO.File]::OpenRead(`$fichier); [void]`$fs.Read(`$debut, 0, 8); `$taille = `$fs.Length; `$fs.Close()
if (`$taille -lt 100MB) {
    Remove-Item -LiteralPath `$fichier -Force
    Write-Host "L'hébergeur a renvoyé une page web (`$([Math]::Round(`$taille / 1KB)) Ko) au lieu de l'ISO : il demande un clic dans le navigateur." -ForegroundColor Yellow
    Start-Process `$lien
    throw "Le lien s'est ouvert dans ton navigateur : télécharge depuis là, puis vérifie le SHA-256 (Get-FileHash)."
}
Write-Host 'Calcul de l''empreinte SHA-256...' -ForegroundColor Cyan
`$h = (Get-FileHash -LiteralPath `$fichier -Algorithm SHA256).Hash
Set-Content -LiteralPath (`$fichier + '.sha256.txt') -Value "`$h  `$nom"
Set-Content -LiteralPath '$($Script:FichierDernierIso -replace "'", "''")' -Value `$fichier
Write-Host ''; Write-Host "Terminé : `$fichier" -ForegroundColor Green
Write-Host "SHA-256 : `$h" -ForegroundColor Green
Write-Host 'Compare cette empreinte avec une source publique avant d''installer (le nom du fichier est celui de Microsoft, cherche « nom-du-fichier sha256 »).' -ForegroundColor Yellow
Start-Process explorer.exe -ArgumentList ('/select,"' + `$fichier + '"')
} catch { Write-Host ("Erreur : " + `$_.Exception.Message) -ForegroundColor Red }
"@
    Start-FenetrePowerShell "ISO massgrave.dev : $($prod.Nom)" $c -Toujours
}

# ----- Clé USB d'installation créée par l'outil lui-même (toutes les options de Rufus) -----
# Seuls les disques USB sont proposés (les disques durs USB seulement si on le demande), jamais le disque de Windows.
$Script:OptionsUsb = @{}
$Script:ApresPuce = @{}
function Get-ClesUsb {
    $amovibles = @{}
    try { foreach ($dd in @(Get-CimInstance -ClassName Win32_DiskDrive -ErrorAction Stop)) { $amovibles[[string]$dd.Index] = ([string]$dd.MediaType -match 'Removable') } } catch { }
    $avecHdd = ($Script:OptionsUsb['DisquesUsb'] -and $Script:OptionsUsb['DisquesUsb'].IsChecked)
    @(Get-Disk -ErrorAction SilentlyContinue | Where-Object { $_.BusType -eq 'USB' -and -not $_.IsBoot -and -not $_.IsSystem -and $_.Size -gt 7GB } |
        Where-Object { $avecHdd -or -not $amovibles.ContainsKey([string]$_.Number) -or $amovibles[[string]$_.Number] } |
        ForEach-Object { , @([string]$_.Number, ("{0} ({1} Go) - disque n°{2}" -f $_.FriendlyName.Trim(), [Math]::Round($_.Size / 1GB), $_.Number)) })
}
function Update-ListeClesUsb {
    $zone = $Script:ZoneClesUsb
    if (-not $zone) { return }
    $zone.Children.Clear()
    $Script:ChoixReinst.Remove('Usb')
    $cles = @(Get-ClesUsb)
    if ($cles.Count) { [void]$zone.Children.Add((New-Puces 'Usb' $cles $(if ($cles.Count -eq 1) { $cles[0][0] } else { $null }))) }
    else { [void]$zone.Children.Add((New-Texte 'Aucune clé USB de 8 Go ou plus trouvée. Branche-la puis clique « Actualiser ».' $Script:C.Orange 12.5 '0,4,0,10')) }
}
function Select-FichierIso {
    $d = New-Object Microsoft.Win32.OpenFileDialog
    $d.Filter = 'Image disque (*.iso)|*.iso'; $d.Title = 'Choisir l''ISO de Windows'
    if ($d.ShowDialog($Script:Fenetre)) { $Script:IsoChoisi = $d.FileName; Update-TexteIso }
}
# ISO proposé d'office : celui choisi à la main, sinon le dernier téléchargé par l'outil, sinon le plus récent
# des dossiers Téléchargements et Bureau.
function Get-IsoPourCle {
    if ($Script:IsoChoisi -and (Test-Path -LiteralPath $Script:IsoChoisi)) { return $Script:IsoChoisi }
    try { if (Test-Path -LiteralPath $Script:FichierDernierIso) { $x = (Get-Content -LiteralPath $Script:FichierDernierIso -Raw).Trim(); if ($x -and (Test-Path -LiteralPath $x)) { return $x } } } catch { }
    $dossiers = @((Join-Path $env:USERPROFILE 'Downloads'), [Environment]::GetFolderPath('Desktop'))
    $f = @($dossiers | Where-Object { $_ -and (Test-Path -LiteralPath $_) } | ForEach-Object { Get-ChildItem -LiteralPath $_ -Filter '*.iso' -File -ErrorAction SilentlyContinue } |
        Where-Object { $_.Length -gt 1GB } | Sort-Object LastWriteTime -Descending | Select-Object -First 1)
    if ($f.Count) { return $f[0].FullName }
    return $null
}
function Update-TexteIso {
    if (-not $Script:TexteIso) { return }
    $i = Get-IsoPourCle
    $Script:TexteIso.Text = if ($i) { "ISO : $i" } else { 'ISO : aucun pour l''instant (télécharge-le à l''étape 2, ou choisis un fichier).' }
}
function Update-CibleUsb {
    if (-not $Script:TexteCible) { return }
    $gpt = ($Script:ChoixReinst['Schema'] -ne 'MBR')
    $ntfs = ($Script:ChoixReinst['Fs'] -eq 'NTFS')
    $t = if ($gpt) { 'Système cible : UEFI (sans CSM). Pour les PC récents (2012 et après).' } else { 'Système cible : BIOS ou UEFI. Démarre aussi sur les vieux PC.' }
    if ($ntfs) { $t += ' NTFS : une petite partition UEFI:NTFS (de Rufus, prise sur son GitHub officiel) est ajoutée pour le démarrage UEFI ; sur certains PC il faut couper Secure Boot.' }
    if ($Script:ChoixReinst['Mode'] -eq 'WTG') { $t += ' Windows To Go : Windows est installé SUR la clé et démarre depuis elle (clé rapide de 32 Go ou plus conseillée).' }
    $Script:TexteCible.Text = $t
}
function New-OptionUsb([string]$Cle, [string]$Texte, [bool]$Defaut, [string]$Aide = '') {
    $cb = New-Object System.Windows.Controls.CheckBox
    $cb.Content = New-Texte $Texte $Script:C.Sous 12.5
    $cb.IsChecked = $Defaut; $cb.Margin = '0,3,0,3'; $cb.HorizontalAlignment = 'Left'
    if ($Aide) { $cb.ToolTip = $Aide }
    $Script:OptionsUsb[$Cle] = $cb
    return $cb
}
function Get-OptionUsb([string]$Cle) { $c = $Script:OptionsUsb[$Cle]; return [bool]($c -and $c.IsChecked) }

# autounattend.xml : les mêmes réponses que la fenêtre « Personnalisation de Windows » de Rufus.
function New-XmlInstallation([switch]$PourWtg) {
    $esc = { param($s) [System.Security.SecurityElement]::Escape([string]$s) }
    $comp = { param($nom) "    <component name=""$nom"" processorArchitecture=""amd64"" publicKeyToken=""31bf3856ad364e35"" language=""neutral"" versionScope=""nonSxS"" xmlns:wcm=""http://schemas.microsoft.com/WMIConfig/2002/State"" xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance"">" }
    $L = New-Object System.Collections.Generic.List[string]
    $L.Add('<?xml version="1.0" encoding="utf-8"?>')
    $L.Add('<unattend xmlns="urn:schemas-microsoft-com:unattend">')
    if (-not $PourWtg -and (Get-OptionUsb 'SansTpm')) {
        $L.Add('  <settings pass="windowsPE">'); $L.Add((& $comp 'Microsoft-Windows-Setup')); $L.Add('      <RunSynchronous>')
        $i = 1
        foreach ($v in 'BypassTPMCheck', 'BypassSecureBootCheck', 'BypassRAMCheck') {
            $L.Add("        <RunSynchronousCommand wcm:action=""add""><Order>$i</Order><Path>reg add HKLM\SYSTEM\Setup\LabConfig /v $v /t REG_DWORD /d 1 /f</Path></RunSynchronousCommand>"); $i++
        }
        $L.Add('      </RunSynchronous>'); $L.Add('    </component>'); $L.Add('  </settings>')
    }
    $cmds = @()
    if (Get-OptionUsb 'SansCompteMS') { $cmds += 'reg add HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\OOBE /v BypassNRO /t REG_DWORD /d 1 /f' }
    if (Get-OptionUsb 'SansCollecte') { $cmds += 'reg add HKLM\SOFTWARE\Policies\Microsoft\Windows\OOBE /v DisablePrivacyExperience /t REG_DWORD /d 1 /f' }
    if (Get-OptionUsb 'SansBitLocker') { $cmds += 'reg add HKLM\SYSTEM\CurrentControlSet\Control\BitLocker /v PreventDeviceEncryption /t REG_DWORD /d 1 /f' }
    if ($cmds.Count) {
        $L.Add('  <settings pass="specialize">'); $L.Add((& $comp 'Microsoft-Windows-Deployment')); $L.Add('      <RunSynchronous>')
        $i = 1
        foreach ($c in $cmds) { $L.Add("        <RunSynchronousCommand wcm:action=""add""><Order>$i</Order><Path>$(& $esc $c)</Path></RunSynchronousCommand>"); $i++ }
        $L.Add('      </RunSynchronous>'); $L.Add('    </component>'); $L.Add('  </settings>')
    }
    $L.Add('  <settings pass="oobeSystem">')
    $region = Get-OptionUsb 'Region'
    if ($region) {
        $clavier = ''; try { $clavier = [string]@((Get-WinUserLanguageList)[0].InputMethodTips)[0] } catch { }
        $sys = ''; try { $sys = (Get-WinSystemLocale).Name } catch { }
        $L.Add((& $comp 'Microsoft-Windows-International-Core'))
        if ($clavier) { $L.Add("      <InputLocale>$(& $esc $clavier)</InputLocale>") }
        if ($sys) { $L.Add("      <SystemLocale>$(& $esc $sys)</SystemLocale>") }
        $L.Add("      <UserLocale>$(& $esc (Get-Culture).Name)</UserLocale>")
        $L.Add('    </component>')
    }
    $L.Add((& $comp 'Microsoft-Windows-Shell-Setup'))
    $nomCompte = ''
    if (Get-OptionUsb 'CompteLocal') { $nomCompte = ([string]$Script:NomCompteUsb.Text).Trim() -replace '[\\/\[\]:;|=,+*?<>"@]', '' }
    if ($nomCompte) {
        $n = & $esc $nomCompte
        $L.Add("      <AutoLogon><Enabled>true</Enabled><LogonCount>1</LogonCount><Username>$n</Username><Password><Value></Value><PlainText>true</PlainText></Password></AutoLogon>")
        $L.Add('      <FirstLogonCommands>')
        $L.Add("        <SynchronousCommand wcm:action=""add""><Order>1</Order><CommandLine>net user &quot;$n&quot; /logonpasswordchg:yes</CommandLine></SynchronousCommand>")
        $L.Add('        <SynchronousCommand wcm:action="add"><Order>2</Order><CommandLine>net accounts /maxpwage:unlimited</CommandLine></SynchronousCommand>')
        $L.Add('      </FirstLogonCommands>')
    }
    $oobe = @()
    if (Get-OptionUsb 'SansCollecte') { $oobe += '<HideEULAPage>true</HideEULAPage>' }
    if ((Get-OptionUsb 'SansCompteMS') -or $nomCompte) { $oobe += '<HideOnlineAccountScreens>true</HideOnlineAccountScreens>' }
    if (Get-OptionUsb 'SansCollecte') { $oobe += '<ProtectYourPC>3</ProtectYourPC>' }
    if ($oobe.Count) { $L.Add('      <OOBE>' + ($oobe -join '') + '</OOBE>') }
    if ($region) { try { $L.Add("      <TimeZone>$(& $esc (Get-TimeZone).Id)</TimeZone>") } catch { } }
    if ($nomCompte) {
        $L.Add("      <UserAccounts><LocalAccounts><LocalAccount wcm:action=""add""><Name>$n</Name><DisplayName>$n</DisplayName><Group>Administrators</Group><Password><Value></Value><PlainText>true</PlainText></Password></LocalAccount></LocalAccounts></UserAccounts>")
    }
    $L.Add('    </component>')
    $L.Add('  </settings>')
    $L.Add('</unattend>')
    return ($L -join "`r`n")
}
function Save-XmlInstallation {
    $f = Join-Path $Script:Dossier 'autounattend.xml'
    [IO.File]::WriteAllText($f, (New-XmlInstallation), (New-Object System.Text.UTF8Encoding($false)))
    return $f
}

function Start-CreationCle {
    $num = $Script:ChoixReinst['Usb']
    $iso = Get-IsoPourCle
    if (-not $num) { [System.Windows.MessageBox]::Show('Choisis d''abord la clé USB.', 'Tweakium', 'OK', 'Warning') | Out-Null; return }
    if (-not $iso) { [System.Windows.MessageBox]::Show('Aucun ISO : télécharge-le (étape 2) ou clique « Choisir un ISO ».', 'Tweakium', 'OK', 'Warning') | Out-Null; return }
    $disque = Get-Disk -Number ([int]$num) -ErrorAction SilentlyContinue
    if (-not $disque -or $disque.BusType -ne 'USB' -or $disque.IsBoot -or $disque.IsSystem) { [System.Windows.MessageBox]::Show('Ce disque n''est pas une clé USB : refusé.', 'Tweakium', 'OK', 'Stop') | Out-Null; return }
    $o = @{
        Schema = $(if ($Script:ChoixReinst['Schema'] -eq 'MBR') { 'MBR' } else { 'GPT' })
        Fs = $(if ($Script:ChoixReinst['Fs'] -eq 'NTFS') { 'NTFS' } else { 'FAT32' })
        Cluster = [int]$Script:ChoixReinst['Cluster']
        Wtg = ($Script:ChoixReinst['Mode'] -eq 'WTG')
        Rapide = (Get-OptionUsb 'Rapide')
        Passes = $(if (Get-OptionUsb 'BlocsDefectueux') { [int]$Script:ChoixReinst['Passes'] } else { 0 })
        LabelEtendu = (Get-OptionUsb 'LabelEtendu')
        SanPolicy = (Get-OptionUsb 'WtgSansDisques')
    }
    if ($o.Wtg) { $o.Fs = 'NTFS' }
    $nom = ([string]$Script:NomVolumeUsb.Text).Trim() -replace '[^\w \-]', ''
    if (-not $nom) { $nom = 'WINSTALL' }
    $o.Label = if ($o.Fs -eq 'FAT32') { $nom.ToUpper().Substring(0, [Math]::Min(11, $nom.Length)) } else { $nom.Substring(0, [Math]::Min(32, $nom.Length)) }
    $xml = Save-XmlInstallation
    $desc = "{0}, {1} Go (disque n°{2})" -f $disque.FriendlyName.Trim(), [Math]::Round($disque.Size / 1GB), $disque.Number
    $resume = "Schéma $($o.Schema), $($o.Fs)" + $(if ($o.Cluster) { ", unités de $($o.Cluster) octets" } else { '' }) + ", nom « $($o.Label) »" +
              $(if ($o.Wtg) { ', Windows To Go' } else { ', installation standard' }) + $(if (-not $o.Rapide) { ', formatage complet' } else { '' }) +
              $(if ($o.Passes) { ", test des blocs ($($o.Passes) passage(s))" } else { '' })
    if ($Script:Simulation) { [System.Windows.MessageBox]::Show("Mode simulation : la clé $desc n'est pas effacée.`n`nOptions choisies : $resume`n`nLe fichier de réponses est prêt : $xml", 'Tweakium', 'OK', 'Information') | Out-Null; return }
    $m1 = "Créer une clé Windows sur :`n`n    $desc`n`navec :`n    $iso`n`n$resume`n`nTOUT LE CONTENU DE CETTE CLÉ SERA EFFACÉ. Débranche tes autres clés et disques externes pour éviter toute erreur."
    if ([System.Windows.MessageBox]::Show($m1, 'Tweakium : effacer la clé ?', 'YesNo', 'Warning') -ne 'Yes') { return }
    if ([System.Windows.MessageBox]::Show("Dernière confirmation : effacer « $desc » ?`n`nUne fenêtre va s'ouvrir et te demandera encore de taper EFFACER.", 'Tweakium', 'YesNo', 'Stop') -ne 'Yes') { return }
    $q = { param($s) "'" + ([string]$s -replace "'", "''") + "'" }
    $entete = @(
        "`$n = $([int]$num)", "`$iso = $(& $q $iso)", "`$schema = '$($o.Schema)'", "`$fs = '$($o.Fs)'", "`$cluster = $($o.Cluster)",
        "`$label = $(& $q $o.Label)", "`$rapide = `$$($o.Rapide)", "`$passes = $($o.Passes)", "`$labelEtendu = `$$($o.LabelEtendu)",
        "`$wtg = `$$($o.Wtg)", "`$sanPolicy = `$$($o.SanPolicy)", "`$xml = $(& $q $xml)", "`$dossierTemp = $(& $q $Script:Dossier)"
    ) -join "`r`n"
    Start-FenetrePowerShell 'Création de la clé USB Windows' ($entete + "`r`n" + $Script:CodeCle) -Toujours
}

# Script de la fenêtre de création (lancé à part : la fenêtre de l'outil ne fige pas).
$Script:CodeCle = @'
function Etape([string]$t, [int]$p) { Write-Progress -Activity 'Clé USB Windows' -Status $t -PercentComplete $p; Write-Host ("  " + $t) -ForegroundColor Cyan }
function Write-Brut([int]$Disque, [long]$Position, [byte[]]$Donnees) {
    $flux = New-Object IO.FileStream("\\.\PhysicalDrive$Disque", [IO.FileMode]::Open, [IO.FileAccess]::ReadWrite, [IO.FileShare]::ReadWrite, 4096, [IO.FileOptions]::WriteThrough)
    try { [void]$flux.Seek($Position, 'Begin'); $flux.Write($Donnees, 0, $Donnees.Length); $flux.Flush() } finally { $flux.Dispose() }
}
# Test des blocs défectueux (comme Rufus) : écrit un motif sur toute la clé puis le relit.
function Test-Blocs([int]$Disque, [int]$NbPasses) {
    $taille = (Get-Disk -Number $Disque).Size
    $bloc = 4MB; $nb = [long][Math]::Floor($taille / $bloc); $mauvais = 0
    $motifs = @(0x55, 0xAA, 0x00, 0xFF)
    $flux = New-Object IO.FileStream("\\.\PhysicalDrive$Disque", [IO.FileMode]::Open, [IO.FileAccess]::ReadWrite, [IO.FileShare]::ReadWrite, 4096, [IO.FileOptions]::WriteThrough)
    try {
        for ($p = 0; $p -lt $NbPasses; $p++) {
            $ecrit = New-Object byte[] $bloc
            for ($i = 0; $i -lt $bloc; $i++) { $ecrit[$i] = [byte]$motifs[$p] }
            $lu = New-Object byte[] $bloc
            for ($b = 0; $b -lt $nb; $b++) {
                if ($b % 16 -eq 0) { Write-Progress -Activity 'Test des blocs défectueux' -Status "Passage $($p + 1)/$NbPasses : écriture" -PercentComplete ([int](50 * $b / $nb)) }
                [void]$flux.Seek($b * $bloc, 'Begin'); $flux.Write($ecrit, 0, $bloc)
            }
            $flux.Flush()
            for ($b = 0; $b -lt $nb; $b++) {
                if ($b % 16 -eq 0) { Write-Progress -Activity 'Test des blocs défectueux' -Status "Passage $($p + 1)/$NbPasses : relecture" -PercentComplete (50 + [int](50 * $b / $nb)) }
                [void]$flux.Seek($b * $bloc, 'Begin'); $r = 0; while ($r -lt $bloc) { $k = $flux.Read($lu, $r, $bloc - $r); if ($k -le 0) { break }; $r += $k }
                if (-not [Linq.Enumerable]::SequenceEqual([byte[]]$ecrit, [byte[]]$lu)) { $mauvais++ }
            }
        }
        $zero = New-Object byte[] 1MB
        [void]$flux.Seek(0, 'Begin'); $flux.Write($zero, 0, $zero.Length)
        [void]$flux.Seek($nb * $bloc - 1MB, 'Begin'); $flux.Write($zero, 0, $zero.Length); $flux.Flush()
    } finally { $flux.Dispose(); Write-Progress -Activity 'Test des blocs défectueux' -Completed }
    return $mauvais
}
function Format-PartitionCle($Part, [string]$Systeme, [string]$Nom) {
    $arg = @{ Partition = $Part; FileSystem = $Systeme; NewFileSystemLabel = $Nom; Confirm = $false; Force = $true }
    if ($cluster -gt 0) { $arg.AllocationUnitSize = $cluster }
    if (-not $rapide) { $arg.Full = $true }
    Format-Volume @arg | Out-Null
}
function Get-Lettre([int]$Disque, [int]$Numero) {
    for ($i = 0; $i -lt 10; $i++) {
        $l = (Get-Partition -DiskNumber $Disque -PartitionNumber $Numero).DriveLetter
        if ($l -and [string]$l -ne [string][char]0) { return ([string]$l + ':') }
        if ($i -eq 2) { Add-PartitionAccessPath -DiskNumber $Disque -PartitionNumber $Numero -AssignDriveLetter -ErrorAction SilentlyContinue }
        Start-Sleep -Seconds 1
    }
    throw "La partition $Numero n'a pas reçu de lettre de lecteur."
}
# Partition UEFI:NTFS (de Rufus) : permet aux PC UEFI de démarrer sur une partition NTFS.
function Add-UefiNtfs([int]$Disque) {
    $img = Join-Path $dossierTemp 'uefi-ntfs.img'
    if (-not (Test-Path -LiteralPath $img)) {
        Etape 'Téléchargement de UEFI:NTFS depuis github.com/pbatard/rufus' 9
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
        Invoke-WebRequest -UseBasicParsing -Uri 'https://github.com/pbatard/rufus/raw/master/res/uefi/uefi-ntfs.img' -OutFile $img
    }
    $octets = [IO.File]::ReadAllBytes($img)
    if ($octets.Length -lt 64KB -or $octets.Length -gt 4MB) { throw 'Image UEFI:NTFS invalide.' }
    $p = Get-Partition -DiskNumber $Disque | Sort-Object Offset | Select-Object -Last 1
    $complet = New-Object byte[] ([Math]::Ceiling($octets.Length / 512) * 512)
    [Array]::Copy($octets, $complet, $octets.Length)
    Write-Brut $Disque $p.Offset $complet
}
try {
$ErrorActionPreference = 'Stop'
$d = Get-Disk -Number $n
if ($d.BusType -ne 'USB' -or $d.IsBoot -or $d.IsSystem) { throw 'Ce disque n''est pas une clé USB : arrêt.' }
Write-Host ''
Write-Host ("Clé : {0}, {1} Go (disque n°{2})" -f $d.FriendlyName.Trim(), [Math]::Round($d.Size / 1GB), $n) -ForegroundColor Yellow
Write-Host "ISO : $iso" -ForegroundColor Yellow
Write-Host ("Options : {0}, {1}, {2}" -f $schema, $fs, $(if ($wtg) { 'Windows To Go' } else { 'installation standard' })) -ForegroundColor Yellow
if ((Read-Host 'Tape EFFACER (en majuscules) pour tout effacer sur cette clé') -cne 'EFFACER') { throw 'Annulé : rien n''a été touché.' }
Etape 'Effacement' 2
Set-Disk -Number $n -IsReadOnly $false -ErrorAction SilentlyContinue
Set-Disk -Number $n -IsOffline $false -ErrorAction SilentlyContinue
if ((Get-Disk -Number $n).PartitionStyle -ne 'RAW') { Clear-Disk -Number $n -RemoveData -RemoveOEM -Confirm:$false }
if ($passes -gt 0) {
    Etape "Test des blocs défectueux ($passes passage(s), c'est long)" 3
    $mauvais = Test-Blocs $n $passes
    if ($mauvais) { Write-Host "$mauvais bloc(s) de 4 Mo défectueux : cette clé n'est pas fiable, utilise-en une autre." -ForegroundColor Red; throw 'Clé défectueuse : arrêt.' }
    Write-Host '  Aucun bloc défectueux.' -ForegroundColor Green
    Update-Disk -Number $n -ErrorAction SilentlyContinue
}
Etape "Partitionnement ($schema)" 6
Initialize-Disk -Number $n -PartitionStyle $schema -ErrorAction SilentlyContinue
$d = Get-Disk -Number $n
$tailleUefi = 0
if ($wtg) {
    if ($schema -eq 'GPT') {
        $pBoot = New-Partition -DiskNumber $n -Size 350MB -AssignDriveLetter -GptType '{ebd0a0a2-b9e5-4433-87c0-68b6b72699c7}'
        $cluSauve = $cluster; $cluster = 0; Format-PartitionCle $pBoot 'FAT32' 'WTGBOOT'; $cluster = $cluSauve
        $pWin = New-Partition -DiskNumber $n -UseMaximumSize -AssignDriveLetter -GptType '{ebd0a0a2-b9e5-4433-87c0-68b6b72699c7}'
    } else {
        $pWin = New-Partition -DiskNumber $n -UseMaximumSize -AssignDriveLetter -IsActive
        $pBoot = $pWin
    }
    Etape 'Formatage NTFS' 8
    Format-PartitionCle $pWin 'NTFS' $label
} else {
    if ($fs -eq 'NTFS') { $tailleUefi = 2MB }
    $taille = $d.LargestFreeExtent - $tailleUefi - 2MB
    if ($fs -eq 'FAT32') { $taille = [Math]::Min($taille, 32GB - 1MB) }
    if ($schema -eq 'GPT') { $part = New-Partition -DiskNumber $n -Size $taille -AssignDriveLetter -GptType '{ebd0a0a2-b9e5-4433-87c0-68b6b72699c7}' }
    elseif ($fs -eq 'FAT32') { $part = New-Partition -DiskNumber $n -Size $taille -AssignDriveLetter -IsActive -MbrType FAT32 }
    else { $part = New-Partition -DiskNumber $n -Size $taille -AssignDriveLetter -IsActive }
    if ($tailleUefi) {
        if ($schema -eq 'GPT') { [void](New-Partition -DiskNumber $n -UseMaximumSize -GptType '{c12a7328-f81f-11d2-ba4b-00a0c93ec93b}') }
        else {
            $p2 = New-Partition -DiskNumber $n -UseMaximumSize
            $script = Join-Path $env:TEMP 'tweaker-uefi.txt'
            Set-Content -LiteralPath $script -Value "select disk $n`r`nselect partition $($p2.PartitionNumber)`r`nset id=ef override" -Encoding ASCII
            diskpart.exe /s $script | Out-Null
            Remove-Item -LiteralPath $script -ErrorAction SilentlyContinue
        }
        try { Add-UefiNtfs $n } catch { Write-Host "UEFI:NTFS n'a pas pu être ajouté ($($_.Exception.Message)) : la clé démarrera seulement en mode BIOS/CSM." -ForegroundColor Yellow }
    }
    Etape "Formatage $fs" 8
    Format-PartitionCle $part $fs $label
}
Start-Sleep -Seconds 2
Etape 'Ouverture de l''ISO' 10
$img = Mount-DiskImage -ImagePath $iso -PassThru
Start-Sleep -Seconds 2
$src = [string]($img | Get-Volume).DriveLetter + ':'
if ($src -eq ':') { throw 'L''ISO n''a pas reçu de lettre de lecteur.' }
try {
    $image = @("$src\sources\install.wim", "$src\sources\install.esd") | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    if ($wtg) {
        if (-not $image) { throw 'install.wim / install.esd introuvable dans l''ISO.' }
        $win = Get-Lettre $n $pWin.PartitionNumber
        $boot = Get-Lettre $n $pBoot.PartitionNumber
        $editions = @(Get-WindowsImage -ImagePath $image)
        Write-Host ''
        foreach ($e in $editions) { Write-Host ("  {0}. {1}" -f $e.ImageIndex, $e.ImageName) }
        $choix = 0
        if ($editions.Count -eq 1) { $choix = $editions[0].ImageIndex } else { while (-not ($editions.ImageIndex -contains $choix)) { $choix = [int](Read-Host 'Numéro de l''édition à installer sur la clé') } }
        Etape 'Installation de Windows sur la clé (DISM, 10 à 30 minutes)' 15
        dism.exe /Apply-Image /ImageFile:"$image" /Index:$choix /ApplyDir:"$win\" | Out-Host
        if ($LASTEXITCODE -ne 0) { throw "DISM a échoué (code $LASTEXITCODE)." }
        Etape 'Fichiers de démarrage' 85
        $firm = if ($schema -eq 'GPT') { 'UEFI' } else { 'ALL' }
        bcdboot.exe "$win\Windows" /s $boot /f $firm | Out-Host
        if ($LASTEXITCODE -ne 0) { throw "bcdboot a échoué (code $LASTEXITCODE)." }
        if ($sanPolicy) {
            $san = Join-Path $env:TEMP 'tweaker-san.xml'
            Set-Content -LiteralPath $san -Encoding UTF8 -Value '<?xml version="1.0" encoding="utf-8"?><unattend xmlns="urn:schemas-microsoft-com:unattend"><settings pass="offlineServicing"><component name="Microsoft-Windows-PartitionManager" processorArchitecture="amd64" publicKeyToken="31bf3856ad364e35" language="neutral" versionScope="nonSxS"><SanPolicy>4</SanPolicy></component></settings></unattend>'
            dism.exe /Image:"$win\" /Apply-Unattend:"$san" | Out-Host
            Remove-Item -LiteralPath $san -ErrorAction SilentlyContinue
        }
        New-Item -ItemType Directory -Path "$win\Windows\Panther" -Force | Out-Null
        Copy-Item -LiteralPath $xml -Destination "$win\Windows\Panther\unattend.xml" -Force
        $usb = $win
    } else {
        $usb = Get-Lettre $n $part.PartitionNumber
        $exclus = if ($fs -eq 'FAT32') { @("$src\sources\install.wim", "$src\sources\install.esd") } else { @() }
        $fichiers = @(Get-ChildItem -LiteralPath "$src\" -Recurse -File | Where-Object { $exclus -notcontains $_.FullName })
        $total = ($fichiers | Measure-Object Length -Sum).Sum; if (-not $total) { $total = 1 }
        $fait = 0L
        foreach ($f in $fichiers) {
            $rel = $f.FullName.Substring($src.Length)
            $dest = "$usb$rel"
            New-Item -ItemType Directory -Path (Split-Path $dest) -Force | Out-Null
            Copy-Item -LiteralPath $f.FullName -Destination $dest -Force
            $fait += $f.Length
            Write-Progress -Activity 'Clé USB Windows' -Status "Copie : $rel" -PercentComplete (12 + [int](70 * $fait / $total))
        }
        if ($fs -eq 'FAT32' -and $image) {
            if ((Get-Item -LiteralPath $image).Length -gt 4GB - 1) {
                if ($image -like '*.esd') { throw 'install.esd fait plus de 4 Go : choisis NTFS comme système de fichiers.' }
                Etape 'install.wim fait plus de 4 Go : découpage avec DISM (quelques minutes)' 85
                dism.exe /Split-Image /ImageFile:"$image" /SWMFile:"$usb\sources\install.swm" /FileSize:3800 | Out-Host
                if ($LASTEXITCODE -ne 0) { throw "DISM a échoué (code $LASTEXITCODE)." }
            } else {
                Etape 'Copie de l''image de Windows' 85
                Copy-Item -LiteralPath $image -Destination "$usb\sources\" -Force
            }
        }
        if ($schema -eq 'MBR') {
            Etape 'Code de démarrage BIOS (bootsect)' 92
            & "$src\boot\bootsect.exe" /nt60 $usb /force /mbr | Out-Host
        }
        Copy-Item -LiteralPath $xml -Destination "$usb\autounattend.xml" -Force
    }
} finally {
    Dismount-DiskImage -ImagePath $iso | Out-Null
}
if ($labelEtendu -and -not $wtg) {
    Set-Content -LiteralPath "$usb\autorun.inf" -Encoding Unicode -Value "[autorun]`r`nicon=setup.exe,0`r`nlabel=$label"
    attrib.exe +h +s "$usb\autorun.inf" | Out-Null
}
Etape 'Vérification' 98
if (-not $wtg -and -not (Test-Path -LiteralPath "$usb\efi\boot\bootx64.efi") -and $schema -eq 'GPT') { Write-Host 'Attention : efi\boot\bootx64.efi absent, la clé risque de ne pas démarrer en UEFI.' -ForegroundColor Yellow }
Write-Progress -Activity 'Clé USB Windows' -Completed
Write-Host ''; Write-Host "Clé prête ($usb). Démarre le PC dessus (touche F11 sur les cartes mères MSI)." -ForegroundColor Green
if (-not $wtg) { Write-Host 'Les réponses (compte local, sans TPM, etc.) sont dans autounattend.xml à la racine de la clé.' -ForegroundColor Green }
} catch {
    Write-Host ("Erreur : " + $_.Exception.Message) -ForegroundColor Red
    try { Dismount-DiskImage -ImagePath $iso -ErrorAction SilentlyContinue | Out-Null } catch { }
}
'@

# Rufus intégré : la version portable officielle est gardée dans le dossier « outils » de Tweakium.
# Si elle n'y est pas encore (ou pour la mettre à jour), elle est récupérée une fois sur la page officielle
# github.com/pbatard/rufus, et lancée seulement si sa signature numérique (Akeo Consulting) est valide.
$Script:DossierOutils = if ($Script:ModeExe) { Join-Path (Join-Path $env:ProgramData 'Tweakium') 'outils' } else { Join-Path $Script:Racine 'outils' }
$Script:FichierDernierIso = Join-Path $Script:Dossier 'dernier-iso.txt'
function Get-CheminRufus { $f = Join-Path $Script:DossierOutils 'rufus.exe'; if (Test-Path -LiteralPath $f) { return $f }; return $null }
function Start-Rufus([switch]$MettreAJour) {
    $iso = ''
    try { if (Test-Path -LiteralPath $Script:FichierDernierIso) { $x = (Get-Content -LiteralPath $Script:FichierDernierIso -Raw).Trim(); if ($x -and (Test-Path -LiteralPath $x)) { $iso = $x } } } catch { }
    $exe = Get-CheminRufus
    if ($exe -and -not $MettreAJour) {
        $sig = Get-AuthenticodeSignature -LiteralPath $exe
        if ($sig.Status -eq 'Valid' -and $sig.SignerCertificate.Subject -match 'Akeo') {
            if ($iso) { Start-Process -FilePath $exe -ArgumentList "--iso=`"$iso`""; Write-Journal "Rufus ouvert avec l'ISO : $iso" }
            else { Start-Process -FilePath $exe; Write-Journal 'Rufus ouvert.' }
            return
        }
        Write-Journal "Rufus présent mais signature non valide ($($sig.Status)) : nouvelle copie depuis la source officielle." 'Attention'
    }
    $code = @"
try {
`$ErrorActionPreference = 'Stop'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
`$dossier = '$($Script:DossierOutils -replace "'", "''")'
New-Item -ItemType Directory -Path `$dossier -Force | Out-Null
Write-Host 'Recherche de la dernière version de Rufus sur github.com/pbatard/rufus...' -ForegroundColor Cyan
`$rel = Invoke-RestMethod -UseBasicParsing -Uri 'https://api.github.com/repos/pbatard/rufus/releases/latest' -Headers @{ 'User-Agent' = 'Tweakium' }
`$asset = `$rel.assets | Where-Object { `$_.name -match '^rufus-[\d.]+p\.exe$' } | Select-Object -First 1
if (-not `$asset) { `$asset = `$rel.assets | Where-Object { `$_.name -match '^rufus-[\d.]+\.exe$' } | Select-Object -First 1 }
if (-not `$asset) { throw 'Exécutable de Rufus introuvable dans la dernière version.' }
`$tmp = Join-Path `$dossier 'rufus.telechargement'
Write-Host "Téléchargement de `$(`$asset.name) (`$(`$rel.tag_name))..." -ForegroundColor Cyan
Invoke-WebRequest -UseBasicParsing -Uri `$asset.browser_download_url -OutFile `$tmp
`$h = (Get-FileHash -LiteralPath `$tmp -Algorithm SHA256).Hash
if (`$asset.digest -and (`$asset.digest -replace '^sha256:', '') -ne `$h.ToLower()) { Remove-Item `$tmp -Force; throw "Empreinte différente de celle publiée par GitHub : fichier rejeté." }
Copy-Item -LiteralPath `$tmp -Destination (Join-Path `$dossier 'rufus-verif.exe') -Force
`$sig = Get-AuthenticodeSignature -LiteralPath (Join-Path `$dossier 'rufus-verif.exe')
Remove-Item -LiteralPath (Join-Path `$dossier 'rufus-verif.exe') -Force
if (`$sig.Status -ne 'Valid' -or `$sig.SignerCertificate.Subject -notmatch 'Akeo') { Remove-Item `$tmp -Force; throw "Signature numérique invalide (`$(`$sig.Status)) : fichier rejeté." }
Move-Item -LiteralPath `$tmp -Destination (Join-Path `$dossier 'rufus.exe') -Force
Set-Content -LiteralPath (Join-Path `$dossier 'rufus-version.txt') -Value "`$(`$asset.name)  `$(`$rel.tag_name)  SHA-256 `$h  signé par : `$(`$sig.SignerCertificate.Subject)"
Write-Host "Rufus `$(`$rel.tag_name) prêt (signature Akeo Consulting valide, SHA-256 `$h)." -ForegroundColor Green
`$iso = '$($iso -replace "'", "''")'
if (`$iso) { Start-Process -FilePath (Join-Path `$dossier 'rufus.exe') -ArgumentList ('--iso="' + `$iso + '"') } else { Start-Process -FilePath (Join-Path `$dossier 'rufus.exe') }
} catch { Write-Host ("Erreur : " + `$_.Exception.Message) -ForegroundColor Red; Write-Host 'Tu peux aussi le prendre sur https://rufus.ie/fr/' }
"@
    Start-FenetrePowerShell 'Rufus' $code -Toujours
}

[void](New-Page 'Réinstallation' 'Réinstallation' 'Tout pour formater proprement : sauvegarder tes fichiers sur un autre disque, télécharger Windows dans ta langue, créer la clé USB avec Rufus, puis gérer les langues et l''activation.' 'E777' $null {
    param($p)
    # 1. Sauvegarde
    $e1 = New-CarteEtape 'E8F7' $Script:C.Vert '1. Sauvegarder avant de formater' 'Copie (sans rien supprimer) tes dossiers, la liste de tes applis et tes pilotes sur un AUTRE disque que celui de Windows. Le formatage efface tout le disque de Windows.'
    [void]$e1.Corps.Children.Add((New-Texte 'Disque de destination' $Script:C.Texte 12.5 '0,4,0,0'))
    $disques = @(Get-DisquesCibles)
    if ($disques.Count) { [void]$e1.Corps.Children.Add((New-Puces 'Disque' $disques $null)) }
    else { [void]$e1.Corps.Children.Add((New-Texte 'Aucun autre disque trouvé : branche un disque externe ou une clé USB, puis rouvre l''outil.' $Script:C.Orange 12.5 '0,4,0,10')) }
    [void]$e1.Corps.Children.Add((New-Texte 'Quoi sauvegarder' $Script:C.Texte 12.5 '0,4,0,4'))
    foreach ($x in $Script:ElementsSauvegarde) {
        $cb = New-Object System.Windows.Controls.CheckBox; $cb.Margin = '0,3'; $cb.IsChecked = $x.Defaut
        $chemin = ''; try { $chemin = & $x.Dossier } catch { }
        $cb.Content = New-Texte $x.Nom $Script:C.Sous 12.5; $cb.ToolTip = $chemin
        $Script:CasesSauvegarde[$x.Cle] = $cb
        [void]$e1.Corps.Children.Add($cb)
    }
    foreach ($x in @(@('_Applis', 'Liste de tes applis + fichier pour les réinstaller d''un coup avec winget', $true), @('_Pilotes', 'Pilotes installés (pratique si un pilote n''est plus téléchargeable)', $true), @('_Wifi', 'Réseaux Wi-Fi enregistrés (avec mots de passe en clair)', $false))) {
        $cb = New-Object System.Windows.Controls.CheckBox; $cb.Margin = '0,3'; $cb.IsChecked = $x[2]
        $cb.Content = New-Texte $x[1] $Script:C.Sous 12.5
        $Script:CasesSauvegarde[$x[0]] = $cb
        [void]$e1.Corps.Children.Add($cb)
    }
    $Script:TexteTaille = New-Texte 'Clique « Estimer la taille » pour savoir si ça rentre.' $Script:C.Discret 12 '0,8,0,8'
    [void]$e1.Corps.Children.Add($Script:TexteTaille)
    Add-Boutons $e1.Corps @(
        (New-Bouton 'Estimer la taille' { Start-EstimationTaille } $null $null 'E9D9'),
        (New-Bouton 'Lancer la sauvegarde' { Start-Sauvegarde } $null 'BoutonAccent' 'E8F7'))
    [void]$p.Liste.Children.Add($e1.Carte)

    # 2. ISO : massgrave.dev par défaut (choix de l'auteur), Microsoft en second
    $e2 = New-CarteEtape 'E896' $Script:C.Orange '2. Télécharger Windows : massgrave.dev (source par défaut)' 'Les ISO listés sur massgrave.dev, téléchargés dans l''outil. Ce sont des noms de fichiers Microsoft, mais hébergés chez des tiers (buzzheavier.com, zerofs.link…) sans empreinte officielle : un avertissement s''affiche avant, et l''empreinte SHA-256 est calculée à la fin pour que tu la compares. Si l''hébergeur exige un clic, le lien s''ouvre dans ton navigateur. Si un disque est choisi à l''étape 1, l''ISO va dans son dossier ISO ; sinon dans Téléchargements.'
    [void]$e2.Corps.Children.Add((New-Texte 'Produit' $Script:C.Texte 12.5 '0,4,0,0'))
    [void]$e2.Corps.Children.Add((New-Puces 'ProduitMG' @(@('W11', 'Windows 11 grand public'), @('LTSC', 'Windows 11 Entreprise LTSC 2024'), @('IOTLTSC', 'Windows 11 IoT Entreprise LTSC 2024', 'Seulement en anglais (en-us) sur massgrave.dev'), @('W10', 'Windows 10 22H2')) 'W11'))
    [void]$e2.Corps.Children.Add((New-Texte 'Langue (seules celles proposées pour l''édition choisie sont actives ; un ISO ne contient qu''une langue, les autres s''ajoutent après l''installation à l''étape 4)' $Script:C.Texte 12.5 '0,0,0,0'))
    [void]$e2.Corps.Children.Add((New-Puces 'Langue' @(@('French', 'Français'), @('French Canadian', 'Français (Canada)'), @('English', 'English (US)'), @('English International', 'English (UK)'), @('German', 'Deutsch'), @('Spanish', 'Español'), @('Italian', 'Italiano'), @('Portuguese', 'Português (Portugal)'), @('Brazilian Portuguese', 'Português (Brasil)'), @('Arabic', 'العربية')) 'French'))
    Add-Boutons $e2.Corps @(
        (New-Bouton 'Télécharger l''ISO' { Start-TelechargementMassgrave } $null 'BoutonAccent' 'E896'),
        (New-Bouton 'Voir la page massgrave.dev' { Open-Lien $Script:ProduitsMassgrave[$Script:ChoixReinst['ProduitMG']].Page } $null $null 'E8A7'))
    [void]$p.Liste.Children.Add($e2.Carte)

    $e2b = New-CarteEtape 'E896' $Script:C.Bleu '2 bis. Autre source : directement chez Microsoft' 'L''outil demande le lien à Microsoft (méthode Fido, de l''auteur de Rufus) et télécharge l''ISO depuis ses serveurs, dans la langue choisie ici. Windows 11 / 10 grand public seulement : l''ISO contient Famille, Pro, Éducation…, l''édition se choisit à l''installation. Microsoft ne propose pas les LTSC au public, sauf l''évaluation Entreprise LTSC.'
    [void]$e2b.Corps.Children.Add((New-Puces 'Windows' @(@('11', 'Windows 11 (dernière version)'), @('10', 'Windows 10 22H2')) '11'))
    [void]$e2b.Corps.Children.Add((New-Puces 'LangueMS' @(@('French', 'Français'), @('French Canadian', 'Français (Canada)'), @('English', 'English (US)'), @('English International', 'English (UK)'), @('German', 'Deutsch'), @('Spanish', 'Español'), @('Italian', 'Italiano'), @('Portuguese', 'Português (Portugal)'), @('Brazilian Portuguese', 'Português (Brasil)'), @('Arabic', 'العربية')) 'French'))
    Add-Boutons $e2b.Corps @(
        (New-Bouton 'Télécharger chez Microsoft' { Start-TelechargementIso } $null $null 'E896'),
        (New-Bouton 'Page Microsoft' { Open-Lien "https://www.microsoft.com/fr-fr/software-download/windows$($Script:ChoixReinst['Windows'])" } $null $null 'E8A7'),
        (New-Bouton 'Évaluation Entreprise LTSC' { Open-Lien 'https://www.microsoft.com/fr-fr/evalcenter/download-windows-11-enterprise' } $null $null 'E8A7'))
    [void]$p.Liste.Children.Add($e2b.Carte)

    # 3. Clé USB : créée par l'outil lui-même, avec les options de Rufus
    $e3 = New-CarteEtape 'E88E' '#FFB547' '3. Créer la clé USB' 'Comme Rufus, mais dans l''outil. L''ISO téléchargé à l''étape 2 est repris tout seul : il ne reste qu''à choisir la clé. Triple confirmation avant d''effacer.'
    [void]$e3.Corps.Children.Add((New-Texte 'Périphérique' $Script:C.Texte 12.5 '0,4,0,0'))
    $Script:ZoneClesUsb = New-Object System.Windows.Controls.StackPanel
    [void]$e3.Corps.Children.Add($Script:ZoneClesUsb)
    $hdd = New-OptionUsb 'DisquesUsb' 'Afficher aussi les disques durs USB' $false 'Par défaut seules les clés amovibles sont listées, pour éviter d''effacer un disque externe par erreur.'
    $hdd.Add_Click({ Update-ListeClesUsb })
    [void]$e3.Corps.Children.Add($hdd)
    Update-ListeClesUsb
    $Script:TexteIso = New-Texte '' $Script:C.Sous 12.5 '0,8,0,4'
    [void]$e3.Corps.Children.Add($Script:TexteIso)
    Update-TexteIso
    Add-Boutons $e3.Corps @(
        (New-Bouton 'Choisir un autre ISO' { Select-FichierIso } $null $null 'E8E5'),
        (New-Bouton 'Actualiser' { Update-ListeClesUsb; Update-TexteIso } $null $null 'E72C'),
        (New-Bouton 'Empreinte SHA-256' { $i = Get-IsoPourCle; if ($i) { Start-FenetrePowerShell 'Empreinte de l''ISO' ("Write-Host 'Calcul en cours...'; (Get-FileHash -Algorithm SHA256 -LiteralPath '" + ($i -replace "'", "''") + "').Hash | Write-Host -ForegroundColor Green") -Toujours } } $null $null 'E8D7'))

    # Deux colonnes qui passent l'une sous l'autre quand la fenêtre est étroite.
    $grilleOpt = New-Object System.Windows.Controls.WrapPanel
    $gauche = New-Object System.Windows.Controls.StackPanel; $gauche.Margin = '0,0,24,0'; $gauche.Width = 360
    $droite = New-Object System.Windows.Controls.StackPanel; $droite.Width = 460
    [void]$gauche.Children.Add((New-Texte 'Type d''image' $Script:C.Texte 12.5 '0,8,0,0'))
    [void]$gauche.Children.Add((New-Puces 'Mode' @(@('Standard', 'Installation standard'), @('WTG', 'Windows To Go', 'Windows installé sur la clé, qui démarre depuis elle sur n''importe quel PC.')) 'Standard'))
    [void]$gauche.Children.Add((New-Texte 'Schéma de partition' $Script:C.Texte 12.5 '0,2,0,0'))
    [void]$gauche.Children.Add((New-Puces 'Schema' @(@('GPT', 'GPT'), @('MBR', 'MBR')) 'GPT'))
    [void]$gauche.Children.Add((New-Texte 'Système de fichiers' $Script:C.Texte 12.5 '0,2,0,0'))
    [void]$gauche.Children.Add((New-Puces 'Fs' @(@('FAT32', 'FAT32', 'Démarre partout. L''image de plus de 4 Go est découpée automatiquement.'), @('NTFS', 'NTFS', 'Pas de limite de 4 Go. Ajoute la petite partition UEFI:NTFS de Rufus.')) 'FAT32'))
    [void]$gauche.Children.Add((New-Texte 'Taille d''unité d''allocation' $Script:C.Texte 12.5 '0,2,0,0'))
    [void]$gauche.Children.Add((New-Puces 'Cluster' @(@('0', 'Par défaut'), @('4096', '4 Ko'), @('8192', '8 Ko'), @('16384', '16 Ko'), @('32768', '32 Ko'), @('65536', '64 Ko')) '0'))
    [void]$gauche.Children.Add((New-Texte 'Nom de volume' $Script:C.Texte 12.5 '0,2,0,4'))
    $Script:NomVolumeUsb = New-Object System.Windows.Controls.TextBox; $Script:NomVolumeUsb.Style = $Script:Fenetre.FindResource('Recherche'); $Script:NomVolumeUsb.Text = 'WINSTALL'; $Script:NomVolumeUsb.Width = 220; $Script:NomVolumeUsb.HorizontalAlignment = 'Left'; $Script:NomVolumeUsb.Height = 32
    [void]$gauche.Children.Add($Script:NomVolumeUsb)
    $Script:TexteCible = New-Texte '' $Script:C.Discret 12 '0,8,0,0'
    [void]$gauche.Children.Add($Script:TexteCible)

    [void]$droite.Children.Add((New-Texte 'Formatage' $Script:C.Texte 12.5 '0,8,0,2'))
    [void]$droite.Children.Add((New-OptionUsb 'Rapide' 'Formatage rapide' $true 'Éteint = formatage complet (plus lent, réécrit toute la clé).'))
    [void]$droite.Children.Add((New-OptionUsb 'LabelEtendu' 'Créer un nom étendu et une icône (autorun.inf)' $true))
    [void]$droite.Children.Add((New-OptionUsb 'BlocsDefectueux' 'Vérifier les blocs défectueux (long)' $false 'Écrit un motif sur toute la clé puis le relit, comme Rufus. Compte plusieurs minutes par Go.'))
    [void]$droite.Children.Add((New-Puces 'Passes' @(@('1', '1 passage'), @('2', '2 passages'), @('4', '4 passages')) '1'))
    [void]$droite.Children.Add((New-Texte 'Personnalisation de Windows (autounattend.xml)' $Script:C.Texte 12.5 '0,4,0,2'))
    [void]$droite.Children.Add((New-OptionUsb 'SansTpm' 'Supprimer l''exigence de TPM 2.0, Secure Boot et 4 Go de RAM' $true))
    [void]$droite.Children.Add((New-OptionUsb 'SansCompteMS' 'Supprimer l''exigence d''un compte Microsoft en ligne' $true))
    $ligneCompte = New-Object System.Windows.Controls.WrapPanel
    [void]$ligneCompte.Children.Add((New-OptionUsb 'CompteLocal' 'Créer un compte local nommé' $true 'Compte administrateur sans mot de passe : Windows te demandera d''en choisir un à la 2e ouverture de session.'))
    $Script:NomCompteUsb = New-Object System.Windows.Controls.TextBox; $Script:NomCompteUsb.Style = $Script:Fenetre.FindResource('Recherche'); $Script:NomCompteUsb.Text = $env:USERNAME; $Script:NomCompteUsb.Width = 150; $Script:NomCompteUsb.Height = 30; $Script:NomCompteUsb.Margin = '8,0,0,0'
    [void]$ligneCompte.Children.Add($Script:NomCompteUsb)
    [void]$droite.Children.Add($ligneCompte)
    [void]$droite.Children.Add((New-OptionUsb 'Region' 'Mêmes langue, clavier, région et fuseau horaire que ce PC' $true))
    [void]$droite.Children.Add((New-OptionUsb 'SansCollecte' 'Désactiver les questions de collecte de données' $true))
    [void]$droite.Children.Add((New-OptionUsb 'SansBitLocker' 'Désactiver le chiffrement BitLocker automatique' $true))
    [void]$droite.Children.Add((New-OptionUsb 'WtgSansDisques' 'Windows To Go : empêcher l''accès aux disques internes' $true 'Évite que Windows To Go modifie les disques du PC sur lequel tu le démarres.'))
    [void]$grilleOpt.Children.Add($gauche); [void]$grilleOpt.Children.Add($droite)
    [void]$e3.Corps.Children.Add($grilleOpt)
    foreach ($k in 'Schema', 'Fs', 'Mode') { $Script:ApresPuce[$k] = { Update-CibleUsb } }
    Update-CibleUsb
    Add-Boutons $e3.Corps @(
        (New-Bouton 'Créer la clé' { Start-CreationCle } $null 'BoutonAccent' 'E88E'),
        (New-Bouton 'Enregistrer seulement autounattend.xml' { $f = Save-XmlInstallation; Start-Process 'explorer.exe' -ArgumentList "/select,`"$f`""; Write-Journal "Fichier de réponses enregistré : $f" } $null $null 'E74E'),
        (New-Bouton 'Rufus (secours)' { Start-Rufus } $null $null 'E768'))
    [void]$p.Liste.Children.Add($e3.Carte)
    # L'ISO en cours de téléchargement (fenêtre à part) est repéré dès qu'il est prêt.
    $Script:MinuteurIso = New-Object System.Windows.Threading.DispatcherTimer
    $Script:MinuteurIso.Interval = [TimeSpan]::FromSeconds(3)
    $Script:MinuteurIso.Add_Tick({ if ($Script:Pages['Réinstallation'].Grille.Visibility -eq 'Visible') { Update-TexteIso } })
    $Script:MinuteurIso.Start()

    # 4. Langues
    $e4 = New-CarteEtape 'E775' '#C08CFF' '4. Langues de Windows' 'Télécharge et installe une langue d''affichage (menus, Paramètres, clavier, voix) depuis Windows Update, puis la met par défaut si tu veux. Il faut Internet et que Windows Update ne soit pas coupé.'
    [void]$e4.Corps.Children.Add((New-Puces 'Pack' @(@('fr-FR', 'Français'), @('fr-CA', 'Français (Canada)'), @('en-US', 'English (US)'), @('en-GB', 'English (UK)'), @('de-DE', 'Deutsch'), @('es-ES', 'Español'), @('it-IT', 'Italiano'), @('pt-PT', 'Português'), @('pt-BR', 'Português (Brasil)'), @('nl-NL', 'Nederlands'), @('ar-SA', 'العربية'), @('ja-JP', '日本語')) 'fr-FR'))
    Add-Boutons $e4.Corps @(
        (New-Bouton 'Installer cette langue' { $lg = $Script:ChoixReinst['Pack']; Start-FenetrePowerShell "Langue $lg" "Write-Host 'Téléchargement et installation de $lg (plusieurs minutes)...' -ForegroundColor Cyan; Install-Language -Language '$lg' -CopyToSettings; Write-Host 'Installée.' -ForegroundColor Green; Get-InstalledLanguage | Format-Table -AutoSize" } $null 'BoutonAccent' 'E896'),
        (New-Bouton 'La mettre par défaut' { $lg = $Script:ChoixReinst['Pack']; Start-FenetrePowerShell "Langue par défaut $lg" "Set-SystemPreferredUILanguage -Language '$lg'; Set-WinUILanguageOverride -Language '$lg'; Set-WinUserLanguageList -LanguageList '$lg' -Force; Copy-UserInternationalSettingsToSystem -WelcomeScreen `$true -NewUser `$true; Write-Host 'Fait. Déconnecte-toi (ou redémarre) pour voir Windows dans cette langue.' -ForegroundColor Green" } $null $null 'E8AB'),
        (New-Bouton 'Langues installées' { Start-FenetrePowerShell 'Langues installées' 'Get-InstalledLanguage | Format-Table -AutoSize; Write-Host "Langue d''affichage : $(Get-SystemPreferredUILanguage)"' -Toujours } $null $null 'E8FD'),
        (New-Bouton 'Paramètres > Langue' { Start-Process 'ms-settings:regionlanguage' } $null $null 'E713'))
    [void]$p.Liste.Children.Add($e4.Carte)

    # 5. Activation (uniquement les moyens officiels)
    $e5 = New-CarteEtape 'E8D7' $Script:C.Accent '5. Activation de Windows' 'Uniquement les moyens officiels : ta licence numérique (liée à ton compte Microsoft ou à ta carte mère) se réactive seule après réinstallation de la même édition. Sinon, entre ta clé produit. Aucun outil d''activation pirate n''est inclus.'
    Add-Boutons $e5.Corps @(
        (New-Bouton 'État de la licence' { Start-FenetrePowerShell 'État de la licence' 'cscript.exe //nologo "$env:SystemRoot\System32\slmgr.vbs" /dli; cscript.exe //nologo "$env:SystemRoot\System32\slmgr.vbs" /xpr' -Toujours } $null $null 'E9D9'),
        (New-Bouton 'Clé enregistrée dans la carte mère' { Start-FenetrePowerShell 'Clé du BIOS / UEFI' '$k = (Get-CimInstance -ClassName SoftwareLicensingService).OA3xOriginalProductKey; if ($k) { Write-Host "Clé d''origine du PC : $k" -ForegroundColor Green; Write-Host ("Édition prévue : " + (Get-CimInstance -ClassName SoftwareLicensingService).OA3xOriginalProductKeyDescription) } else { Write-Host "Aucune clé dans la carte mère (PC monté soi-même ou licence achetée à part)." -ForegroundColor Yellow }' -Toujours } $null $null 'E8D7'),
        (New-Bouton 'Entrer une clé produit' { Start-FenetrePowerShell 'Entrer une clé produit' '$k = Read-Host "Clé produit (XXXXX-XXXXX-XXXXX-XXXXX-XXXXX)"; if ($k -match "^([A-Z0-9]{5}-){4}[A-Z0-9]{5}$") { cscript.exe //nologo "$env:SystemRoot\System32\slmgr.vbs" /ipk $k; cscript.exe //nologo "$env:SystemRoot\System32\slmgr.vbs" /ato } else { Write-Host "Format de clé invalide." -ForegroundColor Red }' } $null 'BoutonAccent' 'E8D7'),
        (New-Bouton 'Paramètres > Activation (dépannage)' { Start-Process 'ms-settings:activation' } $null $null 'E713'))
    [void]$e5.Corps.Children.Add((New-Texte 'Après un changement de matériel, l''utilitaire de résolution des problèmes (Paramètres > Activation > Résoudre les problèmes) réactive une licence numérique liée à ton compte Microsoft.' $Script:C.Discret 12 '0,4,0,0'))
    [void]$p.Liste.Children.Add($e5.Carte)

    # 6. Réinitialiser sans clé USB
    $e6 = New-CarteEtape 'E777' $Script:C.Rouge 'Autre solution : réinitialiser ce PC' 'Windows peut se réinstaller tout seul, sans clé USB (Paramètres > Système > Récupération > Réinitialiser ce PC, avec « Téléchargement dans le cloud »). Sauvegarde d''abord (étape 1).'
    Add-Boutons $e6.Corps @((New-Bouton 'Ouvrir Récupération' { Start-Process 'ms-settings:recovery' } $null $null 'E8A7'))
    [void]$p.Liste.Children.Add($e6.Carte)
})

# ===== Profil complet : tous tes choix dans un fichier, à recharger après un formatage =====
function Get-ProfilComplet {
    $reglages = @(@(Get-Coches '*' | ForEach-Object { $_.Id }) + @($Script:Etat.Keys) | Where-Object { $_ } | Sort-Object -Unique)
    $scripts = @(Get-ScriptsCoches '*' | ForEach-Object { $_.Fichier })
    $logiciels = @()
    if ($Script:Pages['Logiciels'] -and $Script:Pages['Logiciels'].Construite) { $logiciels = @(Get-LogicielsCoches) }
    if (-not $logiciels.Count -and $Script:LogicielsEnAttente) { $logiciels = @($Script:LogicielsEnAttente) }
    return [ordered]@{
        Outil = 'Tweakium'; Version = $Script:Version; Date = (Get-Date -Format 'yyyy-MM-dd HH:mm')
        Profil = $Script:NomProfilChoisi; Reponses = $Script:Reponses
        Reglages = $reglages; Scripts = $scripts; Logiciels = $logiciels; MenuClicDroit = @(Get-JournalMenu)
    }
}
function Save-ProfilComplet([string]$Fichier) {
    $p = Get-ProfilComplet
    ConvertTo-Json -InputObject $p -Depth 6 | Set-Content -LiteralPath $Fichier -Encoding UTF8
    Write-Journal "Profil enregistré : $Fichier ($(@($p.Reglages).Count) réglages, $(@($p.Logiciels).Count) logiciels, $(@($p.MenuClicDroit).Count) entrées du clic droit)." 'OK'
}
function Export-ProfilComplet {
    $d = New-Object Microsoft.Win32.SaveFileDialog
    $d.Filter = 'Profil Tweakium (*.json)|*.json'; $d.FileName = 'profil-tweakium.json'
    $d.InitialDirectory = [Environment]::GetFolderPath('MyDocuments')
    if ($d.ShowDialog($Script:Fenetre)) { Save-ProfilComplet $d.FileName }
}
$Script:LogicielsEnAttente = @()
# Coche tout ce que contient le profil. Rien n'est appliqué tant que tu ne cliques pas sur Appliquer.
function Import-ProfilComplet([string]$Fichier) {
    if (-not $Fichier) {
        $d = New-Object Microsoft.Win32.OpenFileDialog
        $d.Filter = 'Profil Tweakium (*.json)|*.json'; $d.InitialDirectory = [Environment]::GetFolderPath('MyDocuments')
        if (-not $d.ShowDialog($Script:Fenetre)) { return }
        $Fichier = $d.FileName
    }
    try { $p = Get-Content -LiteralPath $Fichier -Raw -Encoding UTF8 | ConvertFrom-Json } catch { [System.Windows.MessageBox]::Show("Fichier illisible : $($_.Exception.Message)", 'Tweakium', 'OK', 'Error') | Out-Null; return }
    if ($p.Outil -ne 'Tweakium') { [System.Windows.MessageBox]::Show('Ce fichier n''est pas un profil de Tweakium.', 'Tweakium', 'OK', 'Warning') | Out-Null; return }
    $Script:Fenetre.Cursor = 'Wait'
    try {
        $ids = @($p.Reglages)
        $Script:IdsProfilImporte = @{}; foreach ($i in $ids) { $Script:IdsProfilImporte[[string]$i] = $true }
        Set-Coches '*' { param($t) $Script:IdsProfilImporte.ContainsKey($t.Id) }
        if (@($p.Scripts).Count) {
            foreach ($th in @($Script:Themes.Keys) + @('Outils')) { Build-Page $th }
            foreach ($x in $Script:LignesUltimate.Values) { $x.Case.IsChecked = (@($p.Scripts) -contains $x.U.Fichier) }
        }
        if (@($p.Logiciels).Count) {
            $Script:LogicielsEnAttente = @($p.Logiciels)
            Build-Page 'Logiciels'
            foreach ($l in @($Script:Pages['Logiciels'].Lignes)) { if ($l.Case) { $l.Case.IsChecked = (@($p.Logiciels) -contains [string]$l.Element.Tag) } }
        }
        if ($p.Reponses) {
            $Script:Reponses = @{}; foreach ($q in $Script:QuestionsProfil) { if ($null -ne $p.Reponses.($q.Cle)) { $Script:Reponses[$q.Cle] = [bool]$p.Reponses.($q.Cle) } }
            try { $Script:Reponses | ConvertTo-Json | Set-Content -LiteralPath $Script:FichierReponses -Encoding UTF8 } catch { }
        }
        $Script:NomProfilChoisi = $p.Profil; if ($p.Profil) { $Script:ProfilChoisi = $Script:Profils[$p.Profil] }
        Update-CartesProfils
        foreach ($cle in @($Script:Pages.Keys)) { Update-Compteur $cle }
    } finally { $Script:Fenetre.Cursor = $null }
    $menu = @($p.MenuClicDroit)
    if ($menu.Count -and [System.Windows.MessageBox]::Show("Le profil masque aussi $($menu.Count) entrée(s) du clic droit. Les masquer maintenant ?", 'Tweakium', 'YesNo', 'Question') -eq 'Yes') {
        foreach ($x in $menu) { [void](Set-EntreeMenu @{ Type = $x.Type; Nom = $x.Nom; Clsid = $x.Clsid; Cles = @($x.Cles); Bit = $x.Bit; Valeur = $x.Valeur } $false) }
    }
    $n = @(Get-Coches '*').Count
    Write-Journal "Profil chargé ($($p.Date)) : $n réglage(s) cochés. Clique « Appliquer » pour les faire." 'OK'
    Show-PanneauProfil
}

# ===== Après réinstallation : tout remettre en une fois =====
$Script:EtapesApres = [ordered]@{
    Fichiers = @('Remettre tes fichiers (Bureau, Documents, Images, sauvegardes de jeux…)', $true)
    Applis = @('Réinstaller tes applis avec winget (applis-winget.json)', $true)
    Pilotes = @('Remettre tes pilotes sauvegardés', $true)
    Wifi = @('Remettre tes réseaux Wi-Fi', $true)
    Profil = @('Recharger ton profil Tweakium (réglages, logiciels, clic droit)', $true)
}
$Script:CasesApres = @{}
function Select-DossierSauvegarde {
    Add-Type -AssemblyName System.Windows.Forms
    $d = New-Object System.Windows.Forms.FolderBrowserDialog
    $d.Description = 'Choisis le dossier « Sauvegarde-PC-… » créé avant le formatage'
    if ($d.ShowDialog() -eq 'OK') { $Script:DossierApres = $d.SelectedPath; Update-TexteApres }
}
function Find-DossierSauvegarde {
    foreach ($dr in @(Get-PSDrive -PSProvider FileSystem -ErrorAction SilentlyContinue | Where-Object { $_.Root -and $_.Root -ne ($env:SystemDrive + '\') })) {
        $x = @(Get-ChildItem -LiteralPath $dr.Root -Directory -Filter 'Sauvegarde-PC-*' -ErrorAction SilentlyContinue | Sort-Object Name -Descending | Select-Object -First 1)
        if ($x.Count) { return $x[0].FullName }
    }
    return $null
}
function Update-TexteApres {
    if (-not $Script:TexteApres) { return }
    $Script:TexteApres.Text = if ($Script:DossierApres) { "Sauvegarde : $Script:DossierApres" } else { 'Aucune sauvegarde trouvée sur tes autres disques : branche le disque puis clique « Choisir le dossier ».' }
}
function Start-AssistantApres {
    $src = $Script:DossierApres
    if (-not $src -or -not (Test-Path -LiteralPath $src)) { [System.Windows.MessageBox]::Show('Choisis d''abord le dossier de sauvegarde.', 'Tweakium', 'OK', 'Warning') | Out-Null; return }
    $choix = @($Script:EtapesApres.Keys | Where-Object { $Script:CasesApres[$_].IsChecked })
    if (-not $choix.Count) { return }
    $msg = "Lancer ces étapes depuis :`n$src`n`n" + (($choix | ForEach-Object { '  •  ' + $Script:EtapesApres[$_][0] }) -join "`n") + "`n`nLes fichiers déjà présents ne sont pas écrasés s'ils sont plus récents. Une fenêtre montre la progression."
    if ([System.Windows.MessageBox]::Show($msg, 'Tweakium : après réinstallation', 'YesNo', 'Question') -ne 'Yes') { return }
    $l = New-Object System.Text.StringBuilder
    [void]$l.AppendLine("`$src = '$($src -replace "'", "''")'")
    if ($choix -contains 'Fichiers') {
        foreach ($e in $Script:ElementsSauvegarde) {
            foreach ($cible in @((& $e.Dossier), $(if ($e.Extra) { & $e.Extra }))) {
                if (-not $cible) { continue }
                $leaf = Split-Path $cible -Leaf
                [void]$l.AppendLine("`$d = Join-Path `$src '$($e.Cle)\$($leaf -replace "'", "''")'; if (Test-Path -LiteralPath `$d) { Write-Host '== $($e.Cle) -> $($cible -replace "'", "''")' -ForegroundColor Yellow; robocopy `$d '$($cible -replace "'", "''")' /E /XO /XJ /R:1 /W:1 /MT:8 /NDL /NFL /NJH | Out-Host }")
            }
        }
    }
    if ($choix -contains 'Pilotes') { [void]$l.AppendLine('if (Test-Path -LiteralPath (Join-Path $src "Pilotes")) { Write-Host "== Pilotes" -ForegroundColor Yellow; pnputil /add-driver (Join-Path $src "Pilotes\*.inf") /subdirs /install | Out-Host }') }
    if ($choix -contains 'Wifi') { [void]$l.AppendLine('foreach ($f in @(Get-ChildItem -LiteralPath (Join-Path $src "Wi-Fi") -Filter *.xml -ErrorAction SilentlyContinue)) { netsh wlan add profile filename="$($f.FullName)" user=all | Out-Host }') }
    if ($choix -contains 'Applis') { [void]$l.AppendLine('$j = Join-Path $src "applis-winget.json"; if ((Test-Path -LiteralPath $j) -and (Get-Command winget -ErrorAction SilentlyContinue)) { Write-Host "== Applis (winget te demandera d''accepter les conditions de chaque éditeur)" -ForegroundColor Yellow; winget import -i $j --accept-source-agreements --ignore-unavailable | Out-Host } else { Write-Host "applis-winget.json ou winget absent." -ForegroundColor DarkYellow }') }
    [void]$l.AppendLine('Write-Host ""; Write-Host "Terminé. Retourne dans Tweakium et clique « Appliquer », puis redémarre le PC." -ForegroundColor Green')
    if (@($choix | Where-Object { $_ -ne 'Profil' }).Count) { Start-FenetrePowerShell 'Après réinstallation' $l.ToString() }
    if ($choix -contains 'Profil') {
        $f = Join-Path $src 'profil-tweakium.json'
        if (-not (Test-Path -LiteralPath $f)) { $f = Join-Path $src 'profil-tweaker-abel.json' }   # sauvegarde faite avec l'ancien nom
        if (Test-Path -LiteralPath $f) { Import-ProfilComplet $f } else { Write-Journal 'Pas de profil dans cette sauvegarde : charge-le à la main (Accueil > Charger un profil).' 'Attention' }
    }
}

# ===== Démarrage : ce qui se lance avec Windows =====
$Script:CodeLectureDemarrage = {
    $res = New-Object System.Collections.ArrayList
    $impact = @{}
    try {
        foreach ($ev in @(Get-WinEvent -FilterHashtable @{ LogName = 'Microsoft-Windows-Diagnostics-Performance/Operational'; Id = 101 } -MaxEvents 300 -ErrorAction Stop)) {
            $x = [xml]$ev.ToXml(); $d = @{}; foreach ($n in $x.Event.EventData.Data) { $d[$n.Name] = $n.'#text' }
            $nom = [string]$d['FileName']; $t = [int]$d['TotalTime']
            if ($nom -and (-not $impact.ContainsKey($nom.ToLower()) -or $impact[$nom.ToLower()] -lt $t)) { $impact[$nom.ToLower()] = $t }
        }
    } catch { }
    $decouper = { param($c) $c = [Environment]::ExpandEnvironmentVariables([string]$c).Trim(); if ($c -match '^"([^"]+)"') { $Matches[1] } elseif ($c -match '^(.+?\.exe)') { $Matches[1] } else { ($c -split ' ')[0] } }
    $info = { param($f) $r = @{ Editeur = ''; Nom = '' }; if ($f -and (Test-Path -LiteralPath $f -PathType Leaf)) { try { $v = [Diagnostics.FileVersionInfo]::GetVersionInfo($f); $r.Editeur = [string]$v.CompanyName; $r.Nom = [string]$v.FileDescription } catch { } }; $r }
    $approuve = {
        param($cle, $nom)
        $v = (Get-ItemProperty -LiteralPath $cle -Name $nom -ErrorAction SilentlyContinue).$nom
        if ($v -is [byte[]] -and $v.Length) { return (($v[0] -band 1) -eq 0) }
        return $true
    }
    $sources = @(
        @('HKCU:\Software\Microsoft\Windows\CurrentVersion\Run', 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run', 'Ton compte'),
        @('HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Run', 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run', 'Tous les comptes'),
        @('HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Run', 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run32', 'Tous les comptes (32 bits)')
    )
    foreach ($s in $sources) {
        $pr = Get-ItemProperty -LiteralPath $s[0] -ErrorAction SilentlyContinue
        if (-not $pr) { continue }
        foreach ($p in @($pr.PSObject.Properties | Where-Object { $_.Name -notlike 'PS*' })) {
            $exe = & $decouper $p.Value; $i = & $info $exe
            [void]$res.Add(@{ Type = 'Run'; Nom = $p.Name; Commande = [string]$p.Value; Fichier = $exe; Editeur = $i.Editeur; Description = $i.Nom; Ou = $s[2]; CleApprouve = $s[1]; Actif = (& $approuve $s[1] $p.Name); Impact = $impact[[IO.Path]::GetFileName($exe).ToLower()] })
        }
    }
    foreach ($s in @(@([Environment]::GetFolderPath('Startup'), 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder', 'Dossier Démarrage'), @([Environment]::GetFolderPath('CommonStartup'), 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder', 'Dossier Démarrage (tous)'))) {
        foreach ($f in @(Get-ChildItem -LiteralPath $s[0] -File -ErrorAction SilentlyContinue | Where-Object { $_.Name -ne 'desktop.ini' })) {
            $cible = $f.FullName
            if ($f.Extension -eq '.lnk') { try { $cible = (New-Object -ComObject WScript.Shell).CreateShortcut($f.FullName).TargetPath } catch { } }
            $i = & $info $cible
            [void]$res.Add(@{ Type = 'Dossier'; Nom = $f.BaseName; Commande = $cible; Fichier = $cible; Editeur = $i.Editeur; Description = $i.Nom; Ou = $s[2]; CleApprouve = $s[1]; NomApprouve = $f.Name; Actif = (& $approuve $s[1] $f.Name); Impact = $impact[[IO.Path]::GetFileName([string]$cible).ToLower()] })
        }
    }
    # Applis du Store qui démarrent avec Windows (Paramètres > Applications > Démarrage).
    $base = 'HKCU:\Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData'
    foreach ($pk in @(Get-ChildItem -LiteralPath $base -ErrorAction SilentlyContinue)) {
        foreach ($t in @(Get-ChildItem -LiteralPath $pk.PSPath -ErrorAction SilentlyContinue)) {
            $st = (Get-ItemProperty -LiteralPath $t.PSPath -Name State -ErrorAction SilentlyContinue).State
            if ($null -eq $st) { continue }
            $nomP = ($pk.PSChildName -split '_')[0]
            [void]$res.Add(@{ Type = 'Appli'; Nom = $nomP; Commande = $t.PSChildName; Fichier = ''; Editeur = ''; Description = 'Appli du Store'; Ou = 'Appli du Store'; Cle = $t.PSPath; Actif = ($st -eq 2 -or $st -eq 4); Impact = $null })
        }
    }
    # Tâches planifiées lancées à l'ouverture de session ou au démarrage (hors celles de Microsoft).
    try {
        foreach ($t in @(Get-ScheduledTask -ErrorAction Stop | Where-Object { $_.TaskPath -notlike '\Microsoft\*' })) {
            $declencheurs = @($t.Triggers | ForEach-Object { $_.CimClass.CimClassName })
            if (-not @($declencheurs | Where-Object { $_ -match 'Logon|Boot' }).Count) { continue }
            $exe = ''; try { $exe = [Environment]::ExpandEnvironmentVariables([string]@($t.Actions)[0].Execute).Trim('"') } catch { }
            $i = & $info $exe
            [void]$res.Add(@{ Type = 'Tache'; Nom = $t.TaskName; Chemin = $t.TaskPath; Commande = $exe; Fichier = $exe; Editeur = $i.Editeur; Description = [string]$t.Description; Ou = 'Tâche planifiée'; Actif = ($t.State -ne 'Disabled'); Impact = $impact[[IO.Path]::GetFileName($exe).ToLower()] })
        }
    } catch { }
    $res.ToArray()
}
function Set-ElementDemarrage($E, [bool]$Actif) {
    if ($Script:Simulation) { Write-Journal "(simulation) Démarrage « $($E.Nom) » : $(if ($Actif) { 'activé' } else { 'désactivé' }) seulement à l'écran." 'Attention'; return $true }
    try {
        switch ($E.Type) {
            { $_ -eq 'Run' -or $_ -eq 'Dossier' } {
                # Même méthode que le Gestionnaire des tâches : l'entrée reste, Windows ne la lance plus.
                $nom = if ($E.NomApprouve) { $E.NomApprouve } else { $E.Nom }
                $octets = New-Object byte[] 12
                if ($Actif) { $octets[0] = 2 } else { $octets[0] = 3; [Array]::Copy([BitConverter]::GetBytes((Get-Date).ToFileTime()), 0, $octets, 4, 8) }
                if (-not (Test-Path -LiteralPath $E.CleApprouve)) { New-Item -Path $E.CleApprouve -Force | Out-Null }
                New-ItemProperty -LiteralPath $E.CleApprouve -Name $nom -Value $octets -PropertyType Binary -Force | Out-Null
            }
            'Appli' { Set-ItemProperty -LiteralPath $E.Cle -Name State -Value $(if ($Actif) { 2 } else { 1 }) -Type DWord }
            'Tache' { if ($Actif) { Enable-ScheduledTask -TaskPath $E.Chemin -TaskName $E.Nom | Out-Null } else { Disable-ScheduledTask -TaskPath $E.Chemin -TaskName $E.Nom | Out-Null } }
        }
        Write-Journal "Démarrage : « $($E.Nom) » $(if ($Actif) { 'réactivé' } else { 'ne se lance plus avec Windows' })." 'OK'
        return $true
    } catch { Write-Journal "Démarrage « $($E.Nom) » : $($_.Exception.Message)" 'Erreur'; return $false }
}
$Script:ElementsDemarrage = @{}
function Show-Demarrage($Page, $Liste) {
    $Page.Liste.Children.Clear(); $Page.Lignes.Clear(); $Page.Titres = @{}; $Script:ElementsDemarrage = @{}
    Add-Aide $Page 'Allumé = se lance avec Windows. Éteint = ne se lance plus (rien n''est désinstallé, rallume pour le remettre). « Ralentit le démarrage » vient des mesures de Windows lui-même.'
    $liste = @($Liste | Where-Object { $_ -is [hashtable] })
    $n = 0
    foreach ($grp in @($liste | Group-Object { $_.Ou } | Sort-Object Name)) {
        [void](Add-Section $Page "$($grp.Name)  ·  $($grp.Count)" $grp.Name 'E7E8')
        foreach ($e in @($grp.Group | Sort-Object { -[int]$_.Impact }, { $_.Nom })) {
            $n++; $id = "D$n"; $Script:ElementsDemarrage[$id] = $e
            $carte = New-Carte
            $gr = New-Grille @('Auto', 'Auto', '*')
            $cb = New-Object System.Windows.Controls.CheckBox; $cb.Margin = '0,0,12,0'; $cb.Uid = $id
            Set-LibelleCase $cb 'Ne se lance pas' 'Se lance'
            $cb.IsChecked = [bool]$e.Actif
            $cb.Add_Click({ $x = $Script:ElementsDemarrage[$this.Uid]; $v = [bool]$this.IsChecked; if (Set-ElementDemarrage $x $v) { $x.Actif = $v } else { $this.IsChecked = -not $v } })
            $ic = New-IconeEntree @{ IconeSrc = $e.Fichier; IconeIdx = 0 } 'E7E8'; $ic.Margin = '0,0,10,0'; $ic.VerticalAlignment = 'Center'
            $tx = New-Object System.Windows.Controls.StackPanel; $tx.VerticalAlignment = 'Center'
            $nom = New-Texte $(if ($e.Description -and $e.Description -ne $e.Nom -and $e.Type -ne 'Appli') { "$($e.Nom)  ($($e.Description))" } else { $e.Nom }) $Script:C.Texte 13; $nom.FontWeight = 'SemiBold'
            [void]$tx.Children.Add($nom)
            [void]$tx.Children.Add((New-Texte $(if ($e.Editeur) { $e.Editeur } else { $e.Commande }) $Script:C.Discret 12 '0,2,0,0'))
            if ($e.Impact) {
                $coul = if ($e.Impact -gt 3000) { $Script:C.Rouge } elseif ($e.Impact -gt 1000) { $Script:C.Orange } else { $Script:C.Vert }
                $pi = New-Pastille ("Ralentit le démarrage : {0:N1} s" -f ($e.Impact / 1000)) $coul; $pi.Margin = '0,6,0,0'; [void]$tx.Children.Add($pi)
            }
            $carte.ToolTip = [string]$e.Commande
            Add-Cellule $gr $cb 0; Add-Cellule $gr $ic 1; Add-Cellule $gr $tx 2
            $carte.Child = $gr
            Add-Ligne $Page $carte "$($e.Nom) $($e.Description) $($e.Editeur) $($e.Commande)" 'S' $grp.Name
        }
    }
    if (-not $n) { [void]$Page.Liste.Children.Add((New-Texte 'Rien ne se lance avec Windows en dehors de Windows lui-même.' $Script:C.Vert 12.5)) }
    Update-Filtre $Page
}
function Start-LectureDemarrage($Page) {
    $Page.Liste.Children.Clear(); [void]$Page.Liste.Children.Add((New-Texte 'Lecture…' $Script:C.Discret 12.5))
    $Script:PageDemarrage = $Page
    [void](Start-TacheFond $Script:CodeLectureDemarrage { param($o) Show-Demarrage $Script:PageDemarrage $o })
}

# ===== Mesures avant / après =====
$Script:FichierMesures = Join-Path $Script:Dossier 'mesures.json'
$Script:CodeMesure = {
    $m = [ordered]@{ Date = (Get-Date -Format 'yyyy-MM-dd HH:mm') }
    try {
        $b = @(Get-WinEvent -FilterHashtable @{ LogName = 'Microsoft-Windows-Diagnostics-Performance/Operational'; Id = 100 } -MaxEvents 1 -ErrorAction Stop)[0]
        $x = [xml]$b.ToXml(); foreach ($n in $x.Event.EventData.Data) { if ($n.Name -eq 'BootTime') { $m.Demarrage = [Math]::Round([int]$n.'#text' / 1000, 1) }; if ($n.Name -eq 'MainPathBootTime') { $m.DemarrageBureau = [Math]::Round([int]$n.'#text' / 1000, 1) } }
        $m.DateDemarrage = $b.TimeCreated.ToString('dd/MM HH:mm')
    } catch { }
    $os = Get-CimInstance -ClassName Win32_OperatingSystem
    $m.MemoireUtilisee = [Math]::Round(($os.TotalVisibleMemorySize - $os.FreePhysicalMemory) / 1MB, 2)
    $m.Processus = @(Get-Process).Count
    $m.Services = @(Get-Service | Where-Object { $_.Status -eq 'Running' }).Count
    # Temps processeur passé en DPC et interruptions (latence), moyenne sur 10 secondes.
    $dpc = 0.0; $int = 0.0; $n = 0
    for ($i = 0; $i -lt 10; $i++) {
        try { $c = Get-CimInstance -ClassName Win32_PerfFormattedData_PerfOS_Processor -Filter "Name='_Total'"; $dpc += [double]$c.PercentDPCTime; $int += [double]$c.PercentInterruptTime; $n++ } catch { }
        Start-Sleep -Seconds 1
    }
    if ($n) { $m.Dpc = [Math]::Round($dpc / $n, 2); $m.Interruptions = [Math]::Round($int / $n, 2) }
    $m.CpuRepos = [Math]::Round((Get-CimInstance -ClassName Win32_Processor | Measure-Object LoadPercentage -Average).Average, 0)
    [pscustomobject]$m
}
function Get-Mesures { try { if (Test-Path -LiteralPath $Script:FichierMesures) { return @(Get-Content -LiteralPath $Script:FichierMesures -Raw -Encoding UTF8 | ConvertFrom-Json) } } catch { }; return @() }
function Show-Mesures {
    $z = $Script:ZoneMesures; if (-not $z) { return }
    $z.Children.Clear()
    $l = @(Get-Mesures)
    if (-not $l.Count) { [void]$z.Children.Add((New-Texte 'Aucune mesure pour l''instant. Fais-en une maintenant (avant tes réglages), puis une autre après un redémarrage.' $Script:C.Discret 12.5)); return }
    $cols = @(@('Etiquette', 'Mesure'), @('Date', 'Date'), @('Demarrage', 'Démarrage (s)'), @('DemarrageBureau', 'Jusqu''au Bureau (s)'), @('MemoireUtilisee', 'Mémoire utilisée (Go)'), @('Processus', 'Processus'), @('Services', 'Services actifs'), @('Dpc', 'DPC (%)'), @('Interruptions', 'Interruptions (%)'), @('CpuRepos', 'Processeur au repos (%)'))
    $g = New-Object System.Windows.Controls.Grid
    foreach ($c in $cols) { $cd = New-Object System.Windows.Controls.ColumnDefinition; $cd.Width = 'Auto'; [void]$g.ColumnDefinitions.Add($cd) }
    for ($r = 0; $r -le $l.Count; $r++) { $rd = New-Object System.Windows.Controls.RowDefinition; $rd.Height = 'Auto'; [void]$g.RowDefinitions.Add($rd) }
    $premier = $l[0]
    for ($ci = 0; $ci -lt $cols.Count; $ci++) {
        $t = New-Texte $cols[$ci][1] $Script:C.Discret 12; $t.Margin = '0,0,18,6'; $t.FontWeight = 'SemiBold'
        [System.Windows.Controls.Grid]::SetColumn($t, $ci); [System.Windows.Controls.Grid]::SetRow($t, 0); [void]$g.Children.Add($t)
        for ($ri = 0; $ri -lt $l.Count; $ri++) {
            $v = $l[$ri].($cols[$ci][0]); $txt = if ($null -ne $v) { [string]$v } else { '—' }
            $coul = $Script:C.Sous
            if ($ri -gt 0 -and $ci -ge 2 -and $null -ne $v -and $null -ne $premier.($cols[$ci][0])) {
                $d = [double]$v - [double]$premier.($cols[$ci][0])
                if ($d -lt 0) { $coul = $Script:C.Vert; $txt += '  ▼' } elseif ($d -gt 0) { $coul = $Script:C.Orange; $txt += '  ▲' }
            }
            $t = New-Texte $txt $coul 12.5; $t.Margin = '0,0,18,4'
            [System.Windows.Controls.Grid]::SetColumn($t, $ci); [System.Windows.Controls.Grid]::SetRow($t, $ri + 1); [void]$g.Children.Add($t)
        }
    }
    $sv = New-Object System.Windows.Controls.ScrollViewer; $sv.HorizontalScrollBarVisibility = 'Auto'; $sv.VerticalScrollBarVisibility = 'Disabled'; $sv.Content = $g
    [void]$z.Children.Add($sv)
    [void]$z.Children.Add((New-Texte '▼ vert = mieux que la première mesure, ▲ orange = moins bien. Le démarrage est celui du dernier allumage du PC : redémarre entre deux mesures.' $Script:C.Discret 12 '0,8,0,0'))
}
function Start-Mesure {
    $etiquette = ([string]$Script:EtiquetteMesure.Text).Trim(); if (-not $etiquette) { $etiquette = "Mesure $(@(Get-Mesures).Count + 1)" }
    $Script:EtiquetteEnCours = $etiquette
    $Script:BoutonMesure.IsEnabled = $false; $Script:BoutonMesure.Content = 'Mesure en cours (10 s)…'
    [void](Start-TacheFond $Script:CodeMesure {
        param($o)
        $Script:BoutonMesure.IsEnabled = $true; $Script:BoutonMesure.Content = 'Mesurer maintenant'
        $m = @($o | Where-Object { $_ -isnot [string] })[0]
        if (-not $m) { Write-Journal "Mesure impossible : $(@($o) -join ' ')" 'Erreur'; return }
        $m | Add-Member -NotePropertyName Etiquette -NotePropertyValue $Script:EtiquetteEnCours -Force
        $l = @(Get-Mesures) + @($m)
        try { ConvertTo-Json -InputObject $l -Depth 3 | Set-Content -LiteralPath $Script:FichierMesures -Encoding UTF8 } catch { }
        Show-Mesures
        Write-Journal "Mesure « $($Script:EtiquetteEnCours) » enregistrée." 'OK'
    })
}

# ===== Mise à jour de l'outil depuis GitHub =====
# Le dépôt se règle dans depot-github.txt, à côté du script (par exemple : ireptorr/Tweakium).
$Script:FichierDepot = Join-Path $Script:Racine 'depot-github.txt'
function Get-DepotGitHub {
    # depot-github.txt : à côté du script (version dossier, ou intégré au .exe), sinon dans ProgramData\Tweakium.
    if ($Script:Integre) { $d = [string](Get-TexteInterne 'depot-github.txt'); if ($d.Trim() -match '^[\w.-]+/[\w.-]+$') { return $d.Trim() } }
    foreach ($f in @($Script:FichierDepot, (Join-Path $Script:Dossier 'depot-github.txt'))) {
        try { if (Test-Path -LiteralPath $f) { $d = (Get-Content -LiteralPath $f -Raw).Trim(); if ($d -match '^[\w.-]+/[\w.-]+$') { return $d } } } catch { }
    }
    return $null
}
$Script:CodeMiseAJour = {
    param($Depot)
    try {
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
        $r = Invoke-RestMethod -UseBasicParsing -Uri "https://api.github.com/repos/$Depot/releases/latest" -Headers @{ 'User-Agent' = 'Tweakium' } -TimeoutSec 15
        # Version .exe : on prend l'exécutable publié ; version dossier : le .zip.
        $zip = @($r.assets | Where-Object { $_.name -like $(if ($env:TWEAKIUM_EXE) { '*.exe' } else { '*.zip' }) } | Select-Object -First 1)
        @{ Version = ([string]$r.tag_name).TrimStart('v', 'V'); Page = [string]$r.html_url; Zip = $(if ($zip.Count) { [string]$zip[0].browser_download_url } else { '' }); Notes = [string]$r.body }
    } catch { "ERREUR : $($_.Exception.Message)" }
}
function Test-VersionPlusRecente([string]$A, [string]$B) { try { return ([version]($A + '.0') -gt [version]($B + '.0')) } catch { return $false } }
$Script:MiseAJour = $null
function Start-VerifMiseAJour([switch]$Silencieux) {
    $depot = Get-DepotGitHub
    if (-not $depot) { if (-not $Silencieux) { Write-Journal 'Mises à jour : aucun dépôt GitHub réglé (fichier depot-github.txt à côté du script).' 'Attention' }; return }
    $Script:VerifSilencieuse = [bool]$Silencieux
    [void](Start-TacheFond $Script:CodeMiseAJour {
        param($o)
        $r = @($o)[0]
        if ($r -isnot [hashtable]) { if (-not $Script:VerifSilencieuse) { Write-Journal "Mises à jour : $r" 'Erreur' }; return }
        if (Test-VersionPlusRecente $r.Version $Script:Version) {
            $Script:MiseAJour = $r
            Write-Journal "Nouvelle version de Tweakium disponible : $($r.Version) (tu as la $Script:Version). À propos > Mettre à jour." 'Attention'
            if ($Script:TexteMaj) { $Script:TexteMaj.Text = "Version $($r.Version) disponible (tu as la $Script:Version)." }
        } elseif (-not $Script:VerifSilencieuse) { Write-Journal "Tweakium est à jour ($Script:Version)." 'OK'; if ($Script:TexteMaj) { $Script:TexteMaj.Text = "À jour ($Script:Version)." } }
    } @($depot))
}
# Télécharge le .zip de la nouvelle version dans Téléchargements et ouvre le dossier : tu remplaces toi-même les fichiers.
function Start-MiseAJour {
    $m = $Script:MiseAJour
    if (-not $m) { Start-VerifMiseAJour; return }
    if (-not $m.Zip -or $m.Zip -notmatch '^https://(github\.com|objects\.githubusercontent\.com)/') { Open-Lien $m.Page; return }
    $code = "`$url = '$($m.Zip -replace "'", "''")'`r`n`$v = '$($m.Version -replace "'", "''")'`r`n`$exe = `$$($Script:ModeExe)`r`n" + @'
try {
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    $f = Join-Path (Join-Path $env:USERPROFILE 'Downloads') $(if ($exe) { "Tweakium-$v.exe" } else { "Tweakium-$v.zip" })
    Write-Host "Téléchargement de la version $v..." -ForegroundColor Cyan
    Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $f
    Write-Host "Fait : $f" -ForegroundColor Green
    if ($exe) { Write-Host 'Ferme Tweakium et remplace l''ancien Tweakium.exe par celui-ci (tes réglages faits sont gardés dans ProgramData).' }
    else { Write-Host 'Ferme Tweakium, décompresse ce fichier et remplace l''ancien dossier (tes réglages faits sont gardés dans ProgramData).' }
    Start-Process explorer.exe "/select,`"$f`""
} catch { Write-Host ('Erreur : ' + $_.Exception.Message) -ForegroundColor Red }
'@
    Start-FenetrePowerShell 'Mise à jour de Tweakium' $code -Toujours
}

# ----- Pages -----
[void](New-Page 'Après réinstallation' 'Après réinstallation' 'Tout remettre en place après un formatage, en une fois.' 'E895' $null {
    param($p)
    $e1 = New-CarteEtape 'E8B7' $Script:C.Bleu 'Ta sauvegarde' 'Celle faite avec la page Réinstallation (dossier « Sauvegarde-PC-… » sur un autre disque).'
    if (-not $Script:DossierApres) { $Script:DossierApres = Find-DossierSauvegarde }
    $Script:TexteApres = New-Texte '' $Script:C.Sous 12.5 '0,0,0,8'
    [void]$e1.Corps.Children.Add($Script:TexteApres); Update-TexteApres
    Add-Boutons $e1.Corps @((New-Bouton 'Choisir le dossier' { Select-DossierSauvegarde } $null $null 'E8DA'))
    [void]$p.Liste.Children.Add($e1.Carte)
    $e2 = New-CarteEtape 'E73E' $Script:C.Vert 'Ce qu''il faut remettre' 'Les fichiers et les applis passent dans une fenêtre à part ; le profil coche tes réglages ici, puis tu cliques « Appliquer ».'
    foreach ($k in $Script:EtapesApres.Keys) {
        $cb = New-Object System.Windows.Controls.CheckBox; $cb.Content = New-Texte $Script:EtapesApres[$k][0] $Script:C.Sous 12.5; $cb.IsChecked = $Script:EtapesApres[$k][1]; $cb.Margin = '0,3'; $cb.HorizontalAlignment = 'Left'
        $Script:CasesApres[$k] = $cb; [void]$e2.Corps.Children.Add($cb)
    }
    Add-Boutons $e2.Corps @((New-Bouton 'Tout remettre' { Start-AssistantApres } $null 'BoutonAccent' 'E768'), (New-Bouton 'Redémarrer le PC' { if ([System.Windows.MessageBox]::Show('Redémarrer maintenant ?', 'Tweakium', 'YesNo', 'Question') -eq 'Yes') { Restart-Computer -Force } } $null $null 'E777'))
    [void]$p.Liste.Children.Add($e2.Carte)
    $e3 = New-CarteEtape 'E74E' '#C08CFF' 'Ton profil' 'Tous tes choix dans un fichier : réglages cochés ou faits, scripts, logiciels, entrées masquées du clic droit et réponses aux questions. Il est aussi enregistré automatiquement dans chaque sauvegarde.'
    Add-Boutons $e3.Corps @((New-Bouton 'Enregistrer mon profil' { Export-ProfilComplet } $null $null 'E74E'), (New-Bouton 'Charger un profil' { Import-ProfilComplet $null } $null $null 'E8E5'))
    [void]$p.Liste.Children.Add($e3.Carte)
})

[void](New-Page 'Démarrage' 'Démarrage' 'Ce qui se lance avec Windows. Moins il y en a, plus le PC démarre vite.' 'E7E8' $null {
    param($p)
    Start-LectureDemarrage $p
    $p.SansCompteur = $true
    foreach ($b in @((New-Bouton 'Relire' { Start-LectureDemarrage $Script:Pages['Démarrage'] } $null $null 'E721'), (New-Bouton 'Gestionnaire des tâches' { Start-Process 'taskmgr.exe' -ArgumentList '/0 /startup' } $null $null 'E8A7'))) { $b.Margin = '0,0,8,0'; [void]$p.Boutons.Children.Add($b) }
    $p.Barre.Visibility = 'Visible'
} -Recherche)

[void](New-Page 'Mesures' 'Mesures' 'Ce que tes réglages changent vraiment : démarrage, mémoire, latence.' 'E9D9' $null {
    param($p)
    $c = New-CarteEtape 'E9D9' $Script:C.Bleu 'Prendre une mesure' 'Fais une mesure avant tes réglages, puis une après un redémarrage. Ferme tes jeux et logiciels lourds pendant la mesure.'
    $ligne = New-Object System.Windows.Controls.WrapPanel
    $Script:EtiquetteMesure = New-Object System.Windows.Controls.TextBox; $Script:EtiquetteMesure.Style = $Script:Fenetre.FindResource('Recherche'); $Script:EtiquetteMesure.Tag = 'Nom (ex. : avant, après jeu)'; $Script:EtiquetteMesure.Width = 240; $Script:EtiquetteMesure.Height = 34; $Script:EtiquetteMesure.Margin = '0,0,8,8'
    [void]$ligne.Children.Add($Script:EtiquetteMesure)
    $Script:BoutonMesure = New-Bouton 'Mesurer maintenant' { Start-Mesure } $null 'BoutonAccent' 'E9D9'
    $Script:BoutonMesure.Margin = '0,0,8,8'
    [void]$ligne.Children.Add($Script:BoutonMesure)
    $eff = New-Bouton 'Effacer les mesures' { if ([System.Windows.MessageBox]::Show('Effacer toutes les mesures ?', 'Tweakium', 'YesNo', 'Question') -eq 'Yes') { Remove-Item -LiteralPath $Script:FichierMesures -ErrorAction SilentlyContinue; Show-Mesures } } $null $null 'E74D'
    $eff.Margin = '0,0,8,8'; [void]$ligne.Children.Add($eff)
    [void]$c.Corps.Children.Add($ligne)
    [void]$p.Liste.Children.Add($c.Carte)
    $c2 = New-CarteEtape 'E8A5' $Script:C.Vert 'Résultats' ''
    $Script:ZoneMesures = New-Object System.Windows.Controls.StackPanel
    [void]$c2.Corps.Children.Add($Script:ZoneMesures)
    [void]$p.Liste.Children.Add($c2.Carte)
    Show-Mesures
})

# ===== Page Pilotes : seulement les pilotes utiles, sans les surcouches des constructeurs =====
# Inventaire lu en arrière-plan (Win32_PnPSignedDriver prend quelques secondes).
$Script:CodeInventairePilotes = {
    $classes = @{ Display = 'Carte graphique'; Net = 'Réseau'; MEDIA = 'Son'; Bluetooth = 'Bluetooth'; System = 'Carte mère et chipset'; HDC = 'Stockage'; SCSIAdapter = 'Stockage' }
    $vus = @{}
    $res = New-Object System.Collections.ArrayList
    foreach ($d in @(Get-CimInstance -ClassName Win32_PnPSignedDriver -ErrorAction SilentlyContinue)) {
        $cl = [string]$d.DeviceClass
        if (-not $classes.ContainsKey($cl) -or -not $d.DeviceName) { continue }
        $four = [string]$d.DriverProviderName
        # Pilotes génériques de Microsoft : utiles seulement à signaler pour la carte graphique et le stockage.
        if ($four -match '^Microsoft' -and @('Display', 'HDC', 'SCSIAdapter') -notcontains $cl) { continue }
        if ([string]$d.DeviceName -match 'WAN Miniport|Virtual|Hyper-V|Kernel Debug|Teredo|ISATAP|Bluetooth Device \(Personal|RFCOMM') { continue }
        $cle = "$($d.DeviceName)|$($d.DriverVersion)"
        if ($vus.ContainsKey($cle)) { continue }
        $vus[$cle] = $true
        $date = ''; try { if ($d.DriverDate) { $date = ([datetime]$d.DriverDate).ToString('dd/MM/yyyy') } } catch { }
        [void]$res.Add(@{ Classe = $classes[$cl]; Nom = [string]$d.DeviceName; Fournisseur = $four; Version = [string]$d.DriverVersion; Date = $date; Ids = [string]$d.HardWareID })
    }
    return $res.ToArray()
}
# Recherche des pilotes chez Windows Update (pilotes signés par Microsoft, sans logiciel en plus).
$Script:CodeRecherchePilotesWU = {
    try {
        $s = New-Object -ComObject Microsoft.Update.Session
        $se = $s.CreateUpdateSearcher(); $se.ServerSelection = 2
        $r = $se.Search("IsInstalled=0 and Type='Driver' and IsHidden=0")
        $l = New-Object System.Collections.ArrayList
        foreach ($u in $r.Updates) {
            $date = ''; try { $date = ([datetime]$u.DriverVerDate).ToString('dd/MM/yyyy') } catch { }
            [void]$l.Add(@{ Id = [string]$u.Identity.UpdateID; Titre = [string]$u.Title; Classe = [string]$u.DriverClass; Modele = [string]$u.DriverModel; Fournisseur = [string]$u.DriverProvider; Date = $date; Taille = [long]$u.MaxDownloadSize; Eula = [bool]$u.EulaAccepted })
        }
        return $l.ToArray()
    } catch { return "ERREUR : $($_.Exception.Message)" }
}
# Tout ce qui n'est pas un pilote : logiciels de son « améliorés », centres de contrôle, RGB, utilitaires…
$Script:MotifSurcouche = 'Nahimic|A-Volute|Sonic ?(Studio|Radar)|\bMSI\b|Micro-Star|Dragon ?Center|Mystic ?Light|Killer|Rivet|SmartByte|Armoury|\bROG\b|\bAura\b|RGB|Gigabyte|App Center|Dolby|\bDTS\b|Waves|MaxxAudio|Audio Console|Control Cent|Utility|Software Component|SoftwareComponent|Extension|Lenovo Vantage|MyASUS|Dell (Optimizer|Command)|HP (Smart|Command)'
function Test-Surcouche($U) { return (($U.Classe -match '^(SoftwareComponent|Extension)$') -or ("$($U.Titre) $($U.Modele) $($U.Fournisseur)" -match $Script:MotifSurcouche)) }

$Script:TachePilotes = $null
function Start-TacheFond([scriptblock]$Code, [scriptblock]$Fin, [object[]]$Arguments = @()) {
    $ps = [PowerShell]::Create(); [void]$ps.AddScript($Code)
    foreach ($a in $Arguments) { [void]$ps.AddArgument($a) }
    $t = @{ PS = $ps; Async = $ps.BeginInvoke(); Fin = $Fin; Minuteur = (New-Object System.Windows.Threading.DispatcherTimer) }
    $t.Minuteur.Interval = [TimeSpan]::FromMilliseconds(250)
    $t.Minuteur.Tag = $t
    $t.Minuteur.Add_Tick({
        $x = $this.Tag
        if (-not $x.Async.IsCompleted) { return }
        $this.Stop()
        $res = $null
        try { $res = @($x.PS.EndInvoke($x.Async)) } catch { $res = @("ERREUR : $($_.Exception.Message)") }
        try { $x.PS.Dispose() } catch { }
        $o = @($res | ForEach-Object { $b = $_.PSObject.BaseObject; if ($b -is [hashtable] -or $b -is [string]) { $b } else { $_ } })
        try { & $x.Fin $o } catch { Write-Journal "Erreur : $($_.Exception.Message) (ligne $($_.InvocationInfo.ScriptLineNumber))" 'Erreur' }
    })
    $t.Minuteur.Start()
    return $t
}

function Show-InventairePilotes($Liste) {
    $z = $Script:ZoneInventaire; $z.Children.Clear()
    $parClasse = [ordered]@{}
    foreach ($d in @($Liste | Where-Object { $_ -is [hashtable] } | Sort-Object { $_.Classe }, { $_.Nom })) {
        if (-not $parClasse.Contains($d.Classe)) { $parClasse[$d.Classe] = New-Object System.Collections.ArrayList }
        [void]$parClasse[$d.Classe].Add($d)
    }
    if (-not $parClasse.Count) { [void]$z.Children.Add((New-Texte 'Aucun pilote lu.' $Script:C.Discret 12.5)); return }
    foreach ($cl in $parClasse.Keys) {
        [void]$z.Children.Add((New-Texte $cl $Script:C.Texte 12.5 '0,8,0,2'))
        foreach ($d in $parClasse[$cl]) {
            $g = New-Grille @('*', 'Auto')
            $n = New-Texte $d.Nom $Script:C.Sous 12.5; $n.TextTrimming = 'CharacterEllipsis'; $n.TextWrapping = 'NoWrap'; $n.ToolTip = "$($d.Nom)`nFournisseur : $($d.Fournisseur)`n$($d.Ids)"
            $v = New-Texte "$($d.Version)  ·  $($d.Date)" $Script:C.Discret 12; $v.Margin = '12,0,0,0'
            if ($d.Classe -eq 'Carte graphique' -and $d.Fournisseur -match '^Microsoft') { $v.Text = 'Pilote de base de Windows : installe le vrai pilote ci-dessous'; $v.Foreground = Get-Couleur $Script:C.Orange }
            Add-Cellule $g $n 0; Add-Cellule $g $v 1
            [void]$z.Children.Add($g)
        }
    }
}

$Script:CasesPilotesWU = @{}
function Show-PilotesWU($Res) {
    $z = $Script:ZonePilotesWU; $z.Children.Clear(); $Script:CasesPilotesWU = @{}
    $err = @($Res | Where-Object { $_ -is [string] })
    if ($err.Count) { [void]$z.Children.Add((New-Texte $err[0] $Script:C.Rouge 12.5)); return }
    $liste = @($Res | Where-Object { $_ -is [hashtable] })
    if (-not $liste.Count) {
        $msg = 'Windows Update ne propose aucun pilote plus récent : tout est à jour.'
        $pol = (Get-ItemProperty -LiteralPath 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' -Name ExcludeWUDriversInQualityUpdate -ErrorAction SilentlyContinue).ExcludeWUDriversInQualityUpdate
        if ($pol -eq 1) { $msg += ' (Les pilotes sont exclus de Windows Update par un réglage de la page Mises à jour : la liste peut être incomplète.)' }
        [void]$z.Children.Add((New-Texte $msg $Script:C.Vert 12.5)); return
    }
    $utiles = @($liste | Where-Object { -not (Test-Surcouche $_) })
    $surcouches = @($liste | Where-Object { Test-Surcouche $_ })
    foreach ($u in $utiles) {
        $cb = New-Object System.Windows.Controls.CheckBox; $cb.Margin = '0,3'; $cb.HorizontalAlignment = 'Left'
        $texte = "$($u.Titre)" + $(if ($u.Date) { "  ·  $($u.Date)" } else { '' }) + $(if ($u.Taille) { "  ·  $([Math]::Round($u.Taille / 1MB)) Mo" } else { '' })
        $cb.Content = New-Texte $texte $Script:C.Sous 12.5
        $cb.IsChecked = ($u.Classe -ne 'Firmware')
        if ($u.Classe -eq 'Firmware') { $cb.ToolTip = 'Mise à jour du micrologiciel (BIOS ou périphérique) : pas cochée d''avance, à faire seulement si tu sais pourquoi.' }
        $Script:CasesPilotesWU[$u.Id] = @{ Case = $cb; U = $u }
        [void]$z.Children.Add($cb)
    }
    if ($surcouches.Count) {
        [void]$z.Children.Add((New-Texte "Ignorés car ce ne sont pas des pilotes (logiciels en plus) : $(@($surcouches | ForEach-Object { $_.Titre }) -join ' ; ')" $Script:C.Discret 12 '0,8,0,0'))
    }
}
function Install-PilotesWU {
    $ids = @($Script:CasesPilotesWU.Keys | Where-Object { $Script:CasesPilotesWU[$_].Case.IsChecked })
    if (-not $ids.Count) { Write-Journal 'Coche au moins un pilote.' 'Attention'; return }
    if ([System.Windows.MessageBox]::Show("Installer $($ids.Count) pilote(s) depuis Windows Update ?`n`nUn point de restauration est créé d'abord.", 'Tweakium', 'YesNo', 'Question') -ne 'Yes') { return }
    if (-not $Script:Simulation) { [void](New-PointRestauration) }
    $code = "`$ids = @(" + (($ids | ForEach-Object { "'$_'" }) -join ',') + ")`r`n" + @'
try {
    $s = New-Object -ComObject Microsoft.Update.Session
    $se = $s.CreateUpdateSearcher(); $se.ServerSelection = 2
    Write-Host 'Recherche chez Windows Update...' -ForegroundColor Cyan
    $r = $se.Search("IsInstalled=0 and Type='Driver' and IsHidden=0")
    $col = New-Object -ComObject Microsoft.Update.UpdateColl
    foreach ($u in $r.Updates) {
        if ($ids -notcontains $u.Identity.UpdateID) { continue }
        if (-not $u.EulaAccepted) { Write-Host "Ignoré (licence à accepter dans Windows Update) : $($u.Title)" -ForegroundColor Yellow; continue }
        [void]$col.Add($u); Write-Host "  $($u.Title)"
    }
    if ($col.Count -eq 0) { throw 'Rien à installer.' }
    Write-Host 'Téléchargement...' -ForegroundColor Cyan
    $dl = $s.CreateUpdateDownloader(); $dl.Updates = $col; [void]$dl.Download()
    Write-Host 'Installation...' -ForegroundColor Cyan
    $in = $s.CreateUpdateInstaller(); $in.Updates = $col; $res = $in.Install()
    for ($i = 0; $i -lt $col.Count; $i++) {
        $c = $res.GetUpdateResult($i).ResultCode
        $t = @{ 2 = 'installé'; 3 = 'installé avec des erreurs'; 4 = 'ÉCHEC'; 5 = 'annulé' }[[int]$c]
        Write-Host ("  {0} : {1}" -f $col.Item($i).Title, $t) -ForegroundColor $(if ($c -eq 2) { 'Green' } else { 'Yellow' })
    }
    if ($res.RebootRequired) { Write-Host 'Redémarre le PC pour terminer.' -ForegroundColor Yellow }
} catch { Write-Host ('Erreur : ' + $_.Exception.Message) -ForegroundColor Red }
'@
    Start-FenetrePowerShell 'Pilotes Windows Update' $code
}

# ----- Carte graphique : dernier pilote officiel, sans Nvidia App ni GeForce Experience -----
function Get-CartesGraphiques {
    @(Get-CimInstance -ClassName Win32_VideoController -ErrorAction SilentlyContinue | ForEach-Object {
        $id = [regex]::Match([string]$_.PNPDeviceID, 'VEN_([0-9A-F]{4})&DEV_([0-9A-F]{4})')
        @{ Nom = [string]$_.Name; Version = [string]$_.DriverVersion; Ven = $id.Groups[1].Value; Dev = $id.Groups[2].Value }
    })
}
# Version Nvidia lisible : 32.0.15.6614 -> 566.14
function ConvertTo-VersionNvidia([string]$V) {
    $p = $V.Split('.')
    if ($p.Count -ne 4) { return $V }
    $c = ($p[2] + $p[3]).Substring(1)
    if ($c.Length -lt 5) { return $V }
    return $c.Substring(0, 3) + '.' + $c.Substring(3, 2)
}
# Demande à Nvidia le dernier pilote pour cette carte (même service que celui de son propre logiciel).
$Script:CodeNvidiaDernier = {
    param($Dev, $Studio, $Build)
    try {
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
        $q = '{"dIDa":["' + $Dev + '_10DE"],"osC":"10.0","osB":"' + $Build + '","is6":"1","lg":"1036","iLp":"0","prvMd":"0","gcV":"3.28.0.417","gIsB":"1","dch":"1","upCRD":"' + $(if ($Studio) { '1' } else { '0' }) + '","isCRD":"' + $(if ($Studio) { '1' } else { '0' }) + '"}'
        $url = 'https://gfwsl.geforce.com/nvidia_web_services/controller.gfeclientcontent.NG.php/com.nvidia.services.GFEClientContent_NG.getDispDrvrByDevid/' + [Uri]::EscapeDataString($q)
        $r = Invoke-RestMethod -UseBasicParsing -Uri $url -TimeoutSec 20
        $a = $r.DriverAttributes
        if (-not $a) { return 'ERREUR : réponse inattendue de Nvidia.' }
        $lien = [string]$a.DownloadURLAdmin; if (-not $lien) { $lien = [string]$a.DownloadURL }
        return @{ Version = [string]$a.Version; Date = [string]$a.ReleaseDateTime; Lien = $lien; Taille = [string]$a.DownloadSize }
    } catch { return "ERREUR : $($_.Exception.Message)" }
}
$Script:DernierNvidia = $null
function Start-RechercheNvidia {
    $gpu = @(Get-CartesGraphiques | Where-Object { $_.Ven -eq '10DE' }) | Select-Object -First 1
    if (-not $gpu) { $Script:TexteNvidia.Text = 'Aucune carte Nvidia détectée.'; return }
    $studio = ($Script:ChoixReinst['TypeNvidia'] -eq 'Studio')
    $Script:TexteNvidia.Text = "Recherche du dernier pilote $(if ($studio) { 'Studio' } else { 'Game Ready' })…"
    [void](Start-TacheFond $Script:CodeNvidiaDernier {
        param($o)
        $gpu = @(Get-CartesGraphiques | Where-Object { $_.Ven -eq '10DE' }) | Select-Object -First 1
        $inst = ConvertTo-VersionNvidia $gpu.Version
        $r = @($o)[0]
        if ($r -is [hashtable] -and $r.Version) {
            $Script:DernierNvidia = $r
            $etat = if ($r.Version -eq $inst) { 'tu es à jour.' } else { 'une mise à jour est disponible.' }
            $Script:TexteNvidia.Text = "$($gpu.Nom)`nInstallé : $inst   ·   Dernier : $($r.Version)" + $(if ($r.Date) { " ($($r.Date))" } else { '' }) + " : $etat"
        } else {
            $Script:DernierNvidia = $null
            $Script:TexteNvidia.Text = "$($gpu.Nom) (installé : $inst)`nLe service de Nvidia n'a pas répondu ($r). Télécharge le pilote sur nvidia.com puis utilise « J'ai déjà le fichier »."
        }
    } @($gpu.Dev, $studio, [string][Environment]::OSVersion.Version.Build))
}
function Get-FichierPiloteNvidia {
    $d = New-Object Microsoft.Win32.OpenFileDialog
    $d.Filter = 'Pilote Nvidia (*.exe)|*.exe'; $d.Title = 'Choisir le pilote Nvidia téléchargé sur nvidia.com'
    $d.InitialDirectory = Join-Path $env:USERPROFILE 'Downloads'
    if ($d.ShowDialog($Script:Fenetre)) { return $d.FileName }
    return $null
}
# Installation « pilote seul » : on garde le pilote, le panneau de configuration classique et, au choix,
# le son HDMI et PhysX. Tout le reste (Nvidia App, télémétrie, ShadowPlay, FrameView…) est retiré avant l'installation.
function Install-PiloteNvidia([string]$Fichier) {
    $url = ''
    if (-not $Fichier) {
        if (-not $Script:DernierNvidia -or -not $Script:DernierNvidia.Lien) { [System.Windows.MessageBox]::Show('Clique d''abord « Chercher la dernière version », ou utilise « J''ai déjà le fichier ».', 'Tweakium', 'OK', 'Information') | Out-Null; return }
        $url = $Script:DernierNvidia.Lien
        if ($url -notmatch '^https://[a-z0-9.-]*\.(nvidia\.com|geforce\.com)/') { [System.Windows.MessageBox]::Show("Adresse de téléchargement inattendue, refusée :`n$url", 'Tweakium', 'OK', 'Stop') | Out-Null; return }
    }
    $garder = @('Display.Driver', 'NVI2', 'NvCpl')
    if (Get-OptionUsb 'NvHdAudio') { $garder += 'HDAudio' }
    if (Get-OptionUsb 'NvPhysX') { $garder += 'PhysX' }
    $propre = Get-OptionUsb 'NvPropre'
    $msg = "Installer le pilote Nvidia en version allégée ?`n`nGardé : pilote, panneau de configuration NVIDIA" + $(if ($garder -contains 'HDAudio') { ', son HDMI' } else { '' }) + $(if ($garder -contains 'PhysX') { ', PhysX' } else { '' }) + ".`nRetiré : Nvidia App, GeForce Experience, télémétrie, ShadowPlay, FrameView et le reste.`n`nL'écran va clignoter pendant l'installation." + $(if ($propre) { "`n`nInstallation propre : les réglages du pilote reviennent à zéro." } else { '' })
    if ([System.Windows.MessageBox]::Show($msg, 'Tweakium : pilote Nvidia', 'YesNo', 'Question') -ne 'Yes') { return }
    if (-not $Script:Simulation) { [void](New-PointRestauration) }
    $q = { param($s) "'" + ([string]$s -replace "'", "''") + "'" }
    $code = "`$url = $(& $q $url)`r`n`$fichier = $(& $q $Fichier)`r`n`$garder = @(" + (($garder | ForEach-Object { "'$_'" }) -join ',') + ")`r`n`$propre = `$$propre`r`n" + @'
try {
    $ErrorActionPreference = 'Stop'
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    $dossier = Join-Path $env:SystemRoot 'Temp\Tweakium-Nvidia'
    Remove-Item -LiteralPath $dossier -Recurse -Force -ErrorAction SilentlyContinue
    New-Item -ItemType Directory -Path $dossier -Force | Out-Null
    if (-not $fichier) {
        $fichier = Join-Path $dossier 'pilote.exe'
        Write-Host "Téléchargement chez Nvidia : $url" -ForegroundColor Cyan
        $wc = New-Object Net.WebClient; $wc.DownloadFile($url, $fichier)
    }
    $sig = Get-AuthenticodeSignature -LiteralPath $fichier
    if ($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Subject -notmatch 'NVIDIA') { throw "Signature du fichier invalide ($($sig.Status)) : ce n'est pas un pilote Nvidia officiel. Arrêt." }
    Write-Host 'Signature Nvidia valide.' -ForegroundColor Green
    $7z = @("$env:ProgramFiles\7-Zip\7z.exe", "${env:ProgramFiles(x86)}\7-Zip\7z.exe") | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    if (-not $7z) {
        Write-Host '7-Zip est nécessaire pour ouvrir le paquet : installation via winget (source officielle)...' -ForegroundColor Cyan
        winget install --id 7zip.7zip -e --source winget --accept-package-agreements --accept-source-agreements | Out-Host
        $7z = "$env:ProgramFiles\7-Zip\7z.exe"
        if (-not (Test-Path -LiteralPath $7z)) { throw '7-Zip introuvable.' }
    }
    $ext = Join-Path $dossier 'paquet'
    Write-Host 'Extraction...' -ForegroundColor Cyan
    & $7z x $fichier "-o$ext" -y | Out-Null
    if (-not (Test-Path -LiteralPath "$ext\setup.exe")) { throw 'setup.exe introuvable dans le paquet.' }
    foreach ($d in @(Get-ChildItem -LiteralPath $ext -Directory)) {
        if ($garder -notcontains $d.Name) { Write-Host "  retiré : $($d.Name)"; Remove-Item -LiteralPath $d.FullName -Recurse -Force }
    }
    # setup.cfg ne doit plus réclamer les composants retirés.
    $cfg = "$ext\setup.cfg"
    if (Test-Path -LiteralPath $cfg) {
        $lignes = Get-Content -LiteralPath $cfg | Where-Object { $_ -notmatch 'EulaHtmlFile|FunctionalConsentFile|PrivacyPolicyFile' }
        Set-Content -LiteralPath $cfg -Value $lignes -Encoding UTF8
    }
    $args2 = '-s -noreboot -noeula' + $(if ($propre) { ' -clean' } else { '' })
    Write-Host 'Installation du pilote (l''écran va clignoter)...' -ForegroundColor Cyan
    $p = Start-Process -FilePath "$ext\setup.exe" -ArgumentList $args2 -Wait -PassThru
    Write-Host "Terminé (code $($p.ExitCode)). Redémarre le PC." -ForegroundColor Green
    Remove-Item -LiteralPath $dossier -Recurse -Force -ErrorAction SilentlyContinue
} catch { Write-Host ('Erreur : ' + $_.Exception.Message) -ForegroundColor Red }
'@
    Start-FenetrePowerShell 'Pilote Nvidia allégé' $code
}

# ----- Panneau de configuration NVIDIA « à l'ancienne » -----
$Script:AppNvcp = 'shell:AppsFolder\NVIDIACorp.NVIDIAControlPanel_56jybvy8sckqj!NVIDIACorp.NVIDIAControlPanel'
$Script:DossierNvcp = Join-Path $env:ProgramFiles 'NVIDIA Corporation\Control Panel Client'
function Get-CheminNvcp {
    $exe = Join-Path $Script:DossierNvcp 'nvcplui.exe'
    if (Test-Path -LiteralPath $exe) { return $exe }
    return $null
}
function Get-EtatNvcp {
    $pk = $null; try { $pk = Get-AppxPackage -Name 'NVIDIACorp.NVIDIAControlPanel' -ErrorAction SilentlyContinue | Select-Object -First 1 } catch { }
    return @{ Appli = $pk; Autonome = (Get-CheminNvcp); Menu = (Test-Path -LiteralPath 'Registry::HKEY_CLASSES_ROOT\DesktopBackground\Shell\TweakerNvidia') }
}
function Update-TexteNvcp {
    if (-not $Script:TexteNvcp) { return }
    $e = Get-EtatNvcp
    $l = @()
    $l += if ($e.Autonome) { 'Version classique installée (sans Store) : ' + $e.Autonome } elseif ($e.Appli) { 'Installé en version Store (' + $e.Appli.Version + ').' } else { 'Pas installé.' }
    $l += if ($e.Menu) { 'Présent dans le clic droit du Bureau.' } else { 'Absent du clic droit du Bureau.' }
    $Script:TexteNvcp.Text = $l -join "`n"
}
# Rend le panneau autonome : ses fichiers sont copiés hors du dossier des applis du Store et il se lance
# directement (nvcplui.exe), comme avant. Le pilote DCH fournit déjà tout ce dont il a besoin.
function Install-NvcpClassique {
    $code = "`$cible = '$($Script:DossierNvcp -replace "'", "''")'`r`n" + @'
try {
    $ErrorActionPreference = 'Stop'
    $pk = Get-AppxPackage -AllUsers -Name 'NVIDIACorp.NVIDIAControlPanel' | Sort-Object Version -Descending | Select-Object -First 1
    if (-not $pk) {
        Write-Host 'Le panneau n''est pas installé. Recherche dans le pilote déjà installé...' -ForegroundColor Cyan
        $paquet = Get-ChildItem -Path "$env:SystemRoot\System32\DriverStore\FileRepository" -Recurse -Include '*.appx', '*.msix', '*.appxbundle', '*.msixbundle' -ErrorAction SilentlyContinue |
            Where-Object { $_.FullName -match 'nv' -and $_.Name -match 'ControlPanel|NvCpl|NVCP' } | Select-Object -First 1
        if (-not $paquet) { throw 'Aucun panneau Nvidia trouvé. Installe le pilote avec « Pilote allégé » (il contient le panneau), puis recommence.' }
        Write-Host "Installation depuis $($paquet.FullName)" -ForegroundColor Cyan
        Add-AppxPackage -Path $paquet.FullName
        $pk = Get-AppxPackage -Name 'NVIDIACorp.NVIDIAControlPanel' | Select-Object -First 1
    }
    $src = $pk.InstallLocation
    if (-not (Test-Path -LiteralPath (Join-Path $src 'nvcplui.exe'))) { throw "nvcplui.exe introuvable dans $src" }
    New-Item -ItemType Directory -Path $cible -Force | Out-Null
    Write-Host "Copie de $src vers $cible" -ForegroundColor Cyan
    Copy-Item -Path (Join-Path $src '*') -Destination $cible -Recurse -Force
    $exe = Join-Path $cible 'nvcplui.exe'
    $sig = Get-AuthenticodeSignature -LiteralPath $exe
    if ($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Subject -notmatch 'NVIDIA') { throw "Signature de nvcplui.exe invalide ($($sig.Status))." }
    $ws = New-Object -ComObject WScript.Shell
    $lnk = $ws.CreateShortcut("$env:ProgramData\Microsoft\Windows\Start Menu\Programs\Panneau de configuration NVIDIA.lnk")
    $lnk.TargetPath = $exe; $lnk.IconLocation = "$exe,0"; $lnk.Save()
    Write-Host 'Fait : le panneau classique se lance depuis le menu Démarrer (« Panneau de configuration NVIDIA »).' -ForegroundColor Green
} catch { Write-Host ('Erreur : ' + $_.Exception.Message) -ForegroundColor Red }
'@
    Start-FenetrePowerShell 'Panneau de configuration NVIDIA classique' $code
}
function Set-MenuNvcp([bool]$Oui) {
    $cle = 'HKLM:\SOFTWARE\Classes\DesktopBackground\Shell\TweakerNvidia'
    if ($Script:Simulation) { Write-Journal "(simulation) Clic droit du Bureau « Panneau de configuration NVIDIA » : $(if ($Oui) { 'ajout' } else { 'retrait' }) non fait." 'Attention'; return }
    if ($Oui) {
        $exe = Get-CheminNvcp
        $commande = if ($exe) { "`"$exe`"" } else { "explorer.exe $Script:AppNvcp" }
        New-Item -Path "$cle\command" -Force | Out-Null
        Set-ItemProperty -LiteralPath $cle -Name 'MUIVerb' -Value 'Panneau de configuration NVIDIA'
        Set-ItemProperty -LiteralPath $cle -Name 'Position' -Value 'Bottom'
        if ($exe) { Set-ItemProperty -LiteralPath $cle -Name 'Icon' -Value "$exe,0" }
        Set-Item -LiteralPath "$cle\command" -Value $commande
        # Réglage officiel du panneau (Bureau > « Ajouter le menu contextuel du Bureau »).
        New-Item -Path 'HKCU:\Software\NVIDIA Corporation\Global\NvCplApi\Policies' -Force | Out-Null
        Set-ItemProperty -LiteralPath 'HKCU:\Software\NVIDIA Corporation\Global\NvCplApi\Policies' -Name 'ContextUIPolicy' -Value 2 -Type DWord
        Write-Journal 'Clic droit du Bureau : « Panneau de configuration NVIDIA » ajouté.' 'OK'
    } else {
        Remove-Item -LiteralPath $cle -Recurse -Force -ErrorAction SilentlyContinue
        Write-Journal 'Clic droit du Bureau : entrée Nvidia retirée.' 'OK'
    }
    Update-TexteNvcp
}

[void](New-Page 'Pilotes' 'Pilotes' 'Seulement les pilotes utiles, en dernière version. Pas de logiciel de marque en plus.' 'E964' $null {
    param($p)
    # Carte graphique
    $e1 = New-CarteEtape 'E7F4' $Script:C.Vert 'Carte graphique' 'Le pilote seul, sans Nvidia App, GeForce Experience ni Adrenalin complet.'
    $gpus = @(Get-CartesGraphiques)
    $aNvidia = [bool]@($gpus | Where-Object { $_.Ven -eq '10DE' }).Count
    $aAmd = [bool]@($gpus | Where-Object { $_.Ven -eq '1002' }).Count
    $aIntel = [bool]@($gpus | Where-Object { $_.Ven -eq '8086' }).Count
    foreach ($g in $gpus) { [void]$e1.Corps.Children.Add((New-Texte "$($g.Nom)  ·  pilote $($g.Version)" $Script:C.Sous 12.5 '0,0,0,4')) }
    if ($aNvidia -or $Script:ToutAfficher) {
        [void]$e1.Corps.Children.Add((New-Texte 'Nvidia : type de pilote' $Script:C.Texte 12.5 '0,8,0,0'))
        [void]$e1.Corps.Children.Add((New-Puces 'TypeNvidia' @(@('GameReady', 'Game Ready', 'Pour les jeux : sort le jour des nouveaux jeux.'), @('Studio', 'Studio', 'Pour la création (montage, 3D, stream) : sort moins souvent, testé plus longtemps.')) 'GameReady'))
        $Script:ApresPuce['TypeNvidia'] = { Start-RechercheNvidia }
        [void]$e1.Corps.Children.Add((New-OptionUsb 'NvHdAudio' 'Garder le son par HDMI / DisplayPort' $true 'Utile si ton écran ou ta télé a des haut-parleurs. Sinon, décoche.'))
        [void]$e1.Corps.Children.Add((New-OptionUsb 'NvPhysX' 'Garder PhysX (quelques anciens jeux)' $true))
        [void]$e1.Corps.Children.Add((New-OptionUsb 'NvPropre' 'Installation propre (remet les réglages du pilote à zéro)' $false))
        $Script:TexteNvidia = New-Texte '' $Script:C.Sous 12.5 '0,8,0,8'
        [void]$e1.Corps.Children.Add($Script:TexteNvidia)
        Add-Boutons $e1.Corps @(
            (New-Bouton 'Chercher la dernière version' { Start-RechercheNvidia } $null $null 'E721'),
            (New-Bouton 'Installer le pilote allégé' { Install-PiloteNvidia $null } $null 'BoutonAccent' 'E896'),
            (New-Bouton 'J''ai déjà le fichier' { $f = Get-FichierPiloteNvidia; if ($f) { Install-PiloteNvidia $f } } $null $null 'E8E5'),
            (New-Bouton 'Site Nvidia' { Open-Lien 'https://www.nvidia.com/fr-fr/drivers/' } $null $null 'E8A7'))
        Start-RechercheNvidia
    }
    if ($aAmd -or $Script:ToutAfficher) {
        [void]$e1.Corps.Children.Add((New-Texte 'AMD : type de pilote' $Script:C.Texte 12.5 '0,8,0,0'))
        [void]$e1.Corps.Children.Add((New-Puces 'TypeAmd' @(@('Recent', 'Adrenalin récent', 'Le plus récent (optionnel), avec les derniers correctifs de jeux.'), @('WHQL', 'Recommandé (WHQL)', 'Version certifiée par Microsoft, plus stable.')) 'WHQL'))
        [void]$e1.Corps.Children.Add((New-Texte 'AMD ne permet pas de télécharger le pilote automatiquement. Sur la page d''AMD, prends la version choisie ci-dessus, puis dans l''installateur choisis « Pilote uniquement » (Driver Only) : tu as le pilote sans le logiciel Adrenalin. Windows Update (plus bas) propose aussi le pilote AMD seul, parfois un peu plus ancien.' $Script:C.Discret 12 '0,0,0,8'))
        Add-Boutons $e1.Corps @((New-Bouton 'Page des pilotes AMD' { Open-Lien 'https://www.amd.com/fr/support/download/drivers.html' } $null $null 'E8A7'))
    }
    if ($aIntel -and -not $aNvidia -and -not $aAmd) { [void]$e1.Corps.Children.Add((New-Texte 'Graphismes Intel : le pilote arrive par Windows Update (plus bas).' $Script:C.Discret 12 '0,4,0,0')) }
    [void]$p.Liste.Children.Add($e1.Carte)

    # Panneau Nvidia classique
    if ($aNvidia -or $Script:ToutAfficher) {
        $e2 = New-CarteEtape 'E713' $Script:C.Vert 'Panneau de configuration NVIDIA classique' 'Le vrai panneau d''avant, sans passer par le Microsoft Store ni par la Nvidia App, avec son entrée dans le clic droit du Bureau.'
        $Script:TexteNvcp = New-Texte '' $Script:C.Sous 12.5 '0,0,0,8'
        [void]$e2.Corps.Children.Add($Script:TexteNvcp)
        Update-TexteNvcp
        Add-Boutons $e2.Corps @(
            (New-Bouton 'Installer la version classique' { Install-NvcpClassique } $null 'BoutonAccent' 'E896'),
            (New-Bouton 'Ajouter au clic droit du Bureau' { Set-MenuNvcp $true } $null $null 'E710'),
            (New-Bouton 'Retirer du clic droit' { Set-MenuNvcp $false } $null $null 'E738'),
            (New-Bouton 'Ouvrir le panneau' { $exe = Get-CheminNvcp; if ($exe) { Start-Process $exe } else { Start-Process 'explorer.exe' -ArgumentList $Script:AppNvcp } } $null $null 'E8A7'))
        [void]$p.Liste.Children.Add($e2.Carte)
    }

    # Pilotes Windows Update
    $e3 = New-CarteEtape 'E895' $Script:C.Bleu 'Autres pilotes (chipset, réseau, Wi-Fi, son, Bluetooth, stockage)' 'Pris chez Windows Update : pilotes officiels des fabricants (Intel, AMD, Realtek…), signés par Microsoft. Les logiciels en plus (Nahimic, MSI Center, Killer, RGB…) sont écartés.'
    $Script:ZonePilotesWU = New-Object System.Windows.Controls.StackPanel
    [void]$Script:ZonePilotesWU.Children.Add((New-Texte 'Clique « Chercher » (une à deux minutes).' $Script:C.Discret 12.5))
    [void]$e3.Corps.Children.Add($Script:ZonePilotesWU)
    Add-Boutons $e3.Corps @(
        (New-Bouton 'Chercher' { $Script:ZonePilotesWU.Children.Clear(); [void]$Script:ZonePilotesWU.Children.Add((New-Texte 'Recherche chez Windows Update…' $Script:C.Discret 12.5)); [void](Start-TacheFond $Script:CodeRecherchePilotesWU { param($o) Show-PilotesWU $o }) } $null $null 'E721'),
        (New-Bouton 'Installer la sélection' { Install-PilotesWU } $null 'BoutonAccent' 'E896'))
    [void]$p.Liste.Children.Add($e3.Carte)

    # Inventaire
    $e4 = New-CarteEtape 'E950' $Script:C.Sous 'Pilotes installés' 'Version et date des pilotes de tes composants (sans les pilotes génériques de Windows).'
    $Script:ZoneInventaire = New-Object System.Windows.Controls.StackPanel
    [void]$Script:ZoneInventaire.Children.Add((New-Texte 'Lecture…' $Script:C.Discret 12.5))
    [void]$e4.Corps.Children.Add($Script:ZoneInventaire)
    [void]$p.Liste.Children.Add($e4.Carte)
    [void](Start-TacheFond $Script:CodeInventairePilotes { param($o) Show-InventairePilotes $o })
})

# ===== Page Menu clic droit : voir tout ce que les applis y ajoutent, et masquer ce qu'on veut =====
# Trois sortes d'entrées : les commandes simples (registre « shell », masquées avec LegacyDisable),
# les extensions COM (« shellex », masquées en les mettant dans la liste « Blocked » de Windows)
# et les entrées des applis du Store / MSIX de Windows 11 (masquées de la même façon, par leur CLSID).
# 7-Zip et WinRAR ont en plus leurs propres options, réglées une par une dans leurs réglages.
# Rien n'est supprimé : chaque interrupteur remet l'entrée telle qu'elle était.
if (-not ('Tweakium.Texte' -as [type])) {
    try {
        Add-Type -Namespace Tweakium -Name Texte -MemberDefinition @'
[DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
private static extern int SHLoadIndirectString(string pszSource, System.Text.StringBuilder pszOutBuf, int cchOutBuf, IntPtr ppvReserved);
public static string Lire(string s) { var sb = new System.Text.StringBuilder(1024); return SHLoadIndirectString(s, sb, sb.Capacity, IntPtr.Zero) == 0 ? sb.ToString() : s; }
'@
    } catch { }
}
if (-not ('Tweakium.Icones' -as [type])) {
    try {
        Add-Type -Namespace Tweakium -Name Icones -MemberDefinition @'
[DllImport("shell32.dll", CharSet = CharSet.Unicode)]
public static extern int ExtractIconEx(string lpszFile, int nIconIndex, IntPtr[] phiconLarge, IntPtr[] phiconSmall, int nIcons);
[DllImport("user32.dll")]
public static extern bool DestroyIcon(IntPtr hIcon);
'@
    } catch { }
}
# Icône réelle d'une entrée (fichier .exe / .dll / .ico avec son numéro, ou image .png d'une appli du Store).
$Script:CacheIconesMenu = @{}
function Get-IconeMenu([string]$Src, [int]$Idx = 0) {
    if (-not $Src) { return $null }
    $k = "$Src|$Idx"
    if ($Script:CacheIconesMenu.ContainsKey($k)) { return $Script:CacheIconesMenu[$k] }
    $img = $null
    try {
        if ($Src -match '\.(png|jpg|jpeg|bmp)$' -and (Test-Path -LiteralPath $Src)) {
            $bi = New-Object System.Windows.Media.Imaging.BitmapImage
            $bi.BeginInit(); $bi.UriSource = New-Object System.Uri($Src); $bi.DecodePixelWidth = 32; $bi.CacheOption = 'OnLoad'; $bi.EndInit(); $bi.Freeze()
            $img = $bi
        } elseif ((Test-Path -LiteralPath $Src) -and ('Tweakium.Icones' -as [type])) {
            $grand = New-Object IntPtr[] 1; $petit = New-Object IntPtr[] 1
            $n = [Tweakium.Icones]::ExtractIconEx($Src, $Idx, $grand, $petit, 1)
            $h = if ($grand[0] -ne [IntPtr]::Zero) { $grand[0] } else { $petit[0] }
            if ($n -gt 0 -and $h -ne [IntPtr]::Zero) {
                $img = [System.Windows.Interop.Imaging]::CreateBitmapSourceFromHIcon($h, [System.Windows.Int32Rect]::Empty, [System.Windows.Media.Imaging.BitmapSizeOptions]::FromEmptyOptions())
                $img.Freeze()
            }
            foreach ($x in @($grand[0], $petit[0])) { if ($x -ne [IntPtr]::Zero) { [void][Tweakium.Icones]::DestroyIcon($x) } }
        }
    } catch { $img = $null }
    $Script:CacheIconesMenu[$k] = $img
    return $img
}
# Petite icône 16 px : la vraie si on la trouve, sinon un glyphe.
function New-IconeEntree($E, [string]$GlypheDefaut = 'E71D') {
    $img = if ($E) { Get-IconeMenu $E.IconeSrc ([int]$E.IconeIdx) } else { $null }
    if ($img) { $i = New-Object System.Windows.Controls.Image; $i.Source = $img; $i.Width = 16; $i.Height = 16; return $i }
    $g = New-Glyphe $GlypheDefaut 13 $Script:C.Sous; $g.Width = 16; $g.TextAlignment = 'Center'
    return $g
}

$Script:EmplacementsMenu = [ordered]@{
    '*' = 'Fichiers'; 'AllFilesystemObjects' = 'Fichiers et dossiers'; 'Directory' = 'Dossiers'; 'Folder' = 'Dossiers'
    'Directory\Background' = 'Fond d''un dossier'; 'DesktopBackground' = 'Fond du Bureau'; 'Drive' = 'Lecteurs'
    'LibraryFolder\background' = 'Bibliothèques'; 'SystemFileAssociations\image' = 'Images'; 'SystemFileAssociations\video' = 'Vidéos'; 'SystemFileAssociations\audio' = 'Musique'
}
$Script:CleBloquees = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked'
# Entrées de Windows qu'on déconseille de masquer.
$Script:MenuEssentiels = @('{09799AFB-AD67-11D1-ABCD-00C04FC30936}', '{7BA4C740-9E81-11CF-99D3-00AA004AE837}', '{D969A300-E7FF-11D0-A93B-00A0C90F2719}', '{F3D06E7C-1E45-4A26-847E-F9FCDEE59BE0}', '{3DAD6C5D-2167-4CAE-9914-F99E41C12CFA}')
$Script:FichierMenu = Join-Path $Script:Dossier 'menu-clic-droit.json'

# Options du menu de 7-Zip : bits de HKCU\Software\7-Zip\Options\ContextMenu (comme dans 7-Zip > Outils > Options > 7-Zip).
$Script:Options7z = @(
    @(5, 'Ouvrir l''archive', 'Fichiers'), @(6, 'Ouvrir l''archive ›', 'Fichiers'), @(0, 'Extraire les fichiers…', 'Fichiers'), @(1, 'Extraire ici', 'Fichiers'),
    @(2, 'Extraire vers « dossier\ »', 'Fichiers'), @(4, 'Tester l''archive', 'Fichiers'), @(8, 'Ajouter à l''archive…', 'Fichiers et dossiers'),
    @(10, 'Compresser et envoyer par e-mail…', 'Fichiers et dossiers'), @(9, 'Ajouter à « nom.7z »', 'Fichiers et dossiers'), @(11, 'Compresser en « nom.7z » et envoyer par e-mail', 'Fichiers et dossiers'),
    @(12, 'Ajouter à « nom.zip »', 'Fichiers et dossiers'), @(13, 'Compresser en « nom.zip » et envoyer par e-mail', 'Fichiers et dossiers'), @(31, 'CRC SHA ›', 'Fichiers et dossiers')
)
$Script:Defaut7z = [int64]2147499895   # 0x80003F77 : ce que 7-Zip affiche quand rien n'a été réglé
# Options du menu de WinRAR : valeurs de HKCU\Software\WinRAR\Setup\MenuItems (seules celles présentes sont proposées).
$Script:NomsWinRar = [ordered]@{
    OpenArc = 'Ouvrir avec WinRAR'; Extr = 'Extraire les fichiers…'; ExtrHere = 'Extraire ici'; ExtrTo = 'Extraire vers « dossier\ »'; Test = 'Tester l''archive'
    AddArc = 'Ajouter à l''archive…'; AddTo = 'Ajouter à « nom.rar »'; EmailArc = 'Compresser et envoyer par e-mail…'; EmailOpt = 'Compresser en « nom.rar » et envoyer par e-mail'
    OpenSFX = 'Ouvrir les archives auto-extractibles'; Convert = 'Convertir les archives'
}

$Script:CodeLectureMenu = {
    param($Emplacements, $Essentiels, $Options7z, $Defaut7z, $NomsWinRar)
    $lire = { param($s) if ([string]$s -like '@*' -and ('Tweakium.Texte' -as [type])) { [Tweakium.Texte]::Lire([string]$s) } else { [string]$s } }
    # Sépare « chemin,numéro » et retrouve le fichier (variables d'environnement, guillemets, System32).
    $decouper = {
        param($chemin)
        $f = [Environment]::ExpandEnvironmentVariables([string]$chemin).Trim(); $idx = 0
        if ($f -match '^"([^"]+)"') { $f = $Matches[1] }
        elseif ($f -match '^(.+?\.(exe|dll|ico|cpl|ocx))(,\s*(-?\d+))?') { if ($Matches[4]) { $idx = [int]$Matches[4] }; $f = $Matches[1] }
        if ($chemin -match ',\s*(-?\d+)\s*$') { $idx = [int]$Matches[1] }
        $f = $f -replace ',\s*-?\d+\s*$', ''
        if ($f -and -not [IO.Path]::IsPathRooted($f)) { foreach ($d in "$env:SystemRoot\System32", $env:SystemRoot) { $c = Join-Path $d $f; if (Test-Path -LiteralPath $c) { $f = $c; break } } }
        return @($f, $idx)
    }
    $infoFichier = {
        param($f)
        $r = @{ Appli = ''; Editeur = '' }
        if ($f -and (Test-Path -LiteralPath $f -PathType Leaf)) {
            try { $v = [Diagnostics.FileVersionInfo]::GetVersionInfo($f); $r.Appli = ([string]$v.ProductName).Trim(); $r.Editeur = ([string]$v.CompanyName).Trim(); if (-not $r.Appli) { $r.Appli = [string]$v.FileDescription } } catch { }
        }
        return $r
    }
    $bloques = @{}
    foreach ($k in 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked', 'HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked') {
        try { (Get-Item -LiteralPath $k -ErrorAction Stop).GetValueNames() | ForEach-Object { $bloques[$_.ToUpper()] = $true } } catch { }
    }
    $entrees = [ordered]@{}
    $ajouter = {
        param($cle, $e, $lieu)
        if (-not $entrees.Contains($cle)) { $e.Lieux = New-Object System.Collections.ArrayList; $e.Cles = New-Object System.Collections.ArrayList; $entrees[$cle] = $e }
        if ($entrees[$cle].Lieux -notcontains $lieu) { [void]$entrees[$cle].Lieux.Add($lieu) }
        if ($e.CleRegistre -and $entrees[$cle].Cles -notcontains $e.CleRegistre) { [void]$entrees[$cle].Cles.Add($e.CleRegistre) }
    }
    # Une commande « shell » (et ses sous-commandes, pour les sous-menus en cascade).
    $lireVerbe = $null
    $lireVerbe = {
        param($k, $lieu, $parent)
        $pr = Get-ItemProperty -LiteralPath $k.PSPath -ErrorAction SilentlyContinue
        $nom = if ($pr.MUIVerb) { & $lire $pr.MUIVerb } elseif ($pr.'(default)') { & $lire $pr.'(default)' } else { $k.PSChildName }
        $nom = ($nom -replace '&', '').Trim()
        $cmd = (Get-ItemProperty -LiteralPath "$($k.PSPath)\command" -ErrorAction SilentlyContinue).'(default)'
        $enfants = @(Get-ChildItem -LiteralPath "$($k.PSPath)\shell" -ErrorAction SilentlyContinue)
        if (-not $cmd -and -not $enfants.Count -and -not $pr.ExplorerCommandHandler -and -not $pr.ExtendedSubCommandsKey) { return }
        $exe = if ($cmd) { (& $decouper $cmd)[0] } else { '' }
        $ic = if ($pr.Icon) { & $decouper $pr.Icon } else { @($exe, 0) }
        $i = & $infoFichier $(if ($exe) { $exe } else { $ic[0] })
        $e = @{ Type = 'Commande'; Nom = $nom; Clsid = ''; Fichier = $exe; Appli = $i.Appli; Editeur = $i.Editeur; IconeSrc = $ic[0]; IconeIdx = $ic[1]
                Masque = (($null -ne $pr.LegacyDisable) -or ($null -ne $pr.ProgrammaticAccessOnly)); ParAppli = ($null -ne $pr.ProgrammaticAccessOnly)
                CleRegistre = $k.PSPath; Etendu = ($null -ne $pr.Extended); Parent = $parent; SousMenu = [bool]$enfants.Count; Moderne = $false }
        & $ajouter ("C|" + $parent + '>' + $nom + '|' + $exe).ToUpper() $e $lieu
        foreach ($sk in $enfants) { & $lireVerbe $sk $lieu $nom }
    }
    foreach ($racine in 'HKLM:\SOFTWARE\Classes', 'HKCU:\Software\Classes') {
        foreach ($emp in $Emplacements.Keys) {
            $lieu = $Emplacements[$emp]
            foreach ($k in @(Get-ChildItem -LiteralPath "$racine\$emp\shell" -ErrorAction SilentlyContinue)) { & $lireVerbe $k $lieu '' }
            foreach ($k in @(Get-ChildItem -LiteralPath "$racine\$emp\shellex\ContextMenuHandlers" -ErrorAction SilentlyContinue)) {
                $clsid = [string](Get-ItemProperty -LiteralPath $k.PSPath -ErrorAction SilentlyContinue).'(default)'
                if ($clsid -notmatch '^\{[0-9A-Fa-f-]{36}\}$') { $clsid = $k.PSChildName }
                if ($clsid -notmatch '^\{[0-9A-Fa-f-]{36}\}$') { continue }
                $clsid = $clsid.ToUpper()
                $nomC = (Get-ItemProperty -LiteralPath "Registry::HKEY_CLASSES_ROOT\CLSID\$clsid" -ErrorAction SilentlyContinue).'(default)'
                $dll = (& $decouper (Get-ItemProperty -LiteralPath "Registry::HKEY_CLASSES_ROOT\CLSID\$clsid\InprocServer32" -ErrorAction SilentlyContinue).'(default)')[0]
                $di = (Get-ItemProperty -LiteralPath "Registry::HKEY_CLASSES_ROOT\CLSID\$clsid\DefaultIcon" -ErrorAction SilentlyContinue).'(default)'
                $ic = if ($di) { & $decouper $di } else { @($dll, 0) }
                $i = & $infoFichier $dll
                # Pour les extensions d'une appli, l'icône de son programme principal est plus parlante que celle de la DLL.
                if (-not $di -and $dll -and $i.Editeur -notmatch 'Microsoft') {
                    $exeAppli = @(Get-ChildItem -LiteralPath (Split-Path $dll) -Filter '*.exe' -File -ErrorAction SilentlyContinue | Sort-Object Length -Descending | Select-Object -First 1)
                    if ($exeAppli.Count) { $ic = @($exeAppli[0].FullName, 0) }
                }
                $nom = if ($nomC) { & $lire $nomC } else { $k.PSChildName }
                $e = @{ Type = 'Extension'; Nom = $nom; Clsid = $clsid; Fichier = $dll; Appli = $i.Appli; Editeur = $i.Editeur; IconeSrc = $ic[0]; IconeIdx = $ic[1]
                        Masque = $bloques.ContainsKey($clsid); ParAppli = $false; CleRegistre = ''; Parent = ''; SousMenu = $false; Moderne = $false }
                & $ajouter ("X|" + $clsid) $e $lieu
            }
        }
    }
    # Applis du Store / MSIX : ce sont elles qui apparaissent dans le nouveau menu de Windows 11.
    try {
        foreach ($pk in @(Get-AppxPackage -ErrorAction SilentlyContinue | Where-Object { $_.InstallLocation -and -not $_.IsFramework })) {
            $man = Join-Path $pk.InstallLocation 'AppxManifest.xml'
            if (-not (Test-Path -LiteralPath $man)) { continue }
            $txt = [IO.File]::ReadAllText($man)
            if ($txt -notmatch 'FileExplorerContextMenus') { continue }
            [xml]$x = $txt
            $nomAppli = [string]$x.Package.Properties.DisplayName
            if (-not $nomAppli -or $nomAppli -like 'ms-resource*') { $nomAppli = $pk.Name }
            $logo = ''
            $rel = [string]$x.Package.Properties.Logo
            if ($rel) {
                $p = Join-Path $pk.InstallLocation $rel
                if (Test-Path -LiteralPath $p) { $logo = $p }
                else {
                    $base = [IO.Path]::GetFileNameWithoutExtension($p)
                    $c = @(Get-ChildItem -LiteralPath (Split-Path $p) -Filter "$base*" -File -ErrorAction SilentlyContinue | Sort-Object Length | Select-Object -First 1)
                    if ($c.Count) { $logo = $c[0].FullName }
                }
            }
            foreach ($v in @($x.SelectNodes("//*[local-name()='Verb']"))) {
                $clsid = ([string]$v.GetAttribute('Clsid')).ToUpper()
                if ($clsid -notmatch '^\{') { $clsid = '{' + $clsid + '}' }
                if ($clsid -notmatch '^\{[0-9A-F-]{36}\}$') { continue }
                $type = [string]$v.ParentNode.GetAttribute('Type')
                $lieu = if ($type -eq 'Directory') { 'Dossiers' } elseif ($type -eq 'Directory\Background') { 'Fond d''un dossier' } elseif ($type -eq '*') { 'Fichiers' } else { "Fichiers $type" }
                $e = @{ Type = 'Appli'; Nom = $nomAppli; Clsid = $clsid; Fichier = $pk.InstallLocation; Appli = $nomAppli; Editeur = [string]$x.Package.Properties.PublisherDisplayName
                        IconeSrc = $logo; IconeIdx = 0; Masque = $bloques.ContainsKey($clsid); ParAppli = $false; CleRegistre = ''; Parent = ''; SousMenu = $false; Moderne = $true }
                & $ajouter ("X|" + $clsid) $e $lieu
            }
        }
    } catch { }
    # 7-Zip : chaque option de son sous-menu.
    $dossier7z = (Get-ItemProperty -LiteralPath 'HKLM:\SOFTWARE\7-Zip' -ErrorAction SilentlyContinue).Path
    if (-not $dossier7z) { $dossier7z = (Get-ItemProperty -LiteralPath 'HKCU:\SOFTWARE\7-Zip' -ErrorAction SilentlyContinue).Path }
    if ($dossier7z -or (Test-Path -LiteralPath 'HKCU:\Software\7-Zip')) {
        $opt = Get-ItemProperty -LiteralPath 'HKCU:\Software\7-Zip\Options' -ErrorAction SilentlyContinue
        $masque7z = if ($null -ne $opt.ContextMenu) { [int64]$opt.ContextMenu -band 4294967295 } else { [int64]$Defaut7z }
        $cascade = ($null -eq $opt.CascadedMenu) -or ([int]$opt.CascadedMenu -ne 0)
        $exe7z = if ($dossier7z) { Join-Path $dossier7z '7zFM.exe' } else { '' }
        foreach ($o in $Options7z) {
            $bit = [int]$o[0]
            $e = @{ Type = 'Option7z'; Nom = $o[1]; Bit = $bit; Clsid = ''; Fichier = $exe7z; Appli = '7-Zip'; Editeur = 'Igor Pavlov'; IconeSrc = $exe7z; IconeIdx = 0
                    Masque = -not ($masque7z -band [int64][Math]::Pow(2, $bit)); ParAppli = $false; CleRegistre = ''; Parent = $(if ($cascade) { '7-Zip' } else { '' }); SousMenu = $false; Moderne = $false }
            & $ajouter ("7|$bit") $e $o[2]
        }
        $e = @{ Type = 'Reglage7z'; Nom = 'Regrouper dans un sous-menu « 7-Zip »'; Valeur = 'CascadedMenu'; Clsid = ''; Fichier = $exe7z; Appli = '7-Zip'; Editeur = 'Igor Pavlov'; IconeSrc = $exe7z; IconeIdx = 0
                Masque = -not $cascade; ParAppli = $false; CleRegistre = ''; Parent = ''; SousMenu = $false; Moderne = $false; Reglage = $true }
        & $ajouter '7|CASCADE' $e 'Fichiers et dossiers'
        $e = @{ Type = 'Reglage7z'; Nom = 'Icônes dans le menu 7-Zip'; Valeur = 'MenuIcons'; Clsid = ''; Fichier = $exe7z; Appli = '7-Zip'; Editeur = 'Igor Pavlov'; IconeSrc = $exe7z; IconeIdx = 0
                Masque = ($null -ne $opt.MenuIcons -and [int]$opt.MenuIcons -eq 0); ParAppli = $false; CleRegistre = ''; Parent = ''; SousMenu = $false; Moderne = $false; Reglage = $true }
        & $ajouter '7|ICONES' $e 'Fichiers et dossiers'
    }
    # WinRAR : ses options de menu.
    $rar = Get-ItemProperty -LiteralPath 'HKCU:\Software\WinRAR\Setup\MenuItems' -ErrorAction SilentlyContinue
    if ($rar) {
        $exeRar = ''
        $d = (Get-ItemProperty -LiteralPath 'HKLM:\SOFTWARE\WinRAR' -ErrorAction SilentlyContinue).exe64
        if ($d -and (Test-Path -LiteralPath $d)) { $exeRar = $d } elseif (Test-Path -LiteralPath "$env:ProgramFiles\WinRAR\WinRAR.exe") { $exeRar = "$env:ProgramFiles\WinRAR\WinRAR.exe" }
        $cascadeRar = ($null -ne $rar.Cascaded -and [int]$rar.Cascaded -ne 0)
        foreach ($nomV in @($rar.PSObject.Properties | Where-Object { $_.Name -notlike 'PS*' -and $_.Value -is [int] } | ForEach-Object { $_.Name })) {
            if (@('Cascaded', 'ShowIcons', 'Icons') -contains $nomV) { continue }
            $lib = if ($NomsWinRar.Contains($nomV)) { $NomsWinRar[$nomV] } else { $nomV }
            $e = @{ Type = 'OptionRar'; Nom = $lib; Valeur = $nomV; Clsid = ''; Fichier = $exeRar; Appli = 'WinRAR'; Editeur = 'win.rar GmbH'; IconeSrc = $exeRar; IconeIdx = 0
                    Masque = ([int]$rar.$nomV -eq 0); ParAppli = $false; CleRegistre = ''; Parent = $(if ($cascadeRar) { 'WinRAR' } else { '' }); SousMenu = $false; Moderne = $false }
            & $ajouter ("R|$nomV") $e 'Fichiers et dossiers'
        }
    }
    foreach ($e in $entrees.Values) {
        $e.Windows = ($e.Editeur -match 'Microsoft' -and ([string]$e.Fichier -like "$env:SystemRoot*" -or -not $e.Fichier))
        $e.Essentiel = ($Essentiels -contains $e.Clsid)
        if (-not $e.Appli) { $e.Appli = if ($e.Windows) { 'Windows' } elseif ($e.Editeur) { $e.Editeur } else { 'Inconnu' } }
        if ($e.Windows) { $e.Appli = 'Windows' }
        # Le menu principal de 7-Zip (son extension) est rangé avec ses options.
        if ($e.Clsid -eq '{23170F69-40C1-278A-1000-000100020000}' -or $e.Clsid -eq '{23170F69-20BB-278A-1000-000100020000}') { $e.Appli = '7-Zip'; $e.Nom = 'Tout le menu 7-Zip' }
        $e.Lieux = @($e.Lieux); $e.Cles = @($e.Cles)
        $e
    }
}

function Get-JournalMenu {
    try { if (Test-Path -LiteralPath $Script:FichierMenu) { return @(Get-Content -LiteralPath $Script:FichierMenu -Raw -Encoding UTF8 | ConvertFrom-Json) } } catch { }
    return @()
}
function Save-JournalMenu($Liste) { try { ConvertTo-Json -InputObject @($Liste) -Depth 4 | Set-Content -LiteralPath $Script:FichierMenu -Encoding UTF8 } catch { } }

# Applique le choix d'une ligne : $Visible = $true pour réafficher.
function Set-EntreeMenu($E, [bool]$Visible) {
    if ($Script:Simulation) { Write-Journal "(simulation) Clic droit « $($E.Nom) » : $(if ($Visible) { 'réaffiché' } else { 'masqué' }) seulement à l'écran." 'Attention'; return $true }
    try {
        switch ($E.Type) {
            'Commande' {
                foreach ($k in $E.Cles) {
                    if ($Visible) { Remove-ItemProperty -LiteralPath $k -Name 'LegacyDisable' -ErrorAction SilentlyContinue }
                    else { New-ItemProperty -LiteralPath $k -Name 'LegacyDisable' -Value '' -PropertyType String -Force | Out-Null }
                }
            }
            'Option7z' {
                $cle = 'HKCU:\Software\7-Zip\Options'
                if (-not (Test-Path -LiteralPath $cle)) { New-Item -Path $cle -Force | Out-Null }
                $v = (Get-ItemProperty -LiteralPath $cle -Name ContextMenu -ErrorAction SilentlyContinue).ContextMenu
                $m = if ($null -ne $v) { [int64]$v -band 4294967295 } else { [int64]$Script:Defaut7z }
                $b = [int64][Math]::Pow(2, [int]$E.Bit)
                $m = if ($Visible) { $m -bor $b } else { $m -band (4294967295 - $b) }
                New-ItemProperty -LiteralPath $cle -Name ContextMenu -Value ([BitConverter]::ToInt32([BitConverter]::GetBytes([uint32]$m), 0)) -PropertyType DWord -Force | Out-Null
            }
            'Reglage7z' {
                $cle = 'HKCU:\Software\7-Zip\Options'
                if (-not (Test-Path -LiteralPath $cle)) { New-Item -Path $cle -Force | Out-Null }
                New-ItemProperty -LiteralPath $cle -Name $E.Valeur -Value $(if ($Visible) { 1 } else { 0 }) -PropertyType DWord -Force | Out-Null
            }
            'OptionRar' {
                Set-ItemProperty -LiteralPath 'HKCU:\Software\WinRAR\Setup\MenuItems' -Name $E.Valeur -Value $(if ($Visible) { 1 } else { 0 }) -Type DWord
            }
            default {
                if ($Visible) {
                    Remove-ItemProperty -LiteralPath $Script:CleBloquees -Name $E.Clsid -ErrorAction SilentlyContinue
                    Remove-ItemProperty -LiteralPath 'HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked' -Name $E.Clsid -ErrorAction SilentlyContinue
                } else {
                    if (-not (Test-Path -LiteralPath $Script:CleBloquees)) { New-Item -Path $Script:CleBloquees -Force | Out-Null }
                    New-ItemProperty -LiteralPath $Script:CleBloquees -Name $E.Clsid -Value ("Tweakium : " + $E.Nom) -PropertyType String -Force | Out-Null
                }
            }
        }
        $j = @(Get-JournalMenu | Where-Object { -not ($_.Type -eq $E.Type -and $_.Nom -eq $E.Nom -and $_.Clsid -eq $E.Clsid) })
        if (-not $Visible) { $j += [pscustomobject]@{ Type = $E.Type; Nom = $E.Nom; Clsid = $E.Clsid; Cles = @($E.Cles); Bit = $E.Bit; Valeur = $E.Valeur } }
        Save-JournalMenu $j
        Write-Journal "Clic droit : « $($E.Nom) » $(if ($Visible) { 'réaffiché' } else { 'masqué' })." 'OK'
        return $true
    } catch { Write-Journal "Clic droit « $($E.Nom) » : $($_.Exception.Message)" 'Erreur'; return $false }
}
function Reset-MenuTout {
    $j = @(Get-JournalMenu)
    if (-not $j.Count) { Write-Journal 'Rien à réafficher : l''outil n''a masqué aucune entrée.'; return }
    if ([System.Windows.MessageBox]::Show("Réafficher les $($j.Count) entrée(s) masquée(s) par l'outil ?", 'Tweakium', 'YesNo', 'Question') -ne 'Yes') { return }
    foreach ($x in $j) { [void](Set-EntreeMenu @{ Type = $x.Type; Nom = $x.Nom; Clsid = $x.Clsid; Cles = @($x.Cles); Bit = $x.Bit; Valeur = $x.Valeur } $true) }
    Restart-Explorateur
    $p = $Script:Pages['Menu clic droit']; if ($p) { Start-LectureMenu $p }
}

# ----- Aperçu : le menu tel que Windows l'affichera -----
$Script:LieuApercu = 'Fichier'
$Script:LieuxApercu = [ordered]@{
    Fichier = @('Un fichier', @('Fichiers', 'Fichiers et dossiers', 'Images', 'Vidéos', 'Musique'))
    Dossier = @('Un dossier', @('Dossiers', 'Fichiers et dossiers'))
    Fond = @('Fond d''un dossier', @('Fond d''un dossier', 'Bibliothèques'))
    Bureau = @('Bureau', @('Fond du Bureau', 'Fond d''un dossier'))
    Lecteur = @('Un lecteur', @('Lecteurs', 'Dossiers'))
}
# Lignes de Windows toujours là (non modifiables ici), comme dans le vrai menu de Windows 11.
$Script:BaseApercu = @{
    Fichier = @(@('E8E5', 'Ouvrir'), @('E7AC', 'Ouvrir avec', '›'), @('E734', 'Ajouter aux favoris'), @('E7B8', 'Compresser en fichier ZIP'), @('E8C8', 'Copier en tant que chemin d''accès'), @('E946', 'Propriétés'))
    Dossier = @(@('E8A7', 'Ouvrir dans un nouvel onglet'), @('E8A7', 'Ouvrir dans une nouvelle fenêtre'), @('E718', 'Épingler à Accès rapide'), @('E718', 'Épingler au menu Démarrer'), @('E7B8', 'Compresser en fichier ZIP'), @('E8C8', 'Copier en tant que chemin d''accès'), @('E946', 'Propriétés'))
    Fond = @(@('E8A9', 'Affichage', '›'), @('E8CB', 'Trier par', '›'), @('E8FD', 'Regrouper par', '›'), @('E7A7', 'Annuler'), @('E710', 'Nouveau', '›'), @('E946', 'Propriétés'))
    Bureau = @(@('E8A9', 'Affichage', '›'), @('E8CB', 'Trier par', '›'), @('E72C', 'Actualiser'), @('E710', 'Nouveau', '›'), @('E7F4', 'Paramètres d''affichage'), @('E771', 'Personnaliser'))
    Lecteur = @(@('E8E5', 'Ouvrir'), @('E8A7', 'Ouvrir dans un nouvel onglet'), @('EDA2', 'Formater…'), @('E946', 'Propriétés'))
}
function Test-MenuClassique { return (Test-Path -LiteralPath 'HKCU:\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32') }
# Une ligne du menu. Avec $E (entrée trouvée dans le registre), l'interrupteur est juste à droite de la ligne.
function New-LigneApercu($Icone, [string]$Texte, [string]$Fin = '', [int]$Retrait = 0, $E = $null) {
    $g = New-Grille @('Auto', '*', 'Auto', 'Auto')
    $g.Margin = "$(4 + 22 * $Retrait),0,6,0"; $g.MinHeight = 32
    $Icone.Margin = '8,0,12,0'; $Icone.VerticalAlignment = 'Center'
    $coul = if ($E -and $E.Masque) { '#7D8494' } else { '#F2F2F2' }
    $t = New-Texte $Texte $coul 13; $t.VerticalAlignment = 'Center'; $t.TextTrimming = 'CharacterEllipsis'; $t.TextWrapping = 'NoWrap'
    if ($E -and $E.Masque) { $t.TextDecorations = [System.Windows.TextDecorations]::Strikethrough; $Icone.Opacity = 0.4 }
    Add-Cellule $g $Icone 0; Add-Cellule $g $t 1
    if ($Fin) { $f = New-Texte $Fin '#BDBDBD' 13; $f.Margin = '8,0,8,0'; $f.VerticalAlignment = 'Center'; Add-Cellule $g $f 2 }
    if ($E) {
        $cb = New-Object System.Windows.Controls.CheckBox; $cb.Uid = $E.IdLigne; $cb.Margin = '8,0,0,0'
        Set-LibelleCase $cb 'Masqué' 'Affiché'
        $cb.IsChecked = -not $E.Masque
        if ($E.ParAppli) { $cb.IsEnabled = $false }
        $cb.Add_Click($Script:ClicEntreeMenu)
        Add-Cellule $g $cb 3
        $tip = "$($E.Appli)" + $(if ($E.Fichier) { "`n$($E.Fichier)" } else { '' }) + $(if ($E.Etendu) { "`nVisible avec Maj + clic droit" } else { '' }) + $(if ($E.Essentiel) { "`nFonction de base de Windows" } elseif ($E.Windows) { "`nFait partie de Windows" } else { '' }) + $(if ($E.ParAppli) { "`nMasquée par l'appli elle-même" } else { '' })
        $t.ToolTip = $tip
    } else { $t.Foreground = Get-Couleur '#C9CDD6' }
    return $g
}
function New-CadreMenu([string]$Titre) {
    $sp = New-Object System.Windows.Controls.StackPanel; $sp.Margin = '0,0,16,10'
    if ($Titre) { $tt = New-Texte $Titre $Script:C.Sous 12.5 '2,0,0,6'; $tt.FontWeight = 'SemiBold'; [void]$sp.Children.Add($tt) }
    $b = New-Object System.Windows.Controls.Border
    $b.Width = 520; $b.CornerRadius = '8'; $b.Padding = '0,4'; $b.HorizontalAlignment = 'Left'; $b.VerticalAlignment = 'Top'
    $b.Background = Get-Couleur '#2C2C2C'; $b.BorderBrush = Get-Couleur '#4A4A4A'; $b.BorderThickness = '1'
    $ombre = New-Object System.Windows.Media.Effects.DropShadowEffect; $ombre.BlurRadius = 18; $ombre.ShadowDepth = 4; $ombre.Opacity = 0.45
    $b.Effect = $ombre
    $int = New-Object System.Windows.Controls.StackPanel
    $b.Child = $int
    [void]$sp.Children.Add($b)
    return @{ Cadre = $sp; Lignes = $int }
}
function Add-Separateur($Panneau) { $s = New-Object System.Windows.Controls.Border; $s.Height = 1; $s.Margin = '0,4'; $s.Background = Get-Couleur '#4A4A4A'; [void]$Panneau.Children.Add($s) }
# Entrées d'une liste (affichées ou masquées), avec les sous-menus (7-Zip, WinRAR…) dépliés en retrait.
function Add-EntreesApercu($Panneau, $Liste) {
    $parents = [ordered]@{}
    foreach ($e in $Liste) { if ($e.Parent) { if (-not $parents.Contains($e.Parent)) { $parents[$e.Parent] = New-Object System.Collections.ArrayList }; [void]$parents[$e.Parent].Add($e) } }
    $maitres = @{}
    foreach ($e in $Script:EntreesMenu.Values) { if ($e.Nom -eq 'Tout le menu 7-Zip') { $maitres['7-Zip'] = $e } }
    $faits = @{}
    foreach ($e in $Liste) {
        if ($e.Parent -or $e.Reglage -or $e.Nom -eq 'Tout le menu 7-Zip') { continue }
        [void]$Panneau.Children.Add((New-LigneApercu (New-IconeEntree $e) $e.Nom $(if ($e.SousMenu) { '›' } else { '' }) 0 $e))
        if ($parents.Contains($e.Nom)) { foreach ($s in $parents[$e.Nom]) { [void]$Panneau.Children.Add((New-LigneApercu (New-IconeEntree $s) $s.Nom '' 1 $s)) }; $faits[$e.Nom] = $true }
    }
    foreach ($p in $parents.Keys) {
        if ($faits[$p]) { continue }
        $premier = $parents[$p][0]
        $m = $maitres[$p]
        [void]$Panneau.Children.Add((New-LigneApercu (New-IconeEntree $premier) $p '›' 0 $m))
        if ($m -and $m.Masque) { continue }
        foreach ($s in $parents[$p]) { [void]$Panneau.Children.Add((New-LigneApercu (New-IconeEntree $s) $s.Nom '' 1 $s)) }
    }
    # Options de 7-Zip à plat (sans sous-menu) : son interrupteur général en tête.
    if ($maitres['7-Zip'] -and -not $parents.Contains('7-Zip') -and @($Liste | Where-Object { $_.Type -eq 'Option7z' }).Count) {
        $Panneau.Children.Insert(0, (New-LigneApercu (New-IconeEntree $maitres['7-Zip']) 'Tout le menu 7-Zip' '' 0 $maitres['7-Zip']))
    }
}
function Update-ApercuMenu {
    $z = $Script:ZoneApercuMenu
    if (-not $z) { return }
    $z.Children.Clear()
    $lieux = $Script:LieuxApercu[$Script:LieuApercu][1]
    $tout = @($Script:EntreesMenu.Values | Where-Object { -not $_.Reglage -and @($_.Lieux | Where-Object { $lieux -contains $_ }).Count })
    $tout = @($tout | Sort-Object { $_.Appli -eq 'Windows' }, { $_.Appli }, { $_.Nom })
    $classique = Test-MenuClassique
    $base = $Script:BaseApercu[$Script:LieuApercu]
    if ($classique) {
        $m = New-CadreMenu 'Ton menu clic droit (menu classique activé)'
        foreach ($l in $base) { [void]$m.Lignes.Children.Add((New-LigneApercu (New-Glyphe $l[0] 14 '#E0E0E0') $l[1] $(if ($l.Count -gt 2) { $l[2] } else { '' }))) }
        if ($tout.Count) { Add-Separateur $m.Lignes; Add-EntreesApercu $m.Lignes $tout }
        [void]$z.Children.Add($m.Cadre)
    } else {
        $m = New-CadreMenu 'Ton menu clic droit (Windows 11)'
        if (@('Fichier', 'Dossier') -contains $Script:LieuApercu) {
            $haut = New-Object System.Windows.Controls.StackPanel; $haut.Orientation = 'Horizontal'; $haut.Margin = '12,6,0,6'
            foreach ($gl in 'E8C6', 'E8C8', 'E8AC', 'E72D', 'E74D') { $x = New-Glyphe $gl 15 '#E0E0E0'; $x.Margin = '0,0,22,0'; [void]$haut.Children.Add($x) }
            [void]$m.Lignes.Children.Add($haut); Add-Separateur $m.Lignes
        }
        foreach ($l in $base) { [void]$m.Lignes.Children.Add((New-LigneApercu (New-Glyphe $l[0] 14 '#E0E0E0') $l[1] $(if ($l.Count -gt 2) { $l[2] } else { '' }))) }
        $modernes = @($tout | Where-Object { $_.Moderne })
        if ($modernes.Count) { Add-Separateur $m.Lignes; Add-EntreesApercu $m.Lignes $modernes }
        Add-Separateur $m.Lignes
        [void]$m.Lignes.Children.Add((New-LigneApercu (New-Glyphe 'E712' 14 '#E0E0E0') 'Afficher plus d''options'))
        [void]$z.Children.Add($m.Cadre)
        $anciens = @($tout | Where-Object { -not $_.Moderne })
        $m2 = New-CadreMenu '« Afficher plus d''options » (ou Maj + F10)'
        if ($anciens.Count) { Add-EntreesApercu $m2.Lignes $anciens } else { [void]$m2.Lignes.Children.Add((New-LigneApercu (New-Glyphe 'E946' 14 '#9E9E9E') 'Rien d''autre ici')) }
        [void]$z.Children.Add($m2.Cadre)
    }
    # Réglages des applis (7-Zip : sous-menu, icônes ; WinRAR…).
    $reglages = @($Script:EntreesMenu.Values | Where-Object { $_.Reglage })
    if ($reglages.Count) {
        $m3 = New-CadreMenu 'Réglages du menu des applis'
        foreach ($e in $reglages) { [void]$m3.Lignes.Children.Add((New-LigneApercu (New-IconeEntree $e) "$($e.Appli) : $($e.Nom)" '' 0 $e)) }
        [void]$z.Children.Add($m3.Cadre)
    }
}

$Script:EntreesMenu = @{}
$Script:ClicEntreeMenu = {
    $e = $Script:EntreesMenu[$this.Uid]
    $visible = [bool]$this.IsChecked
    if (-not $visible -and ($e.Essentiel -or $e.Windows)) {
        $m = if ($e.Essentiel) { "« $($e.Nom) » est une fonction de base de Windows. La masquer peut te gêner au quotidien.`n`nMasquer quand même ?" } else { "« $($e.Nom) » fait partie de Windows.`n`nLa masquer ?" }
        if ([System.Windows.MessageBox]::Show($m, 'Tweakium', 'YesNo', $(if ($e.Essentiel) { 'Warning' } else { 'Question' })) -ne 'Yes') { $this.IsChecked = $true; return }
    }
    if (Set-EntreeMenu $e $visible) { $e.Masque = -not $visible } else { $this.IsChecked = -not $visible }
    # On redessine après le clic (pas pendant), sinon la ligne cliquée disparaît sous la souris.
    $Script:Fenetre.Dispatcher.BeginInvoke([Action]{ Update-ApercuMenu }, [System.Windows.Threading.DispatcherPriority]::Background) | Out-Null
}
function Show-EntreesMenu($Page, $Entrees) {
    $Page.Liste.Children.Clear(); $Page.Lignes.Clear(); $Page.Titres = @{}; $Script:EntreesMenu = @{}
    $liste = @($Entrees | Where-Object { $_ -is [hashtable] })
    $n = 0
    foreach ($e in $liste) { $n++; $e.IdLigne = "M$n"; $Script:EntreesMenu[$e.IdLigne] = $e }
    Add-Aide $Page 'Choisis sur quoi tu fais le clic droit, puis allume ou éteins chaque entrée juste à côté d''elle. Éteint = masqué (rien n''est supprimé). Les lignes sans interrupteur sont celles de Windows, toujours là. Certaines entrées ne partent qu''après « Redémarrer l''explorateur ».'
    $puces = New-Object System.Windows.Controls.WrapPanel; $puces.Margin = '0,0,0,12'
    foreach ($cle in $Script:LieuxApercu.Keys) {
        $rb = New-Object System.Windows.Controls.RadioButton
        $rb.Style = $Script:Fenetre.FindResource('Puce'); $rb.GroupName = 'ApercuMenu'; $rb.Margin = '0,0,6,6'
        $rb.Content = 'Clic droit sur ' + $Script:LieuxApercu[$cle][0].ToLower(); $rb.Tag = $cle
        if ($cle -eq $Script:LieuApercu) { $rb.IsChecked = $true }
        $rb.Add_Checked({ $Script:LieuApercu = [string]$this.Tag; Update-ApercuMenu })
        [void]$puces.Children.Add($rb)
    }
    [void]$Page.Liste.Children.Add($puces)
    $Script:ZoneApercuMenu = New-Object System.Windows.Controls.WrapPanel
    [void]$Page.Liste.Children.Add($Script:ZoneApercuMenu)
    if (-not $n) { [void]$Page.Liste.Children.Add((New-Texte 'Aucune entrée ajoutée par une appli.' $Script:C.Discret 12.5)) }
    Update-ApercuMenu
}
function Start-LectureMenu($Page) {
    $Page.Liste.Children.Clear()
    [void]$Page.Liste.Children.Add((New-Texte 'Lecture du menu clic droit…' $Script:C.Discret 12.5))
    $Script:PageMenu = $Page
    [void](Start-TacheFond $Script:CodeLectureMenu { param($o) Show-EntreesMenu $Script:PageMenu $o } @($Script:EmplacementsMenu, $Script:MenuEssentiels, $Script:Options7z, $Script:Defaut7z, $Script:NomsWinRar))
}

[void](New-Page 'Menu clic droit' 'Menu clic droit' 'Ton vrai menu clic droit, avec un interrupteur à côté de chaque entrée.' 'E8C1' $null {
    param($p)
    Start-LectureMenu $p
    $p.SansCompteur = $true
    foreach ($b in @(
        (New-Bouton 'Relire' { Start-LectureMenu $Script:Pages['Menu clic droit'] } $null $null 'E721'),
        (New-Bouton 'Tout réafficher' { Reset-MenuTout } $null $null 'E7A7'),
        (New-Bouton 'Redémarrer l''explorateur' { Restart-Explorateur } $null 'BoutonAccent' 'E72C'))) { $b.Margin = '0,0,8,0'; [void]$p.Boutons.Children.Add($b) }
    $p.Barre.Visibility = 'Visible'
})

[void](New-Page 'Outils' 'Outils' 'Sites officiels (l''outil ne télécharge rien depuis ces liens), actions ponctuelles lancées dans une fenêtre à part, et raccourcis vers les réglages de Windows.' 'EC7A' $null {
    param($p)
    Build-PageTheme $p 'Outils'
    [void](Add-Section $p 'Actions ponctuelles')
    $wp = New-Object System.Windows.Controls.WrapPanel
    foreach ($a in $Script:ActionsToutes) {
        $Script:ParAction[$a.Nom] = $a
        $b = New-Bouton 'Lancer' $Script:ClicAction $a.Nom $(if ($a.Niveau -eq 'S') { 'BoutonAccent' } else { $null }) 'E756'
        [void]$wp.Children.Add((New-CarteOutil 'E756' $Script:CouleursNiveau[$a.Niveau] $a.Nom $a.Info $b @($Script:NomsNiveau[$a.Niveau], $Script:CouleursNiveau[$a.Niveau])))
    }
    [void]$p.Liste.Children.Add($wp)

    [void](Add-Section $p 'Sites officiels')
    $wp2 = New-Object System.Windows.Controls.WrapPanel
    foreach ($o in $Script:Outils) {
        $Script:ParOutil[$o.Nom] = $o
        $b = New-Bouton 'Ouvrir le site' { Open-Lien $Script:ParOutil[$this.Tag].Url } $o.Nom $null 'E8A7'
        $carteOutil = New-CarteOutil $o.Glyphe $Script:C.Accent $o.Nom $o.Info $b
        $haut = $carteOutil.Child.Children[0]; $cadre = $haut.Children[0]
        $icSite = New-IconeSite $o.Url $o.Glyphe 20; $cadre.Child = $icSite
        [void]$wp2.Children.Add($carteOutil)
    }
    [void]$p.Liste.Children.Add($wp2)
    Start-TelechargementIcones

    [void](Add-Section $p 'Raccourcis Windows')
    $wp3 = New-Object System.Windows.Controls.WrapPanel
    foreach ($x in $Script:PanneauxTous) {
        $Script:ParPanneau[$x.Nom] = $x
        $b = New-Bouton $x.Nom {
            $q = $Script:ParPanneau[$this.Tag]
            try { if ($q.Args) { Start-Process $q.Cmd -ArgumentList $q.Args } else { Start-Process $q.Cmd } } catch { Write-Journal $_.Exception.Message 'Erreur' }
        } $x.Nom $null 'E8A7'
        $b.Margin = '0,0,8,8'
        [void]$wp3.Children.Add($b)
    }
    [void]$p.Liste.Children.Add($wp3)

    [void](Add-Section $p 'L''outil')
    $wp4 = New-Object System.Windows.Controls.WrapPanel
    foreach ($b in @(
        (New-Bouton 'Dossier du journal et de l''état' { Start-Process 'explorer.exe' -ArgumentList $Script:Dossier } $null $null 'E8B7'),
        (New-Bouton 'Créer un point de restauration' { $Script:Fenetre.Cursor = 'Wait'; try { [void](New-PointRestauration) } finally { $Script:Fenetre.Cursor = $null } } $null $null 'E81C'),
        (New-Bouton 'Restauration du système' { Start-Process 'rstrui.exe' } $null $null 'E7A7'),
        (New-Bouton 'Dossier des scripts Ultimate' { Start-Process 'explorer.exe' -ArgumentList (Get-DossierUltimate) } $null $null 'E8B7')
    )) { $b.Margin = '0,0,8,8'; [void]$wp4.Children.Add($b) }
    [void]$p.Liste.Children.Add($wp4)

    [void](Add-Section $p 'Winaero Tweaker : non repris (sans effet sur Windows 11)' $null 'E946')
    $cw = New-Carte '0,0,0,6' '16,12'
    $spw = New-Object System.Windows.Controls.StackPanel
    foreach ($l in $Script:WinaeroNonApplicables) { [void]$spw.Children.Add((New-Texte ('•  ' + $l) $Script:C.Sous 12.5 '0,2')) }
    $cw.Child = $spw
    [void]$p.Liste.Children.Add($cw)
})

# ----- Page Crédits : d'où vient chaque réglage (plus affiché sur les lignes pour alléger) -----
$Script:InfosCredits = [ordered]@{
    'Ma sélection' = @('Réglages écrits pour cet outil.', '', '')
    'WinUtil'      = @('ChrisTitusTech/winutil, Copyright (c) 2022 CT Tech Group LLC.', 'Licence MIT', 'https://github.com/ChrisTitusTech/winutil')
    'Ultimate'     = @('FR33THYFR33THY/Ultimate, Copyright (c) FR33THY. Scripts inclus dans le dossier Ultimate.', 'Licence MIT', 'https://github.com/FR33THYFR33THY/Ultimate')
    'CAPET'        = @('Pack « OPTI W11 » de CAPETLEVRAI (avec ThisIsWin11 de Builtbybel et la liste d''IP de WindowsSpyBlocker, tous deux MIT). Réglages réécrits, aucun fichier du pack n''est inclus.', 'Réglages réécrits', 'https://www.youtube.com/user/capetlevrai')
    'Winaero'      = @('Winaero Tweaker, Sergey Tkachenko. Fonctions recréées à la main : aucun fichier de Winaero n''est inclus (sa licence interdit la redistribution).', 'Logiciel gratuit, non redistribuable', 'https://winaero.com/winaero-tweaker/')
    'Services'     = @('Liste des services : reprise d''Ultimate et de WinUtil, avec les explications de cet outil.', 'MIT', '')
    'Rufus'        = @('Pete Batard / Akeo. Pas inclus : téléchargé sur le GitHub officiel au besoin, signature vérifiée.', 'GPLv3', 'https://github.com/pbatard/rufus')
    'Fido'         = @('Pete Batard / Akeo. Script lu sur le GitHub officiel pour obtenir les liens Microsoft.', 'GPLv3', 'https://github.com/pbatard/Fido')
    'massgrave.dev'= @('Liste des ISO officielles Microsoft (téléchargement seulement, aucun script d''activation).', '', 'https://massgrave.dev/')
}
[void](New-Page 'Crédits' 'Crédits' 'D''où viennent les réglages, et sous quelle licence.' 'E8D4' $null {
    param($p)
    $compte = @{}
    foreach ($t in ($Script:TousReglages + @($Script:TweaksServices))) {
        if ($t.Masque) { continue }
        foreach ($src in @($t.Sources)) { if ($src) { $compte[$src] = 1 + [int]$compte[$src] } }
    }
    $compte['Ultimate'] = [int]$compte['Ultimate'] + @($Script:CatalogueUltimate).Count
    foreach ($nom in $Script:InfosCredits.Keys) {
        $i = $Script:InfosCredits[$nom]
        $c = New-Carte '0,0,0,8' '18,14'
        $g = New-Grille @('*', 'Auto')
        $sp = New-Object System.Windows.Controls.StackPanel
        $titre = New-Texte $nom $Script:C.Texte 14; $titre.FontWeight = 'SemiBold'
        [void]$sp.Children.Add($titre)
        [void]$sp.Children.Add((New-Texte $i[0] $Script:C.Sous 12.5 '0,3,12,0'))
        $wp = New-Object System.Windows.Controls.WrapPanel; $wp.Margin = '0,6,0,0'
        if ($i[1]) { [void]$wp.Children.Add((New-Pastille $i[1] $Script:C.Bleu)) }
        if ($compte[$nom]) { [void]$wp.Children.Add((New-Pastille "$($compte[$nom]) éléments" $Script:C.Discret)) }
        [void]$sp.Children.Add($wp)
        Add-Cellule $g $sp 0
        if ($i[2]) { Add-Cellule $g (New-BoutonIcone 'E8A7' $i[2] { Open-Lien $this.Tag } $i[2]) 1 }
        $c.Child = $g
        [void]$p.Liste.Children.Add($c)
    }
    [void]$p.Liste.Children.Add((New-Texte 'Les textes complets des licences sont dans LICENCES-TIERS.txt, à côté du script.' $Script:C.Discret 12 '0,8,0,0'))
    [void](Add-Section $p 'Réglage par réglage' $null 'E8FD')
    $tb = New-Object System.Windows.Controls.TextBox
    $tb.IsReadOnly = $true; $tb.TextWrapping = 'Wrap'; $tb.BorderThickness = '0'; $tb.Background = Get-Couleur $Script:C.Carte
    $tb.Foreground = Get-Couleur $Script:C.Sous; $tb.FontSize = 12; $tb.Padding = '14,10'; $tb.MaxHeight = 420
    $tb.VerticalScrollBarVisibility = 'Auto'
    $lignes = foreach ($t in ($Script:TousReglages + @($Script:TweaksServices) | Where-Object { -not $_.Masque } | Sort-Object { $_.Nom })) { "$($t.Nom)  :  $(@($t.Sources) -join ', ')" }
    $lignes += foreach ($u in ($Script:CatalogueUltimate | Sort-Object { $_.Nom })) { "$($u.Nom)  :  Ultimate ($($u.Fichier))" }
    $tb.Text = ($lignes -join "`n")
    [void]$p.Liste.Children.Add($tb)
})

# ----- Page À propos -----
[void](New-Page 'À propos' 'À propos' $null 'E946' $null {
    param($p)
    $c = New-Carte '0,0,0,12' '22,18'
    $c.Child = New-Texte @"
Tweakium $Script:Version, fait pour un PC de jeu sous Windows 11 IoT Enterprise LTSC 2024 (MSI Z370, i7-8700K, 32 Go, Nvidia, 2 écrans).

Comment ça marche
•  Vert = sûr. Orange = attention. Rouge = risqué. Les orange et rouge ne sont jamais cochés d'avance et l'outil demande pour chacun.
•  Avant chaque série, un point de restauration Windows est créé.
•  Avant de modifier une valeur, l'outil enregistre la valeur d'origine dans $Script:FichierEtat. Le bouton ↶ remet exactement l'état d'avant.
•  Ce qui ne s'annule pas (suppression d'applis, certaines actions) est signalé avant de le faire.
•  Les scripts Ultimate s'ouvrent dans leur propre fenêtre avec leur menu, et ont souvent une option « par défaut » pour revenir en arrière.
•  Journal complet : $Script:FichierJournal.

Téléchargements
•  Aucun .exe n'est pris sur le GitHub d'Ultimate ni dans le pack CAPET : l'outil ouvre le site officiel.
•  Logiciels : winget (sources officielles des éditeurs). Actions : adresses officielles uniquement (Microsoft, O&O, christitus.com).
•  Seul élément exclu : le script « Keys » d'Ultimate (activation illégale de Windows).

Les sources de chaque réglage et les licences sont dans la page Crédits.
"@ $Script:C.Sous 13
    $c.Child.LineHeight = 22
    [void]$p.Liste.Children.Add($c)
    [void](Add-Section $p 'Mises à jour' $null 'E895')
    $cm = New-Carte '0,0,0,12' '18,14'
    $sm = New-Object System.Windows.Controls.StackPanel
    $depot = Get-DepotGitHub
    $Script:TexteMaj = New-Texte $(if ($depot) { "Dépôt : github.com/$depot. Version installée : $Script:Version." } else { "Pas encore de dépôt GitHub réglé : une fois l'outil publié, écris « utilisateur/depot » dans depot-github.txt, à côté du script." }) $Script:C.Sous 12.5 '0,0,0,8'
    [void]$sm.Children.Add($Script:TexteMaj)
    $wm = New-Object System.Windows.Controls.WrapPanel
    foreach ($b in @((New-Bouton 'Vérifier' { Start-VerifMiseAJour } $null $null 'E72C'), (New-Bouton 'Mettre à jour' { Start-MiseAJour } $null 'BoutonAccent' 'E896'))) { $b.Margin = '0,0,8,0'; [void]$wm.Children.Add($b) }
    [void]$sm.Children.Add($wm)
    $cm.Child = $sm
    [void]$p.Liste.Children.Add($cm)
})

# ----- Démarrage -------------------------------------------------------------
# Panneau du bas affiché après le choix d'un profil.
$Script:PanneauProfil = Get-Ctrl 'PanneauProfil'
$Script:ProfilTitre = Get-Ctrl 'ProfilTitre'
$Script:ProfilDetail = Get-Ctrl 'ProfilDetail'
$boutonsProfil = Get-Ctrl 'ProfilBoutons'
$bAppliquerProfil = New-Bouton 'Appliquer directement' $Script:ClicAppliquer '*' 'BoutonAccent' 'E73E'
$bAppliquerProfil.Add_Click({ if (@(Get-Coches '*').Count -eq 0) { Hide-PanneauProfil } else { Show-PanneauProfil } })
[void]$boutonsProfil.Children.Add($bAppliquerProfil)
[void]$boutonsProfil.Children.Add((New-Bouton 'Changer mes réponses' { if ($Script:NomProfilChoisi) { Select-Profil $Script:NomProfilChoisi } } $null $null 'E70F'))
[void]$boutonsProfil.Children.Add((New-Bouton 'Ajuster dans les pages' { Hide-PanneauProfil } $null $null 'E8FD'))
foreach ($b in @($boutonsProfil.Children)) { $b.Margin = '0,0,8,0' }

Write-Chrono 'interface créée'
Select-Page 'Accueil'

# Les pages se construisent quand on les ouvre (rien en tâche de fond qui ferait ramer la fenêtre).
# Seule la liste des applis installées est lue en arrière-plan, dans un autre fil.
$Script:Fenetre.Add_ContentRendered({ if ($Global:TweakiumEcran) { try { $Global:TweakiumEcran.Fermer() } catch { } }; Start-LectureAppx; Write-Chrono 'fenêtre affichée'; if (Get-DepotGitHub) { Start-VerifMiseAJour -Silencieux } })
$Script:Fenetre.Add_Closed({ if ($Script:TacheAppx) { try { $Script:TacheAppx.PS.Stop() } catch { } } })
$total = $nbTweaks + $Script:TweaksServices.Count + $Script:CatalogueUltimate.Count
Write-Journal ("Tweakium {0} prêt : {1} éléments chargés.{2}" -f $Script:Version, $total, $(if ($Script:Simulation) { ' Mode SIMULATION.' } else { '' }))
[void]$Script:Fenetre.ShowDialog()
