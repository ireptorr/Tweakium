<p align="center">
  <img src="docs/banniere.png" alt="Tweakium" width="100%">
</p>

<p align="center">
  <img src="https://img.shields.io/badge/version-1.0%20(en%20cours)-3b6cf0" alt="Version 1.0 en cours">
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4" alt="Windows 10 et 11">
  <img src="https://img.shields.io/badge/langue-fran%C3%A7ais-6a4fd8" alt="Français">
  <a href="LICENSE"><img src="https://img.shields.io/badge/licence-MIT-2ea44f" alt="Licence MIT"></a>
</p>

**Tweakium** réunit dans une seule application les meilleurs réglages pour Windows 11 : jeu, performances, confidentialité, interface, services, menu clic droit, pilotes, logiciels, réinstallation… Tout est expliqué en français, chaque interrupteur montre ton PC tel qu'il est, et **chaque réglage s'annule en un clic**.

## Télécharger

La **version 1.0** est en cours de finition : son `.exe` n'est pas encore dans les [Releases](https://github.com/ireptorr/Tweakium/releases), qui contiennent l'ancienne version 3.4 (tout en PowerShell). En attendant, fabrique-le en deux minutes depuis ce dépôt : voir [Fabriquer le .exe](#fabriquer-le-exe).

Ensuite, double-clique sur `Tweakium.exe` et accepte la demande administrateur. C'est tout : pas d'installation, un seul fichier. Au premier lancement, Tweakium s'ajoute au menu Démarrer.

> **Windows a protégé votre ordinateur ?** Le .exe n'est pas encore signé, donc SmartScreen peut l'afficher les premiers temps. Clique sur *Informations complémentaires*, puis *Exécuter quand même*. Le code source complet est ici, et le .exe se fabrique depuis ce dépôt (voir [Fabriquer le .exe](#fabriquer-le-exe)).

**Pour essayer sans rien changer :** lance `Tweakium.exe -Simulation` (par exemple depuis un raccourci). Tu peux tout cliquer : rien n'est modifié sur ton PC.

## Nouveau dans la version 1.0

- 🔘 **Interrupteurs directs** : chaque réglage a son interrupteur, qui montre l'état réel de ton PC. Tu l'allumes, c'est fait tout de suite ; tu l'éteins, c'est annulé. Les réglages orange et rouges te sont demandés avant. Un message en bas confirme ce qui a été fait, avec *Annuler*.
- 🌈 **Une couleur par rubrique** : Jeu en vert anis, Graphismes en bleu, Alimentation en jaune, Confidentialité en violet… Le risque s'écrit en toutes lettres (*Sans risque*, *Prudence*, *Risqué*).
- 📖 **Expliqué pour les débutants** : chaque réglage dit en mots simples ce qu'il fait, chaque sigle est expliqué, et *Détails* dit pour qui c'est utile et ce que tu perds.
- 🤖 **Copilot, Recall et l'IA de Windows** dans une section à part, plus de nouveaux réglages (tâches de télémétrie en fond, clés USB affichées en double, menu Démarrer vidé de ses épingles…) et des **lots d'applis à supprimer d'un coup** : vieilles applis Microsoft, jeux préinstallés, applis sponsorisées, utilitaires du fabricant.
- ✨ **« Activer les réglages sans risque de cette page »** en haut de chaque page : tous les réglages verts d'un coup, annulables d'un coup avec « Remettre la page comme avant ».
- ⚙️ **Services rangés en groupes** : *Sans risque*, *Prudence* et *À garder*, repliables, avec un interrupteur par groupe. Avant de couper un groupe, Tweakium te demande ce que tu utilises (NAS, imprimante, Bluetooth, Xbox…) et garde les services qui vont avec.
- 🌐 **Rubrique Navigateurs** : un menu repliable par navigateur installé (Chrome, Brave, Firefox, Edge) pour les rendre plus légers, sans fond qui tourne, sans télémétrie, sans pubs ni gadgets (IA, cagnottes, VPN…). Tout passe par les **stratégies officielles** des navigateurs, stables et annulables en un clic, plus les quelques `//flags` encore utiles (téléchargements en parallèle, zero-copy, mode sombre forcé), écrits navigateur fermé et annulables eux aussi.
- 🧩 **Tous les tweakers réunis, une seule ligne par chose** : deux nouvelles sources intégrées en entier (voir [Crédits](#crédits)). Un même réglage proposé sous un autre nom ou dans un lot (le Fax, par exemple) n'apparaît qu'une fois, avec le même état partout.
- 🪟 **Fenêtres aux couleurs de Tweakium** : les confirmations et les questions ne sont plus des boîtes de Windows.
- 🚀 **Programmes au démarrage** : un conseil d'une ligne sous les programmes connus (*Garde-le*, *Coupe-le sans souci*, *À toi de voir*), et un bouton pour ajouter un programme, avec ses options et une fenêtre réduite si tu veux.
- 🎨 **Accueil plus clair** : la recherche dans tous les réglages, ce que Tweakium a changé (avec *Tout annuler*), six tuiles qui agissent tout de suite (*Optimiser mon PC* en premier : il te demande à quoi sert ton PC, jeu, stream, bureau ou le plus léger, puis applique le profil qui va avec), puis les profils et, à côté, *Où en est ton PC ?* : la part des réglages sans risque déjà en place, catégorie par catégorie.
- 🤫 **Plus aucune fenêtre PowerShell** : actions, scripts, winget, sauvegarde et clé USB tournent en arrière-plan. Leur avancement s'affiche dans le journal en bas de la fenêtre, et leurs questions dans une petite fenêtre de Tweakium.
- 💿 **L'ISO de Windows se télécharge dans l'appli** : progression dans le journal, reprise si la connexion coupe, empreinte SHA-256 à la fin, puis l'ISO est repris tout seul à l'étape *Créer la clé USB*. Seul l'hébergeur buzzheavier.com, protégé par un défi anti-robot, demande un clic sur *Download* dans ton navigateur : Tweakium récupère ensuite le fichier tout seul.
- ⚡ **Interface en C#** : les pages s'ouvrent tout de suite, plus aucun gel au clic. PowerShell ne sert plus qu'à appliquer les réglages, en arrière-plan.
- 🌓 **4 thèmes** en bas du menu : *Système* (suit le mode clair ou sombre de Windows), *Noir*, *Blanc* et *Bleu nuit*. Le changement est immédiat.
- 🧭 **Menu rangé en 7 catégories** (Performances, Confidentialité, Apparence, Système, Logiciels, Réinstaller Windows, Tweakium) qui se déplient d'un clic. Logiciels, Réinstaller Windows et Tweakium sont dépliés d'office ; une catégorie que tu déplies reste ouverte jusqu'à ce que tu la replies, et seule celle de la page affichée est entourée de couleur. Le bouton en haut du menu, ou Ctrl+B, le réduit à une barre d'icônes.
- ♿ **Accessible au clavier** : le focus est toujours visible, chaque bouton a un texte, et les contrastes du thème Blanc respectent le minimum WCAG.
- 🟩 **Page Nvidia, sans le panneau Nvidia**, rangée comme le vrai panneau (écrans, 3D, vidéo) avec pour chaque réglage ce qu'il change, le conseil et pourquoi : tous les réglages 3D (pour tous les jeux ou pour un jeu installé), G-SYNC, et pour chaque écran la définition, la fréquence, les couleurs de sortie (plage, 8/10 bits, RGB/YCbCr), la mise à l'échelle, la vibrance, la teinte, les couleurs du bureau et les résolutions personnalisées (retour automatique après 15 s si l'écran devient noir), plus la super résolution et le HDR vidéo RTX (grisés si la carte ne les permet pas). Tout passe directement par le pilote.
- 🔬 **Nvidia Profile Inspector** (bouton en bas de la page Nvidia) : chaque profil de jeu et chaque réglage du pilote, même ceux que Nvidia cache, avec des noms en français. Créer, supprimer ou remettre un profil, ajouter un .exe, retrouver les profils que tu as changés, importer et exporter des fichiers `.nip`, sauvegarde complète. Une sauvegarde est faite avant le premier changement.
- 🔌 **Page Carte réseau** (dans Performances) : les réglages cachés de ta carte Ethernet ou Wi-Fi (onglet *Avancé* du Gestionnaire de périphériques), triés entre ce qui aide vraiment en jeu et le reste : économies d'énergie, réveil par le réseau, contrôle de flux, mémoires de réception et d'envoi, découpage des gros envois, modération des interruptions, Nagle et composants de la carte. Chaque interrupteur montre la vraie valeur du pilote, seuls les réglages que ton pilote propose sont touchés, et un bouton remet tout comme à l'origine.
- 🗑️ **Page Désinstaller**, façon Geek Uninstaller : le désinstalleur officiel, puis la recherche de tout ce qui reste (dossiers, raccourcis, registre, tâches, services, pare-feu). Les fichiers partent à la Corbeille et le reste est sauvegardé avant d'être retiré.

<p align="center">
  <img src="docs/captures/themes.png" alt="Les thèmes Noir, Blanc et Bleu nuit" width="100%"><br>
  <sub>Le même accueil en Noir, en Blanc et en Bleu nuit.</sub>
</p>

## Ce que fait Tweakium

| | |
|---|---|
| 🎮 **Jeu et performances** | Plan d'alimentation, priorités, latence, souris, Game Mode, réglages GPU… |
| 🔒 **Confidentialité et réseau** | Télémétrie, publicité, Copilot, suggestions, historique, DNS… |
| 🌐 **Navigateurs** | Chrome, Brave, Firefox et Edge, un menu chacun : fermeture complète, économie de mémoire, télémétrie, pages de pub, IA (Gemini, Leo, Copilot), Rewards, Wallet, VPN, et quelques flags vérifiés. Un réglage par chose, en français. |
| 🧩 **Interface** | Barre des tâches, menu Démarrer, explorateur, ancien menu clic droit… |
| ⚙️ **Services** | Seuls les services qu'on peut vraiment couper, rangés en *Sans risque* et *Prudence*, avec *ce que ça casse* pour chacun. Les indispensables sont affichés à part et ne peuvent pas être coupés. |
| 🖱️ **Menu clic droit** | Aperçu du vrai menu Windows 11 avec les icônes des applis : coupe ce que tu ne veux pas, y compris les options de 7-Zip et WinRAR. |
| 🚀 **Démarrage** | Ce qui se lance avec Windows, et le temps que chacun fait perdre. |
| 🟩 **Nvidia** | Tout le panneau de configuration Nvidia (réglages 3D, G-SYNC, écrans, couleurs, mise à l'échelle) et Nvidia Profile Inspector intégré, sans rien installer de plus que le pilote. |
| 🔌 **Carte réseau** | Les réglages cachés de ta carte réseau pour un ping plus stable : économies d'énergie, réveil, contrôle de flux, mémoires, modération des interruptions, Nagle. Seulement ce que ton pilote propose, avec un conseil pour chacun. |
| 🎛️ **Pilotes** | Seulement les pilotes utiles, en dernière version, sans les surcouches des marques. Pilote Nvidia allégé (Game Ready ou Studio) et panneau NVIDIA classique sans Store. |
| 💿 **Réinstallation** | Sauvegarde, téléchargement de l'ISO dans l'appli, clé USB avec toutes les options de Rufus (sans TPM, compte local…), puis tout remettre en place après le formatage. |
| 📦 **Logiciels** | Installer des centaines de logiciels avec winget, et les désinstaller proprement, restes compris. |
| 📈 **Mesures** | Démarrage, mémoire, processus, latence, avant et après tes réglages. |

### Pensé pour ne rien casser

- 🟢 **Sans risque**, 🟠 **Prudence**, 🔴 **Risqué**. Les réglages orange et rouges ne sont **jamais activés d'office** : Tweakium te demande confirmation pour chacun.
- ↩️ Avant d'écrire quoi que ce soit, l'ancienne valeur est enregistrée : éteindre l'interrupteur remet exactement l'état d'avant, et **Tout annuler** (sur l'Accueil) défait tout ce que Tweakium a changé, sauf les applis Windows supprimées.
- 🛟 Un point de restauration Windows est créé avant ton premier réglage de la session.
- 🔍 Ton matériel est détecté : ce qui ne concerne pas ton PC est masqué.
- ✅ Aucun programme n'est téléchargé ailleurs que sur le **site officiel** de son éditeur, et les signatures sont vérifiées (Rufus, pilotes).
- 🚫 Aucune activation pirate de Windows n'est incluse.

## Aperçu

<p align="center">
  <img src="docs/captures/accueil-noir.png" alt="Accueil de Tweakium" width="100%">
</p>

<table>
  <tr>
    <td width="50%"><img src="docs/captures/jeu-noir.png" alt="Jeu et performances"><br><sub><b>Jeu et performances</b> : un interrupteur par réglage, et tous les réglages sans risque activés d'un clic.</sub></td>
    <td width="50%"><img src="docs/captures/jeu-details-blanc.png" alt="Détails d'un réglage"><br><sub><b>Détails</b> : ce que ça change, le risque, comment revenir en arrière (thème Blanc).</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/captures/desinstaller-noir.png" alt="Désinstaller"><br><sub><b>Désinstaller</b> : le désinstalleur officiel, puis les restes.</sub></td>
    <td width="50%"><img src="docs/captures/confidentialite-noir.png" alt="Confidentialité et réseau"><br><sub><b>Confidentialité et réseau</b> : télémétrie, pubs, pistage et pare-feu.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/captures/menu-blanc.png" alt="Menu clic droit"><br><sub><b>Menu clic droit</b> : le vrai menu, entrée par entrée (thème Blanc).</sub></td>
    <td width="50%"><img src="docs/captures/reinstallation-bleu-nuit.png" alt="Réinstallation"><br><sub><b>Réinstallation</b> : ISO, clé USB et remise en place (thème Bleu nuit).</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/captures/logiciels-noir.png" alt="Installer des logiciels"><br><sub><b>Logiciels</b> : des centaines d'applis, depuis leurs sources officielles.</sub></td>
    <td width="50%"><img src="docs/captures/services-noir.png" alt="Services"><br><sub><b>Services</b> : rangés par niveau de risque, un interrupteur par groupe.</sub></td>
  </tr>
</table>

## Où sont mes données ?

Tweakium tourne entièrement depuis son .exe, sans rien extraire. Il n'écrit que :

- `C:\ProgramData\Tweakium` : l'état avant tes réglages (pour pouvoir annuler), tes profils, ton thème, le journal `dernier-lancement.txt`, les outils officiels téléchargés à ta demande, et les sauvegardes faites avant une désinstallation ;
- `%TEMP%\Tweakium` : les scripts lancés en arrière-plan, effacés dès qu'ils ont fini.

## Fabriquer le .exe

Tout se fait avec le compilateur C# déjà présent dans Windows (.NET Framework 4), sans rien télécharger :

1. Clone ou télécharge ce dépôt.
2. Double-clique sur `lanceur\Compiler-Exe.cmd`.

`Tweakium.exe` apparaît à la racine du dépôt. L'interface vient de `app\` (C# et WPF) ; le moteur (`Tweakium.ps1`), les catalogues (`catalogue\`) et les scripts Ultimate (`Ultimate\`) sont rangés dans le .exe et exécutés en mémoire avec le PowerShell de Windows.

## Avertissement

Tweakium modifie des réglages profonds de Windows. Fais un **point de restauration** ou une sauvegarde avant de toucher aux réglages orange et rouges, et lis leur description. Le logiciel est fourni tel quel, sans garantie (voir la [licence](LICENSE)).

## Crédits

Tweakium n'existerait pas sans ces projets. Merci à leurs auteurs !

- **[WinUtil](https://github.com/ChrisTitusTech/winutil)** de Chris Titus Tech, licence MIT.
- **[Ultimate](https://github.com/FR33THYFR33THY/Ultimate)** de FR33THY, licence MIT. Ses réglages sont repris en interrupteurs et en boutons d'Outils ; trois scripts restent inclus, pour un jeu précis.
- **Pack « OPTI W11 »** de [CAPET](https://www.youtube.com/user/capetlevrai) : réglages repris et réécrits.
- **[ThisIsWin11](https://github.com/builtbybel/ThisIsWin11)** de Builtbybel, licence MIT : tous ses réglages, plugins et scripts sont réécrits dans Tweakium.
- **[WindowsSpyBlocker](https://github.com/crazy-max/WindowsSpyBlocker)** de CrazyMax, licence MIT : ses listes de blocage (pare-feu et fichier hosts) sont reprises.
- **[Win11Debloat](https://github.com/Raphire/Win11Debloat)** de Raphire, licence MIT : ses réglages, ses listes d'applis à supprimer et ses tâches de télémétrie sont réécrits dans Tweakium, et son modèle de menu Démarrer vide est repris tel quel.
- **[Winaero Tweaker](https://winaero.com/winaero-tweaker/)** de Sergey Tkachenko : seules les idées de réglages sont reprises et réécrites. Aucun fichier de Winaero n'est inclus.
- **[Rufus](https://github.com/pbatard/rufus)** et **[Fido](https://github.com/pbatard/Fido)** de Pete Batard : utilisés depuis leurs dépôts officiels, non inclus.
- **[NVAPI](https://github.com/NVIDIA/nvapi)** de Nvidia, licence MIT : la liste officielle des réglages du pilote.
- **[Nvidia Profile Inspector](https://github.com/Orbmu2k/nvidiaProfileInspector)** d'Orbmu2k, licence MIT : noms et valeurs des réglages cachés et format `.nip`. Son .exe n'est ni inclus ni lancé.
- La documentation de **Microsoft** et d'**Intel** sur les cartes réseau, et les mesures de **[GamingPCSetup](https://github.com/djdallmann/GamingPCSetup)** de djdallmann : conseils réécrits pour la page Carte réseau.
- **[RTX Video Tuner](https://github.com/marcmy/RTX-Video-Tuner)** de marcmy, licence MIT : où le pilote range les réglages vidéo RTX (super résolution, HDR).
- **[Disable Passkeys](https://chromewebstore.google.com/detail/oapdndjfcfdeimbeemphceonhagcnlml)** de TheConfax (MIT) : extension installée depuis les boutiques officielles de Chrome, Edge et Firefox, seulement si tu coches le réglage qui bloque les clés d'accès.

Le détail et les textes des licences sont dans [`LICENCES-TIERS.txt`](LICENCES-TIERS.txt) et dans la page **Crédits** de l'application.

## Licence

[MIT](LICENSE) © 2026 ireptorr
