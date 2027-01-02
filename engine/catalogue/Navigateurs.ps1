# Navigateurs : Chrome, Brave, Firefox et Edge allégés par leurs stratégies officielles (annulables).
# Sources : définitions des stratégies de Chromium (Google), de Brave (brave-core), de Firefox (policies-schema.json,
# Mozilla) et documentation des stratégies de Microsoft Edge. Vérifié le 03/12/2026.
#
# Les stratégies d'abord : elles sont prévues pour être posées par un outil, restent d'une version à l'autre et
# s'annulent en retirant la valeur. Les « flags » (chrome://flags, edge://flags, brave://flags) sont des essais qui
# changent de nom ou disparaissent à chaque version, et ne s'écrivent que navigateur fermé : seuls quelques-uns,
# vérifiés et encore utiles, sont proposés en bas de chaque navigateur (niveau Prudence, « (flag) » dans le titre).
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
        "Coupe les fonctions d'IA (intelligence artificielle) de Google dans Chrome : Gemini, l'assistant qui lit la page ouverte et peut agir dessus ; le « mode IA » dans la barre d'adresse, avec le partage de tes onglets et les IA d'autres sociétés qu'on peut y brancher ; les suggestions d'IA qui s'affichent d'elles-mêmes ; l'aide à l'écriture et la dictée ; la comparaison et le rangement automatique des onglets ; la recherche par IA dans l'historique ; les thèmes créés par IA ; le remplissage et les prédictions des formulaires par IA et l'IA des outils pour développeurs." `
        "Pour toi si tu n'utilises pas Gemini dans Chrome." `
        "Plus de Gemini ni de mode IA dans Chrome. Gemini reste utilisable sur son site." `
        @(
            RegVal $NavChrome 'GeminiSettings' 1
            RegVal $NavChrome 'GeminiActOnWebSettings' 1
            RegVal $NavChrome 'GeminiSparkSettings' 1
            RegVal $NavChrome 'AIModeSettings' 1
            RegVal $NavChrome 'SearchContentSharingSettings' 1
            RegVal $NavChrome 'SmartTabSharingSettings' 1
            RegVal $NavChrome 'ThirdPartyAiChatSettings' 1
            RegVal $NavChrome 'ChromeSuggestionsSettings' 1
            RegVal $NavChrome 'VoiceTypingSettings' 2
            RegVal $NavChrome 'HelpMeWriteSettings' 2
            RegVal $NavChrome 'TabCompareSettings' 2
            RegVal $NavChrome 'CreateThemesSettings' 2
            RegVal $NavChrome 'AutofillGenAiSettings' 2
            RegVal $NavChrome 'DevToolsGenAiSettings' 2
            # Ajoutés le 19/12/2026 (veille des sources, idée de Bloatynosy) : 2 = fonction coupée.
            RegVal $NavChrome 'HistorySearchSettings' 2
            RegVal $NavChrome 'AutofillPredictionSettings' 2
            RegVal $NavChrome 'TabOrganizerSettings' 2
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

    New-ReglageNavigateur 'NAV_Chrome_InstallApplis' 'Google Chrome' 'S' $false `
        "Plus de fenêtre « Installer l'appli » dans Chrome" `
        "Sur certains sites, comme GitHub ou YouTube, Chrome propose de les installer comme une appli qui s'ouvre dans sa propre fenêtre : une fenêtre « Installer l'appli » s'affiche, ou une icône apparaît dans la barre d'adresse. Ce réglage interdit ces installations, donc Chrome ne les propose plus. Il prend effet au prochain lancement de Chrome." `
        "Pour toi si tu n'installes jamais de site comme une appli." `
        "Tu ne peux plus installer de site comme une appli, et les applis ne se synchronisent plus entre tes appareils. Celles déjà installées restent." `
        @( RegVal $NavChrome 'WebAppInstallByUserEnabled' 0 )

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

    New-ReglageNavigateur 'NAV_Brave_InstallApplis' 'Brave' 'S' $false `
        "Plus de fenêtre « Installer l'appli » dans Brave" `
        "Sur certains sites, Brave propose de les installer comme une appli qui s'ouvre dans sa propre fenêtre, avec une fenêtre « Installer l'appli » ou une icône dans la barre d'adresse. Ce réglage interdit ces installations, donc Brave ne les propose plus. Il prend effet au prochain lancement de Brave." `
        "Pour toi si tu n'installes jamais de site comme une appli." `
        "Tu ne peux plus installer de site comme une appli, et les applis ne se synchronisent plus entre tes appareils. Celles déjà installées restent." `
        @( RegVal $NavBrave 'WebAppInstallByUserEnabled' 0 )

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
        "Coupe les messages qui poussent les services de Microsoft : conseils et recommandations, « fais d'Edge ton navigateur par défaut », « ouvre tes PDF avec Edge », le bouton d'abonnement Adobe Acrobat dans les PDF, la promotion des versions d'essai (Insider), les recherches « tendance » de Bing dans la barre d'adresse et la barre de recherche Edge sur le Bureau." `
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
            # Ajouté le 02/01/2027 (veille des sources, Win11Debloat #1000) : recherches « tendance » de Bing (Edge 135 et plus).
            RegVal $NavEdge 'AddressBarTrendingSuggestEnabled' 0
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
        "Retire la barre latérale à droite d'Edge (Copilot, recherche, outils) et coupe ses fonctions d'IA (intelligence artificielle) : Copilot qui lit la page ouverte, Copilot dans la page Nouvel onglet et dans les suggestions de la barre d'adresse, l'aide à l'écriture, la recherche « intelligente » dans l'historique, les thèmes créés par IA, Web Remix (qui réécrit les pages avec l'IA), les résumés « Interactive Brief », les suggestions de groupes d'onglets (qui envoient tes onglets ouverts à Microsoft) et, avec un compte de travail, le partage de ton historique avec la recherche Copilot." `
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
            RegVal $NavEdge 'NewTabPageBingChatEnabled' 0
            RegVal $NavEdge 'TabServicesEnabled' 0
            # Ajouté le 19/12/2026 (veille des sources, Bloatynosy). Son autre ajout, CopilotCDPPageContext, n'est pas repris :
            # Microsoft l'a rendu obsolète à la version 133 d'Edge, remplacé par EdgeEntraCopilotPageContext (déjà ci-dessus).
            RegVal $NavEdge 'ShareBrowsingHistoryWithCopilotSearchAllowed' 0
            # Ajoutés le 02/01/2027 (veille des sources, Win11Debloat #1004), tous documentés par Microsoft : suggestions de
            # Copilot dans la barre d'adresse (Edge 149+), Web Remix (156+), Interactive Brief (160+). Pas repris :
            # CopilotNewTabPageEnabled (déjà coupé par défaut), M365LinksAutoOpenCopilotEnabled et CopilotCoworkToolActionsEnabled
            # (comptes de travail seulement).
            RegVal $NavEdge 'CopilotAddressBarSuggestionsEnabled' 0
            RegVal $NavEdge 'RemixAvailability' 0
            RegVal $NavEdge 'BlueprintGWAAvailability' 0
        )

    New-ReglageNavigateur 'NAV_Edge_ModeleIA' 'Microsoft Edge' 'S' $true `
        "Pas de modèle d'IA téléchargé sur le PC par Edge" `
        "Edge peut télécharger un modèle d'IA (intelligence artificielle) de plusieurs gigaoctets pour faire tourner certaines fonctions directement sur ton PC. Ce réglage l'en empêche et efface celui qui est déjà là : de la place sur le disque et de la mémoire en moins. Les sites ne peuvent plus non plus se servir de cette IA." `
        "Pour tout le monde." `
        "Les quelques fonctions et sites qui utilisent l'IA intégrée à Edge ne marchent plus." `
        @(
            RegVal $NavEdge 'GenAILocalFoundationalModelSettings' 1
            # Ajouté le 02/01/2027 (veille des sources, Win11Debloat #1004), comme pour Chrome.
            RegVal $NavEdge 'BuiltInAIAPIsEnabled' 0
        )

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

    New-ReglageNavigateur 'NAV_Edge_InstallApplis' 'Microsoft Edge' 'S' $false `
        "Plus de proposition « Installer l'application » dans Edge" `
        "Sur certains sites, Edge propose de les installer comme une application qui s'ouvre dans sa propre fenêtre, avec une fenêtre « Installer l'application » ou une icône dans la barre d'adresse. Ce réglage interdit ces installations, donc Edge ne les propose plus. Il prend effet au prochain lancement d'Edge." `
        "Pour toi si tu n'installes jamais de site comme une appli." `
        "Tu ne peux plus installer de site comme une appli, et les applis ne se synchronisent plus entre tes appareils. Celles déjà installées restent." `
        @( RegVal $NavEdge 'WebAppInstallByUserEnabled' 0 )
)

# ----- Flags (chrome://flags, brave://flags, edge://flags) ---------------------------------------------
# Un flag est un réglage d'essai caché du navigateur. Il est rangé dans le fichier « Local State » du profil
# (liste browser.enabled_labs_experiments, entrée « nom@1 » = Enabled). Le navigateur réécrit ce fichier en se
# fermant : il doit donc être fermé avant qu'on y touche. Seuls les flags vérifiés dans les sources de Chromium
# (about_flags.cc, flag-metadata.json, version 161 le 03/12/2026) sont proposés : présents, sans date d'expiration
# et pas déjà activés d'office sur Windows. Un flag retiré plus tard est simplement ignoré par le navigateur.
$Script:NavFlagsInfos = @{
    'Chrome' = @{ Nom = 'Google Chrome'; Processus = 'chrome'; Fichier = '%LOCALAPPDATA%\Google\Chrome\User Data\Local State' }
    'Brave'  = @{ Nom = 'Brave'; Processus = 'brave'; Fichier = '%LOCALAPPDATA%\BraveSoftware\Brave-Browser\User Data\Local State' }
    'Edge'   = @{ Nom = 'Microsoft Edge'; Processus = 'msedge'; Fichier = '%LOCALAPPDATA%\Microsoft\Edge\User Data\Local State' }
}

# Ferme le navigateur avant de toucher à ses flags (avec l'accord de l'utilisateur s'il a une fenêtre ouverte).
# Appelé par Invoke-Tweak et Undo-Tweak AVANT toute écriture : s'il refuse, rien n'est modifié.
function Confirm-NavigateurFerme([string]$Cle) {
    $i = $Script:NavFlagsInfos[$Cle]
    if ($Script:Simulation) { Write-Journal "  (simulation) $($i.Nom) serait fermé s'il était ouvert."; return }
    $procs = @(Get-Process -Name $i.Processus -ErrorAction SilentlyContinue)
    if ($procs.Count -eq 0) { return }
    $fenetres = @($procs | Where-Object { $_.MainWindowHandle -ne [IntPtr]::Zero })
    if ($fenetres.Count -gt 0) {
        $q = "$($i.Nom) est ouvert. Pour changer ses flags, Tweakium doit le fermer, comme si tu cliquais sur la croix.`n`nTes onglets se rouvrent ensuite avec Ctrl+Maj+T.`n`nLe fermer maintenant ?"
        $ok = $false
        if (Get-Command Get-ConfirmationMoteur -ErrorAction SilentlyContinue) { $ok = Get-ConfirmationMoteur $q }
        else { $ok = (Read-Host "$q (o/n)") -match '^[oOyY]' }
        if (-not $ok) { throw "$($i.Nom) est resté ouvert : rien n'a été modifié. Ferme-le, puis réessaie" }
        Write-Journal "  Fermeture de $($i.Nom)..."
        # Une fenêtre à la fois : chaque fermeture laisse le navigateur enregistrer proprement.
        for ($n = 0; $n -lt 40; $n++) {
            $ouverts = @(Get-Process -Name $i.Processus -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowHandle -ne [IntPtr]::Zero })
            if ($ouverts.Count -eq 0) { break }
            foreach ($p in $ouverts) { try { $null = $p.CloseMainWindow() } catch { } }
            Start-Sleep -Milliseconds 500
        }
    }
    # Attend la fin de ses processus (15 s au plus), puis arrête ceux qui restent en fond sans fenêtre.
    $limite = (Get-Date).AddSeconds(15)
    while ((Get-Date) -lt $limite -and @(Get-Process -Name $i.Processus -ErrorAction SilentlyContinue).Count -gt 0) { Start-Sleep -Milliseconds 300 }
    $restants = @(Get-Process -Name $i.Processus -ErrorAction SilentlyContinue)
    if ($restants.Count -gt 0) { $restants | Stop-Process -Force -ErrorAction SilentlyContinue; Start-Sleep -Milliseconds 800 }
    if (@(Get-Process -Name $i.Processus -ErrorAction SilentlyContinue).Count -gt 0) { throw "$($i.Nom) ne s'est pas fermé : rien n'a été modifié" }
}

# Positions, dans le texte JSON de « Local State », de l'objet « browser » (premier niveau) et de sa liste
# « enabled_labs_experiments ». Lecture jeton par jeton : le reste du fichier est recopié tel quel, octet pour octet.
function Get-PositionsFlags([string]$Texte) {
    $r = @{ Racine = -1; Browser = -1; BrowserFin = -1; Liste = -1; ListeFin = -1 }
    $prof = 0; $cle = $null; $dansBrowser = $false
    foreach ($m in [regex]::Matches($Texte, '"(?:[^"\\]|\\.)*"|[{}\[\]]')) {
        $v = $m.Value
        if ($v[0] -eq [char]'"') {
            $j = $m.Index + $m.Length
            while ($j -lt $Texte.Length -and [char]::IsWhiteSpace($Texte[$j])) { $j++ }
            if ($j -lt $Texte.Length -and $Texte[$j] -eq [char]':') { $cle = $v.Substring(1, $v.Length - 2) }
            continue
        }
        if ($v -eq '{' -or $v -eq '[') {
            if ($prof -eq 0 -and $v -eq '{' -and $r.Racine -lt 0) { $r.Racine = $m.Index }
            elseif ($prof -eq 1 -and $v -eq '{' -and $cle -eq 'browser' -and $r.Browser -lt 0) { $r.Browser = $m.Index; $dansBrowser = $true }
            elseif ($prof -eq 2 -and $dansBrowser -and $v -eq '[' -and $cle -eq 'enabled_labs_experiments') { $r.Liste = $m.Index }
            $prof++; $cle = $null; continue
        }
        $prof--
        if ($v -eq ']' -and $prof -eq 2 -and $r.Liste -ge 0 -and $r.ListeFin -lt 0) { $r.ListeFin = $m.Index }
        if ($v -eq '}' -and $prof -eq 1 -and $dansBrowser) { $r.BrowserFin = $m.Index; $dansBrowser = $false }
        $cle = $null
    }
    return $r
}

function Get-ListeFlags([string]$Texte, $Pos) {
    if ($Pos.Liste -lt 0 -or $Pos.ListeFin -lt 0) { return @() }
    $dedans = $Texte.Substring($Pos.Liste + 1, $Pos.ListeFin - $Pos.Liste - 1)
    return @([regex]::Matches($dedans, '"((?:[^"\\]|\\.)*)"') | ForEach-Object { $_.Groups[1].Value })
}

# Renvoie le texte avec la liste de flags remplacée (ou ajoutée), sans toucher au reste.
function Set-ListeFlags([string]$Texte, $Pos, [string[]]$Liste) {
    $tableau = '[' + ((@($Liste) | Where-Object { $_ } | ForEach-Object { '"' + $_ + '"' }) -join ',') + ']'
    if ($Pos.Liste -ge 0 -and $Pos.ListeFin -ge 0) {
        return $Texte.Substring(0, $Pos.Liste) + $tableau + $Texte.Substring($Pos.ListeFin + 1)
    }
    if ($Pos.Browser -ge 0) { $ou = $Pos.Browser; $ajout = '"enabled_labs_experiments":' + $tableau }
    elseif ($Pos.Racine -ge 0) { $ou = $Pos.Racine; $ajout = '"browser":{"enabled_labs_experiments":' + $tableau + '}' }
    else { return '{"browser":{"enabled_labs_experiments":' + $tableau + '}}' }
    # Virgule seulement si l'objet n'était pas vide.
    $j = $ou + 1
    while ($j -lt $Texte.Length -and [char]::IsWhiteSpace($Texte[$j])) { $j++ }
    if ($j -lt $Texte.Length -and $Texte[$j] -ne [char]'}') { $ajout += ',' }
    return $Texte.Substring(0, $ou + 1) + $ajout + $Texte.Substring($ou + 1)
}

function Test-JsonValide([string]$Texte) {
    $serialiseur = $null
    try {
        Add-Type -AssemblyName System.Web.Extensions -ErrorAction Stop
        $serialiseur = New-Object System.Web.Script.Serialization.JavaScriptSerializer
        $serialiseur.MaxJsonLength = [int]::MaxValue; $serialiseur.RecursionLimit = 1000
    } catch { }
    try {
        if ($serialiseur) { $null = $serialiseur.DeserializeObject($Texte) }
        else { $null = $Texte | ConvertFrom-Json -ErrorAction Stop }
        return $true
    } catch { return $false }
}

# Écrit la liste de flags complète dans « Local State », après une copie de sécurité du fichier.
function Write-FlagsNavigateur([string]$Cle, [scriptblock]$Calcul) {
    $i = $Script:NavFlagsInfos[$Cle]
    $chemin = [Environment]::ExpandEnvironmentVariables($i.Fichier)
    $utf8 = New-Object System.Text.UTF8Encoding($false)
    $texte = '{}'
    if (Test-Path -LiteralPath $chemin) { $texte = [IO.File]::ReadAllText($chemin, $utf8) }
    $pos = Get-PositionsFlags $texte
    $avant = @(Get-ListeFlags $texte $pos)
    $apres = @(& $Calcul $avant)
    $nouveau = Set-ListeFlags $texte $pos $apres
    $verif = @(Get-ListeFlags $nouveau (Get-PositionsFlags $nouveau))
    if (-not (Test-JsonValide $nouveau) -or (($verif -join '|') -ne ((@($apres) | Where-Object { $_ }) -join '|'))) {
        throw "le fichier des flags de $($i.Nom) n'a pas la forme attendue : rien n'a été modifié"
    }
    if (Test-Path -LiteralPath $chemin) { Copy-Item -LiteralPath $chemin -Destination ($chemin + '.avant-tweakium') -Force }
    else { $null = New-Item -ItemType Directory -Path (Split-Path -Parent $chemin) -Force }
    [IO.File]::WriteAllText($chemin, $nouveau, $utf8)
    return ,$avant
}

function Get-NomFlag([string]$Entree) { return ($Entree -split '@')[0] }

# Ajoute des flags ; garde dans $Donnees ce qu'il y avait avant pour ces mêmes flags (pour l'annulation).
function Set-FlagsNavigateur([string]$Cle, [string[]]$Flags, $Donnees) {
    $noms = @($Flags | ForEach-Object { Get-NomFlag $_ })
    $avant = Write-FlagsNavigateur $Cle { param($liste) @($liste | Where-Object { $noms -notcontains (Get-NomFlag $_) }) + @($Flags) }
    if ($Donnees) { $Donnees.Fichier = $Script:NavFlagsInfos[$Cle].Fichier; $Donnees.Avant = @($avant | Where-Object { $noms -contains (Get-NomFlag $_) }) }
    Write-Journal "  Flags de $($Script:NavFlagsInfos[$Cle].Nom) : $($Flags -join ', '). Rouvre le navigateur pour en profiter."
}

# Retire ces flags et remet les valeurs d'avant Tweakium.
function Restore-FlagsNavigateur([string]$Cle, [string[]]$Flags, $Donnees) {
    $noms = @($Flags | ForEach-Object { Get-NomFlag $_ })
    $remis = @()
    if ($Donnees -and $Donnees.Avant) { $remis = @($Donnees.Avant | Where-Object { $_ } | ForEach-Object { [string]$_ }) }
    $null = Write-FlagsNavigateur $Cle { param($liste) @($liste | Where-Object { $noms -notcontains (Get-NomFlag $_) }) + $remis }
    Write-Journal "  Flags de $($Script:NavFlagsInfos[$Cle].Nom) remis comme avant."
}

# Une ligne de flag : niveau Prudence, dans aucun profil ; navigateur fermé avant d'écrire.
function New-FlagNavigateur([string]$Id, [string]$Cle, [string[]]$Flags, [string]$N, [string]$L, [string]$P, [string]$R) {
    $t = New-ReglageNavigateur $Id $Script:NavFlagsInfos[$Cle].Nom 'A' $false $N $L $P $R @()
    $liste = "@('" + ($Flags -join "','") + "')"
    $t.Avant = [scriptblock]::Create("Confirm-NavigateurFerme '$Cle'")
    $t.Appliquer = [scriptblock]::Create("param(`$d) Set-FlagsNavigateur '$Cle' $liste `$d")
    $t.Annuler = [scriptblock]::Create("param(`$d) Restore-FlagsNavigateur '$Cle' $liste `$d")
    $t.Verifier = @( VerifFlags $Script:NavFlagsInfos[$Cle].Fichier $Flags )   # flags déjà activés dans le navigateur (//flags)
    $t
}

$NavFlagUnFlag = "Un flag est un réglage d'essai caché du navigateur (la page //flags) : il peut disparaître dans une future version, le navigateur l'ignore alors."
$NavFlagFerme = "Le navigateur doit être fermé : Tweakium te propose de le fermer s'il est ouvert."
$NavNomsFlags = @{ 'Chrome' = 'Chrome'; 'Brave' = 'Brave'; 'Edge' = 'Edge' }
$Script:CatalogueNavigateurs = @($Script:CatalogueNavigateurs) + @(
    foreach ($c in 'Chrome', 'Brave', 'Edge') {
        $nom = $NavNomsFlags[$c]
        New-FlagNavigateur "NAV_$($c)_FlagTelechargements" $c @('enable-parallel-downloading@1') `
            "Télécharger plus vite dans $nom (flag)" `
            "Active le flag « Parallel downloading » : un gros fichier arrive en plusieurs morceaux à la fois au lieu d'un seul, ce qui va souvent plus vite quand le site le permet. Il n'est pas activé d'office sur Windows. $NavFlagUnFlag" `
            "Pour toi si tu télécharges souvent de gros fichiers (jeux, ISO, vidéos)." `
            "Rien de visible. De rares sites limitent les connexions et peuvent couper le téléchargement : relance-le alors. $NavFlagFerme"
        New-FlagNavigateur "NAV_$($c)_FlagZeroCopy" $c @('enable-zero-copy@1') `
            "Copie directe des pages vers la carte graphique dans $nom (flag)" `
            "Active le flag « Zero-copy rasterizer » : les morceaux de page dessinés par le processeur vont directement dans la mémoire de la carte graphique, sans copie au passage. Sur un PC récent, la carte graphique dessine déjà presque tout elle-même et l'effet reste faible. $NavFlagUnFlag" `
            "Pour toi si ta carte graphique est ancienne ou si le défilement des pages saccade." `
            "Avec certains pilotes, des pages peuvent clignoter ou s'afficher mal : éteins alors l'interrupteur. $NavFlagFerme"
        New-FlagNavigateur "NAV_$($c)_FlagModeSombre" $c @('enable-force-dark@1') `
            "Mode sombre forcé sur tous les sites dans $nom (flag)" `
            "Active le flag « Auto Dark Mode for Web Contents » : les sites qui n'ont pas de thème sombre sont assombris automatiquement (fond foncé, texte clair). Ça n'accélère rien, mais ça repose les yeux le soir. $NavFlagUnFlag" `
            "Pour toi si les pages blanches t'éblouissent." `
            "Certaines images, logos ou graphiques prennent des couleurs bizarres. $NavFlagFerme"
    }
    New-ReglageNavigateur 'NAV_Firefox_SauvegardeSession' 'Firefox' 'S' $false `
        "Firefox écrit moins souvent sur le disque" `
        "Firefox enregistre tes onglets ouverts toutes les 15 secondes, pour pouvoir les rouvrir après un plantage. Ce réglage passe à 60 secondes : quatre fois moins d'écritures sur le disque (réglage avancé browser.sessionstore.interval de about:config, posé par la stratégie officielle de Firefox)." `
        "Pour toi si tu veux ménager ton SSD ou si Firefox écrit sans arrêt sur le disque." `
        "Après un plantage, les onglets ouverts dans la dernière minute peuvent ne pas revenir." `
        @( RegVal "$NavFirefox\Preferences\browser.sessionstore.interval" 'Value' 60000 )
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
# Gamer et Stream / Gaming partent de « Recommandé » : ils reçoivent aussi les lignes « pour tout le monde » des navigateurs
# (Recommandé et Minimal les prennent déjà par leur Preset).
$pourTousNav = @($Script:CatalogueNavigateurs | Where-Object { @($_.Presets) -contains 'Recommande' } | ForEach-Object { $_.Id })
foreach ($nomProfil in 'Gamer', 'Stream / Gaming') {
    if (-not $Script:Profils.Contains($nomProfil)) { continue }
    $pr = $Script:Profils[$nomProfil]
    $pr.Reglages = @(@($pr.Reglages) + $pourTousNav | Select-Object -Unique)
}

# Rubrique « Navigateurs », après les autres rubriques de réglages.
$Script:Themes['Navigateurs'] = @{
    Glyphe = 'E774'
    Intro = 'Chrome, Brave, Firefox et Edge plus légers : moins de mémoire en fond, sans télémétrie ni gadgets, plus quelques flags utiles. Un menu par navigateur installé : clique dessus pour le déplier. Redémarre le navigateur pour voir le changement.'
    Sections = [ordered]@{ 'Google Chrome' = 'E774'; 'Brave' = 'EA18'; 'Firefox' = 'E909'; 'Microsoft Edge' = 'E12B'; 'Tous les navigateurs' = 'E72E' }
    Repliable = $true   # un menu repliable par navigateur
}

$Script:Tweaks = @(@($Script:Tweaks) + @($Script:CatalogueNavigateurs))
