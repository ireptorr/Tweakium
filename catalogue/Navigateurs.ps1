# Navigateurs : Chrome, Brave, Firefox et Edge allégés par leurs stratégies officielles (annulables).
# Sources : définitions des stratégies de Chromium (Google), de Brave (brave-core), de Firefox (policies-schema.json,
# Mozilla) et documentation des stratégies de Microsoft Edge. Vérifié le 03/12/2026.
#
# Pourquoi pas de « flags » (chrome://flags, edge://flags, brave://flags) : ce sont des essais qui changent de nom ou
# disparaissent à chaque version (souvent en quelques mois), le navigateur les remet à zéro sans prévenir, et ils
# ne se règlent pas proprement depuis l'extérieur (fichier interne à modifier navigateur fermé). Les stratégies,
# elles, sont prévues pour être posées par un outil, restent d'une version à l'autre et s'annulent en retirant la valeur.
# Pour Firefox, l'équivalent des flags (about:config) passe par la stratégie officielle « Preferences ».
#
# Chargé juste après Themes.ps1 : ajoute ses réglages à $Script:Tweaks, crée la rubrique « Navigateurs », y range
# les réglages navigateur des autres sources et éclate les anciens lots (EdgeAlleger, Alléger Brave) en lignes.

if (-not $Script:TextesClairs) { $Script:TextesClairs = @{} }

$NavChrome  = 'HKLM:\SOFTWARE\Policies\Google\Chrome'
$NavBrave   = 'HKLM:\SOFTWARE\Policies\BraveSoftware\Brave'
$NavEdge    = 'HKLM:\SOFTWARE\Policies\Microsoft\Edge'
$NavFirefox = 'HKLM:\SOFTWARE\Policies\Mozilla\Firefox'

# Une ligne = un réglage. Textes : N titre, L ce que c'est, P pour qui, R ce que tu perds.
# « Pour tout le monde » (rien à perdre) = profils Recommandé et Minimal ; les autres ne sont dans aucun profil.
function New-ReglageNavigateur([string]$Id, [string]$Section, [string]$Niveau, [bool]$PourTous, [string]$N, [string]$L, [string]$P, [string]$R, [array]$Registre) {
    $Script:TextesClairs[$Id] = @{ N = $N; L = $L; P = $P; R = $R }
    $Script:ThemeParId[$Id] = "Navigateurs|$Section"
    @{
        Id = $Id; Categorie = 'Navigateurs'; Niveau = $Niveau; Impact = 'Navigateur'
        Nom = $N; Description = $L; Risque = $R
        Presets = $(if ($PourTous) { @('Recommande', 'Agressif') } else { @() })
        Registre = @($Registre)
    }
}

