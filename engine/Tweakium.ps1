<#
.SYNOPSIS
    Tweakium 3 : WinUtil, Ultimate, CAPET et Winaero Tweaker, en français, avec annulation.

.DESCRIPTION
    Outil de réglages pour Windows 10 et 11 (toutes éditions, PC fixes et portables, cartes Nvidia, AMD et Intel).
    Tout est rangé PAR THÈME, toutes sources mélangées (Ma sélection, WinUtil, Ultimate, CAPET,
    Winaero) : Jeu et performances, Graphismes, Alimentation et démarrage, Confidentialité,
    Interface, Explorateur Windows, Réseau, Mises à jour, Sécurité, Applis Windows, Services, Logiciels, Outils.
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

    Code repris ou adapté de deux projets sous licence MIT (voir THIRD-PARTY-LICENSES.txt) :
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
    [switch]$Simulation,
    # Tweakium : l'interface est en C#. Ce script ne sert plus que de « moteur » (appliquer, annuler,
    # scripts), chargé sans fenêtre en arrière-plan par Tweakium.exe.
    [switch]$Moteur
)

$Script:Version = '1.0'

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
$Script:Chrono = if ((Get-Variable -Name TweakiumChrono -Scope Global -ErrorAction SilentlyContinue) -and $Global:TweakiumChrono -is [System.Diagnostics.Stopwatch]) { $Global:TweakiumChrono } else { [System.Diagnostics.Stopwatch]::StartNew() }
# « 1 réglage », « 3 réglages » : jamais de « réglage(s) ».
function Get-Pluriel([int]$n, [string]$un, [string]$plusieurs) { if ($n -gt 1) { "$n $plusieurs" } else { "$n $un" } }

function Write-Chrono([string]$Etape) { Write-Host ('  [{0,6} ms] {1}' -f $Script:Chrono.ElapsedMilliseconds, $Etape) -ForegroundColor DarkGray }
Write-Chrono 'script lu'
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

# ---------------------------------------------------------------------------
# 4 bis. Vérifications : comment l'appli lit l'état RÉEL d'un réglage, à chaque lancement (app\Detection.cs).
#    Un réglage peut avoir « Verifier = @( ... ) » : la liste de ce qui doit être vrai sur le PC pour qu'il soit
#    « Déjà fait » (par Windows, un autre outil, un script…). Sans « Verifier », ses propres valeurs de registre et
#    services servent de vérification, même s'il lance aussi une commande. « Verifier = 'Aucun' » : rien à lire
#    (action ponctuelle). « VerifierAussi = @( ... ) » : autre façon d'être déjà fait (ex. le réglage de Windows).
#    Une vérification de registre est un RegVal, avec en option : Parmi (valeurs acceptées), Min, Max (nombres ;
#    Min = 'RAMKO' : la mémoire du PC en Ko), Contient (texte), SiAbsente ($true : une valeur absente compte comme faite).
# ---------------------------------------------------------------------------
function VerifValeur([string]$Chemin, [string]$Nom) { @{ Sorte = 'Valeur'; Chemin = $Chemin; Nom = $Nom } }                 # la valeur existe (n'importe quelle donnée)
function VerifCle([string]$Chemin, [bool]$Existe = $true) { @{ Sorte = 'Cle'; Chemin = $Chemin; Existe = $Existe } }       # la clé existe (ou pas)
function VerifBits([string]$Chemin, [string]$Nom, [long]$Masque, [long]$Valeur) { @{ Sorte = 'Bits'; Chemin = $Chemin; Nom = $Nom; Masque = $Masque; Valeur = $Valeur } }
function VerifOctet([string]$Chemin, [string]$Nom, [int]$Octet, [int]$Masque, [int]$Valeur) { @{ Sorte = 'Octet'; Chemin = $Chemin; Nom = $Nom; Octet = $Octet; Masque = $Masque; Valeur = $Valeur } }
function VerifService([string]$Nom, [int]$Start, [bool]$SiAbsent = $true) { @{ Sorte = 'Service'; Nom = $Nom; Start = $Start; SiAbsente = $SiAbsent } }
function VerifAlim([string]$SousGroupe, [string]$Reglage, [int]$Valeur) { @{ Sorte = 'Alim'; SousGroupe = $SousGroupe; Reglage = $Reglage; Valeur = $Valeur } }   # plan actif, sur secteur
function VerifPlan([string]$Base) { @{ Sorte = 'Plan'; Base = $Base } }                                                     # plan actif = ce plan (ou une copie)
function VerifFonction([string]$Nom, [bool]$Active = $true) { @{ Sorte = 'Fonction'; Nom = $Nom; Active = $Active } }       # fonction facultative de Windows
function VerifTache([string]$Chemin, [bool]$Active = $false) { @{ Sorte = 'Tache'; Chemin = $Chemin; Active = $Active } }   # tâche planifiée (absente = désactivée)
function VerifFichier([string]$Chemin, [bool]$Existe = $true) { @{ Sorte = 'Fichier'; Chemin = $Chemin; Existe = $Existe } } # fichier ou dossier (%variables% acceptées)
function VerifHosts([string[]]$Domaines, [double]$Part = 0.8) { @{ Sorte = 'Hosts'; Domaines = @($Domaines); Part = $Part } } # domaines bloqués dans le fichier hosts
function VerifPareFeu([string]$Texte) { @{ Sorte = 'PareFeu'; Texte = $Texte } }                                           # une règle du pare-feu contient ce texte
function VerifBcd([string]$Objet, [string]$Element, [long]$Valeur) { @{ Sorte = 'Bcd'; Objet = $Objet; Element = $Element; Valeur = $Valeur } }   # démarrage (bcdedit)
function VerifAppx([string]$Motif, [bool]$Presente = $false) { @{ Sorte = 'Appx'; Motif = $Motif; Presente = $Presente } }
function VerifWmi([string]$Espace, [string]$Requete, [string]$Propriete, $Valeur, [bool]$SiAucun = $false) { @{ Sorte = 'Wmi'; Espace = $Espace; Requete = $Requete; Propriete = $Propriete; Valeur = $Valeur; SiAucun = $SiAucun } }
function VerifAcl([string]$Chemin) { @{ Sorte = 'Acl'; Chemin = $Chemin } }                                                 # refus pour « Tout le monde » sur ce fichier ou dossier
function VerifListe([string]$Chemin, [string]$Motif) { @{ Sorte = 'Liste'; Chemin = $Chemin; Motif = $Motif } }             # une valeur de la clé ressemble au motif (* accepté)
function VerifProcessus([string]$Nom, [bool]$Existe = $true) { @{ Sorte = 'Processus'; Nom = $Nom; Existe = $Existe } }
function VerifDns([string]$Primaire) { @{ Sorte = 'Dns'; Primaire = $Primaire } }                                           # DNS de la carte réseau connectée
function VerifFlags([string]$Fichier, [string[]]$Flags) { @{ Sorte = 'Flags'; Fichier = $Fichier; Flags = @($Flags) } }     # flags d'un navigateur (Local State)
function VerifSouris { @{ Sorte = 'Souris' } }                                                                               # accélération coupée en ce moment (SPI_GETMOUSE)
function VerifOu { @{ Sorte = 'Ou'; Liste = @($args) } }                                                                     # une seule suffit
function VerifTous { @{ Sorte = 'Tous'; Liste = @($args) } }                                                                 # toutes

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
    if (-not $Script:Natif) { $Script:Natif = 'Tweakium.Natif' -as [type] }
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

# Petites icônes posées sur les autres (flèche des raccourcis, flèches bleues des fichiers compressés) : pour les
# retirer, la valeur de « Shell Icons » pointe sur une icône vraiment transparente. L'icône « vide » de Windows
# (shell32.dll,-50, utilisée jusqu'à Tweakium 1.0) ne l'est pas : l'explorateur finit par la dessiner en carré
# noir sur les icônes du Bureau, même après un redémarrage de l'explorateur. Le fichier va dans le dossier de
# Windows (comme chez Winaero) : il ne part pas avec les données de Tweakium, et une valeur qui pointe sur un
# fichier disparu donne aussi des carrés.
$Script:CleIconesShell = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Shell Icons'
$Script:IconeVide = Join-Path $env:windir 'Tweakium-blank.ico'
$Script:IconeVideValeur = $Script:IconeVide + ',0'
$Script:CacheIconesDemande = $false   # mis à $true par ces réglages : Restart-Explorateur vide alors le cache des icônes

# Icône de 16 à 256 pixels en 32 bits, invisible par tous les chemins de dessin de Windows :
# - un pixel a une transparence de 1 sur 255 (invisible), les autres 0. Une icône dont TOUS les pixels sont à 0
#   (comme shell32.dll,-50) est prise par Windows pour une vieille icône sans couche de transparence : il passe alors
#   par le masque, et si le masque se perd (cache des icônes), le noir des pixels s'affiche, d'où les carrés noirs ;
# - le masque est à 1 (transparent) partout, pour les programmes qui ne lisent pas la transparence.
# Écrite seulement si elle manque ou a changé ; renvoie $true quand le fichier a été écrit.
function New-IconeVide {
    if ($Script:Simulation) { return }
    $tailles = 16, 20, 24, 32, 40, 48, 64, 256
    $images = New-Object System.Collections.Generic.List[byte[]]
    foreach ($n in $tailles) {
        $pixels = $n * $n * 4                                         # bleu, vert, rouge, alpha
        $masque = [int][math]::Ceiling($n / 32.0) * 4 * $n            # lignes de 32 bits
        $b = New-Object byte[] (40 + $pixels + $masque)
        [BitConverter]::GetBytes([int]40).CopyTo($b, 0)              # en-tête BITMAPINFOHEADER
        [BitConverter]::GetBytes([int]$n).CopyTo($b, 4)
        [BitConverter]::GetBytes([int]($n * 2)).CopyTo($b, 8)        # hauteur doublée : image + masque
        [BitConverter]::GetBytes([int16]1).CopyTo($b, 12)
        [BitConverter]::GetBytes([int16]32).CopyTo($b, 14)
        [BitConverter]::GetBytes([int]($pixels + $masque)).CopyTo($b, 20)
        $b[40 + $pixels - 1] = 1                                      # dernier pixel : alpha 1 sur 255
        for ($i = 40 + $pixels; $i -lt $b.Length; $i++) { $b[$i] = 0xFF }
        $images.Add($b)
    }
    $ms = New-Object System.IO.MemoryStream
    $w = New-Object System.IO.BinaryWriter $ms
    $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$tailles.Count)
    $position = 6 + 16 * $tailles.Count
    for ($k = 0; $k -lt $tailles.Count; $k++) {
        $c = if ($tailles[$k] -ge 256) { 0 } else { $tailles[$k] }   # 0 = 256 pixels
        $w.Write([byte]$c); $w.Write([byte]$c); $w.Write([byte]0); $w.Write([byte]0)
        $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$images[$k].Length); $w.Write([uint32]$position)
        $position += $images[$k].Length
    }
    foreach ($b in $images) { $w.Write($b) }
    $w.Flush()
    $octets = $ms.ToArray()
    if (Test-Path -LiteralPath $Script:IconeVide) {
        $deja = [System.IO.File]::ReadAllBytes($Script:IconeVide)
        if ($deja.Length -eq $octets.Length -and [Convert]::ToBase64String($deja) -eq [Convert]::ToBase64String($octets)) { return $false }
    }
    [System.IO.File]::WriteAllBytes($Script:IconeVide, $octets)
    return $true
}

# Appliquer d'un de ces réglages : la valeur vient d'être écrite. Sans le fichier, elle pointerait sur une icône
# absente (carrés noirs) : elle est alors remise comme avant tout de suite, et le réglage échoue.
function Add-IconeVide([string]$Id) {
    try { [void](New-IconeVide) }
    catch {
        if ($Script:Etat.ContainsKey($Id)) { foreach ($s in @($Script:Etat[$Id].Registre)) { if ($s) { try { Restore-ValeurRegistre $s } catch { } } } }
        throw "icône transparente impossible à écrire dans $($Script:IconeVide) : $($_.Exception.Message)"
    }
    $Script:CacheIconesDemande = $true
}

# Annuler ou remettre comme Windows : le fichier part quand plus aucune valeur de « Shell Icons » ne s'en sert.
function Remove-IconeVideSiInutile {
    $Script:CacheIconesDemande = $true
    if ($Script:Simulation) { return }
    $cle = Get-Item -LiteralPath $Script:CleIconesShell -ErrorAction SilentlyContinue
    if ($cle) {
        foreach ($n in $cle.GetValueNames()) {
            if ([string]$cle.GetValue($n, '', 'DoNotExpandEnvironmentNames') -like '*Tweakium-blank.ico*') { return }
        }
    }
    Remove-Item -LiteralPath $Script:IconeVide -Force -ErrorAction SilentlyContinue
}

# L'explorateur vient d'être arrêté (Windows le relance tout seul) : ses fichiers de cache d'icônes ne sont plus
# ouverts. Sans ce ménage, il peut garder les anciennes images (dont les carrés noirs) d'un redémarrage à l'autre.
function Clear-CacheIcones($Processus) {
    foreach ($p in @($Processus)) { try { [void]$p.WaitForExit(5000) } catch { } }
    $fichiers = @(Get-ChildItem -LiteralPath (Join-Path $env:LOCALAPPDATA 'Microsoft\Windows\Explorer') -Filter 'iconcache_*.db' -Force -ErrorAction SilentlyContinue)
    $ancien = Join-Path $env:LOCALAPPDATA 'IconCache.db'
    if (Test-Path -LiteralPath $ancien) { $fichiers += Get-Item -LiteralPath $ancien -Force }
    $effaces = 0
    foreach ($f in $fichiers) { try { Remove-Item -LiteralPath $f.FullName -Force -ErrorAction Stop; $effaces++ } catch { } }
    try { & "$env:windir\System32\ie4uinit.exe" -show | Out-Null } catch { }
    if ($effaces) { Write-Journal 'Cache des icônes vidé : l''explorateur les redessine.' }
}

# Au démarrage, pour ces réglages appliqués par Tweakium :
# - Tweakium 1.0 et avant les faisait pointer sur shell32.dll,-50 : ils passent une fois sur la vraie icône
#   transparente ; ce qui était là avant reste sauvé dans etat.json (l'annulation le remet) ;
# - l'icône de Tweakium manque ou date d'une version d'essai : elle est réécrite.
function Update-IconesVides {
    if ($Script:Simulation) { return }
    $cle = Get-Item -LiteralPath $Script:CleIconesShell -ErrorAction SilentlyContinue
    if (-not $cle) { return }
    $anciennes = 0; $refaite = $false
    foreach ($r in @(@('WA_FlecheRaccourci', '29'), @('WA_FlechesCompresses', '179'))) {
        if (-not $Script:Etat.ContainsKey($r[0])) { continue }
        $v = [string]$cle.GetValue($r[1], '', 'DoNotExpandEnvironmentNames')
        if ($v -like '*shell32.dll,-50') {
            [void](New-IconeVide)
            Set-ValeurRegistre $Script:CleIconesShell $r[1] $Script:IconeVideValeur 'String'
            $anciennes++
        }
        elseif ($v -like '*Tweakium-blank.ico*' -and (New-IconeVide)) { $refaite = $true }
    }
    if ($anciennes) { Write-Journal 'Flèches des icônes : l''ancienne icône vide de Windows, qui donnait des carrés noirs, est remplacée par une vraie icône transparente.' 'OK' }
    elseif ($refaite) { Write-Journal 'Flèches des icônes : l''icône transparente de Tweakium est réécrite.' 'OK' }
    else { return }
    $Script:CacheIconesDemande = $true
    Restart-Explorateur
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
    # Dans le .exe : le script tourne caché et son texte va dans le journal du bas (questions dans une fenêtre de Tweakium).
    if ($Global:TweakiumSilencieux) { $Global:TweakiumSilencieux.Invoke($Titre, $Code); return }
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
    # Plusieurs motifs séparés par des virgules (lot d'applis) : présente si au moins une l'est.
    foreach ($m in ($Nom -split ',')) {
        $m = $m.Trim()
        if ($m -and @($Script:AppxListe | Where-Object { $_ -like $m }).Count -gt 0) { return $true }
    }
    return $false
}

