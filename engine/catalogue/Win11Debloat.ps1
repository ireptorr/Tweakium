# Win11Debloat (Raphire, MIT) : ce qui manquait encore à Tweakium, réécrit ici en natif, avec sauvegarde et annulation.
# Repris de github.com/Raphire/Win11Debloat : Config/Features.json et Regfiles (réglages), Apps.json (applis),
# Scripts/Features/Telemetry-ScheduledTasks.ps1 (tâches) et Assets/Start/start2.bin (menu Démarrer vide). Vérifié le 03/12/2026.
#
# Chargé après Navigateurs.ps1. Une seule ligne par chose dans toute l'appli :
#  - les réglages nouveaux ont leur ligne (source « Win11Debloat » pour la page Crédits) ;
#  - quand une ligne existante fait presque la même chose, elle reçoit les valeurs en plus (Fusions) ;
#  - quand une ligne existante fait déjà exactement la même chose, elle est seulement créditée (Doublons).
# Les réglages de navigateur de Win11Debloat (Edge, Chrome, Brave) sont déjà dans la rubrique Navigateurs.
# Pas repris : les réglages propres à Windows 10, les variantes d'un réglage déjà présent (autre dossier d'ouverture de
# l'explorateur, autre mode de recherche…), et le remplacement du menu Démarrer par un modèle fourni par l'utilisateur.

if (-not $Script:TextesClairs) { $Script:TextesClairs = @{} }
$Script:CatalogueWin11Debloat = @()

$W11Adv     = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced'
$W11CDM     = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager'
$W11AIu     = 'HKCU:\Software\Policies\Microsoft\Windows\WindowsAI'
$W11AIm     = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsAI'
$W11CePC    = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\MyComputer\NameSpace'

# Une ligne = un réglage. Textes : N titre, L ce que c'est, P pour qui, R ce que tu perds.
# « Pour tout le monde » (rien à perdre) = profils Recommandé et Minimal ; les autres ne sont dans aucun profil.
function New-ReglageW11D([string]$Id, [string]$Classement, [string]$Niveau, [bool]$PourTous, [string]$N, [string]$L, [string]$P, [string]$R, [hashtable]$Extra = @{}) {
    $Script:TextesClairs[$Id] = @{ N = $N; L = $L; P = $P; R = $R }
    $Script:ThemeParId[$Id] = $Classement
    $t = @{
        Id = $Id; Categorie = ($Classement -split '\|')[-1]; Niveau = $Niveau; Impact = 'Réglage'
        Nom = $N; Description = $L; Risque = $R
        Presets = $(if ($PourTous) { @('Recommande', 'Agressif') } else { @() })
    }
    foreach ($k in $Extra.Keys) { $t[$k] = $Extra[$k] }
    $Script:CatalogueWin11Debloat += $t
}

# Lot d'applis à supprimer : motifs séparés par des virgules (« * » = n'importe quel texte).
function New-LotApplisW11D([string]$Id, [string]$Niveau, [string]$N, [string]$L, [string]$P, [string]$R, [string[]]$Motifs) {
    New-ReglageW11D $Id 'Applis Windows|Supprimer des applis' $Niveau $false $N $L $P $R @{ Appx = ($Motifs -join ','); Irreversible = $true }
}

# Ligne masquée : ne sert qu'à compléter (Fusions) ou à créditer (Doublons) une ligne existante.
function New-ComplementW11D([string]$Id, [string]$Nom, [hashtable]$Extra = @{}) {
    $t = @{ Id = $Id; Categorie = 'Complément'; Niveau = 'S'; Impact = 'Réglage'; Nom = $Nom; Description = $Nom; Risque = ''; Presets = @() }
    foreach ($k in $Extra.Keys) { $t[$k] = $Extra[$k] }
    $Script:CatalogueWin11Debloat += $t
}

