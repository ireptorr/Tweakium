<p align="center">
  <img src="docs/banniere.png" alt="Tweakium" width="100%">
</p>

<p align="center">
  <img src="https://img.shields.io/badge/version-1.0%20(en%20cours)-262626?style=flat-square&labelColor=050505" alt="Version 1.0 en cours">
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-262626?style=flat-square&labelColor=050505" alt="Windows 10 et 11">
  <img src="https://img.shields.io/badge/langue-fran%C3%A7ais-262626?style=flat-square&labelColor=050505" alt="Français">
  <a href="LICENSE"><img src="https://img.shields.io/badge/licence-MIT-262626?style=flat-square&labelColor=050505" alt="Licence MIT"></a>
</p>

**Tweakium** réunit dans une seule application les meilleurs réglages pour Windows 11 : jeu, performances, confidentialité, interface, services, menu clic droit, pilotes, logiciels, réinstallation… Tout est expliqué en français, rien n'est appliqué sans ton accord, et **chaque réglage s'annule en un clic**.

> Tweakium reprend et réécrit le travail de [WinUtil](https://github.com/ChrisTitusTech/winutil), [Ultimate](https://github.com/FR33THYFR33THY/Ultimate), du pack *OPTI W11* de CAPET et les idées de [Winaero Tweaker](https://winaero.com/winaero-tweaker/). Voir [Crédits](#crédits).

## Télécharger

La **version 1.0** est en cours de finition : son `.exe` n'est pas encore dans les [Releases](https://github.com/ireptorr/Tweakium/releases), qui contiennent l'ancienne version 3.4 (tout en PowerShell). En attendant, fabrique-le en deux minutes depuis ce dépôt : voir [Fabriquer le .exe](#fabriquer-le-exe).

Ensuite, double-clique sur `Tweakium.exe` et accepte la demande administrateur. C'est tout : pas d'installation, un seul fichier. Au premier lancement, Tweakium s'ajoute au menu Démarrer.

> **Windows a protégé votre ordinateur ?** Le .exe n'est pas encore signé, donc SmartScreen peut l'afficher les premiers temps. Clique sur *Informations complémentaires*, puis *Exécuter quand même*. Le code source complet est ici, et le .exe se fabrique depuis ce dépôt (voir [Fabriquer le .exe](#fabriquer-le-exe)).

**Pour essayer sans rien changer :** lance `Tweakium.exe -Simulation` (par exemple depuis un raccourci). Tu peux tout cliquer : rien n'est modifié sur ton PC.

## Nouveau dans la version 1.0

- **Accueil en couleur** : six grandes tuiles qui agissent tout de suite. *Optimiser pour le jeu*, *Nettoyer le PC*, *Mettre à jour mes logiciels*, *Réparer Windows*, *Créer un point de restauration* et *Désinstaller un logiciel*. En dessous : ce que Tweakium a changé (avec *Tout annuler*) et les profils, une ligne chacun.
- **Plus aucune fenêtre PowerShell** : actions, scripts Ultimate, winget, sauvegarde et clé USB tournent en arrière-plan. Leur avancement s'affiche dans le journal en bas de la fenêtre, et leurs questions dans une petite fenêtre de Tweakium.
- **L'ISO de Windows se télécharge dans l'appli** : progression dans le journal, reprise si la connexion coupe, empreinte SHA-256 à la fin, puis l'ISO est repris tout seul à l'étape *Créer la clé USB*. Seul l'hébergeur buzzheavier.com, protégé par un défi anti-robot, demande un clic sur *Download* dans ton navigateur : Tweakium récupère ensuite le fichier tout seul.
- **Interface en C#** : les pages s'ouvrent tout de suite, plus aucun gel au clic. PowerShell ne sert plus qu'à appliquer les réglages, en arrière-plan.
- **Design noir et blanc** et **4 thèmes** en haut de la fenêtre : *Système* (suit le mode clair ou sombre de Windows), *Noir*, *Blanc* et *Bleu nuit*. Le changement est immédiat.
- **Page Désinstaller**, façon Geek Uninstaller : le désinstalleur officiel, puis la recherche de tout ce qui reste (dossiers, raccourcis, registre, tâches, services, pare-feu). Les fichiers partent à la Corbeille et le reste est sauvegardé avant d'être retiré.

<p align="center">
  <img src="docs/captures/themes.png" alt="Les thèmes Noir, Blanc et Bleu nuit" width="100%"><br>
  <sub>Le même accueil en Noir, en Blanc et en Bleu nuit.</sub>
</p>

## Ce que fait Tweakium

| | |
|---|---|
| **Jeu et performances** | Plan d'alimentation, priorités, latence, souris, Game Mode, réglages GPU… |
| **Confidentialité et réseau** | Télémétrie, publicité, Copilot, suggestions, historique, DNS… |
| **Interface** | Barre des tâches, menu Démarrer, explorateur, ancien menu clic droit… |
| **Services** | Seuls les services qu'on peut vraiment couper, avec *ce que ça casse* pour chacun. Les indispensables sont affichés à part et ne peuvent pas être cochés. |
| **Menu clic droit** | Aperçu du vrai menu Windows 11 avec les icônes des applis : coupe ce que tu ne veux pas, y compris les options de 7-Zip et WinRAR. |
| **Démarrage** | Ce qui se lance avec Windows, et le temps que chacun fait perdre. |
| **Pilotes** | Seulement les pilotes utiles, en dernière version, sans les surcouches des marques. Pilote Nvidia allégé (Game Ready ou Studio) et panneau NVIDIA classique sans Store. |
| **Réinstallation** | Sauvegarde, téléchargement de l'ISO dans l'appli, clé USB avec toutes les options de Rufus (sans TPM, compte local…), puis tout remettre en place après le formatage. |
| **Logiciels** | Installer des centaines de logiciels avec winget, et les désinstaller proprement, restes compris. |
| **Mesures** | Démarrage, mémoire, processus, latence, avant et après tes réglages. |

### Pensé pour ne rien casser

- **Vert** : sûr. **Orange** : à lire avant. **Rouge** : risqué. Les réglages orange et rouges ne sont **jamais cochés d'avance**, et Tweakium te demande confirmation pour chacun.
- Avant d'écrire quoi que ce soit, l'ancienne valeur est enregistrée : le bouton **Annuler** remet exactement l'état d'avant, et **Tout annuler** revient à Windows d'origine.
- Un point de restauration Windows est créé avant chaque série de réglages.
- Ton matériel est détecté : ce qui ne concerne pas ton PC est masqué.
- Aucun programme n'est téléchargé ailleurs que sur le **site officiel** de son éditeur, et les signatures sont vérifiées (Rufus, pilotes).
- Aucune activation pirate de Windows n'est incluse.

## Aperçu

<p align="center">
  <img src="docs/captures/accueil-noir.png" alt="Accueil de Tweakium" width="100%">
</p>

<table>
  <tr>
    <td width="50%"><img src="docs/captures/jeu-noir.png" alt="Jeu et performances"><br><sub><b>Jeu et performances</b> : chaque réglage expliqué, avec son niveau de risque.</sub></td>
    <td width="50%"><img src="docs/captures/desinstaller-noir.png" alt="Désinstaller"><br><sub><b>Désinstaller</b> : le désinstalleur officiel, puis les restes.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/captures/menu-blanc.png" alt="Menu clic droit"><br><sub><b>Menu clic droit</b> : le vrai menu, entrée par entrée (thème Blanc).</sub></td>
    <td width="50%"><img src="docs/captures/reinstallation-bleu-nuit.png" alt="Réinstallation"><br><sub><b>Réinstallation</b> : ISO, clé USB et remise en place (thème Bleu nuit).</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/captures/logiciels-noir.png" alt="Installer des logiciels"><br><sub><b>Logiciels</b> : des centaines d'applis, depuis leurs sources officielles.</sub></td>
    <td width="50%"><img src="docs/captures/services-noir.png" alt="Services"><br><sub><b>Services</b> : seulement ceux qu'on peut couper, avec ce que ça casse.</sub></td>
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
- **[Ultimate](https://github.com/FR33THYFR33THY/Ultimate)** de FR33THY, licence MIT. Les scripts sont inclus, leurs téléchargements remplacés par les sites officiels.
- **Pack « OPTI W11 »** de [CAPET](https://www.youtube.com/user/capetlevrai) : réglages repris et réécrits. Il inclut des éléments de [ThisIsWin11](https://github.com/builtbybel/ThisIsWin11) et [WindowsSpyBlocker](https://github.com/crazy-max/WindowsSpyBlocker) (MIT).
- **[Winaero Tweaker](https://winaero.com/winaero-tweaker/)** de Sergey Tkachenko : seules les idées de réglages sont reprises et réécrites. Aucun fichier de Winaero n'est inclus.
- **[Rufus](https://github.com/pbatard/rufus)** et **[Fido](https://github.com/pbatard/Fido)** de Pete Batard : utilisés depuis leurs dépôts officiels, non inclus.
- **[Disable Passkeys](https://chromewebstore.google.com/detail/oapdndjfcfdeimbeemphceonhagcnlml)** de TheConfax (MIT) : extension installée depuis les boutiques officielles de Chrome, Edge et Firefox, seulement si tu coches le réglage qui bloque les clés d'accès.

Le détail et les textes des licences sont dans [`LICENCES-TIERS.txt`](LICENCES-TIERS.txt) et dans la page **Crédits** de l'application.

## Licence

[MIT](LICENSE) © 2026 ireptorr
