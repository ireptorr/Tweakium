# Aperçus « sans / avec » dessinés pour les réglages visuels (mini-maquettes, pas de captures).
# Chaque entrée : Type (Fichiers, Volet, Menu, Barre, Ecran, Fenetre, Demarrer, Recherche, AltTab, Bureau)
# + Avant / Apres (paramètres du dessin) + Note (phrase facultative sous l'aperçu).
$Script:Apercus = @{}
function Set-Apercu([string[]]$Ids, [hashtable]$A) { foreach ($i in $Ids) { $Script:Apercus[$i] = $A } }

# ----- Fichiers et icônes ---------------------------------------------------------------
Set-Apercu 'WA_FlecheRaccourci' @{ Type = 'Fichiers'
    Avant = @(@{ Nom = 'Steam'; Glyphe = 'E7FC'; Fleche = $true }, @{ Nom = 'Discord'; Glyphe = 'E8BD'; Fleche = $true })
    Apres = @(@{ Nom = 'Steam'; Glyphe = 'E7FC' }, @{ Nom = 'Discord'; Glyphe = 'E8BD' }) }
Set-Apercu 'WA_TexteRaccourci' @{ Type = 'Fichiers'
    Avant = @(@{ Nom = 'Steam - Raccourci'; Glyphe = 'E7FC'; Fleche = $true })
    Apres = @(@{ Nom = 'Steam'; Glyphe = 'E7FC'; Fleche = $true }) }
Set-Apercu 'WA_FlechesCompresses' @{ Type = 'Fichiers'
    Avant = @(@{ Nom = 'photos.jpg'; Glyphe = 'EB9F'; Zip = $true }, @{ Nom = 'notes.txt'; Glyphe = 'E8A5'; Zip = $true })
    Apres = @(@{ Nom = 'photos.jpg'; Glyphe = 'EB9F' }, @{ Nom = 'notes.txt'; Glyphe = 'E8A5' })
    Note = 'Les doubles flèches bleues apparaissent sur les fichiers compressés par NTFS.' }
Set-Apercu @('Extensions', 'WU_WPFToggleShowExt', 'CAP_Extensions') @{ Type = 'Fichiers'
    Avant = @(@{ Nom = 'photo'; Glyphe = 'EB9F' }, @{ Nom = 'facture.pdf'; Glyphe = 'E7C3' }, @{ Nom = 'setup'; Glyphe = 'E756' })
    Apres = @(@{ Nom = 'photo.jpg'; Glyphe = 'EB9F' }, @{ Nom = 'facture.pdf.exe'; Glyphe = 'E7C3'; Rouge = $true }, @{ Nom = 'setup.exe'; Glyphe = 'E756' })
    Note = 'Avec les extensions, un faux « facture.pdf » qui est en fait un programme (.exe) se voit tout de suite.' }
Set-Apercu 'WU_WPFToggleHiddenFiles' @{ Type = 'Fichiers'
    Avant = @(@{ Nom = 'Documents'; Glyphe = 'E8B7' }, @{ Nom = 'Images'; Glyphe = 'E8B7' })
    Apres = @(@{ Nom = 'AppData'; Glyphe = 'E8B7'; Pale = $true }, @{ Nom = 'Documents'; Glyphe = 'E8B7' }, @{ Nom = 'Images'; Glyphe = 'E8B7' })
    Note = 'Les éléments cachés apparaissent en plus pâle.' }
Set-Apercu 'WA_IconesSerrees' @{ Type = 'Fichiers'
    Avant = @(@{ Nom = 'Ce PC'; Glyphe = 'E7F4' }, @{ Nom = 'Corbeille'; Glyphe = 'E74D' }, @{ Nom = 'Steam'; Glyphe = 'E7FC' })
    Apres = @(@{ Nom = 'Ce PC'; Glyphe = 'E7F4' }, @{ Nom = 'Corbeille'; Glyphe = 'E74D' }, @{ Nom = 'Steam'; Glyphe = 'E7FC' }, @{ Nom = 'Discord'; Glyphe = 'E8BD' })
    EspaceApres = 62 }

