# Catégorie « Effets visuels » de la page Interface (05/12/2026) : les 17 cases de Windows (Système > Paramètres avancés >
# Performances > Effets visuels), chacune avec son interrupteur, et ce qui touchait déjà aux effets ailleurs dans Tweakium.
#
# Une case = une ligne. L'interrupteur allumé coupe l'effet (comme décocher la case), sauf « Garder l'aperçu des fenêtres
# réduites » qui allume une case que Windows laisse décochée. Les miniatures (Explorateur) et le lissage des polices ont leur
# ligne, mais ne font jamais partie de « Tout couper » ni des profils : sans eux Windows devient pénible à utiliser.
#
# Comment c'est appliqué : comme la fenêtre de Windows, tout de suite et sans fermer la session.
# - 8 cases sont des bits de UserPreferencesMask : Windows les écrit lui-même par SystemParametersInfo (app\EffetsNatifs.cs).
#   L'état d'avant est gardé et remis par l'interrupteur ; « Déjà fait » est lu bit par bit (VerifOctet).
# - 8 cases sont des valeurs du registre (sauvegardées et remises comme les autres réglages), reprises aussitôt par Windows.
#
# Chargé en dernier (après Explorateur.ps1) : il ajoute lui-même ses textes, ses phrases courtes et son classement.
# Le réglage « Couper les effets visuels de Windows » (WinUtil, avec celui de CAPET) est éclaté en ces lignes ($Script:Eclates).

if (-not $Script:TextesClairs) { $Script:TextesClairs = @{} }
if (-not $Script:TextesCourts) { $Script:TextesCourts = @{} }
if (-not $Script:PhrasesSections) { $Script:PhrasesSections = @{} }

# Nouvelle catégorie, juste sous « Fenêtres et notifications ».
$secInterface = $Script:Themes['Interface'].Sections
if (-not $secInterface.Contains('Effets visuels')) { $secInterface['Effets visuels'] = 'E706' }
$Script:PhrasesSections['Interface|Effets visuels'] = 'Animations, ombres et transparence : les cases de Windows, une par interrupteur.'

$EvBureau = 'HKCU:\Control Panel\Desktop'
$EvAvance = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced'
$EvDwm = 'HKCU:\Software\Microsoft\Windows\DWM'
$Script:CleBureauEffets = $EvBureau

# ----- Application immédiate --------------------------------------------------------------------------------
# Fonctions de l'appli (app\EffetsNatifs.cs). Moteur lancé sans l'appli : $null, l'effet change à la prochaine ouverture de session.
function Get-NatifEffets { return ('Tweakium.EffetsNatifs' -as [type]) }

# Windows passe en « Paramètres personnalisés » dès qu'une case change, comme quand on coche une case dans sa fenêtre.
function Set-EffetsPersonnalises {
    $cle = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects'
    try {
        if (-not (Test-Path -LiteralPath $cle)) { New-Item -Path $cle -Force | Out-Null }
        Set-ItemProperty -LiteralPath $cle -Name VisualFXSetting -Value 3 -Type DWord
    } catch { }
}

# Bit de UserPreferencesMask : 1 = effet actif, 0 = coupé, -1 = illisible.
function Get-EffetMasque([int]$Lire, [int]$Octet, [int]$Masque) {
    $n = Get-NatifEffets
    if ($n) { $v = $n::Lire($Lire); if ($v -ge 0) { return $v } }
    $m = (Get-ItemProperty -LiteralPath $Script:CleBureauEffets -Name UserPreferencesMask -ErrorAction SilentlyContinue).UserPreferencesMask
    if ($m -and $m.Length -gt $Octet) { return [int](($m[$Octet] -band $Masque) -ne 0) }
    return -1
}

function Set-EffetMasque([int]$Mettre, [int]$Octet, [int]$Masque, [bool]$Actif) {
    if ($Script:Simulation) { return }
    Set-EffetsPersonnalises
    $n = Get-NatifEffets
    if ($n -and $n::Mettre($Mettre, $Actif)) { return }
    # Sans l'appli : le bit est écrit dans le registre, Windows le prend à la prochaine ouverture de session.
    $m = (Get-ItemProperty -LiteralPath $Script:CleBureauEffets -Name UserPreferencesMask -ErrorAction SilentlyContinue).UserPreferencesMask
    if (-not $m -or $m.Length -le $Octet) { throw 'UserPreferencesMask illisible.' }
    $m = [byte[]]@($m)
    if ($Actif) { $m[$Octet] = [byte]($m[$Octet] -bor $Masque) } else { $m[$Octet] = [byte]($m[$Octet] -band (0xFF -bxor $Masque)) }
    Set-ItemProperty -LiteralPath $Script:CleBureauEffets -Name UserPreferencesMask -Type Binary -Value $m
    Write-Journal '  Pris en compte à la prochaine ouverture de session.'
}

