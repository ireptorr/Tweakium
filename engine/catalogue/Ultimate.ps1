# Scripts d'Ultimate (FR33THYFR33THY/Ultimate, MIT, Copyright (c) FR33THY), copiés dans le dossier Ultimate.
# Seul changement : téléchargements depuis le GitHub de l'auteur remplacés par la page officielle, menus traduits.
# Ne restent ici que les outils qui demandent le nom d'un programme (page Outils, « Pour un jeu précis »).
# Le reste d'Ultimate est repris plus bas en interrupteurs, ou déjà présent ailleurs dans Tweakium.
$Script:CatalogueUltimate = @(
    @{ Fichier = '8 Advanced\10 Priority.ps1'; Categorie = '8 Advanced'; Ordre = 10; Nom = 'Priorité d''un programme'; Description = 'Change la priorité CPU d''un programme (jusqu''à Temps réel, qui peut figer Windows).'; Options = '1 = programme déjà lancé, 2 = au démarrage ; puis 1 = Temps réel ... 6 = Basse.'; Niveau = 'A'; Annulation = 'Relance le programme, ou choisis Normale.'; SiteNom = $null; SiteUrl = $null; SiteSeul = $false; Bloques = $null }
    @{ Fichier = '8 Advanced\8 Smt Ht.ps1'; Categorie = '8 Advanced'; Ordre = 8; Nom = 'Désactiver l''Hyper-Threading par jeu'; Description = 'Limite un programme aux cœurs physiques (sans Hyper-Threading), tout de suite ou à chaque démarrage. Peut réduire les performances.'; Options = '1 = sur un programme déjà lancé, 2 = au démarrage.'; Niveau = 'A'; Annulation = 'Supprime la tâche créée ou redémarre le programme.'; SiteNom = $null; SiteUrl = $null; SiteSeul = $false; Bloques = $null }
    @{ Fichier = '8 Advanced\9 Core 1 Thread 1.ps1'; Categorie = '8 Advanced'; Ordre = 9; Nom = 'Exclure le cœur 0'; Description = 'Empêche un programme d''utiliser le premier cœur. Effet très variable selon les jeux.'; Options = '1 = sur un programme déjà lancé, 2 = au démarrage.'; Niveau = 'A'; Annulation = 'Supprime la tâche créée ou redémarre le programme.'; SiteNom = $null; SiteUrl = $null; SiteSeul = $false; Bloques = $null }
)

# ----- Réglages d'Ultimate repris en interrupteurs normaux --------------------------------------
# Ils affichent l'état réel du PC. Les clés propres à ce PC (cartes graphiques, cartes réseau, disques)
# sont lues une fois au chargement. S'il n'y en a aucune, le réglage est masqué.
function Get-SousClesHKLM([string]$Racine, [scriptblock]$Garder) {
    $res = New-Object System.Collections.ArrayList
    try {
        $k = [Microsoft.Win32.Registry]::LocalMachine.OpenSubKey($Racine)
        if ($k) {
            foreach ($n in $k.GetSubKeyNames()) {
                try {
                    $s = $k.OpenSubKey($n)
                    if ($s) {
                        if (-not $Garder -or (& $Garder $n $s)) { [void]$res.Add("$Racine\$n") }
                        $s.Close()
                    }
                } catch { }
            }
            $k.Close()
        }
    } catch { }
    return $res.ToArray()
}
function New-OpUltimate([string]$Cle, [string]$Nom, $Valeur, [string]$Type = 'DWord') {
    # Clé d'un périphérique : une valeur refusée ne bloque pas le reste du réglage.
    $o = RegVal "HKLM:\$Cle" $Nom $Valeur $Type
    $o.Tolerant = $true
    return $o
}

