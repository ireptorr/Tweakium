# Veille des sources (19/12/2026) : chaque semaine, Tweakium regarde ce qui a changé dans les projets d'où viennent ses
# réglages. Ce fichier ajoute les nouveautés retenues qui ne trouvent pas leur place dans le fichier d'une source :
# - Bloatynosy (builtbybel/Bloatynosy, licence MIT), qui succède à ThisIsWin11 : éclairage dynamique, presse-papiers dans
#   le cloud, Windows à la une sur l'écran de verrouillage, disposition du menu Démarrer, réglages d'Edge, et des valeurs
#   ajoutées à des lignes qui existaient déjà (fusions) ;
# - Winaero Tweaker 1.66 : l'idée de rouvrir l'ancien Bloc-notes (sa façon de faire n'est pas publiée : la méthode est
#   celle de Windows, l'alias de l'appli coupé pour notepad.exe).
# Les règles de Bloatynosy que Microsoft a rendues obsolètes (mode joueur d'Edge, retiré à la version 141, et
# CopilotCDPPageContext, remplacé à la version 133) ne sont pas reprises.
#
# Chargé en dernier (après Explorateur.ps1 et EffetsVisuels.ps1) : il ajoute lui-même ses textes, ses phrases courtes et
# son classement.

if (-not $Script:TextesClairs) { $Script:TextesClairs = @{} }
if (-not $Script:TextesCourts) { $Script:TextesCourts = @{} }

# Un réglage : N titre, L ce que c'est, P pour qui, R ce que tu perds, C la phrase courte sous le nom.
function Add-ReglageVeille([string]$Id, [string]$Place, [string]$Niveau, [string]$Impact, [string]$Source, [string]$N, [string]$L, [string]$P, [string]$R, [string]$C, [hashtable]$Extra) {
    $Script:TextesClairs[$Id] = @{ N = $N; L = $L; P = $P; R = $R }
    $Script:TextesCourts[$Id] = @{ C = $C }
    $Script:ThemeParId[$Id] = $Place
    $t = @{ Id = $Id; Categorie = 'Veille'; Niveau = $Niveau; Impact = $Impact; Nom = $N; Description = $L; Risque = $R; Presets = @(); SourceReelle = $Source }
    foreach ($k in $Extra.Keys) { $t[$k] = $Extra[$k] }
    $Script:Tweaks += $t
}

# Valeurs reprises de Bloatynosy par une ligne qui existe déjà : la ligne masquée donne ses valeurs à l'autre (Fusions)
# ou seulement sa source quand tout y est déjà (Doublons).
function Add-ComplementVeille([string]$Id, [string]$Nom, [string]$Garde, [array]$Registre) {
    $t = @{ Id = $Id; Categorie = 'Complément'; Niveau = 'S'; Impact = 'Réglage'; Nom = $Nom; Description = $Nom; Risque = ''; Presets = @(); SourceReelle = 'Bloatynosy' }
    if ($Registre) { $t.Registre = @($Registre); $Script:Fusions[$Id] = $Garde }
    else { $Script:Doublons[$Id] = $Garde }
    $Script:Tweaks += $t
}

# ----- Jeu et performances ----------------------------------------------------------------------------------
Add-ReglageVeille 'BLO_EclairageDynamique' 'Jeu et performances|Souris et clavier' 'S' 'Confort' 'Bloatynosy' `
    'Couper l''éclairage dynamique de Windows' `
    'Windows 11 peut piloter lui-même les lumières RGB du clavier, de la souris et du boîtier (« Éclairage dynamique »). Ce réglage le coupe et rend la main au logiciel de la marque : les deux ne se disputent plus les couleurs.' `
    'Ceux qui règlent leurs lumières RGB avec le logiciel de la marque (iCUE, G HUB, Synapse, Armoury Crate…).' `
    'Les lumières ne se règlent plus depuis les Paramètres de Windows, ni selon l''appli ouverte.' `
    'Le logiciel de ta marque garde la main sur tes lumières RGB.' `
    @{ Registre = @(
        RegVal 'HKCU:\Software\Microsoft\Lighting' 'AmbientLightingEnabled' 0
        RegVal 'HKCU:\Software\Microsoft\Lighting' 'ControlledByForegroundApp' 0
    ) }

