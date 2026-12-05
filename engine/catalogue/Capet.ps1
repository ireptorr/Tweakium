# Pack « OPTI W11 CAPET » (CAPETLEVRAI, youtube.com/user/capetlevrai) et ThisIsWin11 (builtbybel, MIT) qu'il contient.
# Réglages réécrits ici en natif, avec sauvegarde et annulation. Aucun .exe du pack n'est utilisé :
# les outils tiers sont proposés via leur site officiel (onglet Outils).
# Liste d'IP de télémétrie : WindowsSpyBlocker (crazy-max, MIT).

$Script:IpTelemetrie = @(
    '13.64.90.137', '13.68.31.193', '13.69.131.175', '13.66.56.243', '13.68.82.8', '13.68.92.143', '13.69.109.130', '13.69.109.131',
    '13.73.26.107', '13.74.169.109', '13.78.130.220', '13.78.232.226', '13.78.233.133', '13.88.21.125', '13.92.194.212', '13.104.215.69',
    '13.105.28.32', '13.105.28.48', '20.44.86.43', '20.49.150.241', '20.54.110.119', '20.54.232.160', '20.60.20.4', '20.190.169.24',
    '20.190.169.25', '23.99.49.121', '23.102.4.253', '23.102.5.5', '23.102.21.4', '23.103.182.126', '40.68.222.212', '40.69.153.67',
    '40.70.184.83', '40.70.220.248', '40.77.228.47', '40.77.228.87', '40.77.228.92', '40.77.232.101', '40.78.128.150', '40.79.85.125',
    '40.88.32.150', '40.112.209.200', '40.115.3.210', '40.115.119.185', '40.119.211.203', '40.124.34.70', '40.126.41.96', '40.126.41.160',
    '51.104.136.2', '51.105.218.222', '51.140.40.236', '51.140.157.153', '51.143.53.152', '51.143.111.7', '51.143.111.81', '51.144.227.73',
    '52.147.198.201', '52.138.204.217', '52.155.94.78', '52.157.234.37', '52.158.208.111', '52.164.241.205', '52.169.189.83', '52.170.83.19',
    '52.174.22.246', '52.178.147.240', '52.178.151.212', '52.178.223.23', '52.182.141.63', '52.183.114.173', '52.184.221.185', '52.229.39.152',
    '52.230.85.180', '52.230.222.68', '52.236.42.239', '52.236.43.202', '52.255.188.83', '65.52.100.7', '65.52.100.9', '65.52.100.11',
    '65.52.100.91', '65.52.100.92', '65.52.100.93', '65.52.100.94', '65.52.161.64', '65.55.29.238', '65.55.83.120', '65.55.113.11',
    '65.55.113.12', '65.55.113.13', '65.55.176.90', '65.55.252.43', '65.55.252.63', '65.55.252.70', '65.55.252.71', '65.55.252.72',
    '65.55.252.93', '65.55.252.190', '65.55.252.202', '66.119.147.131', '104.41.207.73', '104.42.151.234', '104.43.137.66', '104.43.139.21',
    '104.43.139.144', '104.43.140.223', '104.43.193.48', '104.43.228.53', '104.43.228.202', '104.43.237.169', '104.45.11.195', '104.45.214.112',
    '104.46.1.211', '104.46.38.64', '104.46.162.224', '104.46.162.226', '104.210.4.77', '104.210.40.87', '104.210.212.243', '104.214.35.244',
    '104.214.78.152', '131.253.6.87', '131.253.6.103', '131.253.34.230', '131.253.34.234', '131.253.34.237', '131.253.34.243', '131.253.34.246',
    '131.253.34.247', '131.253.34.249', '131.253.34.252', '131.253.34.255', '131.253.40.37', '134.170.30.202', '134.170.30.203', '134.170.30.204',
    '134.170.30.221', '134.170.52.151', '134.170.235.16', '157.56.74.250', '157.56.91.77', '157.56.106.184', '157.56.106.185', '157.56.106.189',
    '157.56.113.217', '157.56.121.89', '157.56.124.87', '157.56.149.250', '157.56.194.72', '157.56.194.73', '157.56.194.74', '168.61.24.141',
    '168.61.146.25', '168.61.149.17', '168.61.161.212', '168.61.172.71', '168.62.187.13', '168.63.100.61', '168.63.108.233', '191.236.155.80',
    '191.237.218.239', '191.239.50.18', '191.239.50.77', '191.239.52.100', '191.239.54.52', '207.68.166.254'
)

function Get-SetupEdge([string]$Dossier) {
    $base = Join-Path ${env:ProgramFiles(x86)} "Microsoft\$Dossier\Application"
    Get-ChildItem -Path "$base\*\Installer\setup.exe" -ErrorAction SilentlyContinue | Sort-Object FullName -Descending | Select-Object -First 1
}

function Set-TachesPlanifiees([string[]]$Noms, [bool]$Activer, $Donnees) {
    foreach ($n in $Noms) {
        foreach ($t in @(Get-ScheduledTask -TaskName $n -ErrorAction SilentlyContinue)) {
            if ($Activer) { Enable-ScheduledTask -InputObject $t | Out-Null }
            elseif ($t.State -ne 'Disabled') { Disable-ScheduledTask -InputObject $t | Out-Null; $Donnees.Taches += $n }
        }
    }
}

