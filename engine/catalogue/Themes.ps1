# Classement par thème : chaque réglage et chaque script, quelle que soit sa source (WinUtil, Ultimate,
# CAPET, Winaero ou Ma sélection), est rangé dans un thème et une section. Les doublons sont fusionnés.
# Pour déplacer un réglage : changer sa ligne dans $Script:ThemeParId (« Thème|Section »).

$Script:Themes = [ordered]@{
    'Jeu et performances' = @{ Glyphe = 'E7FC'; Intro = 'Ce qui joue sur les FPS, la latence et la réactivité.'; Sections = [ordered]@{ 'Jeu' = 'E7FC'; 'Souris et clavier' = 'E962'; 'Processeur et mémoire' = 'E950'; 'Stockage et nettoyage' = 'EDA2' } }
    'Graphismes' = @{ Glyphe = 'E7F4'; Intro = 'Carte graphique (Nvidia, AMD ou Intel), écran et son.'; Sections = [ordered]@{ 'Carte graphique' = 'E7F4'; 'Écran et son' = 'E767' } }
    'Alimentation et démarrage' = @{ Glyphe = 'E7E8'; Intro = 'Plans d''alimentation, veille, démarrage et arrêt du PC.'; Sections = [ordered]@{ 'Alimentation et veille' = 'E7E8'; 'Démarrage et arrêt' = 'E777' } }
    'Confidentialité' = @{ Glyphe = 'E72E'; Intro = 'Télémétrie, pubs, suggestions et pistage, y compris dans les logiciels tiers.'; Sections = [ordered]@{ 'Télémétrie et diagnostic' = 'E9D9'; 'Pubs et suggestions' = 'E946'; 'Permissions des applis' = 'E8D7'; 'Bloquer les serveurs de Microsoft' = 'E968'; 'Logiciels tiers' = 'E774' } }
    'Interface' = @{ Glyphe = 'E771'; Intro = 'Apparence, barre des tâches, menu Démarrer, connexion et notifications.'; Sections = [ordered]@{ 'Apparence' = 'E790'; 'Barre des tâches et menu Démarrer' = 'E8A9'; 'Connexion et verrouillage' = 'E77B'; 'Fenêtres et notifications' = 'E737' } }
    'Explorateur Windows' = @{ Glyphe = 'E8B7'; Intro = 'Tout l''Explorateur de fichiers : ouverture, colonne de gauche, affichage, fichiers récents et clic droit.'; Sections = [ordered]@{ 'Ce PC et ouverture' = 'E977'; 'Colonne de gauche' = 'E8A0'; 'Affichage des fichiers' = 'E7B3'; 'Accueil et fichiers récents' = 'E81C'; 'Copier, ouvrir, supprimer' = 'E8C8'; 'Menu clic droit' = 'E8C1' } }
    'Réseau' = @{ Glyphe = 'E968'; Intro = 'Connexion, IPv6, partages et DNS.'; Sections = [ordered]@{ 'Réseau' = 'E968'; 'DNS' = 'E774' } }
    'Mises à jour' = @{ Glyphe = 'E895'; Intro = 'Windows Update, pilotes et mises à jour des applis.'; Sections = [ordered]@{ 'Windows Update' = 'E895'; 'Pilotes' = 'E964' } }
    'Sécurité' = @{ Glyphe = 'EA18'; Intro = 'Defender, contrôle de compte, protections du processeur. Surtout du rouge : lis bien.'; Sections = [ordered]@{ 'Defender et protections' = 'EA18'; 'Comptes et contrôle de compte' = 'E7EF'; 'Système' = 'E713' } }
    'Applis Windows' = @{ Glyphe = 'E71D'; Intro = 'Supprimer les applis Windows, Edge, OneDrive, Copilot, fonctions Windows.'; Sections = [ordered]@{ 'Supprimer des applis' = 'E74D'; 'Edge, OneDrive, Copilot' = 'E774'; 'Fonctions Windows' = 'E713'; 'Store et applis' = 'E719' } }
}

# Section de la page Outils qui reçoit les scripts Ultimate gardés.
$Script:SectionsOutils = [ordered]@{ 'Pour un jeu précis' = 'E7FC' }