# ----- Confidentialité --------------------------------------------------------------------------------------
Add-ReglageVeille 'BLO_PressePapiersCloud' 'Confidentialité|Télémétrie et diagnostic' 'S' 'Propreté (0 FPS)' 'Bloatynosy' `
    'Garder le presse-papiers sur ce PC' `
    'Ce que tu copies ne passe plus par ton compte Microsoft pour aller sur tes autres appareils. L''historique du presse-papiers (Windows + V) marche toujours, sur ce PC.' `
    'Pour toi si tu ne colles pas ailleurs (autre PC, téléphone) ce que tu as copié ici.' `
    'Plus de copier sur un appareil pour coller sur un autre.' `
    'Ce que tu copies ne part plus dans le cloud de Microsoft.' `
    @{ Registre = @( RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\System' 'AllowCrossDeviceClipboard' 0 ) }

# Identifiant publicitaire et « expériences personnalisées » : la ligne de télémétrie les coupait pour ton compte, les règles
# officielles de Windows les coupent pour tous les comptes du PC et grisent l'interrupteur des Paramètres.
Add-ComplementVeille 'BLO_TelemetrieStrategies' 'Identifiant publicitaire et expériences personnalisées coupés pour tous les comptes' 'Telemetrie' @(
    RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\AdvertisingInfo' 'DisabledByGroupPolicy' 1
    RegVal 'HKCU:\Software\Policies\Microsoft\Windows\CloudContent' 'DisableTailoredExperiencesWithDiagnosticData' 1
)

# ----- Interface --------------------------------------------------------------------------------------------
Add-ReglageVeille 'BLO_SpotlightVerrouillage' 'Interface|Connexion et verrouillage' 'S' 'Propreté (0 FPS)' 'Bloatynosy' `
    'Plus de photos « Windows à la une » sur l''écran de verrouillage' `
    'L''écran de verrouillage ne télécharge plus chaque jour une photo de Microsoft avec ses textes : il garde une image fixe, que tu choisis dans Paramètres > Personnalisation > Écran de verrouillage.' `
    'Ceux qui préfèrent leur propre image, ou un écran de verrouillage sans contenu de Microsoft.' `
    'Plus de nouvelle photo chaque jour sur l''écran de verrouillage.' `
    'Une image fixe au lieu des photos du jour de Microsoft.' `
    @{ Registre = @( RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager' 'RotatingLockScreenEnabled' 0 ) }
$Script:Inutiles['BLO_SpotlightVerrouillage'] = @{ Si = @('EcranVerrouillage'); Note = 'Peu utile : l''écran de verrouillage est déjà retiré.' }

Add-ReglageVeille 'BLO_DemarrerPlusEpingles' 'Interface|Barre des tâches et menu Démarrer' 'S' 'Confort' 'Bloatynosy' `
    'Plus d''applis épinglées dans le menu Démarrer' `
    'Choisit la disposition « Plus d''épingles » du menu Démarrer : une rangée d''applis épinglées en plus, et moins de place pour la partie « Recommandé ».' `
    'Ceux qui lancent leurs applis depuis les épingles du menu Démarrer.' `
    'Moins de fichiers récents et de recommandations visibles dans le menu Démarrer.' `
    'Une rangée d''épingles en plus, moins de recommandations.' `
    @{ Registre = @( RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced' 'Start_Layout' 1 ) }

# Le panneau du téléphone dans le menu Démarrer : en plus de le couper, il reste fermé (Bloatynosy).
Add-ComplementVeille 'BLO_PanneauTelephone' 'Panneau du téléphone fermé dans le menu Démarrer' 'W11D_MobileDemarrage' @(
    RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Start' 'RightCompanionToggledOpen' 0
)

# ----- Applis Windows : l'ancien Bloc-notes -----------------------------------------------------------------
# Quand le nouveau Bloc-notes (appli du Store) est installé, Windows renvoie notepad.exe vers lui : sous-clés de
# « Image File Execution Options\notepad.exe » avec AppExecutionAliasRedirect = 1 (c'est ce que coupe l'interrupteur
# « Alias d'exécution » de notepad.exe dans Paramètres), et une entrée App Paths de ton compte pour Windows + R.
# Ce réglage coupe ces deux renvois et garde ce qu'il a changé pour tout remettre. Les fichiers .txt gardent l'appli choisie
# dans Applications par défaut (Windows protège ce choix : aucun outil ne peut le changer à ta place).
$Script:CleBlocNotesIfeo = 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\notepad.exe'
$Script:CleBlocNotesAppPaths = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\App Paths\notepad.exe'
Add-ReglageVeille 'WA_BlocNotesClassique' 'Applis Windows|Store et applis' 'S' 'Confort' 'Winaero' `
    'Ouvrir l''ancien Bloc-notes' `
    'Quand un programme ou la commande « notepad » (Windows + R) ouvre le Bloc-notes, c''est l''ancien qui s''ouvre : instantané, sans onglets, sans Copilot ni compte. Le nouveau reste dans le menu Démarrer, et tes fichiers .txt s''ouvrent toujours avec l''appli choisie dans Applications par défaut.' `
    'Ceux qui préfèrent le Bloc-notes classique, plus léger.' `
    'Pas d''onglets ni de brouillons gardés quand c''est l''ancien qui s''ouvre. S''il manque à ce Windows, il est ajouté par Windows Update (fonction « Bloc-notes (système) ») et reste installé si tu éteins l''interrupteur.' `
    'L''ancien Bloc-notes, plus léger, au lieu du nouveau.' `
    @{
        # Déjà fait : le nouveau Bloc-notes n'est pas installé (Windows LTSC, appli retirée), ou ses renvois sont coupés.
        Verifier = @(
            VerifOu (VerifAppx 'Microsoft.WindowsNotepad' $false) (VerifTous `
                ((RegVal "$Script:CleBlocNotesIfeo\0" 'AppExecutionAliasRedirect' 0) + @{ SiAbsente = $true }) `
                ((RegVal "$Script:CleBlocNotesIfeo\1" 'AppExecutionAliasRedirect' 0) + @{ SiAbsente = $true }) `
                ((RegVal "$Script:CleBlocNotesIfeo\2" 'AppExecutionAliasRedirect' 0) + @{ SiAbsente = $true }))
        )
        Appliquer = {
            param($d)
            $exe = Join-Path $env:SystemRoot 'System32\notepad.exe'
            if (-not (Test-Path -LiteralPath $exe)) {
                Write-Journal '  Ancien Bloc-notes absent : ajout de la fonction « Bloc-notes (système) » de Windows…'
                Add-WindowsCapability -Online -Name 'Microsoft.Windows.Notepad.System~~~~0.0.1.0' -ErrorAction Stop | Out-Null
                if (-not (Test-Path -LiteralPath $exe)) { throw 'Windows n''a pas pu ajouter l''ancien Bloc-notes.' }
            }
            $d.Renvois = @()
            foreach ($k in @(Get-ChildItem -LiteralPath $Script:CleBlocNotesIfeo -ErrorAction SilentlyContinue)) {
                $v = (Get-ItemProperty -LiteralPath $k.PSPath -Name 'AppExecutionAliasRedirect' -ErrorAction SilentlyContinue).AppExecutionAliasRedirect
                if ($v -ne 1) { continue }
                Set-ItemProperty -LiteralPath $k.PSPath -Name 'AppExecutionAliasRedirect' -Value 0 -Type DWord
                $d.Renvois += $k.PSChildName
            }
            if (Test-Path -LiteralPath $Script:CleBlocNotesAppPaths) {
                $cle = Get-Item -LiteralPath $Script:CleBlocNotesAppPaths
                $defaut = [string]$cle.GetValue('', $null, 'DoNotExpandEnvironmentNames')
                if ($defaut -like '*\WindowsApps\*') {
                    $d.AppPaths = @{ Defaut = $defaut; Path = [string]$cle.GetValue('Path', $null, 'DoNotExpandEnvironmentNames'); PathExistait = ($cle.GetValueNames() -contains 'Path') }
                    Set-Item -LiteralPath $Script:CleBlocNotesAppPaths -Value $exe
                    Set-ItemProperty -LiteralPath $Script:CleBlocNotesAppPaths -Name 'Path' -Value (Split-Path -Parent $exe)
                }
            }
            if ($d.Renvois.Count -eq 0 -and -not $d.AppPaths) { Write-Journal '  Le nouveau Bloc-notes ne prend pas la place de l''ancien sur ce PC : rien à changer.' }
        }
        Annuler = {
            param($d)
            foreach ($n in @($d.Renvois)) {
                if (-not $n) { continue }
                $k = Join-Path $Script:CleBlocNotesIfeo ([string]$n)
                if (Test-Path -LiteralPath $k) { Set-ItemProperty -LiteralPath $k -Name 'AppExecutionAliasRedirect' -Value 1 -Type DWord }
            }
            if ($d.AppPaths -and (Test-Path -LiteralPath $Script:CleBlocNotesAppPaths)) {
                Set-Item -LiteralPath $Script:CleBlocNotesAppPaths -Value ([string]$d.AppPaths.Defaut)
                if ($d.AppPaths.PathExistait) { Set-ItemProperty -LiteralPath $Script:CleBlocNotesAppPaths -Name 'Path' -Value ([string]$d.AppPaths.Path) }
                else { Remove-ItemProperty -LiteralPath $Script:CleBlocNotesAppPaths -Name 'Path' -ErrorAction SilentlyContinue }
            }
        }
    }

# ----- Navigateurs : Microsoft Edge (règles officielles d'Edge, idées de Bloatynosy) ------------------------
if (Get-Command New-ReglageNavigateur -ErrorAction SilentlyContinue) {
    $EdgeVeille = 'HKLM:\SOFTWARE\Policies\Microsoft\Edge'
    $Script:Tweaks += (New-ReglageNavigateur 'NAV_Edge_ImportLancement' 'Microsoft Edge' 'S' $true `
        'Edge ne reprend plus les données de Chrome à chaque lancement' `
        'Edge peut proposer de copier tes favoris, mots de passe et historique de Chrome, puis le refaire à chaque ouverture. Ce réglage coupe cette copie automatique.' `
        'Pour tout le monde.' `
        'Rien. Tu peux toujours importer tes données une fois, à la main, dans les paramètres d''Edge.' `
        @( RegVal $EdgeVeille 'ImportOnEachLaunch' 0 )) + @{ SourceReelle = 'Bloatynosy' }
    $Script:Tweaks += (New-ReglageNavigateur 'NAV_Edge_Connexion' 'Microsoft Edge' 'A' $false `
        'Interdire la connexion à un compte dans Edge' `
        'Personne ne peut se connecter à un compte Microsoft ou professionnel dans Edge : rien n''est synchronisé ni relié à un compte, Edge reste un navigateur local.' `
        'Ceux qui utilisent Edge sans compte, ou seulement pour dépanner.' `
        'Plus de synchronisation des favoris, mots de passe et onglets entre tes appareils, ni de connexion automatique aux sites de Microsoft dans Edge.' `
        @( RegVal $EdgeVeille 'BrowserSignin' 0 )) + @{ SourceReelle = 'Bloatynosy' }
    $Script:Tweaks += (New-ReglageNavigateur 'NAV_Edge_LiensRapides' 'Microsoft Edge' 'S' $false `
        'Masquer les liens rapides du Nouvel onglet d''Edge' `
        'La page Nouvel onglet d''Edge n''affiche plus sa rangée de liens rapides (sites épinglés et sites sponsorisés), ni les sites les plus visités sous la barre de recherche.' `
        'Ceux qui veulent un Nouvel onglet avec seulement la recherche.' `
        'Tes propres liens rapides disparaissent aussi du Nouvel onglet. Tes favoris ne sont pas touchés.' `
        @( RegVal $EdgeVeille 'NewTabPageQuickLinksEnabled' 0 )) + @{ SourceReelle = 'Bloatynosy' }
    $Script:TextesCourts['NAV_Edge_ImportLancement'] = @{ C = 'Plus de copie de Chrome vers Edge à chaque ouverture.' }
    $Script:TextesCourts['NAV_Edge_Connexion'] = @{ C = 'Edge sans compte : rien n''est synchronisé.' }
    $Script:TextesCourts['NAV_Edge_LiensRapides'] = @{ C = 'Un Nouvel onglet avec seulement la recherche.' }
    # Déjà là, avec des valeurs de Bloatynosy en plus (IA de Chrome, Copilot d'Edge) : la source est créditée sur la ligne.
    Add-ComplementVeille 'BLO_ChromeIA' 'Déjà présent : NAV_Chrome_IA' 'NAV_Chrome_IA' $null
    Add-ComplementVeille 'BLO_EdgeCopilot' 'Déjà présent : NAV_Edge_Copilot' 'NAV_Edge_Copilot' $null
}

# Déjà là : le redémarrage forcé à l'heure prévue est coupé avec « Pas de redémarrage automatique » (Winaero.ps1).
Add-ComplementVeille 'BLO_RedemarrageAuto' 'Déjà présent : WA_PasDeRedemarrage' 'WA_PasDeRedemarrage' $null

# Réglages de goût : jamais allumés par « Activer les réglages sans risque ».
$Script:AuChoix += @('BLO_EclairageDynamique', 'BLO_SpotlightVerrouillage', 'BLO_DemarrerPlusEpingles', 'WA_BlocNotesClassique', 'NAV_Edge_LiensRapides')
