<p align="center">
  <img src="banner-fr.png" alt="Tweakium" width="100%">
</p>

<p align="center">
  <a href="../README.md">English</a> · <b>Français</b> · <a href="README.es.md">Español</a> · <a href="README.pt.md">Português</a> · <a href="README.de.md">Deutsch</a>
</p>

<p align="center">
  <a href="https://github.com/ireptorr/Tweakium/releases/latest"><img src="https://img.shields.io/github/v/release/ireptorr/Tweakium?label=version&display_name=tag&color=3b6cf0&cacheSeconds=1800" alt="Dernière version"></a>
  <a href="https://github.com/ireptorr/Tweakium/releases"><img src="https://img.shields.io/github/downloads/ireptorr/Tweakium/total?label=t%C3%A9l%C3%A9chargements&color=2ea44f" alt="Téléchargements"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows&logoColor=white" alt="Windows 10 et 11">
  <img src="https://img.shields.io/badge/langues-FR%20%7C%20EN%20%7C%20ES%20%7C%20PT%20%7C%20DE-6a4fd8" alt="5 langues">
  <img src="https://img.shields.io/badge/installation-aucune%2C%20un%20seul%20.exe-8957e5" alt="Rien à installer">
  <a href="../LICENSE"><img src="https://img.shields.io/badge/licence-MIT-f0883e" alt="Licence MIT"></a>
</p>

<h3 align="center">Les meilleurs réglages de Windows dans une seule appli, expliqués avec des mots simples.<br>Chaque interrupteur montre ton PC tel qu'il est, et chaque changement s'annule en un clic.</h3>

<p align="center">
  <a href="https://github.com/ireptorr/Tweakium/releases/latest/download/Tweakium.exe"><img src="https://img.shields.io/badge/T%C3%A9l%C3%A9charger-Tweakium.exe-2ea44f?style=for-the-badge&logo=windows&logoColor=white" alt="Télécharger Tweakium.exe"></a>
</p>

**Tweakium** réunit les meilleurs réglages des tweakers Windows les plus connus dans une seule appli rapide : jeu, performances, confidentialité, interface, Explorateur, services, menu clic droit, Nvidia, carte réseau, navigateurs, pilotes, logiciels, diagnostic et réinstallation propre de Windows. Chaque réglage dit ce qu'il fait et ce que tu perds : débutants comme experts savent toujours ce qu'ils allument.

## ⬇️ Télécharger