$Script:CatalogueNavigateurs = @(

    # ----- Google Chrome ---------------------------------------------------------------------------
    New-ReglageNavigateur 'NAV_Chrome_ArrierePlan' 'Google Chrome' 'S' $true `
        "Fermer Chrome pour de bon quand tu fermes sa fenêtre" `
        "Chrome peut rester ouvert en cachette après la fermeture de sa dernière fenêtre, pour faire tourner des extensions et des applis en arrière-plan. Il garde alors de la mémoire et un peu de processeur. Avec ce réglage, fermer Chrome l'arrête vraiment, et il ne se lance plus avec Windows." `
        "Pour tout le monde, surtout sur un PC de jeu." `
        "Les extensions et les notifications de Chrome ne marchent plus quand Chrome est fermé." `
        @( RegVal $NavChrome 'BackgroundModeEnabled' 0 )

    New-ReglageNavigateur 'NAV_Chrome_Memoire' 'Google Chrome' 'S' $true `
        "Économiseur de mémoire de Chrome toujours actif" `
        "Chrome libère la mémoire des onglets que tu n'as pas regardés depuis un moment. L'onglet reste dans la barre et se recharge quand tu cliques dessus. Ce réglage force cette option (Paramètres, Performances) à rester allumée." `
        "Pour tout le monde, surtout si Chrome reste ouvert pendant que tu joues." `
        "Un onglet libéré se recharge quand tu y reviens. Chrome ne libère pas ceux qui jouent du son ni ceux où tu as commencé à écrire." `
        @( RegVal $NavChrome 'HighEfficiencyModeEnabled' 1 )

    New-ReglageNavigateur 'NAV_Chrome_Telemetrie' 'Google Chrome' 'S' $true `
        "Couper la télémétrie de Chrome" `
        "La télémétrie, ce sont les données que Chrome envoie à Google : statistiques d'usage et de plantage, adresses des pages visitées (« pour améliorer la navigation »), rapports sur la fiabilité des sites et journaux des appels vidéo. Ce réglage coupe tous ces envois, ainsi que les sondages et le bouton « Signaler un problème »." `
        "Pour tout le monde." `
        "Rien d'utile. Tu ne peux plus envoyer de commentaire à Google depuis Chrome." `
        @(
            RegVal $NavChrome 'MetricsReportingEnabled' 0
            RegVal $NavChrome 'UrlKeyedAnonymizedDataCollectionEnabled' 0
            RegVal $NavChrome 'DomainReliabilityAllowed' 0
            RegVal $NavChrome 'WebRtcEventLogCollectionAllowed' 0
            RegVal $NavChrome 'FeedbackSurveysEnabled' 0
            RegVal $NavChrome 'UserFeedbackAllowed' 0
        )

    New-ReglageNavigateur 'NAV_Chrome_ModeleIA' 'Google Chrome' 'S' $true `
        "Pas de modèle d'IA téléchargé sur le PC par Chrome" `
        "Chrome télécharge en silence Gemini Nano, un modèle d'IA (intelligence artificielle) de plusieurs gigaoctets, pour faire tourner certaines fonctions directement sur ton PC. Ce réglage l'en empêche et efface celui qui est déjà là : de la place sur le disque, de la mémoire et du travail pour la carte graphique en moins. Les sites ne peuvent plus non plus se servir de cette IA." `
        "Pour tout le monde." `
        "Les quelques fonctions et sites qui utilisent l'IA intégrée à Chrome ne marchent plus." `
        @(
            RegVal $NavChrome 'GenAILocalFoundationalModelSettings' 1
            RegVal $NavChrome 'BuiltInAIAPIsEnabled' 0
        )

    New-ReglageNavigateur 'NAV_Chrome_IA' 'Google Chrome' 'S' $false `
        "Couper Gemini et les fonctions d'IA de Chrome" `
        "Coupe les fonctions d'IA (intelligence artificielle) de Google dans Chrome : Gemini, l'assistant qui lit la page ouverte et peut agir dessus ; le « mode IA » dans la barre d'adresse ; l'aide à l'écriture ; la comparaison d'onglets ; les thèmes créés par IA ; le remplissage des formulaires par IA et l'IA des outils pour développeurs." `
        "Pour toi si tu n'utilises pas Gemini dans Chrome." `
        "Plus de Gemini ni de mode IA dans Chrome. Gemini reste utilisable sur son site." `
        @(
            RegVal $NavChrome 'GeminiSettings' 1
            RegVal $NavChrome 'GeminiActOnWebSettings' 1
            RegVal $NavChrome 'GeminiSparkSettings' 1
            RegVal $NavChrome 'AIModeSettings' 1
            RegVal $NavChrome 'HelpMeWriteSettings' 2
            RegVal $NavChrome 'TabCompareSettings' 2
            RegVal $NavChrome 'CreateThemesSettings' 2
            RegVal $NavChrome 'AutofillGenAiSettings' 2
            RegVal $NavChrome 'DevToolsGenAiSettings' 2
        )

    New-ReglageNavigateur 'NAV_Chrome_Prechargement' 'Google Chrome' 'S' $false `
        "Ne pas précharger les pages à l'avance" `
        "Chrome devine les pages que tu vas ouvrir et les charge en fond à l'avance. Ça consomme du processeur, de la mémoire et des données pour des pages que tu n'ouvres souvent jamais. Ce réglage arrête ce préchargement." `
        "Pour toi si tu veux un Chrome plus discret en fond, ou si ta connexion est limitée." `
        "Certaines pages s'ouvrent une fraction de seconde plus lentement." `
        @( RegVal $NavChrome 'NetworkPredictionOptions' 2 )

    New-ReglageNavigateur 'NAV_Chrome_Promos' 'Google Chrome' 'S' $true `
        "Plus de promos de Google ni de cartes dans le nouvel onglet" `
        "Chrome ne fait plus la promotion des services de Google, ne te demande plus de devenir ton navigateur par défaut, et retire de la page Nouvel onglet les cartes tirées de ton historique (recettes, paniers d'achat, documents)." `
        "Pour tout le monde." `
        "Rien. Tu peux toujours choisir Chrome comme navigateur par défaut dans les paramètres de Windows." `
        @(
            RegVal $NavChrome 'PromotionsEnabled' 0
            RegVal $NavChrome 'DefaultBrowserSettingEnabled' 0
            RegVal $NavChrome 'NTPCardsVisible' 0
        )

    New-ReglageNavigateur 'NAV_Chrome_SuiviPrix' 'Google Chrome' 'S' $false `
        "Couper le suivi des prix de Chrome" `
        "Chrome surveille le prix des produits que tu regardes sur les sites marchands et te prévient quand il baisse. Ce réglage retire cette fonction." `
        "Pour toi si tu n'utilises pas le suivi des prix." `
        "Plus d'alerte de baisse de prix dans Chrome." `
        @( RegVal $NavChrome 'ShoppingListEnabled' 0 )

    New-ReglageNavigateur 'NAV_Chrome_Envois' 'Google Chrome' 'S' $true `
        "Ne plus envoyer à Google les adresses mal tapées ni le texte à corriger" `
        "Quand une adresse ne marche pas, Chrome l'envoie à Google pour te proposer des pages proches. Le « correcteur orthographique amélioré », lui, envoie ce que tu écris à Google. Ce réglage coupe les deux. La correction de base, faite sur ton PC, reste." `
        "Pour tout le monde." `
        "Plus de suggestions sur la page d'erreur, et une correction un peu moins fine." `
        @(
            RegVal $NavChrome 'AlternateErrorPagesEnabled' 0
            RegVal $NavChrome 'SpellCheckServiceEnabled' 0
        )

    # ----- Brave ---------------------------------------------------------------------------------
    New-ReglageNavigateur 'NAV_Brave_ArrierePlan' 'Brave' 'S' $true `
        "Fermer Brave pour de bon quand tu fermes sa fenêtre" `
        "Brave peut rester ouvert en cachette après la fermeture de sa dernière fenêtre, pour faire tourner des extensions en arrière-plan. Avec ce réglage, fermer Brave l'arrête vraiment." `
        "Pour tout le monde, surtout sur un PC de jeu." `
        "Les extensions et les notifications de Brave ne marchent plus quand Brave est fermé." `
        @( RegVal $NavBrave 'BackgroundModeEnabled' 0 )

    New-ReglageNavigateur 'NAV_Brave_Memoire' 'Brave' 'S' $true `
        "Économiseur de mémoire de Brave toujours actif" `
        "Brave libère la mémoire des onglets que tu n'as pas regardés depuis un moment. L'onglet reste dans la barre et se recharge quand tu cliques dessus. Ce réglage force cette option à rester allumée." `
        "Pour tout le monde, surtout si Brave reste ouvert pendant que tu joues." `
        "Un onglet libéré se recharge quand tu y reviens. Brave ne libère pas ceux qui jouent du son ni ceux où tu as commencé à écrire." `
        @( RegVal $NavBrave 'HighEfficiencyModeEnabled' 1 )

    New-ReglageNavigateur 'NAV_Brave_Telemetrie' 'Brave' 'S' $true `
        "Couper la télémétrie de Brave" `
        "Brave envoie des statistiques anonymes (P3A : « analyses de produit qui respectent la vie privée »), un signal chaque jour qui compte les utilisateurs actifs, et des rapports d'usage et de plantage. Ce réglage coupe tous ces envois." `
        "Pour tout le monde." `
        "Rien d'utile." `
        @(
            RegVal $NavBrave 'BraveP3AEnabled' 0
            RegVal $NavBrave 'BraveStatsPingEnabled' 0
            RegVal $NavBrave 'MetricsReportingEnabled' 0
            RegVal $NavBrave 'UrlKeyedAnonymizedDataCollectionEnabled' 0
            RegVal $NavBrave 'SafeBrowsingExtendedReportingEnabled' 0
        )

    New-ReglageNavigateur 'NAV_Brave_Leo' 'Brave' 'S' $false `
        "Couper Leo, l'assistant IA de Brave" `
        "Leo est l'assistant d'IA (intelligence artificielle) de Brave, dans la barre latérale et la barre d'adresse. Ce réglage le retire." `
        "Pour toi si tu n'utilises pas Leo." `
        "Plus d'assistant IA dans Brave." `
        @( RegVal $NavBrave 'BraveAIChatEnabled' 0 )

    New-ReglageNavigateur 'NAV_Brave_Recompenses' 'Brave' 'S' $false `
        "Couper Brave Rewards" `
        "Brave Rewards affiche des publicités de Brave et te paie en BAT, une cryptomonnaie. Ce réglage retire Rewards, ses publicités et son icône." `
        "Pour toi si tu ne gagnes pas de BAT avec Brave." `
        "Plus de publicités Brave ni de gains en BAT." `
        @( RegVal $NavBrave 'BraveRewardsDisabled' 1 )

    New-ReglageNavigateur 'NAV_Brave_Portefeuille' 'Brave' 'S' $false `
        "Retirer le portefeuille crypto de Brave" `
        "Brave intègre un portefeuille de cryptomonnaies (Brave Wallet). Ce réglage le retire, avec ses invitations." `
        "Pour toi si tu ne gardes pas de cryptomonnaie dans Brave." `
        "Le portefeuille n'est plus accessible dans Brave. Si tu t'en sers, note d'abord ta phrase de récupération." `
        @( RegVal $NavBrave 'BraveWalletDisabled' 1 )

    New-ReglageNavigateur 'NAV_Brave_VPN' 'Brave' 'S' $false `
        "Retirer Brave VPN" `
        "Brave VPN est un service payant (un VPN fait passer ta connexion par d'autres serveurs pour cacher ton adresse). Ce réglage retire son bouton et ses offres." `
        "Pour toi si tu n'es pas abonné à Brave VPN." `
        "Brave VPN n'est plus disponible dans le navigateur." `
        @( RegVal $NavBrave 'BraveVPNDisabled' 1 )

    New-ReglageNavigateur 'NAV_Brave_Actualites' 'Brave' 'S' $false `
        "Retirer Brave News" `
        "Brave News affiche un fil d'actualités sous la page Nouvel onglet, téléchargé en fond. Ce réglage le retire." `
        "Pour toi si tu ne lis pas les actualités dans Brave." `
        "Plus de fil d'actualités sur la page Nouvel onglet." `
        @( RegVal $NavBrave 'BraveNewsDisabled' 1 )

    New-ReglageNavigateur 'NAV_Brave_Talk' 'Brave' 'S' $false `
        "Retirer Brave Talk" `
        "Brave Talk est le service d'appels vidéo de Brave. Ce réglage retire son raccourci et ses invitations." `
        "Pour toi si tu ne fais pas d'appels avec Brave Talk." `
        "Brave Talk n'est plus disponible dans le navigateur." `
        @( RegVal $NavBrave 'BraveTalkDisabled' 1 )

    New-ReglageNavigateur 'NAV_Brave_Tor' 'Brave' 'S' $false `
        "Retirer les fenêtres privées avec Tor" `
        "Brave peut ouvrir des fenêtres privées qui passent par Tor, un réseau qui cache ton adresse mais ralentit beaucoup la navigation. Ce réglage retire cette option et le composant Tor." `
        "Pour toi si tu n'utilises jamais Tor." `
        "Plus de fenêtre privée avec Tor. Les fenêtres privées normales restent." `
        @( RegVal $NavBrave 'TorDisabled' 1 )

    New-ReglageNavigateur 'NAV_Brave_Playlist' 'Brave' 'S' $false `
        "Retirer Brave Playlist" `
        "Playlist sert à enregistrer des vidéos et des sons pour les regarder hors ligne. Ce réglage retire la fonction et son bouton." `
        "Pour toi si tu n'enregistres pas de vidéos dans Brave." `
        "Plus de Playlist : les vidéos déjà enregistrées ne sont plus accessibles dans Brave." `
        @( RegVal $NavBrave 'BravePlaylistEnabled' 0 )

    New-ReglageNavigateur 'NAV_Brave_Wayback' 'Brave' 'S' $false `
        "Plus de bandeau « Wayback Machine » sur les pages introuvables" `
        "Quand une page n'existe plus (erreur 404), Brave propose d'en ouvrir une vieille copie sur la Wayback Machine, les archives d'Internet. Ce réglage retire ce bandeau." `
        "Pour toi si ce bandeau ne te sert pas." `
        "Plus de bandeau d'archive. Tu peux toujours aller sur archive.org toi-même." `
        @( RegVal $NavBrave 'BraveWaybackMachineEnabled' 0 )

    # ----- Firefox -------------------------------------------------------------------------------
    New-ReglageNavigateur 'NAV_Firefox_Telemetrie' 'Firefox' 'S' $true `
        "Couper la télémétrie et les études de Firefox" `
        "La télémétrie, ce sont les données que Firefox envoie à Mozilla sur son usage. Les « études » sont des essais de nouvelles fonctions que Mozilla installe à distance sur une partie des navigateurs. Ce réglage coupe les deux." `
        "Pour tout le monde." `
        "Rien d'utile." `
        @(
            RegVal $NavFirefox 'DisableTelemetry' 1
            RegVal $NavFirefox 'DisableFirefoxStudies' 1
        )

    New-ReglageNavigateur 'NAV_Firefox_NavigateurDefaut' 'Firefox' 'S' $true `
        "Plus de vérification « navigateur par défaut » par Firefox" `
        "Firefox installe une tâche Windows qui se lance chaque jour pour noter quel est ton navigateur par défaut et l'envoyer à Mozilla, et il te demande au démarrage de devenir ton navigateur par défaut. Ce réglage coupe les deux." `
        "Pour tout le monde." `
        "Rien. Tu peux toujours choisir Firefox comme navigateur par défaut dans les paramètres de Windows." `
        @(
            RegVal $NavFirefox 'DisableDefaultBrowserAgent' 1
            RegVal $NavFirefox 'DontCheckDefaultBrowser' 1
        )

    New-ReglageNavigateur 'NAV_Firefox_MajFermee' 'Firefox' 'S' $true `
        "Ne pas mettre Firefox à jour quand il est fermé" `
        "Firefox installe une tâche Windows qui se lance régulièrement pour télécharger ses mises à jour, même quand il est fermé. Avec ce réglage, il se met à jour seulement pendant que tu t'en sers, comme les autres navigateurs." `
        "Pour tout le monde, surtout sur un PC de jeu." `
        "La mise à jour se fait quand Firefox est ouvert plutôt qu'à l'avance." `
        @( RegVal $NavFirefox 'BackgroundAppUpdate' 0 )

    New-ReglageNavigateur 'NAV_Firefox_Demarrage' 'Firefox' 'S' $true `
        "Ne pas lancer Firefox au démarrage de Windows" `
        "Firefox peut s'ouvrir tout seul à chaque démarrage de Windows (option « Ouvrir Firefox au démarrage de l'ordinateur »). Ce réglage l'en empêche et retire l'option. Marche à partir de Firefox 155." `
        "Pour tout le monde." `
        "Rien : tu ouvres Firefox quand tu veux." `
        @( RegVal $NavFirefox 'DisableLaunchOnLogin' 1 )

    New-ReglageNavigateur 'NAV_Firefox_IA' 'Firefox' 'S' $false `
        "Couper les fonctions d'IA de Firefox (sauf la traduction)" `
        "Coupe les fonctions d'IA (intelligence artificielle) de Firefox : le chatbot de la barre latérale, les résumés dans les aperçus de liens, le rangement « intelligent » des onglets, la description automatique des images dans les PDF et la reconnaissance vocale. Les modèles d'IA déjà téléchargés sont effacés. La traduction des pages, faite sur ton PC, reste disponible." `
        "Pour toi si tu n'utilises pas ces fonctions." `
        "Plus de chatbot ni de résumé par IA dans Firefox." `
        @(
            RegVal "$NavFirefox\AIControls\Default" 'Value' 'blocked' 'String'
            RegVal "$NavFirefox\AIControls\Translations" 'Value' 'available' 'String'
            RegVal "$NavFirefox\GenerativeAI" 'Enabled' 0
        )

    New-ReglageNavigateur 'NAV_Firefox_NouvelOnglet' 'Firefox' 'S' $true `
        "Nouvel onglet de Firefox sans articles ni sites sponsorisés" `
        "La page Nouvel onglet de Firefox affiche des raccourcis payés par des marques et des articles recommandés, téléchargés à chaque ouverture. Ce réglage n'y laisse que la recherche et tes sites, et retire Pocket (l'ancien service de lecture différée de Mozilla)." `
        "Pour tout le monde." `
        "Plus d'articles recommandés sur la page Nouvel onglet." `
        @(
            RegVal "$NavFirefox\FirefoxHome" 'SponsoredTopSites' 0
            RegVal "$NavFirefox\FirefoxHome" 'SponsoredStories' 0
            RegVal "$NavFirefox\FirefoxHome" 'SponsoredPocket' 0
            RegVal "$NavFirefox\FirefoxHome" 'Stories' 0
            RegVal "$NavFirefox\FirefoxHome" 'Pocket' 0
            RegVal $NavFirefox 'DisablePocket' 1
        )

    New-ReglageNavigateur 'NAV_Firefox_Suggestions' 'Firefox' 'S' $true `
        "Plus de suggestions sponsorisées dans la barre d'adresse de Firefox" `
        "Firefox Suggest mélange des liens payés par des marques aux suggestions de la barre d'adresse, et peut envoyer ce que tu tapes à Mozilla pour « améliorer » ces suggestions. Ce réglage coupe les liens sponsorisés et cet envoi." `
        "Pour tout le monde." `
        "Rien : tes favoris, ton historique et les suggestions de ton moteur de recherche restent." `
        @(
            RegVal "$NavFirefox\FirefoxSuggest" 'SponsoredSuggestions' 0
            RegVal "$NavFirefox\FirefoxSuggest" 'OnlineEnabled' 0
            RegVal "$NavFirefox\FirefoxSuggest" 'ImproveSuggest' 0
        )

    New-ReglageNavigateur 'NAV_Firefox_Recommandations' 'Firefox' 'S' $true `
        "Plus de pubs maison ni de page « nouveautés » dans Firefox" `
        "Firefox ne te recommande plus d'extensions ni de fonctions pendant que tu navigues, ne fait plus la promotion des autres produits de Mozilla, saute les écrans d'accueil et n'ouvre plus d'onglet « nouveautés » après une mise à jour." `
        "Pour tout le monde." `
        "Tu découvres les nouveautés de Firefox par toi-même." `
        @(
            RegVal "$NavFirefox\UserMessaging" 'ExtensionRecommendations' 0
            RegVal "$NavFirefox\UserMessaging" 'FeatureRecommendations' 0
            RegVal "$NavFirefox\UserMessaging" 'MoreFromMozilla' 0
            RegVal "$NavFirefox\UserMessaging" 'UrlbarInterventions' 0
            RegVal "$NavFirefox\UserMessaging" 'WhatsNew' 0
            RegVal "$NavFirefox\UserMessaging" 'SkipOnboarding' 1
            RegVal $NavFirefox 'OverrideFirstRunPage' '' 'String'
            RegVal $NavFirefox 'OverridePostUpdatePage' '' 'String'
        )

    New-ReglageNavigateur 'NAV_Firefox_Prechargement' 'Firefox' 'S' $false `
        "Firefox : ne pas se connecter aux liens à l'avance" `
        "Firefox devine les liens sur lesquels tu vas cliquer et se connecte à leurs sites à l'avance (préchargement DNS : il cherche l'adresse du site avant que tu cliques). Ce réglage arrête ces connexions faites pour rien." `
        "Pour toi si tu veux moins de connexions en fond, ou si ta connexion est limitée." `
        "Un lien peut s'ouvrir une fraction de seconde plus lentement." `
        @( RegVal $NavFirefox 'NetworkPrediction' 0 )

    New-ReglageNavigateur 'NAV_Firefox_VPN' 'Firefox' 'S' $false `
        "Retirer le VPN intégré de Firefox" `
        "Firefox propose un VPN, un service qui fait passer ta connexion par les serveurs de Mozilla pour cacher ton adresse. Ce réglage retire l'option et ses invitations." `
        "Pour toi si tu n'utilises pas ce VPN." `
        "Le VPN de Firefox n'est plus disponible." `
        @( RegVal $NavFirefox 'IPProtectionAvailable' 0 )

    New-ReglageNavigateur 'NAV_Firefox_RechercheImage' 'Firefox' 'S' $false `
        "Retirer la recherche par image du clic droit de Firefox" `
        "Retire l'option du clic droit qui envoie une image à un service de recherche visuelle (Google Lens) pour trouver ce qu'elle montre." `
        "Pour toi si tu ne cherches jamais à partir d'une image." `
        "Plus de recherche par image dans le clic droit." `
        @( RegVal $NavFirefox 'VisualSearchEnabled' 0 )

    New-ReglageNavigateur 'NAV_Firefox_Accessibilite' 'Firefox' 'A' $false `
        "Couper le module d'accessibilité de Firefox" `
        "Le module d'accessibilité sert aux lecteurs d'écran. Certains logiciels (gestionnaires de mots de passe, outils tactiles, logiciels de souris ou de clavier) le réveillent sans raison : Firefox devient alors plus lent et fait monter le processeur. Ce réglage l'empêche de se lancer (réglage avancé accessibility.force_disabled, posé par la stratégie officielle de Firefox)." `
        "Pour toi si tu n'utilises ni lecteur d'écran (NVDA, Narrateur…) ni loupe." `
        "Les lecteurs d'écran et certains outils d'accessibilité ne marchent plus dans Firefox." `
        @( RegVal "$NavFirefox\Preferences\accessibility.force_disabled" 'Value' 1 )

    # ----- Microsoft Edge ------------------------------------------------------------------------
    New-ReglageNavigateur 'NAV_Edge_ArrierePlan' 'Microsoft Edge' 'S' $true `
        "Fermer Edge pour de bon quand tu fermes sa fenêtre" `
        "Par défaut, Edge reste ouvert en cachette après la fermeture de sa dernière fenêtre, pour faire tourner ses extensions et ses notifications. Il garde alors de la mémoire et un peu de processeur. Avec ce réglage, fermer Edge l'arrête vraiment." `
        "Pour tout le monde, surtout sur un PC de jeu." `
        "Les extensions et les notifications d'Edge ne marchent plus quand Edge est fermé." `
        @( RegVal $NavEdge 'BackgroundModeEnabled' 0 )

    New-ReglageNavigateur 'NAV_Edge_Prechargement' 'Microsoft Edge' 'S' $true `
        "Ne plus lancer Edge au démarrage de Windows" `
        "L'accélération du démarrage (Startup Boost) lance Edge en arrière-plan dès que Windows démarre, pour qu'il s'ouvre plus vite ensuite. Il occupe donc de la mémoire même si tu ne l'ouvres jamais. Ce réglage l'en empêche." `
        "Pour tout le monde, et surtout si Edge n'est pas ton navigateur." `
        "Edge met une ou deux secondes de plus à s'ouvrir la première fois." `
        @( RegVal $NavEdge 'StartupBoostEnabled' 0 )

    New-ReglageNavigateur 'NAV_Edge_Telemetrie' 'Microsoft Edge' 'S' $true `
        "Couper la télémétrie d'Edge" `
        "La télémétrie, ce sont les données qu'Edge envoie à Microsoft sur son usage et ses plantages. Ce réglage les coupe, ainsi que l'envoi de ton historique pour personnaliser les publicités et les actualités, et le bouton « Envoyer des commentaires »." `
        "Pour tout le monde." `
        "Rien d'utile. Tu ne peux plus envoyer de commentaire à Microsoft depuis Edge." `
        @(
            RegVal $NavEdge 'DiagnosticData' 0
            RegVal $NavEdge 'PersonalizationReportingEnabled' 0
            RegVal $NavEdge 'UserFeedbackAllowed' 0
        )

    New-ReglageNavigateur 'NAV_Edge_Promos' 'Microsoft Edge' 'S' $true `
        "Plus de pubs ni de suggestions de Microsoft dans Edge" `
        "Coupe les messages qui poussent les services de Microsoft : conseils et recommandations, « fais d'Edge ton navigateur par défaut », « ouvre tes PDF avec Edge », le bouton d'abonnement Adobe Acrobat dans les PDF, la promotion des versions d'essai (Insider) et la barre de recherche Edge sur le Bureau." `
        "Pour tout le monde." `
        "Rien." `
        @(
            RegVal $NavEdge 'ShowRecommendationsEnabled' 0
            RegVal $NavEdge 'SpotlightExperiencesAndRecommendationsEnabled' 0
            RegVal $NavEdge 'DefaultBrowserSettingsCampaignEnabled' 0
            RegVal $NavEdge 'ShowPDFDefaultRecommendationsEnabled' 0
            RegVal $NavEdge 'ShowAcrobatSubscriptionButton' 0
            RegVal $NavEdge 'MicrosoftEdgeInsiderPromotionEnabled' 0
            RegVal $NavEdge 'WebWidgetAllowed' 0
        )

    New-ReglageNavigateur 'NAV_Edge_PremierLancement' 'Microsoft Edge' 'S' $true `
        "Pas d'accueil au premier lancement d'Edge ni de raccourci sur le Bureau" `
        "Edge ne montre plus ses pages de bienvenue et de connexion au premier lancement, et ses mises à jour ne remettent plus son raccourci sur le Bureau." `
        "Pour tout le monde." `
        "Rien. Tu peux te connecter à ton compte Microsoft plus tard dans les paramètres d'Edge." `
        @(
            RegVal $NavEdge 'HideFirstRunExperience' 1
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\EdgeUpdate' 'CreateDesktopShortcutDefault' 0
        )

    New-ReglageNavigateur 'NAV_Edge_Achats' 'Microsoft Edge' 'S' $false `
        "Couper les achats, Microsoft Rewards et les dons dans Edge" `
        "L'assistant d'achat compare les prix et cherche des codes promo sur les sites marchands : il lit donc les pages que tu visites. Microsoft Rewards te donne des points en échange de tes recherches Bing. Ce réglage coupe les deux, ainsi que les dons par le portefeuille d'Edge." `
        "Pour toi si tu n'utilises ni Microsoft Rewards ni les coupons d'Edge." `
        "Plus de comparaison de prix, de coupons ni de points Rewards dans Edge." `
        @(
            RegVal $NavEdge 'EdgeShoppingAssistantEnabled' 0
            RegVal $NavEdge 'ShowMicrosoftRewards' 0
            RegVal $NavEdge 'WalletDonationEnabled' 0
        )

    New-ReglageNavigateur 'NAV_Edge_Collections' 'Microsoft Edge' 'S' $false `
        "Retirer les Collections d'Edge" `
        "Les Collections servent à ranger des pages, des images et des notes dans un panneau d'Edge. Ce réglage retire le bouton et le panneau." `
        "Pour toi si tu ne ranges rien dans les Collections." `
        "Les Collections ne sont plus accessibles (rallume le réglage pour les retrouver)." `
        @( RegVal $NavEdge 'EdgeCollectionsEnabled' 0 )

    New-ReglageNavigateur 'NAV_Edge_PagesErreur' 'Microsoft Edge' 'S' $true `
        "Ne plus envoyer à Microsoft les adresses mal tapées" `
        "Quand une adresse ne marche pas, Edge l'envoie à un service de Microsoft pour te proposer des pages proches, et vérifie ta connexion auprès de ses serveurs. Ce réglage garde tout ça sur ton PC." `
        "Pour tout le monde." `
        "Plus de suggestions sur la page d'erreur. Edge repère moins bien un Wi-Fi qui demande de se connecter (hôtel, gare)." `
        @(
            RegVal $NavEdge 'AlternateErrorPagesEnabled' 0
            RegVal $NavEdge 'ResolveNavigationErrorsUseWebService' 0
        )

    New-ReglageNavigateur 'NAV_Edge_NePasPister' 'Microsoft Edge' 'S' $true `
        "Demander aux sites de ne pas te pister (Edge)" `
        "Edge envoie à chaque site la demande « Do Not Track » (« ne me suivez pas »). Peu de sites la respectent, mais elle ne coûte rien." `
        "Pour tout le monde." `
        "Rien." `
        @( RegVal $NavEdge 'ConfigureDoNotTrack' 1 )

    New-ReglageNavigateur 'NAV_Edge_Copilot' 'Microsoft Edge' 'S' $false `
        "Retirer Copilot et la barre latérale d'Edge" `
        "Retire la barre latérale à droite d'Edge (Copilot, recherche, outils) et coupe ses fonctions d'IA (intelligence artificielle) : Copilot qui lit la page ouverte, l'aide à l'écriture, la recherche « intelligente » dans l'historique et les thèmes créés par IA." `
        "Pour toi si tu ne te sers pas de Copilot dans Edge." `
        "Plus de Copilot ni de barre latérale dans Edge. Copilot reste utilisable sur son site." `
        @(
            RegVal $NavEdge 'HubsSidebarEnabled' 0
            RegVal $NavEdge 'Microsoft365CopilotChatIconEnabled' 0
            RegVal $NavEdge 'CopilotPageContext' 0
            RegVal $NavEdge 'EdgeEntraCopilotPageContext' 0
            RegVal $NavEdge 'ComposeInlineEnabled' 0
            RegVal $NavEdge 'EdgeHistoryAISearchEnabled' 0
            RegVal $NavEdge 'AIGenThemesEnabled' 0
        )

    New-ReglageNavigateur 'NAV_Edge_ModeleIA' 'Microsoft Edge' 'S' $true `
        "Pas de modèle d'IA téléchargé sur le PC par Edge" `
        "Edge peut télécharger un modèle d'IA (intelligence artificielle) de plusieurs gigaoctets pour faire tourner certaines fonctions directement sur ton PC. Ce réglage l'en empêche et efface celui qui est déjà là : de la place sur le disque et de la mémoire en moins." `
        "Pour tout le monde." `
        "Les quelques fonctions et sites qui utilisent l'IA intégrée à Edge ne marchent plus." `
        @( RegVal $NavEdge 'GenAILocalFoundationalModelSettings' 1 )

    New-ReglageNavigateur 'NAV_Edge_NouvelOnglet' 'Microsoft Edge' 'S' $true `
        "Nouvel onglet d'Edge sans actualités ni sites sponsorisés" `
        "La page Nouvel onglet d'Edge charge un fil d'actualités MSN, des images et des liens sponsorisés à chaque ouverture. Ce réglage n'y laisse que la recherche et tes sites : l'onglet s'ouvre plus vite et consomme moins de mémoire et de données." `
        "Pour tout le monde." `
        "Plus d'actualités, de météo ni de jeux sur la page Nouvel onglet." `
        @(
            RegVal $NavEdge 'NewTabPageContentEnabled' 0
            RegVal $NavEdge 'NewTabPageHideDefaultTopSites' 1
        )

    New-ReglageNavigateur 'NAV_Edge_Veille' 'Microsoft Edge' 'S' $true `
        "Mettre en veille les onglets d'Edge inutilisés après 5 minutes" `
        "Un onglet en veille ne consomme presque plus de mémoire ni de processeur. Edge le fait déjà, mais plus tard. Ici, c'est au bout de 5 minutes sans y toucher, et l'onglet se réveille dès que tu cliques dessus. Les onglets qui jouent du son ou une vidéo ne sont jamais mis en veille." `
        "Pour tout le monde, surtout si tu gardes beaucoup d'onglets ouverts." `
        "Un onglet en veille met un court instant à revenir. Une page qui doit rester active en fond (messagerie, minuteur) peut se mettre en pause." `
        @(
            RegVal $NavEdge 'SleepingTabsEnabled' 1
            RegVal $NavEdge 'SleepingTabsTimeout' 300
        )

    New-ReglageNavigateur 'NAV_Edge_MiniMenu' 'Microsoft Edge' 'S' $false `
        "Plus de mini-menu sur le texte et les images dans Edge" `
        "Edge affiche un petit menu (copier, rechercher, Copilot) dès que tu sélectionnes du texte, et une loupe de « recherche visuelle » quand tu passes sur une image. Ce réglage les retire." `
        "Pour toi si ces menus te gênent." `
        "Il faut passer par le clic droit pour copier ou rechercher." `
        @(
            RegVal $NavEdge 'QuickSearchShowMiniMenu' 0
            RegVal $NavEdge 'VisualSearchEnabled' 0
        )
)

# ----- Réglages navigateur déjà présents dans d'autres sources : rangés ici, textes réécrits ----------
$Script:ThemeParId['ClesAccesNavigateurs'] = 'Navigateurs|Tous les navigateurs'
$Script:ThemeParId['BloquerClesAcces'] = 'Navigateurs|Tous les navigateurs'
$Script:ThemeParId['CAP_TIW_ChromeRapport'] = 'Navigateurs|Google Chrome'
$Script:ThemeParId['CAP_TIW_FirefoxTelemetrie'] = 'Navigateurs|Firefox'
$Script:ThemeParId['EdgeAlleger'] = 'Navigateurs|Microsoft Edge'
$Script:ThemeParId['WU_WPFTweaksEdgeDebloat'] = 'Navigateurs|Microsoft Edge'
$Script:ThemeParId['WU_WPFTweaksBraveDebloat'] = 'Navigateurs|Brave'
$Script:ThemeParId['ULT:3 Setup\10 Edge Settings.ps1'] = 'Navigateurs|Microsoft Edge'

# Les titres évitent le nom des autres navigateurs : une ligne qui cite « Chrome » est masquée quand Chrome est absent.
$Script:TextesClairs['ClesAccesNavigateurs'] = @{
    N = "Ne plus enregistrer de clés d'accès dans le navigateur"
    L = "Une clé d'accès (en anglais « passkey ») remplace le mot de passe d'un site ; elle est rangée dans Windows Hello ou dans le navigateur. Elle est perdue à chaque réinstallation de Windows, et c'est elle qui fait ensuite apparaître la fenêtre « Sécurité Windows : insérez votre clé de sécurité ». Avec ce réglage, Edge et Chrome ne proposent plus d'en créer."
    P = "Pour toi si tu réinstalles souvent Windows, ou si tu préfères les mots de passe et les codes."
    R = "Rien pour tes mots de passe. Les clés d'accès déjà créées marchent encore : pour ne plus voir la fenêtre, connecte-toi autrement puis supprime l'ancienne clé dans les réglages du site."
}
$Script:TextesClairs['BloquerClesAcces'] = @{
    N = "Bloquer la fenêtre « Clé d'accès » de Windows dans les navigateurs"
    L = "Plus aucun site ne peut ouvrir la fenêtre « Sécurité Windows : connectez-vous avec une clé d'accès ». Windows ne sait pas la couper : Tweakium installe donc dans Edge, Chrome et Firefox la petite extension libre « Disable Passkeys », depuis leurs boutiques officielles. Elle n'envoie rien sur Internet. Redémarre le navigateur après."
    P = "Pour toi si cette fenêtre s'ouvre sans arrêt et que tu n'utilises ni clé d'accès ni clé de sécurité USB."
    R = "Les clés d'accès et les clés de sécurité USB ne marchent plus dans ces navigateurs : il faut le mot de passe ou un code. Tu peux autoriser un site dans le menu de l'extension."
}
$Script:TextesClairs['CAP_TIW_ChromeRapport'] = @{
    N = "Bloquer l'outil de scan de Chrome (software_reporter_tool)"
    L = "Les anciennes versions de Chrome lancent de temps en temps software_reporter_tool.exe, un outil qui scanne le PC à la recherche de logiciels gênants et peut faire grimper le processeur pendant plusieurs minutes. Ce réglage l'empêche de se lancer et coupe ses rapports."
    P = "Utile seulement avec une ancienne version de Chrome : Google a retiré cet outil en 2023."
    R = "Rien : Windows Defender protège déjà ton PC."
}

# L'outil de scan de Chrome garde son blocage ; la télémétrie de Chrome a sa propre ligne (NAV_Chrome_Telemetrie).
foreach ($t in @($Script:CatalogueCapet)) {
    if ($t -is [hashtable] -and $t.Id -eq 'CAP_TIW_ChromeRapport') { $t.Registre = @(@($t.Registre) | Where-Object { $_ -and $_.Nom -ne 'MetricsReportingEnabled' }) }
}

# Doublons : même effet qu'une ligne d'ici, la ligne d'ici est gardée.
$Script:Doublons['CAP_TIW_FirefoxTelemetrie'] = 'NAV_Firefox_Telemetrie'
if ($Script:Fusions.Contains('WU_WPFTweaksEdgeDebloat')) { $Script:Fusions.Remove('WU_WPFTweaksEdgeDebloat') }
$Script:Doublons['WU_WPFTweaksEdgeDebloat'] = 'NAV_Edge_Telemetrie'

# Anciens lots éclatés : une ligne par fonction remplace « Alléger Edge » et « Alléger Brave ».
# Le lot est masqué ; dans les profils, il est remplacé par ses lignes. Si le lot avait été appliqué,
# ses valeurs sauvegardées passent aux lignes qu'il couvre entièrement (voir Update-EtatEclatements).
$Script:Eclatements = [ordered]@{
    'EdgeAlleger' = @('NAV_Edge_ArrierePlan', 'NAV_Edge_Prechargement', 'NAV_Edge_Telemetrie', 'NAV_Edge_Promos', 'NAV_Edge_PremierLancement', 'NAV_Edge_Achats', 'NAV_Edge_Collections', 'NAV_Edge_PagesErreur', 'NAV_Edge_NePasPister')
    'WU_WPFTweaksBraveDebloat' = @('NAV_Brave_Recompenses', 'NAV_Brave_Portefeuille', 'NAV_Brave_VPN', 'NAV_Brave_Leo', 'NAV_Brave_Telemetrie', 'NAV_Brave_Actualites', 'NAV_Brave_Talk', 'NAV_Brave_Tor')
}
foreach ($t in @($Script:Tweaks) + @($Script:CatalogueWinUtil)) {
    if ($t -is [hashtable] -and $t.Id -and $Script:Eclatements.Contains($t.Id)) { $t.Masque = $true; $t.Eclate = @($Script:Eclatements[$t.Id]) }
}
$parIdNav = @{}; foreach ($t in $Script:CatalogueNavigateurs) { $parIdNav[$t.Id] = $t }
foreach ($nomProfil in @($Script:Profils.Keys)) {
    $pr = $Script:Profils[$nomProfil]
    $liste = foreach ($id in @($pr.Reglages)) {
        if ($Script:Eclatements.Contains($id)) {
            # Dans un profil, seules les lignes « pour tout le monde » remplacent le lot.
            foreach ($n in $Script:Eclatements[$id]) { if (@($parIdNav[$n].Presets) -contains 'Recommande') { $n } }
        }
        elseif ($id -eq 'CAP_TIW_FirefoxTelemetrie') { 'NAV_Firefox_Telemetrie'; 'NAV_Firefox_NavigateurDefaut' }
        else { $id }
    }
    $pr.Reglages = @($liste | Select-Object -Unique)
}

# Rubrique « Navigateurs », après les autres rubriques de réglages.
$Script:Themes['Navigateurs'] = @{
    Glyphe = 'E774'
    Intro = 'Chrome, Brave, Firefox et Edge plus légers : moins de mémoire en fond, sans télémétrie ni gadgets. Seuls tes navigateurs installés s''affichent. Redémarre le navigateur pour voir le changement.'
    Sections = [ordered]@{ 'Google Chrome' = 'E774'; 'Brave' = 'EA18'; 'Firefox' = 'E909'; 'Microsoft Edge' = 'E12B'; 'Tous les navigateurs' = 'E72E' }
}

$Script:Tweaks = @(@($Script:Tweaks) + @($Script:CatalogueNavigateurs))
