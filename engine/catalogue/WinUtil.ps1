# Généré automatiquement depuis ChrisTitusTech/winutil (MIT, Copyright (c) 2022 CT Tech Group LLC).
# Les scripts InvokeScript/UndoScript sont repris de WinUtil ; noms et descriptions traduits en français.
$Script:CatalogueWinUtil = @(
    @{
        Id = 'WU_WPFTweaksActivity'; Categorie = 'WinUtil : essentiels'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Couper l''historique d''activité'
        Description = 'Windows n''enregistre ni n''envoie plus la liste de ce que tu ouvres. Le presse-papiers Win+V continue de marcher.'
        Risque = 'Aucune.'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\System' 'EnableActivityFeed' 1 'DWord'
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\System' 'PublishUserActivities' 0 'DWord'
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\System' 'UploadUserActivities' 0 'DWord'
        )
    }
    @{
        Id = 'WU_WPFTweaksHiber'; Categorie = 'WinUtil : essentiels'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Désactiver la veille prolongée'
        Description = 'Supprime hiberfil.sys et coupe le démarrage rapide : chaque arrêt est un vrai arrêt.'
        Risque = 'Démarrage un peu plus long.'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\System\CurrentControlSet\Control\Session Manager\Power' 'HibernateEnabled' 0 'DWord'
            RegVal 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FlyoutMenuSettings' 'ShowHibernateOption' 0 'DWord'
        )
        Appliquer = {
            param($d)
powercfg.exe /hibernate off
        }
        Annuler = {
            param($d)
powercfg.exe /hibernate on
        }
        Redemarrage = $true
    }
    @{
        Id = 'WU_WPFTweaksWidget'; Categorie = 'WinUtil : essentiels'; Niveau = 'S'; Impact = 'WinUtil'
        Verifier = @( VerifAppx 'MicrosoftWindows.Client.WebExperience' $false )
        Nom = 'Supprimer les widgets'
        Description = 'Désinstalle les widgets de la barre des tâches. Sur LTSC, déjà absents.'
        Risque = 'Pas d''annulation automatique (réinstallation via le Store).'
        Presets = @()
        Appliquer = {
            param($d)

      # Sometimes if you dont stop the Widgets process the removal may fail

      Get-Process *Widget* | Stop-Process
      Get-AppxPackage Microsoft.WidgetsPlatformRuntime -AllUsers | Remove-AppxPackage -AllUsers
      Get-AppxPackage MicrosoftWindows.Client.WebExperience -AllUsers | Remove-AppxPackage -AllUsers

      Invoke-WinUtilExplorerUpdate -action "restart"
      Write-Host "Removed widgets"
      
        }
        Irreversible = $true
        Explorateur = $true
    }
    @{
        Id = 'WU_WPFTweaksRevertStartMenu'; Categorie = 'WinUtil : essentiels'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Ancien menu Démarrer (avant 25H2)'
        Description = 'Remet l''ancienne disposition du menu Démarrer sur les versions qui ont reçu la nouvelle. Ne marche plus sur les versions récentes.'
        Risque = 'Peut n''avoir aucun effet.'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SYSTEM\ControlSet001\Control\FeatureManagement\Overrides\8\3036241548' 'EnabledState' 1 'DWord'
        )
    }
    @{
        Id = 'WU_WPFTweaksDisableStoreSearch'; Categorie = 'WinUtil : essentiels'; Niveau = 'S'; Impact = 'WinUtil'
        # Déjà fait aussi quand l'interrupteur « Microsoft Store » de Paramètres > Confidentialité > Rechercher est coupé
        # (Windows 11 24H2 et 25H2 depuis septembre 2026 ; valeur ajoutée par la veille du 02/01/2027, Win11Debloat #994).
        Verifier = @( VerifOu (VerifAcl '%LOCALAPPDATA%\Packages\Microsoft.WindowsStore_8wekyb3d8bbwe\LocalState') (RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\SearchSettings' 'IsStoreSuggestionsEnabled' 0) )
        VerifierAussi = @( VerifAcl '%LOCALAPPDATA%\Packages\Microsoft.WindowsStore_8wekyb3d8bbwe\LocalState\store.db' )   # ancienne façon (store.db seul)
        Nom = 'Pas d''applis du Store dans la recherche'
        Description = 'Coupe l''interrupteur « Microsoft Store » des suggestions de la recherche (Windows 11 récents), et bloque l''accès aux fichiers de suggestions du Store (store*.db) et la création de nouveaux fichiers dans son dossier, pour qu''aucune appli recommandée n''apparaisse dans la recherche.'
        Risque = 'Peut gêner d''autres fonctions du Store (sans Store sur LTSC, sans effet).'
        Presets = @()
        Appliquer = {
            param($d)
Set-WinUtilStoreSearch
        }
        Annuler = {
            param($d)
Set-WinUtilStoreSearch -Undo
# Ancienne version de ce réglage (store.db seul, sans droits gardés) : on retire aussi ce refus-là.
$ancien = "$Env:LocalAppData\Packages\Microsoft.WindowsStore_8wekyb3d8bbwe\LocalState\store.db"
if (Test-Path -LiteralPath $ancien) { icacls $ancien /remove:d *S-1-1-0 | Out-Null }
        }
    }
    @{
        Id = 'WU_WPFTweaksLocation'; Categorie = 'WinUtil : essentiels'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Couper la localisation'
        Description = 'Désactive le service de localisation et la mise à jour des cartes.'
        Risque = 'Plus de fuseau horaire automatique par position.'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\location' 'Value' 'Deny' 'String'
            RegVal 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Sensor\Overrides\{BFA794E4-F964-4FDB-90F6-51056BFE4B44}' 'SensorPermissionState' 0 'DWord'
            RegVal 'HKLM:\SYSTEM\Maps' 'AutoUpdateEnabled' 0 'DWord'
        )
        Services = @( @{ Nom = 'lfsvc'; Start = 4 } )
    }
    @{
        Id = 'WU_WPFTweaksServices'; Categorie = 'WinUtil : essentiels'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Services en manuel (liste WinUtil)'
        Description = 'Passe 5 services en manuel ou désactivé : fichiers hors connexion, télémétrie, cartes, stockage et partage de connexion. Pour choisir service par service, utilise l''onglet Services.'
        Risque = 'Le point d''accès mobile ne marche plus.'
        Presets = @()
        Services = @( @{ Nom = 'CscService'; Start = 4 }, @{ Nom = 'DiagTrack'; Start = 4 }, @{ Nom = 'MapsBroker'; Start = 3 }, @{ Nom = 'StorSvc'; Start = 3 }, @{ Nom = 'SharedAccess'; Start = 4 } )
    }
    @{
        Id = 'WU_WPFTweaksSvcHostSplitting'; Categorie = 'WinUtil : avancés (prudence)'; Niveau = 'A'; Impact = 'WinUtil'
        Verifier = @( ((RegVal 'HKLM:\SYSTEM\CurrentControlSet\Control' 'SvcHostSplitThresholdInKB' 0) + @{ Min = 'RAMKO' }) )   # seuil au-dessus de la mémoire du PC
        Nom = 'Regrouper les svchost'
        Description = 'Regroupe les services dans moins de processus svchost.exe pour économiser un peu de RAM. Pensé pour 12 Go de RAM ou moins.'
        Risque = 'Inutile avec 16 Go ou plus ; un service qui plante peut entraîner les autres ; peut gêner les services Xbox.'
        Presets = @()
        Appliquer = {
            param($d)

      # A threshold above the physical memory disables svchost service splitting
      $Memory = (Get-CimInstance Win32_PhysicalMemory | Measure-Object Capacity -Sum).Sum / 1KB
      Set-ItemProperty -Path "HKLM:\SYSTEM\CurrentControlSet\Control" -Name SvcHostSplitThresholdInKB -Value $Memory -Type DWord
      
        }
        Annuler = {
            param($d)

      # Windows client default (0x380000): splitting back on
      Set-ItemProperty -Path "HKLM:\SYSTEM\CurrentControlSet\Control" -Name SvcHostSplitThresholdInKB -Value 3670016 -Type DWord -Force
      
        }
        Redemarrage = $true
    }
    @{
        Id = 'WU_WPFTweaksBraveDebloat'; Categorie = 'WinUtil : avancés (prudence)'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Alléger Brave'
        Description = 'Coupe les récompenses, l''IA Leo, le portefeuille crypto et le VPN de Brave.'
        Risque = 'Aucune si tu n''utilises pas ces fonctions.'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SOFTWARE\Policies\BraveSoftware\Brave' 'BraveRewardsDisabled' 1 'DWord'
            RegVal 'HKLM:\SOFTWARE\Policies\BraveSoftware\Brave' 'BraveWalletDisabled' 1 'DWord'
            RegVal 'HKLM:\SOFTWARE\Policies\BraveSoftware\Brave' 'BraveVPNDisabled' 1 'DWord'
            RegVal 'HKLM:\SOFTWARE\Policies\BraveSoftware\Brave' 'BraveAIChatEnabled' 0 'DWord'
            RegVal 'HKLM:\SOFTWARE\Policies\BraveSoftware\Brave' 'BraveStatsPingEnabled' 0 'DWord'
            RegVal 'HKLM:\SOFTWARE\Policies\BraveSoftware\Brave' 'BraveNewsDisabled' 1 'DWord'
            RegVal 'HKLM:\SOFTWARE\Policies\BraveSoftware\Brave' 'BraveTalkDisabled' 1 'DWord'
            RegVal 'HKLM:\SOFTWARE\Policies\BraveSoftware\Brave' 'TorDisabled' 1 'DWord'
            RegVal 'HKLM:\SOFTWARE\Policies\BraveSoftware\Brave' 'BraveP3AEnabled' 0 'DWord'
            RegVal 'HKLM:\SOFTWARE\Policies\BraveSoftware\Brave' 'UrlKeyedAnonymizedDataCollectionEnabled' 0 'DWord'
            RegVal 'HKLM:\SOFTWARE\Policies\BraveSoftware\Brave' 'SafeBrowsingExtendedReportingEnabled' 0 'DWord'
            RegVal 'HKLM:\SOFTWARE\Policies\BraveSoftware\Brave' 'MetricsReportingEnabled' 0 'DWord'
        )
    }
    @{
        Id = 'WU_WPFTweaksDisableWarningForUnsignedRdp'; Categorie = 'WinUtil : avancés (prudence)'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Pas d''alerte pour les fichiers RDP non signés'
        Description = 'Supprime l''avertissement quand tu ouvres un fichier .rdp non signé.'
        Risque = 'Un fichier .rdp piégé s''ouvre sans alerte.'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows NT\Terminal Services\Client' 'RedirectionWarningDialogVersion' 1 'DWord'
            RegVal 'HKCU:\SOFTWARE\Microsoft\Terminal Server Client' 'RdpLaunchConsentAccepted' 1 'DWord'
        )
    }
    @{
        Id = 'WU_WPFTweaksEdgeDebloat'; Categorie = 'WinUtil : avancés (prudence)'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Alléger Edge (version WinUtil)'
        Description = 'Coupe télémétrie, achats, récompenses, collections et popups d''Edge par stratégies.'
        Risque = 'Edge affiche « géré par votre organisation ».'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\EdgeUpdate' 'CreateDesktopShortcutDefault' 0 'DWord'
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'PersonalizationReportingEnabled' 0 'DWord'
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge\ExtensionInstallBlocklist' '1' 'ofefcgjbeghpigppfmkologfjadafddi' 'String'
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'ShowRecommendationsEnabled' 0 'DWord'
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'HideFirstRunExperience' 1 'DWord'
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'UserFeedbackAllowed' 0 'DWord'
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'ConfigureDoNotTrack' 1 'DWord'
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'AlternateErrorPagesEnabled' 0 'DWord'
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'EdgeCollectionsEnabled' 0 'DWord'
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'EdgeShoppingAssistantEnabled' 0 'DWord'
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'MicrosoftEdgeInsiderPromotionEnabled' 0 'DWord'
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'ShowMicrosoftRewards' 0 'DWord'
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'WebWidgetAllowed' 0 'DWord'
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'DiagnosticData' 0 'DWord'
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'EdgeAssetDeliveryServiceEnabled' 0 'DWord'
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'WalletDonationEnabled' 0 'DWord'
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' 'DefaultBrowserSettingsCampaignEnabled' 0 'DWord'
        )
    }
    @{
        Id = 'WU_WPFTweaksConsumerFeatures'; Categorie = 'WinUtil : essentiels'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Pas d''applis promues'
        Description = 'Empêche l''installation automatique d''applis sponsorisées et réduit les suggestions.'
        Risque = 'Aucune.'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\CloudContent' 'DisableWindowsConsumerFeatures' 1 'DWord'
        )
    }
    @{
        Id = 'WU_WPFTweaksTelemetry'; Categorie = 'WinUtil : essentiels'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Couper la télémétrie (version WinUtil)'
        Description = 'Coupe la télémétrie, l''identifiant publicitaire, les demandes d''avis, la collecte de saisie et la télémétrie de PowerShell 7. Désactive aussi DiagTrack et le service de rapports d''erreurs (WerSvc).'
        Risque = 'Moins de traces en cas de plantage.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo' 'Enabled' 0 'DWord'
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Privacy' 'TailoredExperiencesWithDiagnosticDataEnabled' 0 'DWord'
            RegVal 'HKCU:\Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy' 'HasAccepted' 0 'DWord'
            RegVal 'HKCU:\Software\Microsoft\Input\TIPC' 'Enabled' 0 'DWord'
            RegVal 'HKCU:\Software\Microsoft\InputPersonalization' 'RestrictImplicitInkCollection' 1 'DWord'
            RegVal 'HKCU:\Software\Microsoft\InputPersonalization' 'RestrictImplicitTextCollection' 1 'DWord'
            RegVal 'HKCU:\Software\Microsoft\InputPersonalization\TrainedDataStore' 'HarvestContacts' 0 'DWord'
            RegVal 'HKCU:\Software\Microsoft\Personalization\Settings' 'AcceptedPrivacyPolicy' 0 'DWord'
            RegVal 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\DataCollection' 'AllowTelemetry' 0 'DWord'
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced' 'Start_TrackProgs' 0 'DWord'
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\System' 'PublishUserActivities' 0 'DWord'
            RegVal 'HKCU:\Software\Microsoft\Siuf\Rules' 'NumberOfSIUFInPeriod' 0 'DWord'
            RegVal 'HKCU:\Software\Microsoft\Siuf\Rules' 'PeriodInNanoSeconds' $null 'Supprimer'
        )
        Services = @( @{ Nom = 'diagtrack'; Start = 4 }, @{ Nom = 'WerSvc'; Start = 4 } )
        Appliquer = {
            param($d)

      # Tweakium : WinUtil coupe aussi l'envoi des échantillons de Defender (Set-MpPreference -SubmitSamplesConsent 2),
      # ce qui coupe le blocage dès la première détection. C'est maintenant une ligne à part, orange et hors des profils
      # (W11D_EnvoiEchantillons, Veille.ps1). SansDefender : cette télémétrie-là n'a pas touché à Defender.
      $d.SansDefender = $true

      # Disable PowerShell 7 telemetry
      [Environment]::SetEnvironmentVariable('POWERSHELL_TELEMETRY_OPTOUT', '1', 'Machine')
      
        }
        Annuler = {
            param($d)

      # Tweakium : appliquée avant le 26/12, la télémétrie coupait aussi l'envoi des échantillons. Au chargement, cet envoi
      # passe à sa ligne à part (Update-EtatEchantillonsDefender) ; sinon (état d'avant sans cette reprise), on le remet ici.
      if (-not $d.SansDefender -and -not $Script:Etat.ContainsKey('W11D_EnvoiEchantillons')) {
      # Enable Defender Auto Sample Submission
      try {
          Set-MpPreference -SubmitSamplesConsent 1 -ErrorAction Stop
      } catch {
          # Skip Defender error 0x800106ba when its service is unavailable; other errors must fail.
          if ($_.Exception.Message -notmatch '\b0x800106ba\b' -and $_.Exception.HResult -ne 0x800106BA) {
              throw
          }
          Write-Warning 'Defender sample submission preference could not be restored; Defender may be unavailable or disabled.'
          Write-WinUtilLog -Level 'WARN' -Component 'Script' -Message 'Defender sample submission preference could not be restored; Defender may be unavailable or disabled.'
      }
      }

      # Enable PowerShell 7 telemetry
      [Environment]::SetEnvironmentVariable('POWERSHELL_TELEMETRY_OPTOUT', '', 'Machine')
      
        }
    }
    @{
        Id = 'WU_WPFTweaksDeliveryOptimization'; Categorie = 'WinUtil : essentiels'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Ne pas partager les mises à jour'
        Description = 'Windows ne renvoie plus les mises à jour à d''autres PC.'
        Risque = 'Aucune.'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization' 'DODownloadMode' 0 'DWord'
        )
    }
    @{
        Id = 'WU_WPFTweaksRemoveEdge'; Categorie = 'WinUtil : avancés (prudence)'; Niveau = 'C'; Impact = 'WinUtil'
        Verifier = @( VerifFichier '%ProgramFiles(x86)%\Microsoft\Edge\Application\msedge.exe' $false )
        Nom = 'Désinstaller Edge'
        Description = 'Désinstalle Microsoft Edge au niveau système. WinUtil garde WebView2, mais certaines applis qui ouvrent des liens ou des pages web via Edge peuvent mal marcher.'
        Risque = 'Pour annuler, Edge est réinstallé avec winget (si winget est présent).'
        Presets = @()
        Appliquer = {
            param($d)

      $EdgeAppDir = "$Env:ProgramFiles (x86)\Microsoft\Edge\Application"
      $Path = $null
      if (Test-Path -LiteralPath $EdgeAppDir -ErrorAction Stop) {
          $InstallerPattern = Join-Path $EdgeAppDir "*\Installer\setup.exe"
          if (Test-Path -Path $InstallerPattern -ErrorAction Stop) {
              $Path = Resolve-Path -Path $InstallerPattern -ErrorAction Stop | Select-Object -Last 1
          }
      }

      if ($Path) {
          New-Item -Path "$Env:SystemRoot\SystemApps\Microsoft.MicrosoftEdge_8wekyb3d8bbwe\MicrosoftEdge.exe" -Force
          Start-Process -FilePath $Path -ArgumentList "--uninstall --system-level --force-uninstall --delete-profile" -Wait
          Write-Host "Microsoft Edge was removed"
      } else {
          Write-Host "Microsoft Edge is not installed"
      }
      
        }
        Annuler = {
            param($d)

      Write-Host "Installing Microsoft Edge..."
      winget install Microsoft.Edge --source winget
      
        }
    }
    @{
        Id = 'WU_WPFTweaksDisableBitLocker'; Categorie = 'WinUtil : essentiels'; Niveau = 'A'; Impact = 'WinUtil'
        Verifier = @( VerifWmi 'root\CIMV2\Security\MicrosoftVolumeEncryption' "SELECT ConversionStatus FROM Win32_EncryptableVolume WHERE DriveLetter='%SystemDrive%'" 'ConversionStatus' 0 $true )
        Nom = 'Désactiver BitLocker'
        Description = 'Déchiffre le disque système s''il est chiffré par BitLocker.'
        Risque = 'Ton disque n''est plus chiffré (quiconque prend le disque peut le lire). Le déchiffrement prend du temps.'
        Presets = @()
        Appliquer = {
            param($d)

      $bitLockerVolume = Get-BitLockerVolume -MountPoint $Env:SystemDrive -ErrorAction Stop

      if ($bitLockerVolume.VolumeStatus -eq 'FullyDecrypted') {
          Write-Host "BitLocker is already disabled on $($Env:SystemDrive)."
      } else {
          Disable-BitLocker -MountPoint $Env:SystemDrive -ErrorAction Stop
      }
      
        }
        Annuler = {
            param($d)
Enable-BitLocker -MountPoint $Env:SystemDrive
        }
    }
    @{
        Id = 'WU_WPFTweaksUTC'; Categorie = 'WinUtil : avancés (prudence)'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Horloge en UTC (double démarrage Linux)'
        Description = 'Windows lit l''horloge du BIOS en UTC, comme Linux. Utile seulement en double démarrage avec Linux.'
        Risque = 'Sans Linux, l''heure peut être décalée de 1 h au démarrage.'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SYSTEM\CurrentControlSet\Control\TimeZoneInformation' 'RealTimeIsUniversal' 1 'QWord'
        )
        Redemarrage = $true
    }
    @{
        Id = 'WU_WPFTweaksRemoveOneDrive'; Categorie = 'WinUtil : avancés (prudence)'; Niveau = 'A'; Impact = 'WinUtil'
        Verifier = @(
            VerifFichier '%LOCALAPPDATA%\Microsoft\OneDrive\OneDrive.exe' $false
            VerifFichier '%ProgramFiles%\Microsoft OneDrive\OneDrive.exe' $false
            VerifFichier '%ProgramFiles(x86)%\Microsoft OneDrive\OneDrive.exe' $false
        )
        Nom = 'Désinstaller OneDrive'
        Description = 'Désinstalle OneDrive en protégeant d''abord tes fichiers OneDrive locaux.'
        Risque = 'Plus de synchronisation OneDrive. Annulation : réinstaller OneDrive.'
        Presets = @()
        Appliquer = {
            param($d)

      $OneDriveSetupPath = $null
      $OneDriveStagingDir = $null
      if (-not [string]::IsNullOrWhiteSpace($Env:SystemRoot)) {
          $OneDriveSetupPath = @(
              (Join-Path $Env:SystemRoot "System32\OneDriveSetup.exe"),
              (Join-Path $Env:SystemRoot "SysWOW64\OneDriveSetup.exe")
          ) | Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | Select-Object -First 1
      }

      try {
          if (-not $OneDriveSetupPath -and -not [string]::IsNullOrWhiteSpace($Env:SystemRoot) -and -not [string]::IsNullOrWhiteSpace($Env:LocalAppData)) {
              $PerUserOneDriveRoot = Join-Path $Env:LocalAppData "Microsoft\OneDrive"
              if (Test-Path -LiteralPath $PerUserOneDriveRoot -PathType Container) {
                  $PerUserCandidates = @(Get-ChildItem -LiteralPath $PerUserOneDriveRoot -Directory -ErrorAction SilentlyContinue |
                      Where-Object { $v = $null; [version]::TryParse($_.Name, [ref]$v) } |
                      Sort-Object { [version]$_.Name } -Descending |
                      ForEach-Object { Join-Path $_.FullName "OneDriveSetup.exe" } |
                      Where-Object { Test-Path -LiteralPath $_ -PathType Leaf })

                  if ($PerUserCandidates.Count -gt 0) {
                      $OneDriveStagingDir = Join-Path $Env:SystemRoot ("Temp\WinUtil_OneDriveSetup_" + [guid]::NewGuid().ToString('N'))
                      [System.IO.Directory]::CreateDirectory($OneDriveStagingDir) | Out-Null
                      $StagingAcl = [System.Security.AccessControl.DirectorySecurity]::new()
                      $StagingAcl.SetSecurityDescriptorSddlForm('D:P(A;OICI;FA;;;SY)(A;OICI;FA;;;BA)', [System.Security.AccessControl.AccessControlSections]::Access)
                      Set-Acl -LiteralPath $OneDriveStagingDir -AclObject $StagingAcl -ErrorAction Stop

                      $StagedSetupPath = Join-Path $OneDriveStagingDir "OneDriveSetup.exe"
                      foreach ($Candidate in $PerUserCandidates) {
                          try {
                              Copy-Item -LiteralPath $Candidate -Destination $StagedSetupPath -Force -ErrorAction Stop
                              $sig = Get-AuthenticodeSignature -LiteralPath $StagedSetupPath -ErrorAction SilentlyContinue
                              if ($sig -and $sig.Status -eq 'Valid' -and $sig.SignerCertificate -and $sig.SignerCertificate.Subject -match '(^|,\s*)CN=Microsoft Corporation(,|$)') {
                                  $OneDriveSetupPath = $StagedSetupPath
                                  break
                              }
                          } catch {
                              Write-Warning "Skipping OneDrive uninstaller candidate '$Candidate': $($_.Exception.Message)"
                          }
                          if (Test-Path -LiteralPath $StagedSetupPath -PathType Leaf) {
                              try {
                                  [System.IO.File]::SetAttributes($StagedSetupPath, [System.IO.FileAttributes]::Normal)
                                  [System.IO.File]::Delete($StagedSetupPath)
                              } catch { }
                          }
                      }
                  }
              }
          }

          if ($OneDriveSetupPath) {
              $OneDrivePath = $Env:OneDrive
              $OneDriveFolderExists = -not [string]::IsNullOrWhiteSpace($OneDrivePath) -and (Test-Path -LiteralPath $OneDrivePath -PathType Container -ErrorAction Stop)

              if ($OneDriveFolderExists) {
                  $OneDriveAcl = Get-Acl -LiteralPath $OneDrivePath -ErrorAction Stop
              } else {
                  Write-Host "OneDrive folder is already absent; skipping folder permissions and cleanup."
              }

              try {
                  if ($OneDriveFolderExists) {
                      # Protect user files while the uninstaller runs.
                      icacls $OneDrivePath /deny "*S-1-5-32-544:(D,DC)"
                      if ($LASTEXITCODE -ne 0) { throw "Unable to protect the OneDrive folder (icacls exit code $LASTEXITCODE)." }
                  }

                  Write-Host "Uninstalling OneDrive..."
                  Start-Process -FilePath $OneDriveSetupPath -ArgumentList '/uninstall' -Wait -ErrorAction Stop

                  # Some of OneDrive files use explorer, and OneDrive uses FileCoAuth
                  Write-Host "Removing leftover OneDrive Files..."

                  Get-Process -ErrorAction Stop | Where-Object ProcessName -eq 'FileCoAuth' -ErrorAction Stop | Stop-Process -ErrorAction Stop
                  Get-Process -ErrorAction Stop | Where-Object ProcessName -eq 'Explorer' -ErrorAction Stop | Stop-Process -ErrorAction Stop

                  $OneDriveLeftovers = @("$Env:LocalAppData\Microsoft\OneDrive", "$Env:ProgramData\Microsoft OneDrive")
                  foreach ($LeftoverPath in $OneDriveLeftovers) {
                      if (Test-Path -LiteralPath $LeftoverPath -ErrorAction Stop) {
                          Remove-Item -LiteralPath $LeftoverPath -Recurse -Force -ErrorAction Stop
                      }
                  }
              } finally {
                  if ($OneDriveFolderExists) {
                      # Restore access even when uninstall or leftover cleanup fails.
                      Set-Acl -LiteralPath $OneDrivePath -AclObject $OneDriveAcl -ErrorAction Stop
                  }
              }

              if ($OneDriveFolderExists -and -not (Get-ChildItem -LiteralPath $OneDrivePath -Force -ErrorAction Stop)) {
                  # Refuse to delete if files appeared after the emptiness check.
                  [System.IO.Directory]::Delete($OneDrivePath, $false)
                  [Environment]::SetEnvironmentVariable('OneDrive', $null, 'User')
              }
          } else {
              Write-Host "OneDriveSetup.exe not found; skipping uninstaller and leftover cleanup."
          }
      } finally {
          if ($OneDriveStagingDir -and (Test-Path -LiteralPath $OneDriveStagingDir -PathType Container)) {
              try {
                  foreach ($StagedEntry in [System.IO.Directory]::EnumerateFiles($OneDriveStagingDir, '*', [System.IO.SearchOption]::AllDirectories)) {
                      [System.IO.File]::SetAttributes($StagedEntry, [System.IO.FileAttributes]::Normal)
                  }
                  [System.IO.Directory]::Delete($OneDriveStagingDir, $true)
              } catch {
                  Write-Warning "Unable to remove temporary OneDrive staging directory '$OneDriveStagingDir': $($_.Exception.Message)"
              }
          }
      }

      # OneSyncSvc is a per-user template; Get-Service only exposes user instances.
      # Skip the operation if this Windows installation has no template.
      if (Test-Path -LiteralPath 'HKLM:\SYSTEM\CurrentControlSet\Services\OneSyncSvc') {
          Set-Service -Name OneSyncSvc -StartupType Disabled
      }
      
        }
        Annuler = {
            param($d)

      Write-Host "Installing OneDrive"
      winget install Microsoft.Onedrive --source winget

      # Enable OneSyncSvc when the per-user service template exists
      if (Test-Path -LiteralPath 'HKLM:\SYSTEM\CurrentControlSet\Services\OneSyncSvc') {
          Set-Service -Name OneSyncSvc -StartupType Automatic
      }
      
        }
    }
    @{
        Id = 'WU_WPFTweaksRemoveHomeAndGallery'; Categorie = 'WinUtil : avancés (prudence)'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Retirer Accueil et Galerie de l''explorateur'
        Description = 'L''explorateur s''ouvre sur Ce PC, sans Accueil ni Galerie.'
        Risque = 'Aucune.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\Software\Classes\CLSID\{f874310e-b6b7-47dc-bc84-b9e6b38f5903}' 'System.IsPinnedToNameSpaceTree' 0 'DWord'
            RegVal 'HKCU:\Software\Classes\CLSID\{e88865ea-0e1c-4e20-9aa6-edcd0212c87c}' 'System.IsPinnedToNameSpaceTree' 0 'DWord'
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced' 'LaunchTo' 1 'DWord'
        )
    }
    @{
        Id = 'WU_WPFTweaksDisplay'; Categorie = 'WinUtil : avancés (prudence)'; Niveau = 'S'; Impact = 'WinUtil'
        # « Ajuster afin d'obtenir les meilleures performances » de Windows compte aussi.
        VerifierAussi = @( RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects' 'VisualFXSetting' 2 )
        Nom = 'Effets visuels : performances'
        Description = 'Coupe animations, ombres et transparences de Windows.'
        Risque = 'Windows devient moche, aucun FPS gagné en jeu.'
        Presets = @()
        # Pas de MenuShowDelay (c'est « Menus instantanés », qui écrit 8 : les deux se contredisaient) ni de KeyboardDelay
        # (la répétition du clavier n'est pas un effet visuel).
        Registre = @(
            RegVal 'HKCU:\Control Panel\Desktop' 'DragFullWindows' '0' 'String'
            RegVal 'HKCU:\Control Panel\Desktop\WindowMetrics' 'MinAnimate' '0' 'String'
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced' 'ListviewAlphaSelect' 0 'DWord'
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced' 'ListviewShadow' 0 'DWord'
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced' 'TaskbarAnimations' 0 'DWord'
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects' 'VisualFXSetting' 3 'DWord'
            RegVal 'HKCU:\Software\Microsoft\Windows\DWM' 'EnableAeroPeek' 0 'DWord'
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced' 'TaskbarMn' 0 'DWord'
        )
        # UserPreferencesMask porte aussi d'autres réglages de Windows : on garde l'ancienne valeur pour la remettre telle quelle.
        # Ne jamais la supprimer (l'ancienne version le faisait) : Windows perdait alors ces réglages.
        Appliquer = {
            param($d)
            $avant = (Get-ItemProperty -LiteralPath 'HKCU:\Control Panel\Desktop' -Name UserPreferencesMask -ErrorAction SilentlyContinue).UserPreferencesMask
            if ($avant) { $d.Masque = @($avant | ForEach-Object { [int]$_ }) }
            Set-ItemProperty -LiteralPath 'HKCU:\Control Panel\Desktop' -Name UserPreferencesMask -Type Binary -Value ([byte[]](144,18,3,128,16,0,0,0))
        }
        Annuler = {
            param($d)
            # Lot éclaté en lignes (EffetsVisuels.ps1, Update-EtatLotsEclates) : chaque case est remise par sa ligne.
            if ($d.Eclate) { return }
            # Sans valeur gardée (réglage appliqué par une ancienne version) : la valeur de base de Windows, effets activés.
            $masque = if ($d.Masque) { [byte[]]@($d.Masque | ForEach-Object { [byte][int]$_ }) } else { [byte[]](158,30,7,128,18,0,0,0) }
            Set-ItemProperty -LiteralPath 'HKCU:\Control Panel\Desktop' -Name UserPreferencesMask -Type Binary -Value $masque
        }
    }
    @{
        Id = 'WU_WPFTweaksReservedStorage'; Categorie = 'WinUtil : avancés (prudence)'; Niveau = 'A'; Impact = 'WinUtil'
        Verifier = @( VerifOu (RegVal 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\ReserveManager' 'ShippedWithReserves' 0) (RegVal 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\ReserveManager' 'ActiveScenario' 0) )
        Nom = 'Désactiver le stockage réservé'
        Description = 'Libère les 7 à 10 Go réservés par Windows pour les mises à jour.'
        Risque = 'Les grosses mises à jour peuvent échouer par manque de place. Réactive-le avant une mise à jour majeure.'
        Presets = @()
        Appliquer = {
            param($d)
DISM /Online /Set-ReservedStorageState /State:Disabled
        }
        Annuler = {
            param($d)
DISM /Online /Set-ReservedStorageState /State:Enabled
        }
    }
    @{
        Id = 'WU_WPFTweaksRestorePoint'; Categorie = 'WinUtil : essentiels'; Niveau = 'S'; Impact = 'WinUtil'
        Verifier = 'Aucun'   # action ponctuelle
        Nom = 'Créer un point de restauration maintenant'
        Description = 'Crée un point de restauration (l''outil le fait déjà avant chaque application).'
        Risque = 'Aucune.'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore' 'SystemRestorePointCreationFrequency' 0 'DWord'
        )
        Appliquer = {
            param($d)

      if (-not (Get-ComputerRestorePoint)) {
          Enable-ComputerRestore -Drive $Env:SystemDrive
      }

      Checkpoint-Computer -Description "System Restore Point created by WinUtil" -RestorePointType MODIFY_SETTINGS
      Write-Host "System Restore Point Created Successfully" -ForegroundColor Green
      
        }
    }
    @{
        Id = 'WU_WPFTweaksEndTaskOnTaskbar'; Categorie = 'WinUtil : essentiels'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Fin de tâche au clic droit'
        Description = 'Ajoute « Fin de tâche » au clic droit sur la barre des tâches.'
        Risque = 'Aucune.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarDeveloperSettings' 'TaskbarEndTask' 1 'DWord'
        )
    }
    @{
        Id = 'WU_WPFTweaksStorage'; Categorie = 'WinUtil : avancés (prudence)'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Désactiver l''Assistant stockage'
        Description = 'L''Assistant stockage ne supprime plus de fichiers tout seul.'
        Risque = 'Pense à vider la corbeille toi-même.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\StorageSense\Parameters\StoragePolicy' '01' 0 'DWord'
        )
    }
    @{
        Id = 'WU_WPFTweaksWindowsAI'; Categorie = 'WinUtil : avancés (prudence)'; Niveau = 'A'; Impact = 'WinUtil'
        Verifier = @(
            ((RegVal 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer' 'SettingsPageVisibility' 'hide:aicomponents' 'String') + @{ Contient = 'aicomponents' })
            RegVal 'HKLM:\SOFTWARE\Policies\WindowsNotepad' 'DisableAIFeatures' 1
        )
        Nom = 'Supprimer l''IA de Windows'
        Description = 'Retire Copilot, Recall, l''IA du Bloc-notes et de Paint, et masque les pages IA. Sur LTSC, presque tout est déjà absent.'
        Risque = 'Pas d''annulation complète (les applis supprimées ne reviennent pas toutes).'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer' 'SettingsPageVisibility' 'hide:aicomponents' 'String'
            RegVal 'HKLM:\SOFTWARE\Policies\WindowsNotepad' 'DisableAIFeatures' 1 'DWord'
        )
        Appliquer = {
            param($d)

      $Appx = (Get-AppxPackage MicrosoftWindows.Client.CoreAI).PackageFullName
      # The SID of the account this runs as; Get-LocalUser only finds local accounts,
      # so it fails for domain and Microsoft Entra ID accounts
      $Sid = [System.Security.Principal.WindowsIdentity]::GetCurrent().User.Value

      New-Item "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Appx\AppxAllUserStore\EndOfLife\$Sid\$Appx" -Force

      Get-AppxPackage -AllUsers "*Copilot*" | Remove-AppxPackage -AllUsers
      winget uninstall -e --name "Copilot" --silent --force --accept-source-agreements 2>$null
      Get-AppxPackage -AllUsers Microsoft.MicrosoftOfficeHub | Remove-AppxPackage -AllUsers

      if ($Appx) {
          Remove-AppxPackage $Appx
      }

      # WSAIFabricSvc only exists on some Windows 11 builds; without the guard a
      # missing service aborts the rest of this script block and Recall stays enabled
      if (Get-Service -Name WSAIFabricSvc -ErrorAction SilentlyContinue) {
          Set-Service -Name WSAIFabricSvc -StartupType Disabled
      }
      # Tweakium runs Windows PowerShell 5.1, where DISM works in-process: no separate powershell.exe.
      try {
          Disable-WindowsOptionalFeature -FeatureName Recall -Online -NoRestart -ErrorAction Stop | Out-Null
      } catch {
          throw "Failed to disable Recall: $($_.Exception.Message)"
      }

      Write-Host "Windows AI Disabled"
      
        }
    }
    @{
        Id = 'WU_WPFTweaksWPBT'; Categorie = 'WinUtil : essentiels'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Bloquer le WPBT'
        Description = 'Empêche la carte mère d''injecter un logiciel dans Windows au démarrage.'
        Risque = 'Aucune.'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager' 'DisableWpbtExecution' 1 'DWord'
        )
        Redemarrage = $true
    }
    @{
        Id = 'WU_WPFTweaksPreventDeviceMetadataFromNetwork'; Categorie = 'WinUtil : essentiels'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Pas d''applis compagnons'
        Description = 'Pas d''applis ni de pubs téléchargées quand tu branches un périphérique.'
        Risque = 'Aucune.'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\Device Metadata' 'PreventDeviceMetadataFromNetwork' 1 'DWord'
        )
    }
    @{
        Id = 'WU_WPFTweaksRazerBlock'; Categorie = 'WinUtil : avancés (prudence)'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Bloquer les logiciels Razer'
        Description = 'Empêche Windows d''installer automatiquement Razer Synapse quand tu branches un périphérique Razer. Coupe aussi les « co-installeurs » de tous les pilotes.'
        Risque = 'Les logiciels fournis avec d''autres pilotes ne s''installent plus automatiquement non plus.'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\DriverSearching' 'SearchOrderConfig' 0 'DWord'
            RegVal 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Device Installer' 'DisableCoInstallers' 1 'DWord'
        )
        Appliquer = {
            param($d)

      $RazerPath = "$Env:SystemRoot\Installer\Razer"

      if (Test-Path $RazerPath) {
        Remove-Item $RazerPath\* -Recurse -Force
      } else {
        New-Item -Path $RazerPath -ItemType Directory
      }

      icacls $RazerPath /deny "*S-1-1-0:(W)"
      
        }
        Annuler = {
            param($d)

      icacls "$Env:SystemRoot\Installer\Razer" /remove:d *S-1-1-0
      
        }
    }
    @{
        Id = 'WU_WPFTweaksLogiBlock'; Categorie = 'WinUtil : avancés (prudence)'; Niveau = 'S'; Impact = 'WinUtil'
        Verifier = @( VerifAcl '%ProgramFiles%\LogiDownloadAssistant' )
        Nom = 'Bloquer l''assistant Logitech'
        Description = 'Empêche Windows Update de réinstaller le Logi Download Assistant.'
        Risque = 'Aucune.'
        Presets = @()
        Appliquer = {
            param($d)

      Stop-Process -Name "logi_download_assistant" -Force -ErrorAction SilentlyContinue

      $ProgramFiles64 = if ($Env:ProgramW6432) { $Env:ProgramW6432 } else { $Env:ProgramFiles }
      $LogiPath = "$ProgramFiles64\LogiDownloadAssistant"

      if (Test-Path $LogiPath) {
        Remove-Item $LogiPath\* -Recurse -Force
      } else {
        New-Item -Path $LogiPath -ItemType Directory
      }

      icacls $LogiPath /deny "*S-1-1-0:(W)"
      if ($LASTEXITCODE -ne 0) { throw "icacls failed to deny write access on $LogiPath (exit code $LASTEXITCODE)" }
      
        }
        Annuler = {
            param($d)

      $ProgramFiles64 = if ($Env:ProgramW6432) { $Env:ProgramW6432 } else { $Env:ProgramFiles }
      $LogiPath = "$ProgramFiles64\LogiDownloadAssistant"

      if (Test-Path $LogiPath) {
        icacls $LogiPath /remove:d "*S-1-1-0"
        if ($LASTEXITCODE -ne 0) { throw "icacls failed to remove the write-deny rule on $LogiPath (exit code $LASTEXITCODE)" }
      }
      
        }
    }
    @{
        Id = 'WU_WPFTweaksDisableNotifications'; Categorie = 'WinUtil : avancés (prudence)'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Désactiver toutes les notifications'
        Description = 'Coupe le centre de notifications et le calendrier de la barre des tâches.'
        Risque = 'Tu ne vois plus les alertes de Defender ni aucune notification.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\Software\Policies\Microsoft\Windows\Explorer' 'DisableNotificationCenter' 1 'DWord'
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\PushNotifications' 'ToastEnabled' 0 'DWord'
        )
    }
    @{
        Id = 'WU_WPFTweaksBlockAdobeNet'; Categorie = 'WinUtil : avancés (prudence)'; Niveau = 'A'; Impact = 'WinUtil'
        Verifier = @( VerifHosts @('cc-api-data.adobe.io', 'activate.adobe.com', 'ic.adobe.io', 'ereg.adobe.com', 'genuine.adobe.com', 'lm.licenses.adobe.com') 0.5 )
        Nom = 'Bloquer les serveurs Adobe'
        Description = 'Ajoute au fichier hosts une liste de serveurs d''activation et de télémétrie d''Adobe.'
        Risque = 'Peut casser des logiciels Adobe légitimes.'
        Presets = @()
        Appliquer = {
            param($d)

      $hostsUrl = Invoke-RestMethod -Uri https://github.com/Ruddernation-Designs/Adobe-URL-Block-List/raw/refs/heads/master/hosts
      Add-Content -Path "$Env:SystemRoot\System32\drivers\etc\hosts" -Value $hostsUrl

      ipconfig /flushdns
      Write-Host 'Added Adobe url block list from host file'
      
        }
        Annuler = {
            param($d)

      Set-Content "$Env:SystemRoot\System32\drivers\etc\hosts" (
          (Get-Content "$Env:SystemRoot\System32\drivers\etc\hosts") -join "`n" -replace '(?s)#New Ver.*', ''
      )

      ipconfig /flushdns
      Write-Host 'Removed Adobe url block list from host file'
      
        }
    }
    @{
        Id = 'WU_WPFTweaksRightClickMenu'; Categorie = 'WinUtil : avancés (prudence)'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Ancien menu clic droit'
        Description = 'Remet le menu clic droit complet de Windows 10 dans l''explorateur.'
        Risque = 'Aucune.'
        Presets = @()
        Appliquer = {
            param($d)
Set-WinUtilClassicContextMenu
        }
        Annuler = {
            param($d)
Set-WinUtilClassicContextMenu -Undo
        }
        Explorateur = $true
    }
    @{
        Id = 'WU_WPFTweaksDiskCleanup'; Categorie = 'WinUtil : essentiels'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Nettoyage de disque (avec anciennes mises à jour)'
        Description = 'Lance le Nettoyage de disque et supprime les anciennes versions des composants Windows (ResetBase).'
        Risque = 'Irréversible : tu ne pourras plus désinstaller une mise à jour déjà installée.'
        Presets = @()
        Appliquer = {
            param($d)

      cleanmgr.exe /d C: /VERYLOWDISK
      Dism.exe /online /Cleanup-Image /StartComponentCleanup /ResetBase
      
        }
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFTweaksDeleteTempFiles'; Categorie = 'WinUtil : essentiels'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Vider les fichiers temporaires'
        Description = 'Vide les dossiers temporaires.'
        Risque = 'Aucune. Action ponctuelle.'
        Presets = @()
        Appliquer = {
            param($d)

      # A temp folder always holds files something has open, including this run's own, and
      # the job layer counts a logged error as a failed step
      Remove-Item -Path "$Env:Temp\*" -Recurse -Force -ErrorAction SilentlyContinue
      Remove-Item -Path "$Env:SystemRoot\Temp\*" -Recurse -Force -ErrorAction SilentlyContinue
      
        }
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFTweaksIPv46'; Categorie = 'WinUtil : avancés (prudence)'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Préférer IPv4 à IPv6'
        Description = 'Windows utilise IPv4 en priorité sans couper IPv6.'
        Risque = 'Sans effet notable chez la plupart des gens.'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters' 'DisabledComponents' 32 'DWord'
        )
        Redemarrage = $true
    }
    @{
        Id = 'WU_WPFTweaksTeredo'; Categorie = 'WinUtil : avancés (prudence)'; Niveau = 'A'; Impact = 'WinUtil'
        # Teredo est aussi coupé quand IPv6 l'est (DisabledComponents = 255) ou par la stratégie de Windows.
        Verifier = @( VerifOu (VerifBits 'HKLM:\SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters' 'DisabledComponents' 1 1) (RegVal 'HKLM:\SYSTEM\CurrentControlSet\Services\iphlpsvc\Teredo' 'Type' 4) (RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\TCPIP\v6Transition' 'Teredo_State' 'Disabled' 'String') )
        Nom = 'Désactiver Teredo'
        Description = 'Coupe le tunnel IPv6 Teredo.'
        Risque = 'Le multi et le chat de certains jeux (Xbox, Forza, Halo...) peuvent ne plus marcher.'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters' 'DisabledComponents' 1 'DWord'
        )
        Appliquer = {
            param($d)
netsh interface teredo set state disabled
        }
        Annuler = {
            param($d)
netsh interface teredo set state default
        }
        Redemarrage = $true
    }
    @{
        Id = 'WU_WPFTweaksDisableSearchIndexing'; Categorie = 'WinUtil : avancés (prudence)'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Désactiver l''indexation'
        Description = 'Arrête Windows Search.'
        Risque = 'Recherche de fichiers beaucoup plus lente.'
        Presets = @()
        Services = @( @{ Nom = 'WSearch'; Start = 4 } )
        Appliquer = {
            param($d)
$search = Get-Service -Name WSearch -ErrorAction SilentlyContinue
      if ($search -and $search.StartType -eq 'Disabled' -and $search.Status -ne 'Stopped') {
        Stop-Service -Name WSearch -Force -ErrorAction Stop
      }
        }
        Annuler = {
            param($d)
$search = Get-Service -Name WSearch -ErrorAction SilentlyContinue
      if ($search -and $search.StartType -eq 'Automatic' -and $search.Status -ne 'Running') {
        Start-Service -Name WSearch -ErrorAction Stop
      }
        }
    }
    @{
        Id = 'WU_WPFTweaksDisableIPv6'; Categorie = 'WinUtil : avancés (prudence)'; Niveau = 'A'; Impact = 'WinUtil'
        Verifier = @( VerifBits 'HKLM:\SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters' 'DisabledComponents' 255 255 )
        Nom = 'Désactiver IPv6'
        Description = 'Coupe complètement IPv6 sur toutes les cartes réseau.'
        Risque = 'Certains jeux, le chat vocal et des fonctions Windows peuvent casser. Aucun gain réel.'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters' 'DisabledComponents' 255 'DWord'
        )
        Appliquer = {
            param($d)
Disable-NetAdapterBinding -Name * -ComponentID ms_tcpip6
        }
        Annuler = {
            param($d)
Enable-NetAdapterBinding -Name * -ComponentID ms_tcpip6
        }
        Redemarrage = $true
    }
    @{
        Id = 'WU_WPFTweaksDisableBGapps'; Categorie = 'WinUtil : avancés (prudence)'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Bloquer les applis en arrière-plan'
        Description = 'Les applis modernes ne tournent plus en arrière-plan.'
        Risque = 'Moins de notifications des applis modernes.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications' 'GlobalUserDisabled' 1 'DWord'
        )
    }
    @{
        Id = 'WU_WPFTweaksDisableExplorerAutoDiscovery'; Categorie = 'WinUtil : essentiels'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Pas de détection du type de dossier'
        Description = 'L''explorateur n''analyse plus le contenu des dossiers ; les gros dossiers s''ouvrent plus vite.'
        Risque = 'Plus de regroupement ni de colonnes spéciales (photos, musique).'
        Presets = @()
        Appliquer = {
            param($d)

      # Previously detected folders
      $bags = "HKCU:\Software\Classes\Local Settings\Software\Microsoft\Windows\Shell\Bags"

      # Folder types lookup table
      $bagMRU = "HKCU:\Software\Classes\Local Settings\Software\Microsoft\Windows\Shell\BagMRU"

      # Flush Explorer view database. Explorer creates these keys only after a folder
      # view has been saved, so skip them when missing or already removed
      if (Test-Path $bags) {
        Remove-Item -Path $bags -Recurse -Force
        Write-Host "Removed $bags"
      }

      if (Test-Path $bagMRU) {
        Remove-Item -Path $bagMRU -Recurse -Force
        Write-Host "Removed $bagMRU"
      }

      # Every folder
      $allFolders = "HKCU:\Software\Classes\Local Settings\Software\Microsoft\Windows\Shell\Bags\AllFolders\Shell"

      if (!(Test-Path $allFolders)) {
        New-Item -Path $allFolders -Force
        Write-Host "Created $allFolders"
      }

      # Generic view
      New-ItemProperty -Path $allFolders -Name "FolderType" -Value "NotSpecified" -PropertyType String -Force
      Write-Host "Set FolderType to NotSpecified"

      Write-Host Please sign out and back in, or restart your computer to apply the changes!
      
        }
        Annuler = {
            param($d)

      # Previously detected folders
      $bags = "HKCU:\Software\Classes\Local Settings\Software\Microsoft\Windows\Shell\Bags"

      # Folder types lookup table
      $bagMRU = "HKCU:\Software\Classes\Local Settings\Software\Microsoft\Windows\Shell\BagMRU"

      # Flush Explorer view database. Explorer creates these keys only after a folder
      # view has been saved, so skip them when missing or already removed
      if (Test-Path $bags) {
        Remove-Item -Path $bags -Recurse -Force
        Write-Host "Removed $bags"
      }

      if (Test-Path $bagMRU) {
        Remove-Item -Path $bagMRU -Recurse -Force
        Write-Host "Removed $bagMRU"
      }

      Write-Host Please sign out and back in, or restart your computer to apply the changes!
      
        }
    }
    @{
        Id = 'WU_WPFToggleDetailedBSoD'; Categorie = 'WinUtil : préférences'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Écran bleu détaillé'
        Description = 'Affiche les codes techniques sur l''écran bleu.'
        Risque = 'Aucune.'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SYSTEM\CurrentControlSet\Control\CrashControl' 'DisplayParameters' 1 'DWord'
            RegVal 'HKLM:\SYSTEM\CurrentControlSet\Control\CrashControl' 'DisableEmoticon' 1 'DWord'
        )
    }
    @{
        Id = 'WU_WPFToggleBatteryPercentage'; Categorie = 'WinUtil : préférences'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Pourcentage de batterie'
        Description = 'Affiche le pourcentage de batterie (portables).'
        Risque = 'Aucune.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced' 'IsBatteryPercentageEnabled' 1 'DWord'
        )
    }
    @{
        Id = 'WU_WPFToggleDarkMode'; Categorie = 'WinUtil : préférences'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Thème sombre'
        Description = 'Mode sombre pour Windows et les applis.'
        Risque = 'Aucune.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize' 'AppsUseLightTheme' 0 'DWord'
            RegVal 'HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize' 'SystemUsesLightTheme' 0 'DWord'
        )
        Explorateur = $true
    }
    @{
        Id = 'WU_WPFToggleShowExt'; Categorie = 'WinUtil : préférences'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Afficher les extensions de fichiers'
        Description = 'Affiche .exe, .png... dans l''explorateur.'
        Risque = 'Aucune.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced' 'HideFileExt' 0 'DWord'
        )
        Explorateur = $true
    }
    @{
        Id = 'WU_WPFToggleHiddenFiles'; Categorie = 'WinUtil : préférences'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Afficher les fichiers cachés'
        Description = 'Affiche les fichiers et dossiers cachés.'
        Risque = 'Tu vois des fichiers système qu''il ne faut pas supprimer.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced' 'Hidden' 1 'DWord'
        )
        Explorateur = $true
    }
    @{
        Id = 'WU_WPFToggleVerboseLogon'; Categorie = 'WinUtil : préférences'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Messages détaillés au démarrage'
        Description = 'Affiche ce que fait Windows pendant le démarrage et l''arrêt.'
        Risque = 'Aucune.'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System' 'VerboseStatus' 1 'DWord'
        )
    }
    @{
        Id = 'WU_WPFToggleNewOutlook'; Categorie = 'WinUtil : préférences'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Revenir à l''ancien Outlook'
        Description = 'Empêche le passage automatique au nouvel Outlook (si Office est installé).'
        Risque = 'Aucune.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\SOFTWARE\Microsoft\Office\16.0\Outlook\Preferences' 'UseNewOutlook' 0 'DWord'
            RegVal 'HKCU:\Software\Microsoft\Office\16.0\Outlook\Options\General' 'HideNewOutlookToggle' 1 'DWord'
            RegVal 'HKCU:\Software\Policies\Microsoft\Office\16.0\Outlook\Options\General' 'DoNewOutlookAutoMigration' 0 'DWord'
            RegVal 'HKCU:\Software\Policies\Microsoft\Office\16.0\Outlook\Preferences' 'NewOutlookMigrationUserSetting' $null 'Supprimer'
        )
    }
    @{
        Id = 'WU_WPFToggleScrollbars'; Categorie = 'WinUtil : préférences'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Barres de défilement toujours visibles'
        Description = 'Les barres de défilement ne se masquent plus.'
        Risque = 'Aucune.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\Control Panel\Accessibility' 'DynamicScrollbars' 0 'DWord'
        )
    }
    @{
        Id = 'WU_WPFToggleMouseAcceleration'; Categorie = 'WinUtil : préférences'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Désactiver l''accélération de la souris'
        Description = 'Coupe « Améliorer la précision du pointeur ».'
        Risque = 'Aucune.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\Control Panel\Mouse' 'MouseSpeed' '0' 'String'
            RegVal 'HKCU:\Control Panel\Mouse' 'MouseThreshold1' '0' 'String'
            RegVal 'HKCU:\Control Panel\Mouse' 'MouseThreshold2' '0' 'String'
        )
    }
    @{
        Id = 'WU_WPFToggleNumLock'; Categorie = 'WinUtil : préférences'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Verr. Num au démarrage'
        Description = 'Active le pavé numérique au démarrage.'
        Risque = 'Aucune.'
        Presets = @()
        Registre = @(
            RegVal 'Registry::HKEY_USERS\.DEFAULT\Control Panel\Keyboard' 'InitialKeyboardIndicators' '2' 'String'
            RegVal 'HKCU:\Control Panel\Keyboard' 'InitialKeyboardIndicators' '2' 'String'
        )
    }
    @{
        Id = 'WU_WPFToggleWindowSnapping'; Categorie = 'WinUtil : préférences'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Désactiver l''ancrage des fenêtres'
        Description = 'Les fenêtres ne s''aimantent plus aux bords de l''écran.'
        Risque = 'Tu perds le rangement des fenêtres (Win+flèches).'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\Control Panel\Desktop' 'WindowArrangementActive' '0' 'String'
        )
    }
    @{
        Id = 'WU_WPFToggleStandbyFix'; Categorie = 'WinUtil : préférences'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Pas de réseau en veille moderne'
        Description = 'Coupe le réseau pendant la veille moderne (S0, portables).'
        Risque = 'Aucune sur un PC fixe.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\SOFTWARE\Policies\Microsoft\Power\PowerSettings\f15576e8-98b7-4186-b944-eafa664402d9' 'ACSettingIndex' 0 'DWord'
        )
    }
    @{
        Id = 'WU_WPFToggleS3Sleep'; Categorie = 'WinUtil : préférences'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Veille S3 classique'
        Description = 'Remplace la veille moderne par la veille S3 classique.'
        Risque = 'Sur certaines cartes mères, la veille peut ne plus marcher.'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SYSTEM\CurrentControlSet\Control\Power' 'PlatformAoAcOverride' 0 'DWord'
        )
    }
    @{
        Id = 'WU_WPFToggleHideSettingsHome'; Categorie = 'WinUtil : préférences'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Masquer l''accueil des Paramètres'
        Description = 'Les Paramètres s''ouvrent sans la page d''accueil.'
        Risque = 'Aucune.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer' 'SettingsPageVisibility' 'hide:home' 'String'
        )
    }
    @{
        Id = 'WU_WPFToggleBingSearch'; Categorie = 'WinUtil : préférences'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Recherche sans Bing'
        Description = 'Plus de résultats web Bing dans le menu Démarrer.'
        Risque = 'Aucune.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Search' 'BingSearchEnabled' 0 'DWord'
        )
    }
    @{
        Id = 'WU_WPFToggleLoginBlur'; Categorie = 'WinUtil : préférences'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Pas de flou sur l''écran de connexion'
        Description = 'Retire l''effet de flou de l''écran de connexion.'
        Risque = 'Aucune.'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\System' 'DisableAcrylicBackgroundOnLogon' 1 'DWord'
        )
    }
    @{
        Id = 'WU_WPFToggleDisableLockscreen'; Categorie = 'WinUtil : préférences'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Supprimer l''écran de verrouillage'
        Description = 'Passe directement à l''écran de connexion.'
        Risque = 'Aucune.'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\Personalization' 'NoLockScreen' 1 'DWord'
        )
    }
    @{
        Id = 'WU_WPFToggleStartMenuRecommendations'; Categorie = 'WinUtil : préférences'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Masquer les recommandations du menu Démarrer'
        Description = 'Retire la section Recommandé du menu Démarrer.'
        Risque = 'Désactive aussi Windows à la une (Spotlight) sur l''écran de verrouillage. Passe Windows en « environnement éducation », sans autre effet connu.'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SOFTWARE\Microsoft\PolicyManager\current\device\Start' 'HideRecommendedSection' 1 'DWord'
            RegVal 'HKLM:\SOFTWARE\Microsoft\PolicyManager\current\device\Education' 'IsEducationEnvironment' 1 'DWord'
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\Explorer' 'HideRecommendedSection' 1 'DWord'
        )
        Explorateur = $true
    }
    @{
        Id = 'WU_WPFToggleStickyKeys'; Categorie = 'WinUtil : préférences'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Désactiver les touches rémanentes'
        Description = 'Plus de fenêtre quand tu appuies 5 fois sur Maj.'
        Risque = 'Aucune.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\Control Panel\Accessibility\StickyKeys' 'Flags' 58 'DWord'
        )
    }
    @{
        Id = 'WU_WPFToggleTaskbarAlignment'; Categorie = 'WinUtil : préférences'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Barre des tâches alignée à gauche'
        Description = 'Icônes de la barre des tâches à gauche, comme Windows 10.'
        Risque = 'Aucune.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced' 'TaskbarAl' 0 'DWord'
        )
        Explorateur = $true
    }
    @{
        Id = 'WU_WPFToggleTaskbarSearch'; Categorie = 'WinUtil : préférences'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Masquer la recherche de la barre des tâches'
        Description = 'Retire le bouton Rechercher.'
        Risque = 'La recherche reste accessible avec la touche Windows.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Search' 'SearchboxTaskbarMode' 0 'DWord'
        )
    }
    @{
        Id = 'WU_WPFToggleTaskView'; Categorie = 'WinUtil : préférences'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Masquer le bouton Vue des tâches'
        Description = 'Retire le bouton Vue des tâches.'
        Risque = 'Win+Tab marche toujours.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced' 'ShowTaskViewButton' 0 'DWord'
        )
    }
    @{
        Id = 'WU_WPFToggleGameMode'; Categorie = 'WinUtil : préférences'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Désactiver le Mode Jeu'
        Description = 'Coupe le Mode Jeu de Windows. Déconseillé pour un PC de jeu.'
        Risque = 'Windows Update peut installer des pilotes pendant que tu joues.'
        Presets = @()
        Registre = @(
            RegVal 'HKCU:\Software\Microsoft\GameBar' 'AllowAutoGameMode' 0 'DWord'
            RegVal 'HKCU:\Software\Microsoft\GameBar' 'AutoGameModeEnabled' 0 'DWord'
        )
    }
    @{
        Id = 'WU_WPFToggleLongPaths'; Categorie = 'WinUtil : préférences'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Chemins de plus de 260 caractères'
        Description = 'Autorise les chemins de fichiers très longs.'
        Risque = 'Aucune.'
        Presets = @()
        Registre = @(
            RegVal 'HKLM:\SYSTEM\CurrentControlSet\Control\FileSystem' 'LongPathsEnabled' 1 'DWord'
        )
    }
    @{
        Id = 'WU_WPFFeaturesdotnet'; Categorie = 'WinUtil : fonctions Windows'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Activer : .NET Framework 3.5 et 4 (avancé)'
        Description = 'Active .NET 3.5 (anciens programmes et jeux) et les services avancés de .NET 4. Téléchargé depuis Windows Update si besoin (source Microsoft).'
        Risque = 'Un peu de place disque. Redémarrage nécessaire.'
        Presets = @()
        Fonctions = @('NetFx4-AdvSrvs', 'NetFx3')
        Redemarrage = $true
    }
    @{
        Id = 'WU_WPFFeatureshyperv'; Categorie = 'WinUtil : fonctions Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Activer : Hyper-V'
        Description = 'Machines virtuelles Microsoft. Active aussi l''hyperviseur, qui peut coûter un peu de performances en jeu et gêner certains anti-triches. Téléchargé depuis Windows Update si besoin (source Microsoft).'
        Risque = 'Un peu de place disque. Redémarrage nécessaire.'
        Presets = @()
        Fonctions = @('Microsoft-Hyper-V-All')
        Redemarrage = $true
    }
    @{
        Id = 'WU_WPFFeatureslegacymedia'; Categorie = 'WinUtil : fonctions Windows'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Activer : Composants multimédias hérités'
        Description = 'Lecteur Windows Media, DirectPlay et composants hérités pour les vieux jeux. Téléchargé depuis Windows Update si besoin (source Microsoft).'
        Risque = 'Un peu de place disque. Redémarrage nécessaire.'
        Presets = @()
        Fonctions = @('WindowsMediaPlayer', 'MediaPlayback', 'DirectPlay', 'LegacyComponents')
        Redemarrage = $true
    }
    @{
        Id = 'WU_WPFFeaturewsl'; Categorie = 'WinUtil : fonctions Windows'; Niveau = 'A'; Impact = 'WinUtil'   # allume l'hyperviseur : un peu moins de FPS, et certains émulateurs ou anti-triche n'aiment pas
        Nom = 'Activer : Sous-système Linux (WSL)'
        Description = 'Faire tourner Linux dans Windows. Active la plateforme de machine virtuelle. Téléchargé depuis Windows Update si besoin (source Microsoft).'
        Risque = 'Un peu de place disque. Redémarrage nécessaire.'
        Presets = @()
        Fonctions = @('VirtualMachinePlatform', 'Microsoft-Windows-Subsystem-Linux')
        Redemarrage = $true
    }
    @{
        Id = 'WU_WPFFeaturenfs'; Categorie = 'WinUtil : fonctions Windows'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Activer : Client NFS'
        Description = 'Accès aux partages réseau NFS (NAS Linux). Téléchargé depuis Windows Update si besoin (source Microsoft).'
        Risque = 'Un peu de place disque. Redémarrage nécessaire.'
        Presets = @()
        Fonctions = @('ServicesForNFS-ClientOnly', 'ClientForNFS-Infrastructure', 'NFS-Administration')
        Redemarrage = $true
        Appliquer = {
            param($d)
nfsadmin client stop
Set-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\ClientForNFS\CurrentVersion\Default' -Name 'AnonymousUID' -Type DWord -Value 0
Set-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\ClientForNFS\CurrentVersion\Default' -Name 'AnonymousGID' -Type DWord -Value 0
nfsadmin client start
nfsadmin client localhost config fileaccess=755 SecFlavors=+sys -krb5 -krb5i
        }
    }
    @{
        Id = 'WU_WPFFeatureRegBackup'; Categorie = 'WinUtil : fonctions Windows'; Niveau = 'S'; Impact = 'WinUtil'
        Verifier = @( RegVal 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Configuration Manager' 'EnablePeriodicBackup' 1 )
        Nom = 'Activer : Sauvegarde quotidienne du registre'
        Description = 'Réactive la sauvegarde automatique du registre (désactivée par Microsoft depuis 2018) et crée une tâche quotidienne à 0 h 30.'
        Risque = 'Aucune.'
        Presets = @()
        Fonctions = @()
        Redemarrage = $true
        Appliquer = {
            param($d)

      New-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Configuration Manager' -Name 'EnablePeriodicBackup' -Type DWord -Value 1 -Force
      New-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Configuration Manager' -Name 'BackupCount' -Type DWord -Value 2 -Force
      $action = New-ScheduledTaskAction -Execute 'schtasks' -Argument '/run /i /tn "\Microsoft\Windows\Registry\RegIdleBackup"'
      $trigger = New-ScheduledTaskTrigger -Daily -At 00:30
      Register-ScheduledTask -Action $action -Trigger $trigger -TaskName 'AutoRegBackup' -Description 'Create System Registry Backups' -User 'System'
      
        }
        Annuler = { param($d) Unregister-ScheduledTask -TaskName 'AutoRegBackup' -Confirm:$false -ErrorAction SilentlyContinue; Remove-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Configuration Manager' -Name 'EnablePeriodicBackup','BackupCount' -ErrorAction SilentlyContinue }
    }
    @{
        Id = 'WU_WPFFeatureEnableLegacyRecovery'; Categorie = 'WinUtil : fonctions Windows'; Niveau = 'S'; Impact = 'WinUtil'
        Nom = 'Activer : Menu F8 au démarrage (version WinUtil)'
        Description = 'Réactive le menu de démarrage avancé avec F8 (mode sans échec).'
        Risque = 'Aucune.'
        Presets = @()
        Fonctions = @()
        Redemarrage = $true
        Appliquer = {
            param($d)
bcdedit /set bootmenupolicy legacy
        }
        Annuler = { param($d) bcdedit /set bootmenupolicy standard | Out-Null }
    }
    @{
        Id = 'WU_WPFFeaturesSandbox'; Categorie = 'WinUtil : fonctions Windows'; Niveau = 'A'; Impact = 'WinUtil'   # allume l'hyperviseur, comme WSL
        Nom = 'Activer : Bac à sable Windows'
        Description = 'Un Windows jetable pour tester un programme douteux en sécurité. Téléchargé depuis Windows Update si besoin (source Microsoft).'
        Risque = 'Un peu de place disque. Redémarrage nécessaire.'
        Presets = @()
        Fonctions = @('Containers-DisposableClientVM')
        Redemarrage = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_WindowsFeedbackHub'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Feedback Hub'
        Description = 'Désinstalle l’’appli « Feedback Hub » (Microsoft.WindowsFeedbackHub) pour tous les utilisateurs. Ce qu''elle fait : Hub de commentaires : envoie bugs, suggestions et diagnostics à Microsoft.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Microsoft.WindowsFeedbackHub'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_GetHelp'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Get Help'
        Description = 'Désinstalle l’’appli « Get Help » (Microsoft.GetHelp) pour tous les utilisateurs. Ce qu''elle fait : Guides de dépannage, aide et contact avec l''assistance Microsoft.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Microsoft.GetHelp'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_OutlookForWindows'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Outlook for Windows'
        Description = 'Désinstalle l’’appli « Outlook for Windows » (Microsoft.OutlookForWindows) pour tous les utilisateurs. Ce qu''elle fait : Nouvel Outlook : mails, agenda et contacts.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Microsoft.OutlookForWindows'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMSTeams'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Microsoft Teams'
        Description = 'Désinstalle l’’appli « Microsoft Teams » (MSTeams) pour tous les utilisateurs. Ce qu''elle fait : Teams : messagerie, visioconférence et partage de fichiers.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'MSTeams'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxClipchamp_Clipchamp'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Clipchamp'
        Description = 'Désinstalle l’’appli « Clipchamp » (Clipchamp.Clipchamp) pour tous les utilisateurs. Ce qu''elle fait : Montage vidéo simple, avec modèles et effets.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Clipchamp.Clipchamp'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_MicrosoftOfficeHub'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Microsoft 365'
        Description = 'Désinstalle l’’appli « Microsoft 365 » (Microsoft.MicrosoftOfficeHub) pour tous les utilisateurs. Ce qu''elle fait : Accueil des applis Microsoft 365 en ligne et de tes documents récents.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Microsoft.MicrosoftOfficeHub'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_ZuneMusic'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Media Player'
        Description = 'Désinstalle l’’appli « Media Player » (Microsoft.ZuneMusic) pour tous les utilisateurs. Ce qu''elle fait : Lecteur multimédia de Windows : musique et vidéos, listes de lecture, diffusion vers un autre écran.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Microsoft.ZuneMusic'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_BingSearch'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Bing Search'
        Description = 'Désinstalle l’’appli « Bing Search » (Microsoft.BingSearch) pour tous les utilisateurs. Ce qu''elle fait : Recherche Bing et services web intégrés à Windows.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Microsoft.BingSearch'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoftCorporationII_QuickAssist'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Quick Assist'
        Description = 'Désinstalle l’’appli « Quick Assist » (MicrosoftCorporationII.QuickAssist) pour tous les utilisateurs. Ce qu''elle fait : Assistance rapide : aide à distance et partage d''écran par Internet.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'MicrosoftCorporationII.QuickAssist'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_WindowsDevHome'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Dev Home'
        Description = 'Désinstalle l’’appli « Dev Home » (Microsoft.Windows.DevHome) pour tous les utilisateurs. Ce qu''elle fait : Tableau de bord pour développeurs : configuration de l''environnement, dépôts, widgets.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Microsoft.Windows.DevHome'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_WindowsCrossDevice'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Mobile Devices'
        Description = 'Désinstalle l’’appli « Mobile Devices » (MicrosoftWindows.CrossDevice) pour tous les utilisateurs. Ce qu''elle fait : Liaison en arrière-plan avec ton téléphone. Le retirer peut couper les fonctions entre appareils de Paramètres : écran du téléphone, transfert de fichiers, partage de connexion.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'MicrosoftWindows.CrossDevice'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_Todos'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : To Do'
        Description = 'Désinstalle l’’appli « To Do » (Microsoft.Todos) pour tous les utilisateurs. Ce qu''elle fait : To Do : listes de tâches et rappels synchronisés.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Microsoft.Todos'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_PowerAutomateDesktop'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Power Automate'
        Description = 'Désinstalle l’’appli « Power Automate » (Microsoft.PowerAutomateDesktop) pour tous les utilisateurs. Ce qu''elle fait : Power Automate : automatise des tâches répétitives sans vraiment programmer.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Microsoft.PowerAutomateDesktop'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_YourPhone'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Phone Link'
        Description = 'Désinstalle l’’appli « Phone Link » (Microsoft.YourPhone) pour tous les utilisateurs. Ce qu''elle fait : Affiche sur le PC les SMS, notifications, photos et appels de ton téléphone.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Microsoft.YourPhone'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_MicrosoftStickyNotes'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Sticky Notes'
        Description = 'Désinstalle l’’appli « Sticky Notes » (Microsoft.MicrosoftStickyNotes) pour tous les utilisateurs. Ce qu''elle fait : Pense-bêtes sur le Bureau, synchronisés entre appareils.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Microsoft.MicrosoftStickyNotes'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_WindowsSoundRecorder'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Sound Recorder'
        Description = 'Désinstalle l’’appli « Sound Recorder » (Microsoft.WindowsSoundRecorder) pour tous les utilisateurs. Ce qu''elle fait : Enregistre et coupe des enregistrements du micro.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Microsoft.WindowsSoundRecorder'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_WindowsAlarms'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Clock'
        Description = 'Désinstalle l’’appli « Clock » (Microsoft.WindowsAlarms) pour tous les utilisateurs. Ce qu''elle fait : Horloge : alarmes, minuteurs, chronomètre, horloges du monde et sessions de concentration.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Microsoft.WindowsAlarms'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_Paint'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Paint'
        Description = 'Désinstalle l’’appli « Paint » (Microsoft.Paint) pour tous les utilisateurs. Ce qu''elle fait : Paint : dessin et retouche d''images simple.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Microsoft.Paint'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_WindowsNotepad'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Notepad'
        Description = 'Désinstalle l’’appli « Notepad » (Microsoft.WindowsNotepad) pour tous les utilisateurs. Ce qu''elle fait : Bloc-notes : éditeur de texte léger avec onglets.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Microsoft.WindowsNotepad'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_ScreenSketch'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Snipping Tool'
        Description = 'Désinstalle l’’appli « Snipping Tool » (Microsoft.ScreenSketch) pour tous les utilisateurs. Ce qu''elle fait : Outil Capture : captures et enregistrements d''écran, annotation, recadrage et reconnaissance de texte.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Microsoft.ScreenSketch'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_Copilot'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Copilot'
        Description = 'Désinstalle l’’appli « Copilot » pour tous les utilisateurs : l''ancienne version du Store (Microsoft.Copilot) et la nouvelle version de bureau qui la remplace et embarque son propre Edge. Ce qu''elle fait : Copilot : l''assistant IA de Microsoft (réponses, aide à l''écriture, recherche web).'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Microsoft.Copilot'
        # Depuis 2026, Windows remplace l'appli du Store par une version de bureau (avec son propre Edge) : vue et
        # désinstallée par son entrée « Microsoft Copilot » des programmes installés (Win11Debloat #979, veille du 02/01/2027).
        Programme = 'Microsoft Copilot'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_WindowsCalculator'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Calculator'
        Description = 'Désinstalle l’’appli « Calculator » (Microsoft.WindowsCalculator) pour tous les utilisateurs. Ce qu''elle fait : Calculatrice : standard, scientifique, programmeur et conversions d''unités.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Microsoft.WindowsCalculator'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_WindowsCamera'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Camera'
        Description = 'Désinstalle l’’appli « Camera » (Microsoft.WindowsCamera) pour tous les utilisateurs. Ce qu''elle fait : Caméra : photos et vidéos avec la webcam.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Microsoft.WindowsCamera'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_WindowsPhotos'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Photos'
        Description = 'Désinstalle l’’appli « Photos » (Microsoft.Windows.Photos) pour tous les utilisateurs. Ce qu''elle fait : Photos : afficher, ranger et retoucher simplement tes images, créer des albums.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Microsoft.Windows.Photos'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_BingNews'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : News'
        Description = 'Désinstalle l’’appli « News » (Microsoft.BingNews) pour tous les utilisateurs. Ce qu''elle fait : Actualités : gros titres et articles personnalisés.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Microsoft.BingNews'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_BingWeather'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Weather'
        Description = 'Désinstalle l’’appli « Weather » (Microsoft.BingWeather) pour tous les utilisateurs. Ce qu''elle fait : Météo : prévisions, cartes radar et historique.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Microsoft.BingWeather'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_GamingApp'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Xbox App'
        Description = 'Désinstalle l’’appli « Xbox App » (Microsoft.GamingApp) pour tous les utilisateurs. Ce qu''elle fait : Bibliothèque de jeux Xbox, amis et tableau de bord du PC Game Pass.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Microsoft.GamingApp'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_XboxGamingOverlay'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Xbox Game Bar'
        Description = 'Désinstalle l’’appli « Xbox Game Bar » (Microsoft.XboxGamingOverlay) pour tous les utilisateurs. Ce qu''elle fait : Xbox Game Bar : widgets en jeu, volume par appli, performances et enregistrement des parties.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Microsoft.XboxGamingOverlay'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_XboxIdentityProvider'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Xbox Identity Provider'
        Description = 'Désinstalle l’’appli « Xbox Identity Provider » (Microsoft.XboxIdentityProvider) pour tous les utilisateurs. Ce qu''elle fait : Connexion au réseau Xbox pour les jeux en ligne. Attention : le retirer peut empêcher la connexion au compte Microsoft dans des jeux et applis qui en dépendent, même hors Xbox.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Microsoft.XboxIdentityProvider'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_XboxSpeechToTextOverlay'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Xbox Speech To Text Overlay'
        Description = 'Désinstalle l’’appli « Xbox Speech To Text Overlay » (Microsoft.XboxSpeechToTextOverlay) pour tous les utilisateurs. Ce qu''elle fait : Sous-titres en direct et transcription de la voix en texte dans les chats de jeu (accessibilité).'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Microsoft.XboxSpeechToTextOverlay'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_Xbox_TCUI'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Xbox TCUI'
        Description = 'Désinstalle l’’appli « Xbox TCUI » (Microsoft.Xbox.TCUI) pour tous les utilisateurs. Ce qu''elle fait : Fenêtres de connexion au compte Microsoft dans les jeux. Attention : le retirer peut empêcher la connexion au compte Microsoft dans des jeux et applis, même sans l''appli Xbox.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Microsoft.Xbox.TCUI'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_StartExperiencesApp'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Start Experiences App'
        Description = 'Désinstalle l’’appli « Start Experiences App » (Microsoft.StartExperiencesApp) pour tous les utilisateurs. Ce qu''elle fait : Fait marcher le panneau Widgets : actualités, météo, sport et finance.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Microsoft.StartExperiencesApp'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_MicrosoftSolitaireCollection'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Solitaire Collection'
        Description = 'Désinstalle l’’appli « Solitaire Collection » (Microsoft.MicrosoftSolitaireCollection) pour tous les utilisateurs. Ce qu''elle fait : Jeux de cartes Solitaire (Klondike, Spider, FreeCell, Pyramid, TriPeaks) et défis quotidiens.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Microsoft.MicrosoftSolitaireCollection'
        Irreversible = $true
    }
    @{
        Id = 'WU_WPFAppxMicrosoft_ZuneVideo'; Categorie = 'WinUtil : supprimer des applis Windows'; Niveau = 'A'; Impact = 'WinUtil'
        Nom = 'Supprimer : Movies & TV'
        Description = 'Désinstalle l’’appli « Movies & TV » (Microsoft.ZuneVideo) pour tous les utilisateurs. Ce qu''elle fait : Lecteur vidéo par défaut et boutique pour acheter ou louer des films.'
        Risque = 'Pas d’’annulation automatique : sans Microsoft Store (LTSC), la réinstallation est compliquée. Beaucoup de ces applis sont absentes de LTSC.'
        Presets = @()
        Appx = 'Microsoft.ZuneVideo'
        Irreversible = $true
    }
)