$Script:ThemeParId = @{
    'SonAppels' = 'Graphismes|Écran et son'
    'TrimSSD' = 'Jeu et performances|Stockage et nettoyage'
    'NetBIOS' = 'Réseau|Réseau'
    'TIW_ContenuSuggere' = 'Confidentialité|Pubs et suggestions'
    'TIW_TelemetrieCompat' = 'Confidentialité|Télémétrie et diagnostic'
    'TIW_Biometrie' = 'Sécurité|Comptes et contrôle de compte'
    'TIW_BoutonWidgets' = 'Interface|Barre des tâches et menu Démarrer'
    'TIW_BoutonChat' = 'Interface|Barre des tâches et menu Démarrer'
    'TIW_BarreEcranPrincipal' = 'Interface|Barre des tâches et menu Démarrer'
    'TIW_PetiteBarre' = 'Interface|Barre des tâches et menu Démarrer'
    'TIW_PlusUtilisees' = 'Interface|Barre des tâches et menu Démarrer'
    'TIW_AssistantAncrage' = 'Interface|Fenêtres et notifications'
    'TIW_Autocollants' = 'Interface|Apparence'
    'TIW_Filigrane' = 'Interface|Apparence'
    'TIW_TeamsDemarrage' = 'Alimentation et démarrage|Démarrage et arrêt'
    'TIW_ImprimanteFax' = 'Applis Windows|Fonctions Windows'
    'TIW_ImprimanteXPS' = 'Applis Windows|Fonctions Windows'
    'WSB_Espions' = 'Confidentialité|Bloquer les serveurs de Microsoft'
    'WSB_Annexes' = 'Confidentialité|Bloquer les serveurs de Microsoft'
    'WSB_MisesAJour' = 'Confidentialité|Bloquer les serveurs de Microsoft'
    'TIW_PermCompte' = 'Confidentialité|Permissions des applis'
    'TIW_PermCalendrier' = 'Confidentialité|Permissions des applis'
    'TIW_PermAppels' = 'Confidentialité|Permissions des applis'
    'TIW_PermHistoriqueAppels' = 'Confidentialité|Permissions des applis'
    'TIW_PermCamera' = 'Confidentialité|Permissions des applis'
    'TIW_PermCellulaire' = 'Confidentialité|Permissions des applis'
    'TIW_PermContacts' = 'Confidentialité|Permissions des applis'
    'TIW_PermDiagnostics' = 'Confidentialité|Permissions des applis'
    'TIW_PermDocuments' = 'Confidentialité|Permissions des applis'
    'TIW_PermEmail' = 'Confidentialité|Permissions des applis'
    'TIW_PermRegard' = 'Confidentialité|Permissions des applis'
    'TIW_PermFichiers' = 'Confidentialité|Permissions des applis'
    'TIW_PermMessages' = 'Confidentialité|Permissions des applis'
    'TIW_PermMicro' = 'Confidentialité|Permissions des applis'
    'TIW_PermMouvement' = 'Confidentialité|Permissions des applis'
    'TIW_PermNotifications' = 'Confidentialité|Permissions des applis'
    'TIW_PermAppareils' = 'Confidentialité|Permissions des applis'
    'TIW_PermImages' = 'Confidentialité|Permissions des applis'
    'TIW_PermRadios' = 'Confidentialité|Permissions des applis'
    'TIW_PermTaches' = 'Confidentialité|Permissions des applis'
    'TIW_PermVideos' = 'Confidentialité|Permissions des applis'
    'AccelSouris' = 'Jeu et performances|Souris et clavier'
    'AppsArrierePlan' = 'Jeu et performances|Processeur et mémoire'
    'AppsCompagnons' = 'Confidentialité|Pubs et suggestions'
    'AssistantStockage' = 'Jeu et performances|Stockage et nettoyage'
    'CAP_AppsArrierePlan' = 'Jeu et performances|Processeur et mémoire'
    'CAP_ArretRapide' = 'Alimentation et démarrage|Démarrage et arrêt'
    'CAP_EdgeDesinstaller' = 'Applis Windows|Edge, OneDrive, Copilot'
    'CAP_Extensions' = 'Explorateur Windows|Affichage des fichiers'
    'CAP_GameDVR' = 'Jeu et performances|Jeu'
    'CAP_Maintenance' = 'Jeu et performances|Stockage et nettoyage'
    'CAP_MenuClassique' = 'Explorateur Windows|Menu clic droit'
    'CAP_MenuRapide' = 'Jeu et performances|Processeur et mémoire'
    'CAP_NettoyageTemp' = 'Jeu et performances|Stockage et nettoyage'
    'CAP_PerfUltimes' = 'Alimentation et démarrage|Alimentation et veille'
    'CAP_PilotesAuto' = 'Mises à jour|Pilotes'
    'CAP_ProfilJeux' = 'Jeu et performances|Jeu'
    'CAP_ServicesCapet' = 'Jeu et performances|Processeur et mémoire'
    'CAP_SourisMarkC' = 'Jeu et performances|Souris et clavier'
    'CAP_TIW_Astuces' = 'Confidentialité|Pubs et suggestions'
    'CAP_TIW_BarreGauche' = 'Interface|Barre des tâches et menu Démarrer'
    'CAP_TIW_Boot10X' = 'Alimentation et démarrage|Démarrage et arrêt'
    'CAP_TIW_BoutonsBarre' = 'Interface|Barre des tâches et menu Démarrer'
    'CAP_TIW_ChromeRapport' = 'Confidentialité|Logiciels tiers'
    'CAP_TIW_EffetsVisuels' = 'Interface|Apparence'
    'CAP_TIW_FirefoxTelemetrie' = 'Confidentialité|Logiciels tiers'
    'CAP_TIW_MediaPlayer' = 'Confidentialité|Logiciels tiers'
    'CAP_TIW_MisesAJourTiers' = 'Confidentialité|Logiciels tiers'
    'CAP_TIW_ModeSombre' = 'Interface|Apparence'
    'CAP_TIW_Office' = 'Confidentialité|Logiciels tiers'
    'CAP_TIW_OneDrive' = 'Applis Windows|Edge, OneDrive, Copilot'
    'CAP_TIW_PareFeuTelemetrie' = 'Confidentialité|Télémétrie et diagnostic'
    'CAP_TIW_PowerThrottling' = 'Jeu et performances|Processeur et mémoire'
    'CAP_TIW_SnapAssist' = 'Interface|Fenêtres et notifications'
    'CAP_TIW_TPM' = 'Sécurité|Système'
    'CAP_TIW_Telemetrie' = 'Confidentialité|Télémétrie et diagnostic'
    'CAP_TIW_Transparence' = 'Interface|Apparence'
    'CAP_VeillePro' = 'Alimentation et démarrage|Alimentation et veille'
    'CAP_WebViewDesinstaller' = 'Applis Windows|Edge, OneDrive, Copilot'
    'CompressionMemoire' = 'Jeu et performances|Processeur et mémoire'
    'DossiersAuto' = 'Explorateur Windows|Affichage des fichiers'
    'EconomiesUSB' = 'Alimentation et démarrage|Alimentation et veille'
    'EcranBleuDetaille' = 'Alimentation et démarrage|Démarrage et arrêt'
    'EcranVerrouillage' = 'Interface|Connexion et verrouillage'
    'EdgeAlleger' = 'Applis Windows|Edge, OneDrive, Copilot'
    'ClesAccesNavigateurs' = 'Confidentialité|Logiciels tiers'
    'BloquerClesAcces' = 'Confidentialité|Logiciels tiers'
    'Extensions' = 'Explorateur Windows|Affichage des fichiers'
    'F8' = 'Alimentation et démarrage|Démarrage et arrêt'
    'FichiersTemp' = 'Jeu et performances|Stockage et nettoyage'
    'FinDeTache' = 'Interface|Barre des tâches et menu Démarrer'
    'GameDVR' = 'Jeu et performances|Jeu'
    'HAGS' = 'Graphismes|Carte graphique'
    'HVCI' = 'Sécurité|Defender et protections'
    'JeuxFenetre' = 'Graphismes|Carte graphique'
    'ExclusionsJeux' = 'Jeu et performances|Jeu'
    'Hibernation' = 'Alimentation et démarrage|Alimentation et veille'
    'HistoriqueActivite' = 'Confidentialité|Télémétrie et diagnostic'
    'Indexation' = 'Jeu et performances|Stockage et nettoyage'
    'Localisation' = 'Confidentialité|Télémétrie et diagnostic'
    'MPO' = 'Graphismes|Carte graphique'
    'ModeJeu' = 'Jeu et performances|Jeu'
    'OptimisationDistribution' = 'Mises à jour|Windows Update'
    'PlanUltime' = 'Alimentation et démarrage|Alimentation et veille'
    'PollingArrierePlan' = 'Jeu et performances|Souris et clavier'
    'ProfilMultimedia' = 'Jeu et performances|Jeu'
    'RapportsErreurs' = 'Confidentialité|Télémétrie et diagnostic'
    'RechercheWeb' = 'Confidentialité|Pubs et suggestions'
    'ServicesInutiles' = 'Jeu et performances|Processeur et mémoire'
    'Suggestions' = 'Confidentialité|Pubs et suggestions'
    'Telemetrie' = 'Confidentialité|Télémétrie et diagnostic'
    'ThemeSombre' = 'Interface|Apparence'
    'TouchesRemanentes' = 'Jeu et performances|Souris et clavier'
    # Réglages d'Ultimate devenus des interrupteurs (catalogue\Ultimate.ps1).
    'ULT_MsiGpu' = 'Graphismes|Carte graphique'
    'ULT_NvidiaHdcp' = 'Graphismes|Carte graphique'
    'ULT_NvidiaP0' = 'Graphismes|Carte graphique'
    'ULT_HCIF' = 'Jeu et performances|Jeu'
    'ULT_FSE' = 'Jeu et performances|Jeu'
    'ULT_ToucheWindows' = 'Jeu et performances|Souris et clavier'
    'ULT_CartesReseau' = 'Réseau|Réseau'
    'ULT_Spectre' = 'Sécurité|Defender et protections'
    'ULT_SignaturePilotes' = 'Sécurité|Defender et protections'
    'ULT_PiloteNvme' = 'Jeu et performances|Stockage et nettoyage'
    'ULT_CacheDisques' = 'Jeu et performances|Stockage et nettoyage'
    # Scripts d'Ultimate gardés : outils qui demandent le nom d'un programme (page Outils).
    'ULT:8 Advanced\10 Priority.ps1' = 'Outils|Pour un jeu précis'
    'ULT:8 Advanced\8 Smt Ht.ps1' = 'Outils|Pour un jeu précis'
    'ULT:8 Advanced\9 Core 1 Thread 1.ps1' = 'Outils|Pour un jeu précis'
    'VerrNum' = 'Jeu et performances|Souris et clavier'
    'VieuxJeux' = 'Graphismes|Carte graphique'
    'WA_AdminIntegre' = 'Sécurité|Comptes et contrôle de compte'
    'WA_AeroShake' = 'Interface|Fenêtres et notifications'
    'WA_AeroSnap' = 'Interface|Fenêtres et notifications'
    'WA_AltTabClassique' = 'Interface|Fenêtres et notifications'
    'WA_AnimLentes' = 'Interface|Apparence'
    'WA_Autocompletion' = 'Explorateur Windows|Copier, ouvrir, supprimer'
    'WA_BlocageTelechargements' = 'Sécurité|Defender et protections'
    'WA_BorduresFines' = 'Interface|Apparence'
    'WA_BoutonArret' = 'Interface|Connexion et verrouillage'
    'WA_CentreNotif' = 'Interface|Fenêtres et notifications'
    'WA_Chkdsk' = 'Alimentation et démarrage|Démarrage et arrêt'
    'WA_ThemeIcones' = 'Interface|Apparence'
    'WA_ThemeCurseurs' = 'Interface|Apparence'
    'WA_IconesSerrees' = 'Interface|Apparence'
    'WA_ReparationAuto' = 'Alimentation et démarrage|Démarrage et arrêt'
    'WA_OptionsAvancees' = 'Alimentation et démarrage|Démarrage et arrêt'
    'WA_PubsExplorateur' = 'Explorateur Windows|Accueil et fichiers récents'
    'WA_VoletReseau' = 'Explorateur Windows|Colonne de gauche'
    'WA_VoletOneDrive' = 'Explorateur Windows|Colonne de gauche'
    'WA_VoletTousDossiers' = 'Explorateur Windows|Colonne de gauche'
    'WA_VoletDevelopper' = 'Explorateur Windows|Colonne de gauche'
    'WA_MenuCopierVers' = 'Explorateur Windows|Menu clic droit'
    'WA_MenuDebloquer' = 'Explorateur Windows|Menu clic droit'
    'WA_MenuEmpreinte' = 'Explorateur Windows|Menu clic droit'
    'WA_MenuFigees' = 'Explorateur Windows|Menu clic droit'
    'WA_MenuExplorateur' = 'Explorateur Windows|Menu clic droit'
    'WA_Clignotement' = 'Interface|Barre des tâches et menu Démarrer'
    'WA_Cortana' = 'Applis Windows|Edge, OneDrive, Copilot'
    'WA_CrashClavier' = 'Jeu et performances|Souris et clavier'
    'WA_CtrlAltSuppr' = 'Interface|Connexion et verrouillage'
    'WA_DefenderIcone' = 'Sécurité|Defender et protections'
    'WA_DefenderOff' = 'Sécurité|Defender et protections'
    'WA_DefenderPUA' = 'Sécurité|Defender et protections'
    'WA_DefilementFin' = 'Interface|Apparence'
    'WA_DemarrageApplis' = 'Jeu et performances|Processeur et mémoire'
    'WA_DernierUtilisateur' = 'Interface|Connexion et verrouillage'
    'WA_DerniereConnexion' = 'Interface|Connexion et verrouillage'
    'WA_DerniereFenetre' = 'Interface|Barre des tâches et menu Démarrer'
    'WA_EcranBleuDetails' = 'Alimentation et démarrage|Démarrage et arrêt'
    'WA_EcranVerrouillage' = 'Interface|Connexion et verrouillage'
    'WA_EthernetLimite' = 'Réseau|Réseau'
    'WA_FaireTous' = 'Explorateur Windows|Copier, ouvrir, supprimer'
    'WA_FlecheRaccourci' = 'Explorateur Windows|Affichage des fichiers'
    'WA_FlechesCompresses' = 'Explorateur Windows|Affichage des fichiers'
    'WA_FlouConnexion' = 'Interface|Connexion et verrouillage'
    'WA_FondEcran' = 'Interface|Apparence'
    'WA_Glisser' = 'Jeu et performances|Souris et clavier'
    'WA_GlisserDeplacer' = 'Explorateur Windows|Copier, ouvrir, supprimer'
    'WA_Ink' = 'Applis Windows|Fonctions Windows'
    'WA_LecteursUAC' = 'Réseau|Réseau'
    'WA_LettresAvant' = 'Explorateur Windows|Ce PC et ouverture'
    'WA_MasquerAccueil' = 'Explorateur Windows|Colonne de gauche'
    'WA_MasquerGalerie' = 'Explorateur Windows|Colonne de gauche'
    'WA_Menu15' = 'Explorateur Windows|Menu clic droit'
    'WA_MenuAlimentation' = 'Explorateur Windows|Menu clic droit'
    'WA_MenuBash' = 'Explorateur Windows|Menu clic droit'
    'WA_MenuCab' = 'Explorateur Windows|Menu clic droit'
    'WA_MenuChiffrer' = 'Explorateur Windows|Menu clic droit'
    'WA_MenuCmd' = 'Explorateur Windows|Menu clic droit'
    'WA_MenuMsi' = 'Explorateur Windows|Menu clic droit'
    'WA_MenuPossession' = 'Explorateur Windows|Menu clic droit'
    'WA_MenuVbs' = 'Explorateur Windows|Menu clic droit'
    'WA_MessagesDetailles' = 'Alimentation et démarrage|Démarrage et arrêt'
    'WA_MotDePasseVeille' = 'Alimentation et démarrage|Alimentation et veille'
    'WA_NouvellesApplis' = 'Explorateur Windows|Copier, ouvrir, supprimer'
    'WA_OeilMotDePasse' = 'Confidentialité|Télémétrie et diagnostic'
    'WA_OuvrirCePC' = 'Explorateur Windows|Ce PC et ouverture'
    'WA_PartagesAdmin' = 'Réseau|Réseau'
    'WA_PasDeRedemarrage' = 'Mises à jour|Windows Update'
    'WA_PilotesWU' = 'Mises à jour|Pilotes'
    'WA_RechercheStore' = 'Explorateur Windows|Copier, ouvrir, supprimer'
    'WA_RechercheWeb' = 'Confidentialité|Pubs et suggestions'
    'WA_ReseauConnexion' = 'Interface|Connexion et verrouillage'
    'WA_Routeur' = 'Réseau|Réseau'
    'WA_Secondes' = 'Interface|Barre des tâches et menu Démarrer'
    'WA_SonDemarrage' = 'Graphismes|Écran et son'
    'WA_StoreAuto' = 'Applis Windows|Store et applis'
    'WA_TexteRaccourci' = 'Explorateur Windows|Affichage des fichiers'
    'WA_TitresColores' = 'Interface|Apparence'
    'WA_TitresInactifs' = 'Interface|Apparence'
    'WA_Transparence' = 'Interface|Barre des tâches et menu Démarrer'
    'WA_UACAdmin' = 'Sécurité|Comptes et contrôle de compte'
    'WA_UACOff' = 'Sécurité|Comptes et contrôle de compte'
    'WA_USBLectureSeule' = 'Sécurité|Defender et protections'
    'WA_VersionBureau' = 'Interface|Apparence'
    'WA_VisionneusePhotos' = 'Applis Windows|Store et applis'
    'WA_VoletBibliotheques' = 'Explorateur Windows|Colonne de gauche'
    'WA_VoletCorbeille' = 'Explorateur Windows|Colonne de gauche'
    'WA_XMouse' = 'Jeu et performances|Souris et clavier'
    'WPBT' = 'Sécurité|Defender et protections'
    'WU_MAJDefaut' = 'Mises à jour|Windows Update'
    'WU_MAJDesactiver' = 'Mises à jour|Windows Update'
    'WU_MAJSecurite' = 'Mises à jour|Windows Update'
    'WU_MPOComplet' = 'Graphismes|Carte graphique'
    'WU_SSH' = 'Réseau|Réseau'
    'WU_WPFFeatureEnableLegacyRecovery' = 'Alimentation et démarrage|Démarrage et arrêt'
    'WU_WPFFeatureRegBackup' = 'Sécurité|Système'
    'WU_WPFFeaturenfs' = 'Réseau|Réseau'
    'WU_WPFFeaturesSandbox' = 'Applis Windows|Fonctions Windows'
    'WU_WPFFeaturesdotnet' = 'Graphismes|Carte graphique'
    'WU_WPFFeatureshyperv' = 'Applis Windows|Fonctions Windows'
    'WU_WPFFeatureslegacymedia' = 'Graphismes|Carte graphique'
    'WU_WPFFeaturewsl' = 'Applis Windows|Fonctions Windows'
    'WU_WPFToggleBatteryPercentage' = 'Alimentation et démarrage|Alimentation et veille'
    'WU_WPFToggleBingSearch' = 'Confidentialité|Pubs et suggestions'
    'WU_WPFToggleDarkMode' = 'Interface|Apparence'
    'WU_WPFToggleDetailedBSoD' = 'Alimentation et démarrage|Démarrage et arrêt'
    'WU_WPFToggleDisableLockscreen' = 'Interface|Connexion et verrouillage'
    'WU_WPFToggleGameMode' = 'Jeu et performances|Jeu'
    'WU_WPFToggleHiddenFiles' = 'Explorateur Windows|Affichage des fichiers'
    'WU_WPFToggleHideSettingsHome' = 'Confidentialité|Pubs et suggestions'
    'WU_WPFToggleLoginBlur' = 'Interface|Connexion et verrouillage'
    'WU_WPFToggleLongPaths' = 'Jeu et performances|Stockage et nettoyage'
    'WU_WPFToggleMouseAcceleration' = 'Jeu et performances|Souris et clavier'
    'WU_WPFToggleNewOutlook' = 'Confidentialité|Logiciels tiers'
    'WU_WPFToggleNumLock' = 'Jeu et performances|Souris et clavier'
    'WU_WPFToggleS3Sleep' = 'Alimentation et démarrage|Alimentation et veille'
    'WU_WPFToggleScrollbars' = 'Interface|Apparence'
    'WU_WPFToggleShowExt' = 'Explorateur Windows|Affichage des fichiers'
    'WU_WPFToggleStandbyFix' = 'Alimentation et démarrage|Alimentation et veille'
    'WU_WPFToggleStartMenuRecommendations' = 'Confidentialité|Pubs et suggestions'
    'WU_WPFToggleStickyKeys' = 'Jeu et performances|Souris et clavier'
    'WU_WPFToggleTaskView' = 'Interface|Barre des tâches et menu Démarrer'
    'WU_WPFToggleTaskbarAlignment' = 'Interface|Barre des tâches et menu Démarrer'
    'WU_WPFToggleTaskbarSearch' = 'Interface|Barre des tâches et menu Démarrer'
    'WU_WPFToggleVerboseLogon' = 'Alimentation et démarrage|Démarrage et arrêt'
    'WU_WPFToggleWindowSnapping' = 'Interface|Fenêtres et notifications'
    'WU_WPFTweaksActivity' = 'Confidentialité|Télémétrie et diagnostic'
    'WU_WPFTweaksBlockAdobeNet' = 'Confidentialité|Logiciels tiers'
    'WU_WPFTweaksBraveDebloat' = 'Confidentialité|Logiciels tiers'
    'WU_WPFTweaksConsumerFeatures' = 'Confidentialité|Pubs et suggestions'
    'WU_WPFTweaksDeleteTempFiles' = 'Jeu et performances|Stockage et nettoyage'
    'WU_WPFTweaksDeliveryOptimization' = 'Mises à jour|Windows Update'
    'WU_WPFTweaksDisableBGapps' = 'Jeu et performances|Processeur et mémoire'
    'WU_WPFTweaksDisableBitLocker' = 'Sécurité|Système'
    'WU_WPFTweaksDisableExplorerAutoDiscovery' = 'Explorateur Windows|Affichage des fichiers'
    'WU_WPFTweaksDisableIPv6' = 'Réseau|Réseau'
    'WU_WPFTweaksDisableNotifications' = 'Interface|Fenêtres et notifications'
    'WU_WPFTweaksDisableSearchIndexing' = 'Jeu et performances|Stockage et nettoyage'
    'WU_WPFTweaksDisableStoreSearch' = 'Confidentialité|Pubs et suggestions'
    'WU_WPFTweaksDisableWarningForUnsignedRdp' = 'Réseau|Réseau'
    'WU_WPFTweaksDiskCleanup' = 'Jeu et performances|Stockage et nettoyage'
    'WU_WPFTweaksDisplay' = 'Interface|Apparence'
    'WU_WPFTweaksEdgeDebloat' = 'Applis Windows|Edge, OneDrive, Copilot'
    'WU_WPFTweaksEndTaskOnTaskbar' = 'Interface|Barre des tâches et menu Démarrer'
    'WU_WPFTweaksHiber' = 'Alimentation et démarrage|Alimentation et veille'
    'WU_WPFTweaksIPv46' = 'Réseau|Réseau'
    'WU_WPFTweaksLocation' = 'Confidentialité|Télémétrie et diagnostic'
    'WU_WPFTweaksLogiBlock' = 'Confidentialité|Logiciels tiers'
    'WU_WPFTweaksPreventDeviceMetadataFromNetwork' = 'Confidentialité|Pubs et suggestions'
    'WU_WPFTweaksRazerBlock' = 'Confidentialité|Logiciels tiers'
    'WU_WPFTweaksRemoveEdge' = 'Applis Windows|Edge, OneDrive, Copilot'
    'WU_WPFTweaksRemoveHomeAndGallery' = 'Explorateur Windows|Colonne de gauche'
    'WU_WPFTweaksRemoveOneDrive' = 'Applis Windows|Edge, OneDrive, Copilot'
    'WU_WPFTweaksReservedStorage' = 'Jeu et performances|Stockage et nettoyage'
    'WU_WPFTweaksRestorePoint' = 'Sécurité|Système'
    'WU_WPFTweaksRevertStartMenu' = 'Interface|Barre des tâches et menu Démarrer'
    'WU_WPFTweaksRightClickMenu' = 'Explorateur Windows|Menu clic droit'
    'WU_WPFTweaksServices' = 'Jeu et performances|Processeur et mémoire'
    'WU_WPFTweaksStorage' = 'Jeu et performances|Stockage et nettoyage'
    'WU_WPFTweaksSvcHostSplitting' = 'Jeu et performances|Processeur et mémoire'
    'WU_WPFTweaksTelemetry' = 'Confidentialité|Télémétrie et diagnostic'
    'WU_WPFTweaksTeredo' = 'Réseau|Réseau'
    'WU_WPFTweaksUTC' = 'Alimentation et démarrage|Démarrage et arrêt'
    'WU_WPFTweaksWPBT' = 'Sécurité|Defender et protections'
    'WU_WPFTweaksWidget' = 'Interface|Barre des tâches et menu Démarrer'
    'WU_WPFTweaksWindowsAI' = 'Confidentialité|Télémétrie et diagnostic'
}