$Script:CatalogueCapet = @(
    # ----- Tuto 2 : optimisations globales ------------------------------------
    @{
        Id = 'CAP_MenuClassique'; Categorie = 'CAPET : optimisations globales'; Niveau = 'S'; Impact = 'CAPET'
        Verifier = @( VerifCle 'HKCU:\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32' )
        Nom = 'Menu clic droit complet (sans « Afficher plus d''options »)'
        Description = 'Remet le menu contextuel complet de Windows 10 au clic droit, sans passer par « Afficher plus d''options ». Fichier « 1- Supprimer le menu Afficher plus d options.reg ».'
        Risque = 'Aucun.'
        Presets = @()
        Appliquer = {
            param($d)
            $cle = 'HKCU:\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}'
            $d.Existait = Test-Path -LiteralPath $cle
            New-Item -Path "$cle\InprocServer32" -Force | Out-Null
            Set-Item -LiteralPath "$cle\InprocServer32" -Value ''
        }
        Annuler = {
            param($d)
            if (-not $d.Existait) { Remove-Item -LiteralPath 'HKCU:\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}' -Recurse -Force -ErrorAction SilentlyContinue }
        }
        Explorateur = $true
    }
    @{
        Id = 'CAP_NettoyageTemp'; Categorie = 'CAPET : optimisations globales'; Niveau = 'S'; Impact = 'CAPET'
        Nom = 'Vider les fichiers temporaires (%TEMP% et Windows\Temp)'
        Description = 'Supprime le contenu des deux dossiers temporaires que le tuto fait vider à la main. Les fichiers en cours d''utilisation sont simplement ignorés.'
        Risque = 'Aucun. Action ponctuelle.'
        Presets = @()
        Appliquer = {
            param($d)
            foreach ($dossier in @($env:TEMP, (Join-Path $env:SystemRoot 'Temp'))) {
                Get-ChildItem -LiteralPath $dossier -Force -ErrorAction SilentlyContinue | Remove-Item -Recurse -Force -ErrorAction SilentlyContinue
            }
        }
        Irreversible = $true
    }
    @{
        Id = 'CAP_MenuRapide'; Categorie = 'CAPET : optimisations globales'; Niveau = 'S'; Impact = 'CAPET'
        Nom = 'Menus instantanés'
        Description = 'Menus qui s''ouvrent sans délai (MenuShowDelay 8 ms au lieu de 400). La valeur HungAppTimeout de CAPET (appli « ne répond pas » après 1 s au lieu de 5) n''est plus écrite : un jeu qui charge une seconde de trop était grisé « Ne répond pas » et ses commandes figées.'
        Risque = 'Aucun.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\Control Panel\Desktop' 'MenuShowDelay' '8' 'String'
        )
    }
    @{
        Id = 'CAP_ArretRapide'; Categorie = 'CAPET : optimisations globales'; Niveau = 'A'; Impact = 'CAPET'
        Nom = 'Arrêt du PC plus rapide (ferme les applis sans attendre)'
        Description = 'À l''arrêt, Windows ferme d''office les applis au bout de 2 s (AutoEndTasks, WaitToKillAppTimeout, WaitToKillServiceTimeout) au lieu d''attendre.'
        Risque = 'Un document non enregistré (Word, Bloc-notes…) peut être fermé sans te demander : tu perds ce qui n''était pas sauvegardé.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\Control Panel\Desktop' 'AutoEndTasks' '1' 'String'
            RegVal 'HKCU:\Control Panel\Desktop' 'WaitToKillAppTimeout' '2000' 'String'
            RegVal 'HKLM:\SYSTEM\CurrentControlSet\Control' 'WaitToKillServiceTimeout' '2000' 'String'
        )
    }
    @{
        Id = 'CAP_Extensions'; Categorie = 'CAPET : optimisations globales'; Niveau = 'S'; Impact = 'CAPET'
        Nom = 'Afficher les extensions des fichiers'
        Description = 'Affiche .exe, .pdf, .jpg… dans l''explorateur. Évite de lancer un « photo.jpg.exe » par erreur.'
        Risque = 'Aucun.'
        Presets = @()
        Registre = @( RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced' 'HideFileExt' 0 )
        Explorateur = $true
    }
    @{
        Id = 'CAP_PilotesAuto'; Categorie = 'CAPET : optimisations globales'; Niveau = 'A'; Impact = 'CAPET'   # sans pilote, un nouveau matériel (Wi-Fi, carte réseau) peut ne pas marcher
        Nom = 'Ne pas chercher les pilotes automatiquement'
        Description = 'Windows ne télécharge plus de lui-même les pilotes d''un nouveau périphérique (SearchOrderConfig 0). Évite qu''il remplace ton pilote graphique par une vieille version.'
        Risque = 'Un nouveau périphérique peut demander que tu installes son pilote toi-même.'
        Presets = @()
        Registre = @( RegVal 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\DriverSearching' 'SearchOrderConfig' 0 )
    }
    @{
        Id = 'CAP_AppsArrierePlan'; Categorie = 'CAPET : optimisations globales'; Niveau = 'A'; Impact = 'CAPET'
        Nom = 'Interdire les applis modernes en arrière-plan'
        Description = 'Les applis du Store (Courrier, Météo, Xbox, Phone Link…) ne tournent plus en tâche de fond. Les programmes classiques (Discord, Steam) ne sont pas concernés.'
        Risque = 'Ces applis ne t''envoient plus de notifications quand elles sont fermées.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications' 'GlobalUserDisabled' 1
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Search' 'BackgroundAppGlobalToggle' 0
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy' 'LetAppsRunInBackground' 2
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy' 'LetAppsRunInBackground_UserInControlOfTheseApps' $null 'Supprimer'
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy' 'LetAppsRunInBackground_ForceAllowTheseApps' $null 'Supprimer'
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy' 'LetAppsRunInBackground_ForceDenyTheseApps' $null 'Supprimer'
        )
    }
    @{
        Id = 'CAP_Maintenance'; Categorie = 'CAPET : optimisations globales'; Niveau = 'A'; Impact = 'CAPET'
        Nom = 'Désactiver la maintenance automatique'
        Description = 'Windows ne lance plus sa maintenance quotidienne (diagnostics, nettoyage, optimisation des disques) pendant que le PC est allumé et inactif.'
        Risque = 'L''optimisation planifiée des SSD (TRIM) et le nettoyage automatique ne passent plus : lance « Optimiser les lecteurs » de temps en temps (onglet Outils).'
        Presets = @()
        Registre = @( RegVal 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Schedule\Maintenance' 'MaintenanceDisabled' 1 )
    }
    @{
        Id = 'CAP_GameDVR'; Categorie = 'CAPET : gaming'; Niveau = 'S'; Impact = 'CAPET'
        Nom = 'Couper Game DVR et l''enregistrement en arrière-plan'
        Description = 'Désactive l''enregistrement de jeu de la Game Bar (Game DVR), accusé de saccades. Les 4 valeurs du fichier .reg de CAPET.'
        Risque = 'Plus d''enregistrement de clips avec Win+Alt+R.'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SOFTWARE\Microsoft\PolicyManager\default\ApplicationManagement\AllowGameDVR' 'value' 0
            RegVal 'HKCU:\System\GameConfigStore' 'GameDVR_Enabled' 0
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\GameDVR' 'AllowGameDVR' 0
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\GameDVR' 'AppCaptureEnabled' 0
        )
    }
    @{
        Id = 'CAP_SourisMarkC'; Categorie = 'CAPET : gaming'; Niveau = 'A'; Impact = 'CAPET'   # courbes faites pour un affichage à 100 % : la vitesse change sur un écran à 125 ou 150 %
        PasDeDefaut = $true   # déjà fait sans Tweakium : les courbes d'avant sont inconnues, on n'y touche pas
        Nom = 'Souris sans accélération (correctif MarkC)'
        Description = 'Remplace les courbes d''accélération de Windows par des courbes linéaires (correctif MarkC) et coupe l''accélération de l''écran de connexion : 1 cm de souris = toujours la même distance à l''écran.'
        Risque = 'La souris paraît plus lente au début : règle la sensibilité dans ton logiciel de souris ou en jeu.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\Control Panel\Mouse' 'MouseSensitivity' '10' 'String'
            RegVal 'HKCU:\Control Panel\Mouse' 'SmoothMouseXCurve' ([byte[]](0,0,0,0,0,0,0,0, 0xC0,0xCC,0x0C,0,0,0,0,0, 0x80,0x99,0x19,0,0,0,0,0, 0x40,0x66,0x26,0,0,0,0,0, 0,0x33,0x33,0,0,0,0,0)) 'Binary'
            RegVal 'HKCU:\Control Panel\Mouse' 'SmoothMouseYCurve' ([byte[]](0,0,0,0,0,0,0,0, 0,0,0x38,0,0,0,0,0, 0,0,0x70,0,0,0,0,0, 0,0,0xA8,0,0,0,0,0, 0,0,0xE0,0,0,0,0,0)) 'Binary'
            RegVal 'Registry::HKEY_USERS\.DEFAULT\Control Panel\Mouse' 'MouseSpeed' '0' 'String'
            RegVal 'Registry::HKEY_USERS\.DEFAULT\Control Panel\Mouse' 'MouseThreshold1' '0' 'String'
            RegVal 'Registry::HKEY_USERS\.DEFAULT\Control Panel\Mouse' 'MouseThreshold2' '0' 'String'
        )
        Appliquer = { param($d) Update-ParametresSouris }
        Annuler = { param($d) Update-ParametresSouris }
    }
    @{
        Id = 'CAP_ProfilJeux'; Categorie = 'CAPET : gaming'; Niveau = 'S'; Impact = 'CAPET'
        Nom = 'Profil multimédia « Games » en priorité haute'
        Description = 'Donne la priorité CPU 6, GPU 8 et la catégorie « High » aux jeux dans le planificateur multimédia de Windows. CAPET le dit lui-même : probablement un placebo, mais sans danger.'
        Risque = 'Aucun.'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games' 'Affinity' 0
            RegVal 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games' 'Background Only' 'False' 'String'
            RegVal 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games' 'Clock Rate' 10000
            RegVal 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games' 'GPU Priority' 8
            RegVal 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games' 'Priority' 6
            RegVal 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games' 'Scheduling Category' 'High' 'String'
            RegVal 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games' 'SFIO Priority' 'High' 'String'
        )
    }
    @{
        Id = 'CAP_ServicesCapet'; Categorie = 'CAPET : gaming'; Niveau = 'A'; Impact = 'CAPET'
        Nom = 'Les 5 services coupés par CAPET'
        Description = 'SysMain (préchargement), DPS (diagnostics), Spooler (impression), TabletInputService (clavier tactile, emoji) et RmSvc (mode avion) passent en « Désactivé », comme le .bat du pack. Tu peux aussi les choisir un par un dans l''onglet Services.'
        Risque = 'Plus d''impression (ni d''impression PDF), plus de panneau emoji Win+., plus d''utilitaire de résolution des problèmes.'
        Presets = @()
        Services = @(
            @{ Nom = 'SysMain'; Start = 4 }, @{ Nom = 'DPS'; Start = 4 }, @{ Nom = 'Spooler'; Start = 4 },
            @{ Nom = 'TabletInputService'; Start = 4 }, @{ Nom = 'RmSvc'; Start = 4 }
        )
        Redemarrage = $true
    }
    @{
        Id = 'CAP_PerfUltimes'; Categorie = 'CAPET : gaming'; Niveau = 'S'; Impact = 'CAPET'
        Nom = 'Plan d''alimentation « Performances optimales »'
        Description = 'Ajoute le plan caché « Performances optimales » de Microsoft et l''active : le processeur ne descend plus en économie d''énergie. Annuler remet ton plan d''avant et supprime celui-ci.'
        Risque = 'Consommation un peu plus haute au repos. À ne pas faire sur un portable (CAPET le précise).'
        Presets = @()
        Appliquer = {
            param($d)
            $d.Avant = Get-PlanActif
            $sortie = (powercfg -duplicatescheme e9a42b02-d5df-448d-aa00-03f14749eb61) -join ' '
            $d.Cree = [regex]::Match($sortie, $Script:RegexGuid).Value
            if ($d.Cree) { powercfg -setactive $d.Cree | Out-Null }
        }
        Annuler = {
            param($d)
            if ($d.Avant) { powercfg -setactive $d.Avant | Out-Null }
            if ($d.Cree) { powercfg -delete $d.Cree | Out-Null }
        }
    }
    @{
        Id = 'CAP_EdgeDesinstaller'; Categorie = 'CAPET : optimisations globales'; Niveau = 'C'; Impact = 'CAPET'
        Nom = 'Désinstaller Microsoft Edge'
        Description = 'Lance le désinstalleur d''Edge avec --force-uninstall (méthode du fichier « 8- Desinstaller Microsoft Edge.txt »). WebView2 est gardé : les applis qui en ont besoin continuent de marcher.'
        Risque = 'Les liens des widgets et de certaines pages Windows ne s''ouvrent plus. Windows Update peut réinstaller Edge. Pour le remettre : onglet Logiciels, « Microsoft Edge » (winget).'
        Presets = @()
        Appliquer = {
            param($d)
            Get-Process msedge -ErrorAction SilentlyContinue | Stop-Process -Force
            New-Item -Path 'HKLM:\SOFTWARE\WOW6432Node\Microsoft\EdgeUpdateDev' -Force | Out-Null
            New-ItemProperty -Path 'HKLM:\SOFTWARE\WOW6432Node\Microsoft\EdgeUpdateDev' -Name 'AllowUninstall' -Value 1 -PropertyType DWord -Force | Out-Null
            $setup = Get-SetupEdge 'Edge'
            if (-not $setup) { Write-Journal '  Edge n''est pas installé.'; return }
            Start-Process -FilePath $setup.FullName -ArgumentList '--uninstall --system-level --verbose-logging --force-uninstall' -Wait
        }
        Irreversible = $true
    }
    @{
        Id = 'CAP_WebViewDesinstaller'; Categorie = 'CAPET : optimisations globales'; Niveau = 'C'; Impact = 'CAPET'
        Verifier = @( VerifFichier '%ProgramFiles(x86)%\Microsoft\EdgeWebView\Application' $false )
        Nom = 'Désinstaller aussi WebView2'
        Description = 'Deuxième commande du fichier de CAPET : supprime le moteur WebView2, utilisé par beaucoup de programmes pour afficher leurs fenêtres (Widgets, Teams, Outlook, certains launchers et panneaux de pilotes).'
        Risque = 'Plusieurs programmes peuvent afficher une fenêtre blanche ou refuser de démarrer. Pour le remettre : onglet Logiciels, « WebView2 » (winget Microsoft.EdgeWebView2Runtime).'
        Presets = @()
        Appliquer = {
            param($d)
            $setup = Get-SetupEdge 'EdgeWebView'
            if (-not $setup) { Write-Journal '  WebView2 n''est pas installé.'; return }
            Start-Process -FilePath $setup.FullName -ArgumentList '--uninstall --msedgewebview --system-level --verbose-logging --force-uninstall' -Wait
        }
        Irreversible = $true
    }
    @{
        Id = 'CAP_VeillePro'; Categorie = 'CAPET : optimisations globales'; Niveau = 'S'; Impact = 'CAPET'
        Nom = 'Désactiver la mise en veille prolongée (version CAPET)'
        Description = 'powercfg -h off, comme le script optionnel du pack. Annuler la réactive.'
        Risque = 'Plus de démarrage rapide ni de veille prolongée (inutiles sur un PC fixe).'
        Presets = @()
        Appliquer = { param($d) Invoke-Externe 'powercfg.exe' @('/hibernate', 'off') }
        Annuler = { param($d) Invoke-Externe 'powercfg.exe' @('/hibernate', 'on') }
    }

    # ----- ThisIsWin11 (dans le pack) ---------------------------------------
    @{
        Id = 'CAP_TIW_ModeSombre'; Categorie = 'CAPET : ThisIsWin11'; Niveau = 'S'; Impact = 'CAPET'
        Nom = 'Mode sombre pour Windows et les applis'
        Description = 'Passe Windows et les applis en thème sombre (profils « gaming » et « dark mode » de ThisIsWin11).'
        Risque = 'Aucun.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize' 'AppsUseLightTheme' 0
            RegVal 'HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize' 'SystemUsesLightTheme' 0
        )
    }
    @{
        Id = 'CAP_TIW_Transparence'; Categorie = 'CAPET : ThisIsWin11'; Niveau = 'S'; Impact = 'CAPET'
        Nom = 'Couper les effets de transparence (acrylique)'
        Description = 'Barre des tâches, menu Démarrer et fenêtres opaques. Un tout petit peu moins de travail pour le GPU sur le bureau.'
        Risque = 'Aucun, c''est esthétique.'
        Presets = @()
        Registre = @( RegVal 'HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize' 'EnableTransparency' 0 )
    }
    @{
        Id = 'CAP_TIW_EffetsVisuels'; Categorie = 'CAPET : ThisIsWin11'; Niveau = 'S'; Impact = 'CAPET'
        Nom = 'Effets visuels : meilleures performances'
        Description = 'Équivaut à cocher « Ajuster afin d''obtenir les meilleures performances » dans Options de performances (le raccourci « 9- Desactiver effets visuels » du tuto). Animations, ombres et fondus coupés.'
        Risque = 'Windows paraît plus « brut ». Le lissage des polices est gardé.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects' 'VisualFXSetting' 2
            RegVal 'HKCU:\Control Panel\Desktop\WindowMetrics' 'MinAnimate' '0' 'String'
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced' 'TaskbarAnimations' 0
            RegVal 'HKCU:\Software\Microsoft\Windows\DWM' 'EnableAeroPeek' 0
        )
        Explorateur = $true
    }
    @{
        Id = 'CAP_TIW_SnapAssist'; Categorie = 'CAPET : ThisIsWin11'; Niveau = 'S'; Impact = 'CAPET'
        Nom = 'Couper l''assistant d''ancrage (Snap Assist)'
        Description = 'Quand tu colles une fenêtre sur un bord, Windows ne te propose plus de choisir la fenêtre d''à côté.'
        Risque = 'Aucun, l''ancrage lui-même marche toujours.'
        Presets = @()
        Registre = @( RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced' 'SnapAssist' 0 )
    }
    @{
        Id = 'CAP_TIW_BarreGauche'; Categorie = 'CAPET : ThisIsWin11'; Niveau = 'S'; Impact = 'CAPET'
        Nom = 'Barre des tâches alignée à gauche'
        Description = 'Bouton Démarrer et icônes à gauche, comme sous Windows 10.'
        Risque = 'Aucun.'
        Presets = @()
        Registre = @( RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced' 'TaskbarAl' 0 )
    }
    @{
        Id = 'CAP_TIW_BoutonsBarre'; Categorie = 'CAPET : ThisIsWin11'; Niveau = 'S'; Impact = 'CAPET'
        Nom = 'Masquer Recherche, Vue des tâches et Chat de la barre des tâches'
        Description = 'Enlève les trois boutons du profil « OOBE » de ThisIsWin11. Win+S et Win+Tab marchent toujours.'
        Risque = 'Aucun.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Search' 'SearchboxTaskbarMode' 0
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced' 'ShowTaskViewButton' 0
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced' 'TaskbarMn' 0
        )
    }
    @{
        Id = 'CAP_TIW_Astuces'; Categorie = 'CAPET : ThisIsWin11'; Niveau = 'S'; Impact = 'CAPET'
        Nom = 'Couper astuces, suggestions et installations automatiques d''applis'
        Description = 'Plus de « conseils » Windows, d''expériences personnalisées ni d''applis sponsorisées installées toutes seules (Candy Crush & co).'
        Risque = 'Aucun.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager' 'SubscribedContent-338389Enabled' 0
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager' 'SilentInstalledAppsEnabled' 0
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager' 'ContentDeliveryAllowed' 0
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager' 'PreInstalledAppsEnabled' 0
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager' 'OemPreInstalledAppsEnabled' 0
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Privacy' 'TailoredExperiencesWithDiagnosticDataEnabled' 0
        )
    }
    @{
        Id = 'CAP_TIW_PowerThrottling'; Categorie = 'CAPET : ThisIsWin11'; Niveau = 'A'; Impact = 'CAPET'
        Nom = 'Couper la limitation de puissance (Power Throttling)'
        Description = 'Windows ne bride plus les programmes en arrière-plan pour économiser de l''énergie. Aucun gain mesuré en jeu : le jeu au premier plan n''est jamais bridé, et OBS se retire lui-même de ce bridage. Sur un processeur à deux sortes de cœurs (Intel 12e génération et plus), les tâches de fond ne sont plus envoyées sur les petits cœurs. Dans aucun profil.'
        Risque = 'Consommation plus haute. Sur un processeur Intel récent, les tâches de fond peuvent prendre les grands cœurs dont le jeu a besoin. Sur un portable, la batterie dure moins.'
        Presets = @()
        Registre = @( RegVal 'HKLM:\SYSTEM\CurrentControlSet\Control\Power\PowerThrottling' 'PowerThrottlingOff' 1 )
        Redemarrage = $true
    }
    @{
        Id = 'CAP_TIW_Telemetrie'; Categorie = 'CAPET : ThisIsWin11'; Niveau = 'S'; Impact = 'CAPET'
        Nom = 'Données de diagnostic au minimum'
        Description = 'Stratégie « AllowTelemetry = 0 » : Windows envoie le minimum possible à Microsoft (niveau Sécurité sur Enterprise/LTSC).'
        Risque = 'Aucun.'
        Presets = @()
        Registre = @( RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\DataCollection' 'AllowTelemetry' 0 )
    }
    @{
        Id = 'CAP_TIW_OneDrive'; Categorie = 'CAPET : ThisIsWin11'; Niveau = 'A'; Impact = 'CAPET'
        Nom = 'Supprimer OneDrive'
        Description = 'Désinstalle OneDrive, le bloque par stratégie et l''enlève du volet de l''explorateur (script « Remove OneDrive » de ThisIsWin11, réécrit sans supprimer tes fichiers).'
        Risque = 'Plus de synchronisation OneDrive. Annuler enlève le blocage, mais il faut réinstaller OneDrive (onglet Logiciels, winget Microsoft.OneDrive). Tes fichiers déjà synchronisés restent dans ton dossier.'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\OneDrive' 'DisableFileSyncNGSC' 1
            RegVal 'HKCU:\Software\Classes\CLSID\{018D5C66-4533-4307-9B53-224DE2ED1FE6}' 'System.IsPinnedToNameSpaceTree' 0
        )
        Appliquer = {
            param($d)
            Get-Process OneDrive -ErrorAction SilentlyContinue | Stop-Process -Force
            $setups = @("$env:SystemRoot\System32\OneDriveSetup.exe", "$env:SystemRoot\SysWOW64\OneDriveSetup.exe") +
                      @(Get-ChildItem "$env:LOCALAPPDATA\Microsoft\OneDrive\*\OneDriveSetup.exe" -ErrorAction SilentlyContinue | ForEach-Object { $_.FullName })
            foreach ($s in $setups) { if (Test-Path -LiteralPath $s) { Start-Process -FilePath $s -ArgumentList '/uninstall' -Wait; break } }
            Get-ScheduledTask -TaskPath '\' -TaskName 'OneDrive*' -ErrorAction SilentlyContinue | Unregister-ScheduledTask -Confirm:$false
        }
        Explorateur = $true
    }
    @{
        Id = 'CAP_TIW_ChromeRapport'; Categorie = 'CAPET : ThisIsWin11'; Niveau = 'S'; Impact = 'CAPET'
        Nom = 'Chrome : bloquer l''outil de rapport (software_reporter_tool)'
        Description = 'Empêche software_reporter_tool.exe de Chrome de scanner ton PC (gros usage CPU par moments) et coupe les statistiques de Chrome.'
        Risque = 'Chrome ne propose plus son « nettoyage de l''ordinateur ».'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SOFTWARE\Policies\Google\Chrome' 'ChromeCleanupEnabled' '0' 'String'
            RegVal 'HKLM:\SOFTWARE\Policies\Google\Chrome' 'ChromeCleanupReportingEnabled' '0' 'String'
            RegVal 'HKLM:\SOFTWARE\Policies\Google\Chrome' 'MetricsReportingEnabled' '0' 'String'
            RegVal 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\software_reporter_tool.exe' 'Debugger' '%windir%\System32\taskkill.exe' 'String'
        )
    }
    @{
        Id = 'CAP_TIW_FirefoxTelemetrie'; Categorie = 'CAPET : ThisIsWin11'; Niveau = 'S'; Impact = 'CAPET'
        Nom = 'Firefox : couper la télémétrie et l''agent de navigateur par défaut'
        Description = 'Stratégies officielles de Firefox : plus de télémétrie, plus d''agent qui envoie chaque jour ton navigateur par défaut.'
        Risque = 'Aucun.'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SOFTWARE\Policies\Mozilla\Firefox' 'DisableTelemetry' 1
            RegVal 'HKLM:\SOFTWARE\Policies\Mozilla\Firefox' 'DisableDefaultBrowserAgent' 1
        )
    }
    @{
        Id = 'CAP_TIW_MediaPlayer'; Categorie = 'CAPET : ThisIsWin11'; Niveau = 'S'; Impact = 'CAPET'
        Nom = 'Lecteur Windows Media : couper le suivi et les infos en ligne'
        Description = 'Plus de suivi d''utilisation ni de récupération des infos d''albums et de CD sur Internet.'
        Risque = 'Pas de pochettes d''album téléchargées automatiquement.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\SOFTWARE\Microsoft\MediaPlayer\Preferences' 'UsageTracking' 0
            RegVal 'HKCU:\Software\Policies\Microsoft\WindowsMediaPlayer' 'PreventCDDVDMetadataRetrieval' 1
            RegVal 'HKCU:\Software\Policies\Microsoft\WindowsMediaPlayer' 'PreventMusicFileMetadataRetrieval' 1
            RegVal 'HKCU:\Software\Policies\Microsoft\WindowsMediaPlayer' 'PreventRadioPresetsRetrieval' 1
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\WMDRM' 'DisableOnline' 1
        )
    }
    @{
        Id = 'CAP_TIW_Office'; Categorie = 'CAPET : ThisIsWin11'; Niveau = 'S'; Impact = 'CAPET'
        Nom = 'Office : couper la télémétrie'
        Description = 'Désactive la journalisation et l''envoi de télémétrie d''Office 2013 à 365, et ses deux tâches planifiées.'
        Risque = 'Aucun.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\SOFTWARE\Policies\Microsoft\Office\15.0\osm' 'Enablelogging' 0
            RegVal 'HKCU:\SOFTWARE\Policies\Microsoft\Office\15.0\osm' 'EnableUpload' 0
            RegVal 'HKCU:\SOFTWARE\Policies\Microsoft\Office\16.0\osm' 'Enablelogging' 0
            RegVal 'HKCU:\SOFTWARE\Policies\Microsoft\Office\16.0\osm' 'EnableUpload' 0
        )
        Appliquer = { param($d) $d.Taches = @(); Set-TachesPlanifiees @('OfficeTelemetryAgentFallBack2016', 'OfficeTelemetryAgentLogOn2016') $false $d }
        Annuler = { param($d) Set-TachesPlanifiees @($d.Taches) $true $d }
    }
    @{
        Id = 'CAP_TIW_MisesAJourTiers'; Categorie = 'CAPET : ThisIsWin11'; Niveau = 'A'; Impact = 'CAPET'
        Nom = 'Couper les mises à jour automatiques de Google, Dropbox et CCleaner'
        Description = 'Désactive leurs tâches planifiées de mise à jour et le suivi de CCleaner. Les programmes marchent toujours.'
        Risque = 'Chrome et Dropbox ne se mettent plus à jour seuls : pense à « Tout mettre à jour » dans l''onglet Logiciels de temps en temps (failles de sécurité du navigateur).'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\Software\Piriform\CCleaner' 'Monitoring' '0' 'String'
            RegVal 'HKCU:\Software\Piriform\CCleaner' 'HelpImproveCCleaner' '0' 'String'
            RegVal 'HKCU:\Software\Piriform\CCleaner' 'SystemMonitoring' '0' 'String'
            RegVal 'HKCU:\Software\Piriform\CCleaner' 'UpdateAuto' '0' 'String'
            RegVal 'HKCU:\Software\Piriform\CCleaner' 'UpdateCheck' '0' 'String'
            RegVal 'HKCU:\Software\Piriform\CCleaner' 'CheckTrialOffer' '0' 'String'
        )
        Appliquer = {
            param($d)
            $d.Taches = @()
            Set-TachesPlanifiees @('CCleaner Update', 'DropboxUpdateTaskMachineCore', 'DropboxUpdateTaskMachineUA', 'GoogleUpdateTaskMachineCore', 'GoogleUpdateTaskMachineUA') $false $d
        }
        Annuler = { param($d) Set-TachesPlanifiees @($d.Taches) $true $d }
    }
    @{
        Id = 'CAP_TIW_PareFeuTelemetrie'; Categorie = 'CAPET : ThisIsWin11'; Niveau = 'A'; Impact = 'CAPET'
        Nom = 'Bloquer les serveurs de télémétrie Microsoft au pare-feu'
        Description = 'Crée une règle de pare-feu sortante qui bloque les 166 adresses IP de télémétrie de la liste WindowsSpyBlocker fournie avec ThisIsWin11.'
        Risque = 'La liste date de 2021 : certaines adresses ont pu être réattribuées à d''autres services Microsoft (Store, Xbox, OneDrive). Si quelque chose ne se connecte plus, annule ce réglage.'
        Presets = @()
        Appliquer = {
            param($d)
            Remove-NetFirewallRule -DisplayName 'Tweakium - Télémétrie (CAPET)' -ErrorAction SilentlyContinue
            New-NetFirewallRule -DisplayName 'Tweakium - Télémétrie (CAPET)' -Direction Outbound -Action Block -RemoteAddress $Script:IpTelemetrie -Profile Any | Out-Null
        }
        Annuler = { param($d) Remove-NetFirewallRule -DisplayName 'Tweakium - Télémétrie (CAPET)' -ErrorAction SilentlyContinue }
    }
    @{
        Id = 'CAP_TIW_Boot10X'; Categorie = 'CAPET : ThisIsWin11'; Niveau = 'S'; Impact = 'CAPET'
        Nom = 'Animation de démarrage de Windows 10X'
        Description = 'Plugin ThisIsWin11 : remplace le cercle de démarrage par l''animation de Windows 10X.'
        Risque = 'Aucun, c''est esthétique. Peut ne plus avoir d''effet sur les versions récentes.'
        Presets = @()
        Registre = @( RegVal 'HKLM:\SYSTEM\CurrentControlSet\Control\BootControl' 'BootProgressAnimation' 1 )
        Redemarrage = $true
    }
    @{
        Id = 'CAP_TIW_TPM'; Categorie = 'CAPET : ThisIsWin11'; Niveau = 'A'; Impact = 'CAPET'
        Nom = 'Ignorer la vérification TPM 2.0, RAM et Secure Boot'
        Description = 'Plugin ThisIsWin11 : écrit les clés LabConfig que l''installateur de Windows 11 lit, pour installer ou mettre à niveau sur un PC « non compatible » : processeur trop ancien (Intel avant la 8e génération, AMD avant les Ryzen 2000), pas de TPM 2.0 ou pas de démarrage sécurisé.'
        Risque = 'Ne change rien au Windows en cours. Sert uniquement au prochain lancement de l''installateur.'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SYSTEM\Setup\LabConfig' 'BypassTPMCheck' 1
            RegVal 'HKLM:\SYSTEM\Setup\LabConfig' 'BypassRAMCheck' 1
            RegVal 'HKLM:\SYSTEM\Setup\LabConfig' 'BypassSecureBootCheck' 1
        )
    }
)