$classeGpu = '{4d36e968-e325-11ce-bfc1-08002be10318}'
$Script:UltPiloteNvidia = @(Get-SousClesHKLM "SYSTEM\CurrentControlSet\Control\Class\$classeGpu" { param($n, $s) $n -match '^\d{4}$' -and ([string]$s.GetValue('ProviderName')) -like '*NVIDIA*' })
$Script:UltCartesGraphiques = @(foreach ($p in @(Get-SousClesHKLM 'SYSTEM\CurrentControlSet\Enum\PCI')) { Get-SousClesHKLM $p { param($n, $s) ([string]$s.GetValue('ClassGUID')) -eq $classeGpu } })
# Cartes réseau physiques (Ethernet ou sans fil) : Characteristics contient NCF_PHYSICAL (4).
$Script:UltCartesReseau = @(Get-SousClesHKLM 'SYSTEM\CurrentControlSet\Control\Class\{4d36e972-e325-11ce-bfc1-08002be10318}' { param($n, $s) $n -match '^\d{4}$' -and (([int]$s.GetValue('Characteristics', 0)) -band 4) })
$Script:UltDisques = @(
    foreach ($p in @(Get-SousClesHKLM 'SYSTEM\CurrentControlSet\Enum\SCSI' { param($n, $s) $n -like 'Disk&*' })) { Get-SousClesHKLM $p }
    foreach ($p in @(Get-SousClesHKLM 'SYSTEM\CurrentControlSet\Enum\NVME')) { Get-SousClesHKLM $p }
)
# Économies d'énergie et réveil des cartes réseau : seulement les options que le pilote de la carte propose.
$Script:UltOptionsReseau = '*EEE', 'AdvancedEEE', 'EEELinkAdvertisement', 'EnableGreenEthernet', 'GigaLite', 'PowerSavingMode', 'SipsEnabled', 'ULPMode', 'S5WakeOnLan', '*WakeOnMagicPacket', '*WakeOnPattern', 'WakeOnLink', '*ModernStandbyWoLMagicPacket'
$opsReseau = @(
    foreach ($c in $Script:UltCartesReseau) {
        New-OpUltimate $c 'PnPCapabilities' 24
        $noms = @()
        try { $k = [Microsoft.Win32.Registry]::LocalMachine.OpenSubKey($c); if ($k) { $noms = $k.GetValueNames(); $k.Close() } } catch { }
        foreach ($v in $Script:UltOptionsReseau) { if ($noms -contains $v) { New-OpUltimate $c $v '0' 'String' } }
    }
)
$cheminNvme = 'HKLM:\SYSTEM\CurrentControlSet\Policies\Microsoft\FeatureManagement\Overrides'