# Fusions : le même effet existe dans plusieurs outils, avec des valeurs en plus d'un côté ou de l'autre.
# Le réglage de droite reçoit les valeurs de registre, services et scripts de celui de gauche, qui est masqué.
# Une seule ligne fait donc tout ce que faisaient les deux. L'ancienne reste annulable via « Tout annuler ».
$Script:Fusions = [ordered]@{
    'CAP_AppsArrierePlan' = 'AppsArrierePlan'
    'CAP_GameDVR' = 'GameDVR'
    'CAP_TIW_Astuces' = 'Suggestions'
    'WU_WPFTweaksConsumerFeatures' = 'Suggestions'
    'TIW_ContenuSuggere' = 'Suggestions'
    'CAP_TIW_EffetsVisuels' = 'WU_WPFTweaksDisplay'
    'CAP_TIW_Telemetrie' = 'Telemetrie'
    'WU_WPFTweaksTelemetry' = 'Telemetrie'
    'CAP_TIW_OneDrive' = 'WU_WPFTweaksRemoveOneDrive'
    'WU_WPFTweaksEdgeDebloat' = 'EdgeAlleger'
    'WA_AeroSnap' = 'WU_WPFToggleWindowSnapping'
    'WA_CentreNotif' = 'WU_WPFTweaksDisableNotifications'
}