# Applis du « my-bloatware-list » de ThisIsWin11 qui ne sont pas déjà dans l'onglet WinUtil.
$appxCapet = @(
    ,@('Microsoft.549981C3F5F10', 'Cortana', 'A', 'L''assistant Cortana (abandonné par Microsoft).')
    ,@('Microsoft.Getstarted', 'Astuces (Get Started)', 'A', 'L''appli « Prise en main » de Windows.')
    ,@('Microsoft.People', 'Contacts (People)', 'A', 'Carnet d''adresses de Windows.')
    ,@('Microsoft.WindowsMaps', 'Cartes', 'A', 'L''appli Cartes de Windows.')
    ,@('microsoft.windowscommunicationsapps', 'Courrier et Calendrier', 'A', 'Les anciennes applis Courrier et Calendrier.')
    ,@('Microsoft.Windows.CallingShellApp', 'Appels (Phone Link)', 'A', 'Interface d''appel téléphonique liée à Phone Link.')
    ,@('MicrosoftTeams', 'Teams (ancienne version)', 'A', 'Teams personnel de Windows 11 21H2.')
    ,@('Microsoft.HEIFImageExtension', 'Extension d''images HEIF', 'C', 'Permet d''ouvrir les photos .heic des iPhone. Sans elle, ces photos ne s''ouvrent plus.')
    ,@('Microsoft.VP9VideoExtensions', 'Extension vidéo VP9', 'C', 'Décodage VP9 (YouTube dans certaines applis, vidéos .webm).')
    ,@('Microsoft.WebMediaExtensions', 'Extensions multimédias web', 'C', 'Formats Ogg/Vorbis/Theora dans les applis Windows.')
    ,@('Microsoft.WebpImageExtension', 'Extension d''images WebP', 'C', 'Aperçu et ouverture des images .webp.')
    ,@('Microsoft.UI.Xaml.2.4', 'Bibliothèque UI.Xaml 2.4', 'C', 'Bibliothèque partagée dont dépendent d''autres applis. La supprimer peut empêcher des applis de démarrer.')
    ,@('Microsoft.UI.Xaml.2.7', 'Bibliothèque UI.Xaml 2.7', 'C', 'Bibliothèque partagée dont dépendent d''autres applis (dont le Terminal et winget). La supprimer peut casser winget.')
    ,@('MicrosoftWindows.Client.CBS', 'Client CBS (shell Windows 11)', 'C', 'Composant du menu Démarrer, de la recherche et des notifications de Windows 11. Le supprimer peut casser le menu Démarrer.')
    ,@('MicrosoftWindows.UndockedDevKit', 'UndockedDevKit (shell)', 'C', 'Composant du shell de Windows 11 (paramètres rapides, menu Démarrer).')
    ,@('NcsiUwpApp', 'Indicateur de connexion réseau', 'C', 'Fenêtre de connexion aux portails Wi-Fi (hôtels, gares) et détection d''Internet.')
)
foreach ($a in $appxCapet) {
    $Script:CatalogueCapet += @{
        Id = 'CAP_Appx_' + ($a[0] -replace '[^\w]', '_'); Categorie = 'CAPET : supprimer des applis'; Niveau = $a[2]; Impact = 'CAPET'
        Nom = "Supprimer : $($a[1])"
        Description = "$($a[3]) Liste « my-bloatware-list » de ThisIsWin11 ($($a[0]))."
        Risque = 'Pas d''annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée.'
        Presets = @()
        Appx = $a[0]
        Irreversible = $true
    }
}