# ----- Volet de navigation de l'explorateur ------------------------------------------------
$apVolet = @(@('E80F', 'Accueil'), @('E91B', 'Galerie'), @('E753', 'OneDrive'), @('E7F4', 'Ce PC'), @('E968', 'Réseau'))
function Get-ApVoletSans([string[]]$Retirer) { @($apVolet | Where-Object { $Retirer -notcontains $_[1] }) }
Set-Apercu 'WA_MasquerAccueil' @{ Type = 'Volet'; Avant = @{ Liste = $apVolet }; Apres = @{ Liste = (Get-ApVoletSans 'Accueil') } }
Set-Apercu 'WA_MasquerGalerie' @{ Type = 'Volet'; Avant = @{ Liste = $apVolet }; Apres = @{ Liste = (Get-ApVoletSans 'Galerie') } }
Set-Apercu 'WU_WPFTweaksRemoveHomeAndGallery' @{ Type = 'Volet'; Avant = @{ Liste = $apVolet }; Apres = @{ Liste = (Get-ApVoletSans 'Accueil', 'Galerie') } }
Set-Apercu 'WA_VoletReseau' @{ Type = 'Volet'; Avant = @{ Liste = $apVolet }; Apres = @{ Liste = (Get-ApVoletSans 'Réseau') } }
Set-Apercu 'WA_VoletOneDrive' @{ Type = 'Volet'; Avant = @{ Liste = $apVolet }; Apres = @{ Liste = (Get-ApVoletSans 'OneDrive') } }
Set-Apercu 'WA_VoletBibliotheques' @{ Type = 'Volet'; Avant = @{ Liste = $apVolet }; Apres = @{ Liste = ($apVolet + , @('E8F1', 'Bibliothèques')); Nouveau = @('Bibliothèques') } }
Set-Apercu 'WA_VoletCorbeille' @{ Type = 'Volet'; Avant = @{ Liste = $apVolet }; Apres = @{ Liste = ($apVolet + , @('E74D', 'Corbeille')); Nouveau = @('Corbeille') } }
Set-Apercu 'WA_VoletTousDossiers' @{ Type = 'Volet'; Avant = @{ Liste = $apVolet }; Apres = @{ Liste = (@(, @('E7F8', 'Bureau')) + $apVolet + @(@('E713', 'Panneau de configuration'), @('E74D', 'Corbeille'))); Nouveau = @('Bureau', 'Panneau de configuration', 'Corbeille') } }
Set-Apercu 'WA_LettresAvant' @{ Type = 'Volet'
    Avant = @{ Liste = @(@('E7F4', 'Ce PC'), @('EDA2', '   Windows (C:)'), @('EDA2', '   Jeux (D:)'), @('EDA2', '   Stockage (E:)')) }
    Apres = @{ Liste = @(@('E7F4', 'Ce PC'), @('EDA2', '   (C:) Windows'), @('EDA2', '   (D:) Jeux'), @('EDA2', '   (E:) Stockage')); Nouveau = @('   (C:) Windows', '   (D:) Jeux', '   (E:) Stockage') } }
Set-Apercu 'WA_OuvrirCePC' @{ Type = 'Volet'
    Avant = @{ Liste = $apVolet; Selection = 'Accueil'; Contenu = 'Fichiers récents, dossiers épinglés…' }
    Apres = @{ Liste = $apVolet; Selection = 'Ce PC'; Contenu = 'Tes disques : C:, D:, E:'; Nouveau = @('Ce PC') }
    Note = 'Ce que tu vois en ouvrant l''explorateur (Windows + E).' }

# ----- Menus clic droit -------------------------------------------------------------------------
$apMenuFichier = @('Ouvrir', 'Envoyer vers ›', 'Couper', 'Copier', 'Supprimer', 'Renommer', 'Propriétés')
$apMenuBureau = @('Affichage ›', 'Trier par ›', 'Actualiser', 'Nouveau ›', 'Paramètres d''affichage', 'Personnaliser')
function Get-ApMenuAvec([string[]]$Base, [string[]]$Ajout, [int]$Position = 1) {
    $l = New-Object System.Collections.ArrayList
    foreach ($x in $Base) { [void]$l.Add($x) }
    $l.InsertRange([Math]::Min($Position, $l.Count), [string[]]$Ajout)
    return @{ Liste = @($l); Nouveau = $Ajout }
}
Set-Apercu @('CAP_MenuClassique', 'WU_WPFTweaksRightClickMenu') @{ Type = 'Menu'
    Avant = @{ Liste = @('Ouvrir', 'Compresser en ZIP', 'Copier le chemin', 'Propriétés', 'Afficher plus d''options'); Icones = $true; Nouveau = @() }
    Apres = @{ Liste = @('Ouvrir', 'Modifier', 'Envoyer vers ›', 'Couper', 'Copier', 'Créer un raccourci', 'Supprimer', 'Renommer', 'Propriétés'); Nouveau = @() }
    Note = 'Plus besoin de cliquer « Afficher plus d''options » : tout est dans le premier menu.' }