# Doublons : même réglage dans plusieurs outils. Seule la version de droite est affichée,
# avec les sources des deux. La version masquée reste annulable via « Tout annuler ».
$Script:Doublons = @{
    # Touches rémanentes de WinUtil (Flags = 58 en DWORD) : plus fondue depuis le 02/01/2027, la ligne gardée ne coupe que le raccourci.
    'WU_WPFToggleStickyKeys' = 'TouchesRemanentes'
    'CAP_TIW_PareFeuTelemetrie' = 'WSB_Espions'
    'CAP_TIW_BoutonsBarre' = 'WU_WPFToggleTaskbarSearch'
    'WU_WPFTweaksRemoveHomeAndGallery' = 'WA_MasquerAccueil'
    'WU_WPFToggleGameMode' = 'ModeJeu'
    'CAP_Extensions' = 'Extensions'
    'CAP_NettoyageTemp' = 'FichiersTemp'
    'CAP_TIW_BarreGauche' = 'WU_WPFToggleTaskbarAlignment'
    'CAP_TIW_ModeSombre' = 'ThemeSombre'
    'CAP_VeillePro' = 'Hibernation'
    'WA_EcranBleuDetails' = 'EcranBleuDetaille'
    'WA_EcranVerrouillage' = 'EcranVerrouillage'
    'WA_FlouConnexion' = 'WU_WPFToggleLoginBlur'
    'WA_RechercheWeb' = 'RechercheWeb'
    'WU_WPFToggleBingSearch' = 'RechercheWeb'
    'WU_WPFToggleDarkMode' = 'ThemeSombre'
    'WU_WPFToggleDetailedBSoD' = 'EcranBleuDetaille'
    'WU_WPFToggleDisableLockscreen' = 'EcranVerrouillage'
    'WU_WPFToggleMouseAcceleration' = 'AccelSouris'
    'WU_WPFToggleNumLock' = 'VerrNum'
    'WU_WPFToggleShowExt' = 'Extensions'
    'WU_WPFTweaksActivity' = 'HistoriqueActivite'
    'WU_WPFTweaksDeleteTempFiles' = 'FichiersTemp'
    'WU_WPFTweaksDeliveryOptimization' = 'OptimisationDistribution'
    'WU_WPFTweaksDisableBGapps' = 'AppsArrierePlan'
    'WU_WPFTweaksDisableSearchIndexing' = 'Indexation'
    'WU_WPFTweaksEndTaskOnTaskbar' = 'FinDeTache'
    'WU_WPFTweaksHiber' = 'Hibernation'
    'WU_WPFTweaksLocation' = 'Localisation'
    'WU_WPFTweaksPreventDeviceMetadataFromNetwork' = 'AppsCompagnons'
    'WU_WPFTweaksStorage' = 'AssistantStockage'
    'WU_WPFTweaksWPBT' = 'WPBT'
    'WU_WPFToggleVerboseLogon' = 'WA_MessagesDetailles'
    # Même réglage proposé par deux sources : une seule ligne (03/12).
    'CAP_PerfUltimes' = 'PlanUltime'
    'WU_WPFFeatureEnableLegacyRecovery' = 'F8'
    'WU_WPFTweaksDisableExplorerAutoDiscovery' = 'DossiersAuto'
    'WU_WPFTweaksRightClickMenu' = 'CAP_MenuClassique'
    'CAP_EdgeDesinstaller' = 'WU_WPFTweaksRemoveEdge'
    # Plus une fusion (05/12) : les priorités de la tâche « Games » ne servent à aucun jeu. Une seule ligne, sans ces valeurs.
    'CAP_ProfilJeux' = 'ProfilMultimedia'
}