# Valeurs du registre déjà écrites (ou remises) : Windows les reprend tout de suite.
function Update-EffetsVisuels {
    if ($Script:Simulation) { return }
    Set-EffetsPersonnalises
    $n = Get-NatifEffets
    if (-not $n) { Write-Journal '  Pris en compte à la prochaine ouverture de session.'; return }
    $b = Get-ItemProperty -LiteralPath $Script:CleBureauEffets -ErrorAction SilentlyContinue
    $w = Get-ItemProperty -LiteralPath ($Script:CleBureauEffets + '\WindowMetrics') -ErrorAction SilentlyContinue
    $n::Appliquer([string]$b.DragFullWindows, [string]$b.FontSmoothing, [string]$w.MinAnimate)
}

# ----- Un réglage par case ----------------------------------------------------------------------------------
# N titre, L ce que c'est, P pour qui, R ce que tu perds, C la phrase courte sous le nom.
# Perf : fait partie de « Tout couper » (comme « Ajuster afin d'obtenir les meilleures performances ») et du profil Minimal.
function Add-EffetVisuel([string]$Id, [string]$Niveau, [bool]$Perf, [string]$N, [string]$L, [string]$P, [string]$R, [string]$C, [hashtable]$Extra) {
    $Script:TextesClairs[$Id] = @{ N = $N; L = $L; P = $P; R = $R }
    $Script:TextesCourts[$Id] = @{ C = $C }
    $Script:ThemeParId[$Id] = 'Interface|Effets visuels'
    $t = @{ Id = $Id; Categorie = 'Effets visuels'; Niveau = $Niveau; Impact = 'Confort'; Nom = $N; Description = $L; Risque = $R; Presets = @(); Performances = $Perf }
    foreach ($k in $Extra.Keys) { $t[$k] = $Extra[$k] }
    $Script:Tweaks += $t
}

# Case rangée dans UserPreferencesMask : SPI_GET… ($Lire), SPI_SET… ($Lire + 1), octet et bit du masque.
function Get-ExtraMasque([int]$Lire, [int]$Octet, [int]$Masque) {
    return @{
        Verifier = @( VerifOctet $Script:CleBureauEffets 'UserPreferencesMask' $Octet $Masque 0 )
        Appliquer = [scriptblock]::Create("param(`$d) `$d.Avant = Get-EffetMasque $Lire $Octet $Masque; Set-EffetMasque $($Lire + 1) $Octet $Masque `$false")
        # Remis comme avant : l'effet revient s'il était actif (ou si on ne le savait pas).
        Annuler = [scriptblock]::Create("param(`$d) if (`$null -eq `$d.Avant -or [int]`$d.Avant -ne 0) { Set-EffetMasque $($Lire + 1) $Octet $Masque `$true }")
        # Déjà coupé sans Tweakium (fenêtre de Windows, autre outil) : l'interrupteur éteint rallume l'effet, comme Windows de base.
        DefautScript = $true
        ApresDefaut = [scriptblock]::Create("Set-EffetMasque $($Lire + 1) $Octet $Masque `$true")
    }
}

# Case rangée dans une valeur du registre : $Valeur coupe l'effet, $Base est celle de Windows (remise par l'interrupteur éteint).
function Get-ExtraValeur([string]$Chemin, [string]$Nom, $Valeur, $Base, [string]$Type = 'DWord') {
    return @{
        Registre = @( RegVal $Chemin $Nom $Valeur $Type )
        Defaut = @( RegVal $Chemin $Nom $Base $Type )
        Appliquer = { param($d) Update-EffetsVisuels }
        Annuler = { param($d) Update-EffetsVisuels }
        ApresDefaut = { Update-EffetsVisuels }
    }
}

Add-EffetVisuel 'EV_Peek' 'S' $true `
    'Couper Peek' `
    'Survoler une miniature de la barre des tâches n''affiche plus la fenêtre en grand, avec tout le reste devenu transparent.' `
    'Ceux que cet aperçu gêne quand la souris passe sur la barre des tâches.' `
    'L''aperçu en grand au survol. Les miniatures restent.' `
    'Plus d''aperçu en grand au survol de la barre des tâches.' `
    (Get-ExtraValeur $EvDwm 'EnableAeroPeek' 0 1)
Add-EffetVisuel 'EV_OmbrePointeur' 'S' $true `
    'Couper l''ombre sous le pointeur' `
    'Le pointeur de la souris n''a plus sa petite ombre.' `
    'Ceux qui préfèrent un pointeur net.' `
    'L''ombre du pointeur, rien d''autre.' `
    'Pointeur de la souris sans ombre.' `
    (Get-ExtraMasque 0x101A 1 0x20)