# ---------------------------------------------------------------------------
# 6. Catalogues (dossier « catalogue »)
# ---------------------------------------------------------------------------
$fichiersCatalogue = 'MesReglages', 'WinUtil-Fonctions', 'WinUtil', 'DNS', 'WinUtil-Extras', 'Capet', 'Winaero', 'ThisIsWin11', 'WindowsSpyBlocker', 'Services', 'Ultimate', 'Logiciels', 'Themes', 'Navigateurs', 'Win11Debloat', 'Apercus', 'Textes', 'TextesCourts', 'Explorateur', 'EffetsVisuels'
# Réglages rendus inutiles par un autre : Id -> @{ Si = Ids qui le rendent inutile ; Note = la phrase affichée }.
# Rempli par les catalogues (ex. Explorateur.ps1) ; l'interface grise la ligne et affiche la note.
$Script:Inutiles = [ordered]@{}
# Lots éclatés : Id du lot -> lignes qui font chacune une partie du lot (ex. EffetsVisuels.ps1). Le lot est masqué,
# ses sources passent à ces lignes et les profils qui le citaient les prennent à sa place.
$Script:Eclates = @{}
# Facultatifs : s'ils manquent, Tweakium démarre quand même.
$fichiersFacultatifs = @('Navigateurs', 'Win11Debloat', 'TextesCourts', 'Explorateur', 'EffetsVisuels')
foreach ($nomFichier in $fichiersCatalogue) {
    $chemin = "catalogue\$nomFichier.ps1"
    try {
        if ($Script:Integre) {
            $texte = Get-TexteInterne $chemin
            if ($null -eq $texte) {
                if ($fichiersFacultatifs -contains $nomFichier) { continue }
                throw 'fichier absent du .exe'
            }
            . ([scriptblock]::Create($texte))
        } else {
            $chemin = Join-Path $Script:Racine $chemin
            if (-not (Test-Path -LiteralPath $chemin) -and $fichiersFacultatifs -contains $nomFichier) { continue }
            . $chemin
        }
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
foreach ($t in @($Script:ReglagesUltimate)) { if ($t) { $t.Source = 'Ultimate' } }   # réglages d'Ultimate repris en interrupteurs
foreach ($t in $Script:CatalogueWinUtil) { $t.Source = 'WinUtil' }
foreach ($t in $Script:CatalogueCapet)   { $t.Source = 'CAPET' }
foreach ($t in $Script:CatalogueWinaero) { $t.Source = 'Winaero' }
foreach ($t in $Script:CatalogueThisIsWin11) { $t.Source = 'ThisIsWin11' }
foreach ($t in $Script:CatalogueWindowsSpyBlocker) { $t.Source = 'WindowsSpyBlocker' }
foreach ($t in $Script:CatalogueWin11Debloat) { $t.Source = 'Win11Debloat' }
foreach ($t in $Script:TweaksServices)   { $t.Source = 'Services' }
$Script:TousReglages = @(@($Script:Tweaks) + @($Script:CatalogueWinUtil) + @($Script:CatalogueCapet) + @($Script:CatalogueWinaero) + @($Script:CatalogueThisIsWin11) + @($Script:CatalogueWindowsSpyBlocker) + @($Script:CatalogueWin11Debloat) | Where-Object { $_ -is [hashtable] -and $_.Id })

# Textes simples (catalogue\Textes.ps1) : titre plus clair (N), ce que c'est (L), pour qui (P), ce que tu perds (R).
# Les textes d'origine des sources restent dans Description et Risque (pour l'avant/après des captures).
if ($Script:TextesClairs) {
    foreach ($t in @($Script:TousReglages) + @($Script:TweaksServices)) {
        $x = $Script:TextesClairs[[string]$t.Id]
        if (-not $x) { continue }
        if ($x.N) { $t.NomOrigine = $t.Nom; $t.Nom = $x.N }
        if ($x.L) { $t.Ligne = $x.L }
        if ($x.P) { $t.Pour = $x.P }
        if ($x.R) { $t.Perds = $x.R }
    }
    foreach ($s in $Script:ServicesAGarder) {
        $x = $Script:TextesClairs['SVC_' + $s.Nom]
        if (-not $x) { continue }
        if ($x.L) { $s.Description = $x.L }
        if ($x.R) { $s.Casse = $x.R }
    }
    foreach ($u in $Script:CatalogueUltimate) {
        $x = $Script:TextesClairs['ULT:' + $u.Fichier]
        if (-not $x) { continue }
        if ($x.N) { $u.Nom = $x.N }
        if ($x.L) { $u.Ligne = $x.L }
        if ($x.P) { $u.Pour = $x.P }
    }
}
# Textes courts (catalogue\TextesCourts.ps1) : une phrase d'une ligne (C) et, parfois, un nom plus court (N).
# Le nom d'avant reste dans NomOrigine (recherche et captures « avant »).
if ($Script:TextesCourts) {
    foreach ($t in @($Script:TousReglages) + @($Script:TweaksServices)) {
        $x = $Script:TextesCourts[[string]$t.Id]
        if (-not $x) { continue }
        if ($x.C) { $t.Court = $x.C }
        if ($x.N) { if (-not $t.NomOrigine) { $t.NomOrigine = $t.Nom }; $t.Nom = $x.N }
    }
    foreach ($s in $Script:ServicesAGarder) {
        $x = $Script:TextesCourts['SVC_' + $s.Nom]
        if ($x -and $x.C) { $s.Court = $x.C }
    }
}
# Garde-fou : un réglage sans niveau valide passe en orange (confirmation demandée).
foreach ($t in ($Script:TousReglages + @($Script:TweaksServices))) { if (@('S', 'A', 'C') -notcontains [string]$t.Niveau) { $t.Niveau = 'A' } }
foreach ($u in $Script:CatalogueUltimate) { if (@('S', 'A', 'C') -notcontains [string]$u.Niveau) { $u.Niveau = 'A' } }
# Règle pour les joueurs : un réglage qui peut casser l'Alt+Tab ou les overlays en jeu (« AltTab = $true » dans le
# catalogue) n'est jamais conseillé. Il est rouge (je demande toujours avant, jamais allumé d'office ni par
# « Activer les réglages sans risque »), et il n'entre dans aucun préréglage ni aucun profil (voir plus bas).
foreach ($t in ($Script:TousReglages + @($Script:TweaksServices))) { if ($t.AltTab) { $t.Niveau = 'C'; $t.Presets = @() } }
# Réglages au choix (goût ou choix personnel, liste dans Themes.ps1) : jamais allumés par « Activer les réglages sans risque ».
if ($Script:AuChoix) {
    foreach ($t in $Script:TousReglages) {
        if (-not $t -or -not $t.Id) { continue }
        foreach ($m in $Script:AuChoix) { if ([string]$t.Id -like $m) { $t.AuChoix = $true; break } }
    }
}
$Script:ParId = @{}
foreach ($t in ($Script:TousReglages + @($Script:TweaksServices))) { $t.Sources = @($t.Source); $Script:ParId[$t.Id] = $t }
# Les sources ne s'affichent plus à l'écran (elles sont dans la page Crédits).
$Script:MotifSource = '\s*\((Winaero|CAPET|WinUtil|Ultimate|ThisIsWin11|WindowsSpyBlocker|Win11Debloat)\)\s*$'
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
    elseif ($T.Id -like 'NAV_Brave_*' -and -not (Test-AppliInstallee '^Brave')) { $raison = 'Brave n''est pas installé.' }
    elseif ($T.Id -like 'NAV_Edge_*' -and -not (Test-AppliInstallee '^Microsoft Edge$')) { $raison = 'Microsoft Edge n''est pas installé.' }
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

if (-not $Moteur) { Start-DetectionMateriel }

# Vérification de l'état réel (Get-Verifier) : les valeurs et services PROPRES à chaque réglage, gardés avant les
# fusions. Une ligne fusionnée fait aussi les valeurs de l'autre outil, mais elle est « déjà faite » dès que son effet
# est là : exiger en plus les valeurs de l'autre outil la faisait passer pour « pas faite » chez presque tout le monde.
foreach ($t in @($Script:TousReglages) + @($Script:TweaksServices)) {
    if ($t -isnot [hashtable] -or $t.ContainsKey('RegistrePropre')) { continue }
    $t.RegistrePropre = @(@($t.Registre) | Where-Object { $_ })
    $t.ServicesPropres = @(@($t.Services) | Where-Object { $_ })
}

# Fusions : le réglage gardé reçoit aussi les valeurs de registre, les services et les scripts de l'autre.
foreach ($id in @($Script:Fusions.Keys)) {
    $masque = $Script:ParId[$id]; $garde = $Script:ParId[$Script:Fusions[$id]]
    if (-not $masque -or -not $garde) { continue }
    $masque.Masque = $true
    if ($garde.Sources -notcontains $masque.Source) { $garde.Sources += $masque.Source }
    $vus = @{}
    foreach ($o in @($garde.Registre)) { if ($o) { $vus[("$($o.Chemin)|$($o.Nom)").ToLower()] = $true } }
    $ajout = @(@($masque.Registre) | Where-Object { $_ -and -not $vus.ContainsKey(("$($_.Chemin)|$($_.Nom)").ToLower()) })
    if ($ajout.Count) { $garde.Registre = @(@($garde.Registre | Where-Object { $_ }) + $ajout) }
    $svcVus = @{}; foreach ($s in @($garde.Services)) { if ($s) { $svcVus[$s.Nom] = $true } }
    $svcAjout = @(@($masque.Services) | Where-Object { $_ -and -not $svcVus.ContainsKey($_.Nom) })
    if ($svcAjout.Count) { $garde.Services = @(@($garde.Services | Where-Object { $_ }) + $svcAjout) }
    if ($masque.Appliquer -or $masque.Fonctions) { $garde.Absorbes = @(@($garde.Absorbes | Where-Object { $_ }) + $masque) }
    if ($masque.Redemarrage) { $garde.Redemarrage = $true }
    if ($masque.Explorateur) { $garde.Explorateur = $true }
    $Script:Doublons[$id] = $Script:Fusions[$id]
}

# Doublons : on garde une seule ligne, qui affiche toutes les sources.
foreach ($id in $Script:Doublons.Keys) {
    $masque = $Script:ParId[$id]; $garde = $Script:ParId[$Script:Doublons[$id]]
    if (-not $masque -or -not $garde) { continue }
    $masque.Masque = $true
    if ($garde.Sources -notcontains $masque.Source) { $garde.Sources += $masque.Source }
}

# Une seule ligne par chose dans toute l'appli.
# 1) Lots de services éclatés : chaque service a sa ligne dans la page Services, avec la source du lot.
foreach ($id in @($Script:Dissous)) {
    $lot = $Script:ParId[$id]
    if (-not $lot) { continue }
    $lot.Masque = $true
    foreach ($s in @($lot.Services)) {
        if (-not $s) { continue }
        $svc = $Script:ParId['SVC_' + $s.Nom]
        if ($svc -and $svc.Sources -notcontains $lot.Source) { $svc.Sources += $lot.Source }
    }
}
# 1 bis) Lots éclatés en plusieurs lignes (ex. les effets visuels : une ligne par case de Windows).
foreach ($id in @($Script:Eclates.Keys)) {
    $lot = $Script:ParId[$id]
    if (-not $lot) { continue }
    $lot.Masque = $true
    foreach ($cible in @($Script:Eclates[$id])) {
        $c = $Script:ParId[$cible]
        if (-not $c) { continue }
        foreach ($src in @($lot.Sources)) { if ($src -and $c.Sources -notcontains $src) { $c.Sources += $src } }
    }
}
# 2) Une valeur faite par deux réglages : elle reste à celui qui la concerne vraiment.
foreach ($id in @($Script:RetraitsServices.Keys)) {
    $t = $Script:ParId[$id]
    if (-not $t) { continue }
    $retires = @($Script:RetraitsServices[$id])
    $t.Services = @(@($t.Services) | Where-Object { $_ -and $retires -notcontains $_.Nom })
}
# 3) Service déjà coupé par un réglage d'une autre page (télémétrie, localisation, indexation…) : seule la ligne du réglage reste.
foreach ($t in $Script:TousReglages) {
    if ($t.Masque) { continue }
    foreach ($s in @($t.Services)) {
        if (-not $s) { continue }
        $svc = $Script:ParId['SVC_' + $s.Nom]
        if ($svc -and -not $svc.Masque) { $svc.Masque = $true; $svc.GerePar = $t.Id }
    }
}

# Moins de pages : Réseau rejoint Confidentialité. L'Explorateur a sa propre page (« Explorateur Windows », 04/12).
$Script:FusionsThemes = @{ 'Réseau' = 'Confidentialité et réseau'; 'Confidentialité' = 'Confidentialité et réseau' }
$Script:IntrosFusion = @{ 'Confidentialité et réseau' = 'Télémétrie, pubs, pistage, connexion et DNS.' }
$nouveauxThemes = [ordered]@{}
foreach ($k in $Script:Themes.Keys) {
    $cible = if ($Script:FusionsThemes.ContainsKey($k)) { $Script:FusionsThemes[$k] } else { $k }
    $th = $Script:Themes[$k]
    if (-not $nouveauxThemes.Contains($cible)) { $nouveauxThemes[$cible] = @{ Glyphe = $th.Glyphe; Intro = $(if ($Script:IntrosFusion.ContainsKey($cible)) { $Script:IntrosFusion[$cible] } else { $th.Intro }); Sections = [ordered]@{} } }
    if ($th.Repliable) { $nouveauxThemes[$cible].Repliable = $true }   # menus repliables (Navigateurs)
    foreach ($sec in $th.Sections.Keys) { $nouveauxThemes[$cible].Sections[$sec] = $th.Sections[$sec] }
}
$Script:Themes = $nouveauxThemes
foreach ($nomProfil in @($Script:Profils.Keys)) {
    $pr = $Script:Profils[$nomProfil]
    $pr.Reglages = @(@($pr.Reglages) | ForEach-Object { if ($Script:Doublons.ContainsKey($_)) { $Script:Doublons[$_] } else { $_ } } |
        ForEach-Object { if ($Script:Eclates.ContainsKey($_)) { $Script:Eclates[$_] } else { $_ } } | Select-Object -Unique |
        Where-Object { -not ($Script:ParId.ContainsKey($_) -and $Script:ParId[$_].AltTab) })   # règle « AltTab » : jamais dans un profil
}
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
    if ($Id -like 'WA_Retirer*') { return 'Explorateur Windows|Menu clic droit' }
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
    if ($statiques.Count -gt 0 -and -not $T.Appliquer -and -not $T.RegistreDynamique -and -not $T.Fonctions -and -not $T.Absorbes) {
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
    # $Nom : un nom d'appli, ou plusieurs motifs séparés par des virgules (lot d'applis, « * » accepté).
    $motifs = @($Nom -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    if ($Script:Simulation) { Write-Journal "  (simulation) désinstallation de $($motifs -join ', ')"; return }
    $trouvees = 0
    $provisionnees = @(Get-AppxProvisionedPackage -Online -ErrorAction SilentlyContinue)
    foreach ($m in $motifs) {
        $paquets = @(Get-AppxPackage -AllUsers -Name $m -ErrorAction SilentlyContinue)
        $trouvees += $paquets.Count
        if ($paquets.Count -eq 0 -and $motifs.Count -eq 1) { Write-Journal "  $m n'est pas installée." }
        foreach ($p in $paquets) {
            try { Remove-AppxPackage -Package $p.PackageFullName -AllUsers -ErrorAction Stop; Write-Journal "  Supprimée : $($p.Name)" }
            catch { Write-Journal "  $($p.Name) : $($_.Exception.Message)" 'Attention' }
        }
        # Empêche aussi sa réinstallation automatique pour les nouveaux comptes.
        foreach ($p in @($provisionnees | Where-Object { $_.DisplayName -like $m })) {
            try { Remove-AppxProvisionedPackage -Online -PackageName $p.PackageName -ErrorAction Stop | Out-Null } catch { }
        }
    }
    if ($trouvees -eq 0 -and $motifs.Count -gt 1) { Write-Journal '  Aucune de ces applis n''est installée.' }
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
    # Vérification propre au réglage, avant toute écriture (ex. : navigateur à fermer). Si elle refuse, rien n'est touché.
    if ($T.Avant) { & $T.Avant }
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
    foreach ($a in @($T.Absorbes)) {
        if (-not $a) { continue }
        $da = @{}; $donnees['Absorbe_' + $a.Id] = $da
        if ($a.Fonctions) { Enable-Fonctions $a $da }
        if (-not $a.Appliquer) { continue }
        if ($Script:Simulation) { Write-Journal "  (simulation) script : $($a.Nom)"; continue }
        if ($a.Id -like 'WU_*') { $ErrorActionPreference = 'Continue' }
        try { $null = & $a.Appliquer $da } catch { Write-Journal "  $($a.Nom) : $($_.Exception.Message)" 'Attention' }
        $ErrorActionPreference = 'Stop'
    }
    if (-not $T.Irreversible) { Save-Etat }
    try { Clear-ValeursLaissees $T } catch { }
    Write-Journal "OK : $($T.Nom)" 'OK'
}

function Undo-Tweak($T) {
    if (-not $Script:Etat.ContainsKey($T.Id)) {
        Write-Journal "« $($T.Nom) » n'a pas été appliqué par l'outil : rien à annuler." 'Attention'
        return
    }
    if ($T.Avant) { & $T.Avant }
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
    foreach ($a in @($T.Absorbes)) {
        if (-not $a -or -not $entree.Donnees) { continue }
        $da = $entree.Donnees.('Absorbe_' + $a.Id)
        if ($null -eq $da) { continue }
        if ($a.Fonctions) { Disable-Fonctions $da }
        if (-not $a.Annuler) { continue }
        if ($Script:Simulation) { Write-Journal "  (simulation) script d'annulation : $($a.Nom)"; continue }
        if ($a.Id -like 'WU_*') { $ErrorActionPreference = 'Continue' }
        try { $null = & $a.Annuler $da } catch { Write-Journal "  $($a.Nom) : $($_.Exception.Message)" 'Attention' }
        $ErrorActionPreference = 'Stop'
    }
    if (-not $Script:Simulation) {
        foreach ($s in $sauvegardes) {
            if ($s -and $s.Nom -eq 'Start' -and $s.Chemin -like '*\Services\*' -and $s.Existait -and [int]$s.Valeur -eq 2) {
                Start-Service -Name (Split-Path -Leaf $s.Chemin) -ErrorAction SilentlyContinue
            }
        }
    }
    $Script:Etat.Remove($T.Id)
    Save-Etat
    try { Set-ValeursLaissees $T } catch { }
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
    $cache = $Script:CacheIconesDemande
    $Script:CacheIconesDemande = $false
    Write-Journal 'Redémarrage de l''explorateur pour afficher les changements...'
    $avant = @(Get-Process -Name explorer -ErrorAction SilentlyContinue)
    Stop-Process -Name explorer -Force -ErrorAction SilentlyContinue
    if ($cache) { Clear-CacheIcones $avant }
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
# $PointUneFois : un seul point de restauration par session (interrupteurs directs, un réglage à la fois).
function Invoke-Selection([object[]]$Liste, [scriptblock]$Confirmer, [scriptblock]$Choisir, [bool]$PointUneFois = $false) {
    $Script:DerniersFaits = New-Object System.Collections.Generic.List[string]   # ce qui a vraiment été appliqué (interrupteurs directs)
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

    if ($PointUneFois -and $Script:PointSession) {
        Write-Journal 'Point de restauration déjà fait pendant cette session.'
    } elseif (New-PointRestauration) {
        $Script:PointSession = $true
    } else {
        if (-not (& $Confirmer "Le point de restauration n'a pas pu être créé.`nLes réglages annulables le restent un par un.`n`nContinuer quand même ?")) {
            Write-Journal 'Arrêt : rien n''a été modifié.' 'Attention'
            return
        }
        if ($PointUneFois) { $Script:PointSession = $true }
    }
    $Script:ExplorateurDemande = $false
    $erreurs = 0; $redemarrage = $false; $explorateur = $false
    foreach ($t in $Liste) {
        try {
            Invoke-Tweak $t
            $Script:DerniersFaits.Add([string]$t.Id)
            if ($t.Redemarrage) { $redemarrage = $true }
            if ($t.Explorateur) { $explorateur = $true }
        } catch {
            $erreurs++
            Write-Journal "ÉCHEC : $($t.Nom) : $($_.Exception.Message). Tu peux cliquer sur Annuler pour remettre ce qui a été modifié." 'Erreur'
        }
    }
    if ($explorateur -or $Script:ExplorateurDemande) { Restart-Explorateur }
    Write-Journal ("Terminé : {0}, {1}." -f (Get-Pluriel $Liste.Count 'réglage' 'réglages'), $(if ($erreurs) { Get-Pluriel $erreurs 'erreur' 'erreurs' } else { 'aucune erreur' })) $(if ($erreurs) { 'Attention' } else { 'OK' })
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
    if ($Global:TweakiumSilencieuxFichier) { $Global:TweakiumSilencieuxFichier.Invoke("Ultimate : $($U.Nom)", $chemin); return }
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
    $ids = @(__IDS__); $k = 0
    foreach ($i in $ids) {
        $k++
        # Barre de Tweakium : le logiciel en cours ; winget affiche ensuite son téléchargement (« 45 MB / 100 MB »).
        Write-Progress -Activity 'winget' -Status ('{0} ({1} sur {2})' -f $i, $k, $ids.Count)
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

# Lignes masquées (doublons, lots éclatés, services gérés ailleurs) : ce qu'elles ont fait passe sur la ligne
# gardée, pour que l'état affiché soit le même partout et que l'interrupteur de cette ligne sache l'annuler.
# Une valeur n'est reportée que si la ligne gardée est entièrement couverte ; sinon elle reste sur l'ancienne
# ligne (annulable par « Tout annuler »).
function Update-EtatLignesGardees {
    $proprietaires = @{}   # « chemin|nom » -> réglages visibles qui écrivent cette valeur
    $cles = @{}            # Id -> clés de toutes ses valeurs
    foreach ($t in @($Script:TousReglages) + @($Script:TweaksServices)) {
        if (-not $t -or $t.Masque -or $t.Irreversible -or $t.Appliquer -or $t.Fonctions -or $t.Absorbes -or $t.RegistreDynamique -or $t.Appx) { continue }
        $k = @()
        foreach ($o in @($t.Registre)) { if ($o) { $k += ("$($o.Chemin)|$($o.Nom)").ToLower() } }
        foreach ($s in @($t.Services)) { if ($s) { $k += ("HKLM:\SYSTEM\CurrentControlSet\Services\$($s.Nom)|Start").ToLower() } }
        if ($k.Count -eq 0) { continue }
        $cles[$t.Id] = $k
        foreach ($c in $k) {
            if (-not $proprietaires.ContainsKey($c)) { $proprietaires[$c] = New-Object System.Collections.ArrayList }
            [void]$proprietaires[$c].Add($t.Id)
        }
    }
    $faits = 0
    foreach ($id in @($Script:Etat.Keys)) {
        $t = $Script:ParId[$id]
        if ($t -and -not $t.Masque) { continue }
        $entree = $Script:Etat[$id]
        if (-not $entree) { continue }
        $restent = New-Object System.Collections.ArrayList
        $parCible = @{}
        foreach ($s in @($entree.Registre)) {
            if (-not $s) { continue }
            $c = ("$($s.Chemin)|$($s.Nom)").ToLower()
            $cible = $null
            if ($proprietaires.ContainsKey($c)) { $cible = @($proprietaires[$c] | Sort-Object { $cles[$_].Count })[0] }
            if ($cible) {
                if (-not $parCible.ContainsKey($cible)) { $parCible[$cible] = New-Object System.Collections.ArrayList }
                [void]$parCible[$cible].Add($s)
            } else { [void]$restent.Add($s) }
        }
        foreach ($cible in @($parCible.Keys)) {
            $ancienne = $Script:Etat[$cible]
            $dateAncienne = if ($ancienne) { [string]$ancienne.Date } else { '' }
            $plusVieux = (-not $ancienne) -or ([string]$entree.Date -lt $dateAncienne)
            $valeurs = [ordered]@{}
            if ($ancienne) { foreach ($s in @($ancienne.Registre)) { if ($s) { $valeurs[("$($s.Chemin)|$($s.Nom)").ToLower()] = $s } } }
            # La valeur d'origine est celle sauvée en premier.
            foreach ($s in $parCible[$cible]) {
                $c = ("$($s.Chemin)|$($s.Nom)").ToLower()
                if (-not $valeurs.Contains($c) -or $plusVieux) { $valeurs[$c] = $s }
            }
            $manque = @($cles[$cible] | Where-Object { -not $valeurs.Contains($_) })
            if ($manque.Count) { foreach ($s in $parCible[$cible]) { [void]$restent.Add($s) }; continue }
            $date = if ($plusVieux) { [string]$entree.Date } else { $dateAncienne }
            $donnees = if ($ancienne -and $ancienne.Donnees) { $ancienne.Donnees } else { @{} }
            $Script:Etat[$cible] = [pscustomobject]@{ Date = $date; Registre = @($valeurs.Values); Donnees = $donnees }
            $faits++
        }
        $donneesVides = $true
        if ($entree.Donnees -is [hashtable]) { $donneesVides = $entree.Donnees.Count -eq 0 }
        elseif ($entree.Donnees) { $donneesVides = @($entree.Donnees.PSObject.Properties).Count -eq 0 }
        if ($restent.Count -eq 0 -and $donneesVides) { $Script:Etat.Remove($id) }
        elseif ($restent.Count -ne @($entree.Registre | Where-Object { $_ }).Count) { $entree.Registre = @($restent) }
    }
    if ($faits) {
        Save-Etat
        Write-Journal ("Doublons regroupés : {0} ce que faisaient des lignes en double." -f $(if ($faits -gt 1) { "$faits lignes reprennent" } else { "$faits ligne reprend" }))
    }
}
# ----- Tes choix ne sont jamais « défaits par Windows » ---------------------------------------------------------
# Toutes les valeurs du registre qu'une ligne touche (« chemin|nom » en minuscules), y compris ses valeurs de base
# de Windows et le démarrage de ses services. Calculé une fois par ligne (le catalogue ne change pas).
$Script:ClesParId = @{}
function Get-ClesReglage($T) {
    if (-not $T) { return ,@() }
    if ($T.Id -and $Script:ClesParId.ContainsKey($T.Id)) { return ,$Script:ClesParId[$T.Id] }
    $k = New-Object System.Collections.Generic.HashSet[string]
    foreach ($o in @($T.Registre) + @($T.Defaut)) { if ($o -and $o.Chemin) { [void]$k.Add(("$($o.Chemin)|$($o.Nom)").ToLowerInvariant()) } }
    foreach ($s in @($T.Services)) { if ($s -and $s.Nom) { [void]$k.Add(("HKLM:\SYSTEM\CurrentControlSet\Services\$($s.Nom)|Start").ToLowerInvariant()) } }
    $r = @($k)
    if ($T.Id) { $Script:ClesParId[$T.Id] = $r }
    return ,$r
}

# Une ligne éteinte dans Tweakium (annulée, ou remise comme Windows de base) change des valeurs que d'autres lignes
# appliquées avaient aussi écrites. C'est ton choix, pas Windows : ces valeurs-là sont notées « Laisses » sur ces
# lignes. La surveillance ne les regarde plus (app\Surveillance.cs) et « Le remettre » n'y touche pas.
# Elles redeviennent surveillées quand la ligne est refaite (son entrée de etat.json est alors réécrite).
function Set-ValeursLaissees($T) {
    $cles = Get-ClesReglage $T
    if (-not $cles.Count) { return }
    $miennes = New-Object System.Collections.Generic.HashSet[string] (,[string[]]$cles)
    $change = $false
    foreach ($id in @($Script:Etat.Keys)) {
        if ($id -eq $T.Id) { continue }
        $autre = $Script:ParId[$id]
        $entree = $Script:Etat[$id]
        if (-not $autre -or -not $entree) { continue }
        $siennes = Get-ClesReglage $autre
        $communes = @($siennes | Where-Object { $miennes.Contains($_) })
        if (-not $communes.Count) { continue }
        $deja = @($entree.Laisses | Where-Object { $_ })
        $tout = @(@($deja) + $communes | Select-Object -Unique)
        if ($tout.Count -eq $deja.Count) { continue }
        $entree | Add-Member -NotePropertyName Laisses -NotePropertyValue $tout -Force
        $change = $true
    }
    if ($change) { Save-Etat }
}

# Tu rallumes une ligne : ses valeurs sont de nouveau voulues. Les lignes qui les avaient « laissées » les surveillent
# à nouveau : si Windows les défait ensuite, c'est signalé.
function Clear-ValeursLaissees($T) {
    $cles = Get-ClesReglage $T
    if (-not $cles.Count) { return }
    $miennes = New-Object System.Collections.Generic.HashSet[string] (,[string[]]$cles)
    $change = $false
    foreach ($id in @($Script:Etat.Keys)) {
        if ($id -eq $T.Id) { continue }
        $entree = $Script:Etat[$id]
        if (-not $entree -or -not $entree.Laisses) { continue }
        $deja = @($entree.Laisses | Where-Object { $_ })
        $reste = @($deja | Where-Object { -not $miennes.Contains([string]$_) })
        if ($reste.Count -eq $deja.Count) { continue }
        if ($reste.Count) { $entree.Laisses = $reste } else { $entree.PSObject.Properties.Remove('Laisses') }
        $change = $true
    }
    if ($change) { Save-Etat }
}

# Lot appliqué par une ancienne version puis éclaté en plusieurs lignes ($Script:Eclates, ex. « Couper les effets
# visuels de Windows ») : ce qu'il a fait passe aux lignes qui le font encore sur ce PC, avec les valeurs d'origine
# qu'il avait gardées. Ce qui n'est plus en place (changé depuis, par toi ou par Windows) n'est plus à Tweakium.
# Le lot lui-même est masqué : il n'est plus surveillé et son « Annuler » ne remet plus que ce qui lui reste.
function Update-EtatLotsEclates {
    foreach ($lotId in @($Script:Eclates.Keys)) {
        $entree = $Script:Etat[$lotId]
        if (-not $entree -or ($entree.Donnees -and $entree.Donnees.Eclate)) { continue }
        $repris = 0
        $sauvees = @{}
        foreach ($s in @($entree.Registre)) { if ($s) { $sauvees[("$($s.Chemin)|$($s.Nom)").ToLowerInvariant()] = $s } }
        # UserPreferencesMask d'avant le lot (gardé par son « Appliquer ») : l'état d'avant de chaque case.
        $masqueAvant = if ($entree.Donnees -and $entree.Donnees.Masque) { @($entree.Donnees.Masque | ForEach-Object { [int]$_ }) } else { $null }
        $retirees = @{}
        foreach ($cible in @($Script:Eclates[$lotId])) {
            $c = $Script:ParId[$cible]
            if (-not $c) { continue }
            $octet = @($c.Verifier | Where-Object { $_ -is [hashtable] -and $_.Sorte -eq 'Octet' })[0]
            $cles = @(foreach ($o in @($c.Registre)) { if ($o) { ("$($o.Chemin)|$($o.Nom)").ToLowerInvariant() } })
            foreach ($k in $cles) { $retirees[$k] = $true }
            if ($Script:Etat.ContainsKey($cible)) { continue }
            $enPlace = $false; $registre = @(); $donnees = @{}
            if ($cles.Count) {
                # Ligne faite par des valeurs : seulement celles que le lot avait écrites et qui sont encore en place.
                $enPlace = $true
                foreach ($o in @($c.Registre)) {
                    $k = ("$($o.Chemin)|$($o.Nom)").ToLowerInvariant()
                    if (-not $sauvees.ContainsKey($k) -or -not (Test-Operation $o)) { $enPlace = $false; break }
                    $registre += $sauvees[$k]
                }
            } elseif ($octet) {
                # Case de UserPreferencesMask : le bit du lot (0 = effet coupé) doit être encore là.
                $m = (Get-ItemProperty -LiteralPath $octet.Chemin -Name $octet.Nom -ErrorAction SilentlyContinue).($octet.Nom)
                $enPlace = $m -and $m.Length -gt $octet.Octet -and (($m[$octet.Octet] -band $octet.Masque) -eq $octet.Valeur)
                if ($masqueAvant -and $masqueAvant.Count -gt $octet.Octet) { $donnees.Avant = [int](($masqueAvant[$octet.Octet] -band $octet.Masque) -ne 0) }
            }
            if (-not $enPlace) { continue }
            $Script:Etat[$cible] = [pscustomobject]@{ Date = [string]$entree.Date; Registre = @($registre); Donnees = $donnees }
            $repris++
        }
        $reste = @(@($entree.Registre) | Where-Object { $_ -and -not $retirees.ContainsKey(("$($_.Chemin)|$($_.Nom)").ToLowerInvariant()) })
        if ($reste.Count) { $Script:Etat[$lotId] = [pscustomobject]@{ Date = [string]$entree.Date; Registre = $reste; Donnees = @{ Eclate = $true } } }
        else { $Script:Etat.Remove($lotId) }
        $lot = $Script:ParId[$lotId]
        Write-Journal ("« {0} » est maintenant fait ligne par ligne : {1}." -f $(if ($lot) { $lot.Nom } else { $lotId }), $(if ($repris -gt 1) { "$repris lignes le reprennent" } elseif ($repris) { '1 ligne le reprend' } else { 'plus rien n''était en place' }))
        Save-Etat
    }
}
try { Update-EtatLotsEclates } catch { Write-Journal "Lots éclatés : reprise de l'état impossible ($($_.Exception.Message))." 'Attention' }

try { Update-EtatLignesGardees } catch { Write-Journal "Regroupement de l'état impossible : $($_.Exception.Message)" 'Attention' }
try { Update-IconesVides } catch { Write-Journal "Flèches des icônes : correction impossible ($($_.Exception.Message)). Annule puis réapplique le réglage." 'Attention' }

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
# 9. Mode moteur : pas de fenêtre. L'interface est dans Tweakium.exe (C#) : elle charge ce
#    script en arrière-plan et appelle les fonctions ci-dessous (appliquer, annuler, scripts, fenêtres d'action).
#    Les questions (Oui / Non) sont posées par l'interface AVANT d'appeler ces fonctions.
# ---------------------------------------------------------------------------
if ($Moteur) {
    # Le journal remonte à l'interface.
    if ($Global:TweakiumJournal) { $Script:SurJournal = { param($l, $n) try { $Global:TweakiumJournal.Invoke([string]$l, [string]$n) } catch { } } }
    function Get-ConfirmationMoteur([string]$Message) {
        if ($Global:TweakiumConfirmer) { try { return [bool]$Global:TweakiumConfirmer.Invoke([string]$Message) } catch { } }
        return $false
    }

    # ----- Données affichées par l'interface (sans code) -----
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
        @{ Cle = 'Portable'; Texte = 'C''est un PC portable (sur batterie)'; Aide = 'Ne touche pas à la batterie ni aux capteurs : pas de plan Performances ultimes, veille prolongée, économies USB et capteurs gardés.'; Usages = @('PC portable'); Exclure = @('PlanUltime', 'Hibernation', 'EconomiesUSB', 'CAP_TIW_PowerThrottling', 'CAP_PerfUltimes', 'CAP_VeillePro') }
    )
    $Script:Outils = @(
        @{ Nom = 'OCCT'; Glyphe = 'E9D9'; Info = 'Teste la mémoire vive (RAM) 30 à 60 min, avec l''XMP ou l''EXPO activé s''il l''est. Une seule erreur suffit à expliquer des gels ou des écrans bleus.'; Url = 'https://www.ocbase.com/download' }
        @{ Nom = 'CPU-Z'; Glyphe = 'E950'; Info = 'Vérifie la fréquence de la RAM et que l''XMP est bien actif.'; Url = 'https://www.cpuid.com/softwares/cpu-z.html' }
        @{ Nom = 'GPU-Z'; Glyphe = 'E7F4'; Info = 'État et capteurs de la carte graphique.'; Url = 'https://www.techpowerup.com/gpuz/' }
        @{ Nom = 'DDU'; Glyphe = 'E74D'; Info = 'Désinstalle proprement le pilote graphique, en mode sans échec.'; Url = 'https://www.guru3d.com/download/display-driver-uninstaller-download/' }
        @{ Nom = 'Pilotes Nvidia'; Glyphe = 'E896'; Info = 'Installation personnalisée > propre. Garde HD Audio et PhysX.'; Url = 'https://www.nvidia.com/fr-fr/drivers/' }
        @{ Nom = 'Autoruns'; Glyphe = 'E7E8'; Info = 'Tout ce qui démarre avec Windows (Microsoft Sysinternals).'; Url = 'https://learn.microsoft.com/fr-fr/sysinternals/downloads/autoruns' }
        @{ Nom = 'DirectX'; Glyphe = 'E7FC'; Info = 'Anciennes DLL DirectX 9 à 11 pour les vieux jeux.'; Url = 'https://www.microsoft.com/fr-fr/download/details.aspx?id=35' }
        @{ Nom = 'Visual C++'; Glyphe = 'E943'; Info = 'Redistribuables dont beaucoup de jeux ont besoin.'; Url = 'https://learn.microsoft.com/fr-fr/cpp/windows/latest-supported-vc-redist' }
        @{ Nom = 'FurMark'; Glyphe = 'E7F4'; Info = 'Fait chauffer la carte graphique à fond pour vérifier qu''elle tient (températures, plantages).'; Url = 'https://www.geeks3d.com/furmark/downloads/' }
        @{ Nom = 'TestUFO'; Glyphe = 'E7F4'; Info = 'Dans le navigateur : vérifie la fréquence de l''écran et le flou de mouvement.'; Url = 'https://www.testufo.com/' }
        @{ Nom = 'Test de bufferbloat'; Glyphe = 'E774'; Info = 'Dans le navigateur : mesure la latence de ta connexion quand elle est chargée (lag en ligne).'; Url = 'https://www.waveform.com/tools/bufferbloat' }
        @{ Nom = 'hidusbf'; Glyphe = 'E962'; Info = 'Monte la fréquence USB d''une souris ou d''une manette. Demande « Accepter les pilotes non signés » (page Sécurité).'; Url = 'https://github.com/LordOfMice/hidusbf' }
        @{ Nom = 'Winaero Tweaker'; Glyphe = 'E771'; Info = 'L''outil d''origine (freeware), pour les réglages qui demandent un choix personnel.'; Url = 'https://winaero.com/winaero-tweaker/' }
        @{ Nom = 'WinUtil sur GitHub'; Glyphe = 'E90F'; Info = 'Le projet d''origine de Chris Titus.'; Url = 'https://github.com/ChrisTitusTech/winutil' }
        @{ Nom = 'Ultimate sur GitHub'; Glyphe = 'E945'; Info = 'Le projet d''origine de FR33THY.'; Url = 'https://github.com/FR33THYFR33THY/Ultimate' }
    ) + @($Script:OutilsCapet | ForEach-Object { $o = $_.Clone(); $o.Glyphe = 'E7FC'; $o.Nom = $o.Nom; $o }) + @($Script:OutilsThisIsWin11 | ForEach-Object { $o = $_.Clone(); $o.Glyphe = 'E771'; $o })
    $Script:ActionsToutes = @($Script:ActionsWinUtil) + @($Script:ActionsCapet) + @($Script:ActionsWinaero) + @($Script:ActionsThisIsWin11) + @($Script:ActionsUltimate) + @($Script:ActionsTweakium)
    foreach ($x in $Script:ActionsToutes) { if ($x -is [hashtable] -and $x.Nom) { $x.Nom = $x.Nom -replace $Script:MotifSource, '' } }
    $Script:PanneauxTous = @($Script:PanneauxWindows) + @($Script:PanneauxCapet) + @(@{ Nom = 'Gestionnaire des tâches classique'; Cmd = 'taskmgr.exe'; Args = '-d' }, @{ Nom = 'Optimiser les lecteurs (TRIM)'; Cmd = 'dfrgui.exe' }, @{ Nom = 'Paramètres graphiques'; Cmd = 'ms-settings:display-advancedgraphics' }, @{ Nom = 'Isolation du noyau'; Cmd = 'windowsdefender://coreisolation' }, @{ Nom = 'Comptes utilisateurs (netplwiz)'; Cmd = 'netplwiz.exe' })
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
    $Script:ProduitsMassgrave = @{
        'W11'     = @{ Page = 'https://massgrave.dev/windows_11_links'; Motif = '_windows_11_consumer_editions_version_*_x64_dvd_*.iso'; Nom = 'Windows 11 grand public' }
        'LTSC'    = @{ Page = 'https://massgrave.dev/windows_ltsc_links'; Motif = '_windows_11_enterprise_ltsc_2024_x64_dvd_*.iso'; Nom = 'Windows 11 Entreprise LTSC 2024' }
        'IOTLTSC' = @{ Page = 'https://massgrave.dev/windows_ltsc_links'; Motif = '_windows_11_iot_enterprise_ltsc_2024_x64_dvd_*.iso'; Nom = 'Windows 11 IoT Entreprise LTSC 2024' }
        'W10'     = @{ Page = 'https://massgrave.dev/windows_10_links'; Motif = '_windows_10_consumer_editions_version_22h2_*x64_dvd_*.iso'; Nom = 'Windows 10 22H2' }
    }
    $Script:CodesLangue = @{ 'French' = 'fr-fr'; 'French Canadian' = 'fr-ca'; 'English' = 'en-us'; 'English International' = 'en-gb'; 'German' = 'de-de'; 'Spanish' = 'es-es'; 'Italian' = 'it-it'; 'Portuguese' = 'pt-pt'; 'Brazilian Portuguese' = 'pt-br'; 'Arabic' = 'ar-sa' }
    $Script:AideReglages = "Allumé = sera fait quand tu cliques sur Appliquer. Éteint = on n'y touche pas. L'état de ton PC, c'est l'étiquette : « Déjà actif » ou « Fait par l'outil » (↶ pour annuler)."
    $Script:AideServices = "Allumé (« Couper ») = le service sera arrêté quand tu cliques sur Appliquer. Éteint (« Laisser ») = on n'y touche pas. « Maintenant : … » = son état actuel."

    # Données du catalogue -> objets simples (les blocs de code ne sont pas exportés).
    function ConvertTo-Simple($x) {
        if ($null -eq $x -or $x -is [scriptblock]) { return $null }
        if ($x -is [string]) { return $x }
        if ($x -is [System.Collections.IDictionary]) { $o = [ordered]@{}; foreach ($k in @($x.Keys)) { $o[[string]$k] = ConvertTo-Simple $x[$k] }; return $o }
        if ($x -is [bool] -or $x -is [int] -or $x -is [long] -or $x -is [double] -or $x -is [decimal]) { return $x }
        if ($x -is [System.Collections.IEnumerable]) { return ,@(foreach ($e in $x) { ConvertTo-Simple $e }) }
        return [string]$x
    }
    function Get-ListeTexte($x) { return ,@(@($x) | Where-Object { $null -ne $_ -and [string]$_ -ne '' } | ForEach-Object { [string]$_ }) }

    # Ce que l'appli lit sur le PC pour savoir si un réglage est déjà fait (voir « 4 bis. Vérifications »).
    function Get-Verifier($T) {
        if ($T.Verifier -is [string]) { return ,@() }                       # 'Aucun' : action ponctuelle, rien à lire
        $propres = New-Object System.Collections.ArrayList
        if ($null -ne $T.Verifier) { foreach ($v in @($T.Verifier)) { if ($v) { [void]$propres.Add($v) } } }
        else {
            $sources = if ($T.ContainsKey('RegistrePropre')) { @($T.RegistrePropre) } else { @($T.Registre) }
            foreach ($o in $sources) { if ($o) { [void]$propres.Add($o) } }
            # Services : ceux que la ligne coupe encore (un service rendu à une autre ligne ne compte plus ici).
            $noms = @(@($T.Services) | Where-Object { $_ } | ForEach-Object { [string]$_.Nom })
            $svc = if ($T.ContainsKey('ServicesPropres')) { @($T.ServicesPropres) } else { @($T.Services) }
            foreach ($s in $svc) { if ($s -and $noms -contains [string]$s.Nom) { [void]$propres.Add((VerifService $s.Nom ([int]$s.Start))) } }
            # Fonctions facultatives de Windows à activer.
            foreach ($f in @($T.Fonctions)) { if ($f) { [void]$propres.Add((VerifFonction $f $true)) } }
        }
        if ($T.VerifierAussi -and $propres.Count -gt 0) {
            $tous = @{ Sorte = 'Tous'; Liste = @($propres) }
            $aussi = @{ Sorte = 'Tous'; Liste = @(@($T.VerifierAussi) | Where-Object { $_ }) }
            return ,@(@{ Sorte = 'Ou'; Liste = @($tous, $aussi) })
        }
        return ,@($propres)
    }
    # Une vérification -> objet simple pour le JSON (valeurs en texte, listes en listes de textes).
    function ConvertTo-Verif($v) {
        $o = [ordered]@{}
        foreach ($k in @($v.Keys)) {
            $x = $v[$k]
            if ($k -eq 'Tolerant' -or $k -eq 'Service') { continue }
            if ($k -eq 'Liste') {
                $l = New-Object System.Collections.ArrayList
                foreach ($e in @($x)) { if ($e -is [System.Collections.IDictionary]) { [void]$l.Add((ConvertTo-Verif $e)) } }
                $o.Liste = $l
            }
            elseif ($null -eq $x) { $o[[string]$k] = $null }
            elseif ($x -is [bool]) { $o[[string]$k] = $x }
            elseif ($x -is [string]) { $o[[string]$k] = $x }
            elseif ($x -is [System.Collections.IEnumerable]) { $l = New-Object System.Collections.ArrayList; foreach ($e in $x) { [void]$l.Add([string]$e) }; $o[[string]$k] = $l }
            else { $o[[string]$k] = [string]$x }
        }
        return $o
    }

    # Tout ce que l'interface affiche, en JSON : écrit une fois par version, relu instantanément ensuite.
    function Export-CatalogueMoteur([string]$Chemin) {
        $champs = 'Id', 'Nom', 'Description', 'Risque', 'Niveau', 'Theme', 'Section', 'Categorie', 'Impact', 'Appx', 'Casse', 'Source', 'NomOrigine', 'Ligne', 'Pour', 'Perds', 'Court'
        $reglages = foreach ($t in @($Script:TousReglages) + @($Script:TweaksServices)) {
            if (-not $t -or -not $t.Id) { continue }
            $o = [ordered]@{}
            foreach ($c in $champs) { $o[$c] = if ($null -ne $t[$c]) { [string]$t[$c] } else { '' } }
            $o.Presets = Get-ListeTexte $t.Presets
            $o.Sources = Get-ListeTexte $t.Sources
            $o.Usages = Get-ListeTexte $t.Usages
            $o.Masque = [bool]$t.Masque; $o.Irreversible = [bool]$t.Irreversible; $o.Redemarrage = [bool]$t.Redemarrage
            $o.Explorateur = [bool]$t.Explorateur; $o.Console = [bool]$t.Console; $o.AltTab = [bool]$t.AltTab; $o.AuChoix = [bool]$t.AuChoix
            $o.Script =[bool]($t.Appliquer -or $t.RegistreDynamique -or $t.Fonctions)
            $o.Registre = @(foreach ($r in @($t.Registre)) {
                if (-not $r) { continue }
                $v = if ($r.Valeur -is [array]) { @($r.Valeur | ForEach-Object { [string]$_ }) } else { [string]$r.Valeur }
                [ordered]@{ Chemin = [string]$r.Chemin; Nom = [string]$r.Nom; Valeur = $v; Type = $(if ($r.Type) { [string]$r.Type } else { 'DWord' }) }
            })
            $o.Services = @(foreach ($s in @($t.Services)) { if ($s) { [ordered]@{ Nom = [string]$s.Nom; Start = [int]$s.Start } } })
            # Lecture de l'état réel (« Déjà fait » par Windows ou un autre outil), et ce que l'interrupteur éteint peut remettre.
            $o.Verifier = @(foreach ($v in (Get-Verifier $t)) { ConvertTo-Verif $v })
            $o.NonVerifiable = [bool]($t.Verifier -is [string])
            $o.PasDeDefaut = [bool]$t.PasDeDefaut
            # Réglage de base remis par un script (ApresDefaut) et non par des valeurs du registre (ex. un bit de UserPreferencesMask).
            $o.DefautScript = [bool]$t.DefautScript
            # Lot éclaté en plusieurs lignes : jamais surveillé lui-même, ce sont ses lignes qui le sont (app\Surveillance.cs).
            $o.Eclate = [bool]$Script:Eclates.ContainsKey([string]$t.Id)
            # Fait partie de « Tout couper » des effets visuels (comme « meilleures performances » dans Windows).
            $o.Performances = [bool]$t.Performances
            $o
        }
        $themes = foreach ($k in $Script:Themes.Keys) {
            $th = $Script:Themes[$k]
            [ordered]@{ Nom = [string]$k; Glyphe = [string]$th.Glyphe; Intro = [string]$th.Intro; Repliable = [bool]$th.Repliable; Sections = @(foreach ($s in $th.Sections.Keys) { [ordered]@{ Nom = [string]$s; Glyphe = [string]$th.Sections[$s]; Phrase = $(if ($Script:PhrasesSections) { [string]$Script:PhrasesSections["$k|$s"] } else { '' }) } }) }
        }
        $ultimate = foreach ($u in $Script:CatalogueUltimate) {
            [ordered]@{ Fichier = [string]$u.Fichier; Nom = [string]$u.Nom; Description = [string]$u.Description; Niveau = [string]$u.Niveau; Theme = [string]$u.Theme
                        Section = [string]$u.Section; Options = [string]$u.Options; Annulation = [string]$u.Annulation; Bloques = [string]$u.Bloques
                        SiteUrl = [string]$u.SiteUrl; SiteNom = [string]$u.SiteNom; SiteSeul = [bool]$u.SiteSeul; Ligne = [string]$u.Ligne; Pour = [string]$u.Pour }
        }
        $tout = [ordered]@{
            Version = $Script:Version
            Reglages = @($reglages)
            Themes = @($themes)
            SectionsOutils = @(foreach ($s in $Script:SectionsOutils.Keys) { [ordered]@{ Nom = [string]$s; Glyphe = [string]$Script:SectionsOutils[$s] } })
            Ultimate = @($ultimate)
            ServicesAGarder = @(foreach ($s in $Script:ServicesAGarder) { [ordered]@{ Nom = [string]$s.Nom; Affiche = [string]$s.Affiche; Description = [string]$s.Description; Casse = [string]$s.Casse; Court = [string]$s.Court } })
            Profils = @(foreach ($n in $Script:Profils.Keys) { $p = $Script:Profils[$n]; [ordered]@{ Nom = [string]$n; Glyphe = [string]$p.Glyphe; Description = [string]$p.Description; Preset = [string]$p.Preset; Reglages = (Get-ListeTexte $p.Reglages); CouperUsages = (Get-ListeTexte $p.CouperUsages) } })
            QuestionsProfil = @(foreach ($q in $Script:QuestionsProfil) { [ordered]@{ Cle = [string]$q.Cle; Texte = [string]$q.Texte; Aide = [string]$q.Aide; Usages = (Get-ListeTexte $q.Usages); Exclure = (Get-ListeTexte $q.Exclure) } })
            Doublons = (ConvertTo-Simple $Script:Doublons)
            Apercus = (ConvertTo-Simple $Script:Apercus)
            Logiciels = @(foreach ($a in $Script:CatalogueLogiciels) { if ($a.Winget) { [ordered]@{ Nom = [string]$a.Nom; Categorie = [string]$a.Categorie; Winget = [string]$a.Winget; Lien = [string]$a.Lien; Description = [string]$a.Description } } })
            Outils = @(foreach ($o in $Script:Outils) { [ordered]@{ Nom = [string]$o.Nom; Glyphe = [string]$o.Glyphe; Info = [string]$o.Info; Url = [string]$o.Url } })
            Actions = @(foreach ($a in $Script:ActionsToutes) { if ($a -is [hashtable] -and $a.Nom) { [ordered]@{ Nom = [string]$a.Nom; Niveau = $(if (@('S', 'A', 'C') -contains [string]$a.Niveau) { [string]$a.Niveau } else { 'A' }); Info = [string]$a.Info; Code = [string]$a.Code } } })
            Panneaux = @(foreach ($x in $Script:PanneauxTous) { [ordered]@{ Nom = [string]$x.Nom; Cmd = [string]$x.Cmd; Args = [string]$x.Args } })
            WinaeroNonApplicables = (Get-ListeTexte $Script:WinaeroNonApplicables)
            Inutiles = @(foreach ($k in $Script:Inutiles.Keys) { [ordered]@{ Id = [string]$k; Si = (Get-ListeTexte $Script:Inutiles[$k].Si); Note = [string]$Script:Inutiles[$k].Note } })
            ElementsSauvegarde = @(foreach ($e in $Script:ElementsSauvegarde) { $c = ''; try { $c = [string](& $e.Dossier) } catch { }; [ordered]@{ Cle = [string]$e.Cle; Nom = [string]$e.Nom; Defaut = [bool]$e.Defaut; Chemin = $c } })
            Massgrave = @(foreach ($k in $Script:ProduitsMassgrave.Keys) { [ordered]@{ Cle = [string]$k; Page = [string]$Script:ProduitsMassgrave[$k].Page; Nom = [string]$Script:ProduitsMassgrave[$k].Nom } })
            AideReglages = [string]$Script:AideReglages
            AideServices = [string]$Script:AideServices
        }
        $json = ConvertTo-Json -InputObject $tout -Depth 12 -Compress
        [IO.File]::WriteAllText($Chemin, $json, (New-Object Text.UTF8Encoding($false)))
    }

    # Ce que l'outil a fait (identifiants), tel que le moteur le voit (en simulation : seulement en mémoire).
    function Get-EtatMoteur { return ,@($Script:Etat.Keys | ForEach-Object { [string]$_ }) }

    # ----- Appliquer / annuler (les orange et rouge ont déjà été confirmés un par un par l'interface) -----
    function Invoke-MoteurAppliquer([string[]]$Ids) {
        $liste = @(foreach ($id in $Ids) { if ($Script:ParId.ContainsKey($id)) { $Script:ParId[$id] } })
        Invoke-Selection $liste { param($m) Get-ConfirmationMoteur $m } { param($t) 'Oui' }
    }
    # Interrupteurs directs : un réglage (ou une page) à la fois, un seul point de restauration par session.
    # Renvoie « FAIT:<id> » pour chaque réglage vraiment appliqué (l'interface s'en sert pour son message).
    function Invoke-MoteurDirect([string[]]$Ids) {
        $liste = @(foreach ($id in $Ids) { if ($Script:ParId.ContainsKey($id)) { $Script:ParId[$id] } })
        Invoke-Selection $liste { param($m) Get-ConfirmationMoteur $m } { param($t) 'Oui' } $true | Out-Null
        foreach ($i in $Script:DerniersFaits) { 'FAIT:' + $i }
    }
    function Undo-MoteurIds([string[]]$Ids) {
        $liste = @(foreach ($id in $Ids) { if ($Script:ParId.ContainsKey($id)) { $Script:ParId[$id] } })
        if ($liste.Count -eq 1) {
            # Annulation d'une seule ligne (bouton ↶).
            try { Undo-Tweak $liste[0]; if ($liste[0].Explorateur) { Restart-Explorateur } } catch { Write-Journal "ÉCHEC de l'annulation : $($_.Exception.Message)" 'Erreur' }
            return
        }
        Undo-Selection $liste
    }
    # « Déjà fait » sans trace de Tweakium (Windows, un autre outil, le profil de l'ISO) : rien à restaurer,
    # alors l'interrupteur éteint remet le réglage de base de Windows. Une valeur écrite par le réglage est
    # supprimée (Windows reprend alors sa valeur de base) ; un service repasse en Manuel (en Automatique si le
    # réglage le voulait en Manuel). Une valeur que le réglage supprime ne peut pas être recréée : elle reste.
    # Renvoie « FAIT:<id> » pour chaque réglage remis.
    function Reset-MoteurDefaut([string[]]$Ids) {
        $explorateur = $false
        foreach ($id in $Ids) {
            if (-not $Script:ParId.ContainsKey($id)) { continue }
            $t = $Script:ParId[$id]
            if ($Script:Etat.ContainsKey($t.Id)) { continue }
            try {
                if ($t.Avant) { & $t.Avant }
                Write-Journal "Réglage de base de Windows : $($t.Nom)"
                # Valeurs de base connues (ex. souris : 1, 6, 10) : écrites telles quelles. Supprimer ces valeurs-là
                # laisserait Windows sans réglage, au lieu de remettre le sien.
                $deBase = @{}
                foreach ($o in @($t.Defaut)) {
                    if (-not $o) { continue }
                    $o.Tolerant = $true
                    Set-Operation $o
                    $deBase[("$($o.Chemin)|$($o.Nom)").ToLower()] = $true
                }
                foreach ($o in @(Get-OperationsRegistre $t)) {
                    if ($deBase.ContainsKey(("$($o.Chemin)|$($o.Nom)").ToLower())) { continue }
                    if ($o.Service) {
                        $v = if ([int]$o.Valeur -eq 3) { 2 } else { 3 }
                        $n = RegVal $o.Chemin 'Start' $v; $n.Service = $o.Service; $n.Tolerant = $true
                        Set-Operation $n
                        if ($v -eq 2 -and -not $Script:Simulation) { Start-Service -Name $o.Service -ErrorAction SilentlyContinue }
                    }
                    elseif ($o.Type -eq 'Supprimer') { continue }
                    else { Remove-ValeurRegistre $o.Chemin $o.Nom }
                }
                if ($t.ApresDefaut -and -not $Script:Simulation) { & $t.ApresDefaut }
                if ($t.Explorateur) { $explorateur = $true }
                Write-Journal "Remis comme Windows de base : $($t.Nom)" 'OK'
                try { Set-ValeursLaissees $t } catch { }
                'FAIT:' + $t.Id
            } catch { Write-Journal "ÉCHEC : $($t.Nom) : $($_.Exception.Message)" 'Erreur' }
        }
        if ($explorateur) { Restart-Explorateur }
    }
    # Appli « déjà supprimée » : l'interrupteur éteint la réinstalle. Windows la remet tout seul s'il en a encore
    # les fichiers (installée pour un autre compte) ; sinon le Microsoft Store s'ouvre sur elle.
    # Renvoie « FAIT:<id> » (réinstallée), « STORE:<id> » (Store ouvert) ou « SANSSTORE:<id> » (pas de Store sur ce PC).
    function Install-MoteurApplis([string[]]$Ids) {
        foreach ($id in $Ids) {
            if (-not $Script:ParId.ContainsKey($id)) { continue }
            $t = $Script:ParId[$id]
            if (-not $t.Appx) { continue }
            $motifs = @([string]$t.Appx -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ })
            Write-Journal "Réinstallation : $($t.Nom)"
            if ($Script:Simulation) { Write-Journal "  (simulation) réinstallation de $($motifs -join ', ')"; 'FAIT:' + $t.Id; continue }
            $remises = 0
            foreach ($m in $motifs) {
                foreach ($p in @(Get-AppxPackage -AllUsers -Name $m -ErrorAction SilentlyContinue)) {
                    if (-not $p.InstallLocation) { continue }
                    $manifeste = Join-Path $p.InstallLocation 'AppxManifest.xml'
                    if (-not (Test-Path -LiteralPath $manifeste)) { continue }
                    try { Add-AppxPackage -Register $manifeste -DisableDevelopmentMode -ErrorAction Stop; $remises++; Write-Journal "  Remise : $($p.Name)" }
                    catch { Write-Journal "  $($p.Name) : $($_.Exception.Message)" 'Attention' }
                }
            }
            $Script:AppxListe = $null
            if ($remises -gt 0) { Write-Journal "Réinstallée : $($t.Nom)" 'OK'; 'FAIT:' + $t.Id; continue }
            if (-not (Get-AppxPackage -Name Microsoft.WindowsStore -ErrorAction SilentlyContinue)) {
                Write-Journal "Pas de Microsoft Store sur ce PC : installe-le d'abord (page Outils), puis réessaie." 'Attention'
                'SANSSTORE:' + $t.Id; continue
            }
            # Une seule appli de Microsoft : sa page dans le Store. Sinon : une recherche dans le Store.
            $lien = if ($motifs.Count -eq 1 -and $motifs[0] -notmatch '[\*\?]' -and ($motifs[0] -like 'Microsoft.*' -or $motifs[0] -like 'MicrosoftCorporationII.*')) { 'ms-windows-store://pdp/?PFN=' + $motifs[0] + '_8wekyb3d8bbwe' }
                    elseif ($motifs.Count -eq 1) { 'ms-windows-store://search/?query=' + [uri]::EscapeDataString((($motifs[0] -replace '[\*\?]', '') -replace '^Microsoft(Windows|Corporation\w*)?\.', '' -replace '\.', ' ').Trim()) }
                    else { 'ms-windows-store://home' }
            try { Start-Process $lien; Write-Journal "  Microsoft Store ouvert : clique sur « Obtenir » pour la réinstaller." } catch { Write-Journal "  Store : $($_.Exception.Message)" 'Attention' }
            'STORE:' + $t.Id
        }
    }
    # Scripts Ultimate cochés : lancés après les réglages (le point de restauration est alors déjà fait).
    function Start-MoteurScripts([string[]]$Fichiers, [bool]$PointRestauration) {
        if ($PointRestauration) { [void](New-PointRestauration) }
        foreach ($f in $Fichiers) {
            $u = @($Script:CatalogueUltimate | Where-Object { $_.Fichier -eq $f })[0]
            if ($u) { Start-ScriptUltimate $u } else { Write-Journal "Script introuvable : $f" 'Erreur' }
        }
    }
    function Start-MoteurUltimate([string]$Fichier) {
        $u = @($Script:CatalogueUltimate | Where-Object { $_.Fichier -eq $Fichier })[0]
        if (-not $u) { Write-Journal "Script introuvable : $Fichier" 'Erreur'; return }
        if (-not (New-PointRestauration)) {
            if (-not (Get-ConfirmationMoteur "Le point de restauration n'a pas pu être créé.`n`nLancer le script quand même ?")) { return }
        }
        Start-ScriptUltimate $u
    }
    function Get-MoteurDossierUltimate { return (Get-DossierUltimate) }
    # Actions ponctuelles et raccourcis : retrouvés par leur nom dans le catalogue du moteur (jamais exécutés depuis le cache JSON).
    function Start-MoteurAction([string]$Nom) {
        $a = @($Script:ActionsToutes | Where-Object { $_ -is [hashtable] -and $_.Nom -eq $Nom })[0]
        if (-not $a) { Write-Journal "Action introuvable : $Nom" 'Erreur'; return }
        Start-FenetrePowerShell $a.Nom $a.Code
    }
    function Start-MoteurPanneau([string]$Nom) {
        $q = @($Script:PanneauxTous | Where-Object { $_ -is [hashtable] -and $_.Nom -eq $Nom })[0]
        if (-not $q) { Write-Journal "Raccourci introuvable : $Nom" 'Erreur'; return }
        try { if ($q.Args) { Start-Process $q.Cmd -ArgumentList $q.Args } else { Start-Process $q.Cmd } } catch { Write-Journal $_.Exception.Message 'Erreur' }
    }
    function Start-MoteurWinget([string[]]$Ids, [string]$Verbe) {
        $titre = if ($Verbe -eq 'install') { 'Installation (winget)' } else { 'Désinstallation (winget)' }
        Start-FenetrePowerShell $titre (Get-CommandeWinget $Ids $Verbe)
    }
    # Réglages que Windows a défaits (souvent après une mise à jour) : réécrits tels que Tweakium les avait faits,
    # SANS toucher aux valeurs d'origine gardées dans etat.json (« Annuler » remet toujours l'état d'avant Tweakium).
    function Invoke-MoteurReappliquer([string[]]$Ids) {
        $explorateur = $false; $n = 0
        foreach ($id in $Ids) {
            $t = $Script:ParId[$id]
            if (-not $t -or -not $Script:Etat.ContainsKey($id)) { continue }
            try {
                Write-Journal "Remis : $($t.Nom)"
                # Valeurs que tu as changées toi-même par une autre ligne : on n'y touche pas.
                $laisses = @{}
                foreach ($k in @($Script:Etat[$id].Laisses)) { if ($k) { $laisses[[string]$k] = $true } }
                foreach ($o in @($t.Registre)) { if ($o -and -not $laisses.ContainsKey(("$($o.Chemin)|$($o.Nom)").ToLowerInvariant())) { Set-Operation $o } }
                foreach ($s in @($t.Services)) {
                    if (-not $s) { continue }
                    $cle = "HKLM:\SYSTEM\CurrentControlSet\Services\$($s.Nom)"
                    if (-not (Test-Path -LiteralPath $cle) -or $laisses.ContainsKey(("$cle|Start").ToLowerInvariant())) { continue }
                    $o = RegVal $cle 'Start' $s.Start; $o.Tolerant = $true; $o.Service = $s.Nom
                    Set-Operation $o
                    if ($s.Start -eq 4 -and -not $Script:Simulation) { Stop-Service -Name $s.Nom -Force -ErrorAction SilentlyContinue }
                }
                if ($t.Appx) { Remove-ApplisAppx $t.Appx }
                if ($t.Explorateur) { $explorateur = $true }
                $n++
            } catch { Write-Journal "ÉCHEC : $($t.Nom) : $($_.Exception.Message)" 'Erreur' }
        }
        if ($explorateur) { Restart-Explorateur }
        Write-Journal ("Terminé : {0} comme Tweakium les avait faits." -f $(if ($n -gt 1) { "$n réglages remis" } else { "$n réglage remis" })) 'OK'
    }

    # Auto-test (simulation seulement, l'état réel est remis après) : un ancien lot éclaté passe aux lignes qui le font
    # encore sur ce PC, avec les valeurs d'origine qu'il avait gardées ; une valeur remise par une autre ligne est « laissée ».
    # Renvoie des lignes « OK|… » ou « KO|… ».
    function Test-MoteurSurveillance {
        if (-not $Script:Simulation) { return }
        $garde = $Script:Etat
        $Script:Etat = @{}
        try {
            $lotId = 'WU_WPFTweaksDisplay'
            $lot = $Script:ParId[$lotId]
            if (-not $lot -or -not $Script:Eclates.ContainsKey($lotId)) { 'KO|lot « effets visuels » absent ou pas éclaté'; return }
            $base = @(158, 62, 7, 128, 18, 0, 0, 0)
            $sauvees = @(foreach ($o in @($lot.Registre)) { if ($o) { [pscustomobject]@{ Chemin = $o.Chemin; Nom = $o.Nom; Existait = $true; Type = $o.Type; Valeur = 'origine' } } })
            $Script:Etat[$lotId] = [pscustomobject]@{ Date = '2026-12-01T10:00:00'; Registre = $sauvees; Donnees = [pscustomobject]@{ Masque = $base } }
            # Ce qui doit passer aux lignes : ce qui est encore en place sur ce PC.
            $attendus = @(foreach ($id in @($Script:Eclates[$lotId])) {
                $c = $Script:ParId[$id]; if (-not $c) { continue }
                $octet = @($c.Verifier | Where-Object { $_ -is [hashtable] -and $_.Sorte -eq 'Octet' })[0]
                if (@($c.Registre | Where-Object { $_ }).Count) { if (@($c.Registre | Where-Object { $_ -and -not (Test-Operation $_) }).Count -eq 0) { $id } }
                elseif ($octet) {
                    $m = (Get-ItemProperty -LiteralPath $octet.Chemin -Name $octet.Nom -ErrorAction SilentlyContinue).($octet.Nom)
                    if ($m -and $m.Length -gt $octet.Octet -and ($m[$octet.Octet] -band $octet.Masque) -eq 0) { $id }
                }
            })
            Update-EtatLotsEclates
            $repris = @($Script:Eclates[$lotId] | Where-Object { $Script:Etat.ContainsKey($_) })
            $memes = ($repris.Count -eq $attendus.Count) -and -not @($attendus | Where-Object { $repris -notcontains $_ }).Count
            "$(if ($memes) { 'OK' } else { 'KO' })|lot éclaté repris par ses lignes encore en place sur ce PC : $($repris.Count) sur $(@($Script:Eclates[$lotId]).Count) (attendu $($attendus.Count))"
            $valeursOk = $true; $avantOk = $true
            foreach ($id in $repris) {
                $c = $Script:ParId[$id]; $e = $Script:Etat[$id]
                $octet = @($c.Verifier | Where-Object { $_ -is [hashtable] -and $_.Sorte -eq 'Octet' })[0]
                if (@($c.Registre | Where-Object { $_ }).Count) { if (@($e.Registre | Where-Object { $_.Valeur -ne 'origine' }).Count -or @($e.Registre).Count -ne @($c.Registre | Where-Object { $_ }).Count) { $valeursOk = $false } }
                elseif ($octet) { if ([int]$e.Donnees.Avant -ne [int](($base[$octet.Octet] -band $octet.Masque) -ne 0)) { $avantOk = $false } }
            }
            "$(if ($valeursOk -and $avantOk) { 'OK' } else { 'KO' })|valeurs d'origine du lot gardées par ses lignes (registre : $valeursOk, cases : $avantOk)"
            $reste = $Script:Etat[$lotId]
            $cles = @{}; foreach ($id in @($Script:Eclates[$lotId])) { foreach ($o in @($Script:ParId[$id].Registre)) { if ($o) { $cles[("$($o.Chemin)|$($o.Nom)").ToLowerInvariant()] = $true } } }
            $propre = (-not $reste) -or ($reste.Donnees.Eclate -and -not @($reste.Registre | Where-Object { $cles.ContainsKey(("$($_.Chemin)|$($_.Nom)").ToLowerInvariant()) }).Count)
            "$(if ($propre) { 'OK' } else { 'KO' })|ancien lot : plus aucune case à lui$(if ($reste) { " ($(@($reste.Registre).Count) autre(s) valeur(s) gardée(s) pour « Tout annuler »)" })"
            # Une autre ligne qui remet la même valeur : la valeur est laissée sur la ligne reprise, pas sur les autres.
            $y = @($repris | Where-Object { @($Script:ParId[$_].Registre | Where-Object { $_ }).Count })[0]
            if (-not $y) { 'OK|valeurs laissées : aucune ligne à valeur reprise sur ce PC (rien à vérifier)'; return }
            $o = @($Script:ParId[$y].Registre | Where-Object { $_ })[0]
            Set-ValeursLaissees @{ Id = 'ESSAI_Laisses'; Registre = @( RegVal $o.Chemin $o.Nom $o.Valeur $o.Type ) }
            $k = ("$($o.Chemin)|$($o.Nom)").ToLowerInvariant()
            $surY = @($Script:Etat[$y].Laisses) -contains $k
            $ailleurs = @($Script:Etat.Keys | Where-Object { $_ -ne $y -and -not $Script:ParId[$_].Masque -and @($Script:Etat[$_].Laisses | Where-Object { $_ }).Count })
            "$(if ($surY -and -not $ailleurs.Count) { 'OK' } else { 'KO' })|valeur remise par une autre ligne : laissée sur « $($Script:ParId[$y].Nom) » ($surY), nulle part ailleurs ($($ailleurs -join ', '))"
            # Cette autre ligne rallumée : la valeur est de nouveau surveillée (si Windows la défait, c'est signalé).
            Clear-ValeursLaissees @{ Id = 'ESSAI_Laisses'; Registre = @( RegVal $o.Chemin $o.Nom $o.Valeur $o.Type ) }
            $encore = @($Script:Etat[$y].Laisses | Where-Object { $_ }) -contains $k
            "$(if (-not $encore) { 'OK' } else { 'KO' })|cette ligne rallumée : la valeur est de nouveau surveillée sur « $($Script:ParId[$y].Nom) »"
        } catch { "KO|essai de la surveillance : $($_.Exception.Message)" }
        finally { $Script:Etat = $garde }
    }

    # ----- Réinstallation : sauvegarde, ISO, clé USB, Rufus -----
    # Copie robocopy avec une vraie barre de progression (sauvegarde, et sa remise après la réinstallation) : la taille de
    # ce qui sera copié est d'abord comptée (robocopy /L, la même liste), puis chaque fichier copié fait avancer la barre
    # (une ligne par fichier avec /BYTES, lue ici et pas écrite dans le journal). $Copies : @{ Source; Cible; Nom; Chemin; Options }.
    $Script:CodeCopie = @'
function Copy-AvecProgression([object[]]$Copies, [string]$Activite) {
    $commun = @('/E', '/XJ', '/XX', '/BYTES', '/NJH', '/NJS', '/NDL', '/NC', '/NP', '/R:1', '/W:1')
    $total = 0L
    foreach ($c in $Copies) {
        Write-Progress -Activity $Activite -Status ('Calcul de la taille : ' + $c.Nom)
        $c.Octets = 0L
        & robocopy.exe $c.Source $c.Cible /L @commun @($c.Options) | ForEach-Object { if ([string]$_ -match '^\s*(\d+)\s+\S') { $c.Octets += [long]$matches[1] } }
        $total += $c.Octets
    }
    Write-Host ('À copier : {0:N1} Go.' -f ($total / 1GB))
    $fait = 0L
    $chrono = [Diagnostics.Stopwatch]::StartNew()
    foreach ($c in $Copies) {
        Write-Host ''; Write-Host ('== ' + $c.Nom + $(if ($c.Chemin) { ' : ' + $c.Chemin })) -ForegroundColor Yellow
        $statut = $c.Nom
        $avant = $fait
        Write-Progress -Activity $Activite -Status $statut -PercentComplete ([Math]::Min(100, [int](100 * $fait / [Math]::Max(1, $total)))) -CurrentOperation ('{0}/{1}' -f $fait, [Math]::Max(1, $total))
        & robocopy.exe $c.Source $c.Cible /MT:8 @commun @($c.Options) | ForEach-Object {
            $l = [string]$_
            if ($l -match '^\s*(\d+)\s+\S') {
                $fait += [long]$matches[1]
                if ($chrono.ElapsedMilliseconds -ge 250) {
                    $chrono.Restart()
                    $f = [Math]::Min($fait, $total)
                    Write-Progress -Activity $Activite -Status $statut -PercentComplete ([Math]::Min(100, [int](100 * $f / [Math]::Max(1, $total)))) -CurrentOperation ('{0}/{1}' -f $f, [Math]::Max(1, $total))
                }
            } elseif ($l.Trim()) { $l }
        } | Out-Host
        $c.Code = $LASTEXITCODE
        if ($c.Code -ge 8) { Write-Host ('Des fichiers n''ont pas été copiés (robocopy, code {0}) : voir les lignes au-dessus.' -f $c.Code) -ForegroundColor Red }
        $fait = $avant + $c.Octets
    }
    Write-Progress -Activity $Activite -Status 'Copie terminée' -PercentComplete 100 -CurrentOperation ('{0}/{1}' -f $total, [Math]::Max(1, $total))
}
'@
    # Code de la sauvegarde (ajouté à son script, et essayé tel quel par le test de GitHub) :
    # - Dossiers jamais copiés, où qu'ils soient : caches que les applis refont seules (web, Chromium et Electron) et caches
    #   de shaders des cartes graphiques (Nvidia, AMD, Intel) et de DirectX. Le pilote graphique et les jeux les gardent
    #   souvent ouverts : copiés, ils donnaient de fausses erreurs (« fichier utilisé par un autre processus », robocopy code 9).
    # - Dossiers node_modules d'un projet JavaScript (un package.json à côté) : des dizaines de milliers de petits fichiers,
    #   refaits par npm install, donc pas copiés. Ceux qui font partie d'un site déjà construit (sans package.json à côté)
    #   sont gardés. Ni node_modules, ni .git, ni les jonctions ne sont parcourus.
    # - Liste des applis pour winget : winget écrit une ligne par appli installée qu'il ne connaît pas (« Le package installé
    #   n'est pas disponible à partir d'une source : X », dans la langue de Windows). Ces lignes deviennent une seule ligne,
    #   et leur liste va dans la sauvegarde (applis-hors-winget.txt), pour l'avoir encore après le formatage.
    $Script:CodeSauvegarde = @'
$Global:DossiersExclus = @('Cache', 'Code Cache', 'GPUCache', 'CachedData', 'Temp',
    'DXCache', 'DxcCache', 'GLCache', 'VkCache', 'NV_Cache', 'ComputeCache', 'OptixCache', 'D3DSCache', '*ShaderCache', '*DawnCache', 'Dawn*Cache')
function Get-NodeModules([string]$d, [int]$p = 0) {
    if ($p -gt 20) { return }
    try { $sous = [IO.Directory]::GetDirectories($d) } catch { return }
    foreach ($s in $sous) {
        try { if ([IO.File]::GetAttributes($s) -band [IO.FileAttributes]::ReparsePoint) { continue } } catch { continue }
        $n = [IO.Path]::GetFileName($s)
        if ($n -eq 'node_modules') { if ([IO.File]::Exists([IO.Path]::Combine($d, 'package.json'))) { $s } }
        elseif ($n -ne '.git') { Get-NodeModules $s ($p + 1) }
    }
}
# Message de winget (InstalledPackageNotAvailable) dans chaque langue où il est traduit, sans le nom de l'appli
# (apostrophes droites : PowerShell prend « ’ » pour la fin d'une chaîne ; elles sont comparées après Get-TexteWingetNormal).
$Global:MessagesHorsWinget = @(
    'Installed package is not available from any source:'
    'Le package installé n''est pas disponible à partir d''une source :'
    'El paquete instalado no está disponible desde ningún origen:'
    'Pacote instalado não disponível em nenhuma fonte:'
    'Das installierte Paket ist in keiner Quelle verfügbar:'
    'Il pacchetto installato non è disponibile in alcuna origine:'
    'インストールされているパッケージはどのソースからも利用できません:'
    '어떤 원본에서도 설치된 패키지를 사용할 수 없음:'
    'Установленный пакет недоступен из любого источника:'
    '无法从任何源获得已安装的程序包:'
    '已安裝套件無法從任何來源取得:'
)
# Ligne telle qu'affichée (dernière réécriture après « \r », sans couleurs ANSI), puis la même pour comparer.
function Get-LigneWinget([string]$t) {
    $t = $t -replace '\x1B\[[0-9;?]*[A-Za-z]', ''
    $m = @($t -split "`r" | Where-Object { $_.Trim() })
    if ($m.Count) { $m[-1].Trim() } else { '' }
}
function Get-TexteWingetNormal([string]$t) {
    (((Get-LigneWinget $t) -replace '[\u2018\u2019]', "'" -replace '\uFF1A', ':' -replace '[\s\u00A0\u202F]+', ' ').Trim()).ToLowerInvariant()
}
# Sépare les applis que winget ne connaît pas (Hors) des autres lignes (Autres). Avec une version ou une langue de winget
# inconnue ici : 3 lignes ou plus qui commencent par le même texte suivi de « : » sont comptées comme ce message.
function Split-LignesWinget([string[]]$Lignes) {
    $messages = @($Global:MessagesHorsWinget | ForEach-Object { Get-TexteWingetNormal $_ })
    $hors = New-Object System.Collections.Generic.List[string]
    $autres = New-Object System.Collections.Generic.List[object]
    foreach ($brut in @($Lignes)) {
        $propre = Get-LigneWinget ([string]$brut)
        if (-not $propre) { continue }
        $n = Get-TexteWingetNormal $propre
        $i = $propre.IndexOfAny([char[]]@([char]':', [char]0xFF1A))
        $nom = if ($i -ge 0) { $propre.Substring($i + 1).Trim() } else { '' }
        $connu = $false
        foreach ($m in $messages) { if ($n.StartsWith($m)) { $connu = $true; break } }
        if ($connu -and $nom) { $hors.Add($nom); continue }
        $j = $n.IndexOf(':')
        $autres.Add([pscustomobject]@{ Ligne = $propre; Debut = $(if ($j -ge 10 -and $nom) { $n.Substring(0, $j) } else { '' }); Nom = $nom })
    }
    $repetes = @($autres | Where-Object { $_.Debut } | Group-Object Debut | Where-Object { $_.Count -ge 3 } | ForEach-Object { $_.Name })
    foreach ($a in $autres) { if ($a.Debut -and $repetes -contains $a.Debut) { $hors.Add($a.Nom) } }
    [pscustomobject]@{
        Hors = @($hors | Sort-Object -Unique)
        Autres = @($autres | Where-Object { -not ($_.Debut -and $repetes -contains $_.Debut) } | ForEach-Object { $_.Ligne })
    }
}
function Write-ResumeHorsWinget([string[]]$Hors) {
    $Hors = @($Hors)
    if ($Hors.Count -eq 1) { Write-Host ('1 appli ne vient pas de winget, à réinstaller toi-même si elle te sert (une partie de Windows ou d''un pilote revient seule) : {0}' -f $Hors[0]) -ForegroundColor Cyan }
    elseif ($Hors.Count -gt 1) { Write-Host ('{0} applis ne viennent pas de winget, à réinstaller toi-même si elles te servent (les parties de Windows et des pilotes reviennent seules) : {1}' -f $Hors.Count, ($Hors -join ', ')) -ForegroundColor Cyan }
}
function Export-AppliWinget([string]$Dossier) {
    if (-not (Get-Command winget -ErrorAction SilentlyContinue)) { Write-Host 'winget absent : seule la liste texte est faite.' -ForegroundColor DarkYellow; return }
    $lignes = @(winget export -o (Join-Path $Dossier 'applis-winget.json') --accept-source-agreements | ForEach-Object { [string]$_ })
    $r = Split-LignesWinget $lignes
    if ($r.Autres.Count) { $r.Autres | Out-Host }
    if ($r.Hors.Count) {
        Set-Content -LiteralPath (Join-Path $Dossier 'applis-hors-winget.txt') -Value $r.Hors -Encoding UTF8
        Write-ResumeHorsWinget $r.Hors
    }
}
'@
    function Start-Sauvegarde([string]$Destination, [string[]]$Elements, [bool]$Applis, [bool]$Pilotes, [bool]$Wifi) {
        $dest = $Destination
        $liste = @($Script:ElementsSauvegarde | Where-Object { @($Elements) -contains $_.Cle })
        $options = @{ Applis = $Applis; Pilotes = $Pilotes; Wifi = $Wifi }
        $l = New-Object System.Text.StringBuilder
        [void]$l.AppendLine("`$dest = '$($dest -replace "'", "''")'")
        [void]$l.AppendLine('New-Item -ItemType Directory -Path $dest -Force | Out-Null')
        [void]$l.AppendLine('Write-Host "Sauvegarde vers $dest" -ForegroundColor Cyan')
        [void]$l.AppendLine($Script:CodeSauvegarde)
        [void]$l.AppendLine($Script:CodeCopie)
        [void]$l.AppendLine('$copies = @()')
        foreach ($e in $liste) {
            foreach ($src in @((& $e.Dossier), $(if ($e.Extra) { & $e.Extra }))) {
                if (-not $src) { continue }
                $nomDossier = Split-Path $src -Leaf
                $s = $src -replace "'", "''"
                [void]$l.AppendLine("if (Test-Path -LiteralPath '$s') { `$copies += @{ Source = '$s'; Cible = (Join-Path `$dest '$($e.Cle)\$($nomDossier -replace "'", "''")'); Nom = '$($e.Nom -replace "'", "''")'; Chemin = '$s'; Options = @(@('/XD') + `$Global:DossiersExclus + @(Get-NodeModules '$s')) } }")
            }
        }
        [void]$l.AppendLine("if (`$copies.Count) { Copy-AvecProgression `$copies 'Sauvegarde' }")
        if ($options.Applis) {
            [void]$l.AppendLine('Write-Progress -Activity "Sauvegarde" -Status "Liste des applis"; Write-Host ""; Write-Host "== Liste des applis" -ForegroundColor Yellow')
            [void]$l.AppendLine('$cles = "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*", "HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*", "HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*"')
            [void]$l.AppendLine('Get-ItemProperty $cles -ErrorAction SilentlyContinue | Where-Object { $_.DisplayName -and -not $_.SystemComponent } | Sort-Object DisplayName -Unique | Select-Object DisplayName, DisplayVersion, Publisher | Format-Table -AutoSize | Out-String -Width 300 | Set-Content (Join-Path $dest "applis-installees.txt") -Encoding UTF8')
            [void]$l.AppendLine('Export-AppliWinget $dest')
        }
        if ($options.Pilotes) {
            [void]$l.AppendLine('Write-Progress -Activity "Sauvegarde" -Status "Pilotes (peut prendre quelques minutes)"; Write-Host ""; Write-Host "== Pilotes (peut prendre quelques minutes)" -ForegroundColor Yellow')
            [void]$l.AppendLine('New-Item -ItemType Directory -Path (Join-Path $dest "Pilotes") -Force | Out-Null; try { Export-WindowsDriver -Online -Destination (Join-Path $dest "Pilotes") | Out-Null; Write-Host "Pilotes exportés." -ForegroundColor Green } catch { Write-Host $_.Exception.Message -ForegroundColor Red }')
        }
        if ($options.Wifi) {
            [void]$l.AppendLine('Write-Progress -Activity "Sauvegarde" -Status "Réseaux Wi-Fi"; Write-Host ""; Write-Host "== Réseaux Wi-Fi" -ForegroundColor Yellow')
            [void]$l.AppendLine('New-Item -ItemType Directory -Path (Join-Path $dest "Wi-Fi") -Force | Out-Null; netsh wlan export profile key=clear folder="$(Join-Path $dest "Wi-Fi")" | Out-Host')
        }
        [void]$l.AppendLine(@'
$aide = @"
Comment tout remettre après la réinstallation
=============================================
1. Tes dossiers : copie le contenu de chaque dossier de cette sauvegarde à sa place (Bureau, Documents...).
2. Tes applis : ouvre PowerShell et tape :  winget import -i "<ce dossier>\applis-winget.json"
   Celles que winget ne connaît pas sont dans applis-hors-winget.txt : réinstalle-les toi-même si elles te servent.
   (applis-installees.txt liste toutes les applis qui étaient installées.)
3. Tes pilotes : PowerShell en administrateur :  pnputil /add-driver "<ce dossier>\Pilotes\*.inf" /subdirs /install
4. Wi-Fi : netsh wlan add profile filename="<ce dossier>\Wi-Fi\<fichier>.xml"
"@
Set-Content -LiteralPath (Join-Path $dest 'COMMENT-RESTAURER.txt') -Value $aide -Encoding UTF8
Write-Host ''; Write-Host "Sauvegarde terminée : $dest" -ForegroundColor Green
Start-Process explorer.exe $dest
'@)
        Start-FenetrePowerShell 'Sauvegarde avant formatage' $l.ToString() -Toujours
    }
    function Start-TelechargementMassgrave([string]$Produit, [string]$Langue, [string]$Dossier) {
        $prod = $Script:ProduitsMassgrave[$Produit]
        $code = $Script:CodesLangue[$Langue]
        if (-not $prod -or -not $code) { Write-Journal "ISO massgrave.dev : produit ou langue inconnu ($Produit, $Langue)." 'Erreur'; return }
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
# Le lien du fichier : <a href="https://hebergeur/...">nom.iso</a>. Guillemets doubles, simples ou absents (page minifiée), barres échappées (JSON, entités).
`$html = `$html -replace '\\/', '/' -replace '\\u002[Ff]', '/' -replace '&#x2[Ff];|&#47;', '/'
`$exclus = '^https?://([a-z0-9-]+\.)*(massgrave\.dev|github\.com|githubusercontent\.com|microsoft\.com|live\.com|google\.com|googleapis\.com|gstatic\.com|cloudflare\.com|cloudflareinsights\.com|w3\.org|schema\.org)([/:?#]|`$)|\.(css|js|mjs|png|svg|ico|jpe?g|webp|gif|woff2?|ttf|json|xml|txt)([?#]|`$)'
`$lien = `$null
`$m = [regex]::Match(`$html, '<a\b[^>]*?\shref\s*=\s*["'']?(https?://[^"''\s>]+)[^>]*>(?:\s|<[^>]+>)*' + [regex]::Escape(`$nom), 'IgnoreCase')
if (`$m.Success -and `$m.Groups[1].Value -notmatch `$exclus) { `$lien = `$m.Groups[1].Value }
if (-not `$lien) {
    # Sinon : un lien externe de la même ligne du tableau (ou du même élément de liste), puis le plus proche du nom.
    foreach (`$pos in @([regex]::Matches(`$html, [regex]::Escape(`$nom)) | ForEach-Object { `$_.Index })) {
        `$debut = [Math]::Max(`$html.LastIndexOf('<tr', `$pos, [StringComparison]::OrdinalIgnoreCase), `$html.LastIndexOf('<li', `$pos, [StringComparison]::OrdinalIgnoreCase))
        `$fin = @(`$html.IndexOf('</tr>', `$pos, [StringComparison]::OrdinalIgnoreCase), `$html.IndexOf('</li>', `$pos, [StringComparison]::OrdinalIgnoreCase)) | Where-Object { `$_ -ge 0 } | Sort-Object | Select-Object -First 1
        if (`$debut -ge 0 -and `$fin -gt `$pos -and (`$fin - `$debut) -lt 3000) {
            `$l = @([regex]::Matches(`$html.Substring(`$debut, `$fin - `$debut), 'https?://[^\s"''<>\\)\]]+') | ForEach-Object { `$_.Value } | Where-Object { `$_ -notmatch `$exclus })
            if (`$l.Count) { `$lien = `$l[0]; break }
        }
        `$zone = [Math]::Max(0, `$pos - 1500)
        `$autour = `$html.Substring(`$zone, [Math]::Min(3000, `$html.Length - `$zone))
        `$l = @([regex]::Matches(`$autour, 'https?://[^\s"''<>\\)\]]+') | Where-Object { `$_.Value -notmatch `$exclus } | Sort-Object { [Math]::Abs(`$_.Index - (`$pos - `$zone)) })
        if (`$l.Count) { `$lien = `$l[0].Value; break }
    }
}
if (`$lien) { `$lien = `$lien -replace '&(quot|#34|#x22|#39|#x27|lt|gt);.*`$', '' -replace '&amp;', '&' }
if (-not `$lien) { Start-Process '$($prod.Page)'; throw "Lien introuvable pour `$nom. La page vient de s'ouvrir dans ton navigateur : clique sur ce nom de fichier pour le télécharger." }
Write-Host "Fichier : `$nom" -ForegroundColor Cyan
Write-Host "Hébergeur : `$(([uri]`$lien).Host)  (`$lien)" -ForegroundColor DarkYellow
`$pageLien = `$lien
`$navigateur = `$false
# buzzheavier.com : la page a un bouton « Download » qui demande le vrai lien du fichier (en-tête Hx-Redirect).
if (`$lien -match '^https://(www\.)?buzzheavier\.com/[A-Za-z0-9]+/?`$') {
    `$navigateur = `$true
    try {
        `$p = `$lien.TrimEnd('/')
        `$r = Invoke-WebRequest -UseBasicParsing -Uri (`$p + '/download') -Headers @{ 'HX-Request' = 'true'; 'HX-Current-URL' = `$p; 'Referer' = `$p } -ErrorAction Stop
        `$cle = @(`$r.Headers.Keys | Where-Object { `$_ -eq 'hx-redirect' }) | Select-Object -First 1
        if (`$cle) {
            `$direct = [string]`$r.Headers[`$cle]
            if (`$direct -notmatch '^https?://') { `$direct = 'https://buzzheavier.com' + `$direct }
            Write-Host 'Lien direct du fichier obtenu.' -ForegroundColor DarkYellow
            `$lien = `$direct
            `$navigateur = `$false
        }
    } catch { Write-Host "buzzheavier.com refuse le téléchargement automatique (`$(`$_.Exception.Message))." -ForegroundColor DarkYellow }
}
`$fichier = Join-Path `$dossier `$nom
if (-not `$navigateur) {
    Write-Host 'Téléchargement (5 à 7 Go)...' -ForegroundColor Cyan
    try {
        try { Start-BitsTransfer -Source `$lien -Destination `$fichier -DisplayName 'ISO Windows' -Description `$nom -ErrorAction Stop }
        catch { Write-Host 'BITS indisponible, téléchargement classique (sans barre de progression)...' -ForegroundColor DarkYellow; `$ProgressPreference = 'SilentlyContinue'; Invoke-WebRequest -UseBasicParsing -Uri `$lien -OutFile `$fichier -MaximumRedirection 10 }
        `$fs = [IO.File]::OpenRead(`$fichier); `$taille = `$fs.Length; `$fs.Close()
        if (`$taille -lt 100MB) { Remove-Item -LiteralPath `$fichier -Force; Write-Host "L'hébergeur a renvoyé une page web (`$([Math]::Round(`$taille / 1KB)) Ko) au lieu de l'ISO." -ForegroundColor Yellow; `$navigateur = `$true }
    } catch {
        Write-Host "Téléchargement refusé par l'hébergeur (`$(`$_.Exception.Message))." -ForegroundColor Yellow
        if (Test-Path -LiteralPath `$fichier) { Remove-Item -LiteralPath `$fichier -Force -ErrorAction SilentlyContinue }
        `$navigateur = `$true
    }
}
if (`$navigateur) {
    Start-Process `$pageLien
    Write-Host ''
    Write-Host "La page du fichier vient de s'ouvrir dans ton navigateur : clique sur « Download » pour télécharger `$nom." -ForegroundColor Green
    Write-Host "Ensuite, vérifie l'empreinte avant d'installer : Get-FileHash -Algorithm SHA256 <chemin du fichier>, puis cherche « `$nom sha256 » pour la comparer." -ForegroundColor Yellow
} else {
    Write-Host 'Calcul de l''empreinte SHA-256...' -ForegroundColor Cyan
    `$h = (Get-FileHash -LiteralPath `$fichier -Algorithm SHA256).Hash
    Set-Content -LiteralPath (`$fichier + '.sha256.txt') -Value "`$h  `$nom"
    Set-Content -LiteralPath '$($Script:FichierDernierIso -replace "'", "''")' -Value `$fichier
    Write-Host ''; Write-Host "Terminé : `$fichier" -ForegroundColor Green
    Write-Host "SHA-256 : `$h" -ForegroundColor Green
    Write-Host 'Compare cette empreinte avec une source publique avant d''installer (le nom du fichier est celui de Microsoft, cherche « nom-du-fichier sha256 »).' -ForegroundColor Yellow
    Start-Process explorer.exe -ArgumentList ('/select,"' + `$fichier + '"')
}
} catch { Write-Host ("Erreur : " + `$_.Exception.Message) -ForegroundColor Red }
"@
        Start-FenetrePowerShell "ISO massgrave.dev : $($prod.Nom)" $c -Toujours
    }
    function New-XmlInstallation([hashtable]$OptionsXml, [string]$CompteSaisi, [switch]$PourWtg) {
        $esc = { param($s) [System.Security.SecurityElement]::Escape([string]$s) }
        $comp = { param($nom) "    <component name=""$nom"" processorArchitecture=""amd64"" publicKeyToken=""31bf3856ad364e35"" language=""neutral"" versionScope=""nonSxS"" xmlns:wcm=""http://schemas.microsoft.com/WMIConfig/2002/State"" xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance"">" }
        $L = New-Object System.Collections.Generic.List[string]
        $L.Add('<?xml version="1.0" encoding="utf-8"?>')
        $L.Add('<unattend xmlns="urn:schemas-microsoft-com:unattend">')
        if (-not $PourWtg -and ([bool]$OptionsXml['SansTpm'])) {
            $L.Add('  <settings pass="windowsPE">'); $L.Add((& $comp 'Microsoft-Windows-Setup')); $L.Add('      <RunSynchronous>')
            $i = 1
            foreach ($v in 'BypassTPMCheck', 'BypassSecureBootCheck', 'BypassRAMCheck') {
                $L.Add("        <RunSynchronousCommand wcm:action=""add""><Order>$i</Order><Path>reg add HKLM\SYSTEM\Setup\LabConfig /v $v /t REG_DWORD /d 1 /f</Path></RunSynchronousCommand>"); $i++
            }
            $L.Add('      </RunSynchronous>'); $L.Add('    </component>'); $L.Add('  </settings>')
        }
        $cmds = @()
        # Langue de Windows choisie à la page Réinstallation : seulement si l'ISO l'a déjà, ou si « Créer l'ISO » l'ajoute.
        $langueWin = [string]$OptionsXml['LangueWindows']
        if ($langueWin -notmatch '^[a-z]{2,3}(-[A-Za-z0-9]+)+$') { $langueWin = '' }
        # Langue ajoutée par « Créer ton ISO » : ses fichiers sont dans \Tweakium\langue de l'ISO ou de la clé, avec le
        # script qui les ajoute au Windows installé (ScriptIso.CodeLangue). Rien à faire si l'ISO a déjà la langue.
        if ($langueWin -and -not $PourWtg) { $cmds += 'cmd /c for %d in (D E F G H I J K L M N O P Q R S T U V W X Y Z) do @if exist %d:\Tweakium\langue\ajouter-langue.ps1 powershell -NoProfile -ExecutionPolicy Bypass -File %d:\Tweakium\langue\ajouter-langue.ps1' }
        if ([bool]$OptionsXml['SansCompteMS']) { $cmds += 'reg add HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\OOBE /v BypassNRO /t REG_DWORD /d 1 /f' }
        if ([bool]$OptionsXml['SansCollecte']) { $cmds += 'reg add HKLM\SOFTWARE\Policies\Microsoft\Windows\OOBE /v DisablePrivacyExperience /t REG_DWORD /d 1 /f' }
        if ([bool]$OptionsXml['SansBitLocker']) { $cmds += 'reg add HKLM\SYSTEM\CurrentControlSet\Control\BitLocker /v PreventDeviceEncryption /t REG_DWORD /d 1 /f' }
        # Clé « déjà réglée » (app\CleReglee.cs) : Tweakium et le profil passent de la clé (\Tweakium) au nouveau Windows, puis les applis retirées sont enlevées de l'image.
        $tweakiumCle = (-not $PourWtg) -and [bool]$OptionsXml['TweakiumSurCle']
        if ($tweakiumCle) {
            $cmds += 'cmd /c for %d in (D E F G H I J K L M N O P Q R S T U V W X Y Z) do @if exist %d:\Tweakium\Tweakium.exe xcopy %d:\Tweakium C:\ProgramData\Tweakium\Cle\ /E /I /Y /Q'
            $cmds += 'cmd /c if exist C:\ProgramData\Tweakium\Cle\avant-session.ps1 powershell -NoProfile -ExecutionPolicy Bypass -File C:\ProgramData\Tweakium\Cle\avant-session.ps1'
        }
        if ($cmds.Count) {
            $L.Add('  <settings pass="specialize">'); $L.Add((& $comp 'Microsoft-Windows-Deployment')); $L.Add('      <RunSynchronous>')
            $i = 1
            foreach ($c in $cmds) { $L.Add("        <RunSynchronousCommand wcm:action=""add""><Order>$i</Order><Path>$(& $esc $c)</Path></RunSynchronousCommand>"); $i++ }
            $L.Add('      </RunSynchronous>'); $L.Add('    </component>'); $L.Add('  </settings>')
        }
        $L.Add('  <settings pass="oobeSystem">')
        $region = [bool]$OptionsXml['Region']
        if ($region -or $langueWin) {
            $L.Add((& $comp 'Microsoft-Windows-International-Core'))
            if ($region) {
                $clavier = ''; try { $clavier = [string]@((Get-WinUserLanguageList)[0].InputMethodTips)[0] } catch { }
                $sys = ''; try { $sys = (Get-WinSystemLocale).Name } catch { }
                if ($clavier) { $L.Add("      <InputLocale>$(& $esc $clavier)</InputLocale>") }
                if ($sys) { $L.Add("      <SystemLocale>$(& $esc $sys)</SystemLocale>") }
            }
            # Sans « région de ce PC » : clavier, formats et langue des programmes suivent la langue de Windows.
            if (-not $region) { $L.Add("      <InputLocale>$langueWin</InputLocale>"); $L.Add("      <SystemLocale>$langueWin</SystemLocale>") }
            if ($langueWin) { $L.Add("      <UILanguage>$langueWin</UILanguage>") }
            $L.Add("      <UserLocale>$(if ($region) { & $esc (Get-Culture).Name } else { $langueWin })</UserLocale>")
            $L.Add('    </component>')
        }
        $L.Add((& $comp 'Microsoft-Windows-Shell-Setup'))
        $nomCompte = ''
        if ([bool]$OptionsXml['CompteLocal']) { $nomCompte = ([string]$CompteSaisi).Trim() -replace '[\\/\[\]:;|=,+*?<>"@]', '' }
        $premiers = @()
        if ($nomCompte) {
            $n = & $esc $nomCompte
            $L.Add("      <AutoLogon><Enabled>true</Enabled><LogonCount>1</LogonCount><Username>$n</Username><Password><Value></Value><PlainText>true</PlainText></Password></AutoLogon>")
            $premiers += "net user &quot;$n&quot; /logonpasswordchg:yes"
            $premiers += 'net accounts /maxpwage:unlimited'
        }
        # Langue ajoutée pendant l'installation : elle ne devient pas d'elle-même la langue de l'écran de connexion ni celle
        # des comptes créés plus tard. On y copie les réglages de langue du premier compte (Windows 11, module International).
        if ($langueWin -and -not $PourWtg) { $premiers += (& $esc 'powershell -NoProfile -Command "if (Get-Command Copy-UserInternationalSettingsToSystem -ErrorAction SilentlyContinue) { Copy-UserInternationalSettingsToSystem -WelcomeScreen $true -NewUser $true }"') }
        # Première session : Tweakium s'ouvre et montre ce que le profil va remettre (rien n'est appliqué sans ton accord).
        if ($tweakiumCle) { $premiers += (& $esc 'cmd /c if exist C:\ProgramData\Tweakium\Cle\Tweakium.exe start "" C:\ProgramData\Tweakium\Cle\Tweakium.exe -Profil C:\ProgramData\Tweakium\Cle\profil-tweakium.json') }
        if ($premiers.Count) {
            $L.Add('      <FirstLogonCommands>')
            $i = 1
            foreach ($c in $premiers) { $L.Add("        <SynchronousCommand wcm:action=""add""><Order>$i</Order><CommandLine>$c</CommandLine></SynchronousCommand>"); $i++ }
            $L.Add('      </FirstLogonCommands>')
        }
        $oobe = @()
        if ([bool]$OptionsXml['SansCollecte']) { $oobe += '<HideEULAPage>true</HideEULAPage>' }
        if (([bool]$OptionsXml['SansCompteMS']) -or $nomCompte) { $oobe += '<HideOnlineAccountScreens>true</HideOnlineAccountScreens>' }
        if ([bool]$OptionsXml['SansCollecte']) { $oobe += '<ProtectYourPC>3</ProtectYourPC>' }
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
    function Save-XmlInstallation([hashtable]$OptionsXml, [string]$CompteSaisi) {
        $f = Join-Path $Script:Dossier 'autounattend.xml'
        [IO.File]::WriteAllText($f, (New-XmlInstallation $OptionsXml $CompteSaisi), (New-Object System.Text.UTF8Encoding($false)))
        return $f
    }
    function Start-CreationCle([int]$Numero, [string]$Iso, [hashtable]$Choix, [hashtable]$OptionsXml, [string]$CompteSaisi, [string]$NomVolume, [string]$DossierTweakium) {
        $num = $Numero
        if ($Script:Simulation) { Write-Journal '(simulation) La clé USB n''est pas effacée.' 'Attention'; return }
        if (-not (Test-Path -LiteralPath $Iso)) { Write-Journal "ISO introuvable : $Iso" 'Erreur'; return }
        $disque = Get-Disk -Number ([int]$num) -ErrorAction SilentlyContinue
        if (-not $disque -or $disque.BusType -ne 'USB' -or $disque.IsBoot -or $disque.IsSystem) { Write-Journal 'Ce disque n''est pas une clé USB : refusé.' 'Erreur'; return }
        $o = @{
            Schema = $(if ($Choix['Schema'] -eq 'MBR') { 'MBR' } else { 'GPT' })
            Fs = $(if ($Choix['Fs'] -eq 'NTFS') { 'NTFS' } else { 'FAT32' })
            Cluster = [int]$Choix['Cluster']
            Wtg = ($Choix['Mode'] -eq 'WTG')
            Rapide = ([bool]$OptionsXml['Rapide'])
            Passes = $(if ([bool]$OptionsXml['BlocsDefectueux']) { [int]$Choix['Passes'] } else { 0 })
            LabelEtendu = ([bool]$OptionsXml['LabelEtendu'])
            SanPolicy = ([bool]$OptionsXml['WtgSansDisques'])
        }
        if ($o.Wtg) { $o.Fs = 'NTFS' }
        $nom = ([string]$NomVolume).Trim() -replace '[^\w \-]', ''
        if (-not $nom) { $nom = 'WINSTALL' }
        $o.Label = if ($o.Fs -eq 'FAT32') { $nom.ToUpper().Substring(0, [Math]::Min(11, $nom.Length)) } else { $nom.Substring(0, [Math]::Min(32, $nom.Length)) }
        $xml = Save-XmlInstallation $OptionsXml $CompteSaisi
        $desc = "{0}, {1} Go (disque n°{2})" -f $disque.FriendlyName.Trim(), [Math]::Round($disque.Size / 1GB), $disque.Number
        $resume = "Schéma $($o.Schema), $($o.Fs)" + $(if ($o.Cluster) { ", unités de $($o.Cluster) octets" } else { '' }) + ", nom « $($o.Label) »" +
                  $(if ($o.Wtg) { ', Windows To Go' } else { ', installation standard' }) + $(if (-not $o.Rapide) { ', formatage complet' } else { '' }) +
                  $(if ($o.Passes) { ", test des blocs ($(Get-Pluriel $o.Passes 'passage' 'passages'))" } else { '' })
        $m1 = "Créer une clé Windows sur :`n`n    $desc`n`navec :`n    $iso`n`n$resume`n`nTOUT LE CONTENU DE CETTE CLÉ SERA EFFACÉ. Débranche tes autres clés et disques externes pour éviter toute erreur."
        $q = { param($s) "'" + ([string]$s -replace "'", "''") + "'" }
        $entete = @(
            "`$n = $([int]$num)", "`$iso = $(& $q $Iso)", "`$schema = '$($o.Schema)'", "`$fs = '$($o.Fs)'", "`$cluster = $($o.Cluster)",
            "`$label = $(& $q $o.Label)", "`$rapide = `$$($o.Rapide)", "`$passes = $($o.Passes)", "`$labelEtendu = `$$($o.LabelEtendu)",
            "`$wtg = `$$($o.Wtg)", "`$sanPolicy = `$$($o.SanPolicy)", "`$xml = $(& $q $xml)", "`$dossierTemp = $(& $q $Script:Dossier)",
            "`$tweakiumCle = $(& $q $DossierTweakium)", "`$piloteReseau = `$$([bool]$OptionsXml['PiloteReseau'])"
        ) -join "`r`n"
        Start-FenetrePowerShell 'Création de la clé USB Windows' ($entete + "`r`n" + $Script:CodeCle) -Toujours
    }
    $Script:CodeCle = @'
function Etape([string]$t, [int]$p) { Write-Progress -Activity 'Clé USB Windows' -Status $t -PercentComplete $p; Write-Host ("  " + $t) -ForegroundColor Cyan }
# Ligne de DISM : son pourcentage fait avancer la barre de Tweakium entre $De et $A (le reste va dans le journal).
function Get-LigneDism([string]$Ligne, [int]$De, [int]$A, [string]$Texte) {
    if ($Ligne -match '(\d{1,3}(?:[.,]\d+)?)\s?%') {
        $v = [Math]::Min(100, [double]($matches[1] -replace ',', '.'))
        Write-Progress -Activity 'Clé USB Windows' -Status $Texte -PercentComplete ($De + [int](($A - $De) * $v / 100))
        return
    }
    $Ligne
}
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
# L'ISO est ouvert sans lettre de lecteur : il n'apparaît pas dans « Ce PC » pendant la copie. Même code que
# ScriptIso.CodeOuvrir (app\ScriptIso.cs), qui explique le principe.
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
        if (-not $o.Volume) { throw "Windows n'arrive pas à ouvrir l'ISO." }
        # Déjà ouvert avec une lettre (double-clic dans l'Explorateur) : lu tel quel, laissé ouvert s'il l'était.
        $l = [string]$o.Volume.DriveLetter
        if ($l -match '^[A-Za-z]$') { $o.Dossier = $null; $o.Racine = $l + ':\'; return $o }
        [void][IO.Directory]::CreateDirectory($o.Dossier)
        $r = @(& mountvol.exe ($o.Dossier + '\') ([string]$o.Volume.Path) 2>&1)
        if ($LASTEXITCODE -ne 0) { throw ("Windows n'arrive pas à ouvrir l'ISO (mountvol : " + ((@($r) | ForEach-Object { [string]$_ }) -join ' ').Trim() + ').') }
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
# Copie tout le contenu de l'ISO sur la clé, sauf $Exclus. Les dossiers sont créés par .NET : New-Item -Force sur la
# racine de la clé (« F:\ ») échoue dans Windows PowerShell 5.1 avec « Le chemin d'accès n'a pas une forme conforme ».
function Copy-Iso([string]$Source, [string]$Cible, [string[]]$Exclus) {
    $fichiers = @(Get-ChildItem -LiteralPath ($Source + '\') -Recurse -File -Force | Where-Object { $Exclus -notcontains $_.FullName })
    if (-not $fichiers.Count) { throw 'L''ISO ouvert est vide.' }
    $total = ($fichiers | Measure-Object Length -Sum).Sum; if (-not $total) { $total = 1 }
    $fait = 0L; $palier = 0
    $chrono = [Diagnostics.Stopwatch]::StartNew()
    $tampon = New-Object byte[] (4MB)
    foreach ($f in $fichiers) {
        $rel = $f.FullName.Substring($Source.Length)
        $dest = $Cible + $rel
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($dest))
        if ($f.Length -gt 64MB) {
            # Gros fichier (install.wim : plusieurs Go) : copié par morceaux, la barre de Tweakium avance pendant sa copie.
            $de = New-Object IO.FileStream($f.FullName, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::Read, 4MB)
            try {
                $vers = New-Object IO.FileStream($dest, [IO.FileMode]::Create, [IO.FileAccess]::Write, [IO.FileShare]::None, 4MB)
                try {
                    $copie = 0L
                    while (($lu = $de.Read($tampon, 0, $tampon.Length)) -gt 0) {
                        $vers.Write($tampon, 0, $lu)
                        $copie += $lu
                        if ($chrono.ElapsedMilliseconds -ge 250) {
                            $chrono.Restart()
                            Write-Progress -Activity 'Clé USB Windows' -Status "Copie : $rel" -PercentComplete (12 + [int](70 * ($fait + $copie) / $total)) -CurrentOperation ('{0}/{1}' -f ($fait + $copie), $total)
                        }
                    }
                } finally { $vers.Dispose() }
            } finally { $de.Dispose() }
        }
        else { Copy-Item -LiteralPath $f.FullName -Destination $dest -Force }
        # Les fichiers d'un ISO sont en lecture seule et la copie garde cet attribut : enlevé, sinon autorun.inf (réécrit
        # plus bas) et les autres fichiers de la clé refusent d'être modifiés (« L'accès au chemin d'accès est refusé »).
        $a = [int][IO.File]::GetAttributes($dest)
        if ($a -band 1) { $a = $a -band -bnot 1; [IO.File]::SetAttributes($dest, [IO.FileAttributes]$(if ($a) { $a } else { 128 })) }
        $fait += $f.Length
        if ($chrono.ElapsedMilliseconds -ge 250 -or $fait -ge $total) {
            $chrono.Restart()
            Write-Progress -Activity 'Clé USB Windows' -Status "Copie : $rel" -PercentComplete (12 + [int](70 * $fait / $total)) -CurrentOperation ('{0}/{1}' -f $fait, $total)
        }
        $p = [int][Math]::Floor(100 * $fait / $total)
        if ($p -ge $palier + 10) { $palier = $p - ($p % 10); Write-Host "    $palier %" }
    }
    Write-Host ('    {0} fichiers copiés ({1} Go).' -f $fichiers.Count, [Math]::Round($total / 1GB, 1))
}
$efface = $false
$ouvert = $null
try {
$ErrorActionPreference = 'Stop'
$d = Get-Disk -Number $n
if ($d.BusType -ne 'USB' -or $d.IsBoot -or $d.IsSystem) { throw 'Ce disque n''est pas une clé USB : arrêt.' }
Write-Host ''
Write-Host ("Clé : {0}, {1} Go (disque n°{2})" -f $d.FriendlyName.Trim(), [Math]::Round($d.Size / 1GB), $n) -ForegroundColor Yellow
Write-Host "ISO : $iso" -ForegroundColor Yellow
Write-Host ("Options : {0}, {1}, {2}" -f $schema, $fs, $(if ($wtg) { 'Windows To Go' } else { 'installation standard' })) -ForegroundColor Yellow
Etape 'Effacement' 2
$efface = $true
Set-Disk -Number $n -IsReadOnly $false -ErrorAction SilentlyContinue
Set-Disk -Number $n -IsOffline $false -ErrorAction SilentlyContinue
if ((Get-Disk -Number $n).PartitionStyle -ne 'RAW') { Clear-Disk -Number $n -RemoveData -RemoveOEM -Confirm:$false }
if ($passes -gt 0) {
    Etape "Test des blocs défectueux ($(if ($passes -gt 1) { "$passes passages" } else { '1 passage' }), c'est long)" 3
    $mauvais = Test-Blocs $n $passes
    if ($mauvais) { Write-Host "$mauvais $(if ($mauvais -gt 1) { 'blocs' } else { 'bloc' }) de 4 Mo défectueux : cette clé n'est pas fiable, utilise-en une autre." -ForegroundColor Red; throw 'Clé défectueuse : arrêt.' }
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
# ISO déjà ouvert avec une lettre (par l'Explorateur ou par toi) : il est repris tel quel et laissé ouvert à la fin.
$ouvert = Open-TweakiumIso $iso 'cle'
try {
    $src = $ouvert.Racine.TrimEnd('\')
    if (-not (Test-Path -LiteralPath "$src\sources\boot.wim")) { throw "Ce n'est pas un ISO d'installation de Windows (sources\boot.wim absent)." }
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
        dism.exe /Apply-Image /ImageFile:"$image" /Index:$choix /ApplyDir:"$win\" | ForEach-Object { Get-LigneDism $_ 15 85 'Installation de Windows sur la clé (DISM, 10 à 30 minutes)' } | Out-Host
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
        if ($fs -eq 'FAT32' -and (Test-Path -LiteralPath "$src\Tweakium\Sauvegarde")) {
            # FAT32 refuse les fichiers de plus de 4 Go : ceux de ta sauvegarde restent sur ton disque de sauvegarde.
            foreach ($g in @(Get-ChildItem -LiteralPath "$src\Tweakium\Sauvegarde" -Recurse -File -Force | Where-Object { $_.Length -gt 4GB - 1 })) {
                $exclus += $g.FullName
                Write-Host ("  Plus de 4 Go, trop gros pour FAT32 : reste sur ton disque de sauvegarde ({0})." -f $g.FullName.Substring($src.Length)) -ForegroundColor Yellow
            }
        }
        Etape 'Copie des fichiers de Windows sur la clé' 12
        Copy-Iso $src $usb $exclus
        if ($fs -eq 'FAT32' -and $image) {
            if ((Get-Item -LiteralPath $image).Length -gt 4GB - 1) {
                if ($image -like '*.esd') { throw 'install.esd fait plus de 4 Go : choisis NTFS comme système de fichiers.' }
                Etape 'install.wim fait plus de 4 Go : découpage avec DISM (quelques minutes)' 85
                dism.exe /Split-Image /ImageFile:"$image" /SWMFile:"$usb\sources\install.swm" /FileSize:3800 | ForEach-Object { Get-LigneDism $_ 85 92 'install.wim fait plus de 4 Go : découpage avec DISM (quelques minutes)' } | Out-Host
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
        if ($tweakiumCle -and (Test-Path -LiteralPath (Join-Path $tweakiumCle 'Tweakium.exe'))) {
            Etape 'Copie de Tweakium et de tes réglages' 94
            # ISO déjà fait par Tweakium : son dossier \Tweakium est remplacé (sinon l'ancien profil gagnerait), sauf la
            # sauvegarde que « Créer l'ISO » a mise dedans, la note qui dit où elle est restée, et ta langue (\Tweakium\langue).
            if (Test-Path -LiteralPath "$usb\Tweakium") { Get-ChildItem -LiteralPath "$usb\Tweakium" -Force | Where-Object { 'Sauvegarde', 'sauvegarde-sur-disque.txt', 'langue' -notcontains $_.Name } | Remove-Item -Recurse -Force }
            else { New-Item -ItemType Directory -Path "$usb\Tweakium" -Force | Out-Null }
            Get-ChildItem -LiteralPath $tweakiumCle -Force | Where-Object { $_.Name -ne 'Sauvegarde' } | Copy-Item -Destination "$usb\Tweakium" -Recurse -Force
        }
        if ($piloteReseau) {
            # Windows Setup installe tout seul les pilotes du dossier $WinPEDriver$ à la racine de la clé.
            Etape 'Copie des pilotes réseau de ce PC' 95
            try {
                $infs = @(Get-CimInstance Win32_PnPSignedDriver -Filter "DeviceClass='NET'" -ErrorAction Stop | Where-Object { $_.InfName -like 'oem*.inf' } | ForEach-Object { $_.InfName } | Sort-Object -Unique)
                foreach ($inf in $infs) {
                    $d = Join-Path (Join-Path $usb '$WinPEDriver$') ([IO.Path]::GetFileNameWithoutExtension($inf))
                    New-Item -ItemType Directory -Path $d -Force | Out-Null
                    pnputil.exe /export-driver $inf $d | Out-Null
                }
                if ($infs.Count) { Write-Host "  $($infs.Count) $(if ($infs.Count -gt 1) { 'pilotes réseau ajoutés' } else { 'pilote réseau ajouté' }) : Windows les installera pendant l'installation." }
                else { Write-Host '  Aucun pilote réseau à ajouter : ceux de ce PC sont déjà dans Windows.' }
            } catch { Write-Host ('  Pilotes réseau non copiés : ' + $_.Exception.Message) -ForegroundColor Yellow }
        }
    }
} finally {
    Close-TweakiumIso $ouvert; $ouvert = $null
}
if ($labelEtendu -and -not $wtg) {
    # Le nom et l'icône de la clé dans l'Explorateur : ne fait jamais échouer la clé. L'autorun.inf copié de l'ISO peut
    # être en lecture seule ou caché : attributs remis à zéro avant de le réécrire.
    $ar = "$usb\autorun.inf"
    try {
        if ([IO.File]::Exists($ar)) { [IO.File]::SetAttributes($ar, [IO.FileAttributes]::Normal) }
        [IO.File]::WriteAllText($ar, "[autorun]`r`nicon=setup.exe,0`r`nlabel=$label", [Text.Encoding]::Unicode)
        attrib.exe +h +s $ar | Out-Null
    } catch { Write-Host ('  Nom de la clé dans l''Explorateur non changé : ' + $_.Exception.Message) -ForegroundColor Yellow }
}
Etape 'Vérification' 98
if (-not $wtg -and -not (Test-Path -LiteralPath "$usb\efi\boot\bootx64.efi") -and $schema -eq 'GPT') { Write-Host 'Attention : efi\boot\bootx64.efi absent, la clé risque de ne pas démarrer en UEFI.' -ForegroundColor Yellow }
Write-Progress -Activity 'Clé USB Windows' -Completed
Write-Host ''; Write-Host "Clé prête ($usb). Démarre le PC dessus avec le menu de démarrage (F12, F11, F8 ou Échap selon la marque de la carte mère ou du PC)." -ForegroundColor Green
if (-not $wtg -and $tweakiumCle) { Write-Host 'Tweakium est sur la clé : il s''ouvrira tout seul à ta première session et te montrera ce que ton profil va remettre.' -ForegroundColor Green }
if (-not $wtg) { Write-Host 'Les réponses (compte local, sans TPM, etc.) sont dans autounattend.xml à la racine de la clé.' -ForegroundColor Green }
} catch {
    if (-not $efface -and $_.Exception.Message -like 'Annulé*') { Write-Host $_.Exception.Message -ForegroundColor Yellow; exit 2 }
    Write-Host ("Erreur : " + $_.Exception.Message) -ForegroundColor Red
    Close-TweakiumIso $ouvert
    if ($efface) { Write-Host 'La clé n''est PAS prête : elle a été effacée, mais Windows n''y a pas été copié en entier. Ne démarre pas dessus : recrée-la.' -ForegroundColor Red }
    exit 1
}
'@
    $Script:DossierOutils = if ($Script:ModeExe) { Join-Path (Join-Path $env:ProgramData 'Tweakium') 'outils' } else { Join-Path $Script:Racine 'outils' }
    $Script:FichierDernierIso = Join-Path $Script:Dossier 'dernier-iso.txt'
    function Get-CheminRufus { $f = Join-Path $Script:DossierOutils 'rufus.exe'; if (Test-Path -LiteralPath $f) { return $f }; return $null }
    function Start-Rufus([switch]$MettreAJour) {
        $iso = ''
        try { if (Test-Path -LiteralPath $Script:FichierDernierIso) { $x = (Get-Content -LiteralPath $Script:FichierDernierIso -Raw).Trim(); if ($x -and (Test-Path -LiteralPath $x)) { $iso = $x } } } catch { }
        # Rufus déjà ouvert (ou encore en train de lire les disques, sans fenêtre) : on ne le relance pas. Plusieurs Rufus
        # lancés d'un coup se bloquent ensemble sur le service de disque virtuel, et Gestion des disques avec eux.
        if ($Script:Simulation) { Write-Journal '(simulation) Rufus n''est pas lancé.' 'Attention'; return }
        $deja = @(Get-Process -Name 'rufus*' -ErrorAction SilentlyContinue)
        if ($deja.Count) { Write-Journal 'Rufus est déjà ouvert : il n''est pas relancé. S''il ne s''affiche pas encore, attends un peu (il lit les disques au démarrage).' 'Attention'; return }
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
    function Start-AssistantApres([string]$Source, [string[]]$Etapes, [bool]$Effacer) {
        $src = $Source
        $choix = @($Etapes)
        $l = New-Object System.Text.StringBuilder
        [void]$l.AppendLine("`$src = '$($src -replace "'", "''")'")
        # Effacer : sauvegarde venue avec Windows (dans C:\ProgramData\Tweakium\Cle) ; chaque dossier remis en place est retiré
        # de la copie pour libérer la place. Les petits fichiers (applis, Wi-Fi, pilotes) restent pour la page Après réinstallation.
        [void]$l.AppendLine("`$effacer = `$$([bool]$Effacer)")
        if ($choix -contains 'Fichiers') {
            [void]$l.AppendLine($Script:CodeCopie)
            [void]$l.AppendLine('$copies = @()')
            foreach ($e in $Script:ElementsSauvegarde) {
                foreach ($cible in @((& $e.Dossier), $(if ($e.Extra) { & $e.Extra }))) {
                    if (-not $cible) { continue }
                    $leaf = Split-Path $cible -Leaf
                    $c = $cible -replace "'", "''"
                    [void]$l.AppendLine("`$d = Join-Path `$src '$($e.Cle)\$($leaf -replace "'", "''")'; if (Test-Path -LiteralPath `$d) { `$copies += @{ Source = `$d; Cible = '$c'; Nom = '$($e.Nom -replace "'", "''")'; Chemin = '$c'; Options = @('/XO') } }")
                }
            }
            # Effacer : chaque dossier bien remis est retiré de la copie venue avec Windows (place libérée).
            [void]$l.AppendLine('if ($copies.Count) { Copy-AvecProgression $copies ''Remise de ta sauvegarde''; if ($effacer) { foreach ($c in $copies) { if ($c.Code -lt 8) { Remove-Item -LiteralPath $c.Source -Recurse -Force -ErrorAction SilentlyContinue } } } }')
        }
        if ($choix -contains 'Pilotes') { [void]$l.AppendLine('if (Test-Path -LiteralPath (Join-Path $src "Pilotes")) { Write-Progress -Activity "Après réinstallation" -Status "Pilotes"; Write-Host "== Pilotes" -ForegroundColor Yellow; pnputil /add-driver (Join-Path $src "Pilotes\*.inf") /subdirs /install | Out-Host }') }
        if ($choix -contains 'Wifi') { [void]$l.AppendLine('Write-Progress -Activity "Après réinstallation" -Status "Réseaux Wi-Fi"; foreach ($f in @(Get-ChildItem -LiteralPath (Join-Path $src "Wi-Fi") -Filter *.xml -ErrorAction SilentlyContinue)) { netsh wlan add profile filename="$($f.FullName)" user=all | Out-Host }') }
        if ($choix -contains 'Applis') { [void]$l.AppendLine('$j = Join-Path $src "applis-winget.json"; if ((Test-Path -LiteralPath $j) -and (Get-Command winget -ErrorAction SilentlyContinue)) { Write-Progress -Activity "Après réinstallation" -Status "Applis (winget)"; Write-Host "== Applis (winget te demandera d''accepter les conditions de chaque éditeur)" -ForegroundColor Yellow; winget import -i $j --accept-source-agreements --ignore-unavailable | Out-Host } else { Write-Host "applis-winget.json ou winget absent." -ForegroundColor DarkYellow }') }
        # Les applis que winget ne connaissait pas (liste faite par la sauvegarde) : rappelées en une ligne, à réinstaller soi-même.
        if ($choix -contains 'Applis') { [void]$l.AppendLine($Script:CodeSauvegarde); [void]$l.AppendLine('$h = Join-Path $src "applis-hors-winget.txt"; if (Test-Path -LiteralPath $h) { Write-ResumeHorsWinget @(Get-Content -LiteralPath $h -Encoding UTF8 | Where-Object { $_.Trim() }) }') }
        [void]$l.AppendLine('Write-Host ""; Write-Host "Terminé. Retourne dans Tweakium et clique « Appliquer », puis redémarre le PC." -ForegroundColor Green')
        if (@($choix | Where-Object { $_ -ne 'Profil' }).Count) { Start-FenetrePowerShell 'Après réinstallation' $l.ToString() }
    }

    # ----- Pilotes -----
    function Install-PilotesWU([string[]]$Ids) {
        $ids = @($Ids)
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
    # $GarderApp : Nvidia App est installée et l'utilisateur la garde. L'installeur de Nvidia désinstalle ce qui manque
    # au paquet : le paquet est alors gardé en entier (sinon Nvidia App serait désinstallée).
    function Install-PiloteNvidia([string]$Fichier, [string]$Url, [bool]$HdAudio, [bool]$PhysX, [bool]$Propre, [bool]$GarderApp) {
        if (-not $Fichier) {
            $Fichier = ''
            if ($Url -notmatch '^https://[a-z0-9.-]*\.(nvidia\.com|geforce\.com)/') { Write-Journal "Adresse de téléchargement inattendue, refusée : $Url" 'Erreur'; return }
        } else { $Url = '' }
        $garder = @('Display.Driver', 'NVI2', 'NvCpl')
        if ($HdAudio) { $garder += 'HDAudio' }
        if ($PhysX) { $garder += 'PhysX' }
        if (-not $Script:Simulation) { [void](New-PointRestauration) }
        $q = { param($s) "'" + ([string]$s -replace "'", "''") + "'" }
        $journal = Join-Path $env:ProgramData 'Tweakium\journal-pilote-nvidia'
        $code = "`$url = $(& $q $url)`r`n`$fichier = $(& $q $Fichier)`r`n`$garder = @(" + (($garder | ForEach-Object { "'$_'" }) -join ',') + ")`r`n`$propre = `$$propre`r`n`$garderTout = `$$GarderApp`r`n`$journal = $(& $q $journal)`r`n" + @'
$dossier = Join-Path $env:SystemRoot 'Temp\Tweakium-Nvidia'
try {
    $ErrorActionPreference = 'Stop'
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    Remove-Item -LiteralPath $dossier -Recurse -Force -ErrorAction SilentlyContinue
    New-Item -ItemType Directory -Path $dossier -Force | Out-Null
    if (-not $fichier) {
        $fichier = Join-Path $dossier 'pilote.exe'
        Write-Host "Téléchargement chez Nvidia : $url" -ForegroundColor Cyan
        # Lu par morceaux : la barre de Tweakium montre les Mo reçus, la vitesse et le temps restant (le pilote fait plusieurs centaines de Mo).
        $req = [Net.HttpWebRequest]::Create($url); $req.UserAgent = 'Tweakium'; $req.Timeout = 60000; $req.ReadWriteTimeout = 120000
        $rep = $req.GetResponse()
        try {
            $total = $rep.ContentLength; $recu = 0L
            $flux = $rep.GetResponseStream()
            $sortie = New-Object IO.FileStream($fichier, [IO.FileMode]::Create, [IO.FileAccess]::Write, [IO.FileShare]::None, 1MB)
            try {
                $tampon = New-Object byte[] (1MB)
                $chrono = [Diagnostics.Stopwatch]::StartNew()
                while (($n = $flux.Read($tampon, 0, $tampon.Length)) -gt 0) {
                    $sortie.Write($tampon, 0, $n); $recu += $n
                    if ($chrono.ElapsedMilliseconds -ge 250) {
                        $chrono.Restart()
                        if ($total -gt 0) { Write-Progress -Activity 'Pilote Nvidia' -Status 'Téléchargement chez Nvidia' -PercentComplete ([int](100 * $recu / $total)) -CurrentOperation ('{0}/{1}' -f $recu, $total) }
                    }
                }
            } finally { $sortie.Dispose(); $flux.Dispose() }
            if ($total -gt 0 -and $recu -lt $total) { throw ('Téléchargement coupé ({0:N0} Mo sur {1:N0}).' -f ($recu / 1MB), ($total / 1MB)) }
        } finally { $rep.Close() }
        Write-Progress -Activity 'Pilote Nvidia' -Status 'Vérification de la signature'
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
    if ($garderTout) {
        Write-Host 'Nvidia App est installée : rien n''est retiré du paquet, pour ne pas la désinstaller.'
    } else {
        foreach ($d in @(Get-ChildItem -LiteralPath $ext -Directory)) {
            if ($garder -notcontains $d.Name) { Write-Host "  retiré : $($d.Name)"; Remove-Item -LiteralPath $d.FullName -Recurse -Force }
        }
    }
    # setup.cfg ne doit plus réclamer les composants retirés.
    $cfg = "$ext\setup.cfg"
    if (Test-Path -LiteralPath $cfg) {
        $lignes = Get-Content -LiteralPath $cfg | Where-Object { $_ -notmatch 'EulaHtmlFile|FunctionalConsentFile|PrivacyPolicyFile' }
        Set-Content -LiteralPath $cfg -Value $lignes -Encoding UTF8
    }
    # Journal de l'installeur de Nvidia (gardé pour comprendre un échec).
    Remove-Item -LiteralPath $journal -Recurse -Force -ErrorAction SilentlyContinue
    New-Item -ItemType Directory -Path $journal -Force | Out-Null
    $args2 = '-s -noreboot -noeula' + $(if ($propre) { ' -clean' } else { '' }) + " -log:$journal -loglevel:6"
    Write-Host 'Installation du pilote (l''écran va clignoter)...' -ForegroundColor Cyan
    $p = Start-Process -FilePath "$ext\setup.exe" -ArgumentList $args2 -Wait -PassThru
    # Codes de l'installeur de Nvidia : 0 = installé ; 1 = installé, redémarrage demandé ; 0xE0E00001 = annulé ;
    # 0xE0E0xxxx et 0x8xxxxxxx = échec (0xE0E00000 : erreur interne de l'installeur).
    $c = [int]$p.ExitCode
    $hex = '0x{0:X8}' -f $c
    Remove-Item -LiteralPath $dossier -Recurse -Force -ErrorAction SilentlyContinue
    if ($c -eq 0) { Write-Host 'Pilote installé. Pas besoin de redémarrer.' -ForegroundColor Green }
    elseif ($c -eq 1) { Write-Host 'Pilote installé. Nvidia demande de redémarrer le PC pour finir.' -ForegroundColor Yellow }
    elseif ($hex -eq '0xE0E00001') { throw "Installation annulée par l'installeur de Nvidia (code $hex)." }
    else { throw "L'installeur de Nvidia a échoué (code $hex). Redémarre le PC puis réessaie. Son journal : $journal" }
} catch {
    Remove-Item -LiteralPath $dossier -Recurse -Force -ErrorAction SilentlyContinue
    throw
}
'@
        Start-FenetrePowerShell 'Pilote Nvidia allégé' $code
    }
    $Script:AppNvcp = 'shell:AppsFolder\NVIDIACorp.NVIDIAControlPanel_56jybvy8sckqj!NVIDIACorp.NVIDIAControlPanel'
    $Script:DossierNvcp = Join-Path $env:ProgramFiles 'NVIDIA Corporation\Control Panel Client'
    function Get-CheminNvcp {
        $exe = Join-Path $Script:DossierNvcp 'nvcplui.exe'
        if (Test-Path -LiteralPath $exe) { return $exe }
        return $null
    }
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
    }

    # ----- Mise à jour de l'outil -----
    $Script:FichierDepot = Join-Path $Script:Racine 'github-repo.txt'
    function Get-DepotGitHub {
        # github-repo.txt : à côté du script (version dossier, ou intégré au .exe), sinon dans ProgramData\Tweakium.
        if ($Script:Integre) { $d = [string](Get-TexteInterne 'github-repo.txt'); if ($d.Trim() -match '^[\w.-]+/[\w.-]+$') { return $d.Trim() } }
        foreach ($f in @($Script:FichierDepot, (Join-Path $Script:Dossier 'github-repo.txt'))) {
            try { if (Test-Path -LiteralPath $f) { $d = (Get-Content -LiteralPath $f -Raw).Trim(); if ($d -match '^[\w.-]+/[\w.-]+$') { return $d } } } catch { }
        }
        return $null
    }
    function Start-MiseAJour([string]$Url, [string]$NouvelleVersion) {
        if ($Url -notmatch '^https://(github\.com|objects\.githubusercontent\.com)/') { Open-Lien "https://github.com/$(Get-DepotGitHub)/releases/latest"; return }
        $code = "`$url = '$($Url -replace "'", "''")'`r`n`$v = '$($NouvelleVersion -replace "'", "''")'`r`n`$exe = `$$($Script:ModeExe)`r`n" + @'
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
    return
}

# Lancé à la main sans -Moteur ni -Console : l'interface graphique est dans Tweakium.exe ; menu texte en attendant.
Write-Host "L'interface graphique de Tweakium est dans Tweakium.exe. Menu texte :" -ForegroundColor Yellow
Start-Sleep -Seconds 2
Start-ModeConsole
