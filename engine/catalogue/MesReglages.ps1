# Mes réglages : la sélection triée pour le PC de l'auteur (réécrite à partir de WinUtil et d'Ultimate, MIT).
$SUB_USB   = '2a737441-1930-4402-8d77-b2bebba308a3'
$USB_SS    = '48e6b7a6-50f5-4782-a5d4-53bb8f07e226'
$SUB_PCIE  = '501a4d13-42af-4429-9fd1-a8218c268e20'
$PCIE_ASPM = 'ee12f906-d277-404b-b6da-e5fa1a576df5'

$Script:Tweaks = @(

    # ----- Essentiel ---------------------------------------------------------
    @{
        Id = 'FinDeTache'; Categorie = 'Essentiel'; Impact = 'Confort'
        Nom = 'Fin de tâche au clic droit sur la barre des tâches'
        Description = "Ajoute « Fin de tâche » quand tu fais un clic droit sur une appli dans la barre des tâches. Très pratique quand un jeu plante et ne veut plus se fermer, sans ouvrir le Gestionnaire des tâches."
        Risque = 'Aucun.'
        Presets = @('Recommande', 'Agressif')
        Registre = @( RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarDeveloperSettings' 'TaskbarEndTask' 1 )
    }
    @{
        Id = 'Hibernation'; Categorie = 'Essentiel'; Impact = 'Confort'
        # Déjà fait si la veille prolongée est coupée (par Windows, powercfg ou un autre outil), même sans trace de Tweakium.
        Verifier = @( VerifOu (RegVal 'HKLM:\SYSTEM\CurrentControlSet\Control\Power' 'HibernateEnabled' 0) (VerifFichier '%SystemDrive%\hiberfil.sys' $false) )
        Nom = 'Désactiver la mise en veille prolongée (et le démarrage rapide)'
        Description = "Sur un PC fixe, la veille prolongée ne sert à rien et réserve un fichier de la taille d'une bonne partie de ta RAM (hiberfil.sys) sur le disque. La couper désactive aussi le « démarrage rapide » : chaque arrêt devient un vrai arrêt, ce qui évite des pilotes dans un état bizarre au démarrage suivant (utile quand on chasse des freezes)."
        Risque = 'Le démarrage prend quelques secondes de plus.'
        Presets = @('Recommande', 'Agressif')
        Appliquer = {
            param($d)
            $v = (Get-ItemProperty -LiteralPath 'HKLM:\SYSTEM\CurrentControlSet\Control\Power' -Name HibernateEnabled -ErrorAction SilentlyContinue).HibernateEnabled
            $d.EtaitActive = ($v -eq 1)
            Invoke-Externe 'powercfg.exe' @('/hibernate', 'off')
        }
        Annuler = { param($d) if ($d.EtaitActive) { Invoke-Externe 'powercfg.exe' @('/hibernate', 'on') } }
    }
    @{
        Id = 'WPBT'; Categorie = 'Essentiel'; Impact = 'Propreté (0 FPS)'
        Nom = 'Bloquer les logiciels injectés par la carte mère (WPBT)'
        Description = "Le WPBT permet au firmware de la carte mère de faire installer un programme par Windows à chaque démarrage (utilitaires constructeur, antivol...). Le bloquer garde ton Windows propre après la réinstallation. Les pilotes normaux ne sont pas concernés."
        Risque = 'Aucun sur un PC monté soi-même.'
        Presets = @('Recommande', 'Agressif')
        Registre = @( RegVal 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager' 'DisableWpbtExecution' 1 )
    }
    @{
        Id = 'AppsCompagnons'; Categorie = 'Essentiel'; Impact = 'Propreté (0 FPS)'
        Nom = 'Pas d''applis installées toutes seules avec les périphériques'
        Description = "Empêche Windows de télécharger des applis « compagnons » et des infos marketing quand tu branches une souris, un casque ou un écran. Les pilotes, eux, continuent de s'installer."
        Risque = 'Aucun.'
        Presets = @('Recommande', 'Agressif')
        Registre = @( RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\Device Metadata' 'PreventDeviceMetadataFromNetwork' 1 )
    }
    @{
        Id = 'EcranBleuDetaille'; Categorie = 'Essentiel'; Impact = 'Confort'
        Nom = 'Écran bleu détaillé'
        Description = "Si Windows plante, l'écran bleu affiche les codes techniques au lieu du smiley triste. Utile pour trouver la cause d'un plantage (pilote, RAM...)."
        Risque = 'Aucun.'
        Presets = @('Recommande', 'Agressif')
        Registre = @(
            RegVal 'HKLM:\SYSTEM\CurrentControlSet\Control\CrashControl' 'DisplayParameters' 1
            RegVal 'HKLM:\SYSTEM\CurrentControlSet\Control\CrashControl' 'DisableEmoticon' 1
        )
        Redemarrage = $true
    }

    # ----- Jeu et performances ----------------------------------------------
    @{
        Id = 'ModeJeu'; Categorie = 'Jeu et performances'; Impact = 'Petit gain'
        Nom = 'Mode Jeu activé'
        Description = "Le Mode Jeu donne la priorité au jeu au premier plan et empêche Windows Update d'installer des pilotes ou de redémarrer pendant que tu joues. Il est normalement activé par défaut : ceci s'assure qu'il l'est bien."
        Risque = 'Aucun.'
        Presets = @('Recommande', 'Agressif')
        Registre = @(
            RegVal 'HKCU:\Software\Microsoft\GameBar' 'AllowAutoGameMode' 1
            RegVal 'HKCU:\Software\Microsoft\GameBar' 'AutoGameModeEnabled' 1
        )
    }
    @{
        Id = 'GameDVR'; Categorie = 'Jeu et performances'; Impact = 'Petit gain'
        Nom = 'Désactiver l''enregistrement en arrière-plan (Game DVR)'
        Description = "Coupe la capture vidéo en tâche de fond de Windows, aussi par stratégie (une mise à jour ne peut pas la remettre). Ça n'empêche pas ShadowPlay de Nvidia, OBS, etc."
        Risque = 'La Game Bar n''enregistre plus tes parties (Win+Alt+G, Win+Alt+R).'
        Presets = @('Recommande', 'Agressif')
        Registre = @(
            RegVal 'HKCU:\System\GameConfigStore' 'GameDVR_Enabled' 0
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\GameDVR' 'AppCaptureEnabled' 0
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\GameDVR' 'AllowGameDVR' 0
        )
    }
    @{
        Id = 'MPO'; Categorie = 'Jeu et performances'; Impact = 'Correctif'; Niveau = 'A'   # corrige un problème précis : jamais par « Activer les réglages sans risque »
        Nom = 'Désactiver le Multiplane Overlay (MPO)'
        Description = "Le MPO est une fonction d'affichage qui provoque, chez beaucoup d'utilisateurs Nvidia avec 2 écrans, des écrans noirs, du scintillement et des Alt+Tab lents. C'est le correctif le plus connu de ces soucis. Version « compatibilité » (OverlayTestMode = 5), la même que la case de WinUtil, qui ne touche qu'au MPO."
        Risque = 'Un peu plus de latence en fenêtré sans bordure. Sans effet sur certains Windows 11 récents.'
        Presets = @()   # pas d'office : sans écran noir ni scintillement, garder le MPO donne un peu moins de latence
        Registre = @( RegVal 'HKLM:\SOFTWARE\Microsoft\Windows\Dwm' 'OverlayTestMode' 5 )
        Redemarrage = $true
    }
    @{
        Id = 'PlanUltime'; Categorie = 'Jeu et performances'; Impact = 'Petit gain'
        Verifier = @( VerifPlan 'e9a42b02-d5df-448d-aa00-03f14749eb61' )   # plan actif = Performances ultimes, ou une copie (autre outil, Ultimate…)
        Nom = 'Plan d''alimentation « Performances ultimes »'
        Description = "Crée et active le plan caché « Performances ultimes » de Microsoft : le processeur réagit plus vite et les économies d'énergie sont réduites. Effet surtout sur les 1 % low (moins de micro-saccades), pas sur les FPS moyens. Plus propre que le plan d'Ultimate, qui bloque le CPU à 100 % en permanence."
        Risque = 'Consommation au repos un peu plus élevée.'
        Presets = @('Agressif')   # pas dans Recommandé : consomme plus pour un gain faible ; Gamer, Stream et Minimal le gardent
        Appliquer = {
            param($d)
            $d.AncienPlan = Get-PlanActif
            $sortie = (powercfg /duplicatescheme e9a42b02-d5df-448d-aa00-03f14749eb61) -join ' '
            $nouveau = [regex]::Match($sortie, $Script:RegexGuid).Value
            if (-not $nouveau) { throw 'Impossible de créer le plan Performances ultimes.' }
            $d.NouveauPlan = $nouveau
            Invoke-Externe 'powercfg.exe' @('/changename', $nouveau, 'Performances ultimes (Tweakium)')
            Invoke-Externe 'powercfg.exe' @('/setactive', $nouveau)
        }
        Annuler = {
            param($d)
            if ($d.AncienPlan)  { Invoke-Externe 'powercfg.exe' @('/setactive', $d.AncienPlan) }
            if ($d.NouveauPlan) { & powercfg.exe /delete $d.NouveauPlan | Out-Null }
        }
    }
    @{
        Id = 'EconomiesUSB'; Categorie = 'Jeu et performances'; Impact = 'Petit gain'
        Verifier = @(
            VerifAlim $SUB_USB $USB_SS 0
            VerifAlim $SUB_PCIE $PCIE_ASPM 0
        )
        Nom = 'Couper les économies d''énergie USB et PCI Express'
        Description = "Empêche Windows de mettre en veille les ports USB (souris, clavier, casque) et de réduire l'alimentation du lien PCI Express (carte graphique, SSD NVMe). Évite de petites latences et des micro-coupures USB. Réglé sur le plan d'alimentation actif et sur chaque périphérique USB/HID branché. Applique-le après le plan « Performances ultimes »."
        Risque = 'Quelques watts de plus au repos. Le réveil par souris/clavier n''est pas touché.'
        Presets = @('Agressif')   # pas dans Recommandé : utile contre des coupures USB, pas pour tout le monde ; Gamer, Stream et Minimal le gardent
        RegistreDynamique = {
            foreach ($bus in 'USB', 'HID') {
                Get-ChildItem -LiteralPath "HKLM:\SYSTEM\CurrentControlSet\Enum\$bus" -Recurse -ErrorAction SilentlyContinue |
                    Where-Object { $_.PSChildName -eq 'Device Parameters' } |
                    ForEach-Object {
                        RegVal "Registry::$($_.Name)" 'EnhancedPowerManagementEnabled' 0
                        RegVal "Registry::$($_.Name)" 'SelectiveSuspendOn' 0
                    }
            }
        }
        Appliquer = {
            param($d)
            $plan = Get-PlanActif
            $d.Plan = $plan
            $d.Usb  = Get-ValeurAlimentation $plan $SUB_USB $USB_SS
            $d.Pcie = Get-ValeurAlimentation $plan $SUB_PCIE $PCIE_ASPM
            Invoke-Externe 'powercfg.exe' @('/setacvalueindex', $plan, $SUB_USB, $USB_SS, '0')
            Invoke-Externe 'powercfg.exe' @('/setacvalueindex', $plan, $SUB_PCIE, $PCIE_ASPM, '0')
            Invoke-Externe 'powercfg.exe' @('/setactive', $plan)
        }
        Annuler = {
            param($d)
            if ($d.Plan) {
                if ($null -ne $d.Usb)  { & powercfg.exe /setacvalueindex $d.Plan $SUB_USB $USB_SS ([string]$d.Usb) | Out-Null }
                if ($null -ne $d.Pcie) { & powercfg.exe /setacvalueindex $d.Plan $SUB_PCIE $PCIE_ASPM ([string]$d.Pcie) | Out-Null }
                & powercfg.exe /setactive (Get-PlanActif) | Out-Null
            }
        }
        Redemarrage = $true
    }
    @{
        Id = 'AccelSouris'; Categorie = 'Jeu et performances'; Impact = 'Confort'
        # Windows (case « Améliorer la précision du pointeur » décochée) écrit 0, 0 et 0 ; d'autres outils seulement MouseSpeed = 0.
        # C'est MouseSpeed = 0 qui coupe l'accélération. Lue aussi en direct : un logiciel de souris peut la couper sans le registre.
        Verifier = @( VerifOu (RegVal 'HKCU:\Control Panel\Mouse' 'MouseSpeed' '0' 'String') (VerifSouris) )
        # Remis comme Windows de base (interrupteur éteint sans trace de Tweakium) : les valeurs de Windows, pas une suppression.
        Defaut = @(
            RegVal 'HKCU:\Control Panel\Mouse' 'MouseSpeed' '1' 'String'
            RegVal 'HKCU:\Control Panel\Mouse' 'MouseThreshold1' '6' 'String'
            RegVal 'HKCU:\Control Panel\Mouse' 'MouseThreshold2' '10' 'String'
        )
        ApresDefaut = { Update-ParametresSouris }
        Nom = 'Désactiver l''accélération de la souris'
        Description = "Coupe « Améliorer la précision du pointeur ». Le curseur se déplace toujours de la même distance pour un même mouvement de main, quelle que soit la vitesse : indispensable pour viser de façon régulière. La plupart des jeux utilisent l'entrée brute et ne sont pas concernés, mais les menus et le bureau, si."
        Risque = 'Aucun. Il faut juste t''habituer à la nouvelle sensation sur le bureau.'
        Presets = @('Recommande', 'Agressif')
        Registre = @(
            RegVal 'HKCU:\Control Panel\Mouse' 'MouseSpeed' '0' 'String'
            RegVal 'HKCU:\Control Panel\Mouse' 'MouseThreshold1' '0' 'String'
            RegVal 'HKCU:\Control Panel\Mouse' 'MouseThreshold2' '0' 'String'
        )
        Appliquer = { param($d) Update-ParametresSouris }
        Annuler   = { param($d) Update-ParametresSouris }
    }
    @{
        Id = 'PollingArrierePlan'; Categorie = 'Jeu et performances'; Impact = 'Confort'
        Nom = 'Pas de bridage de la souris quand le jeu est en arrière-plan'
        Description = "Depuis Windows 11, une fenêtre en arrière-plan reçoit les mouvements de la souris à fréquence réduite (environ 125 Hz). Utile si tu joues en fenêtré sans bordure sur un écran avec autre chose au premier plan sur l'autre. Repris du script « Background Polling Rate Cap » d'Ultimate."
        Risque = 'Aucun.'
        Presets = @('Recommande', 'Agressif')
        Registre = @( RegVal 'HKCU:\Control Panel\Mouse' 'RawMouseThrottleEnabled' 0 )
        Redemarrage = $true
    }
    @{
        Id = 'TouchesRemanentes'; Categorie = 'Jeu et performances'; Impact = 'Confort'
        Nom = 'Plus de fenêtre « Touches rémanentes » en jeu'
        Description = "Empêche les raccourcis d'accessibilité (5 fois Maj, Maj maintenu 8 s, Verr. Num 5 s) d'ouvrir une fenêtre et de te sortir du jeu. Seuls les raccourcis sont coupés : si tu te sers des touches rémanentes, des touches filtres ou des touches bascule, elles restent allumées avec tes réglages. Les fonctions d'accessibilité restent disponibles dans les Paramètres."
        Risque = 'Aucun.'
        Presets = @('Recommande', 'Agressif')
        # Seul le raccourci (valeur 4 de « Flags ») est coupé. Avant le 02/01/2027, des valeurs toutes faites (506, 58, 122)
        # éteignaient aussi les touches rémanentes, filtres ou bascule de ceux qui s'en servent (correction de Win11Debloat #1007).
        Verifier = @(
            VerifBits 'HKCU:\Control Panel\Accessibility\StickyKeys' 'Flags' 4 0
            VerifBits 'HKCU:\Control Panel\Accessibility\ToggleKeys' 'Flags' 4 0
            VerifBits 'HKCU:\Control Panel\Accessibility\Keyboard Response' 'Flags' 4 0
        )
        RegistreDynamique = {
            # Valeur absente : celle de Windows (510, 62, 126), sans le raccourci.
            foreach ($c in @(@('StickyKeys', 510), @('ToggleKeys', 62), @('Keyboard Response', 126))) {
                $cle = "HKCU:\Control Panel\Accessibility\$($c[0])"
                $v = (Get-ItemProperty -LiteralPath $cle -Name 'Flags' -ErrorAction SilentlyContinue).Flags
                $n = [long]0
                if ($null -eq $v -or -not [long]::TryParse(([string]$v).Trim(), [ref]$n)) { $n = [long]$c[1] }
                if ($n -band 4) { $n -= 4 }
                RegVal $cle 'Flags' ([string]$n) 'String'
            }
        }
        Redemarrage = $true
    }
    @{
        Id = 'ProfilMultimedia'; Categorie = 'Jeu et performances'; Impact = 'Propreté (0 FPS)'
        Nom = 'Profil multimédia orienté jeu'
        Description = "Réduit la part de processeur que le planificateur multimédia de Windows (MMCSS) garde pour les tâches de fond (20 % → 10 %). Le gain est rarement mesurable sur un processeur de 6 cœurs ou plus ; inclus parce que sans risque. Les autres valeurs des tweakers ne sont plus écrites : aucun jeu, ancien ou récent, n'utilise les priorités de la tâche « Games », et couper NetworkThrottlingIndex augmente la latence de la carte réseau au lieu de la baisser (mesures de latence du pilote réseau)."
        Risque = 'Aucun.'
        Presets = @('Agressif')
        Registre = @(
            RegVal 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile' 'SystemResponsiveness' 10
        )
        Redemarrage = $true
    }
    @{
        Id = 'CompressionMemoire'; Categorie = 'Jeu et performances'; Impact = 'Propreté (0 FPS)'; Niveau = 'A'
        Verifier = @( VerifProcessus 'Memory Compression' $false )   # le processus « Memory Compression » n'existe que si elle est active
        Nom = 'Désactiver la compression de la mémoire'
        Description = "Windows compresse la RAM peu utilisée pour en libérer. Les mesures ne montrent aucun gain en jeu à la couper : quand la mémoire se remplit, Windows écrit alors beaucoup plus sur le disque (fichier d'échange) au lieu de compresser. Avec 8 Go ou moins, Tweakium cache ce réglage. Repris du script « Memory Compression » d'Ultimate. Dans aucun profil."
        Risque = "Aucun gain mesuré. Quand la mémoire se remplit, le PC écrit beaucoup plus sur le disque et peut ralentir, surtout avec peu de mémoire."
        Presets = @()   # aucun gain mesuré : dans aucun profil
        Appliquer = {
            param($d)
            $d.EtaitActive = [bool](Get-MMAgent).MemoryCompression
            Disable-MMAgent -MemoryCompression
        }
        Annuler = { param($d) if ($d.EtaitActive) { Enable-MMAgent -MemoryCompression } }
        Redemarrage = $true
    }
    @{
        Id = 'HVCI'; Categorie = 'Jeu et performances'; Impact = 'Gain réel'; Niveau = 'A'
        Nom = 'Désactiver l''intégrité de la mémoire (HVCI)'
        Description = "C'est souvent le plus gros gain logiciel possible : Tom's Hardware a mesuré environ 5 % d'images par seconde en moyenne, jusqu'à 10 % dans certains jeux, même sur un processeur récent. Le coût est plus élevé sur les processeurs qui n'ont pas l'instruction qui allège cette protection (MBEC chez Intel avant la 7e génération, GMET chez AMD avant les Ryzen 3000). Defender, le pare-feu et le reste de la sécurité continuent de fonctionner normalement."
        Risque = "Tu perds une protection contre les pilotes malveillants. Certains anti-triches (FACEIT, Vanguard selon les versions) exigent qu'elle soit activée. Si elle est verrouillée par l'UEFI, ce réglage n'aura pas d'effet : vérifie dans Sécurité Windows > Sécurité de l'appareil > Isolation du noyau."
        Presets = @('Agressif')
        Registre = @( RegVal 'HKLM:\SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity' 'Enabled' 0 )
        Redemarrage = $true
    }
    @{
        Id = 'HAGS'; Categorie = 'Jeu et performances'; Impact = 'Petit gain'; Niveau = 'A'   # la génération d'images DLSS en a besoin : jamais par « Activer les réglages sans risque »
        Nom = 'Désactiver la planification GPU accélérée (HAGS)'
        Description = "Le HAGS laisse la carte graphique gérer elle-même sa file d'attente. Selon les jeux et les pilotes, il aide ou crée des saccades, surtout avec 2 écrans. Teste ton jeu principal avec et sans, et garde ce qui saccade le moins. Pas coché par défaut : c'est un test."
        Risque = 'Nécessaire pour la génération d''images DLSS 3 (cartes RTX 40 et plus).'
        Presets = @()
        Registre = @( RegVal 'HKLM:\SYSTEM\CurrentControlSet\Control\GraphicsDrivers' 'HwSchMode' 1 )
        Redemarrage = $true
    }

    # ----- Windows minimal et vie privée ------------------------------------
    @{
        Id = 'Telemetrie'; Categorie = 'Windows minimal'; Impact = 'Propreté (0 FPS)'
        Nom = 'Couper la télémétrie'
        Description = "Passe la collecte de données au niveau minimum (« Sécurité », respecté sur les éditions Entreprise et LTSC), coupe l'identifiant publicitaire, la personnalisation par diagnostic, l'envoi des données d'écriture manuscrite et de saisie, les demandes d'avis, désactive les services DiagTrack, dmwappushservice et rapports d'erreurs. La télémétrie de PowerShell 7 est coupée aussi."
        Risque = 'Aucun pour le jeu.'
        Presets = @('Recommande', 'Agressif')
        Registre = @(
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\DataCollection' 'AllowTelemetry' 0
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\DataCollection' 'DoNotShowFeedbackNotifications' 1
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo' 'Enabled' 0
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Privacy' 'TailoredExperiencesWithDiagnosticDataEnabled' 0
            RegVal 'HKCU:\Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy' 'HasAccepted' 0
            RegVal 'HKCU:\Software\Microsoft\Input\TIPC' 'Enabled' 0
            RegVal 'HKCU:\Software\Microsoft\InputPersonalization' 'RestrictImplicitInkCollection' 1
            RegVal 'HKCU:\Software\Microsoft\InputPersonalization' 'RestrictImplicitTextCollection' 1
            RegVal 'HKCU:\Software\Microsoft\InputPersonalization\TrainedDataStore' 'HarvestContacts' 0
            RegVal 'HKCU:\Software\Microsoft\Siuf\Rules' 'NumberOfSIUFInPeriod' 0
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced' 'Start_TrackProgs' 0
        )
        Services = @( @{ Nom = 'DiagTrack'; Start = 4 }, @{ Nom = 'dmwappushservice'; Start = 4 } )
    }
    @{
        Id = 'RapportsErreurs'; Categorie = 'Windows minimal'; Impact = 'Propreté (0 FPS)'
        Nom = 'Couper les rapports d''erreurs Windows'
        Description = "Désactive le service WerSvc qui prépare et envoie les rapports de plantage à Microsoft. Pour ceux que les diagnostics n'intéressent pas. L'Observateur d'événements et l'écran bleu détaillé restent disponibles."
        Risque = "Si ton PC se fige ou plante, tu auras moins de traces pour comprendre (page « Pourquoi mon PC a gelé ? »). Annule-le le temps d'enquêter."
        Presets = @('Agressif')
        Registre = @( RegVal 'HKLM:\SOFTWARE\Microsoft\Windows\Windows Error Reporting' 'Disabled' 1 )
        Services = @( @{ Nom = 'WerSvc'; Start = 4 } )
    }
    @{
        Id = 'HistoriqueActivite'; Categorie = 'Windows minimal'; Impact = 'Propreté (0 FPS)'
        Nom = 'Couper l''historique d''activité'
        Description = "Windows n'enregistre plus la liste des applis et fichiers que tu ouvres (Chronologie). L'historique du presse-papiers (Win+V) continue de marcher."
        Risque = 'Aucun.'
        Presets = @('Recommande', 'Agressif')
        Registre = @(
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\System' 'EnableActivityFeed' 0
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\System' 'PublishUserActivities' 0
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\System' 'UploadUserActivities' 0
        )
    }
    @{
        Id = 'Localisation'; Categorie = 'Windows minimal'; Impact = 'Propreté (0 FPS)'
        Nom = 'Couper la localisation'
        Description = "Désactive le service de géolocalisation et la mise à jour automatique des cartes. Inutile sur un PC fixe."
        Risque = "Le fuseau horaire automatique et la météo locale ne pourront plus deviner ta position (règle le fuseau à la main si besoin)."
        Presets = @('Recommande', 'Agressif')
        Registre = @(
            RegVal 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\location' 'Value' 'Deny' 'String'
            RegVal 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Sensor\Overrides\{BFA794E4-F964-4FDB-90F6-51056BFE4B44}' 'SensorPermissionState' 0
            RegVal 'HKLM:\SYSTEM\Maps' 'AutoUpdateEnabled' 0
        )
        Services = @( @{ Nom = 'lfsvc'; Start = 4 } )
    }
    @{
        Id = 'OptimisationDistribution'; Categorie = 'Windows minimal'; Impact = 'Petit gain'
        Nom = 'Ne pas partager les mises à jour avec d''autres PC'
        Description = "Par défaut, Windows peut renvoyer les mises à jour qu'il a téléchargées à d'autres PC, en utilisant ta connexion montante (ce qui peut faire monter le ping). Les mises à jour continuent d'arriver normalement depuis Microsoft."
        Risque = 'Aucun.'
        Presets = @('Recommande', 'Agressif')
        Registre = @( RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization' 'DODownloadMode' 0 )
    }
    @{
        Id = 'Suggestions'; Categorie = 'Windows minimal'; Impact = 'Propreté (0 FPS)'
        Nom = 'Pas de pubs, astuces ni applis suggérées'
        Description = "Coupe les « expériences consommateur » : applis promues installées toutes seules, astuces et suggestions dans Windows et dans l'appli Paramètres. Sur LTSC, la plupart sont déjà absentes ; ceci verrouille le tout."
        Risque = 'Aucun.'
        Presets = @('Recommande', 'Agressif')
        Registre = @(
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\CloudContent' 'DisableWindowsConsumerFeatures' 1
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager' 'SilentInstalledAppsEnabled' 0
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager' 'SystemPaneSuggestionsEnabled' 0
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager' 'SoftLandingEnabled' 0
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager' 'SubscribedContent-338388Enabled' 0
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager' 'SubscribedContent-338389Enabled' 0
        )
    }
    @{
        Id = 'RechercheWeb'; Categorie = 'Windows minimal'; Impact = 'Confort'
        Nom = 'Recherche du menu Démarrer sans Bing'
        Description = "Le menu Démarrer cherche seulement sur ton PC, sans résultats web Bing. Plus rapide et sans pub."
        Risque = 'Aucun.'
        Presets = @('Recommande', 'Agressif')
        Registre = @(
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Search' 'BingSearchEnabled' 0
            RegVal 'HKCU:\Software\Policies\Microsoft\Windows\Explorer' 'DisableSearchBoxSuggestions' 1
        )
        Explorateur = $true
    }
    @{
        Id = 'AppsArrierePlan'; Categorie = 'Windows minimal'; Impact = 'Propreté (0 FPS)'; Niveau = 'A'
        Nom = 'Bloquer les applis modernes en arrière-plan'
        Description = "Les applis du type Store (Météo, Photos, mais aussi WhatsApp, le nouveau Teams, Mobile connecté ou l'appli Xbox) ne tournent plus en tâche de fond. Les programmes classiques (Steam, Discord, launchers) ne sont pas concernés. Aucun gain en jeu mesurable : seulement dans le profil Minimal."
        Risque = 'WhatsApp, le nouveau Teams, Mobile connecté et les autres applis du Store n''envoient plus de notifications quand elles sont fermées.'
        Presets = @('Agressif')   # casse les notifications des applis du Store : seulement Minimal
        Registre = @( RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications' 'GlobalUserDisabled' 1 )
    }
    @{
        Id = 'AssistantStockage'; Categorie = 'Windows minimal'; Impact = 'Propreté (0 FPS)'
        Nom = 'Désactiver l''Assistant stockage'
        Description = "L'Assistant stockage supprime tout seul des fichiers temporaires ou de la corbeille. Le couper évite qu'il se lance en tâche de fond ; tu gardes la main sur ce qui est supprimé."
        Risque = 'Pense à vider la corbeille toi-même.'
        Presets = @('Recommande', 'Agressif')
        Registre = @( RegVal 'HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\StorageSense\Parameters\StoragePolicy' '01' 0 )
    }
    @{
        Id = 'EdgeAlleger'; Categorie = 'Windows minimal'; Impact = 'Propreté (0 FPS)'
        Nom = 'Alléger Edge (sans le supprimer)'
        Description = "Coupe dans Edge : télémétrie, achats, récompenses, collections, widgets, accueil au premier lancement, raccourci bureau, démarrage anticipé et fonctionnement en arrière-plan quand Edge est fermé. Edge et surtout WebView2 restent installés : Discord, les launchers et l'appli Nvidia en ont besoin."
        Risque = 'Aucun. Edge affichera « géré par votre organisation », c''est normal avec des stratégies.'
        Presets = @('Recommande', 'Agressif')
        Registre = @(
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\EdgeUpdate' 'CreateDesktopShortcutDefault' 0
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'PersonalizationReportingEnabled' 0
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'ShowRecommendationsEnabled' 0
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'HideFirstRunExperience' 1
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'UserFeedbackAllowed' 0
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'ConfigureDoNotTrack' 1
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'AlternateErrorPagesEnabled' 0
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'EdgeCollectionsEnabled' 0
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'EdgeShoppingAssistantEnabled' 0
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'MicrosoftEdgeInsiderPromotionEnabled' 0
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'ShowMicrosoftRewards' 0
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'WebWidgetAllowed' 0
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'DiagnosticData' 0
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'WalletDonationEnabled' 0
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'DefaultBrowserSettingsCampaignEnabled' 0
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'StartupBoostEnabled' 0
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'BackgroundModeEnabled' 0
        )
    }
    @{
        Id = 'ClesAccesNavigateurs'; Categorie = 'Windows minimal'; Impact = 'Confort'
        Nom = 'Edge et Chrome : ne plus créer de clés d''accès'
        Description = "Les sites ne peuvent plus te faire créer une clé d'accès (passkey) rangée dans Windows Hello ou dans le gestionnaire de mots de passe d'Edge et de Chrome. Ces clés sont perdues à chaque réinstallation de Windows, et c'est ce qui fait apparaître ensuite la fenêtre « Sécurité Windows : insérez votre clé de sécurité ». Stratégie officielle PasswordManagerPasskeysEnabled (Edge 145 et Chrome 132 ou plus récents)."
        Risque = "Les clés d'accès déjà créées continuent de marcher : un site qui en attend une ouvre encore la fenêtre de Windows. Pour l'arrêter, connecte-toi avec une autre méthode puis supprime l'ancienne clé dans les réglages de sécurité du site. Windows ne permet pas de couper cette fenêtre elle-même."
        Registre = @(
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'PasswordManagerPasskeysEnabled' 0
            RegVal 'HKLM:\SOFTWARE\Policies\Google\Chrome' 'PasswordManagerPasskeysEnabled' 0
        )
    }
    @{
        Id = 'BloquerClesAcces'; Categorie = 'Windows minimal'; Impact = 'Confort'; Niveau = 'A'
        Verifier = @(
            VerifListe 'HKLM:\SOFTWARE\Policies\Google\Chrome\ExtensionInstallForcelist' 'oapdndjfcfdeimbeemphceonhagcnlml*'
            VerifListe 'HKLM:\SOFTWARE\Policies\Microsoft\Edge\ExtensionInstallForcelist' 'oapdndjfcfdeimbeemphceonhagcnlml*'
            VerifListe 'HKLM:\SOFTWARE\Policies\Mozilla\Firefox\Extensions\Install' '*disable-passkeys*'
        )
        Nom = 'Bloquer la fenêtre « Clé d''accès » de Sécurité Windows (Chrome, Edge, Firefox)'
        Description = "Plus aucun site ne peut ouvrir la fenêtre « Sécurité Windows : connectez-vous avec une clé d'accès / insérez votre clé de sécurité ». Windows n'a aucun réglage pour la couper : c'est le navigateur qui l'ouvre dès qu'un site le demande. On l'en empêche donc dans le navigateur, avec l'extension open source « Disable Passkeys » (TheConfax, licence MIT), installée par stratégie officielle depuis le Chrome Web Store (Chrome et Edge) et le site des modules de Mozilla (Firefox). Code relu le 02/12/2026 (version 3.0.2) : elle remplace seulement la fonction de connexion par clé d'accès des pages, n'envoie rien sur Internet, et bloque par défaut la connexion, la saisie automatique et la création de clés d'accès. Redémarre le navigateur après avoir appliqué."
        Risque = "Les sites ne pourront plus utiliser de clé d'accès ni de clé de sécurité USB dans ces navigateurs : il faudra passer par le mot de passe ou un code (un site peut être autorisé dans le menu de l'extension). L'extension lit les pages pour y bloquer ces demandes et se met à jour toute seule depuis la boutique officielle. Chrome et Edge afficheront « géré par votre organisation ». Annulable : l'extension est retirée."
        # Listes de stratégies lues 1, 2, 3… sans trou : on prend le premier numéro libre
        # (ou celui où l'extension est déjà), pour ne jamais écraser une autre extension imposée.
        RegistreDynamique = {
            $id = 'oapdndjfcfdeimbeemphceonhagcnlml'
            $cibles = @(
                @{ Cle = 'HKLM:\SOFTWARE\Policies\Google\Chrome\ExtensionInstallForcelist'; Valeur = "$id;https://clients2.google.com/service/update2/crx" }
                @{ Cle = 'HKLM:\SOFTWARE\Policies\Microsoft\Edge\ExtensionInstallForcelist'; Valeur = "$id;https://clients2.google.com/service/update2/crx" }
                @{ Cle = 'HKLM:\SOFTWARE\Policies\Mozilla\Firefox\Extensions\Install'; Valeur = 'https://addons.mozilla.org/firefox/downloads/latest/disable-passkeys/latest.xpi' }
            )
            foreach ($c in $cibles) {
                $n = 1
                if (Test-Path -LiteralPath $c.Cle) {
                    $k = Get-Item -LiteralPath $c.Cle
                    while ($k.GetValueNames() -contains "$n") {
                        $v = [string]$k.GetValue("$n")
                        if ($v -like "$id*" -or $v -like '*disable-passkeys*') { break }
                        $n++
                    }
                }
                RegVal $c.Cle "$n" $c.Valeur 'String'
            }
        }
    }
    @{
        Id = 'Indexation'; Categorie = 'Windows minimal'; Impact = 'Propreté (0 FPS)'; Niveau = 'A'
        Nom = 'Désactiver l''indexation de la recherche'
        Description = "Arrête le service Windows Search qui indexe le contenu de tes disques en tâche de fond. Sur SSD, le gain est faible, mais c'est un processus de moins qui lit les disques pendant que tu joues."
        Risque = "La recherche de fichiers dans l'explorateur devient lente (elle parcourt les dossiers au lieu de l'index). La recherche d'applis dans le menu Démarrer continue de marcher."
        Presets = @('Agressif')
        Services = @( @{ Nom = 'WSearch'; Start = 4 } )
    }
    @{
        Id = 'ServicesInutiles'; Categorie = 'Windows minimal'; Impact = 'Propreté (0 FPS)'
        Nom = 'Désactiver une poignée de services inutiles'
        Description = "Liste courte et choisie, rien de critique : Fax, mode démo des magasins (RetailDemo), cartes hors-ligne (MapsBroker), partage multimédia de Windows Media Player, Registre à distance, suivi des liens distribués (TrkWks), contrôle parental (WpcMonSvc), programme Insider (wisvc). Un service arrêté ne consomme quasiment rien : c'est du ménage, pas des FPS. On est très loin des 238 services d'Ultimate."
        Risque = 'Aucun pour un PC de jeu personnel.'
        Presets = @('Agressif')
        Services = @(
            @{ Nom = 'Fax'; Start = 4 }, @{ Nom = 'RetailDemo'; Start = 4 }, @{ Nom = 'MapsBroker'; Start = 4 },
            @{ Nom = 'WMPNetworkSvc'; Start = 4 }, @{ Nom = 'RemoteRegistry'; Start = 4 }, @{ Nom = 'TrkWks'; Start = 4 },
            @{ Nom = 'WpcMonSvc'; Start = 4 }, @{ Nom = 'wisvc'; Start = 4 }
        )
    }
    @{
        Id = 'EcranVerrouillage'; Categorie = 'Windows minimal'; Impact = 'Confort'
        Nom = 'Supprimer l''écran de verrouillage'
        Description = "Au démarrage et au réveil, tu arrives directement sur l'écran de connexion, sans l'image à glisser avant. Le mot de passe ou le code PIN reste demandé."
        Risque = 'Aucun.'
        Presets = @('Agressif')
        Registre = @( RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\Personalization' 'NoLockScreen' 1 )
    }

    # ----- Confort -----------------------------------------------------------
    @{
        Id = 'Extensions'; Categorie = 'Confort'; Impact = 'Confort'
        Nom = 'Afficher les extensions de fichiers'
        Description = "Affiche .exe, .zip, .png... dans l'explorateur. Plus pratique, et plus sûr : un « photo.jpg.exe » ne peut plus se faire passer pour une image."
        Risque = 'Aucun.'
        Presets = @('Recommande', 'Agressif')
        Registre = @( RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced' 'HideFileExt' 0 )
        Explorateur = $true
    }
    @{
        Id = 'ThemeSombre'; Categorie = 'Confort'; Impact = 'Confort'
        Nom = 'Thème sombre'
        Description = 'Passe Windows et les applis en mode sombre.'
        Risque = 'Aucun.'
        Presets = @('Recommande', 'Agressif')
        Registre = @(
            RegVal 'HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize' 'AppsUseLightTheme' 0
            RegVal 'HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize' 'SystemUsesLightTheme' 0
        )
        Explorateur = $true
    }
    @{
        Id = 'DossiersAuto'; Categorie = 'Confort'; Impact = 'Confort'
        Verifier = @( RegVal 'HKCU:\Software\Classes\Local Settings\Software\Microsoft\Windows\Shell\Bags\AllFolders\Shell' 'FolderType' 'NotSpecified' 'String' )
        Nom = 'Explorateur plus rapide (pas de détection du type de dossier)'
        Description = "L'explorateur arrête d'analyser le contenu de chaque dossier pour deviner s'il contient des images, de la musique... Les gros dossiers (jeux, téléchargements) s'ouvrent plus vite. Les affichages mémorisés des dossiers sont remis à zéro."
        Risque = "Les dossiers n'ont plus de regroupement ni de colonnes spéciales (photos, musique). L'annulation remet la détection et les affichages d'avant."
        Presets = @('Recommande', 'Agressif')
        Appliquer = {
            param($d)
            $base = 'HKCU:\Software\Classes\Local Settings\Software\Microsoft\Windows\Shell'
            # Copie des affichages déjà mémorisés, remise par l'annulation (idée reprise de WinUtil, PR #5282).
            $copie = Join-Path $Script:Dossier ('affichages-dossiers\' + [Security.Principal.WindowsIdentity]::GetCurrent().User.Value)
            $ok = $true
            try {
                New-Item -ItemType Directory -Path $copie -Force | Out-Null
                foreach ($n in 'Bags', 'BagMRU') {
                    $f = Join-Path $copie "$n.reg"
                    if (Test-Path -LiteralPath $f) { Remove-Item -LiteralPath $f -Force }
                    if (Test-Path -LiteralPath "$base\$n") {
                        if ((Invoke-RegExe @('export', "HKCU\Software\Classes\Local Settings\Software\Microsoft\Windows\Shell\$n", $f, '/y')) -ne 0) { $ok = $false }
                    }
                }
            } catch { $ok = $false }
            if ($ok) { $d.Copie = $copie }
            else { Write-Journal '  Copie des affichages de dossiers impossible : l''annulation ne pourra pas les remettre.' 'Attention' }
            foreach ($cle in "$base\Bags", "$base\BagMRU") {
                if (Test-Path -LiteralPath $cle) { Remove-Item -LiteralPath $cle -Recurse -Force }
            }
            $tous = "$base\Bags\AllFolders\Shell"
            New-Item -Path $tous -Force | Out-Null
            New-ItemProperty -LiteralPath $tous -Name 'FolderType' -Value 'NotSpecified' -PropertyType String -Force | Out-Null
        }
        Annuler = {
            param($d)
            $tous = 'HKCU:\Software\Classes\Local Settings\Software\Microsoft\Windows\Shell\Bags\AllFolders\Shell'
            if (Test-Path -LiteralPath $tous) { Remove-ItemProperty -LiteralPath $tous -Name 'FolderType' -ErrorAction SilentlyContinue }
            if (-not $d.Copie -or -not (Test-Path -LiteralPath $d.Copie)) { return }
            # Les affichages d'avant remplacent ceux mémorisés depuis. La copie n'est relue que si elle ne touche
            # qu'à Bags et BagMRU : un fichier changé entre-temps n'est pas importé.
            $base = 'HKCU:\Software\Classes\Local Settings\Software\Microsoft\Windows\Shell'
            $permis = '^-?HKEY_CURRENT_USER\\Software\\Classes\\Local Settings\\Software\\Microsoft\\Windows\\Shell\\(Bags|BagMRU)(\\[^\]]*)?$'
            foreach ($n in 'Bags', 'BagMRU') {
                $f = Join-Path $d.Copie "$n.reg"
                if (-not (Test-Path -LiteralPath $f)) { continue }
                $cles = @([regex]::Matches((Get-Content -LiteralPath $f -Raw), '(?m)^\[([^\]\r\n]+)\]') | ForEach-Object { $_.Groups[1].Value })
                if (@($cles | Where-Object { $_ -notmatch $permis }).Count) { Write-Journal "  $f contient d'autres clés : affichages non remis." 'Attention'; continue }
                if (Test-Path -LiteralPath "$base\$n") { Remove-Item -LiteralPath "$base\$n" -Recurse -Force -ErrorAction SilentlyContinue }
                $code = Invoke-RegExe @('import', $f)
                if ($code -ne 0) { Write-Journal "  Affichages de dossiers ($n) : reg import a refusé (code $code)." 'Attention' }
            }
            Remove-Item -LiteralPath $d.Copie -Recurse -Force -ErrorAction SilentlyContinue
        }
        Explorateur = $true
    }
    @{
        Id = 'VerrNum'; Categorie = 'Confort'; Impact = 'Confort'
        Nom = 'Verr. Num activé au démarrage'
        Description = 'Le pavé numérique est actif dès l''ouverture de ta session.'
        Risque = 'Aucun.'
        Presets = @()
        Registre = @( RegVal 'HKCU:\Control Panel\Keyboard' 'InitialKeyboardIndicators' '2' 'String' )
    }
    @{
        Id = 'FichiersTemp'; Categorie = 'Confort'; Impact = 'Propreté (0 FPS)'
        Nom = 'Vider les fichiers temporaires (action ponctuelle)'
        Description = "Supprime le contenu des dossiers temporaires de ta session et de Windows. Les fichiers en cours d'utilisation sont ignorés. Ne supprime pas les anciennes mises à jour (contrairement au Nettoyage de disque de WinUtil)."
        Risque = "Aucun. C'est une action ponctuelle, il n'y a rien à annuler."
        Presets = @('Recommande', 'Agressif')
        Irreversible = $true
        Appliquer = {
            param($d)
            Remove-Item -Path "$env:TEMP\*" -Recurse -Force -ErrorAction SilentlyContinue
            Remove-Item -Path "$env:SystemRoot\Temp\*" -Recurse -Force -ErrorAction SilentlyContinue
        }
    }

    # ----- Compatibilité -----------------------------------------------------
    @{
        Id = 'VieuxJeux'; Categorie = 'Compatibilité'; Impact = 'Confort'
        Verifier = @(
            VerifFonction 'NetFx3'
            VerifFonction 'DirectPlay'
        )
        Nom = '.NET 3.5 et DirectPlay pour les vieux jeux'
        Description = "Active les composants Windows dont beaucoup de jeux d'avant 2015 ont besoin (.NET Framework 3.5, composants hérités, DirectPlay). Téléchargés depuis Windows Update, donc depuis Microsoft. Peut prendre quelques minutes."
        Risque = 'Aucun. Un peu de place disque.'
        Presets = @('Recommande', 'Agressif')
        Appliquer = {
            param($d)
            $d.Activees = @()
            foreach ($f in 'NetFx3', 'LegacyComponents', 'DirectPlay') {
                $etatF = Get-WindowsOptionalFeature -Online -FeatureName $f -ErrorAction SilentlyContinue
                if ($etatF -and $etatF.State -ne 'Enabled') {
                    Write-Journal "  Activation de $f (patiente)..."
                    Enable-WindowsOptionalFeature -Online -FeatureName $f -All -NoRestart | Out-Null
                    $d.Activees += $f
                }
            }
        }
        Annuler = {
            param($d)
            foreach ($f in @($d.Activees)) {
                if ($f) { Disable-WindowsOptionalFeature -Online -FeatureName $f -NoRestart | Out-Null }
            }
        }
        Redemarrage = $true
    }
    @{
        Id = 'F8'; Categorie = 'Compatibilité'; Impact = 'Confort'
        Verifier = @( VerifBcd 'current' '250000c2' 0 )   # bootmenupolicy : 0 = Legacy (F8), 1 = Standard
        Nom = 'Menu de démarrage F8 (mode sans échec)'
        Description = "Réactive l'ancien menu : en appuyant sur F8 au démarrage, tu accèdes au mode sans échec. Très utile pour réparer un pilote graphique ou lancer DDU."
        Risque = 'Aucun.'
        Presets = @()
        Appliquer = { param($d) Invoke-Externe 'bcdedit.exe' @('/set', '{current}', 'bootmenupolicy', 'legacy') }
        Annuler   = { param($d) Invoke-Externe 'bcdedit.exe' @('/set', '{current}', 'bootmenupolicy', 'standard') }
    }

    # ----- Ajouts de Tweakium 1.0 (idées venues des autres outils, valables sur tous les PC) -----
    @{
        Id = 'JeuxFenetre'; Categorie = 'Jeu et performances'; Impact = 'Petit gain'
        # Le réglage de Windows (Affichage > Graphiques > « Optimisations pour les jeux en fenêtre ») écrit la même valeur.
        Verifier = @( ((RegVal 'HKCU:\Software\Microsoft\DirectX\UserGpuPreferences' 'DirectXUserGlobalSettings' 'SwapEffectUpgradeEnable=1;' 'String') + @{ Contient = 'SwapEffectUpgradeEnable=1' }) )
        Nom = 'Optimisations pour les jeux en fenêtre'
        Description = "Les jeux DirectX 10 et 11 lancés en fenêtre ou en plein écran fenêtré passent au mode d'affichage moderne de Windows : moins de latence, et l'écran à fréquence variable (G-Sync, FreeSync) ainsi que l'Auto HDR marchent aussi en fenêtre. C'est le réglage « Optimisations pour les jeux en fenêtre » de Paramètres > Affichage > Graphismes (Windows 11)."
        Risque = "Rare : un vieux jeu peut afficher un écran noir ou scintiller en fenêtre. Tu peux l'exclure jeu par jeu dans Paramètres > Affichage > Graphismes."
        Presets = @('Recommande', 'Agressif')
        Appliquer = {
            param($d)
            $cle = 'HKCU:\Software\Microsoft\DirectX\UserGpuPreferences'
            $avant = (Get-ItemProperty -LiteralPath $cle -Name DirectXUserGlobalSettings -ErrorAction SilentlyContinue).DirectXUserGlobalSettings
            $d.Avant = [string]$avant
            # La valeur contient d'autres réglages (« VRROptimizeEnable=0; ») : on ne change que celui-ci.
            $parties = @(([string]$avant) -split ';' | Where-Object { $_ -and $_ -notlike 'SwapEffectUpgradeEnable=*' })
            if (-not (Test-Path -LiteralPath $cle)) { New-Item -Path $cle -Force | Out-Null }
            Set-ItemProperty -LiteralPath $cle -Name DirectXUserGlobalSettings -Type String -Value (((@($parties) + 'SwapEffectUpgradeEnable=1') -join ';') + ';')
        }
        Annuler = {
            param($d)
            $cle = 'HKCU:\Software\Microsoft\DirectX\UserGpuPreferences'
            if ($d.Avant) { Set-ItemProperty -LiteralPath $cle -Name DirectXUserGlobalSettings -Type String -Value ([string]$d.Avant) }
            else { Remove-ItemProperty -LiteralPath $cle -Name DirectXUserGlobalSettings -ErrorAction SilentlyContinue }
        }
    }
    @{
        Id = 'ExclusionsJeux'; Categorie = 'Jeu et performances'; Impact = 'Petit gain'; Niveau = 'A'
        Verifier = 'Aucun'   # la liste des dossiers de jeux change d'un PC à l'autre, et Defender cache ses exclusions
        Nom = 'Ne plus analyser les dossiers de jeux avec l''antivirus de Windows'
        Description = "Ajoute à Microsoft Defender une exclusion pour les dossiers de jeux trouvés sur ce PC (Steam, Epic Games, GOG, Ubisoft Connect, EA, Xbox, Riot) et pour les caches de shaders des pilotes Nvidia et AMD : les chargements, les compilations de shaders et les mises à jour de jeux ne sont plus freinés par l'analyse de chaque fichier. Les dossiers sont cherchés au moment d'appliquer : après avoir ajouté une bibliothèque de jeux, annule puis réapplique."
        Risque = "Ce qui est dans ces dossiers n'est plus analysé : n'y mets que des jeux de sources sûres. Les caches de shaders sont des dossiers où n'importe quel programme peut écrire. Sans effet si tu utilises un autre antivirus que Defender."
        Presets = @('Agressif')
        Appliquer = {
            param($d)
            $dossiers = New-Object System.Collections.Generic.List[string]
            $ajouter = { param($p) if ($p) { $p = ([string]$p).TrimEnd('\'); if ((Test-Path -LiteralPath $p) -and -not $dossiers.Contains($p)) { $dossiers.Add($p) } } }
            # Steam : dossier principal et autres bibliothèques (libraryfolders.vdf).
            $steam = (Get-ItemProperty -LiteralPath 'HKCU:\Software\Valve\Steam' -Name SteamPath -ErrorAction SilentlyContinue).SteamPath
            if ($steam) {
                $steam = $steam -replace '/', '\'
                & $ajouter (Join-Path $steam 'steamapps\common')
                $vdf = Join-Path $steam 'steamapps\libraryfolders.vdf'
                if (Test-Path -LiteralPath $vdf) {
                    foreach ($m in [regex]::Matches((Get-Content -LiteralPath $vdf -Raw), '"path"\s+"([^"]+)"')) { & $ajouter (Join-Path ($m.Groups[1].Value -replace '\\\\', '\') 'steamapps\common') }
                }
            }
            # Epic Games : un fichier .item par jeu installé.
            $manifestes = Join-Path $env:ProgramData 'Epic\EpicGamesLauncher\Data\Manifests'
            foreach ($f in @(Get-ChildItem -LiteralPath $manifestes -Filter '*.item' -ErrorAction SilentlyContinue)) {
                try { & $ajouter (Get-Content -LiteralPath $f.FullName -Raw | ConvertFrom-Json).InstallLocation } catch { }
            }
            # GOG, Ubisoft Connect, EA.
            foreach ($k in @(Get-ChildItem -LiteralPath 'HKLM:\SOFTWARE\WOW6432Node\GOG.com\Games' -ErrorAction SilentlyContinue)) { & $ajouter (Get-ItemProperty -LiteralPath $k.PSPath -ErrorAction SilentlyContinue).path }
            foreach ($k in @(Get-ChildItem -LiteralPath 'HKLM:\SOFTWARE\WOW6432Node\Ubisoft\Launcher\Installs' -ErrorAction SilentlyContinue)) { & $ajouter (Get-ItemProperty -LiteralPath $k.PSPath -ErrorAction SilentlyContinue).InstallDir }
            & $ajouter (Join-Path $env:ProgramFiles 'EA Games')
            # Xbox (Game Pass) et Riot : un dossier à la racine d'un disque.
            foreach ($r in @(Get-PSDrive -PSProvider FileSystem -ErrorAction SilentlyContinue)) { foreach ($n in 'XboxGames', 'Riot Games') { & $ajouter (Join-Path $r.Root $n) } }
            # Caches de shaders des pilotes, écrits pendant les parties (liste de GamingPCSetup, plus le dossier des pilotes Nvidia récents).
            foreach ($c in "$env:LOCALAPPDATA\NVIDIA\DXCache", "$env:LOCALAPPDATA\NVIDIA\GLCache",
                           "$env:USERPROFILE\AppData\LocalLow\NVIDIA\PerDriverVersion\DXCache", "$env:USERPROFILE\AppData\LocalLow\NVIDIA\PerDriverVersion\GLCache",
                           "$env:LOCALAPPDATA\AMD\DX9Cache", "$env:LOCALAPPDATA\AMD\DxCache", "$env:LOCALAPPDATA\AMD\DxcCache", "$env:LOCALAPPDATA\AMD\OglCache") { & $ajouter $c }
            $d.Ajoutes = @()
            if ($dossiers.Count -eq 0) { Write-Journal '  Aucun dossier de jeux trouvé : rien n''est exclu.' 'Attention'; return }
            $deja = @((Get-MpPreference -ErrorAction Stop).ExclusionPath)
            $d.Ajoutes = @($dossiers | Where-Object { $deja -notcontains $_ })
            if ($d.Ajoutes.Count) { Add-MpPreference -ExclusionPath $d.Ajoutes -ErrorAction Stop }
            foreach ($x in $dossiers) { Write-Journal "  Exclu de l'analyse : $x" }
        }
        Annuler = {
            param($d)
            $a = @($d.Ajoutes | Where-Object { $_ })
            if ($a.Count) { Remove-MpPreference -ExclusionPath $a -ErrorAction SilentlyContinue }
        }
    }
    @{
        Id = 'SonAppels'; Categorie = 'Jeu et performances'; Impact = 'Confort'
        Nom = 'Ne plus baisser le son pendant les appels'
        Description = "Quand Windows détecte un appel (Discord, Teams, Skype…), il baisse de 80 % le son de tout le reste : le jeu devient presque muet dès que quelqu'un parle. Ce réglage choisit « Ne rien faire » dans Son > Communications."
        Risque = 'Aucun. La musique ou le jeu ne baissent plus tout seuls pendant un appel : règle le volume toi-même.'
        Presets = @('Agressif')
        # 0 = couper les autres sons, 1 = les baisser de 80 % (Windows de base), 2 = de 50 %, 3 = ne rien faire.
        Registre = @( RegVal 'HKCU:\Software\Microsoft\Multimedia\Audio' 'UserDuckingPreference' 3 )
    }
    @{
        Id = 'TrimSSD'; Categorie = 'Jeu et performances'; Impact = 'Confort'
        Nom = 'TRIM activé pour les SSD'
        Description = "Le TRIM prévient le SSD des fichiers supprimés, pour qu'il range sa place libre et reste rapide. Windows l'active de lui-même, mais de vieux outils d'optimisation le coupent (DisableDeleteNotification = 1). Ce réglage le remet. Sans effet sur un disque dur."
        Risque = 'Aucun.'
        Presets = @('Recommande', 'Agressif')
        Registre = @( RegVal 'HKLM:\SYSTEM\CurrentControlSet\Control\FileSystem' 'DisableDeleteNotification' 0 )
        Redemarrage = $true
    }
    @{
        Id = 'NetBIOS'; Categorie = 'Windows minimal'; Impact = 'Propreté (0 FPS)'; Niveau = 'A'
        # État réel : chaque carte réseau active a NetBIOS coupé (2).
        Verifier = @( VerifWmi 'root\cimv2' 'SELECT TcpipNetbiosOptions FROM Win32_NetworkAdapterConfiguration WHERE IPEnabled=TRUE' 'TcpipNetbiosOptions' 2 )
        Nom = 'Couper NetBIOS sur TCP/IP'
        Description = "NetBIOS est un ancien protocole de partage en réseau local : Windows garde pour lui un service à l'écoute sur chaque carte réseau. Le couper retire ce service inutile sur la plupart des PC. Le partage de fichiers moderne (SMB par nom ou adresse) continue de marcher. Réglé sur chaque carte réseau présente : refais-le après avoir ajouté une carte."
        Risque = "Les très vieux NAS, imprimantes réseau et jeux en réseau local qui cherchent les PC par leur nom NetBIOS ne les trouvent plus. Aucun gain en jeu."
        Presets = @()
        # 0 = selon le serveur DHCP (Windows de base), 1 = activé, 2 = désactivé.
        RegistreDynamique = {
            foreach ($k in @(Get-ChildItem -LiteralPath 'HKLM:\SYSTEM\CurrentControlSet\Services\NetBT\Parameters\Interfaces' -ErrorAction SilentlyContinue)) {
                if ($k.PSChildName -like 'Tcpip_*') { RegVal "Registry::$($k.Name)" 'NetbiosOptions' 2 }
            }
        }
    }
)

# Actions ponctuelles ajoutées par Tweakium (page Outils).
$Script:ActionsTweakium = @(
    @{ Nom = 'Finir maintenant les tâches de fond de Windows'; Niveau = 'S'
       Info = 'Windows garde des tâches pour les moments où le PC ne fait rien (maintenance, optimisation, préparation des applis). Cette action les lance tout de suite, ce qui est utile après une installation : elles ne viendront plus ralentir une partie ou fausser une mesure de FPS. Le processeur et le disque travaillent quelques minutes : suis-les dans le Gestionnaire des tâches.'
       Code = @'
Write-Host 'Windows lance ses tâches en attente...'
& "$env:SystemRoot\System32\rundll32.exe" advapi32.dll,ProcessIdleTasks
Write-Host 'Demande envoyée. Laisse le PC tourner quelques minutes, sans jouer, jusqu''à ce que le processeur et le disque se calment (Gestionnaire des tâches > Performances).' -ForegroundColor Green
'@ }
    @{ Nom = 'Vider les caches de shaders'; Niveau = 'S'
       Info = 'Vide les caches de shaders de DirectX, Nvidia, AMD et Intel. Utile après une mise à jour du pilote graphique, si un jeu saccade ou plante au chargement. Le premier lancement de chaque jeu sera un peu plus long, le temps que le cache se refasse.'
       Code = @'
$dossiers = @(
    "$env:LOCALAPPDATA\D3DSCache",
    "$env:LOCALAPPDATA\NVIDIA\DXCache", "$env:LOCALAPPDATA\NVIDIA\GLCache",
    "$env:USERPROFILE\AppData\LocalLow\NVIDIA\PerDriverVersion\DXCache", "$env:USERPROFILE\AppData\LocalLow\NVIDIA\PerDriverVersion\GLCache",
    "$env:LOCALAPPDATA\AMD\DxCache", "$env:LOCALAPPDATA\AMD\DxcCache", "$env:LOCALAPPDATA\AMD\VkCache", "$env:LOCALAPPDATA\AMD\GLCache",
    "$env:USERPROFILE\AppData\LocalLow\Intel\ShaderCache", "$env:LOCALAPPDATA\Intel\ShaderCache"
)
$total = 0L
foreach ($dos in $dossiers) {
    if (-not (Test-Path -LiteralPath $dos)) { continue }
    foreach ($f in @(Get-ChildItem -LiteralPath $dos -Recurse -Force -File -ErrorAction SilentlyContinue)) {
        try { $taille = $f.Length; Remove-Item -LiteralPath $f.FullName -Force -ErrorAction Stop; $total += $taille } catch { }
    }
    Write-Host "Vidé : $dos"
}
Write-Host ("Place libérée : {0:N0} Mo. Les fichiers d'un jeu ouvert sont gardés." -f ($total / 1MB)) -ForegroundColor Green
'@ }
    @{ Nom = 'Installer le Microsoft Store (Windows LTSC)'; Niveau = 'A'
       Info = 'Windows LTSC et certains Windows allégés n''ont pas le Microsoft Store. Windows sait le réinstaller lui-même (commande wsreset -i, fournie par Microsoft mais peu documentée) : il faut Internet, et quelques minutes. Une notification s''affiche quand c''est fini.'
       Code = @'
if (Get-AppxPackage -Name Microsoft.WindowsStore -ErrorAction SilentlyContinue) { Write-Host 'Le Microsoft Store est déjà installé.' -ForegroundColor Green }
else {
    Write-Host 'Installation du Microsoft Store par Windows (quelques minutes)...'
    Start-Process -FilePath "$env:SystemRoot\System32\wsreset.exe" -ArgumentList '-i' -Wait
    Write-Host 'Demande envoyée : Windows installe le Store en arrière-plan. Une notification s''affiche quand c''est fini.' -ForegroundColor Green
}
'@ }
    @{ Nom = 'Installer l''appli Xbox et les Services de jeux'; Niveau = 'A'
       Info = 'Pour le Game Pass et les jeux du Microsoft Store : l''appli Xbox, les Services de jeux et la connexion Xbox. Il faut le Microsoft Store (sur Windows LTSC, installe-le d''abord avec l''action au-dessus).'
       Code = @'
$wg = Get-Command winget.exe -ErrorAction SilentlyContinue
if (-not $wg) { Write-Host 'winget est absent : installe d''abord le Microsoft Store, puis « Programme d''installation d''application » depuis le Store.' -ForegroundColor Yellow }
else {
    foreach ($x in @(@('9MV0B5HZVK9Z', 'Xbox'), @('9MWPM2CQNLHN', 'Services de jeux'), @('9WZDNCRD1HKW', 'Connexion Xbox (Xbox Identity Provider)'))) {
        Write-Host "Installation : $($x[1])..."
        & $wg.Source install --id $x[0] --source msstore --accept-package-agreements --accept-source-agreements --silent | Out-Host
    }
    Write-Host 'Terminé.' -ForegroundColor Green
}
'@ }
)