Set-Apercu 'WA_MenuCmd' @{ Type = 'Menu'; Avant = @{ Liste = $apMenuFichier }; Apres = (Get-ApMenuAvec $apMenuFichier @('Invite de commandes ici')) }
Set-Apercu 'WA_MenuBash' @{ Type = 'Menu'; Avant = @{ Liste = $apMenuFichier }; Apres = (Get-ApMenuAvec $apMenuFichier @('Ouvrir Linux (WSL) ici')) }
Set-Apercu 'WA_MenuChiffrer' @{ Type = 'Menu'; Avant = @{ Liste = $apMenuFichier }; Apres = (Get-ApMenuAvec $apMenuFichier @('Chiffrer')) }
Set-Apercu 'WA_MenuPossession' @{ Type = 'Menu'; Avant = @{ Liste = $apMenuFichier }; Apres = (Get-ApMenuAvec $apMenuFichier @('Prendre possession')) }
Set-Apercu 'WA_MenuCopierVers' @{ Type = 'Menu'; Avant = @{ Liste = $apMenuFichier }; Apres = (Get-ApMenuAvec $apMenuFichier @('Copier vers…', 'Déplacer vers…') 4) }
Set-Apercu 'WA_MenuDebloquer' @{ Type = 'Menu'; Avant = @{ Liste = $apMenuFichier }; Apres = (Get-ApMenuAvec $apMenuFichier @('Débloquer (fichier téléchargé)')) }
Set-Apercu 'WA_MenuEmpreinte' @{ Type = 'Menu'; Avant = @{ Liste = $apMenuFichier }; Apres = (Get-ApMenuAvec $apMenuFichier @('Empreinte SHA-256')) }
Set-Apercu 'WA_MenuCab' @{ Type = 'Menu'; Avant = @{ Liste = $apMenuFichier }; Apres = (Get-ApMenuAvec $apMenuFichier @('Installer')) ; Note = 'Sur les fichiers .cab (mises à jour, pilotes).' }
Set-Apercu 'WA_MenuMsi' @{ Type = 'Menu'; Avant = @{ Liste = $apMenuFichier }; Apres = (Get-ApMenuAvec $apMenuFichier @('Extraire', 'Exécuter en tant qu''administrateur')); Note = 'Sur les fichiers .msi.' }
Set-Apercu 'WA_MenuVbs' @{ Type = 'Menu'; Avant = @{ Liste = $apMenuFichier }; Apres = (Get-ApMenuAvec $apMenuFichier @('Exécuter en tant qu''administrateur')); Note = 'Sur les scripts .vbs.' }
Set-Apercu 'WA_MenuAlimentation' @{ Type = 'Menu'; Avant = @{ Liste = $apMenuBureau }; Apres = (Get-ApMenuAvec $apMenuBureau @('Plan d''alimentation ›') 6); Note = 'Clic droit sur le bureau.' }
Set-Apercu 'WA_MenuFigees' @{ Type = 'Menu'; Avant = @{ Liste = $apMenuBureau }; Apres = (Get-ApMenuAvec $apMenuBureau @('Fermer les applis figées') 6); Note = 'Clic droit sur le bureau.' }
Set-Apercu 'WA_MenuExplorateur' @{ Type = 'Menu'; Avant = @{ Liste = $apMenuBureau }; Apres = (Get-ApMenuAvec $apMenuBureau @('Redémarrer l''explorateur') 6); Note = 'Clic droit sur le bureau.' }
Set-Apercu @('FinDeTache', 'WU_WPFTweaksEndTaskOnTaskbar') @{ Type = 'Menu'
    Avant = @{ Liste = @('Discord', 'Épingler à la barre des tâches', 'Fermer la fenêtre') }
    Apres = (Get-ApMenuAvec @('Discord', 'Épingler à la barre des tâches', 'Fermer la fenêtre') @('Fin de tâche') 3)
    Note = 'Clic droit sur une appli dans la barre des tâches : « Fin de tâche » la tue même si elle est figée.' }

