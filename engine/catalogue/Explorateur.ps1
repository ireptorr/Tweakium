# Page « Explorateur Windows » (04/12/2026) : tout ce qui touche à l'Explorateur de fichiers est rangé sur cette page
# (classement dans Themes.ps1). Ce fichier ajoute les réglages qui manquaient encore, repris des options de l'Explorateur
# (Options des dossiers, Paramètres) et des réglages classiques des tweakers (Winaero Tweaker et autres) : des valeurs de
# registre documentées, sauvegardées avant d'écrire et remises par l'interrupteur.
#
# Chargé en dernier (après Textes.ps1 et TextesCourts.ps1) : il ajoute lui-même ses textes, ses phrases courtes et son classement.

if (-not $Script:TextesClairs) { $Script:TextesClairs = @{} }
if (-not $Script:TextesCourts) { $Script:TextesCourts = @{} }
if (-not $Script:PhrasesSections) { $Script:PhrasesSections = @{} }

# Une phrase sous le titre de chaque catégorie de la page.
$Script:PhrasesSections['Explorateur Windows|Ce PC et ouverture'] = 'Où s''ouvre l''Explorateur, et ce que montre « Ce PC ».'
$Script:PhrasesSections['Explorateur Windows|Colonne de gauche'] = 'Ce qui s''affiche à gauche de l''Explorateur.'
$Script:PhrasesSections['Explorateur Windows|Affichage des fichiers'] = 'Extensions, fichiers cachés, icônes et cases à cocher.'
$Script:PhrasesSections['Explorateur Windows|Accueil et fichiers récents'] = 'Ce que l''Explorateur retient et te propose.'
$Script:PhrasesSections['Explorateur Windows|Copier, ouvrir, supprimer'] = 'Copies, clés USB, Corbeille et fichiers inconnus.'
$Script:PhrasesSections['Explorateur Windows|Menu clic droit'] = 'Ajouter ou retirer des entrées du clic droit.'

# Un réglage : N titre, L ce que c'est, P pour qui, R ce que tu perds, C la phrase courte sous le nom.
function Add-ReglageExplorateur([string]$Id, [string]$Section, [string]$Niveau, [string]$N, [string]$L, [string]$P, [string]$R, [string]$C, [hashtable]$Extra) {
    $Script:TextesClairs[$Id] = @{ N = $N; L = $L; P = $P; R = $R }
    $Script:TextesCourts[$Id] = @{ C = $C }
    $Script:ThemeParId[$Id] = 'Explorateur Windows|' + $Section
    $t = @{ Id = $Id; Categorie = 'Explorateur'; Niveau = $Niveau; Impact = 'Confort'; Nom = $N; Description = $L; Risque = $R; Presets = @() }
    foreach ($k in $Extra.Keys) { $t[$k] = $Extra[$k] }
    $Script:Tweaks += $t
}

$ExpAvance = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced'
$ExpCle = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer'
$ExpStrategie = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer'
# Menu « Nouveau » : entrées rarement utilisées (Image bitmap, Contact, Document RTF de l'ancien WordPad).
$Script:NouveauRetires = @('.bmp', '.contact', '.rtf')

