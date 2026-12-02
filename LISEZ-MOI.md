# Tweakium 3

Ton outil de réglages Windows 11, entièrement en français, qui contient **tout WinUtil (ChrisTitusTech), tout Ultimate (FR33THY), le pack OPTI W11 de CAPET et les réglages de Winaero Tweaker**. Rien n'est mis de côté : ce qui est risqué est simplement marqué en orange ou en rouge, jamais coché d'avance, et l'outil te demande pour chacun si tu veux le faire.

Seule exception : le script « Keys » d'Ultimate, qui active Windows illégalement. Il n'est pas inclus.

## Rangement par thème (dernière mise à jour)

- Plus de page par outil : tout est rangé **par thème**, toutes sources mélangées. Les pages sont Jeu et performances, Graphismes, Alimentation et démarrage, Confidentialité, Interface, Explorateur, Réseau, Mises à jour, Sécurité, Applis Windows, Services, Logiciels et Outils. Un petit badge gris indique d'où vient chaque réglage (Ma sélection, WinUtil, CAPET, Winaero, Ultimate).
- **27 doublons fusionnés** : un même réglage présent dans plusieurs outils n'apparaît qu'une fois, avec toutes ses sources.
- Les **scripts Ultimate** sont dans les mêmes pages, avec un badge orange « Script » et un bouton « Lancer ».
- **Profils en un clic** (Accueil) : Recommandé, Gamer, Stream / Gaming, Bureautique, Minimal. Un profil coche tout ce qui va avec dans toutes les pages ; rien n'est appliqué avant « Appliquer tout ce qui est coché », et chaque élément orange ou rouge demande confirmation.
- **Services** : chaque service dit maintenant *ce que ça casse* (applis, jeux, anti-triche, imprimante, Bluetooth, VPN, webcam, OBS…), avec des badges bleus par usage. 25 services sont passés de vert à orange après vérification. Les profils ne coupent que les services verts sans usage particulier.
- **Logiciels** présentés comme dans WinUtil (une colonne par catégorie), avec l'**icône officielle** de chaque logiciel, téléchargée depuis le site de l'éditeur au premier affichage et gardée dans `C:\ProgramData\Tweakium\icones`.
- Plus fluide : les pages se préparent en arrière-plan quand l'outil est inactif, et le panneau de droite ne relit plus le registre à chaque carte survolée.
- `Lancer.cmd` et `Lancer-Simulation.cmd` gardent la fenêtre ouverte en cas d'erreur et écrivent `dernier-lancement.txt`.

## Nouveau dans la version 3.4

