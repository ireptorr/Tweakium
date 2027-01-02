# Veille des sources (19/12/2026) : chaque semaine, Tweakium regarde ce qui a changé dans les projets d'où viennent ses
# réglages. Ce fichier ajoute les nouveautés retenues qui ne trouvent pas leur place dans le fichier d'une source :
# - Bloatynosy (builtbybel/Bloatynosy, licence MIT), qui succède à ThisIsWin11 : éclairage dynamique, presse-papiers dans
#   le cloud, Windows à la une sur l'écran de verrouillage, disposition du menu Démarrer, réglages d'Edge, et des valeurs
#   ajoutées à des lignes qui existaient déjà (fusions) ;
# - Winaero Tweaker 1.66 : l'idée de rouvrir l'ancien Bloc-notes (sa façon de faire n'est pas publiée : la méthode est
#   celle de Windows, l'alias de l'appli coupé pour notepad.exe).
# - Win11Debloat (veille du 26/12) : l'envoi des fichiers suspects par Defender, sorti de la télémétrie en une ligne à part,
#   et OneDrive qui ne se réinstalle plus pour chaque nouveau compte.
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
function Add-ComplementVeille([string]$Id, [string]$Nom, [string]$Garde, [array]$Registre, [string]$Source = 'Bloatynosy') {
    $t = @{ Id = $Id; Categorie = 'Complément'; Niveau = 'S'; Impact = 'Réglage'; Nom = $Nom; Description = $Nom; Risque = ''; Presets = @(); SourceReelle = $Source }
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

# ----- Recherche et Copilot (veille du 02/01/2027, idées de Win11Debloat) -----------------------------------------
# Interrupteur officiel « Microsoft Store » de Paramètres > Confidentialité > Rechercher (Windows 11 24H2 et 25H2 depuis
# septembre 2026) : en plus du blocage des fichiers du Store, qui reste pour les Windows plus anciens (Win11Debloat #994).
Add-ComplementVeille 'W11D_RechercheStoreOfficiel' 'Interrupteur « Microsoft Store » de la recherche coupé' 'WU_WPFTweaksDisableStoreSearch' @(
    RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\SearchSettings' 'IsStoreSuggestionsEnabled' 0
) 'Win11Debloat'

# Règle officielle de Windows « Autoriser la recherche dans le cloud » (Search/AllowCloudSearch) (Win11Debloat #1001).
Add-ReglageVeille 'W11D_RechercheCloud' 'Confidentialité|Pubs et suggestions' 'S' 'Propreté (0 FPS)' 'Win11Debloat' `
    'Recherche Windows sans tes contenus en ligne' `
    'La recherche du menu Démarrer ne fouille plus tes fichiers OneDrive, tes mails Outlook et les autres contenus en ligne de ton compte Microsoft ou de travail. Les fichiers et les applis du PC restent trouvés. C''est la règle officielle « Autoriser la recherche dans le cloud » de Windows.' `
    'Pour toi si tu ne cherches pas tes fichiers en ligne depuis le menu Démarrer.' `
    'Tes fichiers et tes mails en ligne n''apparaissent plus dans la recherche de Windows. Les fichiers OneDrive présents sur le PC, oui.' `
    'La recherche ne fouille plus tes contenus en ligne.' `
    @{ Registre = @( RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\Windows Search' 'AllowCloudSearch' 0 ) }

# Case « Activer Copilot » de Fichier > Options > Copilot, dans chaque appli d'Office (Microsoft 365 avec un compte
# Microsoft perso, voir la page d'aide « Turn off Copilot in Microsoft 365 apps ») (Win11Debloat #1002).
Add-ReglageVeille 'W11D_CopilotOffice' 'Confidentialité|Copilot et IA' 'S' 'Propreté (0 FPS)' 'Win11Debloat' `
    'Couper Copilot dans Word, Excel, PowerPoint et OneNote' `
    'Comme si tu décochais « Activer Copilot » dans Fichier > Options > Copilot de chaque appli : plus de bouton ni de suggestions de Copilot dans tes documents. Concerne Microsoft 365 avec un compte Microsoft perso. Sans Office, ce réglage ne change rien.' `
    'Pour toi si tu utilises Office sans te servir de Copilot.' `
    'Plus de Copilot dans Word, Excel, PowerPoint et OneNote. Ferme et rouvre ces applis pour le voir.' `
    'Plus de Copilot dans tes documents Office.' `
    @{ Registre = @(
        RegVal 'HKCU:\Software\Microsoft\Office\16.0\Word\Options' 'EnableCopilot' 0
        RegVal 'HKCU:\Software\Microsoft\Office\16.0\Excel\Options' 'EnableCopilot' 0
        RegVal 'HKCU:\Software\Microsoft\Office\16.0\PowerPoint\Options' 'Enable Copilot in Settings' 0
        RegVal 'HKCU:\Software\Microsoft\Office\16.0\OneNote\Options\Copilot' 'CopilotEnabled' 0
        RegVal 'HKCU:\Software\Microsoft\Office\16.0\OneNote\Options\Copilot' 'CopilotNotebooksEnabled' 0
        RegVal 'HKCU:\Software\Microsoft\Office\16.0\OneNote\Options\Copilot' 'CopilotSkittleEnabled' 0
    ) }

# ----- Sécurité : envoi des fichiers suspects à Microsoft (veille du 26/12) -------------------------------------
# Avant, « Couper la télémétrie » coupait aussi cet envoi (script de WinUtil repris par la ligne de télémétrie). Microsoft
# l'écrit : sans envoi d'échantillons, le « blocage dès la première détection » de Defender est coupé aussi. Win11Debloat en
# a fait un choix à part, jamais coché d'office (#949) : ici aussi, une ligne orange hors des profils.
# La méthode est celle de WinUtil (Set-MpPreference, le choix reste modifiable dans Sécurité Windows) et non la règle de
# stratégie de Win11Debloat (choix grisé, « Géré par votre organisation »). Rien n'est lu au lancement : Tweakium ne lit
# jamais les réglages de Defender pour afficher un état (voir l'alerte Bearfoos du 05/12).
Add-ReglageVeille 'W11D_EnvoiEchantillons' 'Sécurité|Defender et protections' 'A' 'Propreté (0 FPS)' 'Win11Debloat' `
    'Couper l''envoi des fichiers suspects à Microsoft (Defender)' `
    'Quand l''antivirus de Windows trouve un fichier qu''il ne connaît pas, il en envoie une copie à Microsoft pour l''analyser. Ce réglage coupe cet envoi : le fichier reste sur ton PC. C''est l''option « Envoi automatique d''échantillons » de Sécurité Windows, que tu peux toujours changer là-bas.' `
    'Ceux qui ne veulent qu''aucun de leurs fichiers parte chez Microsoft, même suspect.' `
    'Defender protège moins bien : le « blocage dès la première détection », qui arrête en quelques secondes un programme malveillant tout nouveau, est coupé avec l''envoi. Les mises à jour de l''antivirus et la protection en temps réel restent. Sans effet si tu utilises un autre antivirus.' `
    'Tes fichiers suspects restent sur ton PC, mais Defender bloque moins vite.' `
    @{
        Verifier = 'Aucun'
        Appliquer = {
            param($d)
            # Valeur d'avant (0 : demander, 1 : fichiers sûrs, 3 : tout), remise à l'annulation.
            try { $d.Avant = [int](Get-MpPreference -ErrorAction Stop).SubmitSamplesConsent } catch { $d.Avant = $null }
            try { Set-MpPreference -SubmitSamplesConsent 2 -ErrorAction Stop }
            catch {
                # 0x800106ba : le service de Defender ne tourne pas (autre antivirus) : rien à changer.
                if ($_.Exception.Message -notmatch '\b0x800106ba\b' -and $_.Exception.HResult -ne 0x800106BA) { throw }
                Write-Journal '  L''antivirus de Windows ne tourne pas sur ce PC : rien à changer.' 'Attention'
            }
        }
        Annuler = {
            param($d)
            # La valeur d'avant, telle quelle ; inconnue (Defender arrêté au moment d'appliquer) : 1, le réglage de base de Windows.
            $v = 1
            if ($null -ne $d.Avant) { $v = [int]$d.Avant }
            try { Set-MpPreference -SubmitSamplesConsent $v -ErrorAction Stop }
            catch {
                if ($_.Exception.Message -notmatch '\b0x800106ba\b' -and $_.Exception.HResult -ne 0x800106BA) { throw }
                Write-Journal '  L''antivirus de Windows ne tourne pas sur ce PC : rien à remettre.' 'Attention'
            }
        }
    }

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

# ----- Applis Windows : OneDrive ne revient pas avec les nouveaux comptes (veille du 26/12) -------------------------
# Chaque nouveau compte part d'une copie du profil « Default », dont la clé Run lance OneDriveSetup à la première connexion :
# OneDrive revenait ainsi pour chaque compte créé après sa désinstallation. Win11Debloat retire cette entrée (#951).
# Ligne masquée, fondue dans « Désinstaller OneDrive » : elle retire l'entrée et garde sa valeur, l'annulation la remet.
$Script:RucheProfilDefaut = 'Tweakium_ProfilDefaut'
# Ouvre la clé Run du profil des nouveaux comptes (ruche chargée le temps de l'action, puis refermée) et la passe à $Action.
function Invoke-RunProfilDefaut([scriptblock]$Action, [switch]$Creer) {
    $profil = [string](Get-ItemProperty -LiteralPath 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList' -Name 'Default' -ErrorAction SilentlyContinue).Default
    $ruche = if ($profil) { Join-Path ([Environment]::ExpandEnvironmentVariables($profil)) 'NTUSER.DAT' } else { $null }
    if (-not $ruche -or -not (Test-Path -LiteralPath $ruche)) { Write-Journal '  Profil des nouveaux comptes introuvable : rien à changer.' 'Attention'; return }
    $code = Invoke-RegExe @('load', "HKU\$Script:RucheProfilDefaut", $ruche)
    if ($code -ne 0) { Write-Journal "  Profil des nouveaux comptes illisible (reg load, code $code) : rien à changer." 'Attention'; return }
    try {
        $chemin = "$Script:RucheProfilDefaut\Software\Microsoft\Windows\CurrentVersion\Run"
        $cle = if ($Creer) { [Microsoft.Win32.Registry]::Users.CreateSubKey($chemin) } else { [Microsoft.Win32.Registry]::Users.OpenSubKey($chemin, $true) }
        if ($cle) { try { & $Action $cle } finally { $cle.Close() } }
    } finally {
        # Plus aucune clé ouverte sur la ruche, sinon « reg unload » est refusé. Windows (ou un antivirus) peut encore la
        # tenir un instant : jusqu'à 4 essais, à 250 ms d'écart (comme Win11Debloat #986).
        for ($essai = 1; $essai -le 4; $essai++) {
            [GC]::Collect(); [GC]::WaitForPendingFinalizers()
            $code = Invoke-RegExe @('unload', "HKU\$Script:RucheProfilDefaut")
            if ($code -eq 0 -or $essai -eq 4) { break }
            Start-Sleep -Milliseconds 250
        }
        if ($code -ne 0) { Write-Journal "  Le profil des nouveaux comptes reste ouvert jusqu'au prochain redémarrage (reg unload, code $code)." 'Attention' }
    }
}
$Script:Tweaks += @{
    Id = 'W11D_OneDriveNouveauxComptes'; Categorie = 'Complément'; Niveau = 'S'; Impact = 'Réglage'; Presets = @(); SourceReelle = 'Win11Debloat'
    Nom = 'OneDrive ne s''installe plus pour les nouveaux comptes'
    Description = 'Retire OneDriveSetup de la clé Run du profil des nouveaux comptes.'
    Risque = ''
    Appliquer = {
        param($d)
        Invoke-RunProfilDefaut {
            param($cle)
            $v = $cle.GetValue('OneDriveSetup', $null, 'DoNotExpandEnvironmentNames')
            if ($null -eq $v) { return }
            $d.Valeur = [string]$v
            $d.Sorte = [string]$cle.GetValueKind('OneDriveSetup')
            $cle.DeleteValue('OneDriveSetup', $false)
            Write-Journal '  OneDrive ne s''installera plus pour les nouveaux comptes de ce PC.'
        }
    }
    Annuler = {
        param($d)
        if (-not $d.Valeur) { return }
        Invoke-RunProfilDefaut -Creer {
            param($cle)
            if ($null -eq $cle.GetValue('OneDriveSetup')) { $cle.SetValue('OneDriveSetup', [string]$d.Valeur, [Microsoft.Win32.RegistryValueKind][string]$d.Sorte) }
        }
    }
}
$Script:Fusions['W11D_OneDriveNouveauxComptes'] = 'WU_WPFTweaksRemoveOneDrive'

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
