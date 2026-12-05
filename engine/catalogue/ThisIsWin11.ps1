# ThisIsWin11 (Builtbybel, MIT, github.com/builtbybel/ThisIsWin11) : ses « OpenTweaks » réécrits ici en natif,
# avec sauvegarde et annulation. Les réglages de ThisIsWin11 déjà présents ailleurs (pack CAPET, WinUtil,
# Winaero, Mes réglages) ne sont pas recopiés : ils sont fusionnés dans le réglage existant (Themes.ps1).
# Pas repris : l'installation du sous-système Android (WSA, arrêté par Microsoft le 05/03/2025) et la
# désinstallation d'une liste figée de mises à jour de 2021 (remplacée par un outil qui demande le numéro KB).

$cs = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore'
$advTiw = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced'

$Script:CatalogueThisIsWin11 = @()
function Add-Tiw([string]$Id, [string]$Categorie, [string]$Niveau, [string]$Nom, [string]$Description, [string]$Risque, [hashtable]$Extra = @{}) {
    $t = @{ Id = 'TIW_' + $Id; Categorie = 'ThisIsWin11 : ' + $Categorie; Niveau = $Niveau; Impact = 'ThisIsWin11'; Nom = $Nom; Description = $Description; Risque = $Risque; Presets = @() }
    foreach ($k in $Extra.Keys) { $t[$k] = $Extra[$k] }
    $Script:CatalogueThisIsWin11 += $t
}
# Écriture qui ne bloque pas le réglage si Windows la refuse (valeurs protégées de la barre des tâches sur 24H2).
function RegValTolerante([string]$Chemin, [string]$Nom, $Valeur, [string]$Type = 'DWord') { $o = RegVal $Chemin $Nom $Valeur $Type; $o.Tolerant = $true; $o }

# ----- Permissions des applis du Store (Paramètres > Confidentialité et sécurité) -----------------
# Chaque ligne coupe l'interrupteur « Autoriser les applis à accéder à … ». Les programmes classiques
# (jeux, Discord, OBS, navigateurs) ont leur propre interrupteur et ne sont pas concernés.
# Virgules obligatoires : sans elles, PowerShell aplatit les tableaux imbriqués en une seule liste de textes.
$permissions = @(
    @('Compte', 'userAccountInformation', 'S', 'Infos de ton compte', 'Les applis du Store ne lisent plus ton nom, ta photo et les infos de ton compte Windows.', 'Aucun.'),
    @('Calendrier', 'appointments', 'S', 'Calendrier', 'Les applis du Store ne lisent plus ton calendrier.', 'L''appli Calendrier de Windows ne voit plus tes rendez-vous.'),
    @('Appels', 'phoneCall', 'S', 'Appels téléphoniques', 'Les applis du Store ne passent plus d''appels via un téléphone relié.', 'Aucun sur un PC fixe.'),
    @('HistoriqueAppels', 'phoneCallHistory', 'S', 'Historique des appels', 'Les applis du Store ne lisent plus l''historique de tes appels.', 'Aucun sur un PC fixe.'),
    @('Camera', 'webcam', 'A', 'Caméra', 'Les applis du Store (Caméra, nouveau Teams, WhatsApp…) ne peuvent plus utiliser ta webcam.', 'Discord, OBS et les navigateurs gardent la caméra. Les applis du Store la perdent.'),
    @('Cellulaire', 'cellularData', 'S', 'Données cellulaires', 'Les applis du Store n''utilisent plus une connexion mobile (4G/5G).', 'Aucun sur un PC fixe.'),
    @('Contacts', 'contacts', 'S', 'Contacts', 'Les applis du Store ne lisent plus tes contacts.', 'Aucun.'),
    @('Diagnostics', 'appDiagnostics', 'S', 'Diagnostics des autres applis', 'Les applis du Store ne voient plus la liste des autres applis qui tournent.', 'Aucun.'),
    @('Documents', 'documentsLibrary', 'S', 'Dossier Documents', 'Les applis du Store n''ouvrent plus ton dossier Documents toutes seules.', 'Tu peux toujours leur ouvrir un fichier à la main.'),
    @('Email', 'email', 'S', 'E-mails', 'Les applis du Store ne lisent plus tes e-mails.', 'L''appli Courrier de Windows ne marche plus.'),
    @('Regard', 'gazeInput', 'S', 'Suivi oculaire', 'Les applis du Store n''utilisent plus un appareil de suivi des yeux.', 'Aucun sans ce matériel.'),
    @('Fichiers', 'broadFileSystemAccess', 'S', 'Tous tes fichiers', 'Les applis du Store ne parcourent plus tous tes disques.', 'Tu peux toujours leur ouvrir un fichier à la main.'),
    @('Messages', 'chat', 'S', 'SMS et MMS', 'Les applis du Store ne lisent plus et n''envoient plus de SMS.', 'Aucun sur un PC fixe.'),
    @('Micro', 'microphone', 'A', 'Micro', 'Les applis du Store (Enregistreur vocal, nouveau Teams…) ne peuvent plus utiliser ton micro.', 'Discord, OBS, les jeux et les navigateurs gardent le micro. Les applis du Store le perdent.'),
    @('Mouvement', 'activity', 'S', 'Mouvements', 'Les applis du Store ne lisent plus les capteurs de mouvement.', 'Aucun sur un PC fixe.'),
    @('Notifications', 'userNotificationListener', 'S', 'Tes notifications', 'Les applis du Store ne lisent plus les notifications des autres applis.', 'Aucun.'),
    @('Appareils', 'bluetooth', 'A', 'Autres appareils (Bluetooth)', 'Les applis du Store ne se connectent plus toutes seules à tes appareils Bluetooth.', 'Mobile connecté (Phone Link) et quelques applis de casque ou manette du Store peuvent ne plus marcher.'),
    @('Images', 'picturesLibrary', 'A', 'Dossier Images', 'Les applis du Store ne parcourent plus ton dossier Images.', 'L''appli Photos de Windows ne montre plus tes images.'),
    @('Radios', 'radios', 'S', 'Radios (Wi-Fi, Bluetooth)', 'Les applis du Store ne peuvent plus allumer ou éteindre le Wi-Fi et le Bluetooth.', 'Aucun.'),
    @('Taches', 'userDataTasks', 'S', 'Tâches', 'Les applis du Store ne lisent plus tes listes de tâches.', 'Aucun.'),
    @('Videos', 'videosLibrary', 'A', 'Dossier Vidéos', 'Les applis du Store ne parcourent plus ton dossier Vidéos.', 'Le Lecteur multimédia de Windows ne montre plus tes vidéos dans sa bibliothèque.')
)
foreach ($p in $permissions) {
    $regs = @(RegVal "$cs\$($p[1])" 'Value' 'Deny' 'String')
    if ($p[1] -eq 'bluetooth') { $regs += (RegVal "$cs\bluetoothSync" 'Value' 'Deny' 'String') }
    Add-Tiw ('Perm' + $p[0]) 'permissions des applis' $p[2] ('Bloquer l''accès des applis : ' + $p[3]) $p[4] $p[5] @{ Registre = $regs }
}