Add-EffetVisuel 'EV_ContenuDeplacement' 'S' $true `
    'Déplacer les fenêtres en contour seul' `
    'Quand tu déplaces ou redimensionnes une fenêtre, seul son contour suit la souris ; son contenu se redessine une fois lâchée.' `
    'Les PC très modestes, le Bureau à distance et les machines virtuelles.' `
    'Tu ne vois plus le contenu de la fenêtre pendant que tu la bouges.' `
    'Seul le contour suit la souris quand tu bouges une fenêtre.' `
    (Get-ExtraValeur $EvBureau 'DragFullWindows' '0' '1' 'String')
Add-EffetVisuel 'EV_SelectionTranslucide' 'S' $true `
    'Rectangle de sélection sans transparence' `
    'Le rectangle que tu traces à la souris pour sélectionner des fichiers devient un simple pointillé, au lieu d''un cadre bleu transparent.' `
    'Ceux qui préfèrent un affichage sobre.' `
    'Le cadre bleu transparent. La sélection marche pareil.' `
    'Un simple pointillé quand tu sélectionnes à la souris.' `
    (Get-ExtraValeur $EvAvance 'ListviewAlphaSelect' 0 1)
Add-EffetVisuel 'EV_ListesDeroulantes' 'S' $true `
    'Couper le glissement des listes déroulantes' `
    'Les listes déroulantes (une case avec une petite flèche) s''ouvrent d''un coup au lieu de glisser.' `
    'Ceux qui veulent des listes qui répondent tout de suite.' `
    'Le petit glissement à l''ouverture.' `
    'Les listes déroulantes s''ouvrent d''un coup.' `
    (Get-ExtraMasque 0x1004 0 0x04)
Add-EffetVisuel 'EV_OmbreFenetres' 'S' $true `
    'Couper l''ombre sous les fenêtres' `
    'Les fenêtres n''ont plus d''ombre autour d''elles. Quand elles se chevauchent, on distingue moins bien celle de devant.' `
    'Ceux qui préfèrent un affichage plat.' `
    'L''ombre qui détache chaque fenêtre de celles de derrière.' `
    'Fenêtres sans ombre autour.' `
    (Get-ExtraMasque 0x1024 2 0x04)
Add-EffetVisuel 'EV_AnimBarre' 'S' $true `
    'Couper les animations de la barre des tâches' `
    'Les icônes et les miniatures de la barre des tâches apparaissent sans animation.' `
    'Ceux qui veulent une barre des tâches qui répond tout de suite.' `
    'Les petites animations de la barre.' `
    'Barre des tâches sans animations.' `
    (Get-ExtraValeur $EvAvance 'TaskbarAnimations' 0 1)
Add-EffetVisuel 'EV_AnimControles' 'S' $true `
    'Couper les animations dans les fenêtres' `
    'Les boutons, les barres de défilement et les autres éléments des fenêtres changent d''état sans fondu ni animation.' `
    'Ceux qui veulent un affichage qui répond tout de suite.' `
    'Les petites transitions des boutons et des listes.' `
    'Boutons et listes sans transitions.' `
    (Get-ExtraMasque 0x1042 4 0x02)
Add-EffetVisuel 'EV_AnimFenetres' 'S' $true `
    'Couper l''animation des fenêtres (réduire, agrandir)' `
    'Réduire, agrandir ou ouvrir une fenêtre se fait d''un coup, sans animation. C''est l''effet le plus visible : tout paraît plus rapide.' `
    'Ceux qui veulent un Windows qui répond tout de suite.' `
    'L''animation qui montre où part la fenêtre réduite.' `
    'Réduire et agrandir les fenêtres d''un coup.' `
    (Get-ExtraValeur ($EvBureau + '\WindowMetrics') 'MinAnimate' '0' '1' 'String')
Add-EffetVisuel 'EV_GarderMiniatures' 'S' $false `
    'Garder l''aperçu des fenêtres réduites' `
    'Windows garde en mémoire la dernière image de chaque fenêtre réduite : sa miniature dans la barre des tâches s''affiche aussitôt. C''est la seule case de cette liste que l''interrupteur coche au lieu de la décocher.' `
    'Ceux qui réduisent beaucoup de fenêtres et les reconnaissent à leur miniature.' `
    'Un peu de mémoire pour ces images, et la miniature montre la fenêtre telle qu''elle était au moment de la réduire.' `
    'Les fenêtres réduites gardent leur image dans la barre des tâches.' `
    (Get-ExtraValeur $EvDwm 'AlwaysHibernateThumbnails' 1 0)
