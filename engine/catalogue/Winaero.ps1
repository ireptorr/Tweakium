# Réglages de Winaero Tweaker (Sergey Tkachenko, winaero.com), recréés ici en natif.
# Winaero Tweaker est un freeware dont la licence interdit la redistribution : aucun de ses
# fichiers n'est inclus. Seules les valeurs de registre et commandes Windows documentées sont reprises.
# Les réglages qui ne concernent que Windows 7, 8 ou 10 sont listés à part (sans effet sur Windows 11).

function Add-CleMenu($Donnees, [string]$Chemin, [hashtable]$Valeurs) {
    if (-not (Test-Path -LiteralPath $Chemin)) { New-Item -Path $Chemin -Force | Out-Null; $Donnees.Cles += $Chemin }
    foreach ($k in @($Valeurs.Keys)) {
        if ($k -eq '') { Set-Item -LiteralPath $Chemin -Value $Valeurs[$k] }
        else { New-ItemProperty -LiteralPath $Chemin -Name $k -Value $Valeurs[$k] -PropertyType String -Force | Out-Null }
    }
}

function Remove-ClesMenu($Donnees) {
    $cles = @($Donnees.Cles | Where-Object { $_ })
    [array]::Reverse($cles)
    foreach ($k in $cles) { Remove-Item -LiteralPath $k -Recurse -Force -ErrorAction SilentlyContinue }
}

$Script:CatalogueWinaero = @()
function Add-Winaero([string]$Id, [string]$Categorie, [string]$Niveau, [string]$Nom, [string]$Description, [string]$Risque, [hashtable]$Extra = @{}) {
    $t = @{ Id = 'WA_' + $Id; Categorie = 'Winaero : ' + $Categorie; Niveau = $Niveau; Impact = 'Winaero'; Nom = $Nom; Description = $Description; Risque = $Risque; Presets = @() }
    foreach ($k in $Extra.Keys) { $t[$k] = $Extra[$k] }
    $Script:CatalogueWinaero += $t
}

$adv = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced'
$polSys = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System'
$bloques = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked'
$classes = 'HKLM:\SOFTWARE\Classes'
# Commandes du clic droit qui passent le chemin à PowerShell. Le chemin n'est JAMAIS mis dans le texte de la commande :
# un fichier téléchargé nommé « a'; programme; '.zip » lancerait sinon son propre code. Il est relu dans la ligne de
# commande ([Environment]::GetCommandLineArgs()[-1]) et le « # » final fait de la copie que PowerShell y ajoute un commentaire.
$Script:CommandesMenuPS = @{
    "$classes\*\shell\TweakiumDebloquer\command"         = 'powershell.exe -NoProfile -WindowStyle Hidden -Command "Unblock-File -LiteralPath ([Environment]::GetCommandLineArgs()[-1]) #" "%1"'
    "$classes\Directory\shell\TweakiumDebloquer\command" = 'powershell.exe -NoProfile -WindowStyle Hidden -Command "Get-ChildItem -LiteralPath ([Environment]::GetCommandLineArgs()[-1]) -Recurse -File | Unblock-File #" "%1"'
    "$classes\*\shell\TweakiumEmpreinte\command"         = 'powershell.exe -NoProfile -NoExit -Command "Get-FileHash -LiteralPath ([Environment]::GetCommandLineArgs()[-1]) -Algorithm SHA256 | Format-List #" "%1"'
    # Prendre possession : demande les droits administrateur (sinon takeown échoue justement sur les fichiers protégés)
    # et laisse takeown poser sa question s'il en a une, au lieu d'une réponse « o » qui n'existe que sous Windows en français.
    "$classes\*\shell\TweakiumTakeown\command"           = 'powershell.exe -NoProfile -WindowStyle Hidden -Command "$p = [Environment]::GetCommandLineArgs()[-1]; $q = [char]34; Start-Process cmd.exe -Verb RunAs -ArgumentList (''/c takeown /f '' + $q + $p + $q + '' && icacls '' + $q + $p + $q + '' /grant *S-1-5-32-544:F'') #" "%1"'
    "$classes\Directory\shell\TweakiumTakeown\command"   = 'powershell.exe -NoProfile -WindowStyle Hidden -Command "$p = [Environment]::GetCommandLineArgs()[-1]; $q = [char]34; Start-Process cmd.exe -Verb RunAs -ArgumentList (''/c takeown /f '' + $q + $p + $q + '' /r && icacls '' + $q + $p + $q + '' /grant *S-1-5-32-544:F /t /c'') #" "%1"'
}
# Menus posés par Tweakium 1.0 avec l'ancienne commande (chemin entre apostrophes) : remis avec la nouvelle au démarrage.
function Update-CommandesMenuPS {
    if ($Script:Simulation) { return }
    foreach ($cle in @($Script:CommandesMenuPS.Keys)) {
        if (-not (Test-Path -LiteralPath $cle)) { continue }
        $actuelle = [string](Get-Item -LiteralPath $cle).GetValue('')
        if ($actuelle -like "*'%1'*" -or $actuelle -like 'cmd.exe /c takeown /f "%1"*') {
            Set-Item -LiteralPath $cle -Value $Script:CommandesMenuPS[$cle]
            if ($null -ne (Get-Item -LiteralPath $cle).GetValue('IsolatedCommand')) { New-ItemProperty -LiteralPath $cle -Name IsolatedCommand -Value $Script:CommandesMenuPS[$cle] -PropertyType String -Force | Out-Null }
            Write-Journal 'Clic droit de Tweakium : commande remise à jour (un nom de fichier ne peut plus y glisser de code).'
        }
    }
}


# ----- Apparence ---------------------------------------------------------------
Add-Winaero 'TitresColores' 'apparence' 'S' 'Barres de titre colorées' 'Les barres de titre et bordures des fenêtres prennent ta couleur d''accentuation (Paramètres > Personnalisation > Couleurs).' 'Aucun.' @{
    Registre = @( RegVal 'HKCU:\Software\Microsoft\Windows\DWM' 'ColorPrevalence' 1 ) }
Add-Winaero 'TitresInactifs' 'apparence' 'S' 'Barres de titre inactives en gris foncé' 'Les fenêtres en arrière-plan gardent une barre de titre gris foncé (#2B2B2B) au lieu de blanc : on voit mieux laquelle est active sur deux écrans.' 'Aucun.' @{
    Registre = @( RegVal 'HKCU:\Software\Microsoft\Windows\DWM' 'AccentColorInactive' -13948117 ) }
Add-Winaero 'AnimLentes' 'apparence' 'S' 'Animations au ralenti avec Maj' 'Maintenir Maj pendant la réduction ou l''ouverture d''une fenêtre la fait au ralenti. Gadget de Winaero, sans effet sur les performances.' 'Aucun.' @{
    Registre = @( RegVal 'HKCU:\Software\Microsoft\Windows\DWM' 'AnimationsShiftKey' 1 ) }