# ----- Ce PC et ouverture ----------------------------------------------------------------------------------
Add-ReglageExplorateur 'EXP_CePCBureau' 'Ce PC et ouverture' 'S' `
    'Afficher « Ce PC » sur le Bureau' `
    'Remet l''icône « Ce PC » sur le Bureau : un double-clic et tu vois tous tes disques.' `
    'Ceux qui ouvrent souvent leurs disques depuis le Bureau.' `
    'Rien.' `
    'Tes disques à un double-clic du Bureau.' `
    @{ Registre = @( RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\HideDesktopIcons\NewStartPanel' '{20D04FE0-3AEA-1069-A2D8-08002B30309D}' 0 ); Explorateur = $true }

# ----- Colonne de gauche -----------------------------------------------------------------------------------
Add-ReglageExplorateur 'EXP_VoletLinux' 'Colonne de gauche' 'S' `
    'Masquer « Linux » dans l''Explorateur' `
    'Retire l''entrée « Linux » que WSL (Linux dans Windows) ajoute à la colonne de gauche de l''Explorateur. Sans WSL, ce réglage ne change rien.' `
    'Ceux qui ont installé WSL mais n''ouvrent pas ses fichiers depuis l''Explorateur.' `
    'Pour ouvrir tes fichiers Linux, tape \\wsl$ dans la barre d''adresse.' `
    'Retire l''entrée Linux (WSL) de la colonne de gauche.' `
    @{ Registre = @( RegVal 'HKCU:\Software\Classes\CLSID\{B2B4A4D1-2754-4140-A2EB-9A76D9D7CDC6}' 'System.IsPinnedToNameSpaceTree' 0 ); Explorateur = $true }

# ----- Affichage des fichiers ------------------------------------------------------------------------------
Add-ReglageExplorateur 'EXP_FichiersSysteme' 'Affichage des fichiers' 'A' `
    'Afficher les fichiers protégés de Windows' `
    'L''Explorateur montre aussi les fichiers système que Windows cache même quand les fichiers cachés sont affichés (desktop.ini, pagefile.sys…).' `
    'Ceux qui dépannent Windows ou cherchent un fichier système précis.' `
    'Des fichiers « desktop.ini » apparaissent sur le Bureau et dans les dossiers. En supprimer un par erreur peut abîmer Windows.' `
    'Pour dépanner : montre aussi les fichiers système.' `
    @{ Registre = @( RegVal $ExpAvance 'ShowSuperHidden' 1 ); Explorateur = $true }
Add-ReglageExplorateur 'EXP_CasesACocher' 'Affichage des fichiers' 'S' `
    'Cases à cocher pour choisir des fichiers' `
    'Une case apparaît sur chaque fichier quand tu passes la souris dessus : tu en choisis plusieurs sans tenir Ctrl.' `
    'Ceux qui ont un écran tactile, ou qui choisissent souvent plusieurs fichiers.' `
    'Rien.' `
    'Choisis plusieurs fichiers sans tenir Ctrl.' `
    @{ Registre = @( RegVal $ExpAvance 'AutoCheckSelect' 1 ); Explorateur = $true }
Add-ReglageExplorateur 'EXP_Compact' 'Affichage des fichiers' 'S' `
    'Affichage compact' `
    'L''Explorateur resserre les lignes et les icônes : plus de fichiers tiennent à l''écran, comme sur Windows 10.' `
    'Ceux qui utilisent une souris plutôt qu''un écran tactile.' `
    'Rien.' `
    'Plus de fichiers à l''écran, comme sur Windows 10.' `
    @{ Registre = @( RegVal $ExpAvance 'UseCompactMode' 1 ); Explorateur = $true }
Add-ReglageExplorateur 'EXP_IconesSeules' 'Affichage des fichiers' 'S' `
    'Icônes au lieu des miniatures' `
    'Les photos et vidéos s''affichent avec une icône au lieu d''un aperçu. Les dossiers pleins d''images s''ouvrent plus vite, surtout sur un disque dur ou un dossier réseau.' `
    'Ceux qui ont de gros dossiers de photos ou de vidéos sur un disque lent.' `
    'Tu ne vois plus l''aperçu des photos et des vidéos dans la liste.' `
    'Les dossiers pleins de photos s''ouvrent plus vite.' `
    @{ Registre = @( RegVal $ExpAvance 'IconsOnly' 1 ); Explorateur = $true }

# ----- Accueil et fichiers récents -------------------------------------------------------------------------
Add-ReglageExplorateur 'EXP_PasDeRecents' 'Accueil et fichiers récents' 'S' `
    'Ne plus montrer les fichiers récents' `
    '« Accueil » n''affiche plus les fichiers que tu as ouverts récemment. Pratique si quelqu''un d''autre utilise ton PC.' `
    'Ceux qui partagent leur PC ou ne se servent pas de cette liste.' `
    'Tu ne retrouves plus un fichier récent depuis « Accueil ».' `
    '« Accueil » ne montre plus ce que tu as ouvert.' `
    @{ Registre = @( RegVal $ExpCle 'ShowRecent' 0 ); Explorateur = $true }
Add-ReglageExplorateur 'EXP_PasDeFrequents' 'Accueil et fichiers récents' 'S' `
    'Ne plus ajouter les dossiers fréquents' `
    'L''Explorateur n''ajoute plus tout seul à « Accès rapide » les dossiers que tu ouvres souvent. Ceux que tu as épinglés restent.' `
    'Ceux qui préfèrent choisir eux-mêmes leurs dossiers épinglés.' `
    'Rien : tes dossiers épinglés restent.' `
    'Seuls les dossiers que tu épingles restent.' `
    @{ Registre = @( RegVal $ExpCle 'ShowFrequent' 0 ); Explorateur = $true }
Add-ReglageExplorateur 'EXP_PasDeCloud' 'Accueil et fichiers récents' 'S' `
    'Pas de fichiers Microsoft 365 dans « Accueil »' `
    '« Accueil » ne montre plus les fichiers de ton compte Microsoft (Office.com, OneDrive) à côté de ceux du PC.' `
    'Tout le monde, surtout sans abonnement Microsoft 365.' `
    'Rien.' `
    'Seulement les fichiers de ce PC dans « Accueil ».' `
    @{ Registre = @( RegVal $ExpCle 'ShowCloudFilesInQuickAccess' 0 ); Explorateur = $true }

# ----- Copier, ouvrir, supprimer ---------------------------------------------------------------------------
Add-ReglageExplorateur 'EXP_ProcessusSepare' 'Copier, ouvrir, supprimer' 'S' `
    'Les dossiers dans un processus à part' `
    'Les fenêtres de l''Explorateur tournent à part de la barre des tâches et du Bureau. Si un dossier plante, la barre des tâches reste debout.' `
    'Ceux dont l''Explorateur fige ou plante parfois.' `
    'Un peu plus de mémoire utilisée (quelques dizaines de Mo).' `
    'Un dossier qui plante n''emporte plus la barre des tâches.' `
    @{ Registre = @( RegVal $ExpAvance 'SeparateProcess' 1 ); Explorateur = $true }
Add-ReglageExplorateur 'EXP_RouvrirDossiers' 'Copier, ouvrir, supprimer' 'S' `
    'Rouvrir tes dossiers au démarrage' `
    'Les dossiers encore ouverts quand tu éteins le PC se rouvrent à la prochaine ouverture de session.' `
    'Ceux qui travaillent toujours dans les mêmes dossiers.' `
    'Rien.' `
    'Tu retrouves tes dossiers ouverts après un redémarrage.' `
    @{ Registre = @( RegVal $ExpAvance 'PersistBrowsers' 1 ); Explorateur = $true }
Add-ReglageExplorateur 'EXP_ConfirmerSuppression' 'Copier, ouvrir, supprimer' 'S' `
    'Demander avant de mettre à la Corbeille' `
    'Windows te demande de confirmer avant d''envoyer un fichier à la Corbeille, comme sur les anciens Windows.' `
    'Ceux qui suppriment parfois des fichiers par erreur (touche Suppr).' `
    'Une question de plus à chaque suppression.' `
    'Une question avant chaque suppression, contre les erreurs.' `
    @{ Registre = @( RegVal $ExpStrategie 'ConfirmFileDelete' 1 ); Explorateur = $true }
Add-ReglageExplorateur 'EXP_EspaceDisque' 'Copier, ouvrir, supprimer' 'A' `
    'Couper l''alerte « Espace disque insuffisant »' `
    'Windows ne t''avertit plus quand un disque est presque plein. Utile pour un disque de jeux rempli exprès, qui déclenche l''alerte sans arrêt.' `
    'Ceux qui ont un disque rempli exprès (jeux, sauvegardes).' `
    'Plus aucune alerte, même pour le disque de Windows : surveille toi-même sa place libre, sinon Windows ralentit et les mises à jour échouent.' `
    'Plus d''alerte pour un disque rempli exprès.' `
    @{ Registre = @( RegVal $ExpStrategie 'NoLowDiskSpaceChecks' 1 ); Explorateur = $true }
Add-ReglageExplorateur 'EXP_ExecutionAuto' 'Copier, ouvrir, supprimer' 'S' `
    'Couper l''exécution automatique (clés USB, CD)' `
    'Brancher une clé USB, un disque ou un CD n''ouvre plus de fenêtre « Que faire ? » et ne lance plus rien tout seul. Plus sûr contre les clés infectées.' `
    'Tout le monde.' `
    'Tu ouvres la clé toi-même dans l''Explorateur.' `
    'Une clé branchée ne lance plus rien toute seule.' `
    @{ Registre = @( RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\AutoplayHandlers' 'DisableAutoplay' 1 ) }
# Stratégie « Désactiver l'exécution automatique » (Configuration ordinateur), tous les lecteurs : 255 = 0xFF, chaque type de
# lecteur. Celle de l'ordinateur l'emporte sur celle de l'utilisateur. Idée reprise de Windows-11-Fix-Tweaks (kubaam, MIT).
Add-ReglageExplorateur 'EXP_AutoRunTousLecteurs' 'Copier, ouvrir, supprimer' 'S' `
    'Bloquer l''exécution automatique sur tous les lecteurs' `
    'La stratégie de Windows « Désactiver l''exécution automatique », pour tous les lecteurs (clés USB, disques, CD et DVD, lecteurs réseau) et tous les comptes du PC. Plus rien ne se lance seul quand tu branches ou insères quelque chose, et Paramètres ne peut plus la rallumer.' `
    'Tout le monde, surtout un PC partagé ou qui reçoit les clés USB d''autres personnes.' `
    'Tu ouvres toi-même chaque clé, disque ou CD dans l''Explorateur : le menu d''installation d''un CD de jeu ne s''ouvre plus tout seul.' `
    'Plus rien ne se lance seul, sur aucun lecteur ni aucun compte.' `
    @{ Registre = @( RegVal 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer' 'NoDriveTypeAutoRun' 255 ); Explorateur = $true; SourceReelle = 'Windows-11-Fix-Tweaks' }

# ----- Menu clic droit -------------------------------------------------------------------------------------
Add-ReglageExplorateur 'EXP_NouveauAllege' 'Menu clic droit' 'S' `
    'Menu « Nouveau » sans Image bitmap ni Contact' `
    'Retire du menu « Nouveau » (clic droit > Nouveau) les entrées rarement utilisées : Image bitmap, Contact et Document RTF. Dossier, raccourci, document texte et fichiers Office restent.' `
    'Ceux qui veulent un menu « Nouveau » plus court.' `
    'Rien : tu crées toujours ces fichiers depuis Paint ou leur appli.' `
    'Moins d''entrées inutiles dans clic droit > Nouveau.' `
    @{
        Verifier = @( foreach ($ext in $Script:NouveauRetires) { VerifCle "HKLM:\SOFTWARE\Classes\$ext\ShellNew" $false } )
        Appliquer = {
            param($d)
            # Clé « ShellNew » renommée (pas supprimée) : l'entrée disparaît du menu, et l'annulation la remet telle quelle.
            $d.Renommees = @()
            foreach ($ext in $Script:NouveauRetires) {
                $cle = "HKLM:\SOFTWARE\Classes\$ext\ShellNew"
                if (-not (Test-Path -LiteralPath $cle)) { continue }
                try { Rename-Item -LiteralPath $cle -NewName 'ShellNew-Tweakium' -ErrorAction Stop; $d.Renommees += $ext; Write-Journal "  Retiré du menu Nouveau : $ext" }
                catch { Write-Journal "  $ext : $($_.Exception.Message)" 'Attention' }
            }
            Remove-Item -LiteralPath 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Discardable\PostSetup\ShellNew' -Recurse -Force -ErrorAction SilentlyContinue
        }
        Annuler = {
            param($d)
            foreach ($ext in @($d.Renommees)) {
                if (-not $ext) { continue }
                $cle = "HKLM:\SOFTWARE\Classes\$ext\ShellNew-Tweakium"
                if (-not (Test-Path -LiteralPath $cle) -or (Test-Path -LiteralPath "HKLM:\SOFTWARE\Classes\$ext\ShellNew")) { continue }
                try { Rename-Item -LiteralPath $cle -NewName 'ShellNew' -ErrorAction Stop } catch { Write-Journal "  $ext : $($_.Exception.Message)" 'Attention' }
            }
            Remove-Item -LiteralPath 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Discardable\PostSetup\ShellNew' -Recurse -Force -ErrorAction SilentlyContinue
        }
        Explorateur = $true
    }

# La stratégie coupe déjà l'exécution automatique partout : le réglage de Paramètres n'y change plus rien.
$Script:Inutiles['EXP_ExecutionAuto'] = @{ Si = @('EXP_AutoRunTousLecteurs'); Note = 'Peu utile : l''exécution automatique est déjà bloquée sur tous les lecteurs.' }

# Réglages qui ne retirent quelque chose que d'« Accueil » : peu utiles quand « Accueil » est masqué.
# (Les listes de raccourcis et le menu Démarrer dépendent d'un autre réglage, qui n'est pas ici.)
foreach ($id in 'EXP_PasDeRecents', 'EXP_PasDeFrequents', 'EXP_PasDeCloud') {
    $Script:Inutiles[$id] = @{ Si = @('WA_MasquerAccueil', 'WU_WPFTweaksRemoveHomeAndGallery'); Note = 'Peu utile : « Accueil » est masqué, ce qu''il montrait ne se voit déjà plus.' }
}