# Réglages repris par une page de l'appli, qui les montre carte par carte avec l'état réel du pilote :
# « Couper les économies d'énergie de la carte réseau » (Ultimate) est dans la page Carte réseau, en deux lignes
# (économies d'énergie, réveil par le réseau). Masqué ici ; s'il a été appliqué, « Tout annuler » le reprend toujours.
$Script:RepriseParUnePage = @{ 'ULT_CartesReseau' = 'Carte réseau' }
foreach ($t in @($Script:Tweaks)) { if ($t -is [hashtable] -and $t.Id -and $Script:RepriseParUnePage.ContainsKey([string]$t.Id)) { $t.Masque = $true } }

# Lots de services : chaque service a déjà sa ligne dans la page Services (avec un interrupteur par groupe).
# Le lot est masqué ; ses services gardent la source du lot (page Crédits).
$Script:Dissous = @('ServicesInutiles', 'WU_WPFTweaksServices', 'CAP_ServicesCapet')

# Une valeur, une seule ligne : le service des rapports d'erreurs (WerSvc) appartient à « Rapports d'erreurs »,
# pas à la télémétrie (sinon éteindre l'un remettait le service de l'autre).
$Script:RetraitsServices = @{ 'Telemetrie' = @('WerSvc') }

# Profils : un clic coche tout ce qui correspond à un usage, dans toutes les pages.
# Reglages = Id cochés ; Preset = réglages de « Ma sélection » portant ce preset ; Services = services verts sans usage particulier,
# plus ceux dont tous les usages figurent dans CouperUsages. Rien n'est appliqué sans « Appliquer » ; orange et rouge demandent confirmation.
$Script:Profils = [ordered]@{
    'Recommandé' = @{ Glyphe = 'E734'; Description = 'Sans risque, utile au quotidien et en jeu.'; Preset = 'Recommande'; Reglages = @(); CouperUsages = @() }
    'Gamer' = @{ Glyphe = 'E7FC'; Description = 'Recommandé + moins de latence en jeu. Xbox, manettes, Store, notifications et anti-triche intacts.'; Preset = $null; Reglages = @('FinDeTache', 'WPBT', 'AppsCompagnons', 'EcranBleuDetaille', 'Telemetrie', 'HistoriqueActivite', 'Localisation', 'OptimisationDistribution', 'Suggestions', 'RechercheWeb', 'AssistantStockage', 'EdgeAlleger', 'Extensions', 'ThemeSombre', 'DossiersAuto', 'FichiersTemp', 'WU_WPFTweaksConsumerFeatures', 'WU_WPFTweaksDisableStoreSearch', 'CAP_TIW_Astuces', 'WA_NouvellesApplis', 'WA_RechercheStore', 'WU_WPFToggleStartMenuRecommendations', 'CAP_TIW_Telemetrie', 'CAP_TIW_ChromeRapport', 'CAP_TIW_FirefoxTelemetrie', 'CAP_TIW_Office', 'CAP_TIW_MediaPlayer', 'WU_WPFTweaksWidget', 'WA_PasDeRedemarrage', 'CAP_MenuClassique', 'WA_Cortana', 'WU_WPFTweaksLogiBlock', 'Hibernation', 'ModeJeu', 'GameDVR', 'PlanUltime', 'EconomiesUSB', 'AccelSouris', 'PollingArrierePlan', 'TouchesRemanentes', 'VieuxJeux', 'CAP_MenuRapide', 'WA_DemarrageApplis', 'ProfilMultimedia', 'JeuxFenetre', 'WA_OuvrirCePC', 'WA_MasquerGalerie', 'SonAppels', 'TrimSSD'); CouperUsages = @() }
    'Stream / Gaming' = @{ Glyphe = 'E714'; Description = 'Comme Gamer, sans saccades d''audio ni d''OBS. Webcam, capture et micro intacts.'; Preset = $null; Reglages = @('FinDeTache', 'WPBT', 'AppsCompagnons', 'EcranBleuDetaille', 'Telemetrie', 'HistoriqueActivite', 'Localisation', 'OptimisationDistribution', 'Suggestions', 'RechercheWeb', 'AssistantStockage', 'EdgeAlleger', 'Extensions', 'ThemeSombre', 'DossiersAuto', 'FichiersTemp', 'WU_WPFTweaksConsumerFeatures', 'WU_WPFTweaksDisableStoreSearch', 'CAP_TIW_Astuces', 'WA_NouvellesApplis', 'WA_RechercheStore', 'WU_WPFToggleStartMenuRecommendations', 'CAP_TIW_Telemetrie', 'CAP_TIW_ChromeRapport', 'CAP_TIW_FirefoxTelemetrie', 'CAP_TIW_Office', 'CAP_TIW_MediaPlayer', 'WU_WPFTweaksWidget', 'WA_PasDeRedemarrage', 'CAP_MenuClassique', 'WA_Cortana', 'WU_WPFTweaksLogiBlock', 'Hibernation', 'ModeJeu', 'GameDVR', 'PlanUltime', 'EconomiesUSB', 'AccelSouris', 'PollingArrierePlan', 'TouchesRemanentes', 'VieuxJeux', 'CAP_MenuRapide', 'WA_DemarrageApplis', 'JeuxFenetre', 'WA_OuvrirCePC', 'WA_MasquerGalerie', 'SonAppels', 'TrimSSD'); CouperUsages = @() }
    'Bureautique' = @{ Glyphe = 'E8A5'; Description = 'Confidentialité et confort. Garde recherche, impression, Bluetooth et VPN.'; Preset = $null; Reglages = @('FinDeTache', 'WPBT', 'AppsCompagnons', 'EcranBleuDetaille', 'Telemetrie', 'HistoriqueActivite', 'Localisation', 'OptimisationDistribution', 'Suggestions', 'RechercheWeb', 'AssistantStockage', 'EdgeAlleger', 'Extensions', 'ThemeSombre', 'DossiersAuto', 'FichiersTemp', 'WU_WPFTweaksConsumerFeatures', 'WU_WPFTweaksDisableStoreSearch', 'CAP_TIW_Astuces', 'WA_NouvellesApplis', 'WA_RechercheStore', 'WU_WPFToggleStartMenuRecommendations', 'CAP_TIW_Telemetrie', 'CAP_TIW_ChromeRapport', 'CAP_TIW_FirefoxTelemetrie', 'CAP_TIW_Office', 'CAP_TIW_MediaPlayer', 'WU_WPFTweaksWidget', 'WA_PasDeRedemarrage', 'CAP_MenuClassique', 'WA_Cortana', 'WU_WPFTweaksLogiBlock', 'Hibernation', 'WA_OuvrirCePC', 'WA_Autocompletion', 'VerrNum', 'TrimSSD'); CouperUsages = @() }
    'Minimal' = @{ Glyphe = 'E945'; Description = 'Le plus léger possible, pour un PC dédié au jeu. Coupe aussi impression, effets et notifications.'; Preset = 'Agressif'; Reglages = @('FinDeTache', 'WPBT', 'AppsCompagnons', 'EcranBleuDetaille', 'Telemetrie', 'HistoriqueActivite', 'Localisation', 'OptimisationDistribution', 'Suggestions', 'RechercheWeb', 'AppsArrierePlan', 'AssistantStockage', 'EdgeAlleger', 'Extensions', 'ThemeSombre', 'DossiersAuto', 'FichiersTemp', 'WU_WPFTweaksConsumerFeatures', 'WU_WPFTweaksDisableStoreSearch', 'CAP_TIW_Astuces', 'WA_NouvellesApplis', 'WA_RechercheStore', 'WU_WPFToggleStartMenuRecommendations', 'CAP_TIW_Telemetrie', 'CAP_TIW_ChromeRapport', 'CAP_TIW_FirefoxTelemetrie', 'CAP_TIW_Office', 'CAP_TIW_MediaPlayer', 'WU_WPFTweaksWidget', 'WA_PasDeRedemarrage', 'CAP_MenuClassique', 'WA_Cortana', 'WU_WPFTweaksLogiBlock', 'Hibernation', 'ModeJeu', 'GameDVR', 'PlanUltime', 'EconomiesUSB', 'AccelSouris', 'PollingArrierePlan', 'TouchesRemanentes', 'VieuxJeux', 'CAP_MenuRapide', 'WA_DemarrageApplis', 'RapportsErreurs', 'ProfilMultimedia', 'Indexation', 'EcranVerrouillage', 'WU_WPFTweaksDisableNotifications', 'CAP_TIW_Transparence', 'CAP_TIW_EffetsVisuels', 'WA_MasquerAccueil', 'WA_MasquerGalerie', 'WA_OuvrirCePC', 'WU_WPFToggleTaskbarSearch', 'WU_WPFToggleTaskView', 'TIW_BoutonChat', 'TIW_BoutonWidgets', 'CAP_Maintenance', 'WU_WPFTweaksDiskCleanup', 'SonAppels', 'TrimSSD'); CouperUsages = @('Imprimante', 'Scanner', 'Cast', 'VR', 'MIDI', 'Bureau à distance', 'Téléphone', 'Partage de connexion', 'Assistant vocal', 'Localisation', 'Windows Hello', 'Chiffrement', 'Appareils connectés', 'Dépannage', 'Multimédia', 'Recherche', 'Courrier et calendrier') }
}