# ----- Confidentialité ------------------------------------------------------------------------
Add-Tiw 'ContenuSuggere' 'confidentialité' 'S' 'Pas de contenu suggéré dans Paramètres' 'Plus d''astuces ni de suggestions dans l''appli Paramètres et dans Windows.' 'Aucun.' @{
    Registre = @(
        RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager' 'SubscribedContent-338393Enabled' 0
        RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager' 'SubscribedContent-353694Enabled' 0
        RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager' 'SubscribedContent-353696Enabled' 0
    ) }
Add-Tiw 'TelemetrieCompat' 'confidentialité' 'A' 'Bloquer la télémétrie de compatibilité (CompatTelRunner)' 'Ce programme analyse régulièrement tes logiciels et ton matériel pour Microsoft, et fait parfois tourner le disque et le processeur. Il est arrêté dès qu''il démarre.' 'Windows ne vérifie plus seul si ton PC est compatible avec la prochaine version majeure.' @{
    Registre = @( RegVal 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\CompatTelRunner.exe' 'Debugger' "$env:windir\System32\taskkill.exe" 'String' ) }
Add-Tiw 'Biometrie' 'confidentialité' 'A' 'Désactiver la biométrie (Windows Hello visage et empreinte)' 'Windows n''utilise plus la reconnaissance du visage ni l''empreinte digitale.' 'Connexion par visage ou empreinte impossible : il reste le code PIN et le mot de passe.' @{
    Registre = @( RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Biometrics' 'Enabled' 0 ) }

# ----- Barre des tâches et menu Démarrer -------------------------------------------------------
Add-Tiw 'BoutonWidgets' 'barre des tâches' 'S' 'Masquer le bouton Widgets' 'Retire le bouton météo et actualités de la barre des tâches, sans désinstaller les widgets.' 'Aucun.' @{
    Registre = @(
        RegValTolerante $advTiw 'TaskbarDa' 0
        RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Dsh' 'AllowNewsAndInterests' 0
    ); Explorateur = $true }
Add-Tiw 'BoutonChat' 'barre des tâches' 'S' 'Masquer le bouton Conversation (Teams)' 'Retire le bouton Chat de Teams de la barre des tâches (anciennes versions de Windows 11).' 'Aucun.' @{
    Registre = @( RegValTolerante $advTiw 'TaskbarMn' 0 ); Explorateur = $true }
Add-Tiw 'BarreEcranPrincipal' 'barre des tâches' 'S' 'Barre des tâches seulement sur l''écran principal' 'Avec deux écrans, le second n''a plus de barre des tâches : plus de place pour un jeu ou une vidéo.' 'Aucun.' @{
    Registre = @( RegVal $advTiw 'MMTaskbarEnabled' 0 ); Explorateur = $true }
# L'ancienne valeur TaskbarSi ne marche plus depuis Windows 11 22H2. Depuis la 24H2 (build 26100.4484), Windows a de nouveau
# des petits boutons : IconSizePreference (0 = toujours petits, 1 = jamais, 2 = quand la barre est pleine).
Add-Tiw 'PetiteBarre' 'barre des tâches' 'S' 'Petite barre des tâches et petites icônes' 'Barre des tâches avec de petits boutons (Windows 11 24H2 de juin 2025 et plus récent).' 'Sans effet sur Windows 11 22H2 et 23H2, sans danger.' @{
    Registre = @( RegVal $advTiw 'IconSizePreference' 0 ); Explorateur = $true }
Add-Tiw 'PlusUtilisees' 'menu Démarrer' 'S' 'Masquer les applis les plus utilisées du menu Démarrer' 'Le menu Démarrer n''affiche plus la liste de tes applis les plus utilisées.' 'Aucun.' @{
    Registre = @( RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\Explorer' 'ShowOrHideMostUsedApps' 2 ) }

# ----- Bureau ---------------------------------------------------------------------------------
Add-Tiw 'AssistantAncrage' 'bureau' 'S' 'Pas de choix de disposition au survol du bouton Agrandir' 'Quand tu passes la souris sur le bouton Agrandir d''une fenêtre, Windows n''affiche plus les dispositions possibles.' 'Aucun. Win+Z ouvre toujours les dispositions.' @{
    Registre = @( RegVal $advTiw 'EnableSnapAssistFlyout' 0 ) }
Add-Tiw 'Autocollants' 'bureau' 'S' 'Autocollants sur le fond d''écran' 'Active les autocollants (stickers) qu''on peut poser sur le fond d''écran (clic droit sur le bureau).' 'Aucun. Peut être sans effet sur certaines versions de Windows 11.' @{
    Registre = @( RegVal 'HKLM:\SOFTWARE\Microsoft\PolicyManager\current\device\Stickers' 'EnableStickers' 1 ) }
Add-Tiw 'Filigrane' 'bureau' 'S' 'Retirer le filigrane « Configuration requise non remplie »' 'Sur un PC que Microsoft juge non compatible (processeur trop ancien, pas de TPM 2.0…), Windows 11 affiche un message sur le bureau et dans Paramètres. Il disparaît.' 'Aucun.' @{
    Registre = @(
        RegVal 'HKCU:\Control Panel\UnsupportedHardwareNotificationCache' 'SV1' 0
        RegVal 'HKCU:\Control Panel\UnsupportedHardwareNotificationCache' 'SV2' 0
    ) }

# ----- Système --------------------------------------------------------------------------------
Add-Tiw 'TeamsDemarrage' 'système' 'S' 'Teams ne démarre plus avec Windows' 'Retire Teams (ancien et nouveau) du démarrage de Windows. Teams reste installé.' 'Aucun.' @{
    Verifier = @(
        RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' 'com.squirrel.Teams.Teams' $null 'Supprimer'
        ((RegVal 'HKCU:\Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData\MSTeams_8wekyb3d8bbwe\TeamsTfwStartupTask' 'State' 1) + @{ Parmi = @(0, 1, 3); SiAbsente = $true })
    )
    Appliquer = {
        param($d)
        $run = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
        $v = (Get-ItemProperty -LiteralPath $run -Name 'com.squirrel.Teams.Teams' -ErrorAction SilentlyContinue).'com.squirrel.Teams.Teams'
        if ($v) { $d.Ancien = [string]$v; Remove-ItemProperty -LiteralPath $run -Name 'com.squirrel.Teams.Teams' -ErrorAction SilentlyContinue }
        $tache = Get-ChildItem 'HKCU:\Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData' -ErrorAction SilentlyContinue | Where-Object { $_.PSChildName -like 'MSTeams_*' } | Select-Object -First 1
        if ($tache) {
            $cle = Join-Path $tache.PSPath 'TeamsTfwStartupTask'
            if (Test-Path -LiteralPath $cle) { $d.Cle = $cle; $d.Etat = (Get-ItemProperty -LiteralPath $cle -Name State -ErrorAction SilentlyContinue).State; Set-ItemProperty -LiteralPath $cle -Name State -Value 1 -Type DWord }
        }
    }
    Annuler = {
        param($d)
        if ($d.Ancien) { Set-ItemProperty -LiteralPath 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name 'com.squirrel.Teams.Teams' -Value $d.Ancien -Type String }
        if ($d.Cle -and $null -ne $d.Etat) { Set-ItemProperty -LiteralPath $d.Cle -Name State -Value ([int]$d.Etat) -Type DWord -ErrorAction SilentlyContinue }
    } }
Add-Tiw 'ImprimanteFax' 'système' 'S' 'Supprimer l''imprimante « Fax »' 'Retire l''imprimante Fax inutile de la liste des imprimantes.' 'Aucun sans fax.' @{
    Verifier = @( VerifCle 'HKLM:\SYSTEM\CurrentControlSet\Control\Print\Printers\Fax' $false )
    Appliquer = { param($d) if (Get-Printer -Name 'Fax' -ErrorAction SilentlyContinue) { $d.Existait = $true; Remove-Printer -Name 'Fax' } }
    Annuler = { param($d) if ($d.Existait) { Add-Printer -Name 'Fax' -DriverName 'Microsoft Shared Fax Driver' -PortName 'SHRFAX:' -ErrorAction SilentlyContinue } } }
Add-Tiw 'ImprimanteXPS' 'système' 'S' 'Supprimer l''imprimante « Microsoft XPS Document Writer »' 'Désactive la fonction Windows qui crée des fichiers .xps, que presque personne n''utilise.' 'Aucun : l''imprimante « Microsoft Print to PDF » reste là.' @{
    Verifier = @( VerifFonction 'Printing-XPSServices-Features' $false )
    Appliquer = { param($d) $f = Get-WindowsOptionalFeature -Online -FeatureName 'Printing-XPSServices-Features' -ErrorAction SilentlyContinue; if ($f -and $f.State -eq 'Enabled') { $d.Active = $true; Disable-WindowsOptionalFeature -Online -FeatureName 'Printing-XPSServices-Features' -NoRestart -WarningAction SilentlyContinue | Out-Null } }
    Annuler = { param($d) if ($d.Active) { Enable-WindowsOptionalFeature -Online -FeatureName 'Printing-XPSServices-Features' -NoRestart -WarningAction SilentlyContinue | Out-Null } } }

# ----- Outils ponctuels (onglet Outils) --------------------------------------------------------
$Script:ActionsThisIsWin11 = @(
    @{ Nom = 'Désinstaller une mise à jour qui pose problème'; Niveau = 'A'; Info = 'Tu donnes le numéro de la mise à jour (KB…), Windows la désinstalle. Inspiré de ThisIsWin11, qui le faisait pour une liste figée de 2021.'; Console = $true
       Code = '$kb = (Read-Host "Numéro de la mise à jour (ex. KB5034441 ou 5034441)") -replace "\D", ""; if ($kb) { Start-Process wusa.exe -ArgumentList "/uninstall", "/kb:$kb", "/norestart" -Wait; Write-Host "Terminé. Redémarre le PC si Windows le demande." -ForegroundColor Green } else { Write-Host "Aucun numéro donné." -ForegroundColor Yellow }' }
)
$Script:OutilsThisIsWin11 = @(
    @{ Nom = 'MSEdgeRedirect'; Info = 'Ouvre la recherche du menu Démarrer, les widgets et la météo dans ton navigateur au lieu d''Edge (script « Bypass Edge » de ThisIsWin11).'; Url = 'https://github.com/rcmaehl/MSEdgeRedirect' }
    @{ Nom = 'ExplorerPatcher'; Info = 'Barre des tâches et menu Démarrer façon Windows 10 (module « Paranoia » de ThisIsWin11).'; Url = 'https://github.com/valinet/ExplorerPatcher' }
)