1. Télécharge **[Tweakium.exe](https://github.com/ireptorr/Tweakium/releases/latest/download/Tweakium.exe)** : un seul fichier, rien à installer.
2. Double-clique dessus et accepte la demande administrateur.

C'est tout. Au premier lancement, Tweakium s'ajoute au menu Démarrer et s'ouvre dans la langue de ton Windows (français, anglais, espagnol, portugais ou allemand). La langue et le thème se changent à tout moment en bas du menu.

🔄 **Tweakium se met à jour tout seul.** Quand une nouvelle version sort, un bandeau (et une notification Windows) te propose de l'installer. Tweakium se remplace et se rouvre de lui-même, et tout ce que tu as fait est gardé.

> [!TIP]
> **Envie de tout voir sans rien changer ?** Lance `Tweakium.exe -Simulation`. Tu peux tout cliquer : rien n'est écrit sur ton PC.

> [!NOTE]
> **« Windows a protégé votre ordinateur » ?** Le .exe n'est pas encore signé, donc SmartScreen peut afficher ce message les premiers temps. Clique sur *Informations complémentaires*, puis *Exécuter quand même*. Tout le code source est ici, et tu peux [fabriquer le .exe toi-même](#-fabriquer-le-exe).

<p align="center">
  <img src="screenshots/fr/home-black.png" alt="Accueil de Tweakium" width="100%">
</p>

## 🎉 Nouveau dans Tweakium 1.0

La première version stable, après deux bêtas.

- 🪟 **Quelle version de Windows choisir ?** Un tableau clair par usage et par ISO, avec Windows 11 IoT Entreprise LTSC 2024 recommandé pour un PC léger et calme, et une note honnête sur ce que ça change pour les FPS.
- ⚡ **L'ISO de Windows se télécharge dans Tweakium**, sans ouvrir de navigateur : Windows 11 et 10 directement chez Microsoft, les éditions LTSC depuis des copies vérifiées sur plusieurs serveurs à la fois, chaque fichier comparé à l'empreinte SHA-256 de Microsoft.
- 🔔 **Notifications Windows** quand une longue tâche est finie, quand une nouvelle version sort, ou quand Windows défait un de tes réglages. Tweakium peut aussi continuer en fond, près de l'horloge.
- 🔄 **Mise à jour comme une appli normale** : un clic, Tweakium se remplace et revient quelques secondes plus tard.
- 🎯 **Chaque réglage vérifié par des mesures indépendantes** : tout ce qui a un vrai inconvénient est orange et hors des profils joueurs, et rien qui casse Alt+Tab, Discord ou les overlays n'est jamais conseillé aux joueurs.
- 🪜 **Les étapes de réinstallation s'enchaînent** : quand une étape réussit, la page glisse vers la suivante.
- 🎨 **Un look plus calme** : une couleur par page, les vrais logos des logiciels, des détails plus clairs.

<!-- update-1.0 -->

### 📦 Mise à jour du 5 décembre 2026

Le `Tweakium.exe` de la version 1.0 a été remplacé par une nouvelle compilation qui ajoute :

- 🧹 **Une nouvelle page Nettoyage** (*Système*, en premier) : elle lit les règles de Winapp2 et de FluentCleaner et ne montre que les applis trouvées sur ton PC, avec la taille avant de supprimer quoi que ce soit. Chaque ligne dit ce qui part, ce qui se passe après et si c'est risqué. Rien d'orange ou de rouge n'est coché d'office, et les mots de passe, cookies, historique et onglets des navigateurs ne sont jamais touchés. La tuile *Nettoyer le PC* de l'Accueil lance maintenant la sélection sans risque, montre d'abord la taille et ne reste plus bloquée.
- ✨ **Effets visuels, un interrupteur par case** : la page *Interface* a une catégorie *Effets visuels* avec les 17 cases des Options de performances de Windows, chacune avec son interrupteur, appliquées tout de suite sans fermer la session. *Tout couper* fait comme « Ajuster afin d'obtenir les meilleures performances » de Windows, mais garde le lissage des polices et les miniatures.
- 🗑️ **Une désinstallation qui attend la vraie fin** : Tweakium suit le désinstalleur même quand il se relance ailleurs ou passe la main à Steam ou Epic Games, puis cherche les restes tout seul, désormais aussi les types de fichiers, les liens, les entrées du clic droit et les extensions de l'Explorateur.
- 🚀 **Lancer Tweakium avec Windows**, caché près de l'horloge et prêt à te prévenir. Éteint d'office, dans *À propos › Notifications*.
- 🖼️ **Plus de carrés noirs** sur les icônes du Bureau quand on retire les flèches des raccourcis : Tweakium utilise une vraie icône transparente, et répare les PC où l'ancien réglage les avait laissés.
- 💬 **Un menu plus clair** : la bulle de chaque ligne dit ce que compte son nombre, les navigateurs ont leurs vrais logos, et les champs de recherche ont un bouton pour s'effacer.

Le numéro de version reste 1.0, donc la mise à jour dans l'appli ne propose pas cette compilation : si tu as téléchargé Tweakium 1.0 avant, [télécharge-le à nouveau](https://github.com/ireptorr/Tweakium/releases/latest/download/Tweakium.exe) et mets-le à la place de l'ancien fichier. Tes réglages sont gardés.

<!-- /update-1.0 -->

## ✨ Points forts

- 🔘 **Un interrupteur par réglage**, qui montre l'état réel de ton PC, même ce que Windows ou un autre outil a déjà fait. Tu l'allumes, c'est fait tout de suite ; tu l'éteins, c'est annulé. Un message en bas confirme chaque changement, avec un bouton pour l'annuler.
- 🟢 **Le risque en toutes lettres** : *Sans risque*, *Prudence*, *Risqué*. Les réglages orange et rouges ne sont jamais activés sans te demander.
- 🚀 **Optimiser mon PC** : dis à Tweakium à quoi sert ton PC (jeu, stream, bureau, ou le plus léger possible). Tu vois la liste d'abord, puis il applique le profil qui va avec.
- 📖 **Pensé pour les débutants** : une phrase courte sous chaque réglage, et toute l'explication (pour qui, ce que tu perds) dans *Détails*. Chaque sigle est expliqué.
- 🧩 **Tous les tweakers réunis, une seule ligne par chose** : un réglage présent dans plusieurs outils n'apparaît qu'une fois, avec le même état partout.
- 🤖 **Copilot, Recall et l'IA de Windows** dans une section à part, et des lots d'applis à supprimer d'un coup : vieilles applis Microsoft, jeux préinstallés, applis sponsorisées, utilitaires du fabricant.
- 🩺 **Diagnostic** : pourquoi ton PC gèle ou plante (journaux de Windows, écrans bleus, erreurs matérielles), santé des disques, températures de la carte graphique, test de la mémoire, ce qui freine ton matériel, et les images par seconde dans tes jeux avant et après tes réglages.
- 🔁 **Réglages surveillés** : quand une mise à jour de Windows remet quelque chose, Tweakium te le dit et le refait en un clic.
- 💿 **Réinstaller Windows sans prise de tête** : sauvegarde, choix et téléchargement de l'ISO, clé USB avec toutes les options de Rufus, et même **ton profil et Tweakium dans l'ISO** pour que ton nouveau Windows soit réglé dès le premier démarrage.
- 📊 **De vraies barres de progression** partout : pourcentage, taille, vitesse et temps restant.
- ⚡ **Interface native et rapide** (C# et WPF) : les pages s'ouvrent tout de suite, et aucune fenêtre PowerShell ne s'ouvre jamais.
- 🌓 **4 thèmes** (Système, Noir, Blanc, Bleu nuit) et **5 langues**, qui changent instantanément.
- ♿ **Utilisable au clavier** : focus toujours visible, boutons nommés, contrastes WCAG dans tous les thèmes.

## 🖼️ Captures

<table>
  <tr>
    <td width="50%"><img src="screenshots/fr/gaming.png" alt="Jeu et performances"><br><sub>🎮 <b>Jeu et performances</b> : un interrupteur par réglage, et tous les réglages sans risque de la page en un clic.</sub></td>
    <td width="50%"><img src="screenshots/fr/optimize-my-pc.png" alt="Optimiser mon PC"><br><sub>🚀 <b>Optimiser mon PC</b> : choisis à quoi sert ton PC, Tweakium fait le reste.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="screenshots/fr/cleanup.png" alt="Nettoyage"><br><sub>🧹 <b>Nettoyage</b> : caches, journaux et fichiers temporaires des applis de ton PC, avec la taille et le risque de chaque ligne.</sub></td>
    <td width="50%"><img src="screenshots/fr/reinstall.png" alt="Réinstaller Windows"><br><sub>💿 <b>Réinstallation</b> : télécharger, sauvegarder, créer ton ISO et la clé USB, étape par étape.</sub></td>
  </tr>
</table>

<details>
<summary>📸 <b>Plus de captures</b> (10)</summary>

<table>
  <tr>
    <td width="50%"><img src="screenshots/fr/visual-effects.png" alt="Effets visuels"><br><sub>✨ <b>Effets visuels</b> : les 17 cases des Options de performances de Windows, un interrupteur chacune, appliquées tout de suite.</sub></td>
    <td width="50%"><img src="screenshots/fr/which-windows.png" alt="Quelle version de Windows choisir"><br><sub>🪟 <b>Quelle version choisir</b> : toutes les éditions côte à côte, par usage.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="screenshots/fr/install.png" alt="Installer des logiciels"><br><sub>📦 <b>Installer</b> : des centaines d'applis avec leurs vrais logos, installées par winget.</sub></td>
    <td width="50%"><img src="screenshots/fr/file-explorer.png" alt="Réglages de l'Explorateur Windows"><br><sub>📁 <b>Explorateur Windows</b> : tout ce qui le concerne sur une seule page.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="screenshots/fr/diagnostics.png" alt="Diagnostic"><br><sub>🩺 <b>Diagnostic</b> : gels, plantages, disques et températures, expliqués.</sub></td>
    <td width="50%"><img src="screenshots/fr/browsers.png" alt="Réglages des navigateurs"><br><sub>🌐 <b>Navigateurs</b> : Chrome, Brave, Firefox et Edge allégés par leurs stratégies officielles.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="screenshots/fr/uninstall.png" alt="Désinstaller des logiciels"><br><sub>🗑️ <b>Désinstaller</b> : le désinstalleur officiel, puis tout ce qu'il laisse derrière lui.</sub></td>
    <td width="50%"><img src="screenshots/fr/startup.png" alt="Programmes au démarrage"><br><sub>▶️ <b>Démarrage</b> : un conseil d'une ligne sous les programmes que Tweakium connaît.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="screenshots/fr/update.png" alt="Une nouvelle version est disponible"><br><sub>🔄 <b>Mises à jour</b> : une nouvelle version s'installe en un clic.</sub></td>
    <td width="50%"><img src="screenshots/fr/home-white.png" alt="Thème Blanc"><br><sub>🌓 <b>Thème Blanc</b> : ou Noir, Bleu nuit, ou comme Windows.</sub></td>
  </tr>
</table>

</details>

## 🧰 Ce qu'il y a dedans

| | |
|---|---|
| 🎮 **Performances** | Jeu et performances, graphismes, alimentation et démarrage, souris, latence, Game Mode, réglages GPU. |
| 🟩 **Nvidia** | Tout le panneau de configuration Nvidia (réglages 3D, G-SYNC, écrans, couleurs, mise à l'échelle, RTX Video) et un Profile Inspector intégré, directement par le pilote, rien d'autre à installer. |
| 🔌 **Carte réseau** | Les réglages cachés de ta carte (économies d'énergie, contrôle de flux, mémoires, modération des interruptions, Nagle), seulement ce que ton pilote propose, avec un conseil pour chacun. |
| 🔒 **Confidentialité** | Télémétrie, pubs, pistage, Copilot et Recall, suggestions, historique, DNS, listes de blocage du pare-feu. |
| 🌐 **Navigateurs** | Chrome, Brave, Firefox et Edge allégés par leurs **stratégies officielles** : plus de fond qui tourne, de télémétrie, de pubs ni de gadgets. |
| 🎨 **Apparence** | Barre des tâches, menu Démarrer, les **effets visuels** de Windows avec un interrupteur par case, une page **Explorateur Windows** qui regroupe tout, et l'aperçu du vrai menu clic droit pour retirer ce que tu ne veux pas. |
| ⚙️ **Système** | Une page **Nettoyage** (caches, journaux et fichiers temporaires des applis de ton PC, chaque ligne dit ce qui part et si c'est risqué), applis Windows, services rangés par risque (Tweakium te demande ce que tu utilises avant de couper), mises à jour, sécurité, outils et réparations ponctuelles. |
| 🩺 **Diagnostic** | Gels et plantages, santé des disques, températures, test de la mémoire, conseils matériels, et mesures de FPS, de démarrage et de latence. |
| 📦 **Logiciels** | Installer des centaines d'applis avec winget, les désinstaller proprement avec leurs restes, trier le démarrage, et seulement les pilotes utiles. |
| 💿 **Réinstaller Windows** | Quelle version choisir, l'ISO téléchargé dans l'appli, la sauvegarde, ton propre ISO avec ta langue et ton profil, la clé USB, et tout remettre en place après. |
| 🔔 **Tweakium** | Mises à jour en un clic, notifications Windows, mode en fond près de l'horloge, lancement avec Windows, et les crédits de chaque source. |

## 🛡️ Pensé pour ne rien casser

- ↩️ Avant d'écrire quoi que ce soit, Tweakium garde l'ancienne valeur : éteindre un interrupteur remet exactement l'état d'avant, et **Tout annuler** sur l'Accueil défait tout ce qu'il a changé. Tout ce qui est marqué *Déjà fait* peut revenir au réglage de Windows.
- 🛟 Un point de restauration Windows est créé avant ton premier changement de la session.
- 🔍 Ton matériel est détecté : ce qui ne concerne pas ton PC est masqué, et les réglages qui lui feraient du tort ne sont pas proposés (PC portables compris).
- ✅ Les programmes ne sont téléchargés que sur le **site officiel** de leur éditeur, et leurs signatures ou empreintes SHA-256 sont vérifiées (Rufus, PresentMon, pilotes, ISO de Windows, mises à jour de Tweakium).
- 🚫 Aucune activation pirate de Windows n'est incluse.

## 📂 Où sont mes données ?

Tweakium tourne entièrement depuis son .exe et n'écrit que dans :

- `C:\ProgramData\Tweakium` : l'état avant tes réglages (pour pouvoir annuler), tes profils, ton thème, ta langue et tes choix de notifications, le journal `dernier-lancement.txt`, les outils officiels téléchargés à ta demande, et les sauvegardes faites avant une désinstallation ;
- `C:\Program Files\Tweakium\WebView2` : les bibliothèques de la fenêtre web intégrée, copiées là la première fois qu'une page d'hébergeur s'ouvre ;
- `%TEMP%` : des fichiers temporaires (un ISO en cours de création, par exemple), effacés ensuite.

## 🔨 Fabriquer le .exe

Tout se fait avec le compilateur C# déjà présent dans Windows (.NET Framework 4), sans rien télécharger :

1. Clone ou télécharge ce dépôt.
2. Double-clique sur `build\Build-Exe.cmd`.

`Tweakium.exe` apparaît à la racine du dépôt. L'interface vient de `app\` (C# et WPF) ; le moteur (`engine\Tweakium.ps1`), les catalogues (`engine\catalogue\`), les scripts Ultimate (`engine\Ultimate\`) et les traductions (`languages\`) sont rangés dans le .exe et exécutés en mémoire avec le PowerShell de Windows. GitHub Actions compile et teste chaque changement.

## ⚠️ Avertissement

Tweakium modifie des réglages profonds de Windows. Lis la description des réglages orange et rouges avant de les allumer. Le logiciel est fourni tel quel, sans garantie (voir la [licence](../LICENSE)).

## 🙏 Crédits

Tweakium n'existerait pas sans ces projets. Merci à leurs auteurs !

- **[WinUtil](https://github.com/ChrisTitusTech/winutil)** de Chris Titus Tech, licence MIT.
- **[Ultimate](https://github.com/FR33THYFR33THY/Ultimate)** de FR33THY, licence MIT. Ses réglages sont devenus des interrupteurs et des boutons d'Outils ; trois scripts restent inclus, pour un jeu précis.
- **Pack « OPTI W11 »** de [CAPET](https://www.youtube.com/user/capetlevrai) : réglages repris et réécrits.
- **[ThisIsWin11](https://github.com/builtbybel/ThisIsWin11)** de Builtbybel, licence MIT : tous ses réglages, plugins et scripts sont réécrits dans Tweakium.
- **[WindowsSpyBlocker](https://github.com/crazy-max/WindowsSpyBlocker)** de CrazyMax, licence MIT : ses listes de blocage (pare-feu et fichier hosts).
- **[Win11Debloat](https://github.com/Raphire/Win11Debloat)** de Raphire, licence MIT : ses réglages, listes d'applis et tâches de télémétrie sont réécrits dans Tweakium, et son modèle de menu Démarrer vide est repris tel quel.
- **[Winaero Tweaker](https://winaero.com/winaero-tweaker/)** de Sergey Tkachenko : seules les idées sont reprises et réécrites. Aucun fichier de Winaero n'est inclus.
- **[GamingPCSetup](https://github.com/djdallmann/GamingPCSetup)** de djdallmann : les mesures indépendantes derrière les conseils de la page Carte réseau et plusieurs réglages (son pendant les appels, TRIM du SSD, NetBIOS, caches de shaders, tâches de fond). Aucun fichier repris.
- La documentation de **Microsoft** et d'**Intel** sur les cartes réseau : conseils réécrits pour la page Carte réseau.
- **[NVAPI](https://github.com/NVIDIA/nvapi)** de Nvidia, licence MIT : la liste officielle des réglages du pilote.
- **[Nvidia Profile Inspector](https://github.com/Orbmu2k/nvidiaProfileInspector)** d'Orbmu2k, licence MIT : noms et valeurs des réglages cachés et format `.nip`. Son .exe n'est ni inclus ni lancé.
- **[RTX Video Tuner](https://github.com/marcmy/RTX-Video-Tuner)** de marcmy, licence MIT : où le pilote range les réglages vidéo RTX.
- **[Rufus](https://github.com/pbatard/rufus)** et **[Fido](https://github.com/pbatard/Fido)** de Pete Batard, GPLv3 : utilisés depuis leurs dépôts officiels, non inclus.
- **[massgrave.dev](https://massgrave.dev/)** : la liste des ISO officielles de Microsoft (téléchargement seulement, aucun script d'activation).
- **[Internet Archive](https://archive.org/)** : copies publiques des ISO de Windows, prises seulement si leur empreinte est celle de Microsoft.
- **[WebView2](https://www.nuget.org/packages/Microsoft.Web.WebView2)** de Microsoft, licence BSD : la fenêtre intégrée où s'ouvre la page d'un hébergeur de fichiers.
- **[Winapp2](https://github.com/MoscaDotTo/Winapp2)**, licence CC BY-SA 4.0 : `Winapp2.ini`, la liste des caches, journaux et fichiers temporaires de milliers d'applis, incluse sans changement pour la page Nettoyage (seules ses règles sûres sont montrées).
- **[FluentCleaner](https://github.com/builtbybel/FluentCleaner)** de Builtbybel, licence MIT : l'idée de la page Nettoyage et ses règles du Nettoyage de disque de Windows (`Winsys.ini`, `Winsys2.ini`), incluses sans changement. Le moteur de nettoyage est réécrit dans Tweakium ; le .exe de FluentCleaner n'est ni inclus ni lancé.
- **[PresentMon](https://github.com/GameTechDev/PresentMon)** d'Intel, licence MIT : mesure des images par seconde, téléchargé depuis son dépôt officiel, non inclus.
- **[Disable Passkeys](https://chromewebstore.google.com/detail/oapdndjfcfdeimbeemphceonhagcnlml)** de TheConfax, licence MIT : extension installée depuis les boutiques officielles des navigateurs, seulement si tu allumes le réglage qui bloque les clés d'accès.

Le détail et les textes des licences sont dans [`THIRD-PARTY-LICENSES.txt`](../THIRD-PARTY-LICENSES.txt) et dans la page **Crédits** de l'application.

## 📄 Licence

[MIT](../LICENSE) © 2026 ireptorr
