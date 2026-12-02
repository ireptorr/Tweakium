<p align="center">
  <img src="docs/banniere.png" alt="Tweakium" width="100%">
</p>

<p align="center">
  <a href="https://github.com/ireptorr/Tweakium/releases/latest"><img src="https://img.shields.io/github/v/release/ireptorr/Tweakium?label=T%C3%A9l%C3%A9charger&color=3b6cf0" alt="Télécharger"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4" alt="Windows 10 et 11">
  <img src="https://img.shields.io/badge/langue-fran%C3%A7ais-6a4fd8" alt="Français">
  <a href="LICENSE"><img src="https://img.shields.io/badge/licence-MIT-2ea44f" alt="Licence MIT"></a>
</p>

**Tweakium** réunit dans une seule application les meilleurs réglages pour Windows 11 : jeu, performances, confidentialité, interface, services, menu clic droit, pilotes, réinstallation… Tout est expliqué en français, rien n'est appliqué sans ton accord, et **chaque réglage s'annule en un clic**.

> Tweakium reprend et réécrit le travail de [WinUtil](https://github.com/ChrisTitusTech/winutil), [Ultimate](https://github.com/FR33THYFR33THY/Ultimate), du pack *OPTI W11* de CAPET et les idées de [Winaero Tweaker](https://winaero.com/winaero-tweaker/). Voir [Crédits](#crédits).

## Télécharger

1. Va dans les **[Releases](https://github.com/ireptorr/Tweakium/releases/latest)** et télécharge `Tweakium.exe`.
2. Double-clique dessus et accepte la demande administrateur.

C'est tout : pas d'installation, un seul fichier. Au premier lancement, Tweakium s'ajoute au menu Démarrer.

> **Windows a protégé votre ordinateur ?** Le .exe n'est pas encore signé, donc SmartScreen peut l'afficher les premiers temps. Clique sur *Informations complémentaires*, puis *Exécuter quand même*. Le code source complet est ici, et le .exe se fabrique depuis ce dépôt (voir [Fabriquer le .exe](#fabriquer-le-exe)).

**Pour essayer sans rien changer :** lance `Tweakium.exe -Simulation` (par exemple depuis un raccourci). Tu peux tout cliquer : rien n'est modifié sur ton PC.

## Ce que fait Tweakium

| | |
|---|---|
| 🎮 **Jeu et performances** | Plan d'alimentation, priorités, latence, souris, Game Mode, réglages GPU… |
| 🔒 **Confidentialité et réseau** | Télémétrie, publicité, Copilot, suggestions, historique, DNS… |
| 🧩 **Interface** | Barre des tâches, menu Démarrer, explorateur, ancien menu clic droit… |
| ⚙️ **Services** | Seuls les services qu'on peut vraiment couper, avec *ce que ça casse* pour chacun. Les indispensables sont affichés à part et ne peuvent pas être cochés. |
| 🖱️ **Menu clic droit** | Aperçu du vrai menu Windows 11 avec les icônes des applis : coupe ce que tu ne veux pas, y compris les options de 7-Zip et WinRAR. |
| 🚀 **Démarrage** | Ce qui se lance avec Windows, et le temps que chacun fait perdre. |
| 🎛️ **Pilotes** | Seulement les pilotes utiles, en dernière version, sans les surcouches des marques. Pilote Nvidia allégé (Game Ready ou Studio) et panneau NVIDIA classique sans Store. |
| 💿 **Réinstallation** | Sauvegarde, téléchargement de l'ISO, clé USB avec toutes les options de Rufus (sans TPM, compte local…), puis tout remettre en place après le formatage. |
| 📦 **Logiciels** | Installer ou désinstaller des centaines de logiciels avec winget. |
| 📈 **Mesures** | Démarrage, mémoire, processus, latence, avant et après tes réglages. |

### Pensé pour ne rien casser

- 🟢 **Vert** : sûr. 🟠 **Orange** : à lire avant. 🔴 **Rouge** : risqué. Les réglages orange et rouges ne sont **jamais cochés d'avance**, et Tweakium te demande confirmation pour chacun.
- Avant d'écrire quoi que ce soit, l'ancienne valeur est enregistrée : le bouton **Annuler** remet exactement l'état d'avant, et **Tout annuler** revient à Windows d'origine.
- Ton matériel est détecté : ce qui ne concerne pas ton PC est masqué.
- Aucun programme n'est téléchargé ailleurs que sur le **site officiel** de son éditeur, et les signatures sont vérifiées (Rufus, pilotes).
- Aucune activation pirate de Windows n'est incluse.

## Aperçu

*Captures à venir.*

## Où sont mes données ?

Tweakium tourne entièrement depuis son .exe, sans rien extraire. Il n'écrit que :

- `C:\ProgramData\Tweakium` : l'état avant tes réglages (pour pouvoir annuler), tes profils, le journal `dernier-lancement.txt`, les outils officiels téléchargés à ta demande ;
- un dossier temporaire pour les scripts Ultimate, seulement quand tu en lances un.

## Fabriquer le .exe

Tout se fait avec le compilateur C# déjà présent dans Windows, sans rien télécharger :

1. Clone ou télécharge ce dépôt.
2. Double-clique sur `lanceur\Compiler-Exe.cmd`.

`Tweakium.exe` apparaît à la racine du dépôt. Il contient tous les scripts (`Tweakium.ps1`, `catalogue\`, `Ultimate\`) et les exécute en mémoire avec le moteur PowerShell de Windows.

Tu peux aussi lancer l'outil sans .exe : `Lancer.cmd` (ou `Lancer-Simulation.cmd` pour l'essai à blanc).

## Avertissement

Tweakium modifie des réglages profonds de Windows. Fais un **point de restauration** ou une sauvegarde avant de toucher aux réglages orange et rouges, et lis leur description. Le logiciel est fourni tel quel, sans garantie (voir la [licence](LICENSE)).

## Crédits

Tweakium n'existerait pas sans ces projets. Merci à leurs auteurs !

- **[WinUtil](https://github.com/ChrisTitusTech/winutil)** de Chris Titus Tech, licence MIT.
- **[Ultimate](https://github.com/FR33THYFR33THY/Ultimate)** de FR33THY, licence MIT. Les scripts sont inclus, leurs téléchargements remplacés par les sites officiels.
- **Pack « OPTI W11 »** de [CAPET](https://www.youtube.com/user/capetlevrai) : réglages repris et réécrits. Il inclut des éléments de [ThisIsWin11](https://github.com/builtbybel/ThisIsWin11) et [WindowsSpyBlocker](https://github.com/crazy-max/WindowsSpyBlocker) (MIT).
- **[Winaero Tweaker](https://winaero.com/winaero-tweaker/)** de Sergey Tkachenko : seules les idées de réglages sont reprises et réécrites. Aucun fichier de Winaero n'est inclus.
- **[Rufus](https://github.com/pbatard/rufus)** et **[Fido](https://github.com/pbatard/Fido)** de Pete Batard : utilisés depuis leurs dépôts officiels, non inclus.

Le détail et les textes des licences sont dans [`LICENCES-TIERS.txt`](LICENCES-TIERS.txt) et dans la page **Crédits** de l'application.

## Licence

[MIT](LICENSE) © 2026 ireptorr