# Réglages qui affaiblissent une protection de Windows (antivirus, contrôle de compte, SmartScreen, pare-feu, mises à
# jour de sécurité…). Ils restent dans Tweakium, mais chaque ligne le dit en couleur sous son nom, Tweakium demande
# toujours avant (jamais vert, jamais « Activer les réglages sans risque ») et la fenêtre de confirmation le répète.
# Le texte dit en une phrase ce que le PC perd.
$Script:Protections = @{
    'WA_DefenderOff'            = 'plus aucun antivirus n''arrête un programme malveillant.'
    'WA_UACOff'                 = 'un programme obtient les droits administrateur sans te demander.'
    'ExclusionsJeux'            = 'Defender n''analyse plus les dossiers de jeux ni les caches de shaders.'
    'WA_BlocageTelechargements' = 'SmartScreen ne prévient plus avant d''ouvrir un fichier venu d''Internet.'
    'HVCI'                      = 'plus de protection contre les pilotes malveillants.'
    'ULT_Spectre'               = 'plus de protection contre les failles Spectre et Meltdown du processeur.'
    'ULT_SignaturePilotes'      = 'un pilote piégé peut s''installer sans être bloqué.'
    'WSB_Annexes'               = 'SmartScreen et la protection cloud de Defender ne joignent plus Microsoft.'
    'WSB_MisesAJour'            = 'plus de mises à jour de sécurité ni de nouvelles signatures pour Defender.'
    'WU_MAJDesactiver'          = 'plus de mises à jour de sécurité ni de nouvelles signatures pour Defender.'
    'SVC_wuauserv'              = 'plus de mises à jour de sécurité ni de nouvelles signatures pour Defender.'
    'SVC_mpssvc'                = 'plus de pare-feu : le PC est exposé sur le réseau.'
    'SVC_BFE'                   = 'le pare-feu de Windows s''arrête avec lui.'
    'W11D_EnvoiEchantillons'    = 'Defender ne bloque plus en quelques secondes un programme malveillant tout nouveau.'
}