# Actions ponctuelles du pack (onglet Outils).
$Script:ActionsCapet = @(
    @{ Nom = 'Nettoyage de disque complet (ThisIsWin11)'; Niveau = 'S'; Info = 'Lance le nettoyage de disque classique sur toutes les catégories sauf la Corbeille, le dossier Téléchargements et l''ancienne installation de Windows.'; Console = $true
       Code = @'
$base = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\VolumeCaches'
Get-ChildItem $base | Where-Object { $_.PSChildName -notin 'Recycle Bin', 'Previous Installations', 'DownloadsFolder' } | ForEach-Object { New-ItemProperty -Path $_.PSPath -Name StateFlags0099 -Value 2 -PropertyType DWord -Force | Out-Null }
Start-Process "$env:SystemRoot\System32\cleanmgr.exe" -ArgumentList '/sagerun:99' -Wait
Get-ChildItem $base | ForEach-Object { Remove-ItemProperty -Path $_.PSPath -Name StateFlags0099 -ErrorAction SilentlyContinue }
Write-Host 'Terminé.' -ForegroundColor Green
'@ }
    @{ Nom = 'Choisir des applis Windows à supprimer (ThisIsWin11)'; Niveau = 'A'; Info = 'Ouvre la liste de toutes les applis modernes installées : sélectionne (Ctrl+clic) celles à supprimer puis OK. Sans annulation.'; Console = $true
       Code = 'Get-AppxPackage -AllUsers | Select-Object Name, Version, PackageFullName | Out-GridView -Title "Applis à supprimer (Ctrl+clic, puis OK)" -PassThru | ForEach-Object { Write-Host "Suppression de $($_.Name)"; Remove-AppxPackage -Package $_.PackageFullName -AllUsers }' }
    @{ Nom = 'Réinstaller toutes les applis intégrées (ThisIsWin11)'; Niveau = 'S'; Info = 'Réenregistre toutes les applis modernes encore présentes sur le disque. Utile si le menu Démarrer ou une appli intégrée est cassé.'; Console = $true
       Code = 'Get-AppxPackage -AllUsers | ForEach-Object { Add-AppxPackage -Register "$($_.InstallLocation)\AppxManifest.xml" -DisableDevelopmentMode -ErrorAction SilentlyContinue }; Write-Host "Terminé. Redémarre le PC." -ForegroundColor Green' }
    @{ Nom = 'Mettre à jour les applis du Store (ThisIsWin11)'; Niveau = 'S'; Info = 'Demande à Windows de rechercher les mises à jour des applis du Store.'; Console = $true
       Code = '(Get-CimInstance -Namespace "root\cimv2\mdm\dmmap" -ClassName "MDM_EnterpriseModernAppManagement_AppManagement01" | Invoke-CimMethod -MethodName UpdateScanMethod) | Out-Null; Write-Host "Recherche lancée." -ForegroundColor Green' }
)

# Outils tiers du pack : site officiel uniquement (les .exe du zip ne sont pas utilisés).
$Script:OutilsCapet = @(
    @{ Nom = 'ISLC (Wagnardsoft)'; Info = 'Intelligent Standby List Cleaner : vide la mémoire « en attente » pour éviter des saccades (Tuto 3).'; Url = 'https://www.wagnardsoft.com/' }
    @{ Nom = 'MSI Utility v3'; Info = 'Passe les périphériques en mode MSI (Tuto 3). Pas de site officiel : fil d''origine sur le forum Guru3D. Ultimate le fait aussi (onglet Ultimate > Mode MSI du GPU).'; Url = 'https://forums.guru3d.com/threads/windows-line-based-vs-message-signaled-based-interrupts-msi-tool.378044/' }
    @{ Nom = 'Windows Update Blocker (Sordum)'; Info = 'Bloque Windows Update en un clic (option du Tuto 2). L''onglet WinUtil propose aussi la désactivation, avec annulation.'; Url = 'https://www.sordum.org/9470/windows-update-blocker-v1-8/' }
    @{ Nom = 'ThisIsWin11 (Builtbybel)'; Info = 'L''outil fourni dans le pack. Tous ses réglages sont déjà dans Tweakium, rangés par thème.'; Url = 'https://github.com/builtbybel/ThisIsWin11' }
    @{ Nom = 'ZoomIt (Microsoft)'; Info = 'Zoom et annotations à l''écran.'; Url = 'https://learn.microsoft.com/fr-fr/sysinternals/downloads/zoomit' }
    @{ Nom = 'EyeSaver'; Info = 'Rappels de pause pour les yeux (option du Tuto 2). Le filtre de lumière bleue intégré de Windows fait aussi l''affaire.'; Url = 'https://eyesaver.net/' }
    @{ Nom = 'Drag and Drop To Taskbar Fix'; Info = 'Rend le glisser-déposer de fichiers sur la barre des tâches (utile sur les anciennes versions de Windows 11).'; Url = 'https://github.com/HerMajestyDrMona/Windows11DragAndDropToTaskbarFix' }
    @{ Nom = 'Chaîne YouTube de CAPET'; Info = 'Les tutos vidéo qui accompagnent le pack.'; Url = 'https://www.youtube.com/user/capetlevrai' }
)

# Raccourcis Windows du pack.
$Script:PanneauxCapet = @(
    @{ Nom = 'Activation de Windows'; Cmd = 'ms-settings:activation' }
    @{ Nom = 'Écran (fréquence 144 Hz)'; Cmd = 'ms-settings:display' }
    @{ Nom = 'Graphiques avancés (HAGS)'; Cmd = 'ms-settings:display-advancedgraphics' }
    @{ Nom = 'Paramètres du son'; Cmd = 'ms-settings:sound' }
    @{ Nom = 'Windows Update'; Cmd = 'ms-settings:windowsupdate' }
    @{ Nom = 'Options de performances'; Cmd = 'SystemPropertiesPerformance.exe' }
    @{ Nom = 'Panneau de configuration Nvidia'; Cmd = 'shell:AppsFolder\NVIDIACorp.NVIDIAControlPanel_56jybvy8sckqj!NVIDIACorp.NVIDIAControlPanel' }
)