Add-Winaero 'SonDemarrage' 'apparence' 'S' 'Son de démarrage de Windows' 'Joue le son de démarrage à l''ouverture de session.' 'Aucun.' @{
    Registre = @( RegVal 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Authentication\LogonUI\BootAnimation' 'DisableStartupSound' 0 ) }
Add-Winaero 'AltTabClassique' 'apparence' 'S' 'Alt+Tab classique (petites icônes)' 'Remplace les grandes miniatures d''Alt+Tab par la grille d''icônes de Windows XP/7. Plus rapide et plus lisible avec beaucoup de fenêtres.' 'Aucun.' @{
    Registre = @( RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer' 'AltTabSettings' 1 ); Explorateur = $true }
Add-Winaero 'DefilementFin' 'apparence avancée' 'S' 'Barres de défilement plus fines' 'Barres de défilement des programmes classiques à 12 pixels au lieu de 17 (Apparence avancée > Barres de défilement).' 'Aucun. Prend effet à la prochaine ouverture de session.' @{
    Registre = @(
        RegVal 'HKCU:\Control Panel\Desktop\WindowMetrics' 'ScrollWidth' '-180' 'String'
        RegVal 'HKCU:\Control Panel\Desktop\WindowMetrics' 'ScrollHeight' '-180' 'String' ) }
Add-Winaero 'BorduresFines' 'apparence avancée' 'S' 'Bordures de fenêtre fines' 'Réduit la bordure invisible de redimensionnement des fenêtres classiques au minimum (Apparence avancée > Bordures).' 'Les fenêtres sont un peu plus dures à attraper par le bord.' @{
    Registre = @(
        RegVal 'HKCU:\Control Panel\Desktop\WindowMetrics' 'BorderWidth' '0' 'String'
        RegVal 'HKCU:\Control Panel\Desktop\WindowMetrics' 'PaddedBorderWidth' '0' 'String' ) }

# ----- Comportement --------------------------------------------------------------
Add-Winaero 'Chkdsk' 'comportement' 'S' 'Délai de Chkdsk au démarrage : 3 secondes' 'Quand Windows veut vérifier un disque au démarrage, il attend 3 s au lieu de 10 avant de lancer la vérification.' 'Aucun.' @{
    Verifier = @( ((RegVal 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager' 'AutoChkTimeout' 3) + @{ Max = 3 }) )
    Appliquer = { param($d) Invoke-Externe 'chkntfs.exe' @('/t:3') }
    Annuler = { param($d) Invoke-Externe 'chkntfs.exe' @('/t:10') } }
Add-Winaero 'AeroShake' 'comportement' 'S' 'Désactiver Aero Shake' 'Secouer une fenêtre ne réduit plus toutes les autres (pratique en jeu fenêtré quand on bouge la souris vite).' 'Aucun.' @{
    Registre = @( RegVal $adv 'DisallowShaking' 1 ) }
Add-Winaero 'AeroSnap' 'comportement' 'A' 'Désactiver l''ancrage des fenêtres (Aero Snap)' 'Glisser une fenêtre sur un bord ne la redimensionne plus. Win+flèches non plus.' 'Plus de fenêtres côte à côte automatiques sur tes écrans.' @{
    Registre = @( RegVal 'HKCU:\Control Panel\Desktop' 'WindowArrangementActive' '0' 'String' ) }
Add-Winaero 'RechercheStore' 'comportement' 'S' 'Ne pas chercher dans le Store pour ouvrir un fichier inconnu' 'Quand aucune appli n''ouvre un type de fichier, Windows ne propose plus d''aller en chercher une dans le Store.' 'Aucun.' @{
    Registre = @( RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\Explorer' 'NoUseStoreOpenWith' 1 ) }
Add-Winaero 'BlocageTelechargements' 'comportement' 'C' 'Ne plus marquer les fichiers téléchargés' 'Windows n''ajoute plus la marque « téléchargé depuis Internet » aux fichiers : plus d''avertissement « Voulez-vous exécuter ce fichier ? ».' 'SmartScreen et la protection des macros Office ne voient plus qu''un fichier vient d''Internet : un fichier piégé s''ouvre sans aucun avertissement.' @{
    Registre = @( RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Policies\Attachments' 'SaveZoneInformation' 1 ) }
Add-Winaero 'PilotesWU' 'comportement' 'A' 'Pas de pilotes via Windows Update' 'Windows Update n''installe plus de pilotes. Ton pilote graphique n''est plus remplacé dans ton dos.' 'Tu mets tes pilotes à jour toi-même.' @{
    Registre = @( RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' 'ExcludeWUDriversInQualityUpdate' 1 ) }
Add-Winaero 'PasDeRedemarrage' 'comportement' 'S' 'Pas de redémarrage automatique après les mises à jour' 'Windows ne redémarre plus tout seul tant que tu es connecté (pratique pendant une partie ou un téléchargement de nuit).' 'Pense à redémarrer toi-même pour finir les mises à jour.' @{
    # Microsoft : cette règle n'agit que si Windows Update est en installation planifiée (AUOptions = 4). Correction reprise de
    # Win11Debloat (PR #928) ; la règle qui force le redémarrage à l'heure prévue est aussi coupée (Bloatynosy).
    # AUOptions n'est posé que s'il n'y est pas : un autre choix (ex. 3, « me prévenir avant d'installer ») est gardé.
    Registre = @(
        RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU' 'NoAutoRebootWithLoggedOnUsers' 1
        RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU' 'AlwaysAutoRebootAtScheduledTime' 0
    )
    Verifier = @(
        RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU' 'NoAutoRebootWithLoggedOnUsers' 1
        ((RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU' 'AUOptions' 4) + @{ Parmi = @(2, 3, 4) })
        ((RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU' 'AlwaysAutoRebootAtScheduledTime' 0) + @{ SiAbsente = $true })
    )
    Appliquer = {
        param($d)
        $au = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU'
        if ($null -eq (Get-ItemProperty -LiteralPath $au -Name 'AUOptions' -ErrorAction SilentlyContinue)) {
            if (-not (Test-Path -LiteralPath $au)) { New-Item -Path $au -Force | Out-Null }
            New-ItemProperty -LiteralPath $au -Name 'AUOptions' -Value 4 -PropertyType DWord -Force | Out-Null
            $d.AUOptionsPose = $true
        }
    }
    Annuler = {
        param($d)
        if (-not $d.AUOptionsPose) { return }
        $au = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU'
        $v = (Get-ItemProperty -LiteralPath $au -Name 'AUOptions' -ErrorAction SilentlyContinue).AUOptions
        if ($v -eq 4) { Remove-ItemProperty -LiteralPath $au -Name 'AUOptions' -ErrorAction SilentlyContinue }
    } }
Add-Winaero 'CrashClavier' 'comportement' 'A' 'Écran bleu volontaire avec Ctrl droit + Arrêt défil x2' 'Permet de provoquer un écran bleu pour générer un fichier de vidage (utile pour diagnostiquer un PC qui se fige).' 'Un appui involontaire plante le PC et fait perdre le travail en cours.' @{
    Registre = @(
        RegVal 'HKLM:\SYSTEM\CurrentControlSet\Services\kbdhid\Parameters' 'CrashOnCtrlScroll' 1
        RegVal 'HKLM:\SYSTEM\CurrentControlSet\Services\i8042prt\Parameters' 'CrashOnCtrlScroll' 1 )
    Redemarrage = $true }
Add-Winaero 'NouvellesApplis' 'comportement' 'S' 'Pas de notification « Nouvelle appli peut ouvrir ce fichier »' 'Plus de message quand une appli installée peut ouvrir un type de fichier.' 'Aucun.' @{
    Registre = @( RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\Explorer' 'NoNewAppAlert' 1 ) }
Add-Winaero 'MotDePasseVeille' 'comportement' 'A' 'Pas de mot de passe à la sortie de veille' 'Le PC revient directement sur ton bureau après une mise en veille (plan d''alimentation actif).' 'Quelqu''un qui réveille le PC accède à ta session.' @{
    Verifier = @( VerifAlim 'fea3413e-7e05-4911-9a71-700331f1c294' '0e796bdb-100d-47d6-a2d5-f7d2daa51f51' 0 )
    Appliquer = {
        param($d)
        $d.Plan = Get-PlanActif
        $d.Avant = Get-ValeurAlimentation $d.Plan 'fea3413e-7e05-4911-9a71-700331f1c294' '0e796bdb-100d-47d6-a2d5-f7d2daa51f51'
        Invoke-Externe 'powercfg.exe' @('/setacvalueindex', $d.Plan, 'fea3413e-7e05-4911-9a71-700331f1c294', '0e796bdb-100d-47d6-a2d5-f7d2daa51f51', '0')
        Invoke-Externe 'powercfg.exe' @('/setactive', $d.Plan) }
    Annuler = {
        param($d)
        $v = if ($null -ne $d.Avant) { [string]$d.Avant } else { '1' }
        Invoke-Externe 'powercfg.exe' @('/setacvalueindex', $d.Plan, 'fea3413e-7e05-4911-9a71-700331f1c294', '0e796bdb-100d-47d6-a2d5-f7d2daa51f51', $v)
        Invoke-Externe 'powercfg.exe' @('/setactive', $d.Plan) } }
Add-Winaero 'EcranBleuDetails' 'comportement' 'S' 'Écran bleu détaillé (sans smiley)' 'L''écran bleu affiche les codes techniques de l''erreur au lieu du smiley triste : plus facile de trouver la cause d''un plantage.' 'Aucun.' @{
    Registre = @(
        RegVal 'HKLM:\SYSTEM\CurrentControlSet\Control\CrashControl' 'DisplayParameters' 1
        RegVal 'HKLM:\SYSTEM\CurrentControlSet\Control\CrashControl' 'DisableEmoticon' 1 ) }
Add-Winaero 'DemarrageApplis' 'comportement' 'S' 'Lancer les applis de démarrage sans délai' 'Windows attend normalement une dizaine de secondes avant de lancer les programmes du démarrage. Ce délai est supprimé.' 'Le bureau peut être un peu chargé juste après la connexion.' @{
    Registre = @( RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize' 'StartupDelayInMSec' 0 ) }
Add-Winaero 'USBLectureSeule' 'comportement' 'C' 'Clés USB en lecture seule' 'Interdit d''écrire sur toutes les clés USB et disques externes (protection contre les fuites de données).' 'Tu ne peux plus rien copier sur une clé USB tant que c''est actif.' @{
    Registre = @( RegVal 'HKLM:\SYSTEM\CurrentControlSet\Control\StorageDevicePolicies' 'WriteProtect' 1 ) }
Add-Winaero 'XMouse' 'comportement' 'A' 'Le focus suit la souris (XMouse)' 'La fenêtre sous la souris devient active sans cliquer, comme sous Linux.' 'Déroutant au début, et en jeu fenêtré le focus peut partir si la souris sort de la fenêtre. Prend effet à la prochaine ouverture de session.' @{
    Verifier = @( VerifOctet 'HKCU:\Control Panel\Desktop' 'UserPreferencesMask' 0 1 1 )
    Appliquer = {
        param($d)
        $m = (Get-ItemProperty -LiteralPath 'HKCU:\Control Panel\Desktop').UserPreferencesMask
        $d.Avant = @($m | ForEach-Object { [int]$_ })
        $m[0] = $m[0] -bor 0x01
        Set-ItemProperty -LiteralPath 'HKCU:\Control Panel\Desktop' -Name UserPreferencesMask -Value ([byte[]]$m) }
    Annuler = { param($d) if ($d.Avant) { Set-ItemProperty -LiteralPath 'HKCU:\Control Panel\Desktop' -Name UserPreferencesMask -Value ([byte[]]@($d.Avant)) } } }
Add-Winaero 'Glisser' 'comportement' 'S' 'Glisser-déposer moins sensible' 'Il faut bouger la souris de 20 pixels (au lieu de 4) pour commencer un glisser-déposer : fini les fichiers déplacés par erreur en cliquant.' 'Aucun.' @{
    Registre = @(
        RegVal 'HKCU:\Control Panel\Desktop' 'DragHeight' '20' 'String'
        RegVal 'HKCU:\Control Panel\Desktop' 'DragWidth' '20' 'String' ) }

# ----- Démarrage et connexion ----------------------------------------------------
Add-Winaero 'EcranVerrouillage' 'démarrage et connexion' 'S' 'Désactiver l''écran de verrouillage' 'Va directement à l''écran du mot de passe, sans l''image plein écran à faire glisser.' 'Aucun.' @{
    Registre = @( RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\Personalization' 'NoLockScreen' 1 ) }
Add-Winaero 'CtrlAltSuppr' 'démarrage et connexion' 'S' 'Exiger Ctrl+Alt+Suppr avant de se connecter' 'Sécurité classique de Windows : il faut appuyer sur Ctrl+Alt+Suppr pour afficher l''écran de connexion.' 'Une étape de plus au démarrage.' @{
    Registre = @( RegVal $polSys 'DisableCAD' 0 ) }
Add-Winaero 'DernierUtilisateur' 'démarrage et connexion' 'A' 'Masquer le dernier nom d''utilisateur' 'L''écran de connexion ne montre plus ton nom : il faut le taper.' 'Il faudra taper ton nom d''utilisateur à chaque connexion.' @{
    Registre = @( RegVal $polSys 'DontDisplayLastUserName' 1 ) }
Add-Winaero 'FlouConnexion' 'démarrage et connexion' 'S' 'Écran de connexion sans flou' 'L''image de l''écran de connexion reste nette au lieu d''être floutée.' 'Aucun.' @{
    Registre = @( RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\System' 'DisableAcrylicBackgroundOnLogon' 1 ) }
Add-Winaero 'ReseauConnexion' 'démarrage et connexion' 'S' 'Masquer l''icône réseau de l''écran de connexion' 'Plus de choix du Wi-Fi depuis l''écran de connexion.' 'Aucun en Ethernet.' @{
    Registre = @( RegVal $polSys 'DontDisplayNetworkSelectionUI' 1 ) }
Add-Winaero 'BoutonArret' 'démarrage et connexion' 'A' 'Masquer le bouton d''arrêt de l''écran de connexion' 'Il faut être connecté pour éteindre le PC depuis Windows.' 'Pour éteindre depuis l''écran de connexion, il reste le bouton du boîtier.' @{
    Registre = @( RegVal $polSys 'ShutdownWithoutLogon' 0 ) }
Add-Winaero 'DerniereConnexion' 'démarrage et connexion' 'S' 'Afficher les infos de dernière connexion' 'À l''ouverture de session, Windows affiche la date de la dernière connexion et les tentatives échouées (utile pour repérer un accès non voulu).' 'Un écran de plus à la connexion.' @{
    Registre = @( RegVal $polSys 'DisplayLastLogonInfo' 1 ) }
Add-Winaero 'MessagesDetailles' 'démarrage et connexion' 'S' 'Messages détaillés au démarrage et à l''arrêt' 'Au lieu de « Veuillez patienter », Windows affiche ce qu''il fait (« Arrêt du service… ») : pratique pour voir ce qui bloque un arrêt lent.' 'Aucun.' @{
    Registre = @( RegVal $polSys 'VerboseStatus' 1 ) }

# ----- Bureau et barre des tâches --------------------------------------------------
Add-Winaero 'Secondes' 'bureau et barre des tâches' 'S' 'Afficher les secondes dans l''horloge' 'L''horloge de la barre des tâches affiche aussi les secondes.' 'Aucun.' @{
    Registre = @( RegVal $adv 'ShowSecondsInSystemClock' 1 ); Explorateur = $true }
Add-Winaero 'RechercheWeb' 'bureau et barre des tâches' 'S' 'Pas de résultats Bing dans la recherche' 'La recherche du menu Démarrer ne cherche plus sur le web : seulement tes applis et fichiers.' 'Aucun.' @{
    Registre = @( RegVal 'HKCU:\Software\Policies\Microsoft\Windows\Explorer' 'DisableSearchBoxSuggestions' 1 ); Explorateur = $true }
Add-Winaero 'CentreNotif' 'bureau et barre des tâches' 'A' 'Désactiver le centre de notifications' 'Supprime le panneau des notifications et du calendrier de la barre des tâches.' 'Tu ne vois plus les notifications manquées (Discord, Defender…).' @{
    Registre = @( RegVal 'HKCU:\Software\Policies\Microsoft\Windows\Explorer' 'DisableNotificationCenter' 1 ); Explorateur = $true }
Add-Winaero 'Clignotement' 'bureau et barre des tâches' 'S' 'Boutons de la barre des tâches : 3 clignotements' 'Une appli qui veut ton attention clignote 3 fois puis reste orange, au lieu de clignoter 7 fois.' 'Aucun.' @{
    Registre = @( RegVal 'HKCU:\Control Panel\Desktop' 'ForegroundFlashCount' 3 ) }
Add-Winaero 'FondEcran' 'bureau et barre des tâches' 'S' 'Fond d''écran en qualité maximale' 'Windows ne recompresse plus ton fond d''écran JPEG à 85 % : image nette sur tous tes écrans.' 'Aucun. Réapplique ton fond d''écran après.' @{
    Registre = @( RegVal 'HKCU:\Control Panel\Desktop' 'JPEGImportQuality' 100 ) }
Add-Winaero 'VersionBureau' 'bureau et barre des tâches' 'S' 'Version de Windows sur le bureau' 'Affiche la version et le numéro de build de Windows en bas à droite du bureau.' 'Aucun.' @{
    Registre = @( RegVal 'HKCU:\Control Panel\Desktop' 'PaintDesktopVersion' 1 ); Explorateur = $true }
Add-Winaero 'DerniereFenetre' 'bureau et barre des tâches' 'S' 'Clic sur un groupe = dernière fenêtre active' 'Cliquer sur l''icône d''une appli qui a plusieurs fenêtres ouvre directement la dernière utilisée au lieu des miniatures.' 'Aucun.' @{
    Registre = @( RegVal $adv 'LastActiveClick' 1 ); Explorateur = $true }
Add-Winaero 'Transparence' 'bureau et barre des tâches' 'S' 'Barre des tâches plus transparente' 'Augmente la transparence de la barre des tâches (si la transparence est activée dans Windows).' 'Aucun.' @{
    Registre = @( RegVal $adv 'UseOLEDTaskbarTransparency' 1 ); Explorateur = $true }

# ----- Menu contextuel ---------------------------------------------------------------
Add-Winaero 'MenuCab' 'menu contextuel' 'S' '« Installer » sur les fichiers .cab' 'Ajoute « Installer » au clic droit des fichiers .cab (mises à jour Windows et pilotes en .cab), via DISM.' 'Aucun.' @{
    Verifier = @(
        VerifCle "$classes\CABFolder\Shell\RunAs\Command"
    )
    Appliquer = { param($d) $d.Cles = @()
        Add-CleMenu $d "$classes\CABFolder\Shell\RunAs" @{ '' = 'Installer'; HasLUAShield = '' }
        Add-CleMenu $d "$classes\CABFolder\Shell\RunAs\Command" @{ '' = 'cmd /k dism /online /add-package /packagepath:"%1"' } }
    Annuler = { param($d) Remove-ClesMenu $d } }
Add-Winaero 'MenuCmd' 'menu contextuel' 'S' '« Invite de commandes ici » au clic droit' 'Ajoute une entrée pour ouvrir une invite de commandes dans le dossier où tu fais clic droit (dossier ou fond de dossier).' 'Aucun.' @{
    Verifier = @(
        VerifCle "$classes\Directory\shell\TweakiumCmd\command"
        VerifCle "$classes\Directory\Background\shell\TweakiumCmd\command"
    )
    Appliquer = { param($d) $d.Cles = @()
        foreach ($base in "$classes\Directory\shell\TweakiumCmd", "$classes\Directory\Background\shell\TweakiumCmd") {
            Add-CleMenu $d $base @{ '' = 'Invite de commandes ici'; Icon = 'cmd.exe' }
            Add-CleMenu $d "$base\command" @{ '' = 'cmd.exe /s /k pushd "%V"' } } }
    Annuler = { param($d) Remove-ClesMenu $d } }
Add-Winaero 'MenuBash' 'menu contextuel' 'S' '« Ouvrir Linux (WSL) ici » au clic droit' 'Ajoute une entrée pour ouvrir le shell Linux dans ce dossier. Nécessite WSL (onglet WinUtil > fonctions Windows).' 'Aucun. Sans WSL, l''entrée ne fait rien.' @{
    Verifier = @(
        VerifCle "$classes\Directory\shell\TweakiumWsl\command"
        VerifCle "$classes\Directory\Background\shell\TweakiumWsl\command"
    )
    Appliquer = { param($d) $d.Cles = @()
        foreach ($base in "$classes\Directory\shell\TweakiumWsl", "$classes\Directory\Background\shell\TweakiumWsl") {
            Add-CleMenu $d $base @{ '' = 'Ouvrir Linux (WSL) ici'; Icon = 'wsl.exe' }
            Add-CleMenu $d "$base\command" @{ '' = 'wsl.exe --cd "%V"' } } }
    Annuler = { param($d) Remove-ClesMenu $d } }
Add-Winaero 'Menu15' 'menu contextuel' 'S' 'Menu contextuel complet au-delà de 15 fichiers' 'Par défaut, Ouvrir/Imprimer disparaissent quand plus de 15 fichiers sont sélectionnés. La limite passe à 200.' 'Aucun.' @{
    Registre = @( RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer' 'MultipleInvokePromptMinimum' 200 ) }
Add-Winaero 'MenuChiffrer' 'menu contextuel' 'S' '« Chiffrer / Déchiffrer » au clic droit' 'Ajoute le chiffrement EFS des fichiers au clic droit (Enterprise/LTSC uniquement).' 'Aucun. Ne chiffre que si tu cliques dessus.' @{
    Registre = @( RegVal $adv 'EncryptionContextMenu' 1 ) }
Add-Winaero 'MenuMsi' 'menu contextuel' 'S' '« Extraire » et « Exécuter en admin » sur les .msi' 'Ajoute deux entrées aux installateurs .msi : extraire leur contenu sans installer, et lancer l''installation en administrateur.' 'Aucun.' @{
    Verifier = @(
        VerifCle "$classes\Msi.Package\shell\TweakiumExtraire\command"
        VerifCle "$classes\Msi.Package\shell\runas\command"
    )
    Appliquer = { param($d) $d.Cles = @()
        Add-CleMenu $d "$classes\Msi.Package\shell\TweakiumExtraire" @{ '' = 'Extraire le contenu' }
        Add-CleMenu $d "$classes\Msi.Package\shell\TweakiumExtraire\command" @{ '' = 'msiexec.exe /a "%1" /qb TARGETDIR="%1 (contenu)"' }
        Add-CleMenu $d "$classes\Msi.Package\shell\runas" @{ HasLUAShield = '' }
        Add-CleMenu $d "$classes\Msi.Package\shell\runas\command" @{ '' = 'msiexec.exe /i "%1"' } }
    Annuler = { param($d) Remove-ClesMenu $d } }
Add-Winaero 'MenuVbs' 'menu contextuel' 'S' '« Exécuter en tant qu''administrateur » sur les .vbs' 'Ajoute l''exécution en administrateur aux scripts VBScript (les .bat et .cmd l''ont déjà).' 'Aucun.' @{
    Verifier = @(
        VerifCle "$classes\VBSFile\Shell\runas\command"
    )
    Appliquer = { param($d) $d.Cles = @()
        Add-CleMenu $d "$classes\VBSFile\Shell\runas" @{ HasLUAShield = '' }
        Add-CleMenu $d "$classes\VBSFile\Shell\runas\command" @{ '' = '"%SystemRoot%\System32\WScript.exe" "%1" %*' } }
    Annuler = { param($d) Remove-ClesMenu $d } }
Add-Winaero 'MenuAlimentation' 'menu contextuel' 'S' 'Menu « Plan d''alimentation » sur le bureau' 'Clic droit sur le bureau > Plan d''alimentation > Équilibré / Performances élevées / Options : change de plan en un clic avant de jouer.' 'Aucun.' @{
    Verifier = @(
        VerifCle "$classes\DesktopBackground\Shell\TweakiumAlim\shell\01Equilibre\command"
    )
    Appliquer = { param($d) $d.Cles = @()
        $b = "$classes\DesktopBackground\Shell\TweakiumAlim"
        Add-CleMenu $d $b @{ MUIVerb = 'Plan d''alimentation'; Icon = 'powercpl.dll'; SubCommands = ''; Position = 'Bottom' }
        Add-CleMenu $d "$b\shell" @{}
        Add-CleMenu $d "$b\shell\01Equilibre" @{ MUIVerb = 'Utilisation normale' }
        Add-CleMenu $d "$b\shell\01Equilibre\command" @{ '' = 'powercfg.exe /setactive 381b4222-f694-41f0-9685-ff5bb260df2e' }
        Add-CleMenu $d "$b\shell\02Hautes" @{ MUIVerb = 'Performances élevées' }
        Add-CleMenu $d "$b\shell\02Hautes\command" @{ '' = 'powercfg.exe /setactive 8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c' }
        Add-CleMenu $d "$b\shell\03Options" @{ MUIVerb = 'Options d''alimentation'; CommandFlags = '32' }
        Add-CleMenu $d "$b\shell\03Options\command" @{ '' = 'control.exe powercfg.cpl' } }
    Annuler = { param($d) Remove-ClesMenu $d } }
Add-Winaero 'MenuPossession' 'menu contextuel' 'A' '« Prendre possession » au clic droit' 'Ajoute une entrée qui te donne la propriété et le contrôle total d''un fichier ou dossier protégé (takeown + icacls).' 'Utilisé sur un dossier système, ça peut casser des mises à jour ou la sécurité de Windows. Ne t''en sers que sur tes propres fichiers.' @{
    Verifier = @(
        VerifCle "$classes\*\shell\TweakiumTakeown\command"
        VerifCle "$classes\Directory\shell\TweakiumTakeown\command"
    )
    Appliquer = { param($d) $d.Cles = @()
        Add-CleMenu $d "$classes\*\shell\TweakiumTakeown" @{ '' = 'Prendre possession'; HasLUAShield = ''; NoWorkingDirectory = '' }
        Add-CleMenu $d "$classes\*\shell\TweakiumTakeown\command" @{ '' = $Script:CommandesMenuPS["$classes\*\shell\TweakiumTakeown\command"]; IsolatedCommand = $Script:CommandesMenuPS["$classes\*\shell\TweakiumTakeown\command"] }
        Add-CleMenu $d "$classes\Directory\shell\TweakiumTakeown" @{ '' = 'Prendre possession'; HasLUAShield = ''; NoWorkingDirectory = '' }
        Add-CleMenu $d "$classes\Directory\shell\TweakiumTakeown\command" @{ '' = $Script:CommandesMenuPS["$classes\Directory\shell\TweakiumTakeown\command"]; IsolatedCommand = $Script:CommandesMenuPS["$classes\Directory\shell\TweakiumTakeown\command"] } }
    Annuler = { param($d) Remove-ClesMenu $d } }
foreach ($e in @(
    @('Partager', 'Partager', '{e2bf9676-5f8f-435c-97eb-11607a5bedf7}', 'Le partage vers des applis et appareils proches.'),
    @('DonnerAcces', 'Donner l''accès à', '{f81e9010-6ea4-11ce-a7ff-00aa003ca9f6}', 'Le partage réseau rapide d''un dossier.'),
    @('VersionsPrec', 'Restaurer les versions précédentes', '{596AB062-B4D2-4215-9F74-E9109B0A8153}', 'L''accès aux anciennes versions d''un fichier (points de restauration, historique des fichiers).'),
    @('Bibliotheque', 'Inclure dans la bibliothèque', '{3dad6c5d-2167-4cae-9914-f99e41c12cfa}', 'L''ajout d''un dossier à une bibliothèque Windows.'),
    @('EnvoyerVers', 'Envoyer vers', '{7BA4C740-9E81-11CF-99D3-00AA004AE837}', 'Le sous-menu Envoyer vers (bureau, dossier compressé, clé USB…).')
)) {
    Add-Winaero ('Retirer' + $e[0]) 'menu contextuel' 'S' "Retirer « $($e[1]) » du clic droit" "Allège le menu contextuel en masquant $($e[3].Substring(0,1).ToLower() + $e[3].Substring(1))" 'L''entrée disparaît, la fonction reste accessible ailleurs.' @{
        Registre = @( RegVal $bloques $e[2] '' 'String' ); Explorateur = $true
        Verifier = @( VerifOu (VerifValeur $bloques $e[2]) (VerifValeur 'HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked' $e[2]) ) }
}

# ----- Paramètres et explorateur ----------------------------------------------------
# Flèches des raccourcis et des fichiers compressés : une vraie icône transparente (New-IconeVide, Tweakium.ps1),
# plus l'icône n° -50 de shell32.dll qui donnait des carrés noirs sur le Bureau ; le cache des icônes est vidé.
Add-Winaero 'FaireTous' 'explorateur' 'S' 'Case « Faire ceci pour tous les éléments » cochée' 'Lors d''un conflit de copie, la case « Faire ceci pour tous les éléments actuels » est cochée d''office.' 'Aucun.' @{
    Registre = @( RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\OperationStatusManager' 'ConfirmationCheckBoxDoForAll' 1 ) }
Add-Winaero 'FlecheRaccourci' 'explorateur' 'S' 'Supprimer la flèche des raccourcis' 'Les icônes de raccourcis du bureau n''ont plus la petite flèche.' 'Tu distingues moins bien un raccourci d''un vrai fichier.' @{
    Registre = @( RegVal $Script:CleIconesShell '29' $Script:IconeVideValeur 'String' ); Explorateur = $true
    Verifier = @( ((RegVal $Script:CleIconesShell '29' 'blank.ico' 'String') + @{ Contient = 'blank.ico' }) )   # le nôtre ou celui de Winaero
    Appliquer = { param($d) Add-IconeVide 'WA_FlecheRaccourci' }
    Annuler = { param($d) Remove-IconeVideSiInutile }
    ApresDefaut = { Remove-IconeVideSiInutile } }
Add-Winaero 'FlechesCompresses' 'explorateur' 'S' 'Supprimer les flèches bleues des fichiers compressés' 'Les fichiers compressés par NTFS n''ont plus les deux flèches bleues sur leur icône.' 'Aucun.' @{
    Registre = @( RegVal $Script:CleIconesShell '179' $Script:IconeVideValeur 'String' ); Explorateur = $true
    Verifier = @( ((RegVal $Script:CleIconesShell '179' 'blank.ico' 'String') + @{ Contient = 'blank.ico' }) )
    Appliquer = { param($d) Add-IconeVide 'WA_FlechesCompresses' }
    Annuler = { param($d) Remove-IconeVideSiInutile }
    ApresDefaut = { Remove-IconeVideSiInutile } }
Add-Winaero 'TexteRaccourci' 'explorateur' 'S' 'Plus de « - Raccourci » dans le nom' 'Un raccourci créé s''appelle « Jeu » et non « Jeu - Raccourci ».' 'Aucun.' @{
    Registre = @( RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\NamingTemplates' 'ShortcutNameTemplate' '%s.lnk' 'String' ) }
Add-Winaero 'GlisserDeplacer' 'explorateur' 'A' 'Glisser-déposer : toujours déplacer' 'Glisser un fichier vers un autre disque le déplace au lieu de le copier (Winaero « Default Drag-n-Drop Action »).' 'Un glisser vers une clé USB retire le fichier du PC. Maintiens Ctrl pour copier.' @{
    Registre = @(
        RegVal 'HKLM:\SOFTWARE\Classes\*' 'DefaultDropEffect' 2
        RegVal 'HKLM:\SOFTWARE\Classes\AllFilesystemObjects' 'DefaultDropEffect' 2 ) }
Add-Winaero 'LettresAvant' 'explorateur' 'S' 'Lettre du lecteur avant son nom' 'Affiche « (C:) Windows » au lieu de « Windows (C:) » dans Ce PC.' 'Aucun.' @{
    Registre = @( RegVal 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer' 'ShowDriveLettersFirst' 4 ); Explorateur = $true }
Add-Winaero 'Autocompletion' 'explorateur' 'S' 'Saisie semi-automatique dans Exécuter et la barre d''adresse' 'Complète le chemin directement pendant que tu tapes (Win+R, barre d''adresse de l''explorateur).' 'Aucun.' @{
    Registre = @( RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\AutoComplete' 'Append Completion' 'yes' 'String' ) }
Add-Winaero 'OuvrirCePC' 'explorateur' 'S' 'L''explorateur s''ouvre sur « Ce PC »' 'Win+E ouvre « Ce PC » (tes disques) au lieu de « Accueil ».' 'Aucun.' @{
    Registre = @( RegVal $adv 'LaunchTo' 1 ); Presets = @('Recommande', 'Agressif') }
Add-Winaero 'MasquerGalerie' 'explorateur' 'S' 'Masquer « Galerie » du volet de navigation' 'Enlève la Galerie de photos du volet gauche de l''explorateur.' 'Aucun.' @{
    Registre = @( RegVal 'HKCU:\Software\Classes\CLSID\{e88865ea-0e1c-4e20-9aa6-edcd0212c87c}' 'System.IsPinnedToNameSpaceTree' 0 ); Explorateur = $true; Presets = @('Recommande', 'Agressif') }
Add-Winaero 'MasquerAccueil' 'explorateur' 'S' 'Masquer « Accueil » du volet de navigation' 'Enlève « Accueil » (fichiers récents) du volet gauche. Pense à « L''explorateur s''ouvre sur Ce PC » avec.' 'Aucun.' @{
    Registre = @( RegVal 'HKCU:\Software\Classes\CLSID\{f874310e-b6b7-47dc-bc84-b9e6b38f5903}' 'System.IsPinnedToNameSpaceTree' 0 ); Explorateur = $true; Presets = @('Agressif') }
Add-Winaero 'VoletBibliotheques' 'explorateur' 'S' 'Afficher les Bibliothèques dans le volet' 'Ajoute Bibliothèques (Documents, Images, Musique, Vidéos) au volet gauche.' 'Aucun.' @{
    Registre = @( RegVal 'HKCU:\Software\Classes\CLSID\{031E4825-7B94-4dc3-B131-E946B44C8DD5}' 'System.IsPinnedToNameSpaceTree' 1 ); Explorateur = $true }
Add-Winaero 'VoletCorbeille' 'explorateur' 'S' 'Afficher la Corbeille dans le volet' 'Ajoute la Corbeille au volet gauche de l''explorateur.' 'Aucun.' @{
    Registre = @( RegVal 'HKCU:\Software\Classes\CLSID\{645FF040-5081-101B-9F08-00AA002F954E}' 'System.IsPinnedToNameSpaceTree' 1 ); Explorateur = $true }

# ----- Réseau -------------------------------------------------------------------------
Add-Winaero 'PartagesAdmin' 'réseau' 'A' 'Désactiver les partages administratifs (C$, ADMIN$)' 'Supprime les partages cachés que Windows crée pour l''administration à distance.' 'Certains outils d''administration et de sauvegarde réseau ne marchent plus. Sans effet visible pour un PC de jeu.' @{
    Registre = @( RegVal 'HKLM:\SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters' 'AutoShareWks' 0 ); Redemarrage = $true }
Add-Winaero 'LecteursUAC' 'réseau' 'S' 'Lecteurs réseau visibles en administrateur' 'Les lecteurs réseau (NAS) mappés sont aussi visibles par les programmes lancés en administrateur.' 'Aucun.' @{
    Registre = @( RegVal $polSys 'EnableLinkedConnections' 1 ); Redemarrage = $true }
Add-Winaero 'EthernetLimite' 'réseau' 'A' 'Ethernet en connexion limitée' 'Windows considère le câble comme une connexion limitée : moins de téléchargements en arrière-plan (mises à jour différées, OneDrive en pause).' 'Mises à jour et synchronisations retardées. Cette clé est protégée par Windows : si l''accès est refusé, rien n''est changé.' @{
    Registre = @( RegVal 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\NetworkList\DefaultMediaCost' 'Ethernet' 2 ) }
Add-Winaero 'Routeur' 'réseau' 'A' 'Activer le routage IP' 'Le PC peut faire passer des paquets entre deux cartes réseau, comme un routeur.' 'Inutile pour un PC de jeu, et ouvre une petite surface d''attaque.' @{
    Registre = @( RegVal 'HKLM:\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters' 'IPEnableRouter' 1 ); Redemarrage = $true }

# ----- Comptes utilisateurs -------------------------------------------------------------
Add-Winaero 'AdminIntegre' 'comptes' 'C' 'Activer le compte Administrateur intégré' 'Active le compte « Administrateur » caché de Windows, qui a tous les droits sans contrôle de compte.' 'Ce compte n''a pas de mot de passe par défaut : n''importe qui peut l''utiliser à l''écran de connexion. Donne-lui un mot de passe tout de suite.' @{
    Verifier = @( VerifWmi 'root\cimv2' "SELECT Disabled FROM Win32_UserAccount WHERE LocalAccount=TRUE AND SID LIKE '%-500'" 'Disabled' 'False' )
    Appliquer = { param($d) $c = Get-LocalUser | Where-Object { $_.SID.Value -like '*-500' }; $d.Etait = [bool]$c.Enabled; Enable-LocalUser -SID $c.SID }
    Annuler = { param($d) if (-not $d.Etait) { $c = Get-LocalUser | Where-Object { $_.SID.Value -like '*-500' }; Disable-LocalUser -SID $c.SID } } }
Add-Winaero 'UACOff' 'comptes' 'C' 'Désactiver le contrôle de compte (UAC)' 'Plus aucune fenêtre « Voulez-vous autoriser cette application… ». Tout tourne avec les droits administrateur.' 'Un programme malveillant obtient tous les droits sans rien demander. Les applis du Store et certains jeux refusent de démarrer. Redémarrage nécessaire.' @{
    Registre = @( RegVal $polSys 'EnableLUA' 0 ); Redemarrage = $true }
Add-Winaero 'UACAdmin' 'comptes' 'S' 'UAC aussi pour l''Administrateur intégré' 'Le compte Administrateur intégré passe aussi par le contrôle de compte, comme les autres.' 'Aucun.' @{
    Registre = @( RegVal $polSys 'FilterAdministratorToken' 1 ); Redemarrage = $true }

# ----- Windows Defender -----------------------------------------------------------------
Add-Winaero 'DefenderOff' 'Windows Defender' 'C' 'Désactiver Windows Defender (méthode Winaero)' 'Pose les stratégies DisableAntiSpyware et DisableRealtimeMonitoring. Sur Windows 11, Defender les ignore tant que la « Protection contre les falsifications » est active : désactive-la d''abord dans Sécurité Windows.' 'Plus d''antivirus du tout si ça marche : un programme malveillant n''est plus arrêté par Windows.' @{
    Registre = @(
        RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows Defender' 'DisableAntiSpyware' 1
        RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows Defender\Real-Time Protection' 'DisableRealtimeMonitoring' 1 )
    Redemarrage = $true }
Add-Winaero 'DefenderPUA' 'Windows Defender' 'S' 'Bloquer les logiciels indésirables (PUA)' 'Defender bloque aussi les programmes « potentiellement indésirables » : barres d''outils, mineurs de crypto, installateurs piégés. Renforce la sécurité.' 'Rares faux positifs sur des outils de tweak ou de crack.' @{
    Registre = @( RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows Defender' 'PUAProtection' 1 ) }
Add-Winaero 'DefenderIcone' 'Windows Defender' 'S' 'Masquer l''icône Sécurité Windows de la barre' 'Enlève le bouclier de la zone de notification. Defender continue de protéger.' 'Aucun.' @{
    Registre = @( RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows Defender Security Center\Systray' 'HideSystray' 1 ); Redemarrage = $true }

# ----- Applis Windows ---------------------------------------------------------------------
Add-Winaero 'VisionneusePhotos' 'applis Windows' 'S' 'Réactiver la Visionneuse de photos Windows' 'Rend l''ancienne Visionneuse de photos (rapide et légère) disponible pour .jpg, .png, .bmp, .gif… Choisis-la ensuite dans « Ouvrir avec ».' 'Aucun.' @{
    Registre = @(
        foreach ($ext in '.bmp', '.dib', '.gif', '.jfif', '.jpe', '.jpeg', '.jpg', '.jxr', '.png', '.tif', '.tiff', '.wdp') {
            RegVal 'HKLM:\SOFTWARE\Microsoft\Windows Photo Viewer\Capabilities\FileAssociations' $ext 'PhotoViewer.FileAssoc.Tiff' 'String'
        } ) }
Add-Winaero 'StoreAuto' 'applis Windows' 'A' 'Pas de mise à jour automatique des applis du Store' 'Les applis du Store ne se mettent plus à jour seules.' 'Tu les mets à jour toi-même (page Outils > Mettre à jour les applis du Store).' @{
    Registre = @( RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\WindowsStore' 'AutoDownload' 2 ) }
Add-Winaero 'Cortana' 'applis Windows' 'S' 'Désactiver Cortana' 'Stratégie qui coupe Cortana dans la recherche.' 'Aucun.' @{
    Registre = @( RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\Windows Search' 'AllowCortana' 0 ) }
Add-Winaero 'Ink' 'applis Windows' 'S' 'Désactiver Windows Ink Workspace' 'Coupe l''espace de travail du stylet (inutile sans écran tactile).' 'Aucun.' @{
    Registre = @( RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\WindowsInkWorkspace' 'AllowWindowsInkWorkspace' 0 ) }

# ----- Confidentialité ----------------------------------------------------------------------
Add-Winaero 'OeilMotDePasse' 'confidentialité' 'S' 'Masquer le bouton « afficher le mot de passe »' 'Supprime l''œil qui révèle le mot de passe tapé (connexion, Wi-Fi…).' 'Tu ne peux plus vérifier ce que tu tapes.' @{
    Registre = @( RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\CredUI' 'DisablePasswordReveal' 1 ) }

# ----- Ajouts après l'audit complet de Winaero Tweaker 1.65 (réglages qui marchent sur Windows 11) -----
$wm = 'HKCU:\Control Panel\Desktop\WindowMetrics'
Add-Winaero 'ThemeIcones' 'apparence' 'S' 'Les thèmes ne changent plus les icônes du bureau' 'Quand tu changes de thème, tes icônes du bureau (Ce PC, Corbeille…) restent comme tu les as réglées (« Theme Behavior » dans Winaero).' 'Aucun.' @{
    Registre = @( RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes' 'ThemeChangesDesktopIcons' 0 ) }
Add-Winaero 'ThemeCurseurs' 'apparence' 'S' 'Les thèmes ne changent plus le curseur de la souris' 'Quand tu changes de thème, ton curseur personnalisé est gardé (« Theme Behavior » dans Winaero).' 'Aucun.' @{
    Registre = @( RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes' 'ThemeChangesMousePointers' 0 ) }
Add-Winaero 'IconesSerrees' 'apparence avancée' 'S' 'Icônes du bureau plus rapprochées' 'Réduit l''espace entre les icônes du bureau (environ 60 pixels au lieu de 75), pour en mettre plus à l''écran (« Icons » dans l''apparence avancée de Winaero). Visible après déconnexion.' 'Aucun. Les noms longs sont coupés plus tôt.' @{
    Registre = @( RegVal $wm 'IconSpacing' '-900' 'String'; RegVal $wm 'IconVerticalSpacing' '-900' 'String' ) }
Add-Winaero 'ReparationAuto' 'démarrage et connexion' 'A' 'Pas de réparation automatique au démarrage' 'Après un démarrage raté, Windows ne lance plus « Réparation automatique » (qui tourne parfois en boucle) : il redémarre normalement (« Boot Options » dans Winaero).' 'Si Windows est vraiment cassé, il faudra lancer la réparation toi-même depuis une clé d''installation.' @{
    Verifier = @( VerifBcd 'current' '16000009' 0 )   # recoveryenabled : 0 = No
    Appliquer = { param($d) bcdedit.exe /set '{current}' recoveryenabled No | Out-Null }
    Annuler = { param($d) bcdedit.exe /set '{current}' recoveryenabled Yes | Out-Null } }
Add-Winaero 'OptionsAvancees' 'démarrage et connexion' 'A' 'Toujours afficher les options de démarrage avancées' 'Affiche le menu des options avancées (mode sans échec, etc.) à chaque démarrage (« Boot Options » dans Winaero).' 'Le PC attend que tu appuies sur Entrée à chaque démarrage.' @{
    Verifier = @( VerifBcd 'globalsettings' '16000040' 1 )   # advancedoptions : 1 = true
    Appliquer = { param($d) bcdedit.exe /set '{globalsettings}' advancedoptions true | Out-Null }
    Annuler = { param($d) bcdedit.exe /deletevalue '{globalsettings}' advancedoptions | Out-Null } }
Add-Winaero 'PubsExplorateur' 'explorateur' 'S' 'Pas de pubs OneDrive / Microsoft 365 dans l''explorateur' 'Supprime les bandeaux « fournisseur de synchronisation » qui font la promo de OneDrive et Microsoft 365 en haut de l''explorateur (« Ads and Unwanted Apps » dans Winaero).' 'Aucun.' @{
    Registre = @( RegVal $adv 'ShowSyncProviderNotifications' 0 ); Explorateur = $true }
Add-Winaero 'VoletReseau' 'explorateur' 'S' 'Masquer « Réseau » du volet de navigation' 'Enlève l''entrée Réseau du volet gauche de l''explorateur (« Navigation Pane - Default Items »).' 'Pour ouvrir un NAS, tape \\nom-du-NAS dans la barre d''adresse.' @{
    Registre = @( RegVal 'HKCU:\Software\Classes\CLSID\{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}' 'System.IsPinnedToNameSpaceTree' 0 ); Explorateur = $true }
Add-Winaero 'VoletOneDrive' 'explorateur' 'S' 'Masquer OneDrive du volet de navigation' 'Enlève OneDrive du volet gauche de l''explorateur, même s''il est installé (« Navigation Pane - Default Items »).' 'Tes fichiers OneDrive restent dans ton dossier utilisateur.' @{
    Registre = @( RegVal 'HKCU:\Software\Classes\CLSID\{018D5C66-4533-4307-9B53-224DE2ED1FE6}' 'System.IsPinnedToNameSpaceTree' 0 ); Explorateur = $true }
Add-Winaero 'VoletTousDossiers' 'explorateur' 'S' 'Volet de navigation : afficher tous les dossiers' 'Le volet gauche montre aussi le Bureau, le Panneau de configuration et la Corbeille, comme un arbre complet.' 'Aucun.' @{
    Registre = @( RegVal $adv 'NavPaneShowAllFolders' 1 ); Explorateur = $true }
Add-Winaero 'VoletDevelopper' 'explorateur' 'S' 'Volet de navigation : suivre le dossier ouvert' 'Le volet gauche se déplie tout seul jusqu''au dossier que tu as ouvert.' 'Aucun.' @{
    Registre = @( RegVal $adv 'NavPaneExpandToCurrentFolder' 1 ); Explorateur = $true }
Add-Winaero 'MenuCopierVers' 'menu contextuel' 'S' '« Copier vers… » et « Déplacer vers… » au clic droit' 'Ajoute deux entrées qui ouvrent un choix de dossier pour copier ou déplacer des fichiers sans couper-coller (menu « Afficher plus d''options »).' 'Aucun.' @{
    # « Copier vers » posé par un autre outil (même extension de Windows, sous un autre nom) compte aussi.
    Verifier = @(
        VerifOu (VerifCle "$classes\AllFilesystemObjects\shellex\ContextMenuHandlers\TweakiumCopierVers") (VerifCle "$classes\AllFilesystemObjects\shellex\ContextMenuHandlers\Copy To") (VerifCle "$classes\AllFilesystemObjects\shellex\ContextMenuHandlers\{C2FBB630-2971-11D1-A18C-00C04FD75D13}")
        VerifOu (VerifCle "$classes\AllFilesystemObjects\shellex\ContextMenuHandlers\TweakiumDeplacerVers") (VerifCle "$classes\AllFilesystemObjects\shellex\ContextMenuHandlers\Move To") (VerifCle "$classes\AllFilesystemObjects\shellex\ContextMenuHandlers\{C2FBB631-2971-11D1-A18C-00C04FD75D13}")
    )
    Appliquer = { param($d) $d.Cles = @()
        Add-CleMenu $d "$classes\AllFilesystemObjects\shellex\ContextMenuHandlers\TweakiumCopierVers" @{ '' = '{C2FBB630-2971-11D1-A18C-00C04FD75D13}' }
        Add-CleMenu $d "$classes\AllFilesystemObjects\shellex\ContextMenuHandlers\TweakiumDeplacerVers" @{ '' = '{C2FBB631-2971-11D1-A18C-00C04FD75D13}' } }
    Annuler = { param($d) Remove-ClesMenu $d } }
Add-Winaero 'MenuDebloquer' 'menu contextuel' 'S' '« Débloquer » les fichiers téléchargés au clic droit' 'Ajoute une entrée qui retire le marquage « fichier venant d''Internet » d''un fichier (ou de tout un dossier), pour éviter les avertissements à l''ouverture.' 'Ne débloque que ce qui vient d''une source de confiance.' @{
    Verifier = @(
        VerifCle "$classes\*\shell\TweakiumDebloquer\command"
    )
    Appliquer = { param($d) $d.Cles = @()
        Add-CleMenu $d "$classes\*\shell\TweakiumDebloquer" @{ MUIVerb = 'Débloquer (fichier téléchargé)'; Icon = 'imageres.dll,-102' }
        Add-CleMenu $d "$classes\*\shell\TweakiumDebloquer\command" @{ '' = $Script:CommandesMenuPS["$classes\*\shell\TweakiumDebloquer\command"] }
        Add-CleMenu $d "$classes\Directory\shell\TweakiumDebloquer" @{ MUIVerb = 'Débloquer tout le dossier'; Icon = 'imageres.dll,-102' }
        Add-CleMenu $d "$classes\Directory\shell\TweakiumDebloquer\command" @{ '' = $Script:CommandesMenuPS["$classes\Directory\shell\TweakiumDebloquer\command"] } }
    Annuler = { param($d) Remove-ClesMenu $d } }
Add-Winaero 'MenuEmpreinte' 'menu contextuel' 'S' '« Empreinte SHA-256 » au clic droit' 'Affiche l''empreinte SHA-256 d''un fichier, pour vérifier qu''un téléchargement n''a pas été modifié (comparer avec celle du site officiel).' 'Aucun.' @{
    Verifier = @(
        VerifCle "$classes\*\shell\TweakiumEmpreinte\command"
    )
    Appliquer = { param($d) $d.Cles = @()
        Add-CleMenu $d "$classes\*\shell\TweakiumEmpreinte" @{ MUIVerb = 'Empreinte SHA-256'; Icon = 'imageres.dll,-5302' }
        Add-CleMenu $d "$classes\*\shell\TweakiumEmpreinte\command" @{ '' = $Script:CommandesMenuPS["$classes\*\shell\TweakiumEmpreinte\command"] } }
    Annuler = { param($d) Remove-ClesMenu $d } }
Add-Winaero 'MenuFigees' 'menu contextuel' 'S' '« Fermer les applis figées » sur le bureau' 'Clic droit sur le bureau > ferme d''un coup toutes les applis qui ne répondent plus.' 'Ce qui n''était pas enregistré dans ces applis est perdu.' @{
    Verifier = @(
        VerifCle "$classes\DesktopBackground\Shell\TweakiumFigees\command"
    )
    Appliquer = { param($d) $d.Cles = @()
        Add-CleMenu $d "$classes\DesktopBackground\Shell\TweakiumFigees" @{ MUIVerb = 'Fermer les applis figées'; Icon = 'taskmgr.exe'; Position = 'Bottom' }
        Add-CleMenu $d "$classes\DesktopBackground\Shell\TweakiumFigees\command" @{ '' = 'taskkill.exe /F /FI "STATUS eq NOT RESPONDING"' } }
    Annuler = { param($d) Remove-ClesMenu $d } }
Add-Winaero 'MenuExplorateur' 'menu contextuel' 'S' '« Redémarrer l''explorateur » sur le bureau' 'Clic droit sur le bureau > relance la barre des tâches et l''explorateur quand ils bloquent.' 'Aucun.' @{
    Verifier = @(
        VerifCle "$classes\DesktopBackground\Shell\TweakiumExplorateur\command"
    )
    Appliquer = { param($d) $d.Cles = @()
        Add-CleMenu $d "$classes\DesktopBackground\Shell\TweakiumExplorateur" @{ MUIVerb = 'Redémarrer l''explorateur'; Icon = 'explorer.exe'; Position = 'Bottom' }
        Add-CleMenu $d "$classes\DesktopBackground\Shell\TweakiumExplorateur\command" @{ '' = 'cmd.exe /c taskkill /f /im explorer.exe & start explorer.exe' } }
    Annuler = { param($d) Remove-ClesMenu $d } }

# ----- Outils ponctuels (onglet Outils) ------------------------------------------------------
$Script:ActionsWinaero = @(
    @{ Nom = 'Récupérer les images de l''écran de verrouillage (Winaero)'; Niveau = 'S'; Info = 'Copie les photos Windows à la une (Spotlight) dans Images\Spotlight, en .jpg, puis ouvre le dossier.'; Console = $true
       Code = '$src = "$env:LOCALAPPDATA\Packages\Microsoft.Windows.ContentDeliveryManager_cw5n1h2txyewy\LocalState\Assets"; $dst = Join-Path ([Environment]::GetFolderPath("MyPictures")) "Spotlight"; New-Item -ItemType Directory -Path $dst -Force | Out-Null; $n = 0; Get-ChildItem -LiteralPath $src -File -ErrorAction SilentlyContinue | Where-Object { $_.Length -gt 150KB } | ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $dst ($_.Name + ".jpg")) -Force; $n++ }; Write-Host "$n $(if ($n -gt 1) { ''images copiées'' } else { ''image copiée'' }) dans $dst" -ForegroundColor Green; Start-Process explorer.exe $dst' }
    @{ Nom = 'Raccourci « Arrêter Windows » (Alt+F4) sur le bureau (Winaero)'; Niveau = 'S'; Info = 'Crée un raccourci qui ouvre la fenêtre classique « Arrêter Windows » (arrêt, redémarrage, veille).'; Console = $true
       Code = '$w = New-Object -ComObject WScript.Shell; $l = $w.CreateShortcut((Join-Path ([Environment]::GetFolderPath("Desktop")) "Arrêter Windows.lnk")); $l.TargetPath = "powershell.exe"; $l.Arguments = "-NoProfile -WindowStyle Hidden -Command (New-Object -ComObject Shell.Application).ShutdownWindows()"; $l.IconLocation = "shell32.dll,27"; $l.Save(); Write-Host "Raccourci créé sur le bureau." -ForegroundColor Green' }
    @{ Nom = 'Réinitialiser l''apparence avancée (Winaero)'; Niveau = 'S'; Info = 'Remet les tailles d''origine des barres de titre, menus, barres de défilement, bordures et espacement des icônes. Visible après déconnexion.'; Console = $true
       Code = '$k = "HKCU:\Control Panel\Desktop\WindowMetrics"; $v = @{ BorderWidth = "-15"; CaptionHeight = "-330"; CaptionWidth = "-330"; IconSpacing = "-1128"; IconVerticalSpacing = "-1128"; MenuHeight = "-285"; MenuWidth = "-285"; PaddedBorderWidth = "-60"; ScrollHeight = "-255"; ScrollWidth = "-255"; SmCaptionHeight = "-330"; SmCaptionWidth = "-330" }; foreach ($n in $v.Keys) { Set-ItemProperty -LiteralPath $k -Name $n -Value $v[$n] -Type String }; Write-Host "Valeurs d''origine remises. Déconnecte-toi pour voir le résultat." -ForegroundColor Green' }
    @{ Nom = 'Reconstruire le cache des icônes (Winaero)'; Niveau = 'S'; Info = 'Corrige les icônes blanches ou fausses : vide le cache des icônes et redémarre l''explorateur.'; Console = $true
       Code = 'ie4uinit.exe -show; Stop-Process -Name explorer -Force; Remove-Item "$env:LOCALAPPDATA\IconCache.db" -Force -ErrorAction SilentlyContinue; Remove-Item "$env:LOCALAPPDATA\Microsoft\Windows\Explorer\iconcache*" -Force -ErrorAction SilentlyContinue; Start-Process explorer.exe; Write-Host "Terminé." -ForegroundColor Green' }
    @{ Nom = 'Changer le propriétaire enregistré (Winaero)'; Niveau = 'S'; Info = 'Change le nom et l''organisation affichés dans « À propos de Windows » (winver).'; Console = $true
       Code = '$k = "HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion"; $n = Read-Host "Nom du propriétaire"; $o = Read-Host "Organisation (vide = aucune)"; Set-ItemProperty $k RegisteredOwner $n; Set-ItemProperty $k RegisteredOrganization $o; winver' }
    @{ Nom = 'Réinitialiser toutes les stratégies de groupe (Winaero)'; Niveau = 'C'; Info = 'Supprime toutes les stratégies de groupe locales et relance gpupdate. ATTENTION : efface aussi les stratégies posées par cet outil, sans passer par Annuler.'; Console = $true
       Code = 'Remove-Item "$env:SystemRoot\System32\GroupPolicy", "$env:SystemRoot\System32\GroupPolicyUsers" -Recurse -Force -ErrorAction SilentlyContinue; gpupdate /force; Write-Host "Terminé. Redémarre le PC." -ForegroundColor Green' }
)

# Réglages de Winaero Tweaker qui n'existent plus sur Windows 11 (ou déjà présents ailleurs dans l'outil).
$Script:WinaeroNonApplicables = @(
    'Aero Colors, Aero Lite, Custom Accents, Sync Metro/Aero Color, Theme Behavior : thèmes de Windows 8 et 10.'
    'Tuiles dynamiques, écran Démarrer, Charms Bar, App Switcher, fermeture des applis Modern UI : Windows 8 et 10.'
    'Cortana''s Search Box On Top, White Search Box, Change Search Box Text : barre de recherche de Windows 10.'
    'Action Center Always Open, Battery/Date/Network/Volume flyouts, Old Volume Control, Balloon Tooltips, OneDrive Flyout : volets de Windows 10, remplacés par Windows 11.'
    'Restaurer la barre des tâches classique, déplacer la barre en haut, ruban de l''explorateur : retirés de Windows 11 24H2 (seuls des programmes tiers comme ExplorerPatcher le font encore).'
    'Wide Context Menus, Personalization Menu, Pin To Start : déjà présents dans le menu de Windows 11.'
    'Insider Page, Share Page, Add Windows Update to Control Panel : pages de Windows 10.'
    'Briefcase (Porte-documents), Classic Paint, Classic UAC Dialog, New Share Pane : supprimés de Windows.'
    'Get Classic Apps (calculatrice, jeux de Windows 7, Sticky Notes, gadgets) : Winaero les fournit depuis son propre site, pas depuis Microsoft. Le Gestionnaire des tâches classique s''ouvre avec « taskmgr -d » (page Outils).'
    'Taskbar Thumbnails (taille et délai des miniatures) : la barre des tâches de Windows 11 ignore ces valeurs.'
    'Elevated Shortcut, Default Lock Screen Background, Login Screen Image, Edge Download Folder, Taskbar Thumbnails, Navigation Pane Custom Items, Change RDP Port : demandent un choix personnel (image, dossier, numéro), à faire dans Winaero Tweaker lui-même.'
    'Déjà dans l''outil ailleurs : thème sombre, délai des menus, maintenance automatique, télémétrie, applis en arrière-plan, Windows Update, sauvegarde du registre, publicités et applis sponsorisées, menu clic droit complet, menu F8.'
)