# ----- Barre des tâches ----------------------------------------------------------------------------
$apBarre = @{ Align = 'C'; Recherche = 'Boite'; VueTaches = $true; Widgets = $true; Chat = $false; Secondes = $false; Batterie = $false; Bouclier = $true; Opacite = 0.92 }
function Get-ApBarre([hashtable]$Changements) { $b = $apBarre.Clone(); foreach ($k in $Changements.Keys) { $b[$k] = $Changements[$k] }; return $b }
Set-Apercu @('WU_WPFToggleTaskbarAlignment', 'CAP_TIW_BarreGauche') @{ Type = 'Barre'; Avant = $apBarre; Apres = (Get-ApBarre @{ Align = 'G' }) }
Set-Apercu 'WU_WPFToggleTaskbarSearch' @{ Type = 'Barre'; Avant = $apBarre; Apres = (Get-ApBarre @{ Recherche = $null }) ; Note = 'La recherche reste accessible : touche Windows puis tape.' }
Set-Apercu 'WU_WPFToggleTaskView' @{ Type = 'Barre'; Avant = $apBarre; Apres = (Get-ApBarre @{ VueTaches = $false }); Note = 'Windows + Tab ouvre toujours la vue des tâches.' }
Set-Apercu 'CAP_TIW_BoutonsBarre' @{ Type = 'Barre'; Avant = (Get-ApBarre @{ Chat = $true }); Apres = (Get-ApBarre @{ Recherche = $null; VueTaches = $false }) }
Set-Apercu 'WU_WPFTweaksWidget' @{ Type = 'Barre'; Avant = $apBarre; Apres = (Get-ApBarre @{ Widgets = $false }); Note = 'Le bloc météo / actualités en bas à gauche disparaît.' }
Set-Apercu 'WA_Secondes' @{ Type = 'Barre'; Avant = $apBarre; Apres = (Get-ApBarre @{ Secondes = $true }) }
Set-Apercu 'WU_WPFToggleBatteryPercentage' @{ Type = 'Barre'; Avant = $apBarre; Apres = (Get-ApBarre @{ Batterie = $true }); Note = 'Sur un PC portable uniquement.' }
Set-Apercu 'WA_Transparence' @{ Type = 'Barre'; Avant = $apBarre; Apres = (Get-ApBarre @{ Opacite = 0.55 }); Fond = $true }
Set-Apercu 'CAP_TIW_Transparence' @{ Type = 'Barre'; Avant = (Get-ApBarre @{ Opacite = 0.7 }); Apres = (Get-ApBarre @{ Opacite = 1.0 }); Fond = $true; Note = 'Menus et barre deviennent opaques : un peu moins joli, un peu moins de travail pour la carte graphique.' }
Set-Apercu 'WA_DefenderIcone' @{ Type = 'Barre'; Avant = $apBarre; Apres = (Get-ApBarre @{ Bouclier = $false }); Note = 'Defender continue de protéger, seule l''icône part.' }

# ----- Écrans plein écran (verrouillage, connexion, écran bleu, démarrage) ---------------------------
Set-Apercu @('WA_EcranVerrouillage', 'EcranVerrouillage', 'WU_WPFToggleDisableLockscreen') @{ Type = 'Ecran'
    Avant = @{ Photo = $true; Heure = $true }
    Apres = @{ Photo = $true; Flou = $true; Connexion = $true }
    Note = 'Plus besoin de cliquer ou d''appuyer sur une touche : on arrive directement au mot de passe.' }
Set-Apercu @('WA_FlouConnexion', 'WU_WPFToggleLoginBlur') @{ Type = 'Ecran'
    Avant = @{ Photo = $true; Flou = $true; Connexion = $true }
    Apres = @{ Photo = $true; Connexion = $true } }