$Script:ReglagesUltimate = @(
    @{
        Id = 'ULT_MsiGpu'; Categorie = 'Jeu et performances'; Impact = 'Gain réel'; Niveau = 'S'; Redemarrage = $true
        Nom = 'Mode MSI pour la carte graphique'
        Description = 'Passe la carte graphique en mode d''interruption MSI (Message Signaled Interrupts) : elle prévient le processeur plus directement, ce qui réduit un peu la latence.'
        Risque = 'Aucun sur une carte récente. Une mise à jour du pilote peut remettre l''ancien mode.'
        Presets = @(); Masque = ($Script:UltCartesGraphiques.Count -eq 0)
        Registre = @(foreach ($c in $Script:UltCartesGraphiques) { New-OpUltimate "$c\Device Parameters\Interrupt Management\MessageSignaledInterruptProperties" 'MSISupported' 1 })
    }
    @{
        Id = 'ULT_NvidiaHdcp'; Categorie = 'Jeu et performances'; Impact = 'Petit gain'; Niveau = 'A'; Redemarrage = $true
        Nom = 'Couper la protection HDCP (carte Nvidia)'
        Description = 'Le HDCP chiffre l''image envoyée à l''écran pour protéger les films et séries. Le couper retire ce travail au pilote Nvidia.'
        Risque = 'Netflix, Disney+, Prime Video et les Blu-ray peuvent afficher un écran noir ou une qualité réduite.'
        Presets = @(); Masque = ($Script:UltPiloteNvidia.Count -eq 0)
        Registre = @(foreach ($c in $Script:UltPiloteNvidia) { New-OpUltimate $c 'RMHdcpKeyglobZero' 1 })
    }
    @{
        Id = 'ULT_NvidiaP0'; Categorie = 'Jeu et performances'; Impact = 'Petit gain'; Niveau = 'A'; Redemarrage = $true
        Nom = 'Carte Nvidia toujours à pleine fréquence (P0)'
        Description = 'La carte graphique ne baisse plus jamais sa fréquence, même sur le bureau. Ça évite les petites saccades quand elle remonte en puissance.'
        Risque = 'Plus de chaleur, de bruit et de consommation quand tu ne joues pas.'
        Presets = @(); Masque = ($Script:UltPiloteNvidia.Count -eq 0)
        Registre = @(foreach ($c in $Script:UltPiloteNvidia) { New-OpUltimate $c 'DisableDynamicPstate' 1 })
    }
    @{
        Id = 'ULT_HCIF'; Categorie = 'Jeu et performances'; Impact = 'Petit gain'; Niveau = 'A'; Redemarrage = $true
        Nom = 'Affichage direct des jeux en fenêtré (Independent Flip)'
        Description = 'Force le mode d''affichage le plus direct (Hardware Composed Independent Flip) pour les jeux en fenêtré sans bordure : l''image passe moins par Windows, donc un peu moins de latence.'
        Risque = 'Des bugs d''affichage avec certains jeux, logiciels de capture ou overlays.'
        Presets = @()
        Registre = @( RegVal 'HKLM:\SYSTEM\CurrentControlSet\Control\GraphicsDrivers\Scheduler' 'ForceFlipTrueImmediateMode' 1 )
    }
    @{
        Id = 'ULT_FSE'; Categorie = 'Jeu et performances'; Impact = 'Petit gain'; Niveau = 'A'
        Nom = 'Désactiver les optimisations plein écran'
        Description = 'Les jeux en plein écran passent en vrai plein écran exclusif, sans la couche que Windows ajoute par-dessus. Certains jeux anciens gagnent en latence.'
        Risque = 'Passer d''une fenêtre à l''autre (Alt+Tab, pour Discord ou le navigateur) devient lent, souvent avec un écran noir, et la Game Bar ne s''affiche plus par-dessus ces jeux.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\System\GameConfigStore' 'GameDVR_DXGIHonorFSEWindowsCompatible' 1
            RegVal 'HKCU:\System\GameConfigStore' 'GameDVR_FSEBehaviorMode' 2
            RegVal 'HKCU:\System\GameConfigStore' 'GameDVR_FSEBehavior' 2
            RegVal 'HKCU:\System\GameConfigStore' 'GameDVR_HonorUserFSEBehaviorMode' 1
        )
    }
    @{
        Id = 'ULT_ToucheWindows'; Categorie = 'Jeu et performances'; Impact = 'Confort'; Niveau = 'A'; Explorateur = $true
        Nom = 'Couper les raccourcis de la touche Windows'
        Description = 'Les raccourcis Windows + une touche (Windows + D, Windows + E, Windows + Tab…) ne font plus rien : plus de sortie du jeu par erreur. La touche Windows seule ouvre toujours le menu Démarrer.'
        Risque = 'Tu perds tous les raccourcis Windows + une touche, dont Win+G (Game Bar), Win+Maj+S (capture d''écran) et Win+V.'
        Presets = @()
        Registre = @( RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer' 'NoWinKeys' 1 )
    }
    @{
        Id = 'ULT_CartesReseau'; Categorie = 'Réseau'; Impact = 'Petit gain'; Niveau = 'A'; Redemarrage = $true
        Nom = 'Couper les économies d''énergie de la carte réseau'
        Description = 'Windows ne peut plus éteindre la carte réseau pour économiser de l''énergie, et ses modes d''économie (Green Ethernet, EEE…) sont coupés. La connexion reste réactive en permanence.'
        Risque = 'Le réveil du PC par le réseau (Wake-on-LAN) ne marche plus. Un peu plus de consommation.'
        Presets = @(); Masque = ($Script:UltCartesReseau.Count -eq 0)
        Registre = $opsReseau
    }
    @{
        Id = 'ULT_Spectre'; Categorie = 'Sécurité'; Impact = 'Gain réel'; Niveau = 'C'; Redemarrage = $true
        Nom = 'Couper les protections Spectre et Meltdown'
        Description = 'Désactive les protections contre les failles Spectre et Meltdown du processeur. Les processeurs Intel d''avant 2019 gagnent quelques pour cent de performances, les plus récents presque rien.'
        Risque = 'Un programme ou un site piégé peut lire la mémoire d''autres programmes (mots de passe compris). Certains anti-triches peuvent le détecter.'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management' 'FeatureSettingsOverride' 3
            RegVal 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management' 'FeatureSettingsOverrideMask' 3
        )
    }
    @{
        Id = 'ULT_SignaturePilotes'; Categorie = 'Sécurité'; Impact = 'Confort'; Niveau = 'C'; Redemarrage = $true
        Nom = 'Accepter les pilotes non signés par Microsoft'
        Description = 'Windows accepte les pilotes qui n''ont pas la signature WHQL de Microsoft, même avec le démarrage sécurisé. Sert à quelques outils comme hidusbf (fréquence de la souris ou de la manette).'
        Risque = 'Un pilote piégé peut s''installer sans être bloqué. Certains anti-triches (Vanguard, FACEIT) refusent de lancer le jeu.'
        Presets = @()
        Registre = @( RegVal 'HKLM:\SYSTEM\CurrentControlSet\Control\CI\Policy' 'WHQLSettings' 1 )
    }
    @{
        Id = 'ULT_PiloteNvme'; Categorie = 'Jeu et performances'; Impact = 'Gain réel'; Niveau = 'C'; Redemarrage = $true
        Nom = 'Nouveau pilote NVMe de Microsoft (expérimental)'
        Description = 'Active le pilote NVMe natif que Microsoft a sorti pour Windows Server 2025 : les SSD NVMe gagnent en vitesse sur les petits fichiers. Le mode sans échec reste utilisable.'
        Risque = 'Expérimental. DirectStorage ne marche plus, et certains logiciels de SSD (Samsung Magician…) ou de sauvegarde ne voient plus le disque.'
        Presets = @()
        Registre = @(
            RegVal $cheminNvme '735209102' 1
            RegVal $cheminNvme '3244671118' 1
            RegVal $cheminNvme '1853569164' 1
            RegVal $cheminNvme '156965516' 1
        )
        # Sans ces deux clés, le mode sans échec ne trouve plus le disque.
        Appliquer = {
            param($d)
            $d.Cles = @()
            foreach ($m in 'Minimal', 'Network') {
                $c = "HKLM:\SYSTEM\CurrentControlSet\Control\SafeBoot\$m\{75416E63-5912-4DFA-AE8F-3EFACCAFFB14}"
                if (-not (Test-Path -LiteralPath $c)) {
                    Invoke-Externe 'reg.exe' @('add', "HKLM\SYSTEM\CurrentControlSet\Control\SafeBoot\$m\{75416E63-5912-4DFA-AE8F-3EFACCAFFB14}", '/ve', '/d', 'Storage disks', '/f')
                    $d.Cles += $m
                }
            }
        }
        Annuler = {
            param($d)
            foreach ($m in @($d.Cles)) { if ($m) { Invoke-Externe 'reg.exe' @('delete', "HKLM\SYSTEM\CurrentControlSet\Control\SafeBoot\$m\{75416E63-5912-4DFA-AE8F-3EFACCAFFB14}", '/f') } }
        }
    }
    @{
        Id = 'ULT_CacheDisques'; Categorie = 'Jeu et performances'; Impact = 'Petit gain'; Niveau = 'C'; Redemarrage = $true
        Nom = 'Couper le vidage du cache d''écriture des disques'
        Description = 'Windows ne force plus les disques à vider leur mémoire cache à tout moment : les écritures vont un peu plus vite.'
        Risque = 'En cas de coupure de courant ou de plantage, les derniers fichiers écrits peuvent être perdus ou abîmés.'
        Presets = @(); Masque = ($Script:UltDisques.Count -eq 0)
        Registre = @(foreach ($c in $Script:UltDisques) { New-OpUltimate "$c\Device Parameters\Disk" 'CacheIsPowerProtected' 1 })
    }
)
$Script:Tweaks = @($Script:Tweaks) + @($Script:ReglagesUltimate)
Remove-Variable classeGpu, opsReseau, cheminNvme -ErrorAction SilentlyContinue