Add-EffetVisuel 'EV_DefilementListes' 'S' $true `
    'Couper le défilement doux des listes' `
    'Les listes des fenêtres classiques défilent d''un cran à la fois, sans glisser.' `
    'Ceux qui veulent un défilement qui répond tout de suite.' `
    'Le défilement en douceur dans ces listes.' `
    'Les listes défilent sans glisser.' `
    (Get-ExtraMasque 0x1006 0 0x08)
Add-EffetVisuel 'EV_FonduClic' 'S' $true `
    'Couper le fondu après un clic dans un menu' `
    'Le choix que tu cliques dans un menu disparaît d''un coup au lieu de s''effacer doucement.' `
    'Ceux qui veulent des menus qui répondent tout de suite.' `
    'Le petit fondu à la fermeture du menu.' `
    'Les menus se ferment d''un coup après un clic.' `
    (Get-ExtraMasque 0x1014 1 0x04)
Add-EffetVisuel 'EV_AnimInfobulles' 'S' $true `
    'Couper le fondu des infobulles' `
    'Les infobulles (le petit texte qui apparaît quand la souris s''arrête sur un bouton) s''affichent d''un coup.' `
    'Ceux qui préfèrent un affichage sans effets.' `
    'Le fondu à l''apparition des infobulles.' `
    'Les infobulles s''affichent d''un coup.' `
    (Get-ExtraMasque 0x1016 1 0x08)
Add-EffetVisuel 'EV_AnimMenus' 'S' $true `
    'Couper le fondu des menus' `
    'Les menus (clic droit, menus des fenêtres classiques) s''ouvrent d''un coup au lieu d''apparaître en fondu ou en glissant.' `
    'Ceux qui veulent des menus qui répondent tout de suite.' `
    'L''effet d''ouverture des menus.' `
    'Les menus s''ouvrent d''un coup.' `
    (Get-ExtraMasque 0x1002 0 0x02)
Add-EffetVisuel 'EV_LissagePolices' 'A' $false `
    'Couper le lissage des polices' `
    'Le texte de Windows s''affiche sans lissage : les lettres ont des bords en escalier. Sur un PC actuel, ça n''accélère rien de visible.' `
    'Presque personne : seulement ceux qui aiment les lettres en pixels nets.' `
    'Le texte devient pixelisé et plus fatigant à lire, partout dans Windows.' `
    'Lettres en escalier, partout dans Windows.' `
    (Get-ExtraValeur $EvBureau 'FontSmoothing' '0' '2' 'String')
Add-EffetVisuel 'EV_OmbreIcones' 'S' $true `
    'Couper l''ombre des noms d''icônes du Bureau' `
    'Le nom des icônes du Bureau s''affiche sans ombre. Sur un fond d''écran clair, il devient difficile à lire.' `
    'Ceux qui ont un fond d''écran uni et foncé.' `
    'L''ombre qui garde le nom lisible sur n''importe quel fond d''écran.' `
    'Noms des icônes du Bureau sans ombre.' `
    (Get-ExtraValeur $EvAvance 'ListviewShadow' 0 1)

# ----- Regroupement ----------------------------------------------------------------------------------------
# Les lignes qui touchaient déjà aux effets rejoignent la catégorie : la 17e case (miniatures), la transparence, le ralenti.
$Script:ThemeParId['EXP_IconesSeules'] = 'Interface|Effets visuels'
$Script:ThemeParId['CAP_TIW_Transparence'] = 'Interface|Effets visuels'
$Script:ThemeParId['WA_AnimLentes'] = 'Interface|Effets visuels'
# « Couper les effets visuels de Windows » (WinUtil, avec celui de CAPET et de Win11Debloat) faisait toutes ces cases d'un coup :
# masqué, ses sources passent aux lignes qui font chacune une case ; les profils qui le citaient prennent ces lignes.
$Script:Eclates['WU_WPFTweaksDisplay'] = @($Script:Tweaks | Where-Object { $_ -is [hashtable] -and $_.Performances } | ForEach-Object { [string]$_.Id })
# Réglages de goût : jamais allumés par « Activer les réglages sans risque ».
$Script:AuChoix += 'EV_*'
# Dessin « sans / avec » dans Détails.
Set-Apercu 'EV_OmbreFenetres' @{ Type = 'Fenetre'; Avant = @{ Sombre = $true; Ombre = $true }; Apres = @{ Sombre = $true }; Note = 'L''ombre autour de la fenêtre disparaît.' }
# Animation des fenêtres coupée : plus rien à ralentir avec Maj.
$Script:Inutiles['WA_AnimLentes'] = @{ Si = @('EV_AnimFenetres'); Note = 'Peu utile : l''animation des fenêtres est coupée.' }