# Tâches planifiées de télémétrie (chemin, nom).
$Script:TachesTelemetrieW11D = @(
    @('\Microsoft\Windows\Application Experience\', 'Microsoft Compatibility Appraiser')
    @('\Microsoft\Windows\Application Experience\', 'Microsoft Compatibility Appraiser Exp')
    @('\Microsoft\Windows\Application Experience\', 'ProgramDataUpdater')
    @('\Microsoft\Windows\Application Experience\', 'StartupAppTask')
    @('\Microsoft\Windows\Customer Experience Improvement Program\', 'Consolidator')
    @('\Microsoft\Windows\Customer Experience Improvement Program\', 'UsbCeip')
    @('\Microsoft\Windows\DiskDiagnostic\', 'Microsoft-Windows-DiskDiagnosticDataCollector')
    @('\Microsoft\Windows\Autochk\', 'Proxy')
)

# Modèle de menu Démarrer sans aucune appli épinglée (start2.bin, 972 octets, SHA-256 2378a237…ee65).
$Script:Start2VideW11D = '4nrhSwH8TRucAIEL3m5RhU5aX0cAW7FJilySr5CE+V6aoBj7A+HZAaADAABc9u55LN8F4borYyXEGl8Q5+RZ+qERszeqUhhZXDvcjTF6rgdprauITLqPgMVMbSZbRsLN/O5uMjSLEr6nWYIwsMJkZMnZyZrhR3PugUhUKOYDqwySCY6/CPkL/Ooz/5j2R2hwWRGqc7ZsJxDFM1DWofjUiGjDUny+Y8UjowknQVaPYao0PC4bygKEbeZqCqRvSgPalSc53OFqCh2FHydzl09fChaos385QvF40EDEgSO8U9/dntAeNULwuuZBi7BkWSIOmWN1l4e+TZbtSJXwn+EINAJhRHyCSNeku21dsw+cMoLorMKnRmhJMLvE+CCdgNKIaPo/Krizva1+bMsI8bSkV/CxaCTLXodb/NuBYCsIHY1sTvbwSBRNMPvccw43RJCUKZRkBLkCVfW24ANbLfHXofHDMLxxFNUpBPSgzGHnueHknECcf6J4HCFBqzvSH1TjQ3S6J8tq2yaQ+jFNkxGRMushdXNNiTNjDFYMJNvgRL2lu63NPE+Cxy+IKC1NdKLweFdOGZr2mvKAw7t/fxmCTieUgLkegDomZbHL6anjy4SkjSCnfTBUNtxc0X3VJiha4wq/ArRrTtVnzcUcX+CI4BNTicx+X2eXugI+EHKjgaQS7fXHqQGEUMUeHMCXlgWUZ5kE3LFTjVifyVIGqYNDuqt7T9l7DWByiuRariySa7tiN1gA2ALKYlRsjsQL7xpxHnT1hi/9b+UuyC46cYQaDUcKDc4BGReJP2gDIyZfudLpgUPc7YfH9doiMcWimSylbKFtsI3Mfo0HONxet5XjzjDoziduYk2dFoFfz19uaRcOHtASKzaGdtk6RC+Tm4BbU/7PlbvHEKJZ720AxOQkzU9U8RWAHHsPUVfWzYoQc2dN8OQ/JlUAqe8+PI05ST4m3LoUpBKB+oU0H84aet5etGpIi4CthvazGencFObWJWNRzxk9BXIX2YoAdXB8b7JFwlxVdhgzZK0zkkrzSSmX9iJcNoi6Tp+RtnljzLTAv6xh8gwytIW5F2e5sVh7aiqo4sji0aE+ToqyNPV7eE9Idi2ZNeEbnJ9LX127uOl5jB280hs0caXLUrYiR15+Y31wtlD8JVeTDxDDac6v+e3C4VX+28mg9bYQ7NGYXZc7yZANC/nWTn+/hkTZUvR0gi+PUz4o/DSdKzbvVCAlqdjArcKkWW4r/WKUSLskoOKRPxdNLPVBl2S6blje4LvBzulpeHWubXWfCW4ILuOI'
$Script:DossierStartW11D = Join-Path $env:LOCALAPPDATA 'Packages\Microsoft.Windows.StartMenuExperienceHost_cw5n1h2txyewy\LocalState'

# =====================================================================================================
# Confidentialité
# =====================================================================================================
New-ReglageW11D 'W11D_TachesTelemetrie' 'Confidentialité|Télémétrie et diagnostic' 'S' $true `
    "Couper les tâches de télémétrie qui tournent en fond" `
    "Windows lance en cachette des tâches planifiées qui analysent tes programmes, ton disque et ton usage, puis envoient le résultat à Microsoft. La plus lourde (CompatTelRunner.exe) peut occuper le processeur et le disque plusieurs minutes. Ce réglage coupe ces 8 tâches." `
    "Pour tout le monde, surtout sur un PC de jeu." `
    "Rien d'utile. Windows ne vérifie plus à l'avance si tes programmes passeront à sa prochaine grande version." `
    @{
        Verifier = @( foreach ($x in $Script:TachesTelemetrieW11D) { VerifTache ($x[0] + $x[1]) $false } )
        Appliquer = {
            param($d)
            $d.Coupees = @()
            foreach ($x in $Script:TachesTelemetrieW11D) {
                $tache = Get-ScheduledTask -TaskPath $x[0] -TaskName $x[1] -ErrorAction SilentlyContinue
                if (-not $tache -or $tache.State -eq 'Disabled') { continue }
                try { Disable-ScheduledTask -InputObject $tache -ErrorAction Stop | Out-Null; $d.Coupees += ($x[0] + $x[1]); Write-Journal "  Tâche coupée : $($x[1])" }
                catch { Write-Journal "  Tâche $($x[1]) : $($_.Exception.Message)" 'Attention' }
            }
        }
        Annuler = {
            param($d)
            foreach ($c in @($d.Coupees)) {
                if (-not $c) { continue }
                $i = $c.LastIndexOf('\')
                try { Enable-ScheduledTask -TaskPath $c.Substring(0, $i + 1) -TaskName $c.Substring($i + 1) -ErrorAction Stop | Out-Null }
                catch { Write-Journal "  Tâche $c : $($_.Exception.Message)" 'Attention' }
            }
        }
    }

New-ReglageW11D 'W11D_LocaliserAppareil' 'Confidentialité|Télémétrie et diagnostic' 'S' $false `
    "Couper « Localiser mon appareil »" `
    "« Localiser mon appareil » enregistre régulièrement la position du PC sur ton compte Microsoft, pour le retrouver en cas de perte ou de vol. Ce réglage coupe la fonction et ces envois de position." `
    "Les PC fixes, qui ne quittent pas la maison." `
    "Tu ne peux plus retrouver ni verrouiller ce PC à distance depuis ton compte Microsoft. Utile surtout sur un portable." `
    @{ Registre = @( RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\FindMyDevice' 'AllowFindMyDevice' 0 ) }

New-ReglageW11D 'W11D_PubsParametres' 'Confidentialité|Pubs et suggestions' 'S' $true `
    "Pas de pubs pour les abonnements Microsoft dans Paramètres" `
    "La page d'accueil des Paramètres affiche des encarts qui poussent les abonnements de Microsoft (Microsoft 365, Game Pass, stockage OneDrive) et l'état de ton compte. Ce réglage les retire." `
    "Pour tout le monde." `
    "Rien. Tes abonnements restent gérables sur le site de ton compte Microsoft." `
    @{ Registre = @( RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\CloudContent' 'DisableConsumerAccountStateContent' 1 ) }

# ----- Copilot et IA (nouvelle section de Confidentialité) -----
New-ReglageW11D 'W11D_Copilot' 'Confidentialité|Copilot et IA' 'S' $false `
    "Couper Copilot dans Windows" `
    "Copilot est l'assistant d'IA (intelligence artificielle) de Microsoft. Ce réglage retire son bouton et l'appli Copilot épinglée de la barre des tâches, ses suggestions, « Demander à Copilot » dans le clic droit, et active la règle officielle de Windows qui le coupe. L'appli Copilot elle-même se supprime à part, dans Applis Windows." `
    "Pour toi si tu n'utilises pas Copilot." `
    "Plus de Copilot dans Windows. Il reste utilisable sur son site." `
    @{
        Registre = @(
            $(RegVal $W11Adv 'ShowCopilotButton' 0) | ForEach-Object { $_.Tolerant = $true; $_ }
            RegVal 'HKCU:\Software\Policies\Microsoft\Windows\WindowsCopilot' 'TurnOffWindowsCopilot' 1
            RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsCopilot' 'TurnOffWindowsCopilot' 1
            # Ajouts de Win11Debloat (PR #924, 09/12/2026) : appli Copilot épinglée, « compagnon » de la barre des tâches,
            # suggestions de Copilot, et « Demander à Copilot » dans le clic droit.
            $(RegVal $W11Adv 'CopilotPWAPin' 0) | ForEach-Object { $_.Tolerant = $true; $_ }
            $(RegVal $W11Adv 'TaskbarCompanion' 0) | ForEach-Object { $_.Tolerant = $true; $_ }
            $(RegVal $W11Adv 'ShowCopilotNudges' 0) | ForEach-Object { $_.Tolerant = $true; $_ }
            RegVal 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked' '{CB3B0003-8088-4EDE-8769-8B354AB2FF8C}' '' 'String'
        )
        Explorateur = $true
    }

New-ReglageW11D 'W11D_Recall' 'Confidentialité|Copilot et IA' 'S' $true `
    "Désactiver Recall (captures d'écran par l'IA)" `
    "Recall photographie ton écran toutes les quelques secondes et fait analyser ces images par une IA (intelligence artificielle), pour retrouver plus tard ce que tu as vu. Il n'existe que sur les PC « Copilot+ ». Ce réglage l'empêche de s'activer et d'enregistrer." `
    "Pour tout le monde. Sans PC Copilot+, ce réglage ne change rien et ne gêne pas." `
    "Plus de recherche dans l'historique de ton écran." `
    @{ Registre = @(
        RegVal $W11AIu 'DisableAIDataAnalysis' 1
        RegVal $W11AIm 'DisableAIDataAnalysis' 1
        RegVal $W11AIm 'AllowRecallEnablement' 0
        RegVal $W11AIm 'TurnOffSavingSnapshots' 1
        $(RegVal $W11Adv 'RecallPin' 0) | ForEach-Object { $_.Tolerant = $true; $_ }   # Recall épinglé dans la barre des tâches (PR #924)
    ) }

New-ReglageW11D 'W11D_ClickToDo' 'Confidentialité|Copilot et IA' 'S' $false `
    "Couper « Cliquer pour faire » (actions d'IA sur l'écran)" `
    "Sur les PC « Copilot+ », Windows + clic fait analyser ce qui est à l'écran (texte, images) par une IA pour te proposer des actions : résumer, réécrire, effacer un objet d'une photo… Ce réglage coupe cette analyse." `
    "Pour toi si tu ne te sers pas de ces actions. Sans PC Copilot+, ça ne change rien." `
    "Plus d'actions d'IA avec Windows + clic." `
    @{ Registre = @(
        RegVal $W11AIu 'DisableClickToDo' 1
        RegVal $W11AIm 'DisableClickToDo' 1
    ) }

New-ReglageW11D 'W11D_IAPaint' 'Confidentialité|Copilot et IA' 'S' $false `
    "Couper les fonctions d'IA de Paint" `
    "Retire de Paint les outils d'IA (intelligence artificielle) : Cocreator et le créateur d'images (dessins générés à partir d'un texte), le remplissage et l'effacement génératifs, et la suppression automatique de l'arrière-plan." `
    "Pour toi si tu utilises Paint pour des choses simples." `
    "Plus d'outils d'IA dans Paint, ni de suppression automatique de l'arrière-plan." `
    @{ Registre = @(
        foreach ($v in 'DisableCocreator', 'DisableGenerativeFill', 'DisableImageCreator', 'DisableGenerativeErase', 'DisableRemoveBackground') {
            RegVal 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint' $v 1
        }
    ) }

# =====================================================================================================
# Jeu et performances
# =====================================================================================================
New-ReglageW11D 'W11D_RechercheWebView2' 'Jeu et performances|Processeur et mémoire' 'A' $false `
    "Recherche de Windows plus légère, sans WebView2" `
    "La recherche du menu Démarrer s'affiche avec WebView2, le moteur d'Edge qui montre des pages web dans les applis, et garde des processus « msedgewebview2.exe » en mémoire. Ce réglage active un interrupteur caché de Windows qui affiche la recherche sans WebView2." `
    "Les PC qui manquent de mémoire, ou ceux qui veulent le moins de processus possible en fond." `
    "C'est un interrupteur caché, non documenté par Microsoft : une mise à jour peut l'ignorer, et le volet de recherche peut changer d'aspect. Il faut redémarrer." `
    @{
        Registre = @( RegVal 'HKLM:\SYSTEM\CurrentControlSet\Control\FeatureManagement\Overrides\8\1694661260' 'EnabledState' 1 )
        Redemarrage = $true
    }

New-ReglageW11D 'W11D_GameBarLiens' 'Jeu et performances|Jeu' 'A' $false `
    "Plus de fenêtre « ms-gamebar » après avoir supprimé la Game Bar" `
    "Sans la Xbox Game Bar, certains jeux et le bouton Xbox de la manette ouvrent une fenêtre « Il vous faut une nouvelle application pour ouvrir ce lien ms-gamebar ». Ce réglage fait ignorer ces liens par Windows et coupe l'ouverture de la Game Bar par le bouton Xbox." `
    "Seulement si tu as supprimé la Xbox Game Bar." `
    "Si la Game Bar est encore installée, elle ne s'ouvre plus par ses liens ni par le bouton Xbox : laisse ce réglage éteint dans ce cas." `
    @{
        Registre = @( RegVal 'HKCU:\SOFTWARE\Microsoft\GameBar' 'UseNexusForGameBarEnabled' 0 )
        Appliquer = {
            param($d)
            $d.Sauvegardes = @()
            foreach ($nom in 'ms-gamebar', 'ms-gamebarservices') {
                $cle = "Registry::HKEY_CLASSES_ROOT\$nom"
                if (Test-Path -LiteralPath $cle) {
                    $f = Join-Path $Script:Dossier ("$nom-" + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.reg')
                    if ((Invoke-RegExe @('export', "HKCR\$nom", $f, '/y')) -eq 0) { $d.Sauvegardes += $f } else { Write-Journal "  Sauvegarde de $nom impossible." 'Attention' }
                }
                # New-Item -Force vide une clé qui existe déjà : on ne crée que ce qui manque.
                if (-not (Test-Path -LiteralPath "$cle\shell\open\command")) { New-Item -Path "$cle\shell\open\command" -Force | Out-Null }
                Set-Item -LiteralPath $cle -Value "URL:$nom"
                New-ItemProperty -LiteralPath $cle -Name 'URL Protocol' -Value '' -PropertyType String -Force | Out-Null
                New-ItemProperty -LiteralPath $cle -Name 'NoOpenWith' -Value '' -PropertyType String -Force | Out-Null
                Set-Item -LiteralPath "$cle\shell\open\command" -Value "$env:SystemRoot\System32\systray.exe"
            }
        }
        Annuler = {
            param($d)
            foreach ($nom in 'ms-gamebar', 'ms-gamebarservices') {
                Remove-Item -LiteralPath "Registry::HKEY_CLASSES_ROOT\$nom" -Recurse -Force -ErrorAction SilentlyContinue
            }
            foreach ($f in @($d.Sauvegardes)) {
                if ($f -and (Test-Path -LiteralPath $f)) { [void](Invoke-RegExe @('import', $f)) }
            }
        }
    }

# =====================================================================================================
# Interface
# =====================================================================================================
New-ReglageW11D 'W11D_SpotlightBureau' 'Interface|Apparence' 'S' $false `
    "Pas de « Windows à la une » en fond d'écran" `
    "« Windows à la une » change le fond d'écran du bureau chaque jour avec une photo téléchargée depuis Bing. Ce réglage retire ce choix : le bureau garde l'image ou la couleur que tu as choisie." `
    "Pour toi si tu préfères un fond d'écran fixe." `
    "Plus de nouvelle photo chaque jour sur le bureau. L'écran de verrouillage n'est pas concerné." `
    @{
        Registre = @( RegVal 'HKCU:\Software\Policies\Microsoft\Windows\CloudContent' 'DisableSpotlightCollectionOnDesktop' 1 )
        Explorateur = $true
    }

New-ReglageW11D 'W11D_IconeSpotlight' 'Interface|Apparence' 'S' $false `
    "Masquer l'icône « En savoir plus sur cette image »" `
    "Avec le fond d'écran « Windows à la une », Windows pose sur le bureau une icône « En savoir plus sur cette image » qui ouvre Bing. Ce réglage la masque, sans changer le fond d'écran." `
    "Ceux qui gardent « Windows à la une » sans vouloir son icône sur le bureau." `
    "Tu ne peux plus passer à la photo suivante ni lire sa description depuis cette icône." `
    @{
        Registre = @( RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\HideDesktopIcons\NewStartPanel' '{2cc5ca98-6485-489a-920e-b3e88a6ccce3}' 1 )
        Explorateur = $true
    }

New-ReglageW11D 'W11D_AstucesVerrouillage' 'Interface|Connexion et verrouillage' 'S' $true `
    "Pas d'astuces ni de pubs sur l'écran de verrouillage" `
    "L'écran de verrouillage affiche des astuces, des anecdotes et des suggestions de Microsoft par-dessus l'image. Ce réglage les retire : il ne reste que l'image, l'heure et la date." `
    "Pour tout le monde." `
    "Rien." `
    @{ Registre = @(
        RegVal $W11CDM 'SubscribedContent-338387Enabled' 0
        RegVal $W11CDM 'RotatingLockScreenOverlayEnabled' 0
    ) }

New-ReglageW11D 'W11D_MobileDemarrage' 'Interface|Barre des tâches et menu Démarrer' 'S' $false `
    "Retirer le panneau du téléphone dans le menu Démarrer" `
    "Le menu Démarrer peut afficher, sur le côté, un panneau « Mobile connecté » relié à ton téléphone (messages, appels, photos récentes). Ce réglage retire ce panneau du menu Démarrer." `
    "Pour toi si tu n'as pas relié ton téléphone au PC." `
    "Plus d'aperçu du téléphone dans le menu Démarrer. L'appli Mobile connecté reste utilisable." `
    @{ Registre = @( RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Start\Companions\Microsoft.YourPhone_8wekyb3d8bbwe' 'IsEnabled' 0 ) }

New-ReglageW11D 'W11D_ToutesApplis' 'Interface|Barre des tâches et menu Démarrer' 'A' $false `
    "Masquer la liste « Toutes les applications » du menu Démarrer" `
    "Retire du menu Démarrer la liste complète de tes programmes : il ne reste que les applis épinglées. Pour ouvrir un autre programme, tape son nom, la recherche le trouve toujours." `
    "Ceux qui veulent un menu Démarrer réduit à leurs applis épinglées." `
    "Plus de liste de tous tes programmes : il faut les épingler ou les chercher par leur nom." `
    @{
        Registre = @( RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer' 'NoStartMenuMorePrograms' 1 )
        Explorateur = $true
    }

New-ReglageW11D 'W11D_ToutesApplisListe' 'Interface|Barre des tâches et menu Démarrer' 'S' $false `
    "« Toutes les applications » en simple liste dans le menu Démarrer" `
    "Le nouveau menu Démarrer de Windows 11 (arrivé fin 2025) range « Toutes les applications » par catégories. Ce réglage les affiche en simple liste alphabétique, comme avant. Sans effet si ton menu Démarrer n'a pas encore cette nouvelle présentation." `
    "Ceux qui préfèrent retrouver leurs programmes par ordre alphabétique." `
    "Rien." `
    @{ Registre = @( RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Start' 'AllAppsViewMode' 2 ) }

New-ReglageW11D 'W11D_NePasRegrouper' 'Interface|Barre des tâches et menu Démarrer' 'S' $false `
    "Ne jamais regrouper les fenêtres dans la barre des tâches" `
    "Chaque fenêtre ouverte a son propre bouton dans la barre des tâches, avec son titre écrit, au lieu d'une seule icône par programme. Vaut pour tous les écrans." `
    "Ceux qui ouvrent plusieurs fenêtres d'un même programme (explorateur, navigateur…) et veulent passer de l'une à l'autre en un clic." `
    "La barre se remplit plus vite quand beaucoup de fenêtres sont ouvertes." `
    @{
        Registre = @(
            RegVal $W11Adv 'TaskbarGlomLevel' 2
            RegVal $W11Adv 'MMTaskbarGlomLevel' 2
        )
        Explorateur = $true
    }

New-ReglageW11D 'W11D_BarreEcranFenetre' 'Interface|Barre des tâches et menu Démarrer' 'S' $false `
    "Avec plusieurs écrans, chaque fenêtre dans la barre de son écran" `
    "Avec deux écrans ou plus et une barre des tâches sur chacun, le bouton d'une fenêtre n'apparaît que dans la barre de l'écran où elle est ouverte, au lieu de se retrouver aussi sur l'écran principal." `
    "Ceux qui ont plusieurs écrans avec une barre des tâches sur chacun." `
    "Rien. Avec un seul écran, ce réglage ne change rien." `
    @{
        Registre = @( RegVal $W11Adv 'MMTaskbarMode' 2 )
        Explorateur = $true
    }

New-ReglageW11D 'W11D_ViderDemarrage' 'Interface|Barre des tâches et menu Démarrer' 'A' $false `
    "Retirer toutes les applis épinglées du menu Démarrer" `
    "Vide d'un coup le haut du menu Démarrer : les applis épinglées par Windows (et par toi) disparaissent, pour que tu n'épingles que ce que tu veux. Une copie de ton menu actuel est gardée, et l'interrupteur la remet." `
    "Après une installation neuve de Windows, pour repartir d'un menu Démarrer vide." `
    "Tes épingles actuelles disparaissent tant que l'interrupteur est allumé. Vaut pour ta session seulement." `
    @{
        Verifier = 'Aucun'   # le menu Démarrer de chacun est différent : rien de fiable à lire
        Appliquer = {
            param($d)
            $dossier = $Script:DossierStartW11D
            if (-not (Test-Path -LiteralPath $dossier)) { throw 'Dossier du menu Démarrer introuvable.' }
            $fichier = Join-Path $dossier 'start2.bin'
            if (Test-Path -LiteralPath $fichier) {
                $copie = Join-Path $Script:Dossier ('start2-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.bin')
                Copy-Item -LiteralPath $fichier -Destination $copie -Force
                $d.Copie = $copie
            }
            [IO.File]::WriteAllBytes($fichier, [Convert]::FromBase64String($Script:Start2VideW11D))
            Get-Process -Name 'StartMenuExperienceHost' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
        }
        Annuler = {
            param($d)
            $fichier = Join-Path $Script:DossierStartW11D 'start2.bin'
            if ($d.Copie -and (Test-Path -LiteralPath $d.Copie)) { Copy-Item -LiteralPath $d.Copie -Destination $fichier -Force }
            else { Remove-Item -LiteralPath $fichier -Force -ErrorAction SilentlyContinue }
            Get-Process -Name 'StartMenuExperienceHost' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
        }
    }

New-ReglageW11D 'W11D_BarreAncrage' 'Interface|Fenêtres et notifications' 'S' $false `
    "Pas de barre de dispositions en haut de l'écran" `
    "Quand tu fais glisser une fenêtre vers le haut de l'écran, Windows 11 fait descendre une barre qui propose de la ranger dans une disposition (moitié, tiers, quart d'écran). Ce réglage retire cette barre. Le bord de l'écran et Windows + flèches marchent toujours." `
    "Ceux qui déplacent souvent des fenêtres sans vouloir les ranger." `
    "Plus de barre de dispositions en haut de l'écran." `
    @{ Registre = @( RegVal $W11Adv 'EnableSnapBar' 0 ) }

New-ReglageW11D 'W11D_AltTabOnglets' 'Interface|Fenêtres et notifications' 'S' $true `
    "Alt+Tab sans les onglets d'Edge" `
    "Alt+Tab peut montrer chaque onglet de Microsoft Edge comme une fenêtre à part, ce qui encombre la liste. Avec ce réglage, Alt+Tab et l'ancrage des fenêtres ne montrent que les fenêtres ouvertes." `
    "Pour tout le monde, surtout pour passer vite du jeu au navigateur." `
    "Rien : les onglets restent dans Edge." `
    @{ Registre = @( RegVal $W11Adv 'MultiTaskingAltTabFilter' 3 ) }

# =====================================================================================================
# Explorateur
# =====================================================================================================
New-ReglageW11D 'W11D_LecteursEnDouble' 'Explorateur Windows|Colonne de gauche' 'S' $true `
    "Clés USB affichées une seule fois dans l'explorateur" `
    "Dans le volet de gauche de l'explorateur, chaque clé USB ou disque amovible apparaît deux fois : sous « Ce PC » et tout seul plus bas. Ce réglage retire le doublon : le lecteur reste sous « Ce PC »." `
    "Pour tout le monde." `
    "Rien." `
    @{
        Verifier = @( VerifCle 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Desktop\NameSpace\DelegateFolders\{F5FB2C77-0E2F-4A16-A381-3E560C68BC83}' $false )
        Appliquer = {
            param($d)
            $cle = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Desktop\NameSpace\DelegateFolders\{F5FB2C77-0E2F-4A16-A381-3E560C68BC83}'
            $d.Existait = Test-Path -LiteralPath $cle
            if ($d.Existait) {
                $d.Defaut = [string](Get-Item -LiteralPath $cle).GetValue('')
                Remove-Item -LiteralPath $cle -Recurse -Force
            }
        }
        Annuler = {
            param($d)
            if (-not $d.Existait) { return }
            $cle = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Desktop\NameSpace\DelegateFolders\{F5FB2C77-0E2F-4A16-A381-3E560C68BC83}'
            if (-not (Test-Path -LiteralPath $cle)) { New-Item -Path $cle -Force | Out-Null }
            if ($d.Defaut) { Set-Item -LiteralPath $cle -Value ([string]$d.Defaut) }
        }
        Explorateur = $true
    }

New-ReglageW11D 'W11D_DossiersCePC' 'Explorateur Windows|Ce PC et ouverture' 'S' $false `
    "Remettre Bureau, Documents, Téléchargements… dans « Ce PC »" `
    "Windows 11 a retiré de la page « Ce PC » les raccourcis vers tes dossiers personnels. Ce réglage les remet au-dessus des disques : Bureau, Documents, Téléchargements, Images, Musique et Vidéos." `
    "Ceux qui ouvrent l'explorateur sur « Ce PC » et veulent leurs dossiers à portée de clic." `
    "Rien." `
    @{
        Registre = @(
            foreach ($g in '{B4BFCC3A-DB2C-424C-B029-7FE99A87C641}', '{d3162b92-9365-467a-956b-92703aca08af}', '{088e3905-0323-4b02-9826-5d99428e115f}',
                           '{3dfdf296-dbec-4fb4-81d1-6a3438bcf4de}', '{24ad3ad4-a569-4530-98e1-ab02f9417aa8}', '{f86fa3ab-70d2-4fc7-9c99-fcbf05467f3a}') {
                RegVal "$W11CePC\$g" 'HideIfEnabled' $null 'Supprimer'
                RegVal "$W11CePC\$g" 'HiddenByDefault' 0
            }
            RegVal "$W11CePC\{1CF1260C-4DD0-4ebb-811F-33C572699FDE}" 'HiddenByDefault' 0
        )
        Explorateur = $true
    }

# Windows 10 affichait « Objets 3D » dans « Ce PC ». Windows 11 l'a retiré, mais d'anciens scripts (Ultimate, .reg
# « valeurs par défaut ») recréent la clé. On la supprime, en gardant ses valeurs pour « Annuler ».
New-ReglageW11D 'W11D_Objets3D' 'Explorateur Windows|Ce PC et ouverture' 'S' $true `
    "Retirer « Objets 3D » de « Ce PC »" `
    "Enlève le dossier « Objets 3D » (3D Objects) de « Ce PC ». C'est un reste de Windows 10 que certains scripts remettent. Le dossier reste sur le disque." `
    "Pour tout le monde." `
    "Rien." `
    @{
        Verifier = @(
            VerifCle 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\MyComputer\NameSpace\{0DB7E03F-FC29-4DC6-9020-FF41B59E513A}' $false
            VerifCle 'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Explorer\MyComputer\NameSpace\{0DB7E03F-FC29-4DC6-9020-FF41B59E513A}' $false
        )
        Appliquer = {
            param($d)
            $d.Cles = @()
            foreach ($cle in 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\MyComputer\NameSpace\{0DB7E03F-FC29-4DC6-9020-FF41B59E513A}',
                             'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Explorer\MyComputer\NameSpace\{0DB7E03F-FC29-4DC6-9020-FF41B59E513A}') {
                if (-not (Test-Path -LiteralPath $cle)) { continue }
                $k = Get-Item -LiteralPath $cle
                $valeurs = @(foreach ($n in $k.GetValueNames()) {
                    @{ Nom = $n; Type = $k.GetValueKind($n).ToString(); Valeur = $k.GetValue($n, $null, 'DoNotExpandEnvironmentNames') }
                })
                $d.Cles += @{ Chemin = $cle; Valeurs = $valeurs }
                Remove-Item -LiteralPath $cle -Recurse -Force
            }
        }
        Annuler = {
            param($d)
            foreach ($c in @($d.Cles)) {
                if (-not $c) { continue }
                if (-not (Test-Path -LiteralPath $c.Chemin)) { New-Item -Path $c.Chemin -Force | Out-Null }
                foreach ($v in @($c.Valeurs)) {
                    if (-not $v) { continue }
                    if ($v.Nom -eq '') { Set-Item -LiteralPath $c.Chemin -Value ([string]$v.Valeur) }
                    else { New-ItemProperty -LiteralPath $c.Chemin -Name $v.Nom -PropertyType $v.Type -Value $v.Valeur -Force | Out-Null }
                }
            }
        }
        Explorateur = $true
    }

# =====================================================================================================
# Sécurité et mises à jour
# =====================================================================================================
New-ReglageW11D 'W11D_ChiffrementAuto' 'Sécurité|Système' 'A' $false `
    "Empêcher le chiffrement automatique du disque (BitLocker)" `
    "Windows peut chiffrer le disque tout seul avec BitLocker (« chiffrement de l'appareil »), surtout avec un compte Microsoft. Un disque chiffré est illisible sans sa clé de récupération. Ce réglage empêche Windows de le lancer de lui-même ; un disque déjà chiffré le reste." `
    "Les PC fixes qui restent à la maison, pour ne pas risquer de perdre tes fichiers si la clé de récupération est introuvable." `
    "Si le PC est volé, ses fichiers sont lisibles par qui démonte le disque. La clé de récupération d'un disque déjà chiffré est sur ton compte Microsoft. Tu peux toujours chiffrer toi-même avec BitLocker." `
    @{ Registre = @( RegVal 'HKLM:\SYSTEM\CurrentControlSet\Control\BitLocker' 'PreventDeviceEncryption' 1 ) }

New-ReglageW11D 'W11D_MisesAJourEnAvance' 'Mises à jour|Windows Update' 'S' $true `
    "Ne pas recevoir les nouveautés de Windows en avant-première" `
    "Coupe l'option « Recevoir les dernières mises à jour dès qu'elles sont disponibles » de Windows Update. Les nouvelles fonctions arrivent alors avec les mises à jour normales, une fois testées par plus de monde, au lieu d'être installées dès leur sortie." `
    "Pour tout le monde : moins de risque de tomber sur un bug tout neuf." `
    "Les nouvelles fonctions de Windows arrivent quelques semaines plus tard. Les mises à jour de sécurité ne sont pas retardées." `
    @{ Registre = @( RegVal 'HKLM:\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings' 'IsContinuousInnovationOptedIn' 0 ) }

# =====================================================================================================
# Applis Windows : lots d'applis à supprimer (définitif). Sans aucune de ces applis, la ligne affiche « Déjà supprimées ».
# =====================================================================================================
New-LotApplisW11D 'W11D_AppxAnciennes' 'S' `
    "Supprimer les vieilles applis Microsoft abandonnées" `
    "Des applis que Microsoft n'entretient plus : MSN Finance, Cuisine, Santé, Sports et Voyages, Traducteur, 3D Builder, Visionneuse 3D, Print 3D, Paint 3D, Réalité mixte, Skype, Sway, OneNote pour Windows 10, Forfaits mobiles, Power BI, Journal, ancienne appli Xbox…" `
    "Pour tout le monde : aucune n'est plus mise à jour." `
    "Ces applis ne reviennent qu'avec le Microsoft Store. Le nouvel OneNote, Paint et l'appli Xbox actuelle ne sont pas touchés." `
    @('Microsoft.BingFinance', 'Microsoft.BingFoodAndDrink', 'Microsoft.BingHealthAndFitness', 'Microsoft.BingSports', 'Microsoft.BingTranslator',
      'Microsoft.BingTravel', 'Microsoft.3DBuilder', 'Microsoft.Microsoft3DViewer', 'Microsoft.Print3D', 'Microsoft.MSPaint', 'Microsoft.MixedReality.Portal',
      'Microsoft.SkypeApp', 'Microsoft.Office.Sway', 'Microsoft.Office.OneNote', 'Microsoft.OneConnect', 'Microsoft.Messaging', 'Microsoft.NetworkSpeedTest',
      'Microsoft.MicrosoftPowerBIForWindows', 'Microsoft.MicrosoftJournal', 'Microsoft.XboxApp')

New-LotApplisW11D 'W11D_AppxPCManager' 'S' `
    "Supprimer Microsoft PC Manager" `
    "PC Manager est un « optimiseur » de Microsoft (nettoyage, accélération du démarrage) qui reste en fond et met Edge et Bing en avant. Il fait doublon avec Tweakium." `
    "Pour tout le monde." `
    "Plus de PC Manager." `
    @('Microsoft.*PCManager')   # Microsoft.PCManager ou Microsoft.MicrosoftPCManager selon la version

New-LotApplisW11D 'W11D_AppxAIHub' 'S' `
    "Supprimer le Hub IA des PC Copilot+" `
    "Sur les PC « Copilot+ », le Hub IA présente les fonctions d'IA (intelligence artificielle) de Windows et les applis qui s'en servent. C'est surtout une vitrine." `
    "Pour tout le monde." `
    "Plus de vitrine des fonctions d'IA. Les fonctions elles-mêmes ne sont pas touchées." `
    @('Microsoft.Windows.AIHub')

New-LotApplisW11D 'W11D_AppxM365Companions' 'S' `
    "Supprimer l'appli des compagnons de la barre des tâches (Personnes, Fichiers, Calendrier)" `
    "Cette appli ajoute des « compagnons » : de petites fenêtres qui s'ouvrent depuis la barre des tâches pour chercher un collègue, un fichier ou un rendez-vous dans ton compte Microsoft 365 du travail ou de l'école." `
    "Pour tout le monde sans compte Microsoft du travail ou de l'école." `
    "Plus de ces raccourcis vers ton compte du travail." `
    @('Microsoft.M365Companions')

New-LotApplisW11D 'W11D_AppxWhiteboard' 'S' `
    "Supprimer Microsoft Whiteboard" `
    "Whiteboard est un tableau blanc partagé, pour dessiner et écrire à plusieurs pendant une réunion, surtout avec un écran tactile et un stylet." `
    "Ceux qui ne font pas de réunions en ligne avec tableau blanc." `
    "Plus de Whiteboard. Il reste utilisable dans le navigateur." `
    @('Microsoft.Whiteboard')

New-LotApplisW11D 'W11D_AppxSurface' 'S' `
    "Supprimer l'appli Surface" `
    "L'appli Surface règle les PC, stylets et casques Surface de Microsoft (mises à jour, garantie, réglages du stylet)." `
    "Tous les PC qui ne sont pas des Surface." `
    "Rien sans matériel Surface." `
    @('Microsoft.SurfaceHub')

New-LotApplisW11D 'W11D_AppxJeux' 'S' `
    "Supprimer les jeux préinstallés (Candy Crush, Asphalt…)" `
    "Jeux installés d'office par Windows ou par le fabricant : Candy Crush (Saga et Soda), Bubble Witch 3, Asphalt 8, FarmVille 2, Royal Revolt, March of Empires, Hidden City, Disney Magic Kingdoms, Cooking Fever, Caesars Casino et les mots croisés du New York Times." `
    "Pour tout le monde, sauf si tu joues à l'un d'eux." `
    "Ta progression dans ces jeux, si elle n'est pas sauvegardée en ligne." `
    @('*king.com.CandyCrushSaga*', '*king.com.CandyCrushSodaSaga*', '*king.com.BubbleWitch3Saga*', '*Asphalt8Airborne*', '*FarmVille2CountryEscape*',
      '*flaregamesGmbH.RoyalRevolt*', '*MarchofEmpires*', '*HiddenCity*', '*DisneyMagicKingdoms*', '*COOKINGFEVER*', '*CaesarsSlotsFreeCasino*', '*NYTCrossword*')

New-LotApplisW11D 'W11D_AppxFamily' 'A' `
    "Supprimer l'appli Microsoft Family" `
    "Microsoft Family sert au contrôle parental : temps d'écran, filtres web et position des enfants reliés à ton compte Microsoft." `
    "Ceux qui n'ont pas d'enfant à surveiller depuis ce PC." `
    "Plus de contrôle parental depuis ce PC. Il reste réglable sur le site de Microsoft Family." `
    @('MicrosoftCorporationII.MicrosoftFamily')

New-LotApplisW11D 'W11D_AppxWindowsApp' 'A' `
    "Supprimer l'appli Windows App (PC dans le cloud)" `
    "Windows App sert à se connecter à un PC Windows dans le cloud (Windows 365, Azure Virtual Desktop) ou à un PC du travail à distance." `
    "Ceux qui ne se connectent pas à un PC du travail ou dans le cloud." `
    "Plus d'accès à ces PC depuis cette appli. La connexion Bureau à distance intégrée à Windows reste là." `
    @('MicrosoftCorporationII.Windows365')

New-LotApplisW11D 'W11D_AppxBureauDistance' 'A' `
    "Supprimer l'appli Bureau à distance du Store" `
    "L'appli « Bureau à distance » du Microsoft Store sert à prendre la main sur un autre PC. Microsoft l'abandonne au profit de Windows App ; la connexion Bureau à distance intégrée à Windows n'est pas concernée." `
    "Ceux qui ne prennent jamais la main sur un autre PC avec cette appli." `
    "Plus de cette appli. La connexion Bureau à distance intégrée à Windows reste là." `
    @('Microsoft.RemoteDesktop')

New-LotApplisW11D 'W11D_AppxXboxOverlay' 'A' `
    "Supprimer l'ancienne surcouche de jeu Xbox" `
    "« Xbox Game Overlay » est l'ancienne surcouche de la Game Bar, gardée pour certains jeux. La Game Bar actuelle a sa propre ligne et n'est pas touchée ici." `
    "Ceux qui n'utilisent pas la Game Bar." `
    "Certains jeux anciens n'affichent plus les succès ou les invitations Xbox par-dessus le jeu." `
    @('Microsoft.XboxGameOverlay')

New-LotApplisW11D 'W11D_AppxSponsorisees' 'A' `
    "Supprimer les applis sponsorisées (Netflix, Spotify, TikTok…)" `
    "Applis de partenaires installées ou épinglées d'office : Netflix, Spotify, Disney+, Prime Video, Hulu, TikTok, Facebook, Instagram, LinkedIn, Amazon, Duolingo, Flipboard, Pandora, TuneIn, Adobe Express, Photoshop Express, Picsart, SketchBook, Drawboard PDF, WinZip, CyberLink et d'autres." `
    "Ceux qui n'utilisent pas ces applis, ou qui passent par leur site." `
    "Celles que tu utilises disparaissent aussi, par exemple Spotify ou Netflix installés depuis le Microsoft Store. Les versions téléchargées sur leur site ne sont pas touchées." `
    @('*4DF9E0F8.Netflix*', '*SpotifyAB.SpotifyMusic*', '*Disney.37853FC22B2CE*', '*AmazonVideo.PrimeVideo*', '*HULULLC.HULUPLUS*', '*SlingTV*',
      '*BytedancePte.Ltd.TikTok*', '*FACEBOOK.FACEBOOK*', '*Facebook.Instagram*', '*LinkedInforWindows*', '*Amazon.com.Amazon*',
      '*Duolingo-LearnLanguagesforFree*', '*Flipboard*', '*PandoraMediaInc*', '*iHeartRadio*', '*TuneInRadio*',
      '*AdobeSystemsIncorporated.AdobePhotoshopExpress*', '*AdobeSystemsIncorporated.AdobeCreativeCloudExpress*', '*PicsArt-PhotoStudio*', '*PolarrPhotoEditorAcademicEdition*', '*PhototasticCollage*',
      '*AutodeskSketchBook*', '*DrawboardPDF*', '*WinZipUniversal*', '*OneCalendar*', '*ACGMediaPlayer*', '*CyberLinkMediaSuiteEssentials*',
      '*ActiproSoftwareLLC*', '*Sidia.LiveWallpaper*')

New-LotApplisW11D 'W11D_AppxConstructeur' 'A' `
    "Supprimer les applis du fabricant (HP, Dell, Lenovo, ASUS…)" `
    "Utilitaires installés par le fabricant du PC : HP (myHP, Support Assistant, HP Smart, OMEN Gaming Hub…), Dell (SupportAssist…), Lenovo Vantage, MyASUS et GlideX, Acer Care Center, MSI Center, Samsung (Bixby, Notes, Quick Share…) et LG Monitor App." `
    "Ceux qui n'utilisent pas les outils de leur fabricant." `
    "Attention : MSI Center, OMEN Gaming Hub et HP Smart en font partie. Sans eux, plus de réglage de l'éclairage, des ventilateurs ou de l'imprimante HP depuis ces applis. Les pilotes ne sont pas touchés." `
    @('AD2F1837.HPAIExperienceCenter', 'AD2F1837.HPConnectedMusic', 'AD2F1837.HPConnectedPhotopoweredbySnapfish', 'AD2F1837.HPDesktopSupportUtilities',
      'AD2F1837.HPEasyClean', 'AD2F1837.HPFileViewer', 'AD2F1837.HPJumpStarts', 'AD2F1837.HPPCHardwareDiagnosticsWindows', 'AD2F1837.HPPowerManager',
      'AD2F1837.HPPrinterControl', 'AD2F1837.HPPrivacySettings', 'AD2F1837.HPQuickDrop', 'AD2F1837.HPQuickTouch', 'AD2F1837.HPRegistration',
      'AD2F1837.HPSupportAssistant', 'AD2F1837.HPSureShieldAI', 'AD2F1837.HPSystemInformation', 'AD2F1837.HPWelcome', 'AD2F1837.HPWorkWell',
      'AD2F1837.myHP', 'AD2F1837.OMENCommandCenter',
      'DellInc.DellSupportAssistforPCs', 'DellInc.DellDigitalDelivery', 'DellInc.DellMobileConnect',
      'E046963F.LenovoCompanion', 'LenovoCompanyLimited.LenovoVantageService', 'E0469640.SmartAppearance',
      'B9ECED6F.ASUSPCAssistant', 'B9ECED6F.Glidex', 'B9ECED6F.ScreenPadMaster',
      'AcerIncorporated.AcerCareCenterS', 'AcerIncorporated.AcerRegistration',
      '9426MICRO-STARINTERNATION.MSICenter', '9426MICRO-STARINTERNATION.BusinessCenter',
      'SAMSUNGELECTRONICSCO.LTD.Bixby', 'SAMSUNGELECTRONICSCO.LTD.PCGallery', 'SAMSUNGELECTRONICSCO.LTD.PENUP', 'SAMSUNGELECTRONICSCO.LTD.SamsungScreenRecording',
      'SAMSUNGELECTRONICSCO.LTD.SamsungStudio', 'SAMSUNGELECTRONICSCO.LTD.SamsungWelcome', 'SAMSUNGELECTRONICSCO.LTD.SmartThingsWindows',
      'SAMSUNGELECTRONICSCoLtd.MultiControl', 'SAMSUNGELECTRONICSCoLtd.SamsungFlux', 'SAMSUNGELECTRONICSCoLtd.SamsungNotes',
      'SAMSUNGELECTRONICSCoLtd.SamsungQuickShare', 'SAMSUNGELECTRONICSCoLtd.SecondScreen',
      'LGElectronics.LGMonitorApp')

# =====================================================================================================
# Compléments de lignes existantes (Fusions) : la ligne gardée reçoit ces valeurs en plus.
# =====================================================================================================
New-ComplementW11D 'W11D_Suggestions' 'Astuces, pubs et suggestions dans Windows' @{ Registre = @(
    RegVal $W11CDM 'SubscribedContent-310093Enabled' 0
    RegVal $W11CDM 'SubscribedContent-353698Enabled' 0
    RegVal $W11Adv 'Start_IrisRecommendations' 0
    RegVal $W11Adv 'Start_AccountNotifications' 0
    RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\SystemSettings\AccountNotifications' 'EnableAccountNotifications' 0
    RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\UserProfileEngagement' 'ScoobeSystemSettingEnabled' 0
    RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.Suggested' 'Enabled' 0
    RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.BackupReminder' 'Enabled' 0
    RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Mobility' 'OptedIn' 0
    RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\CloudContent' 'DisableCopilotPinScreen' 1
    RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\Explorer' 'HideRecommendedPersonalizedSites' 1
    # Ajouts du 09/12/2026 (PR #923) : applis suggérées dans la fenêtre Partager, page « Bien démarrer ».
    RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\CDP' 'EnablePromotionalAppsForShare' 0
    RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\CloudContent' 'DisableGetStarted' 1
) }
# Télémétrie (PR #923) : télémétrie des applications, et la liste de tes langues donnée aux sites web.
New-ComplementW11D 'W11D_TelemetrieAjouts' 'Télémétrie des applications et langues données aux sites' @{ Registre = @(
    RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\AppCompat' 'AITEnable' 0
    RegVal 'HKCU:\Control Panel\International\User Profile' 'HttpAcceptLanguageOptOut' 1
) }
New-ComplementW11D 'W11D_Localisation' 'Services de localisation' @{ Registre = @(
    RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\LocationAndSensors' 'DisableLocation' 1
) }
New-ComplementW11D 'W11D_DelaiDemarrage' 'Délai des programmes au démarrage' @{ Registre = @(
    RegVal 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize' 'WaitForIdleState' 0
) }
New-ComplementW11D 'W11D_VeilleReseau' 'Réseau pendant la veille moderne' @{ Registre = @(
    RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Power\PowerSettings\f15576e8-98b7-4186-b944-eafa664402d9' 'ACSettingIndex' 0
    RegVal 'HKLM:\SOFTWARE\Policies\Microsoft\Power\PowerSettings\f15576e8-98b7-4186-b944-eafa664402d9' 'DCSettingIndex' 0
) }
New-ComplementW11D 'W11D_DemarrageRapide' 'Démarrage rapide' @{ Registre = @(
    RegVal 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Power' 'HiberbootEnabled' 0
) }
# Menu clic droit complet : la 2e clé, nécessaire sur les dernières versions de Windows 11.
New-ComplementW11D 'W11D_MenuClassique' 'Menu clic droit complet (2e clé)' @{
    Appliquer = {
        param($d)
        $cle = 'HKCU:\Software\Classes\CLSID\{51668040-5e31-4023-bbe3-149163bd80f1}'
        $d.Existait = Test-Path -LiteralPath $cle
        if (-not (Test-Path -LiteralPath "$cle\InprocServer32")) { New-Item -Path "$cle\InprocServer32" -Force | Out-Null }
        Set-Item -LiteralPath "$cle\InprocServer32" -Value ''
    }
    Annuler = {
        param($d)
        if (-not $d.Existait) { Remove-Item -LiteralPath 'HKCU:\Software\Classes\CLSID\{51668040-5e31-4023-bbe3-149163bd80f1}' -Recurse -Force -ErrorAction SilentlyContinue }
    }
}

$fusionsW11D = [ordered]@{
    'W11D_Suggestions'     = 'Suggestions'
    'W11D_Localisation'    = 'Localisation'
    'W11D_DelaiDemarrage'  = 'WA_DemarrageApplis'
    'W11D_VeilleReseau'    = 'WU_WPFToggleStandbyFix'
    'W11D_DemarrageRapide' = 'Hibernation'
    'W11D_MenuClassique'   = 'CAP_MenuClassique'
    'W11D_TelemetrieAjouts' = 'Telemetrie'
}
foreach ($k in $fusionsW11D.Keys) { $Script:Fusions[$k] = $fusionsW11D[$k] }

# =====================================================================================================
# Déjà dans Tweakium (Doublons) : la ligne existante est gardée et crédite aussi Win11Debloat.
# =====================================================================================================
$doublonsW11D = [ordered]@{
    'W11D_Telemetrie'           = 'Telemetrie'
    'W11D_Notifications'        = 'WU_WPFTweaksDisableNotifications'
    'W11D_ServiceIA'            = 'SVC_WSAIFabricSvc'
    'W11D_EnregistrementJeu'    = 'GameDVR'
    'W11D_Recommandations'      = 'WU_WPFToggleStartMenuRecommendations'
    'W11D_Bing'                 = 'RechercheWeb'
    'W11D_RechercheStore'       = 'WU_WPFTweaksDisableStoreSearch'
    'W11D_AccueilParametres'    = 'WU_WPFToggleHideSettingsHome'
    'W11D_IABlocNotes'          = 'WU_WPFTweaksWindowsAI'
    'W11D_ModeSombre'           = 'ThemeSombre'
    'W11D_AccelSouris'          = 'AccelSouris'
    'W11D_TouchesRemanentes'    = 'TouchesRemanentes'
    'W11D_Ancrage'              = 'WU_WPFToggleWindowSnapping'
    'W11D_AssistantAncrage'     = 'CAP_TIW_SnapAssist'
    'W11D_DispositionsAncrage'  = 'TIW_AssistantAncrage'
    'W11D_BarreGauche'          = 'WU_WPFToggleTaskbarAlignment'
    'W11D_RechercheBarre'       = 'WU_WPFToggleTaskbarSearch'
    'W11D_VueTaches'            = 'WU_WPFToggleTaskView'
    'W11D_Widgets'              = 'WU_WPFTweaksWidget'
    'W11D_Conversation'         = 'TIW_BoutonChat'
    'W11D_AssistantStockage'    = 'AssistantStockage'
    'W11D_FinDeTache'           = 'FinDeTache'
    'W11D_DerniereFenetre'      = 'WA_DerniereFenetre'
    'W11D_OuvrirCePC'           = 'WA_OuvrirCePC'
    'W11D_Extensions'           = 'Extensions'
    'W11D_FichiersCaches'       = 'WU_WPFToggleHiddenFiles'
    'W11D_MasquerAccueil'       = 'WA_MasquerAccueil'
    'W11D_MasquerGalerie'       = 'WA_MasquerGalerie'
    'W11D_VoletOneDrive'        = 'WA_VoletOneDrive'
    'W11D_Transparence'         = 'CAP_TIW_Transparence'
    'W11D_Animations'           = 'WU_WPFTweaksDisplay'
    'W11D_RedemarrageAuto'      = 'WA_PasDeRedemarrage'
    'W11D_PilotesWU'            = 'WA_PilotesWU'
    'W11D_Distribution'         = 'OptimisationDistribution'
    'W11D_AppsCompagnons'       = 'AppsCompagnons'
    'W11D_SupprimerEdge'        = 'WU_WPFTweaksRemoveEdge'
    'W11D_BacASable'            = 'WU_WPFFeaturesSandbox'
    'W11D_WSL'                  = 'WU_WPFFeaturewsl'
    'W11D_LettresAvant'         = 'WA_LettresAvant'
}
foreach ($k in $doublonsW11D.Keys) {
    New-ComplementW11D $k ('Déjà présent : ' + $doublonsW11D[$k])
    $Script:Doublons[$k] = $doublonsW11D[$k]
}

# =====================================================================================================
# Rangement : une section « Copilot et IA » dans Confidentialité, avec la ligne qui retire l'IA de Windows.
# =====================================================================================================
$secConf = $Script:Themes['Confidentialité'].Sections
if (-not $secConf.Contains('Copilot et IA')) { $secConf.Insert([Math]::Min(2, $secConf.Count), 'Copilot et IA', 'E99A') }
$Script:ThemeParId['WU_WPFTweaksWindowsAI'] = 'Confidentialité|Copilot et IA'

# Les profils qui partent de « Recommandé » (Gamer, Stream / Gaming, Bureautique) reçoivent aussi les nouvelles
# lignes « pour tout le monde ». Recommandé et Minimal les prennent déjà par leur Preset.
$pourTousW11D = @($Script:CatalogueWin11Debloat | Where-Object { @($_.Presets) -contains 'Recommande' } | ForEach-Object { $_.Id })
foreach ($nomProfil in 'Gamer', 'Stream / Gaming', 'Bureautique') {
    if (-not $Script:Profils.Contains($nomProfil)) { continue }
    $pr = $Script:Profils[$nomProfil]
    $pr.Reglages = @(@($pr.Reglages) + $pourTousW11D | Select-Object -Unique)
}