# Textes simples de ces réglages (L = ce que ça fait, P = pour qui, R = ce que tu perds).
if (-not $Script:TextesClairs) { $Script:TextesClairs = @{} }
$pourUltimate = @{
    'ULT_MsiGpu'           = 'Les joueurs. Sans danger sur une carte graphique récente.'
    'ULT_NvidiaHdcp'       = 'Les joueurs qui ne regardent pas de films ou de séries en streaming sur ce PC.'
    'ULT_NvidiaP0'         = 'Les joueurs qui ont de petites saccades au début des parties ou dans les menus.'
    'ULT_HCIF'             = 'Les joueurs en fenêtré sans bordure qui n''utilisent ni OBS ni overlay (Discord, Steam).'
    'ULT_FSE'              = 'Seulement un vieux jeu en plein écran qui saccade, et si tu ne fais pas d''Alt+Tab pendant tes parties (Discord, navigateur…). Les jeux récents n''y gagnent presque rien.'
    'ULT_ToucheWindows'    = 'Ceux qui sortent du jeu par erreur avec la touche Windows et n''utilisent pas ses raccourcis (Win+G, Win+Maj+S, Win+V…).'
    'ULT_CartesReseau'     = 'Les joueurs en ligne, surtout avec un câble réseau.'
    'ULT_Spectre'          = 'Un PC qui ne sert qu''à jouer, avec un processeur Intel ancien.'
    'ULT_SignaturePilotes' = 'Seulement si un outil comme hidusbf te le demande.'
    'ULT_PiloteNvme'       = 'Ceux qui ont un SSD NVMe, une sauvegarde récente et l''envie d''essayer.'
    'ULT_CacheDisques'     = 'Les PC branchés sur un onduleur (batterie de secours).'
}
foreach ($t in $Script:ReglagesUltimate) {
    if (-not $Script:TextesClairs.ContainsKey($t.Id)) { $Script:TextesClairs[$t.Id] = @{ L = $t.Description; P = $pourUltimate[$t.Id]; R = $t.Risque } }
}
Remove-Variable pourUltimate -ErrorAction SilentlyContinue

# ----- Actions ponctuelles d'Ultimate (page Outils) ---------------------------------------------
$Script:ActionsUltimate = @(
    @{ Nom = 'Redémarrer dans le BIOS'; Niveau = 'A'; Info = 'Le PC redémarre tout de suite et s''ouvre sur le BIOS (UEFI) de la carte mère. Enregistre ton travail avant.'
       Code = 'shutdown.exe /r /fw /t 0' }
    @{ Nom = 'Chercher la mise à jour du BIOS'; Niveau = 'S'; Info = 'Ouvre une recherche sur le modèle exact de ta carte mère, pour trouver son dernier BIOS sur le site du fabricant.'
       Code = @'
$c = Get-CimInstance Win32_BaseBoard
Write-Host "Carte mère : $($c.Manufacturer) $($c.Product)"
Start-Process ('https://www.google.com/search?q=' + [uri]::EscapeDataString("$($c.Manufacturer) $($c.Product) BIOS"))
'@ }
)
