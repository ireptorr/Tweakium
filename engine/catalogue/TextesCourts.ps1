# Textes courts : une phrase d'une ligne sous le nom de chaque réglage (le texte complet est dans « Détails »).
# C = la phrase courte ; N = un nom plus court (facultatif : il remplace le nom affiché, l'ancien reste cherchable).
# Les services « À garder » ont aussi leur phrase (SVC_…).
$Script:TextesCourts = @{
    'ModeJeu' = @{ C = 'Le jeu passe en priorité, sans mise à jour pendant la partie.' }
    'GameDVR' = @{ C = 'La Game Bar n''enregistre plus ; OBS et ShadowPlay, si.'; N = 'Couper l''enregistrement des parties (Game DVR)' }
    'ProfilMultimedia' = @{ C = 'Moins de processeur réservé aux tâches de fond.' }
    'ULT_HCIF' = @{ C = 'Un peu moins de latence en fenêtré, sans OBS ni overlay.'; N = 'Affichage direct des jeux en fenêtré' }
    'ULT_FSE' = @{ C = 'Pour un vieux jeu qui saccade, si tu ne fais pas d''Alt+Tab.' }
    'ExclusionsJeux' = @{ C = 'Chargements plus rapides, un peu moins de protection.'; N = 'Dossiers de jeux ignorés par l''antivirus' }
    'W11D_GameBarLiens' = @{ C = 'Seulement si tu as supprimé la Game Bar.'; N = 'Plus de fenêtre « ms-gamebar » sans la Game Bar' }
    'AccelSouris' = @{ C = 'Même geste, même distance : visée plus régulière.' }
    'CAP_SourisMarkC' = @{ C = 'Le même mouvement partout, même dans les vieux jeux.'; N = 'Souris sans accélération, partout (correctif MarkC)' }
    'PollingArrierePlan' = @{ C = 'Utile en fenêtré avec un deuxième écran.'; N = 'Souris à pleine vitesse en arrière-plan' }
    'TouchesRemanentes' = @{ C = 'Appuyer 5 fois sur Maj ne te sort plus du jeu.'; N = 'Plus de « Touches rémanentes » en jeu' }
    'ULT_ToucheWindows' = @{ C = 'Plus de sortie du jeu par erreur, mais plus de Win+G ni Win+V.' }
    'VerrNum' = @{ C = 'Plus besoin d''appuyer sur Verr. Num.' }
    'WA_Glisser' = @{ C = 'Moins de fichiers déplacés par erreur.' }
    'WA_XMouse' = @{ C = 'Plus besoin de cliquer pour taper dans une fenêtre.'; N = 'La fenêtre sous la souris devient active' }
    'WA_CrashClavier' = @{ C = 'Sert seulement à analyser un PC qui se fige.'; N = 'Pouvoir planter le PC exprès (diagnostic)' }
    'CAP_MenuRapide' = @{ C = 'Les menus s''ouvrent sans attendre.'; N = 'Menus instantanés' }
    'AppsArrierePlan' = @{ C = 'Les applis du Store fermées n''envoient plus de notifications.' }
    'CAP_TIW_PowerThrottling' = @{ C = 'Les programmes en fond gardent toute leur vitesse.' }
    'WA_DemarrageApplis' = @{ C = 'Plus d''attente de 10 secondes après la connexion.' }
    'CompressionMemoire' = @{ C = 'Aucun gain mesuré, et le disque travaille plus.' }
    'WU_WPFTweaksSvcHostSplitting' = @{ C = 'Un peu moins de mémoire, pour les PC qui en manquent.' }
    'W11D_RechercheWebView2' = @{ C = 'Moins de processus Edge cachés en mémoire.'; N = 'Recherche de Windows plus légère' }
    'FichiersTemp' = @{ C = 'Supprime les fichiers jetables de Windows.' }
    'AssistantStockage' = @{ C = 'Plus rien n''est effacé sans toi.' }
    'Indexation' = @{ C = 'Le disque n''est plus lu en fond pour la recherche.' }
    'CAP_Maintenance' = @{ C = 'Plus de nettoyage lancé quand le PC est inactif.' }
    'WU_WPFTweaksReservedStorage' = @{ C = 'Rend 7 à 10 Go de disque.' }
    'WU_WPFTweaksDiskCleanup' = @{ C = 'Supprime les anciennes versions des mises à jour.' }
    'WU_WPFToggleLongPaths' = @{ C = 'Corrige les erreurs « nom de fichier trop long ».' }
    'ULT_CacheDisques' = @{ C = 'Écritures plus rapides, risque si le courant coupe.' }
    'ULT_PiloteNvme' = @{ C = 'SSD plus rapide sur les petits fichiers, encore en test.' }
    'HAGS' = @{ C = 'Selon le jeu, ça enlève ou ça crée des saccades.' }
    'JeuxFenetre' = @{ C = 'Moins de latence pour les jeux en fenêtre.' }
    'MPO' = @{ C = 'Seulement si tu as des écrans noirs ou du scintillement.' }
    'ULT_MsiGpu' = @{ C = 'La carte graphique prévient le processeur plus directement.' }
    'ULT_NvidiaHdcp' = @{ C = 'Un peu moins de travail pour le pilote Nvidia.' }
    'ULT_NvidiaP0' = @{ C = 'Moins de petites saccades, plus de consommation.' }
    'VieuxJeux' = @{ C = 'Pour les jeux d''avant 2015 qui ne démarrent pas.' }
    'WU_MPOComplet' = @{ C = 'Peut casser l''Alt+Tab dans les jeux : pas pour un PC de jeu.' }
    'WU_WPFFeaturesdotnet' = @{ C = 'Pour les anciens programmes qui ne démarrent pas.' }
    'WU_WPFFeatureslegacymedia' = @{ C = 'Lecteur Windows Media et briques pour vieux jeux.'; N = 'Anciens composants multimédias (Windows Media, DirectPlay)' }
    'WA_SonDemarrage' = @{ C = 'La petite musique à l''ouverture de ta session.' }
    'CAP_PilotesAuto' = @{ C = 'Windows ne cherche plus les pilotes sur Internet.' }
    'WA_PilotesWU' = @{ C = 'Tu gardes la main sur tes pilotes.' }
    'OptimisationDistribution' = @{ C = 'Ton Internet ne sert plus à d''autres PC.' }
    'W11D_MisesAJourEnAvance' = @{ C = 'Les nouveautés arrivent avec les mises à jour normales.' }
    'WA_PasDeRedemarrage' = @{ C = 'Plus de redémarrage surprise pendant que tu joues.' }
    'WU_MAJDefaut' = @{ C = 'Remet Windows Update comme à l''origine.' }
    'WU_MAJDesactiver' = @{ C = 'Plus aucune mise à jour, même de sécurité.' }
    'WU_MAJSecurite' = @{ C = 'Les correctifs de sécurité, sans les grosses nouveautés.' }
    'EconomiesUSB' = @{ C = 'Fini les coupures de souris, de clavier ou de casque.'; N = 'Plus de veille pour les ports USB et la carte graphique' }
    'Hibernation' = @{ C = 'Libère de la place et évite les démarrages bizarres.' }
    'PlanUltime' = @{ C = 'Le processeur réagit plus vite, consomme un peu plus.' }
    'WA_MenuAlimentation' = @{ C = 'Change de plan d''énergie d''un clic droit.' }
    'WA_MotDePasseVeille' = @{ C = 'Le PC revient au bureau sans code au réveil.' }
    'WU_WPFToggleBatteryPercentage' = @{ C = 'Le pourcentage exact à côté de l''icône.' }
    'WU_WPFToggleS3Sleep' = @{ C = 'Une veille où tout s''arrête, sauf la mémoire.' }
    'WU_WPFToggleStandbyFix' = @{ C = 'Évite qu''un portable vide sa batterie en veille.' }
    'CAP_ArretRapide' = @{ C = 'Le PC s''éteint plus vite, les applis sont forcées.' }
    'CAP_TIW_Boot10X' = @{ C = 'Une autre animation au démarrage, pour le style.' }
    'EcranBleuDetaille' = @{ C = 'Le vrai message d''erreur au lieu du smiley.' }
    'F8' = @{ C = 'Accès au mode sans échec avec F8.' }
    'TIW_TeamsDemarrage' = @{ C = 'Teams reste installé mais ne se lance plus seul.' }
    'WA_Chkdsk' = @{ C = '3 secondes pour annuler au lieu de 10.'; N = 'Vérification de disque au démarrage : 3 secondes' }
    'WA_MessagesDetailles' = @{ C = 'Windows écrit ce qu''il fait au lieu de « Patientez ».' }
    'WA_OptionsAvancees' = @{ C = 'Le menu de dépannage s''affiche à chaque allumage.' }
    'WA_ReparationAuto' = @{ C = 'Plus de réparation qui tourne en boucle.' }
    'WU_WPFTweaksUTC' = @{ C = 'Seulement si tu as aussi Linux sur ce PC.' }
    'WSB_Annexes' = @{ C = 'Bloque aussi OneDrive, Office, Skype, Bing et Xbox Live.' }
    'WSB_Espions' = @{ C = 'Les données d''usage ne partent plus, même si on rallume.' }
    'WSB_MisesAJour' = @{ C = 'Plus aucune mise à jour ne peut se télécharger.' }
    'W11D_ClickToDo' = @{ C = 'Windows + clic ne fait plus analyser ton écran par l''IA.'; N = 'Couper « Cliquer pour faire » (IA sur l''écran)' }
    'W11D_Copilot' = @{ C = 'Retire l''assistant d''IA de Microsoft.' }
    'W11D_IAPaint' = @{ C = 'Paint sans ses outils d''IA.' }
    'W11D_Recall' = @{ C = 'Plus de photos de ton écran gardées par l''IA.' }
    'WU_WPFTweaksWindowsAI' = @{ C = 'Retire Copilot, Recall et l''IA du Bloc-notes et de Paint.' }
    'WU_DNS_AdGuard_Ads_Trackers' = @{ C = 'Moins de pubs et de pisteurs, sur toutes tes applis.' }
    'WU_DNS_AdGuard_Ads_Trackers_Malware_Adult' = @{ C = 'Bloque aussi les sites dangereux et pour adultes.'; N = 'DNS d''AdGuard, sans pubs et contrôle parental' }
    'WU_DNS_Cloudflare' = @{ C = 'Rapide, et tes données ne sont pas revendues.' }
    'WU_DNS_Cloudflare_Malware' = @{ C = 'Refuse en plus les sites de virus et d''arnaques.' }
    'WU_DNS_Cloudflare_Malware_Adult' = @{ C = 'Bloque aussi les sites dangereux et pour adultes.'; N = 'DNS de Cloudflare, anti-arnaque et contrôle parental' }
    'WU_DNS_Google' = @{ C = 'L''annuaire de Google au lieu de celui de ta box.' }
    'WU_DNS_Open_DNS' = @{ C = 'Bloque aussi des sites d''hameçonnage.' }
    'WU_DNS_Quad9' = @{ C = 'Bloque les sites dangereux, sans garder ton adresse.' }
    'CAP_TIW_MediaPlayer' = @{ C = 'Ne note plus ce que tu écoutes.' }
    'CAP_TIW_MisesAJourTiers' = @{ C = 'Leurs logiciels marchent toujours, sans tâche de fond.'; N = 'Plus de mises à jour en fond pour Google, Dropbox, CCleaner' }
    'CAP_TIW_Office' = @{ C = 'Word, Excel… n''envoient plus de statistiques.' }
    'WU_WPFToggleNewOutlook' = @{ C = 'Office ne passe plus tout seul au nouvel Outlook.' }
    'WU_WPFTweaksBlockAdobeNet' = @{ C = 'Coupe la vérification de licence et l''envoi de données.' }
    'WU_WPFTweaksLogiBlock' = @{ C = 'Un programme Logitech de moins au démarrage.' }
    'WU_WPFTweaksRazerBlock' = @{ C = 'Brancher du Razer n''installe plus Synapse.' }
    'TIW_PermAppareils' = @{ C = 'Garde la main sur ton casque et ta manette.' }
    'TIW_PermAppels' = @{ C = 'Pas d''appels passés par une appli.' }
    'TIW_PermCalendrier' = @{ C = 'Ton agenda reste privé.' }
    'TIW_PermCamera' = @{ C = 'Discord, OBS et les navigateurs la gardent.' }
    'TIW_PermCellulaire' = @{ C = 'Utile seulement sur un PC avec 4G ou 5G.' }
    'TIW_PermCompte' = @{ C = 'Ton nom et ta photo restent privés.' }
    'TIW_PermContacts' = @{ C = 'Ta liste de contacts reste privée.' }
    'TIW_PermDiagnostics' = @{ C = 'Elles ne voient plus ce qui tourne sur ton PC.'; N = 'Infos sur les autres applis : bloquer le Store' }
    'TIW_PermDocuments' = @{ C = 'Elles ne fouillent plus dans tes documents.' }
    'TIW_PermEmail' = @{ C = 'Tes e-mails restent privés.' }
    'TIW_PermFichiers' = @{ C = 'Elles ne parcourent plus tes disques seules.' }
    'TIW_PermHistoriqueAppels' = @{ C = 'Ton historique d''appels reste privé.' }
    'TIW_PermImages' = @{ C = 'Elles ne parcourent plus tes photos.' }
    'TIW_PermMessages' = @{ C = 'Tes SMS restent privés.' }
    'TIW_PermMicro' = @{ C = 'Discord, OBS, Steam et les navigateurs le gardent.' }
    'TIW_PermMouvement' = @{ C = 'Utile seulement sur tablette ou portable.' }
    'TIW_PermNotifications' = @{ C = 'Elles ne lisent plus les notifications des autres.' }
    'TIW_PermRadios' = @{ C = 'Elles ne touchent plus au Wi-Fi ni au Bluetooth.' }
    'TIW_PermRegard' = @{ C = 'Seulement si tu as un appareil qui suit le regard.' }
    'TIW_PermTaches' = @{ C = 'Tes listes de tâches restent privées.' }
    'TIW_PermVideos' = @{ C = 'Elles ne parcourent plus tes vidéos.' }
    'AppsCompagnons' = @{ C = 'Plus d''appli de marque ni de pub en branchant un appareil.' }
    'RechercheWeb' = @{ C = 'Le menu Démarrer cherche seulement sur ton PC.' }
    'Suggestions' = @{ C = 'Plus d''applis poussées ni d''astuces partout.' }
    'W11D_PubsParametres' = @{ C = 'Plus de Game Pass ni de Microsoft 365 poussés.' }
    'WA_NouvellesApplis' = @{ C = 'Un message de moins après une installation.' }
    'WA_PubsExplorateur' = @{ C = 'Plus de bandeaux OneDrive et Microsoft 365.' }
    'WA_RechercheStore' = @{ C = 'Un fichier inconnu n''ouvre plus le Store.' }
    'WU_WPFToggleHideSettingsHome' = @{ C = 'Les Paramètres s''ouvrent direct sur « Système ».' }
    'WU_WPFToggleStartMenuRecommendations' = @{ C = 'Plus de fichiers récents ni d''applis suggérées.' }
    'WU_WPFTweaksDisableStoreSearch' = @{ C = 'La recherche ne te pousse plus d''applis du Store.' }
    'WA_EthernetLimite' = @{ C = 'Moins de téléchargements en arrière-plan.' }
    'WA_LecteursUAC' = @{ C = 'Ton NAS reste visible en mode administrateur.' }
    'WA_PartagesAdmin' = @{ C = 'Tes disques ne sont plus partagés en secret.' }
    'WA_Routeur' = @{ C = 'Le PC partage sa connexion comme une box.' }
    'WU_SSH' = @{ C = 'Piloter ce PC à distance avec des commandes.' }
    'WU_WPFFeaturenfs' = @{ C = 'Pour les NAS et serveurs Linux.' }
    'WU_WPFTweaksDisableIPv6' = @{ C = 'Peut casser certains jeux et services en ligne.' }
    'WU_WPFTweaksDisableWarningForUnsignedRdp' = @{ C = 'Un avertissement de moins pour le Bureau à distance.'; N = 'Pas d''alerte pour le Bureau à distance non signé' }
    'WU_WPFTweaksIPv46' = @{ C = 'Windows essaie IPv4 d''abord, sans couper IPv6.' }
    'WU_WPFTweaksTeredo' = @{ C = 'Certains jeux en ont besoin pour jouer à plusieurs.' }
    'HistoriqueActivite' = @{ C = 'Windows ne note plus ce que tu ouvres.' }
    'Localisation' = @{ C = 'Personne ne devine plus où tu te trouves.' }
    'RapportsErreurs' = @{ C = 'Plus de rapport envoyé quand un programme plante.' }
    'TIW_TelemetrieCompat' = @{ C = 'Moins de travail pour le disque et le processeur.' }
    'Telemetrie' = @{ C = 'Moins de données envoyées à Microsoft.' }
    'W11D_LocaliserAppareil' = @{ C = 'La position du PC n''est plus envoyée à ton compte.' }
    'W11D_TachesTelemetrie' = @{ C = 'Moins de tâches cachées qui travaillent pour Microsoft.' }
    'WA_OeilMotDePasse' = @{ C = 'Ton mot de passe ne peut plus s''afficher en clair.' }
    'TIW_Biometrie' = @{ C = 'Plus de connexion par le visage ni l''empreinte.' }
    'WA_AdminIntegre' = @{ C = 'Un compte qui peut tout faire, sans rien demander.' }
    'WA_UACAdmin' = @{ C = 'Même ce compte demande avant de modifier Windows.'; N = 'Autorisation demandée aussi au compte Administrateur' }
    'WA_UACOff' = @{ C = 'Tous les programmes ont tous les droits.' }
    'HVCI' = @{ C = 'Un peu plus de FPS, une protection en moins.' }
    'ULT_SignaturePilotes' = @{ C = 'Seulement pour quelques outils qui en ont besoin.' }
    'ULT_Spectre' = @{ C = 'Un peu plus rapide sur les vieux processeurs Intel.' }
    'WA_BlocageTelechargements' = @{ C = 'Plus d''avertissement pour les fichiers d''Internet.' }
    'WA_DefenderIcone' = @{ C = 'Le bouclier disparaît, la protection reste.' }
    'WA_DefenderOff' = @{ C = 'Plus d''antivirus du tout, sauf si tu en as un autre.' }
    'WA_DefenderPUA' = @{ C = 'Bloque aussi les barres d''outils et logiciels en trop.' }
    'WA_USBLectureSeule' = @{ C = 'On peut lire une clé USB, mais plus écrire dessus.' }
    'WPBT' = @{ C = 'Ta carte mère n''installe plus de programme en cachette.' }
    'CAP_TIW_TPM' = @{ C = 'Pour un PC que Microsoft juge trop ancien.' }
    'W11D_ChiffrementAuto' = @{ C = 'Évite un disque illisible si tu perds ta clé.'; N = 'Empêcher le chiffrement automatique du disque' }
    'WU_WPFFeatureRegBackup' = @{ C = 'Une copie des réglages de Windows chaque nuit.' }
    'WU_WPFTweaksDisableBitLocker' = @{ C = 'Ton disque Windows est remis en clair.' }
    'WU_WPFTweaksRestorePoint' = @{ C = 'Une copie de Windows pour revenir en arrière.' }
    'CAP_TIW_Transparence' = @{ C = 'Barre et fenêtres opaques, sans effet de verre.' }
    'TIW_Autocollants' = @{ C = 'Des petits dessins à coller sur ton bureau.' }
    'TIW_Filigrane' = @{ C = 'Pour les PC jugés trop anciens par Microsoft.' }
    'ThemeSombre' = @{ C = 'Fond sombre au lieu de blanc, partout où c''est possible.' }
    'W11D_IconeSpotlight' = @{ C = 'Une icône Bing de moins sur le bureau.' }
    'W11D_SpotlightBureau' = @{ C = 'Ton fond d''écran ne change plus tout seul.' }
    'WA_AnimLentes' = @{ C = 'Un petit effet caché, pour s''amuser.' }
    'WA_BorduresFines' = @{ C = 'Moins de marge invisible autour des fenêtres.' }
    'WA_DefilementFin' = @{ C = 'Elles prennent un peu moins de place.' }
    'WA_FondEcran' = @{ C = 'Ton image garde toute sa qualité.' }
    'WA_IconesSerrees' = @{ C = 'Plus d''icônes tiennent sur le bureau.' }
    'WA_ThemeCurseurs' = @{ C = 'Ton curseur reste le même.' }
    'WA_ThemeIcones' = @{ C = 'Tes icônes Ce PC, Corbeille… restent les mêmes.' }
    'WA_TitresColores' = @{ C = 'Le haut des fenêtres prend ta couleur.' }
    'WA_TitresInactifs' = @{ C = 'On voit mieux quelle fenêtre est active.' }
    'WA_VersionBureau' = @{ C = 'Écrite en bas à droite de l''écran.' }
    'WU_WPFToggleScrollbars' = @{ C = 'Plus besoin de passer la souris pour les voir.' }
    'WU_WPFTweaksDisplay' = @{ C = 'Moins d''animations et d''ombres, affichage plus sobre.' }
    'FinDeTache' = @{ C = 'Ferme de force une appli bloquée en un clic.' }
    'TIW_BarreEcranPrincipal' = @{ C = 'Le deuxième écran n''a plus de barre des tâches.' }
    'TIW_BoutonChat' = @{ C = 'Seulement sur les premières versions de Windows 11.' }
    'TIW_BoutonWidgets' = @{ C = 'Plus de météo ni d''actualités dans la barre.' }
    'TIW_PetiteBarre' = @{ C = 'De petits boutons dans la barre des tâches.' }
    'TIW_PlusUtilisees' = @{ C = 'Le menu Démarrer ne montre plus tes habitudes.' }
    'W11D_BarreEcranFenetre' = @{ C = 'Chaque écran ne montre que ses propres fenêtres.'; N = 'Plusieurs écrans : chaque fenêtre dans la barre de son écran' }
    'W11D_MobileDemarrage' = @{ C = 'Plus de messages ni de photos du téléphone dedans.' }
    'W11D_NePasRegrouper' = @{ C = 'Un bouton par fenêtre, avec son titre.' }
    'W11D_ToutesApplis' = @{ C = 'Il ne reste que tes applis épinglées.' }
    'W11D_ToutesApplisListe' = @{ C = 'La liste alphabétique, comme avant.'; N = '« Toutes les applications » en liste simple' }
    'W11D_ViderDemarrage' = @{ C = 'Retire tout, pour n''épingler que ce que tu veux.' }
    'WA_Clignotement' = @{ C = '3 clignotements au lieu de 7.' }
    'WA_DerniereFenetre' = @{ C = 'Pas besoin de choisir parmi les miniatures.' }
    'WA_Secondes' = @{ C = 'L''horloge affiche aussi les secondes.' }
    'WA_Transparence' = @{ C = 'Seulement si la transparence est allumée.' }
    'WU_WPFToggleTaskView' = @{ C = 'Un bouton de moins dans la barre.' }
    'WU_WPFToggleTaskbarAlignment' = @{ C = 'Les icônes à gauche, comme sur Windows 10.' }
    'WU_WPFToggleTaskbarSearch' = @{ C = 'Plus de zone de recherche dans la barre.' }
    'WU_WPFTweaksRevertStartMenu' = @{ C = 'La disposition d''avant, si tu as reçu la nouvelle.' }
    'WU_WPFTweaksWidget' = @{ C = 'Supprime la météo, les actualités et la bourse.' }
    'EcranVerrouillage' = @{ C = 'Plus d''image à faire glisser avant le mot de passe.' }
    'W11D_AstucesVerrouillage' = @{ C = 'Il ne reste que l''image, l''heure et la date.' }
    'WA_BoutonArret' = @{ C = 'Il faut ouvrir une session pour éteindre.' }
    'WA_CtrlAltSuppr' = @{ C = 'Protège contre les fausses fenêtres de connexion.' }
    'WA_DernierUtilisateur' = @{ C = 'Il faut taper ton nom d''utilisateur.' }
    'WA_DerniereConnexion' = @{ C = 'Tu vois si quelqu''un a essayé d''entrer.' }
    'WA_ReseauConnexion' = @{ C = 'Plus de choix du Wi-Fi avant de se connecter.' }
    'WU_WPFToggleLoginBlur' = @{ C = 'L''image de fond reste nette.' }
    'CAP_TIW_SnapAssist' = @{ C = 'Coller une fenêtre au bord ne propose plus rien.' }
    'TIW_AssistantAncrage' = @{ C = 'Plus de petit menu au survol de « Agrandir ».' }
    'W11D_AltTabOnglets' = @{ C = 'Alt+Tab ne montre plus chaque onglet à part.' }
    'W11D_BarreAncrage' = @{ C = 'Plus de barre qui descend quand tu montes une fenêtre.' }
    'WA_AeroShake' = @{ C = 'Les autres fenêtres restent à leur place.' }
    'WA_AltTabClassique' = @{ C = 'De petites icônes, comme sur Windows 7.' }
    'WU_WPFToggleWindowSnapping' = @{ C = 'Les fenêtres ne se collent plus aux bords.' }
    'WU_WPFTweaksDisableNotifications' = @{ C = 'Plus aucune notification, même celles de Discord.' }
    'DossiersAuto' = @{ C = 'Les gros dossiers s''ouvrent plus vite.' }
    'Extensions' = @{ C = 'Tu vois si c''est un .exe, un .zip ou une image.' }
    'W11D_DossiersCePC' = @{ C = 'Tes dossiers perso remis au-dessus des disques.'; N = 'Remettre tes dossiers personnels dans « Ce PC »' }
    'W11D_LecteursEnDouble' = @{ C = 'Chaque clé USB n''apparaît plus deux fois.' }
    'W11D_Objets3D' = @{ C = 'Un reste de Windows 10 que certains scripts remettent.' }
    'WA_Autocompletion' = @{ C = 'La suite du chemin s''écrit toute seule.' }
    'WA_FaireTous' = @{ C = 'Un clic de moins quand une copie a des doublons.' }
    'WA_FlecheRaccourci' = @{ C = 'Des icônes plus propres sur le bureau.' }
    'WA_FlechesCompresses' = @{ C = 'Des icônes plus propres.' }
    'WA_GlisserDeplacer' = @{ C = 'Le fichier quitte l''ancien disque au lieu d''être copié.' }
    'WA_LettresAvant' = @{ C = '« (C:) Windows » au lieu de « Windows (C:) ».' }
    'WA_MasquerAccueil' = @{ C = 'Plus de fichiers récents à gauche de l''Explorateur.' }
    'WA_MasquerGalerie' = @{ C = 'Plus de Galerie de photos à gauche de l''Explorateur.' }
    'WA_OuvrirCePC' = @{ C = 'Tes disques s''affichent tout de suite.' }
    'WA_TexteRaccourci' = @{ C = 'Un raccourci garde juste le nom du programme.' }
    'WA_VoletBibliotheques' = @{ C = 'Documents, Images, Musique et Vidéos à gauche.' }
    'WA_VoletCorbeille' = @{ C = 'La Corbeille dans la colonne de gauche.' }
    'WA_VoletDevelopper' = @{ C = 'La colonne de gauche s''ouvre jusqu''au bon dossier.' }
    'WA_VoletOneDrive' = @{ C = 'Retire OneDrive de la colonne de gauche.' }
    'WA_VoletReseau' = @{ C = 'Retire les autres PC de la colonne de gauche.' }
    'WA_VoletTousDossiers' = @{ C = 'La colonne de gauche montre un arbre complet.' }
    'WU_WPFToggleHiddenFiles' = @{ C = 'Utile pour trouver AppData et les sauvegardes de jeux.' }
    'CAP_MenuClassique' = @{ C = 'Toutes les options tout de suite, comme sur Windows 10.' }
    'WA_Menu15' = @{ C = 'Ouvrir et Imprimer restent jusqu''à 200 fichiers.' }
    'WA_MenuBash' = @{ C = 'Seulement si tu as installé Linux (WSL).' }
    'WA_MenuCab' = @{ C = 'Utile pour certains pilotes et mises à jour.' }
    'WA_MenuChiffrer' = @{ C = 'Seulement sur Windows Pro, Entreprise et LTSC.' }
    'WA_MenuCmd' = @{ C = 'Une fenêtre de commandes ouverte dans le dossier.' }
    'WA_MenuCopierVers' = @{ C = 'Choisis le dossier de destination dans une fenêtre.' }
    'WA_MenuDebloquer' = @{ C = 'Plus d''avertissement pour ce fichier d''Internet.' }
    'WA_MenuEmpreinte' = @{ C = 'Pour vérifier qu''un fichier n''a pas été modifié.' }
    'WA_MenuExplorateur' = @{ C = 'Relance la barre des tâches quand elle bloque.' }
    'WA_MenuFigees' = @{ C = 'Ferme d''un coup les applis qui ne répondent plus.' }
    'WA_MenuMsi' = @{ C = 'Sortir le contenu, ou installer avec tous les droits.'; N = '« Extraire » et « Installer en admin » sur les .msi' }
    'WA_MenuPossession' = @{ C = 'Tous les droits sur un fichier protégé.' }
    'WA_MenuVbs' = @{ C = 'Comme pour les fichiers .bat.' }
    'WA_RetirerBibliotheque' = @{ C = 'Une entrée de moins au clic droit.' }
    'WA_RetirerDonnerAcces' = @{ C = 'Une entrée de moins au clic droit.' }
    'WA_RetirerEnvoyerVers' = @{ C = 'Une entrée de moins au clic droit.' }
    'WA_RetirerPartager' = @{ C = 'Une entrée de moins au clic droit.' }
    'WA_RetirerVersionsPrec' = @{ C = 'Une entrée de moins au clic droit.'; N = 'Retirer « Versions précédentes » du clic droit' }
    'CAP_WebViewDesinstaller' = @{ C = 'Beaucoup de programmes en ont besoin pour s''afficher.' }
    'WA_Cortana' = @{ C = 'L''ancien assistant vocal ne répond plus.' }
    'WU_WPFTweaksRemoveEdge' = @{ C = 'Le navigateur part, WebView2 reste.' }
    'WU_WPFTweaksRemoveOneDrive' = @{ C = 'Tes fichiers OneDrive sont d''abord copiés sur le PC.' }
    'TIW_ImprimanteFax' = @{ C = 'Sert seulement si tu envoies des fax.' }
    'TIW_ImprimanteXPS' = @{ C = 'Un format de document que presque personne n''utilise.' }
    'WA_Ink' = @{ C = 'Pour les stylets : notes et captures annotées.' }
    'WU_WPFFeaturesSandbox' = @{ C = 'Un Windows jetable pour tester un programme douteux.' }
    'WU_WPFFeatureshyperv' = @{ C = 'Fait tourner un autre système dans une fenêtre.' }
    'WU_WPFFeaturewsl' = @{ C = 'Lance Linux et ses outils dans Windows.' }
    'WA_StoreAuto' = @{ C = 'Les applis du Store ne se mettent plus à jour seules.' }
    'WA_VisionneusePhotos' = @{ C = 'Très rapide et légère pour ouvrir tes images.' }
    'CAP_Appx_MicrosoftTeams' = @{ C = 'La vieille version perso de Teams.' }
    'CAP_Appx_MicrosoftWindows_Client_CBS' = @{ C = 'Casse le menu Démarrer, la recherche et les notifications.' }
    'CAP_Appx_MicrosoftWindows_UndockedDevKit' = @{ C = 'Casse les réglages rapides et le menu Démarrer.' }
    'CAP_Appx_Microsoft_549981C3F5F10' = @{ C = 'L''ancien assistant vocal, abandonné.' }
    'CAP_Appx_Microsoft_Getstarted' = @{ C = 'L''appli qui présente les nouveautés de Windows.' }
    'CAP_Appx_Microsoft_HEIFImageExtension' = @{ C = 'Les photos d''iPhone (.heic) ne s''ouvriront plus.' }
    'CAP_Appx_Microsoft_People' = @{ C = 'L''ancien carnet d''adresses.' }
    'CAP_Appx_Microsoft_UI_Xaml_2_4' = @{ C = 'D''autres applis en ont besoin pour s''afficher.' }
    'CAP_Appx_Microsoft_UI_Xaml_2_7' = @{ C = 'Le Terminal et winget en ont besoin.' }
    'CAP_Appx_Microsoft_VP9VideoExtensions' = @{ C = 'Beaucoup de vidéos web ne se liront plus.' }
    'CAP_Appx_Microsoft_WebMediaExtensions' = @{ C = 'Les fichiers Ogg et Vorbis ne se liront plus.' }
    'CAP_Appx_Microsoft_WebpImageExtension' = @{ C = 'Les images .webp ne s''ouvriront plus.' }
    'CAP_Appx_Microsoft_WindowsMaps' = @{ C = 'Plans et itinéraires de Windows.' }
    'CAP_Appx_Microsoft_Windows_CallingShellApp' = @{ C = 'Sert à appeler avec ton téléphone depuis le PC.' }
    'CAP_Appx_NcsiUwpApp' = @{ C = 'Casse la connexion aux Wi-Fi d''hôtel ou de gare.' }
    'CAP_Appx_microsoft_windowscommunicationsapps' = @{ C = 'Remplacées par le nouvel Outlook.' }
    'W11D_AppxAIHub' = @{ C = 'Surtout une vitrine des fonctions d''IA.' }
    'W11D_AppxAnciennes' = @{ C = 'MSN, Paint 3D, Skype… que Microsoft n''entretient plus.' }
    'W11D_AppxBureauDistance' = @{ C = 'La connexion Bureau à distance de Windows reste.' }
    'W11D_AppxConstructeur' = @{ C = 'Les utilitaires de marque installés d''office.'; N = 'Supprimer les applis du fabricant (HP, Dell, Lenovo…)' }
    'W11D_AppxFamily' = @{ C = 'Le contrôle parental de Microsoft.' }
    'W11D_AppxJeux' = @{ C = 'Candy Crush, Asphalt et les autres installés d''office.'; N = 'Supprimer les jeux préinstallés (Candy Crush…)' }
    'W11D_AppxM365Companions' = @{ C = 'Des petites fenêtres pour Microsoft 365 au travail.'; N = 'Supprimer les « compagnons » de la barre des tâches' }
    'W11D_AppxPCManager' = @{ C = 'Un « optimiseur » qui pousse Edge et Bing.' }
    'W11D_AppxSponsorisees' = @{ C = 'Les applis de partenaires installées d''office.'; N = 'Supprimer les applis sponsorisées (Netflix, TikTok…)' }
    'W11D_AppxSurface' = @{ C = 'Seulement utile sur un appareil Surface.' }
    'W11D_AppxWhiteboard' = @{ C = 'Un tableau blanc partagé pour les réunions.' }
    'W11D_AppxWindowsApp' = @{ C = 'Pour les PC dans le cloud ou du travail.' }
    'W11D_AppxXboxOverlay' = @{ C = 'La Game Bar actuelle n''est pas touchée.' }
    'WU_WPFAppxClipchamp_Clipchamp' = @{ C = 'Le petit logiciel de montage vidéo.' }
    'WU_WPFAppxMSTeams' = @{ C = 'Messagerie et visio de Microsoft.' }
    'WU_WPFAppxMicrosoftCorporationII_QuickAssist' = @{ C = 'Sert à se faire aider à distance.' }
    'WU_WPFAppxMicrosoft_BingNews' = @{ C = 'Des articles choisis par Microsoft.' }
    'WU_WPFAppxMicrosoft_BingSearch' = @{ C = 'La recherche Internet de Microsoft dans Windows.' }
    'WU_WPFAppxMicrosoft_BingWeather' = @{ C = 'Prévisions et cartes de pluie.' }
    'WU_WPFAppxMicrosoft_Copilot' = @{ C = 'L''assistant d''IA de Microsoft.' }
    'WU_WPFAppxMicrosoft_GamingApp' = @{ C = 'Nécessaire pour le PC Game Pass.' }
    'WU_WPFAppxMicrosoft_GetHelp' = @{ C = 'Guides de dépannage de Microsoft.' }
    'WU_WPFAppxMicrosoft_MicrosoftOfficeHub' = @{ C = 'Un raccourci vers Office en ligne, pas Office lui-même.' }
    'WU_WPFAppxMicrosoft_MicrosoftSolitaireCollection' = @{ C = 'Les jeux de cartes, avec des pubs.' }
    'WU_WPFAppxMicrosoft_MicrosoftStickyNotes' = @{ C = 'Les petites notes jaunes sur le bureau.' }
    'WU_WPFAppxMicrosoft_OutlookForWindows' = @{ C = 'Mails, agenda et contacts de Windows.' }
    'WU_WPFAppxMicrosoft_Paint' = @{ C = 'Le petit logiciel de dessin.' }
    'WU_WPFAppxMicrosoft_PowerAutomateDesktop' = @{ C = 'Automatise des tâches répétitives.' }
    'WU_WPFAppxMicrosoft_ScreenSketch' = @{ C = 'Win+Maj+S et Impr. écran ne marcheront plus.' }
    'WU_WPFAppxMicrosoft_StartExperiencesApp' = @{ C = 'Fait marcher le panneau des widgets.' }
    'WU_WPFAppxMicrosoft_Todos' = @{ C = 'Listes de tâches et rappels.' }
    'WU_WPFAppxMicrosoft_WindowsAlarms' = @{ C = 'Alarmes, minuteurs et chronomètre.' }
    'WU_WPFAppxMicrosoft_WindowsCalculator' = @{ C = 'La Calculatrice de Windows.' }
    'WU_WPFAppxMicrosoft_WindowsCamera' = @{ C = 'Photos et vidéos avec ta webcam.' }
    'WU_WPFAppxMicrosoft_WindowsCrossDevice' = @{ C = 'Relie le PC à ton téléphone en fond.'; N = 'Supprimer la liaison avec le téléphone' }
    'WU_WPFAppxMicrosoft_WindowsDevHome' = @{ C = 'Un tableau de bord pour programmeurs.' }
    'WU_WPFAppxMicrosoft_WindowsFeedbackHub' = @{ C = 'Sert à envoyer tes avis à Microsoft.' }
    'WU_WPFAppxMicrosoft_WindowsNotepad' = @{ C = 'Beaucoup de fichiers de réglages s''ouvrent avec.' }
    'WU_WPFAppxMicrosoft_WindowsPhotos' = @{ C = 'Affiche et retouche tes images.' }
    'WU_WPFAppxMicrosoft_WindowsSoundRecorder' = @{ C = 'Enregistre le son de ton micro.' }
    'WU_WPFAppxMicrosoft_XboxGamingOverlay' = @{ C = 'Win+G : volume par appli, performances, captures.' }
    'WU_WPFAppxMicrosoft_XboxIdentityProvider' = @{ C = 'Certains jeux en ont besoin pour se connecter.' }
    'WU_WPFAppxMicrosoft_XboxSpeechToTextOverlay' = @{ C = 'Transforme la voix en texte dans les jeux.' }
    'WU_WPFAppxMicrosoft_Xbox_TCUI' = @{ C = 'Les fenêtres de connexion Xbox dans les jeux.' }
    'WU_WPFAppxMicrosoft_YourPhone' = @{ C = 'SMS et notifications du téléphone sur le PC.' }
    'WU_WPFAppxMicrosoft_ZuneMusic' = @{ C = 'Lit la musique et les vidéos.' }
    'WU_WPFAppxMicrosoft_ZuneVideo' = @{ C = 'L''ancien lecteur vidéo, avec sa boutique.' }
    'NAV_Brave_Actualites' = @{ C = 'Plus de fil d''actualités sous le nouvel onglet.' }
    'NAV_Brave_ArrierePlan' = @{ C = 'Brave ne reste plus ouvert en cachette.' }
    'NAV_Brave_FlagModeSombre' = @{ C = 'Les sites clairs passent en sombre.' }
    'NAV_Brave_FlagTelechargements' = @{ C = 'Un gros fichier arrive en plusieurs morceaux.' }
    'NAV_Brave_FlagZeroCopy' = @{ C = 'Les pages s''affichent avec un peu moins d''effort.'; N = 'Copie directe des pages vers la carte graphique (Brave)' }
    'NAV_Brave_InstallApplis' = @{ C = 'Plus de proposition d''installer un site en appli.' }
    'NAV_Brave_Leo' = @{ C = 'Retire l''assistant d''IA de Brave.' }
    'NAV_Brave_Memoire' = @{ C = 'Les onglets oubliés libèrent leur mémoire.' }
    'NAV_Brave_Playlist' = @{ C = 'Retire la fonction et son bouton.' }
    'NAV_Brave_Portefeuille' = @{ C = 'Plus de cryptomonnaie dans ton navigateur.' }
    'NAV_Brave_Recompenses' = @{ C = 'Plus de pubs de Brave ni de cryptomonnaie.' }
    'NAV_Brave_Talk' = @{ C = 'Retire les appels vidéo de Brave.' }
    'NAV_Brave_Telemetrie' = @{ C = 'Brave n''envoie plus ses statistiques.' }
    'NAV_Brave_Tor' = @{ C = 'Retire l''option et le composant Tor.' }
    'NAV_Brave_VPN' = @{ C = 'Retire le bouton et les offres payantes.' }
    'NAV_Brave_Wayback' = @{ C = 'Un bandeau de moins sur les pages disparues.'; N = 'Plus de bandeau « Wayback Machine » dans Brave' }
    'NAV_Firefox_Accessibilite' = @{ C = 'Peut rendre Firefox plus fluide, sauf lecteur d''écran.' }
    'NAV_Firefox_Demarrage' = @{ C = 'Firefox ne s''ouvre plus tout seul à l''allumage.' }
    'NAV_Firefox_IA' = @{ C = 'Plus de chatbot ni de résumés, la traduction reste.' }
    'NAV_Firefox_MajFermee' = @{ C = 'Plus de tâche Windows pour ses mises à jour.' }
    'NAV_Firefox_NavigateurDefaut' = @{ C = 'Firefox ne vérifie plus ton navigateur par défaut.'; N = 'Plus de vérification « navigateur par défaut » (Firefox)' }
    'NAV_Firefox_NouvelOnglet' = @{ C = 'Il ne reste que la recherche et tes sites.'; N = 'Nouvel onglet de Firefox sans articles ni sponsors' }
    'NAV_Firefox_Prechargement' = @{ C = 'Firefox ne se connecte plus aux sites avant le clic.' }
    'NAV_Firefox_RechercheImage' = @{ C = 'Une option de moins au clic droit.' }
    'NAV_Firefox_Recommandations' = @{ C = 'Plus de pubs pour les extensions et produits Mozilla.'; N = 'Plus de pubs maison ni de « nouveautés » dans Firefox' }
    'NAV_Firefox_SauvegardeSession' = @{ C = 'Quatre fois moins d''écritures pour sauver tes onglets.' }
    'NAV_Firefox_Suggestions' = @{ C = 'Plus de liens payés quand tu tapes une adresse.'; N = 'Plus de suggestions sponsorisées dans Firefox' }
    'NAV_Firefox_Telemetrie' = @{ C = 'Plus de données ni d''essais envoyés par Mozilla.' }
    'NAV_Firefox_VPN' = @{ C = 'Retire l''option et ses invitations.' }
    'CAP_TIW_ChromeRapport' = @{ C = 'Fini l''outil qui scanne le PC en fond.'; N = 'Bloquer l''outil de scan de Chrome' }
    'NAV_Chrome_ArrierePlan' = @{ C = 'Chrome ne reste plus ouvert en cachette.' }
    'NAV_Chrome_Envois' = @{ C = 'Ce que tu tapes reste sur ton PC.'; N = 'Chrome n''envoie plus les fautes de frappe à Google' }
    'NAV_Chrome_FlagModeSombre' = @{ C = 'Les sites clairs passent en sombre.' }
    'NAV_Chrome_FlagTelechargements' = @{ C = 'Un gros fichier arrive en plusieurs morceaux.' }
    'NAV_Chrome_FlagZeroCopy' = @{ C = 'Les pages s''affichent avec un peu moins d''effort.'; N = 'Copie directe des pages vers la carte graphique (Chrome)' }
    'NAV_Chrome_IA' = @{ C = 'Plus de Gemini ni de mode IA dans Chrome.' }
    'NAV_Chrome_InstallApplis' = @{ C = 'Plus de proposition d''installer un site en appli.' }
    'NAV_Chrome_Memoire' = @{ C = 'Les onglets oubliés libèrent leur mémoire.' }
    'NAV_Chrome_ModeleIA' = @{ C = 'Évite plusieurs gigaoctets téléchargés en silence.' }
    'NAV_Chrome_Prechargement' = @{ C = 'Moins de mémoire et de données pour rien.' }
    'NAV_Chrome_Promos' = @{ C = 'Plus de pubs Google dans le nouvel onglet.' }
    'NAV_Chrome_SuiviPrix' = @{ C = 'Retire la surveillance des prix.' }
    'NAV_Chrome_Telemetrie' = @{ C = 'Chrome n''envoie plus ses statistiques à Google.' }
    'NAV_Edge_Achats' = @{ C = 'Edge ne lit plus les sites marchands pour toi.' }
    'NAV_Edge_ArrierePlan' = @{ C = 'Edge ne reste plus ouvert en cachette.' }
    'NAV_Edge_Collections' = @{ C = 'Retire le bouton et le panneau.' }
    'NAV_Edge_Copilot' = @{ C = 'Plus de barre à droite ni d''IA qui lit tes pages.' }
    'NAV_Edge_FlagModeSombre' = @{ C = 'Les sites clairs passent en sombre.' }
    'NAV_Edge_FlagTelechargements' = @{ C = 'Un gros fichier arrive en plusieurs morceaux.' }
    'NAV_Edge_FlagZeroCopy' = @{ C = 'Les pages s''affichent avec un peu moins d''effort.'; N = 'Copie directe des pages vers la carte graphique (Edge)' }
    'NAV_Edge_InstallApplis' = @{ C = 'Plus de proposition d''installer un site en appli.' }
    'NAV_Edge_MiniMenu' = @{ C = 'Plus de menu qui surgit quand tu sélectionnes.' }
    'NAV_Edge_ModeleIA' = @{ C = 'Évite plusieurs gigaoctets téléchargés.' }
    'NAV_Edge_NePasPister' = @{ C = 'Peu de sites la respectent, mais ça ne coûte rien.' }
    'NAV_Edge_NouvelOnglet' = @{ C = 'Il ne reste que la recherche et tes sites.' }
    'NAV_Edge_PagesErreur' = @{ C = 'Ce que tu tapes reste sur ton PC.' }
    'NAV_Edge_Prechargement' = @{ C = 'Edge n''occupe plus de mémoire si tu ne l''ouvres pas.' }
    'NAV_Edge_PremierLancement' = @{ C = 'Plus de pages de bienvenue ni de raccourci remis.'; N = 'Pas d''accueil au premier lancement d''Edge' }
    'NAV_Edge_Promos' = @{ C = 'Edge ne pousse plus les services de Microsoft.' }
    'NAV_Edge_Telemetrie' = @{ C = 'Edge n''envoie plus ses statistiques à Microsoft.' }
    'NAV_Edge_Veille' = @{ C = 'Les onglets oubliés ne consomment presque plus rien.'; N = 'Onglets d''Edge en veille après 5 minutes' }
    'BloquerClesAcces' = @{ C = 'Plus de fenêtre « Clé d''accès » ouverte par les sites.'; N = 'Bloquer la fenêtre « Clé d''accès » dans les navigateurs' }
    'ClesAccesNavigateurs' = @{ C = 'Évite de perdre tes clés à la réinstallation.'; N = 'Ne plus enregistrer de clés d''accès dans le navigateur' }
    'SVC_ADPSvc' = @{ C = 'Des statistiques d''usage envoyées à Microsoft.' }
    'SVC_AJRouter' = @{ C = 'Un vieux système d''objets connectés, presque plus utilisé.' }
    'SVC_ALG' = @{ C = 'Sert seulement au partage de connexion de Windows.' }
    'SVC_AarSvc' = @{ C = 'Réveille Cortana ou Copilot à la voix.' }
    'SVC_AppIDSvc' = @{ C = 'Un contrôle des applis pour les entreprises.' }
    'SVC_AppMgmt' = @{ C = 'Sert seulement sur les PC gérés par une entreprise.' }
    'SVC_AppReadiness' = @{ C = 'Prépare les applis après une grosse mise à jour.' }
    'SVC_ApxSvc' = @{ C = 'Pour les applis qui tournent sans s''installer.' }
    'SVC_AssignedAccessManagerSvc' = @{ C = 'Pour les bornes verrouillées sur une seule appli.' }
    'SVC_AxInstSV' = @{ C = 'Pour de vieux sites d''entreprise sous Internet Explorer.' }
    'SVC_BDESVC' = @{ C = 'Nécessaire si un de tes disques est chiffré.' }
    'SVC_BTAGService' = @{ C = 'Fait marcher le micro des casques Bluetooth.' }
    'SVC_BcastDVRUserService' = @{ C = 'Enregistre tes parties avec la Game Bar.' }
    'SVC_BluetoothUserService' = @{ C = 'Relie tes appareils Bluetooth à tes applis.' }
    'SVC_Browser' = @{ C = 'L''ancienne liste des PC du réseau (SMB1).' }
    'SVC_BthAvctpSvc' = @{ C = 'Lecture, pause et volume depuis ton casque Bluetooth.' }
    'SVC_CDPSvc' = @{ C = 'Relie le PC à ton téléphone et tes autres appareils.' }
    'SVC_CDPUserSvc' = @{ C = 'La partie de ce service qui tourne dans ta session.' }
    'SVC_COMSysApp' = @{ C = 'Utile à certains vieux logiciels et installeurs.' }
    'SVC_CaptureService' = @{ C = 'Capture d''écran et partage d''écran dans Discord.' }
    'SVC_CertPropSvc' = @{ C = 'Pour se connecter avec une carte à puce.' }
    'SVC_CloudBackupRestoreSvc' = @{ C = 'Sauve tes réglages sur ton compte Microsoft.' }
    'SVC_ConsentUxUserSvc' = @{ C = 'Demande ton accord pour connecter un appareil.' }
    'SVC_CredentialEnrollmentManagerUserSvc' = @{ C = 'Nécessaire pour créer un code PIN ou Windows Hello.' }
    'SVC_CscService' = @{ C = 'Copies hors connexion des dossiers réseau.' }
    'SVC_DPS' = @{ C = 'Repère les problèmes et propose des solutions.' }
    'SVC_DeviceAssociationBrokerSvc' = @{ C = 'Laisse une appli jumeler ton casque ou ta manette.' }
    'SVC_DeviceAssociationService' = @{ C = 'Jumelage des casques, imprimantes et écrans sans fil.' }
    'SVC_DevicePickerUserSvc' = @{ C = 'Choisir une TV pour y diffuser ton écran.' }
    'SVC_DevicesFlowUserSvc' = @{ C = 'La fenêtre qui ajoute un appareil.' }
    'SVC_DisplayEnhancementService' = @{ C = 'Surtout utile sur portable et tablette.' }
    'SVC_DsSvc' = @{ C = 'Partager une image ou un texte d''une appli à l''autre.' }
    'SVC_DusmSvc' = @{ C = 'Évite les gros téléchargements sur un forfait limité.' }
    'SVC_EFS' = @{ C = 'Le chiffrement de fichiers un par un.' }
    'SVC_EapHost' = @{ C = 'Pour le Wi-Fi d''entreprise, d''école ou eduroam.' }
    'SVC_EntAppSvc' = @{ C = 'Sert seulement sur les PC gérés par une entreprise.' }
    'SVC_FDResPub' = @{ C = 'Ton PC apparaît chez les autres PC du réseau.' }
    'SVC_Fax' = @{ C = 'Sert seulement si tu envoies des fax.' }
    'SVC_FontCache' = @{ C = 'Les applis s''ouvrent un peu plus vite.' }
    'SVC_FontCache3.0.0.0' = @{ C = 'Même chose pour les logiciels écrits en WPF.' }
    'SVC_FrameServer' = @{ C = 'Plusieurs applis peuvent utiliser la webcam à la fois.' }
    'SVC_FrameServerMonitor' = @{ C = 'Relance le partage de la webcam s''il bloque.' }
    'SVC_GameInputSvc' = @{ C = 'Certains jeux récents en ont besoin pour les manettes.' }
    'SVC_GraphicsPerfSvc' = @{ C = 'L''usage de la carte graphique dans le Gestionnaire.' }
    'SVC_HvHost' = @{ C = 'Nécessaire pour WSL2, le Bac à sable et les VM.' }
    'SVC_IKEEXT' = @{ C = 'Nécessaire pour les VPN IPsec et IKEv2.' }
    'SVC_InstallService' = @{ C = 'Installe les applis du Store et de l''appli Xbox.' }
    'SVC_InventorySvc' = @{ C = 'Liste tes logiciels et l''envoie à Microsoft.' }
    'SVC_IpxlatCfgSvc' = @{ C = 'Sert sur certains réseaux mobiles.' }
    'SVC_KtmRm' = @{ C = 'Pour les logiciels de base de données.' }
    'SVC_LanmanServer' = @{ C = 'Partage tes dossiers et ton imprimante.' }
    'SVC_LanmanWorkstation' = @{ C = 'Nécessaire pour ouvrir un NAS ou un dossier partagé.' }
    'SVC_LocalKdc' = @{ C = 'Connexion sécurisée entre les PC d''un réseau.' }
    'SVC_LxpSvc' = @{ C = 'Installe les langues de Windows.' }
    'SVC_MSDTC' = @{ C = 'Pour les logiciels de gestion et les serveurs.' }
    'SVC_MSiSCSI' = @{ C = 'Un disque du réseau utilisé comme un disque local.' }
    'SVC_MapsBroker' = @{ C = 'Met à jour les cartes hors ligne.' }
    'SVC_McmSvc' = @{ C = 'Pour les PC avec une carte SIM.' }
    'SVC_McpManagementService' = @{ C = 'Laisse des assistants d''IA utiliser tes applis.' }
    'SVC_MessagingService' = @{ C = 'Pour les PC avec une carte SIM.' }
    'SVC_MixedRealityOpenXRSvc' = @{ C = 'Pour les casques Windows Mixed Reality.' }
    'SVC_NPSMSvc' = @{ C = 'La musique en cours et les touches lecture/pause.' }
    'SVC_NaturalAuthentication' = @{ C = 'Verrouille le PC quand ton téléphone s''éloigne.' }
    'SVC_NcaSvc' = @{ C = 'Pour les PC portables d''entreprise.' }
    'SVC_NcdAutoSetup' = @{ C = 'Installe tout seul imprimantes et TV du réseau.' }
    'SVC_Ndu' = @{ C = 'Compte ce que chaque appli consomme sur Internet.' }
    'SVC_Netlogon' = @{ C = 'Sert seulement sur un réseau d''entreprise.' }
    'SVC_OneSyncSvc' = @{ C = 'Synchronise mails, contacts et agenda.' }
    'SVC_P9RdrService' = @{ C = 'Montre les fichiers Linux de WSL dans l''Explorateur.' }
    'SVC_PNRPAutoReg' = @{ C = 'Un vieux réseau pair-à-pair, presque plus utilisé.' }
    'SVC_PNRPsvc' = @{ C = 'Un vieux réseau pair-à-pair, presque plus utilisé.' }
    'SVC_PcaSvc' = @{ C = 'Aide les vieux programmes qui plantent au lancement.' }
    'SVC_PeerDistSvc' = @{ C = 'Sert seulement en entreprise.' }
    'SVC_PenService' = @{ C = 'Pour les stylets et tablettes graphiques.' }
    'SVC_PerfHost' = @{ C = 'Pour de vieux outils de mesure 32 bits.' }
    'SVC_PhoneSvc' = @{ C = 'Appeler avec ton téléphone depuis le PC.' }
    'SVC_PimIndexMaintenanceSvc' = @{ C = 'Retrouve vite tes contacts dans la recherche.' }
    'SVC_PolicyAgent' = @{ C = 'Pour les VPN d''entreprise.' }
    'SVC_PrintDeviceConfigurationService' = @{ C = 'Configure une imprimante quand tu la branches.' }
    'SVC_PrintNotify' = @{ C = 'Les alertes de bourrage et d''encre.' }
    'SVC_PrintScanBrokerService' = @{ C = 'Fait le lien avec imprimantes et scanners.' }
    'SVC_PrintWorkflowUserSvc' = @{ C = 'Imprimer depuis Photos et les applis du Store.' }
    'SVC_PushToInstall' = @{ C = 'Installer une appli depuis le site du Store.' }
    'SVC_QWAVE' = @{ C = 'Stabilise la vidéo diffusée vers une TV.' }
    'SVC_RasAuto' = @{ C = 'Relance un VPN ou un modem tout seul.' }
    'SVC_RasMan' = @{ C = 'Nécessaire pour les VPN de Windows et le PPPoE.' }
    'SVC_RemoteRegistry' = @{ C = 'Un autre PC peut modifier tes réglages.' }
    'SVC_RetailDemo' = @{ C = 'La démo des PC exposés en magasin.' }
    'SVC_RmSvc' = @{ C = 'Le mode avion et les boutons Wi-Fi et Bluetooth.' }
    'SVC_RpcLocator' = @{ C = 'Un vieux service que Windows n''utilise plus.' }
    'SVC_SCPolicySvc' = @{ C = 'Pour les badges d''entreprise.' }
    'SVC_SCardSvr' = @{ C = 'Carte d''identité électronique ou badge.' }
    'SVC_SDRSVC' = @{ C = 'L''ancien outil de sauvegarde de Windows 7.' }
    'SVC_SEMgrSvc' = @{ C = 'Paiement sans contact, sur de rares PC.' }
    'SVC_SNMPTrap' = @{ C = 'Pour la surveillance de réseaux pros.' }
    'SVC_SSDPSRV' = @{ C = 'Trouve TV, consoles et box ; utile à certains jeux.' }
    'SVC_ScDeviceEnum' = @{ C = 'Repère les cartes à puce insérées.' }
    'SVC_SensorDataService' = @{ C = 'Pour les capteurs des portables et tablettes.' }
    'SVC_SensorService' = @{ C = 'Rotation de l''écran et capteur de lumière.' }
    'SVC_SensrSvc' = @{ C = 'Luminosité selon la lumière, sur portable.' }
    'SVC_SessionEnv' = @{ C = 'Quelqu''un peut prendre la main sur ton PC.' }
    'SVC_SgrmBroker' = @{ C = 'Vérifie que Windows n''a pas été modifié.' }
    'SVC_SharedAccess' = @{ C = 'Le point d''accès mobile et certaines VM en ont besoin.' }
    'SVC_SharedRealitySvc' = @{ C = 'Pour les casques de réalité mixte.' }
    'SVC_ShellHWDetection' = @{ C = 'La fenêtre « Que voulez-vous faire ? » des clés USB.' }
    'SVC_SmsRouter' = @{ C = 'Pour les PC avec une carte SIM.' }
    'SVC_Spooler' = @{ C = 'Nécessaire pour imprimer, même en PDF.' }
    'SVC_SstpSvc' = @{ C = 'Un type de VPN de Microsoft.' }
    'SVC_StorSvc' = @{ C = 'La page Stockage et les cartes SD.' }
    'SVC_SysMain' = @{ C = 'Ouvre plus vite les applis que tu utilises souvent.' }
    'SVC_TabletInputService' = @{ C = 'Clavier tactile et panneau d''emojis (Win+.).' }
    'SVC_TapiSrv' = @{ C = 'Vieux modems et certains VPN.' }
    'SVC_TieringEngineService' = @{ C = 'Pour les Espaces de stockage avec SSD et disque dur.' }
    'SVC_TrkWks' = @{ C = 'Retrouve un fichier quand un raccourci est cassé.' }
    'SVC_TroubleshootingSvc' = @{ C = 'Lance tout seul des dépannages.' }
    'SVC_UmRdpService' = @{ C = 'Pour le Bureau à distance.' }
    'SVC_UnistoreSvc' = @{ C = 'Données de Courrier, Calendrier et Contacts.' }
    'SVC_UserDataSvc' = @{ C = 'Laisse Courrier et Calendrier lire tes données.' }
    'SVC_VacSvc' = @{ C = 'Pour la réalité mixte.' }
    'SVC_WEPHOSTSVC' = @{ C = 'Clés USB chiffrées par une entreprise.' }
    'SVC_WFDSConMgrSvc' = @{ C = 'Écran sans fil, imprimante et partage de proximité.' }
    'SVC_WMPNetworkSvc' = @{ C = 'Partage ta musique avec la TV ou une console.' }
    'SVC_WPDBusEnum' = @{ C = 'Voir les photos de ton téléphone branché en USB.' }
    'SVC_WSAIFabricSvc' = @{ C = 'Fait tourner Recall et l''IA de Windows.' }
    'SVC_WalletService' = @{ C = 'Un vieux portefeuille, presque plus utilisé.' }
    'SVC_WarpJITSvc' = @{ C = 'Un affichage de secours sans carte graphique.' }
    'SVC_WbioSrvc' = @{ C = 'Empreinte et visage de Windows Hello.' }
    'SVC_WdiServiceHost' = @{ C = 'Repère les problèmes de Windows.' }
    'SVC_WdiSystemHost' = @{ C = 'Repère les problèmes de Windows.' }
    'SVC_WebClient' = @{ C = 'Ouvrir un cloud ou un NAS comme un dossier.' }
    'SVC_Wecsvc' = @{ C = 'Un outil de service informatique.' }
    'SVC_WiaRpc' = @{ C = 'Le bouton « Numériser » de ton scanner.' }
    'SVC_WinRM' = @{ C = 'Piloter ce PC à distance, surtout en entreprise.' }
    'SVC_WlanSvc' = @{ C = 'Indispensable si tu es en Wi-Fi.' }
    'SVC_WpcMonSvc' = @{ C = 'Le contrôle parental de Microsoft Family.' }
    'SVC_WwanSvc' = @{ C = 'Pour les PC avec une carte SIM.' }
    'SVC_XblAuthManager' = @{ C = 'Nécessaire pour les jeux Xbox et Game Pass.' }
    'SVC_XblGameSave' = @{ C = 'Tes sauvegardes Xbox et Game Pass en ligne.' }
    'SVC_XboxGipSvc' = @{ C = 'Mises à jour et réglages des manettes Xbox.' }
    'SVC_XboxNetApiSvc' = @{ C = 'Multijoueur et chat des jeux Xbox.' }
    'SVC_ZTHELPER' = @{ C = 'Prépare les PC neufs d''entreprise.' }
    'SVC_autotimesvc' = @{ C = 'Pour les PC avec une carte SIM.' }
    'SVC_bthserv' = @{ C = 'Indispensable pour tout appareil Bluetooth.' }
    'SVC_cbdhsvc' = @{ C = 'L''historique de ce que tu copies (Win+V).' }
    'SVC_cloudidsvc' = @{ C = 'Pour les comptes d''entreprise ou d''école.' }
    'SVC_dcsvc' = @{ C = 'Sert seulement sur les PC gérés par une entreprise.' }
    'SVC_diagnosticshub.standardcollector.service' = @{ C = 'Pour les programmeurs avec Visual Studio.' }
    'SVC_diagsvc' = @{ C = 'Fait marcher « Résoudre les problèmes ».' }
    'SVC_dot3svc' = @{ C = 'Pour les réseaux câblés d''entreprise ou d''école.' }
    'SVC_embeddedmode' = @{ C = 'Pour les bornes et machines sous Windows IoT.' }
    'SVC_fdPHost' = @{ C = 'Trouve les PC et NAS du réseau.' }
    'SVC_fhsvc' = @{ C = 'Sauvegarde tes dossiers sur un autre disque.' }
    'SVC_hpatchmon' = @{ C = 'Des correctifs installés sans redémarrer.' }
    'SVC_icssvc' = @{ C = 'Partage ta connexion en Wi-Fi.' }
    'SVC_iphlpsvc' = @{ C = 'Utile au chat et au multijoueur Xbox.' }
    'SVC_lltdsvc' = @{ C = 'La carte des appareils de ton réseau.' }
    'SVC_lmhosts' = @{ C = 'Trouve les vieux appareils du réseau par leur nom.' }
    'SVC_midisrv' = @{ C = 'Claviers de musique et contrôleurs DJ.' }
    'SVC_p2pimsvc' = @{ C = 'Un vieux réseau pair-à-pair, presque plus utilisé.' }
    'SVC_p2psvc' = @{ C = 'Un vieux réseau pair-à-pair, presque plus utilisé.' }
    'SVC_perceptionsimulation' = @{ C = 'Pour les développeurs de réalité mixte.' }
    'SVC_pla' = @{ C = 'Pour l''Analyseur de performances.' }
    'SVC_refsdedupsvc' = @{ C = 'Pour les disques en ReFS, surtout sur serveur.' }
    'SVC_smphost' = @{ C = 'Plusieurs disques regroupés en un seul.' }
    'SVC_spectrum' = @{ C = 'Pour les casques de réalité mixte.' }
    'SVC_stisvc' = @{ C = 'Nécessaire pour les scanners et certaines webcams.' }
    'SVC_svsvc' = @{ C = 'Évite un long contrôle du disque au démarrage.' }
    'SVC_upnphost' = @{ C = 'Partage tes médias avec une TV.' }
    'SVC_vds' = @{ C = 'Gestion des disques et diskpart en ont besoin.' }
    'SVC_vmicguestinterface' = @{ C = 'Seulement si Windows tourne dans une machine virtuelle.' }
    'SVC_vmicheartbeat' = @{ C = 'Seulement si Windows tourne dans une machine virtuelle.' }
    'SVC_vmickvpexchange' = @{ C = 'Seulement si Windows tourne dans une machine virtuelle.' }
    'SVC_vmicrdv' = @{ C = 'Seulement si Windows tourne dans une machine virtuelle.' }
    'SVC_vmicshutdown' = @{ C = 'Seulement si Windows tourne dans une machine virtuelle.' }
    'SVC_vmictimesync' = @{ C = 'Seulement si Windows tourne dans une machine virtuelle.' }
    'SVC_vmicvmsession' = @{ C = 'Seulement si Windows tourne dans une machine virtuelle.' }
    'SVC_vmicvss' = @{ C = 'Seulement si Windows tourne dans une machine virtuelle.' }
    'SVC_wbengine' = @{ C = 'Une copie complète de ton disque.' }
    'SVC_wcncsvc' = @{ C = 'Le bouton WPS de ta box.' }
    'SVC_wercplsupport' = @{ C = 'L''historique des plantages.' }
    'SVC_whesvc' = @{ C = 'Des rapports sur la santé du PC.' }
    'SVC_wisvc' = @{ C = 'Pour tester les versions en avance de Windows.' }
    'SVC_wmiApSrv' = @{ C = 'Pour les outils qui suivent la charge du PC.' }
    'SVC_workfolderssvc' = @{ C = 'Un OneDrive interne d''entreprise.' }
    'SVC_wuqisvc' = @{ C = 'Accélère l''installation des mises à jour.' }
    'SVC_wlidsvc' = @{ C = 'Connecte ton compte Microsoft à Windows et au Store.' }
    'SVC_VSS' = @{ C = 'La base des points de restauration et des sauvegardes.' }
    'SVC_NlaSvc' = @{ C = 'Sait à quel réseau tu es branché et si Internet répond.' }
    'SVC_WaaSMedicSvc' = @{ C = 'Répare Windows Update quand il est abîmé.' }
    'SVC_DevQueryBroker' = @{ C = 'Trouve les appareils branchés ou proches.' }
    'SVC_WinHttpAutoProxySvc' = @{ C = 'Trouve le proxy quand un réseau en impose un.' }
    'SVC_UdkUserSvc' = @{ C = 'Fait tourner le menu Démarrer et les réglages rapides.' }
    'SVC_swprv' = @{ C = 'Indispensable aux points de restauration.' }
    'SVC_SamSs' = @{ C = 'Garde les comptes et mots de passe de ce PC.' }
    'SVC_TokenBroker' = @{ C = 'Garde tes applis connectées à tes comptes.' }
    'SVC_LicenseManager' = @{ C = 'Vérifie les licences des applis et jeux du Store.' }
    'SVC_VaultSvc' = @{ C = 'Range tes mots de passe et identifiants enregistrés.' }
    'SVC_DsmSvc' = @{ C = 'Installe ce qu''il faut pour un nouvel appareil.' }
    'SVC_EventLog' = @{ C = 'L''historique de ce qui se passe et de ce qui plante.' }
    'SVC_ClipSVC' = @{ C = 'Les licences des applis achetées sur le Store.' }
    'SVC_BFE' = @{ C = 'Le moteur du pare-feu et des VPN.' }
    'SVC_WpnService' = @{ C = 'Distribue les notifications.' }
    'SVC_WpnUserService' = @{ C = 'Affiche tes notifications.' }
    'SVC_DoSvc' = @{ C = 'Télécharge les mises à jour de Windows et du Store.' }
    'SVC_defragsvc' = @{ C = 'Garde tes disques et tes SSD rapides.' }
    'SVC_UsoSvc' = @{ C = 'Planifie et lance les mises à jour.' }
    'SVC_mpssvc' = @{ C = 'Le pare-feu de Windows.' }
    'SVC_hidserv' = @{ C = 'Les touches de volume et les boutons spéciaux.' }
    'SVC_PlugPlay' = @{ C = 'Reconnaît tout ce que tu branches.' }
    'SVC_StateRepository' = @{ C = 'La base des applis, du menu Démarrer et de la barre.' }
    'SVC_NcbService' = @{ C = 'Prévient les applis quand le réseau change.' }
    'SVC_EventSystem' = @{ C = 'Fait circuler les événements entre les services.' }
    'SVC_W32Time' = @{ C = 'Garde l''horloge à l''heure.' }
    'SVC_Themes' = @{ C = 'Thème, mode sombre et couleur d''accent.' }
    'SVC_BITS' = @{ C = 'Téléchargements en fond pour Windows et le Store.' }
    'SVC_wuauserv' = @{ C = 'Les mises à jour de Windows et des pilotes.' }
    'SonAppels' = @{ C = 'Le jeu ne devient plus muet quand on te parle sur Discord.' }
    'TrimSSD' = @{ C = 'Le SSD range sa place libre et reste rapide.' }
    'NetBIOS' = @{ C = 'Un ancien protocole de réseau local en moins.' }
}