- **Menu clic droit** : aperçu du vrai menu de Windows 11 (et de « Afficher plus d'options »), avec les vraies icônes des applis, mis à jour quand tu coupes une entrée. 7-Zip et WinRAR : chaque option de leur sous-menu a son interrupteur ; les sous-menus des autres applis aussi.
- **Profil complet** : « Enregistrer mon profil » / « Charger un profil » (Accueil). Il est aussi rangé automatiquement dans chaque sauvegarde.
- **Après réinstallation** : remet fichiers, applis (winget), pilotes, Wi-Fi et profil en une fois.
- **Démarrage** : ce qui se lance avec Windows (programmes, dossier Démarrage, applis du Store, tâches planifiées), avec le temps que chacun fait perdre au démarrage d'après Windows.
- **Mesures** : démarrage, mémoire, processus, services, latence (DPC et interruptions), comparés à la première mesure.
- **Mises à jour** : écris `utilisateur/depot` dans `depot-github.txt` une fois l'outil publié ; il te prévient quand une nouvelle version sort (À propos > Mettre à jour).
- **Moins de pages** : Explorateur est dans Interface, Réseau dans « Confidentialité et réseau ».

## Nouveau dans la version 3.3

- **Ton PC est détecté au lancement** (carte graphique, processeur, portable ou fixe, Bluetooth, Wi-Fi, imprimante, logiciels installés). Les réglages qui ne le concernent pas sont masqués ; l'interrupteur « Ce qui ne concerne pas ce PC » de l'accueil les réaffiche.
- **Packs** : dans chaque section, les réglages sûrs sont regroupés en une seule ligne « Pack sûr » qu'on peut déplier.
- **Moins de texte** : plus de badges de source sur les lignes. Les sources et licences sont dans la page **Crédits**.
- **Clé USB** : toutes les options de Rufus (GPT ou MBR, FAT32 ou NTFS, taille d'unité, nom, formatage complet, test des blocs défectueux, Windows To Go) et la personnalisation de Windows (sans TPM ni Secure Boot, sans compte Microsoft, compte local, même région que ce PC, sans questions de collecte, sans BitLocker automatique). L'ISO téléchargé par l'outil est proposé d'office.
- **Pilotes** : seulement les pilotes utiles, en dernière version, sans les logiciels des marques. Pilote Nvidia allégé (Game Ready ou Studio) avec le panneau de configuration NVIDIA classique, sans Store ni Nvidia App.
- **Menu clic droit** : tout ce que Windows et les applis y ajoutent, rangé par appli, à masquer ou réafficher.
- **Tweakium.exe** : voir « Fabriquer le .exe » plus bas.

## Nouveau dans la version 3

- **Nouvelle interface** : thème sombre, barre latérale avec icônes fines (Segoe Fluent), cartes avec interrupteurs, recherche et filtres par couleur sur chaque page, panneau de détail à droite qui explique la ligne survolée, page d'accueil avec statistiques et « Tout annuler ».
- **CAPET** (51) : tout le pack « OPTI W11 CAPET » analysé et réécrit (réglages .reg gaming et globaux, courbe de souris MarkC, plan Performances ultimes, désinstallation d'Edge et WebView, plugins ThisIsWin11, liste d'IP de télémétrie, liste d'applis). Les .exe du pack ne sont pas utilisés : l'onglet Outils ouvre leurs sites officiels.
- **Winaero** (74 + 3 actions) : les réglages de Winaero Tweaker qui existent sous Windows 11, réécrits dans l'outil. Le logiciel Winaero lui-même interdit d'être redistribué, donc aucun de ses fichiers n'est inclus ; la page Winaero liste aussi ce qui ne s'applique pas à Windows 11. Site officiel : https://winaero.com/winaero-tweaker/
- **Services** : seuls les services qu'on peut vraiment couper sont proposés (191). Les 31 services indispensables (Thèmes, notifications, horloge, licences, Store, clavier/souris...) sont affichés à part, « à garder », avec la raison, et ne peuvent pas être cochés.

## Ce qu'il y a dans le dossier

| Fichier ou dossier | Rôle |
|---|---|
| `Lancer.cmd` | Double-clic pour lancer l'outil |
| `Lancer-Simulation.cmd` | Essai à blanc : tu peux tout cliquer, rien n'est modifié |
| `Tweakium.ps1` | Le moteur et la fenêtre |
| `catalogue\` | Tous les réglages (Mes réglages, WinUtil, CAPET, Winaero, Services, Ultimate, Logiciels) |
| `Ultimate\` | Les 103 scripts d'Ultimate (téléchargements GitHub remplacés par les sites officiels) |
| `LICENCES-TIERS.txt` | Licences et crédits des projets repris |
| `lanceur\` | Source de `Tweakium.exe` (un seul fichier) et `Compiler-Exe.cmd` pour le fabriquer |

Garde tous ces fichiers ensemble.

## Comment le lancer

1. **Première fois : double-clique sur `Lancer-Simulation.cmd`.** Accepte la demande des droits administrateur. Un badge « SIMULATION » s'affiche dans la barre latérale : le journal (bouton en bas à gauche) montre ce qui serait fait, sans rien écrire.
2. Ensuite, double-clique sur **`Lancer.cmd`**.

Si Windows affiche « Windows a protégé votre ordinateur », clique sur **Informations complémentaires** puis **Exécuter quand même** (script non signé, c'est normal).

### Fabriquer le .exe

Double-clique sur `lanceur\Compiler-Exe.cmd` : il crée `Tweakium.exe` avec le compilateur C# déjà présent dans Windows (rien n'est téléchargé). **C'est l'application complète en un seul fichier** : tous les scripts, le catalogue et Ultimate sont à l'intérieur et tournent en mémoire, sans fenêtre PowerShell et sans rien extraire. Elle a son icône, demande les droits administrateur et ajoute « Tweakium » au menu Démarrer au premier lancement. Seuls tes réglages faits, profils et le journal `dernier-lancement.txt` sont écrits dans `C:\ProgramData\Tweakium` (gardés d'une version à l'autre), et les scripts Ultimate vont dans un dossier temporaire seulement quand tu en lances un. `Tweakium.exe -Simulation` lance l'essai à blanc. Le menu texte (`-Console`) reste disponible avec `Lancer.cmd`. Après une modification des scripts, refais le .exe.

Menu texte (sans fenêtre) : `powershell.exe -ExecutionPolicy Bypass -File .\Tweakium.ps1 -Console`

## Les couleurs

- **Vert, « Sûr »** : sans risque pour ton usage.
- **Orange, « Attention »** : marche bien, mais coupe quelque chose que tu pourrais utiliser. Lis la description.
- **Rouge, « Risqué »** : peut casser une fonction importante (sécurité, son HDMI, mises à jour, multijoueur...).

Au moment d'appliquer, chaque élément orange ou rouge s'affiche dans une fenêtre avec son explication et son risque : **Oui** l'applique, **Non** le passe, **Annuler** arrête tout sans rien modifier.

## Les pages

- **Accueil** : chiffres clés, ce que l'outil a déjà appliqué, bouton « Tout annuler », légende des couleurs.

- **Mes réglages** (37) : la sélection triée pour ton PC. Boutons « Recommandé » (le bon équilibre) et « Agressif » (Windows le plus minimal).
- **WinUtil** (119) : tous les réglages de WinUtil traduits, essentiels, avancés, préférences, fonctions Windows (.NET 3.5, WSL, Bac à sable...), suppression d'applis Windows, DNS (un seul à la fois) et options de mises à jour.
- **CAPET** (51) : le pack OPTI W11. « Cocher le pack de base » sélectionne les réglages verts du pack.
- **Winaero** (74) : apparence, comportement, connexion, barre des tâches, menu contextuel, Explorateur, réseau, comptes, Defender. En bas, la liste des fonctions de Winaero qui n'existent pas sous Windows 11.
- **Services** (191 au choix + 31 à garder) : chaque service est expliqué en une phrase, avec son type de démarrage actuel dans le panneau de droite. Tu coches ceux que tu veux couper. « Absent » = ce service n'existe pas sur ton Windows.
- **Ultimate** (103) : chaque script s'ouvre dans sa propre fenêtre avec son menu (souvent 1 = appliquer, 2 = remettre par défaut). Certains textes de ces menus restent en anglais. Quand un script avait besoin d'un programme pris sur le GitHub de l'auteur, il s'arrête et t'ouvre le site officiel à la place. « Site officiel » ou « Voir Logiciels » ouvre juste la page de l'outil.
- **Logiciels** (239) : toutes les applis de WinUtil, avec recherche. Installation, désinstallation et mise à jour par **winget** (sources officielles), dans une fenêtre à part. Descriptions en anglais (reprises de WinUtil). Sur LTSC, winget manque souvent : onglet Outils, **« Installer ou réparer winget »** d'abord.
- **Outils** : sites officiels (OCCT, CPU-Z, GPU-Z, DDU, Nvidia, et les outils du pack CAPET : ISLC, MSI util, Windows Update Blocker, ThisIsWin11...), actions de CAPET et Winaero (nettoyage de disque, cache d'icônes...), actions ponctuelles de WinUtil (réparer Windows Update, réinitialiser le réseau, SFC/DISM, AutoLogon, O&O ShutUp10++, WinUtil d'origine pour MicroWin...) et raccourcis vers les panneaux de Windows.
- **À propos** : fonctionnement et crédits.

## Annulation

- Réglages de **Mes réglages, WinUtil, CAPET, Winaero et Services** : avant d'écrire, l'outil enregistre la valeur d'origine dans `C:\ProgramData\Tweakium\etat.json`. Le bouton **Annuler** de chaque ligne remet exactement l'état d'avant. Colonne de statut : *Appliqué* (annulable), *Déjà en place*, *Non appliqué*, *Absent*.
- **Pas d'annulation** (signalé dans la description et la fenêtre de confirmation) : suppression d'applis Windows, quelques scripts WinUtil ponctuels, « Mises à jour : remettre par défaut ».
- **Scripts Ultimate** : ils gèrent eux-mêmes leur retour en arrière (option « défaut » de leur menu). La description indique comment revenir.
- Dans tous les cas, un **point de restauration** Windows est créé avant chaque série (Outils > Restauration du système).
- Journal complet : `C:\ProgramData\Tweakium\journal.txt`. Ne supprime pas ce dossier si tu veux pouvoir annuler.

## Ordre conseillé

1. Vérifie la RAM d'abord : XMP dans le BIOS puis 30 à 60 min d'**OCCT**. Une erreur = la cause des freezes.
2. Pilote Nvidia propre : DDU en mode sans échec, puis le pilote officiel.
3. **Mes réglages > Recommandé**, redémarrage. Joue quelques jours.
4. Ensuite seulement, pioche dans WinUtil, CAPET, Winaero, Services et Ultimate, quelques éléments à la fois, en lisant chaque description. Comme ça, si quelque chose casse, tu sais quoi annuler.

## Crédits et licence

Code repris ou adapté, et traduit en français, de :
- **ChrisTitusTech/winutil**, Copyright (c) 2022 CT Tech Group LLC, licence MIT, https://github.com/ChrisTitusTech/winutil
- **FR33THYFR33THY/Ultimate**, Copyright (c) FR33THY, licence MIT, https://github.com/FR33THYFR33THY/Ultimate

- **Pack « OPTI W11 CAPET »** (chaîne YouTube CAPET) : réglages et listes réécrits à partir des fichiers texte du pack, qui reprend notamment **builtbybel/ThisIsWin11** (licence MIT) et la liste d'IP de **crazy-max/WindowsSpyBlocker** (licence MIT).
- **Winaero Tweaker** (Sergey Tkachenko, https://winaero.com) : seules les idées de réglages sont reprises, réécrites ; aucun fichier de Winaero n'est inclus (sa licence interdit la redistribution).

Textes complets dans `LICENCES-TIERS.txt`. Fourni tel quel, sans garantie, comme les deux projets d'origine.