# Au choix : réglages de goût (apparence, barre des tâches, clic droit, Explorateur…) ou de choix personnel (DNS,
# permissions, fonctions à installer). Sans risque, mais personne ne veut TOUS les avoir : « Activer les réglages sans
# risque » d'une page et « Où en est ton PC » les laissent de côté. Ils restent dans les profils qui les citent.
# Un nom peut finir par * (tous les réglages qui commencent ainsi).
$Script:AuChoix = @(
    # Interface
    'ThemeSombre', 'EcranVerrouillage', 'WU_WPFTweaksRevertStartMenu', 'WU_WPFTweaksDisplay', 'WU_WPFToggleScrollbars', 'WU_WPFToggleWindowSnapping',
    'WU_WPFToggleLoginBlur', 'WU_WPFToggleTaskbarAlignment', 'WU_WPFToggleTaskbarSearch', 'WU_WPFToggleTaskView', 'CAP_TIW_Transparence',
    'CAP_TIW_SnapAssist', 'WA_TitresColores', 'WA_TitresInactifs', 'WA_AnimLentes', 'WA_AltTabClassique', 'WA_DefilementFin', 'WA_BorduresFines',
    'WA_AeroShake', 'WA_CtrlAltSuppr', 'WA_DernierUtilisateur', 'WA_ReseauConnexion', 'WA_DerniereConnexion', 'WA_Secondes', 'WA_Clignotement',
    'WA_FondEcran', 'WA_VersionBureau', 'WA_DerniereFenetre', 'WA_Transparence', 'WA_ThemeIcones', 'WA_ThemeCurseurs', 'WA_IconesSerrees',
    'TIW_BoutonWidgets', 'TIW_BoutonChat', 'TIW_BarreEcranPrincipal', 'TIW_PetiteBarre', 'TIW_PlusUtilisees', 'TIW_AssistantAncrage', 'TIW_Autocollants',
    'W11D_SpotlightBureau', 'W11D_IconeSpotlight', 'W11D_MobileDemarrage', 'W11D_ToutesApplisListe', 'W11D_NePasRegrouper', 'W11D_BarreEcranFenetre',
    'W11D_BarreAncrage',
    # Explorateur et clic droit
    'EXP_CePCBureau', 'EXP_VoletLinux', 'EXP_CasesACocher', 'EXP_Compact', 'EXP_IconesSeules', 'EXP_PasDeRecents', 'EXP_PasDeFrequents',
    'EXP_ProcessusSepare', 'EXP_RouvrirDossiers', 'EXP_ConfirmerSuppression', 'EXP_NouveauAllege', 'WU_WPFToggleHiddenFiles', 'CAP_MenuClassique',
    'WA_Menu*', 'WA_Retirer*', 'WA_Volet*', 'WA_FaireTous', 'WA_FlecheRaccourci', 'WA_FlechesCompresses', 'WA_TexteRaccourci', 'WA_LettresAvant',
    'WA_Autocompletion', 'WA_OuvrirCePC', 'WA_MasquerGalerie', 'WA_MasquerAccueil', 'W11D_DossiersCePC',
    # Confort, son et démarrage
    'VerrNum', 'WA_Glisser', 'WA_SonDemarrage', 'CAP_TIW_Boot10X', 'WA_MessagesDetailles', 'WU_WPFToggleBatteryPercentage', 'WA_DefenderIcone',
    # Choix personnels : fonctions à installer, réseau, permissions, appareil perdu
    'WU_WPFFeaturenfs', 'WA_VisionneusePhotos', 'WA_Ink', 'WU_WPFTweaksIPv46', 'WU_WPFToggleNewOutlook', 'WU_WPFToggleHideSettingsHome',
    'WA_OeilMotDePasse', 'W11D_LocaliserAppareil', 'TIW_Perm*',
    # Navigateurs : ce qu'on peut vouloir garder (préchargement des pages, clés d'accès, Tor, récompenses et portefeuille de Brave…)
    'ClesAccesNavigateurs', 'NAV_Chrome_Prechargement', 'NAV_Firefox_Prechargement', 'NAV_Firefox_SauvegardeSession', 'NAV_Firefox_RechercheImage',
    'NAV_Firefox_VPN', 'NAV_Brave_Tor', 'NAV_Brave_Recompenses', 'NAV_Brave_Portefeuille', 'NAV_Brave_VPN', 'NAV_Edge_MiniMenu'
)

# Réglages rendus peu utiles par un autre déjà fait : l'interface grise la ligne et affiche la note.
# Ceux de l'Explorateur sont dans Explorateur.ps1.
$Script:Inutiles['TIW_BoutonWidgets'] = @{ Si = @('WU_WPFTweaksWidget'); Note = 'Peu utile : les widgets sont désinstallés.' }
$Script:Inutiles['WA_VoletOneDrive'] = @{ Si = @('WU_WPFTweaksRemoveOneDrive', 'CAP_TIW_OneDrive'); Note = 'Peu utile : OneDrive est désinstallé.' }
$Script:Inutiles['TIW_PermNotifications'] = @{ Si = @('WU_WPFTweaksDisableNotifications'); Note = 'Peu utile : toutes les notifications sont déjà coupées.' }
$Script:Inutiles['WA_Cortana'] = @{ Si = @('CAP_Appx_Microsoft_549981C3F5F10'); Note = 'Peu utile : Cortana n''est pas sur ce PC.' }