# Une phrase sous le titre de chaque catégorie des pages de réglages (« Page|Catégorie »).
# Celles de la page Explorateur Windows sont dans Explorateur.ps1.
$Script:PhrasesSections = @{
    'Jeu et performances|Jeu' = 'Priorité aux jeux, enregistrement des parties, plein écran.'
    'Jeu et performances|Souris et clavier' = 'Visée régulière, et plus de touches qui te sortent du jeu.'
    'Jeu et performances|Processeur et mémoire' = 'Moins de tâches de fond, des programmes plus réactifs.'
    'Jeu et performances|Stockage et nettoyage' = 'De la place libérée, moins de lectures du disque en fond.'
    'Graphismes|Carte graphique' = 'Saccades, écrans noirs et composants pour les vieux jeux.'
    'Graphismes|Écran et son' = 'Le son et l''affichage de Windows.'
    'Alimentation et démarrage|Alimentation et veille' = 'Plan d''énergie, veille et ports USB.'
    'Alimentation et démarrage|Démarrage et arrêt' = 'Ce qui se passe quand tu allumes ou éteins le PC.'
    'Confidentialité et réseau|Télémétrie et diagnostic' = 'Ce que Windows envoie à Microsoft sur ton usage.'
    'Confidentialité et réseau|Pubs et suggestions' = 'Plus de pubs ni d''applis poussées dans Windows.'
    'Confidentialité et réseau|Copilot et IA' = 'Copilot, Recall et les autres fonctions d''IA.'
    'Confidentialité et réseau|Permissions des applis' = 'Ce que les applis du Store ont le droit de voir.'
    'Confidentialité et réseau|Bloquer les serveurs de Microsoft' = 'Couper la route vers les serveurs de Microsoft.'
    'Confidentialité et réseau|Logiciels tiers' = 'Office, Google, Adobe, Razer, Logitech… sans pistage.'
    'Confidentialité et réseau|Réseau' = 'Connexion, adresses Internet et partages.'
    'Confidentialité et réseau|DNS' = 'L''annuaire qui traduit les noms des sites.'
    'Interface|Apparence' = 'Mode sombre, couleurs, icônes et bureau.'
    'Interface|Barre des tâches et menu Démarrer' = 'Ce que montrent la barre et le menu Démarrer.'
    'Interface|Connexion et verrouillage' = 'L''écran de verrouillage et la connexion.'
    'Interface|Fenêtres et notifications' = 'Alt+Tab, fenêtres aimantées et notifications.'
    'Mises à jour|Windows Update' = 'Quand et comment Windows se met à jour.'
    'Mises à jour|Pilotes' = 'Garder la main sur les pilotes de ton matériel.'
    'Sécurité|Defender et protections' = 'L''antivirus et les protections, à toucher avec soin.'
    'Sécurité|Comptes et contrôle de compte' = 'Comptes, mots de passe et demandes d''autorisation.'
    'Sécurité|Système' = 'Chiffrement du disque, sauvegardes et installation.'
    'Applis Windows|Supprimer des applis' = 'Les applis installées d''office, une par une.'
    'Applis Windows|Edge, OneDrive, Copilot' = 'Les grosses applis de Microsoft, et Cortana.'
    'Applis Windows|Fonctions Windows' = 'Linux, machines virtuelles, bac à sable, imprimantes.'
    'Applis Windows|Store et applis' = 'Le Store et la visionneuse de photos.'
}