Set-Apercu 'WA_ReseauConnexion' @{ Type = 'Ecran'; Avant = @{ Photo = $true; Flou = $true; Connexion = $true; Reseau = $true; Arret = $true }; Apres = @{ Photo = $true; Flou = $true; Connexion = $true; Arret = $true } }
Set-Apercu 'WA_BoutonArret' @{ Type = 'Ecran'; Avant = @{ Photo = $true; Flou = $true; Connexion = $true; Reseau = $true; Arret = $true }; Apres = @{ Photo = $true; Flou = $true; Connexion = $true; Reseau = $true } }
Set-Apercu 'WA_DernierUtilisateur' @{ Type = 'Ecran'; Avant = @{ Photo = $true; Flou = $true; Connexion = $true }; Apres = @{ Photo = $true; Flou = $true; Connexion = $true; Anonyme = $true } }
Set-Apercu 'WA_OeilMotDePasse' @{ Type = 'Ecran'; Avant = @{ Photo = $true; Flou = $true; Connexion = $true; Oeil = $true }; Apres = @{ Photo = $true; Flou = $true; Connexion = $true } }
Set-Apercu @('WA_EcranBleuDetails', 'EcranBleuDetaille', 'WU_WPFToggleDetailedBSoD') @{ Type = 'Ecran'
    Avant = @{ Fond = '#0A63B5'; Lignes = @(':(', 'Votre PC a rencontré un problème', 'et doit redémarrer.'); Grand = $true }
    Apres = @{ Fond = '#0A63B5'; Lignes = @('DRIVER_IRQL_NOT_LESS_OR_EQUAL', 'Fichier en cause : nvlddmkm.sys', 'STOP 0x000000D1  (0x10, 0x2, 0x0, 0xFFFFF80…)', 'Collecte des données : 100 %') }
    Note = 'Avec le détail, tu sais quel pilote a planté (ici celui de la carte graphique).' }
Set-Apercu 'WA_MessagesDetailles' @{ Type = 'Ecran'
    Avant = @{ Fond = '#0B2A4A'; Lignes = @('', 'Arrêt en cours…'); Rond = $true }
    Apres = @{ Fond = '#0B2A4A'; Lignes = @('', 'Arrêt du service « Spouleur d''impression »…'); Rond = $true }
    Note = 'Si l''arrêt ou le démarrage bloque, tu vois sur quoi.' }
Set-Apercu 'WA_DerniereConnexion' @{ Type = 'Ecran'
    Avant = @{ Photo = $true; Flou = $true; Lignes = @('', '', 'Bienvenue') }
    Apres = @{ Photo = $true; Flou = $true; Lignes = @('Dernière connexion réussie :', 'aujourd''hui à 09:41', 'Échecs depuis : 0') } }

# ----- Fenêtres ----------------------------------------------------------------------------------------
Set-Apercu @('ThemeSombre', 'WU_WPFToggleDarkMode', 'CAP_TIW_ModeSombre') @{ Type = 'Fenetre'; Avant = @{ Sombre = $false }; Apres = @{ Sombre = $true } }
Set-Apercu 'WA_TitresColores' @{ Type = 'Fenetre'; Avant = @{ Sombre = $true }; Apres = @{ Sombre = $true; Titre = '#7C6CFF' }; Note = 'La barre de titre prend la couleur d''accent de Windows.' }
Set-Apercu 'WA_TitresInactifs' @{ Type = 'Fenetre'; Avant = @{ Sombre = $true; Inactive = '#E8E8E8' }; Apres = @{ Sombre = $true; Inactive = '#3A3F4B' }; Note = 'La fenêtre de derrière (inactive).' }
Set-Apercu 'WA_BorduresFines' @{ Type = 'Fenetre'; Avant = @{ Sombre = $true; Bordure = 4 }; Apres = @{ Sombre = $true; Bordure = 1 } }
Set-Apercu 'WA_DefilementFin' @{ Type = 'Fenetre'; Avant = @{ Sombre = $true; Defilement = 12 }; Apres = @{ Sombre = $true; Defilement = 6 } }
Set-Apercu @('WU_WPFTweaksDisplay', 'CAP_TIW_EffetsVisuels') @{ Type = 'Fenetre'; Avant = @{ Sombre = $true; Ombre = $true; Arrondi = $true }; Apres = @{ Sombre = $true }
    Note = 'Plus d''ombres, d''animations ni de coins arrondis : plus sec, mais plus réactif.' }

# ----- Menu Démarrer, recherche, Alt+Tab, bureau ----------------------------------------------------------
Set-Apercu 'WU_WPFToggleStartMenuRecommendations' @{ Type = 'Demarrer'; Avant = @{ Recommandes = $true }; Apres = @{ Recommandes = $false } }
Set-Apercu @('RechercheWeb', 'WA_RechercheWeb', 'WU_WPFToggleBingSearch') @{ Type = 'Recherche'; Avant = @{ Web = $true }; Apres = @{ Web = $false }; Note = 'Ce que tu tapes reste sur ton PC au lieu de partir chez Bing.' }
Set-Apercu 'WA_AltTabClassique' @{ Type = 'AltTab'; Avant = @{ Classique = $false }; Apres = @{ Classique = $true } }
Set-Apercu 'WA_VersionBureau' @{ Type = 'Bureau'; Avant = @{}; Apres = @{ Version = $true } }
