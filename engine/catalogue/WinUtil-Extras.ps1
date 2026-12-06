# Réglages et actions de WinUtil qui ne sont pas de simples cases : DNS, MPO complet, modes de Windows Update,
# correctifs et panneaux. Adaptés de ChrisTitusTech/winutil (MIT, Copyright (c) 2022 CT Tech Group LLC).

# ----- Windows Update : code repris des fonctions Invoke-WPFUpdates* de WinUtil -----
$Script:TachesMAJ = '\Microsoft\Windows\InstallService\*', '\Microsoft\Windows\UpdateOrchestrator\*', '\Microsoft\Windows\UpdateAssistant\*',
                    '\Microsoft\Windows\WaaSMedic\*', '\Microsoft\Windows\WindowsUpdate\*', '\Microsoft\WindowsUpdate\*'

function Invoke-MAJParDefaut {
    $valeurs = @(
        @{ P = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU'; N = 'NoAutoUpdate', 'AUOptions', 'NoAutoRebootWithLoggedOnUsers', 'AUPowerManagement' }
        @{ P = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate'; N = 'ExcludeWUDriversInQualityUpdate', 'DeferFeatureUpdates', 'DeferFeatureUpdatesPeriodInDays', 'DeferQualityUpdates', 'DeferQualityUpdatesPeriodInDays' }
        @{ P = 'HKLM:\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings'; N = 'BranchReadinessLevel', 'DeferFeatureUpdatesPeriodInDays', 'DeferQualityUpdatesPeriodInDays' }
        @{ P = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\DriverSearching'; N = 'DontPromptForWindowsUpdate', 'DontSearchWindowsUpdate', 'DriverUpdateWizardWuSearchEnabled' }
        @{ P = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\DeliveryOptimization\Config'; N = @('DODownloadMode') }
    )
    foreach ($v in $valeurs) { foreach ($n in $v.N) { Remove-ItemProperty -Path $v.P -Name $n -ErrorAction SilentlyContinue } }
    Set-Service -Name BITS -StartupType Manual
    Set-Service -Name wuauserv -StartupType Manual
    Set-Service -Name UsoSvc -StartupType Automatic
    Start-Service -Name UsoSvc -ErrorAction SilentlyContinue
    try { Set-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Services\WaaSMedicSvc' -Name Start -Type DWord -Value 3 -ErrorAction Stop } catch { }
    foreach ($t in $Script:TachesMAJ) { Get-ScheduledTask -TaskPath $t -ErrorAction SilentlyContinue | Enable-ScheduledTask -ErrorAction SilentlyContinue | Out-Null }
}

$Script:CatalogueWinUtil += @(
    @{
        Id = 'WU_MAJSecurite'; Categorie = 'WinUtil : mises à jour'; Niveau = 'A'; Impact = 'WinUtil'
        Verifier = @(
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' 'DeferFeatureUpdates' 1
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' 'DeferFeatureUpdatesPeriodInDays' 365
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' 'DeferQualityUpdates' 1
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' 'DeferQualityUpdatesPeriodInDays' 4
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU' 'AUOptions' 3
        )
        Nom = 'Mises à jour : réglage « Security » de WinUtil'
        Description = "Garde les mises à jour de sécurité, mais bloque les pilotes envoyés par Windows Update, reporte les nouvelles versions de Windows de 365 jours et les mises à jour de qualité de 4 jours, et te prévient avant d'installer."
        Risque = "Les correctifs arrivent avec 4 jours de retard. Tu installes toi-même les pilotes."
        Presets = @()
        Appliquer = {
            param($d)
            $wu = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate'; $au = "$wu\AU"
            Remove-ItemProperty -Path $au -Name 'NoAutoUpdate' -ErrorAction SilentlyContinue
            Set-Service -Name BITS -StartupType Manual; Set-Service -Name wuauserv -StartupType Manual; Set-Service -Name UsoSvc -StartupType Automatic
            foreach ($t in $Script:TachesMAJ) { Get-ScheduledTask -TaskPath $t -ErrorAction SilentlyContinue | Enable-ScheduledTask -ErrorAction SilentlyContinue | Out-Null }
            foreach ($p in 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\Device Metadata', 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\DriverSearching', $wu, $au) { if (-not (Test-Path $p)) { New-Item -Path $p -Force | Out-Null } }
            Set-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\Device Metadata' -Name 'PreventDeviceMetadataFromNetwork' -Type DWord -Value 1
            Set-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\DriverSearching' -Name 'DontPromptForWindowsUpdate' -Type DWord -Value 1
            Set-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\DriverSearching' -Name 'DontSearchWindowsUpdate' -Type DWord -Value 1
            Set-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\DriverSearching' -Name 'DriverUpdateWizardWuSearchEnabled' -Type DWord -Value 0
            Set-ItemProperty -Path $wu -Name 'ExcludeWUDriversInQualityUpdate' -Type DWord -Value 1
            Set-ItemProperty -Path $wu -Name 'DeferFeatureUpdates' -Type DWord -Value 1
            Set-ItemProperty -Path $wu -Name 'DeferFeatureUpdatesPeriodInDays' -Type DWord -Value 365
            Set-ItemProperty -Path $wu -Name 'DeferQualityUpdates' -Type DWord -Value 1
            Set-ItemProperty -Path $wu -Name 'DeferQualityUpdatesPeriodInDays' -Type DWord -Value 4
            Set-ItemProperty -Path $au -Name 'AUOptions' -Type DWord -Value 3
            Set-ItemProperty -Path $au -Name 'AUPowerManagement' -Type DWord -Value 0
        }
        Annuler = { param($d) Invoke-MAJParDefaut }
    }
    @{
        Id = 'WU_MAJDesactiver'; Categorie = 'WinUtil : mises à jour'; Niveau = 'C'; Impact = 'WinUtil'
        Verifier = @(
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU' 'NoAutoUpdate' 1
            VerifService 'wuauserv' 4
        )
        Nom = 'Mises à jour : DÉSACTIVER complètement'
        Description = "Arrête et désactive BITS, Windows Update et l'orchestrateur, désactive les tâches planifiées de mise à jour et vide le cache des téléchargements."
        Risque = "Plus AUCUNE mise à jour, sécurité comprise, ni signature Defender via Windows Update. À réserver à ceux qui savent exactement pourquoi."
        Presets = @()
        Appliquer = {
            param($d)
            $au = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU'
            if (-not (Test-Path $au)) { New-Item -Path $au -Force | Out-Null }
            Set-ItemProperty -Path $au -Name 'NoAutoUpdate' -Type DWord -Value 1
            Set-ItemProperty -Path $au -Name 'AUOptions' -Type DWord -Value 1
            $do = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\DeliveryOptimization\Config'
            if (-not (Test-Path $do)) { New-Item -Path $do -Force | Out-Null }
            Set-ItemProperty -Path $do -Name 'DODownloadMode' -Type DWord -Value 0
            foreach ($s in 'BITS', 'wuauserv', 'UsoSvc') { Stop-Service -Name $s -Force -ErrorAction SilentlyContinue; Set-Service -Name $s -StartupType Disabled }
            Remove-Item -Path "$env:SystemRoot\SoftwareDistribution\*" -Recurse -Force -ErrorAction SilentlyContinue
            foreach ($t in $Script:TachesMAJ) { Get-ScheduledTask -TaskPath $t -ErrorAction SilentlyContinue | Disable-ScheduledTask -ErrorAction SilentlyContinue | Out-Null }
        }
        Annuler = { param($d) Invoke-MAJParDefaut }
    }
    @{
        Id = 'WU_MAJDefaut'; Categorie = 'WinUtil : mises à jour'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Mises à jour : remettre par défaut'
        Description = "Remet Windows Update dans son état d'origine (services, tâches, stratégies). Utile si un autre outil l'a cassé."
        Risque = 'Aucune. Action ponctuelle.'
        Presets = @(); Irreversible = $true
        Appliquer = { param($d) Invoke-MAJParDefaut }
    }
    @{
        # AltTab : DisableOverlays a fait planter l'affichage de Windows (DWM) à chaque Alt+Tab dans League of Legends
        # en plein écran fenêtré (Nvidia, 2 écrans, 05/12/2026). Jamais conseillé à un joueur.
        Id = 'WU_MPOComplet'; Categorie = 'WinUtil : préférences'; Niveau = 'C'; Impact = 'WinUtil'; AltTab = $true
        Nom = 'MPO complètement désactivé (méthode forte)'
        Description = "Coupe le Multiplane Overlay avec les deux réglages connus (OverlayTestMode = 5 et DisableOverlays = 1). Avec DisableOverlays, l'affichage de Windows peut planter à chaque Alt+Tab dans un jeu (scintillement, écran noir de 2 à 3 secondes). À réserver à un PC qui ne sert pas à jouer, quand la version simple de Mes réglages ne suffit pas contre les écrans noirs."
        Risque = "L'Alt+Tab dans les jeux peut faire scintiller l'écran ou le laisser noir 2 à 3 secondes : l'affichage de Windows plante et redémarre. Si ça t'arrive, éteins ce réglage et redémarre le PC."
        Presets = @(); Redemarrage = $true
        Registre = @(
            RegVal 'HKLM:\SOFTWARE\Microsoft\Windows\Dwm' 'OverlayTestMode' 5 'DWord'
            RegVal 'HKLM:\SYSTEM\CurrentControlSet\Control\GraphicsDrivers' 'DisableOverlays' 1 'DWord'
        )
    }
    @{
        Id = 'WU_SSH'; Categorie = 'WinUtil : fonctions Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Verifier = @( VerifService 'sshd' 2 $false )
        Nom = 'Activer : serveur OpenSSH'
        Description = "Installe et démarre le serveur SSH de Windows (port 22 ouvert dans le pare-feu) pour prendre la main sur ton PC à distance en ligne de commande."
        Risque = "Ouvre un accès à distance à ton PC. À n'activer que si tu sais t'en servir."
        Presets = @()
        Appliquer = {
            param($d)
            if ((Get-WindowsCapability -Name OpenSSH.Server* -Online | Select-Object -First 1).State -ne 'Installed') {
                Get-WindowsCapability -Name OpenSSH.Server* -Online | Select-Object -First 1 | Add-WindowsCapability -Online | Out-Null
                $d.Installe = $true
            }
            Set-Service -Name sshd -StartupType Automatic; Start-Service -Name sshd
            if (-not (Get-NetFirewallRule -Name 'sshd' -ErrorAction SilentlyContinue)) {
                New-NetFirewallRule -Name sshd -DisplayName 'OpenSSH Server (sshd)' -Enabled True -Direction Inbound -Protocol TCP -Action Allow -LocalPort 22 | Out-Null
            }
        }
        Annuler = {
            param($d)
            Stop-Service -Name sshd -Force -ErrorAction SilentlyContinue
            Set-Service -Name sshd -StartupType Disabled -ErrorAction SilentlyContinue
            Remove-NetFirewallRule -Name 'sshd' -ErrorAction SilentlyContinue
            if ($d.Installe) { Get-WindowsCapability -Name OpenSSH.Server* -Online | Select-Object -First 1 | Remove-WindowsCapability -Online | Out-Null }
        }
    }
)

# DNS : un réglage par fournisseur, avec sauvegarde des DNS actuels de chaque carte réseau.
foreach ($fournisseur in @($Script:FournisseursDNS.Keys)) {
    $Script:CatalogueWinUtil += @{
        # Orange : un DNS fixe ignore celui du réseau (box, Wi-Fi d'hôtel, réseau du travail) et certains filtrent des sites.
        Id = "WU_DNS_$fournisseur"; Categorie = 'WinUtil : DNS'; Niveau = 'A'; Impact = 'WinUtil'
        Verifier = @( VerifDns $Script:FournisseursDNS[$fournisseur].Primaire )
        Nom = "DNS : $($fournisseur -replace '_', ' ')"
        Description = "Règle les cartes réseau actives sur les DNS $($fournisseur -replace '_', ' ') ($($Script:FournisseursDNS[$fournisseur].Primaire), $($Script:FournisseursDNS[$fournisseur].Secondaire)). Annuler remet exactement les DNS d'avant. N'en applique qu'un à la fois."
        Risque = 'Aucune. Les variantes « Malware », « Adult » ou « AdGuard » bloquent aussi certains sites.'
        Presets = @()
        Fournisseur = $fournisseur
        Appliquer = {
            param($d)
            $f = $Script:FournisseursDNS[$T.Fournisseur]
            $d.Avant = @()
            foreach ($carte in @(Get-NetAdapter | Where-Object { $_.Status -eq 'Up' })) {
                $v4 = @((Get-DnsClientServerAddress -InterfaceIndex $carte.ifIndex -AddressFamily IPv4 -ErrorAction SilentlyContinue).ServerAddresses)
                $v6 = @((Get-DnsClientServerAddress -InterfaceIndex $carte.ifIndex -AddressFamily IPv6 -ErrorAction SilentlyContinue).ServerAddresses)
                $d.Avant += [pscustomobject]@{ Index = $carte.ifIndex; V4 = $v4; V6 = $v6 }
                $adresses = @($f.Primaire, $f.Secondaire, $f.Primaire6, $f.Secondaire6) | Where-Object { $_ }
                Set-DnsClientServerAddress -InterfaceIndex $carte.ifIndex -ServerAddresses $adresses
            }
            Clear-DnsClientCache
        }
        Annuler = {
            param($d)
            foreach ($a in @($d.Avant)) {
                if (-not $a) { continue }
                $toutes = @(@($a.V4) + @($a.V6) | Where-Object { $_ })
                if ($toutes.Count) { Set-DnsClientServerAddress -InterfaceIndex $a.Index -ServerAddresses $toutes -ErrorAction SilentlyContinue }
                else { Set-DnsClientServerAddress -InterfaceIndex $a.Index -ResetServerAddresses -ErrorAction SilentlyContinue }
            }
            Clear-DnsClientCache
        }
    }
}

# ----- Actions ponctuelles (onglet Outils) -----
# Console = $true : lancé dans une fenêtre PowerShell séparée pour ne pas figer l'outil.
$Script:ActionsWinUtil = @(
    @{ Nom = 'Réinitialiser le réseau'; Niveau = 'A'; Info = "netsh winsock reset + ip reset (WinUtil « Network - Reset »). Redémarrage nécessaire ; tes réglages réseau manuels (IP fixe) sont perdus."; Console = $true
       Code = 'netsh winsock reset; netsh int ip reset; Write-Host "Terminé. Redémarre le PC." -ForegroundColor Green' }
    @{ Nom = 'Réparer Windows Update'; Niveau = 'A'; Info = "Arrête les services, renomme le cache, réenregistre les DLL et relance (WinUtil « Windows Update - Reset »). ATTENTION : efface aussi toutes les stratégies du registre, y compris celles posées par cet outil (Edge, télémétrie...)."; Console = $true
       Code = @'
$s = 'BITS', 'wuauserv', 'appidsvc', 'cryptsvc'
$s | ForEach-Object { Stop-Service -Name $_ -Force -ErrorAction SilentlyContinue }
Remove-Item "$env:ALLUSERSPROFILE\Application Data\Microsoft\Network\Downloader\qmgr*.dat" -ErrorAction SilentlyContinue
Rename-Item "$env:SystemRoot\SoftwareDistribution\Download" "Download.bak$(Get-Random)" -ErrorAction SilentlyContinue
Remove-Item "$env:SystemRoot\WindowsUpdate.log" -ErrorAction SilentlyContinue
Push-Location "$env:SystemRoot\System32"
'atl.dll','urlmon.dll','mshtml.dll','shdocvw.dll','browseui.dll','jscript.dll','vbscript.dll','scrrun.dll','msxml.dll','msxml3.dll','msxml6.dll','actxprxy.dll','softpub.dll','wintrust.dll','dssenh.dll','rsaenh.dll','gpkcsp.dll','sccbase.dll','slbcsp.dll','cryptdlg.dll','oleaut32.dll','ole32.dll','shell32.dll','initpki.dll','wuapi.dll','wuaueng.dll','wuaueng1.dll','wucltui.dll','wups.dll','wups2.dll','wuweb.dll','qmgr.dll','qmgrprxy.dll','wucltux.dll','muweb.dll','wuwebv.dll' | ForEach-Object { Start-Process -NoNewWindow -Wait regsvr32.exe -ArgumentList '/s', $_ }
Pop-Location
foreach ($n in 'AccountDomainSid', 'PingID', 'SusClientId') { Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate' -Name $n -ErrorAction SilentlyContinue }
foreach ($k in 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Policies', 'HKCU:\Software\Microsoft\WindowsSelfHost', 'HKCU:\Software\Policies', 'HKLM:\Software\Microsoft\Policies', 'HKLM:\Software\Microsoft\Windows\CurrentVersion\Policies', 'HKLM:\Software\Microsoft\Windows\CurrentVersion\WindowsStore\WindowsUpdate', 'HKLM:\Software\Microsoft\WindowsSelfHost', 'HKLM:\Software\Policies', 'HKLM:\Software\WOW6432Node\Microsoft\Policies', 'HKLM:\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Policies') { Remove-Item -Path $k -Recurse -Force -ErrorAction SilentlyContinue }
netsh winsock reset
Get-BitsTransfer -AllUsers -ErrorAction SilentlyContinue | Remove-BitsTransfer -ErrorAction SilentlyContinue
Set-Service BITS -StartupType Manual; Set-Service wuauserv -StartupType Manual; Set-Service cryptsvc -StartupType Automatic
$s | ForEach-Object { Start-Service -Name $_ -ErrorAction SilentlyContinue }
Write-Host "Terminé. Redémarre le PC." -ForegroundColor Green
'@ }
    @{ Nom = 'Serveur de temps pool.ntp.org'; Niveau = 'S'; Info = "Remplace time.windows.com par pool.ntp.org pour une heure plus précise (WinUtil « NTP Server »)."; Console = $true
       Code = 'Start-Service w32time; w32tm /config /update /manualpeerlist:"pool.ntp.org,0x8" /syncfromflags:MANUAL; Restart-Service w32time; w32tm /resync; Write-Host "Terminé." -ForegroundColor Green' }
    @{ Nom = 'Installer ou réparer winget'; Niveau = 'S'; Info = "Installe le module officiel Microsoft.WinGet.Client (PowerShell Gallery) puis répare winget. Nécessaire pour l'onglet Logiciels sur LTSC."; Console = $true
       Code = 'Install-PackageProvider -Name NuGet -Force | Out-Null; Install-Module -Name Microsoft.WinGet.Client -Force; Repair-WinGetPackageManager -AllUsers -Latest; Write-Host "Terminé. Relance l''outil pour utiliser l''onglet Logiciels." -ForegroundColor Green' }
    @{ Nom = 'Vérifier et réparer Windows (SFC + DISM)'; Niveau = 'S'; Info = "chkdsk en lecture, SFC et DISM (WinUtil « System Corruption Scan »). 10 à 30 minutes."; Console = $true
       Code = 'Write-Progress -Activity "Réparation" -Status "Vérification du disque (chkdsk)"; chkdsk $env:SystemDrive /scan; Write-Progress -Activity "Réparation" -Status "Vérification des fichiers de Windows (SFC)"; sfc /scannow; Write-Progress -Activity "Réparation" -Status "Réparation de l''image de Windows (DISM)"; DISM /Online /Cleanup-Image /RestoreHealth; Write-Progress -Activity "Réparation" -Status "Nouvelle vérification des fichiers (SFC)"; sfc /scannow; Write-Host "Terminé." -ForegroundColor Green' }
    @{ Nom = 'AutoLogon (Sysinternals)'; Niveau = 'A'; Info = "Télécharge Autologon depuis live.sysinternals.com (Microsoft), vérifie sa signature numérique et l'ouvre : ta session s'ouvre sans mot de passe. Quiconque allume le PC entre dans ta session."; Console = $true
       Code = '$d = Join-Path $env:ProgramData "Tweakium\outils"; New-Item -ItemType Directory -Path $d -Force | Out-Null; $f = Join-Path $d "Autologon.exe"; $t = Join-Path $d "Autologon-verif.exe"; [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12; Invoke-WebRequest -Uri "https://live.sysinternals.com/Autologon.exe" -OutFile $t -UseBasicParsing; $s = Get-AuthenticodeSignature -LiteralPath $t; if ($s.Status -ne "Valid" -or $s.SignerCertificate.Subject -notmatch "(^|,\s*)O=Microsoft Corporation(,|$)") { Remove-Item -LiteralPath $t -Force; throw "Signature numérique invalide ($($s.Status)) : fichier rejeté." }; Move-Item -LiteralPath $t -Destination $f -Force; Write-Host "Autologon : signature de Microsoft valide." -ForegroundColor Green; Start-Process -FilePath $f -ArgumentList "/accepteula"' }
    @{ Nom = 'O&O ShutUp10++'; Niveau = 'A'; Info = "Télécharge O&O ShutUp10++ depuis le site officiel oo-software.com, vérifie sa signature numérique et le lance. Ses réglages rouges cassent des choses : reste sur les recommandés."; Console = $true
       Code = '$d = Join-Path $env:ProgramData "Tweakium\outils"; New-Item -ItemType Directory -Path $d -Force | Out-Null; $f = Join-Path $d "OOSU10.exe"; $t = Join-Path $d "OOSU10-verif.exe"; [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12; Invoke-WebRequest -Uri "https://dl5.oo-software.com/files/ooshutup10/OOSU10.exe" -OutFile $t -UseBasicParsing; $s = Get-AuthenticodeSignature -LiteralPath $t; if ($s.Status -ne "Valid" -or $s.SignerCertificate.Subject -notmatch "(^|,\s*)O=O&O Software") { Remove-Item -LiteralPath $t -Force; throw "Signature numérique invalide ($($s.Status)) : fichier rejeté." }; Move-Item -LiteralPath $t -Destination $f -Force; Write-Host "O&O ShutUp10++ : signature d''O&O Software valide." -ForegroundColor Green; Start-Process -FilePath $f' }
    @{ Nom = 'Profil PowerShell de Chris Titus'; Niveau = 'A'; Info = "Copie la commande officielle qui installe le profil PowerShell 7 de l'auteur de WinUtil et ouvre sa page GitHub : colle-la dans PowerShell 7 (Terminal). Tweakium ne lance jamais lui-même un script venu d'Internet."; Console = $true
       Code = 'Set-Clipboard -Value "irm https://github.com/ChrisTitusTech/powershell-profile/raw/main/setup.ps1 | iex"; Start-Process -FilePath explorer.exe -ArgumentList "https://github.com/ChrisTitusTech/powershell-profile"; Write-Host "Commande copiée. Ouvre PowerShell 7 (Terminal), colle-la (clic droit) puis Entrée. Sa page GitHub vient de s''ouvrir." -ForegroundColor Green' }
    @{ Nom = 'WinUtil d''origine (MicroWin, création d''ISO)'; Niveau = 'A'; Info = "Copie la commande officielle de WinUtil (christitus.com/win) et ouvre sa page GitHub : colle-la dans Terminal (administrateur) pour MicroWin (ISO Windows allégée), en anglais. Tweakium ne lance jamais lui-même un script venu d'Internet."; Console = $true
       Code = 'Set-Clipboard -Value "irm https://christitus.com/win | iex"; Start-Process -FilePath explorer.exe -ArgumentList "https://github.com/ChrisTitusTech/winutil"; Write-Host "Commande copiée. Clic droit sur le bouton Démarrer > Terminal (administrateur), colle-la puis Entrée. La page de WinUtil vient de s''ouvrir." -ForegroundColor Green' }
)

$Script:PanneauxWindows = @(
    @{ Nom = 'Gestion de l''ordinateur'; Cmd = 'compmgmt.msc' }, @{ Nom = 'Panneau de configuration'; Cmd = 'control' },
    @{ Nom = 'Souris'; Cmd = 'main.cpl' }, @{ Nom = 'Connexions réseau'; Cmd = 'ncpa.cpl' }, @{ Nom = 'Options d''alimentation'; Cmd = 'powercfg.cpl' },
    @{ Nom = 'Imprimantes'; Cmd = 'shell:::{A8A91A66-3A7D-4424-8D24-04E180695C7A}' }, @{ Nom = 'Programmes et fonctionnalités'; Cmd = 'appwiz.cpl' },
    @{ Nom = 'Région'; Cmd = 'intl.cpl' }, @{ Nom = 'Sécurité et maintenance'; Cmd = 'wscui.cpl' }, @{ Nom = 'Son'; Cmd = 'mmsys.cpl' },
    @{ Nom = 'Propriétés système'; Cmd = 'sysdm.cpl' }, @{ Nom = 'Date et heure'; Cmd = 'timedate.cpl' }, @{ Nom = 'Pare-feu Windows'; Cmd = 'firewall.cpl' },
    @{ Nom = 'Restauration du système'; Cmd = 'rstrui.exe' }
)
