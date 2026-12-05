// Tweakium : page « Désinstaller », logiciels rangés par type (Jeux, Navigateurs, Pilotes…).
// 1. Règles locales, sans internet : dossier et désinstalleur (Steam, Epic, GOG, Ubisoft, EA, Battle.net, Riot…),
//    nom du logiciel, catalogue de la page « Installer », éditeur. Tout ce qui vient de Microsoft sans autre type : « Windows et Microsoft ».
// 2. Logiciels encore inconnus : Tweakium demande à Wikidata (la base de données libre de Wikipédia) ce qu'est le logiciel.
//    Seul le nom du logiciel part sur internet (jamais un nom qui contient ton nom d'utilisateur ou celui du PC, un chemin ou un identifiant).
//    La réponse est gardée sur le PC (C:\ProgramData\Tweakium\types-logiciels.txt) ; un logiciel pas trouvé est redemandé après 30 jours.
// 3. Clic droit sur un logiciel : tu le ranges toi-même, c'est retenu et ça passe avant tout le reste.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Tweakium
{
    public class TypeLogiciel
    {
        public string Nom, Glyphe, Couleur, Phrase;
        public TypeLogiciel(string nom, string glyphe, string couleur, string phrase) { Nom = nom; Glyphe = glyphe; Couleur = couleur; Phrase = phrase; }
    }

    // Où un logiciel est rangé, et pourquoi (montré dans sa fiche).
    public class Rangement
    {
        public string Type, Pourquoi;
        public bool ParToi, Internet, Inconnu;
    }

    public static class TypesLogiciels
    {
        public const string Jeux = "Jeux", Navigateurs = "Navigateurs", Communication = "Communication", Multimedia = "Multimédia",
            Bureautique = "Bureautique", Developpement = "Développement", Utilitaires = "Utilitaires", Securite = "Sécurité et VPN",
            Pilotes = "Pilotes et matériel", Composants = "Composants partagés", Windows = "Windows et Microsoft", Autres = "Autres";

        // Ordre des blocs sur la page. Couleurs pastel de la palette des rubriques (jamais vert, orange ou rouge : ils disent l'état et le risque).
        public static readonly List<TypeLogiciel> Liste = new List<TypeLogiciel>
        {
            new TypeLogiciel(Jeux, "E7FC", Teinte.Citron, "Jeux et lanceurs : Steam, Epic, GOG, EA, Ubisoft…"),
            new TypeLogiciel(Navigateurs, "E774", Teinte.Bleu, "Pour aller sur internet"),
            new TypeLogiciel(Communication, "E8F2", Teinte.Fuchsia, "Messagerie, appels, visio et mails"),
            new TypeLogiciel(Multimedia, "E714", Teinte.Peche, "Musique, vidéo, photo, dessin et 3D"),
            new TypeLogiciel(Bureautique, "E8A5", Teinte.Ambre, "Documents, PDF et notes"),
            new TypeLogiciel(Developpement, "E943", Teinte.Violet, "Outils pour programmer"),
            new TypeLogiciel(Utilitaires, "E90F", Teinte.Perle, "Petits outils du quotidien : archives, nettoyage, partage…"),
            new TypeLogiciel(Securite, "EA18", Teinte.Menthe, "Antivirus, VPN et mots de passe"),
            new TypeLogiciel(Pilotes, "E964", Teinte.Pervenche, "Pilotes et logiciels de ton matériel : carte graphique, son, souris, PC…"),
            new TypeLogiciel(Composants, "E950", Teinte.Ardoise, "Visual C++, .NET, Java… D'autres logiciels en ont besoin : garde-les."),
            new TypeLogiciel(Windows, "E770", Teinte.Azur, "Livrés avec Windows ou par Microsoft"),
            new TypeLogiciel(Autres, "E712", Coul.Discret, "Type inconnu. Clic droit sur un logiciel pour le ranger.")
        };

        // Page Démarrage : les mêmes types, plus « Mises à jour » (ce qui tourne au démarrage pour mettre un logiciel à jour).
        public const string MisesAJour = "Mises à jour";
        public static readonly List<TypeLogiciel> ListeDemarrage = Liste.Take(2)
            .Concat(new[] { new TypeLogiciel(MisesAJour, "E895", Teinte.Orchidee, "Ils mettent tes logiciels à jour en arrière-plan") })
            .Concat(Liste.Skip(2)).ToList();

        public static TypeLogiciel De(string nom) { return De(nom, ListeDemarrage); }
        public static TypeLogiciel De(string nom, IEnumerable<TypeLogiciel> liste)
        {
            if (string.IsNullOrEmpty(nom)) return null;
            foreach (var t in liste) if (t.Nom == nom) return t;
            return null;
        }

        const RegexOptions O = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

        // ---------- 1. Dossier et désinstalleur d'un jeu ----------
        static readonly Regex JeuChemin = new Regex(@"\\steamapps\\|\\steamlibrary\\|\\epic games\\(?!launcher\\)|\\gog galaxy\\games\\|\\gog games\\|\\ubisoft game launcher\\games\\|\\ea games\\|\\origin games\\|\\riot games\\|\\xboxgames\\|\\battle\.net\\|\\itch\\apps\\|\\amazon games\\library\\|^[a-z]:\\games\\", O);
        static readonly Regex JeuCommande = new Regex(@"steam://uninstall|com\.epicgames\.launcher://|uplay://uninstall|riotclientservices\.exe.*--uninstall-product|blizzard uninstaller|\\eainstaller\\|\\ea desktop\\|\\gog galaxy\\|amazon games|\\rockstar games\\launcher", O);
        static readonly Regex JeuCle = new Regex(@"^(steam app \d+|uplay install \d+|\d{9,}_is1)$", O);

        // ---------- 2. Nom du logiciel (le premier qui correspond gagne) ----------
        static readonly KeyValuePair<string, Regex>[] ReglesNom =
        {
            // Kits de développement d'abord : « .NET SDK », « Java SE Development Kit », « Windows SDK ».
            R(Developpement, @"^(?!.*\b(nvidia|amd|intel|realtek|logitech|razer|corsair|frameview|steamvr)\b).*\b(sdk|development kit|jdk|devkit|build tools)\b"),
            R(Composants, @"visual c\+\+.*(redistributable|runtime)|\bvc\+\+ ?redist|\bvcredist|\.net (framework|runtime|desktop runtime|core runtime|host)|\bdesktop runtime\b|asp\.net core|\bwebview ?2\b|\bdirectx\b|\bxna framework\b|^java \d|^java( se)? runtime|^java\b.*\bupdate \d|^java auto updater\b|\bjre\b|\bruntime environment\b|\bvulkan run ?time|\bopenal\b|\bphysx\b|\buniversal crt\b|\bmsxml\b|\bsql server .*(native client|clr types|compact)|\bodbc driver\b|\bole db driver\b|\baccess database engine\b|\bwindows ?app ?runtime\b|^microsoft edge update\b|\bgameinput\b|\btools for office runtime\b|\bvisual basic .*runtime\b|\bgtk\+? runtime\b|\bapple (mobile device|application) support\b|^bonjour\b"),
            R(Navigateurs, @"^(google chrome|chromium|ungoogled chromium|mozilla firefox|firefox|brave|opera( gx| stable| beta| developer| crypto| air)?|vivaldi|microsoft edge|waterfox|librewolf|tor browser|zen browser|floorp|thorium|duckduckgo|mullvad browser|pale moon|seamonkey|maxthon|cent browser|comodo dragon|avast secure browser|avg secure browser|epic privacy browser|ccleaner browser|srware iron|supermium|ghostery|helium)\b|^(arc|zen|iron|orion|sidekick|min|midori|basilisk|k-meleon|mercury|yandex)( browser)?$|\bmozilla maintenance service\b|\bweb browser\b"),
            R(Jeux, @"^steam$|^steam\b(?!.*rom manager)|\bepic games launcher\b|^gog galaxy\b|\bubisoft connect\b|^uplay\b|^ea app\b|^ea desktop\b|^origin$|^battle\.net\b|^riot (client|vanguard)\b|\bleague of legends\b|^valorant\b|\brockstar games (launcher|social club)\b|^social club\b|^amazon games\b|^itch\b|^playnite\b|\bheroic games launcher\b|^minecraft\b|^roblox\b|^fortnite\b|\bgenshin impact\b|\bhonkai\b|\bwuthering waves\b|\bzenless zone zero\b|^hoyoplay\b|\bwargaming\.net game center\b|^world of (tanks|warships|warcraft)\b|^war thunder\b|^bluestacks\b|^gameloop\b|^ldplayer\b|^noxplayer\b|^memu\b|^retroarch\b|^dolphin\b|^pcsx2\b|^rpcs3\b|^ryujinx\b|^cemu\b|^xenia\b|^ppsspp\b|^duckstation\b|^mame\b|^launchbox\b|\bgeforce now\b|^wemod\b|^cheat engine\b|^vortex\b|\bmod organizer\b|^curseforge\b|^overwolf\b|^modrinth\b|^prism launcher\b|^multimc\b|^tlauncher\b|^lunar client\b|^badlion\b|^r2modman\b|^thunderstore\b|^faceit\b|^esea\b|\beasy ?anti-?cheat\b|^battleye\b|\bpunkbuster\b|^medal\b|^porofessor\b|^mobalytics\b|^outplayed\b|\bvirtual desktop streamer\b|\bemulationstation\b|^steamvr\b|^blitz\b"),
            R(Communication, @"^(discord|msteams|vesktop|dorion|legcord|armcord|webcord|teamspeak|mumble|skype|microsoft teams|teams machine-wide|slack|telegram|whatsapp|signal|element|viber|threema|jami|thunderbird|mozilla thunderbird|betterbird|mailbird|mailspring|em client|postbox|webex|cisco webex|guilded|ferdium|rambox|franz|beeper|kakaotalk|wechat|qtox|chatterino|hexchat|mirc|pidgin|ventrilo|ringcentral|proton mail|tutanota)\b|^zoom\b(?! player)|^(line|wire|session|teams|tuta)$"),
            R(Securite, @"^(bitdefender|avast|avg (antivirus|internet security|anti-?virus)|kaspersky|eset|norton|mcafee|malwarebytes|sophos|trend micro|f-secure|panda (dome|free antivirus|antivirus)|webroot|avira|totalav|surfshark|nordvpn|nordpass|nordlocker|expressvpn|proton ?vpn|proton pass|proton authenticator|mullvad vpn|private internet access|cyberghost|windscribe|tunnelbear|hotspot shield|hide\.me|ipvanish|purevpn|vyprvpn|cloudflare warp|wireguard|openvpn|softether|forticlient|globalprotect|cisco (anyconnect|secure client)|pulse secure|zscaler|tailscale|zerotier|netbird|bitwarden|1password|keepass|keepassxc|dashlane|lastpass|roboform|enpass|veracrypt|truecrypt|cryptomator|axcrypt|gpg4win|kleopatra|comodo (internet security|antivirus|firewall)|zonealarm|glasswire|simplewall|tinywall|windows firewall control|portmaster|emsisoft|hitmanpro|adwcleaner|malwarebytes adwcleaner|spybot|superantispyware|zemana|g data|bullguard|immunet|clamwin|360 total security|ente auth|authy|yubico|yubikey)\b"),
            R(Pilotes, @"\b(driver|drivers|pilote|pilotes|chipset|firmware)\b|^(nvidia|geforce|amd|radeon|realtek|logitech|logi (options|tune|bolt)|lghub|g hub|razer|corsair|icue|steelseries|hyperx|ngenuity|roccat|glorious|wooting|asus|armoury crate|aura|ai suite|msi|afterburner|rivatuner|gigabyte|aorus|rgb fusion|asrock|nzxt|thermaltake|cooler master|masterplus|lian li|l-connect|deepcool|signalrgb|openrgb|evga|precision x|sapphire|trixx|zotac|elgato|stream deck|wave link|camera hub|tobii|wacom|xp-pen|huion|8bitdo|ds4windows|xbox accessories|samsung (magician|nvme|portable ssd)|crucial|western digital|wd (dashboard|discovery|security|backup)|seagate|kingston|sandisk|hp (smart|support|print|scan|officejet|deskjet|envy|laserjet|omen|wolf)|omen gaming hub|canon|epson|brother|xerox|lexmark|kyocera|ricoh|synaptics|elan|dolby|dts|nahimic|sonic studio|waves maxxaudio|maxxaudio|conexant|sound blaster|creative (app|sound)|focusrite|scarlett|behringer|universal audio|motu|presonus universal control|asio4all|flexasio|fiio|goxlr|beacn|rodecaster|rode (central|connect)|shure|thrustmaster|fanatec|moza|simagic|turtle beach|jabra|plantronics|poly lens|lenovo (vantage|system update|legion)|dell (supportassist|command|update|power manager|peripheral|digital delivery|display manager)|alienware|alienfx|acer (care center|predatorsense|nitrosense|quick access)|predatorsense|nitrosense|huawei pc manager|myasus|benq|tp-link|netgear|d-link|killer|intel|qualcomm|atheros|broadcom|mediatek|marvell|aquantia|ralink|vjoy|vigem|hidhide|interception|ftdi|silicon labs|cp210x|prolific|nefarius|parsec virtual|usbpcap|bluetooth)\b|\bnvidia\b|\bgeforce\b"),
            R(Bureautique, @"^(microsoft (office|365|word|excel|powerpoint|outlook|onenote|access|publisher|project|visio)|office (16|15) click-to-run|libreoffice|openoffice|apache openoffice|onlyoffice|wps office|softmaker|freeoffice|adobe acrobat|acrobat reader|adobe reader|foxit|sumatra ?pdf|pdf24|pdfsam|pdf-xchange|pdfgear|nitro (pro|pdf)|notion|obsidian|evernote|joplin|logseq|anytype|simplenote|standard notes|qownnotes|typora|marktext|calibre|kindle|adobe digital editions|xmind|freemind|freeplane|zotero|mendeley|grammarly|deepl|antidote|languagetool|scribus|texmaker|texstudio|miktex|lyx|todoist|ticktick|trello|clickup|gnucash|homebank|ganttproject|scrivener|zim desktop wiki|cherrytree|okular|naps2|xournal|paperless)\b|\bpdf (reader|editor|creator|viewer)\b|\boffice (professional|standard|home|plus)\b"),
            R(Developpement, @"^(visual studio|microsoft visual studio|vs_\w+|vs code|vscodium|cursor|windsurf|zed|sublime (text|merge)|atom|brackets|eclipse|netbeans|intellij|pycharm|webstorm|phpstorm|rider|clion|goland|rubymine|datagrip|dataspell|rustrover|jetbrains|android studio|unity|unreal engine|godot|gamemaker|rpg maker|github (desktop|cli)|git( for windows| lfs| extensions)?$|git\b(?!hub)|gitkraken|sourcetree|tortoise(git|svn|hg)|smartgit|lazygit|python|pypy|anaconda|miniconda|node\.?js|nvm|yarn|pnpm|go programming language|golang|rustup|ruby|strawberry perl|activeperl|php|composer|xampp|wampserver|laragon|mysql|mariadb|postgresql|mongodb|redis|sqlite|dbeaver|heidisql|navicat|sql server management studio|microsoft sql server|azure data studio|docker|podman|rancher desktop|minikube|terraform|vagrant|packer|windows subsystem for linux|putty|kitty|mobaxterm|termius|tabby|windows terminal|powershell|winscp|postman|insomnia|bruno|fiddler|wireshark|npcap|winpcap|ngrok|cmake|ninja|mingw|msys2|cygwin|llvm|clang|nasm|qt creator|arduino|platformio|matlab|octave|r for windows|rstudio|jupyter|spyder|ollama|lm studio|gpt4all|beyond compare|winmerge|meld|kdiff3|hxd|imhex|010 editor|ghidra|x64dbg|dnspy|ilspy|iis express|microsoft azure|azure cli|aws (cli|command line)|google cloud sdk|flutter|gradle|maven|nuget|chocolatey|neovim|vim|emacs|hugo|oh my posh|starship)\b|^notepad\+\+|^rust (\d|\(|stable)|^julia \d|\b(ide|compiler|debugger)\b"),
            R(Multimedia, @"^(vlc|obs studio|obs|streamlabs|spotify|itunes|apple music|audacity|gimp|krita|paint\.net|blender|davinci resolve|handbrake|mpc-hc|mpc-be|mpc-qt|media player classic|potplayer|kmplayer|gom (player|mix|cam)|foobar2000|musicbee|aimp|winamp|k-lite|shotcut|kdenlive|openshot|olive|lightworks|capcut|clipchamp|adobe (photoshop|premiere|after effects|lightroom|illustrator|audition|media encoder|indesign|animate|character animator|bridge|substance|creative cloud|xd|dimension|fresco)|affinity|inkscape|darktable|rawtherapee|digikam|irfanview|xnview|faststone|imageglass|jpegview|honeyview|nomacs|voicemeeter|vb-audio|vb-cable|virtual audio cable|equalizer apo|peace|fl studio|ableton|reaper|cubase|studio one|bitwig|lmms|reason|native instruments|native access|izotope|serato|virtualdj|virtual dj|mixxx|traktor|plex|jellyfin|kodi|stremio|mpv|jriver|tidal|deezer|amazon music|youtube music|netflix|mkvtoolnix|makemkv|avidemux|ffmpeg|xmedia recode|format factory|freemake|any video converter|cyberlink|powerdvd|powerdirector|nero|camtasia|snagit|bandicam|fraps|screentogif|corel|paintshop|aseprite|clip studio|medibang|zbrush|autodesk|maya|3ds max|cinema 4d|houdini|sketchup|fusion 360|freecad|solidworks|magix|vegas|movavi|wondershare|filmora|wavepad|videopad|ocenaudio|mp3tag|musicbrainz picard|exact audio copy|dbpoweramp|steinberg|arturia|spitfire|kontakt|gopro|insta360)\b"),
            R(Utilitaires, @"^(7-zip|winrar|peazip|bandizip|nanazip|izarc|winzip|cpu-z|gpu-z|hwinfo|hwmonitor|aida64|occt|prime95|cinebench|3dmark|furmark|crystaldisk|crystal disk|hard disk sentinel|everything|listary|flow launcher|wox|powertoys|revo uninstaller|geek uninstaller|bulk crap uninstaller|iobit|advanced systemcare|driver booster|ccleaner|bleachbit|wise (disk|registry|care|program)|glary|wiztree|windirstat|treesize|spacesniffer|rufus|ventoy|balenaetcher|etcher|win32 disk imager|imgburn|cdburnerxp|ashampoo|daemon tools|wincdemu|teamviewer|anydesk|rustdesk|parsec|chrome remote desktop|splashtop|tightvnc|ultravnc|realvnc|vnc|remote desktop|qbittorrent|utorrent|bittorrent|transmission|deluge|tixati|jdownloader|internet download manager|free download manager|xtreme download manager|ab download manager|motrix|yt-dlp|4k (video|youtube|stogram)|dropbox|google drive|megasync|pcloud|nextcloud|owncloud|syncthing|synctrayzor|resilio|box (drive|sync)|icloud|proton drive|sharex|greenshot|lightshot|flameshot|picpick|autohotkey|autoit|f\.lux|lively wallpaper|wallpaper engine|rainmeter|translucenttb|taskbarx|roundedtb|startallback|startisback|start11|stardock|fences|groupy|open-shell|classic shell|explorerpatcher|windhawk|nilesoft|winaero|o&o|shutup10|process (explorer|hacker|lasso|monitor)|system informer|sysinternals|autoruns|tcpview|speccy|recuva|testdisk|photorec|veeam|macrium|acronis|easeus|aomei|minitool|paragon|partition|virtualbox|oracle vm virtualbox|vmware|qemu|ditto|copyq|quicklook|directory opus|total commander|xyplorer|q-dir|freecommander|double commander|onecommander|qttabbar|nvcleanstall|display driver uninstaller|lockhunter|unlocker|nirsoft|snappy driver|driver store explorer|libre ?hardware monitor|open hardware monitor|core temp|realtemp|throttlestop|fan ?control|speedfan|argus monitor|latencymon|timer resolution|intelligent standby|mem reduct|park control|twinkle tray|monitorian|displayfusion|dual monitor tools|custom resolution utility|colorcontrol|caffeine|dontsleep|eartrumpet|soundswitch|teracopy|fastcopy|ultracopier|bulk rename|advanced renamer|file converter|notepads|notepad3|notepad2|mouse without borders|barrier|input director|synergy|deskflow|localsend|send anywhere|kde connect|intel unison|scrcpy|airdroid|unigetui|wingetui|patch my pc|ninite|zoomit|glazewm|policy plus|dismtools|ntlite|gsudo|advanced ip scanner|angry ip scanner|nmap|autoclicker|blurautoclicker|opautoclicker|tweakium|ultimate windows tweaker|claude|chatgpt|perplexity)\b|^files$"),
            R(Windows, @"^(microsoft (update health tools|onedrive|pc manager|search|bing|gaming services|windows desktop|intune|copilot)|onedrive|windows pc health check|pc health check|windows (subsystem for android|admin center|mixed reality|11 installation assistant|10 update assistant|setup remediations|media player)|update for (windows|microsoft)|copilot|cortana)\b")
        };

        // ---------- 3. Éditeur (après le nom et le catalogue) ----------
        static readonly KeyValuePair<string, Regex>[] ReglesEditeur =
        {
            R(Jeux, @"\b(valve|epic games|gog|cd projekt|ubisoft|electronic arts|blizzard|activision|riot games|rockstar games|bethesda|zenimax|id software|2k|take-two|square enix|bandai namco|sega|capcom|konami|paradox|devolver|mojang|hoyoverse|cognosphere|mihoyo|kuro games|wargaming|gaijin|krafton|pubg|nexon|ncsoft|netmarble|pearl abyss|smilegate|kakao games|garena|innersloth|re-logic|larian|fromsoftware|focus (entertainment|home)|thq|deep silver|koch media|plaion|warner bros\.? (games|interactive)|wb games|frontier developments|creative assembly|sports interactive|kalypso|team17|techland|remedy|4a games|gearbox|bungie|respawn|digital extremes|grinding gear|facepunch|behaviour interactive|embark studios|psyonix|hi-rez|bohemia interactive|klei|coffee stain|chucklefish|annapurna|raw fury|tinybuild|team cherry|supergiant|motion twin|11 bit|ghost ship|iron gate|keen software|tripwire|saber interactive|nintendo|sony interactive|xbox game studios|microsoft studios|netease games|gameforge|miniclip|king digital|supercell|playtika|overwolf|bluestacks|tencent games|level infinite|amazon games|scopely)\b"),
            R(Pilotes, @"\b(nvidia|advanced micro devices|amd|intel|realtek|logitech|razer|corsair|steelseries|hyperx|asustek|asus|micro-star|msi|gigabyte|asrock|nzxt|thermaltake|cooler master|lian li|deepcool|evga|sapphire|zotac|elgato|tobii|wacom|synaptics|elan microelectronics|dolby|dts|a-volute|nahimic|waves audio|conexant|creative (technology|labs)|focusrite|qualcomm|broadcom|mediatek|marvell|rivet networks|killer networking|samsung electronics|western digital|seagate|crucial|micron|kingston|sandisk|hp inc|hewlett|canon|seiko epson|epson|brother industries|xerox|lexmark|kyocera|ricoh|lenovo|dell|alienware|acer|huawei|tp-link|netgear|d-link|8bitdo|thrustmaster|guillemot|fanatec|endor|turtle beach|jabra|gn audio|plantronics|poly|shure|rode|tc-helicon|behringer|music tribe|universal audio|motu|presonus|roland|yamaha|silicon lab|ftdi|prolific|nefarius|whirlwind fx|signalrgb|glorious|wooting|roccat|beyerdynamic|sennheiser|epos|audio-technica|fiio)\b"),
            R(Securite, @"\b(bitdefender|avast|avg|gen digital|nortonlifelock|norton|symantec|kaspersky|eset|mcafee|malwarebytes|sophos|trend micro|f-secure|panda security|webroot|avira|emsisoft|g data|bullguard|comodo|xcitium|check point|zonealarm|glasswire|nord security|nordvpn|nordsec|tefincom|expressvpn|express vpn|kape|surfshark|proton ag|proton technologies|mullvad|private internet access|cyberghost|windscribe|tunnelbear|anchorfree|pango|ipvanish|purevpn|bitwarden|agilebits|1password|dominik reichl|keepassxc|dashlane|lastpass|roboform|siber systems|idrix|cryptomator|skymatic|fortinet|palo alto|zscaler|cloudflare|wireguard|openvpn|yubico|safing|totalav|tailscale|zerotier)\b"),
            R(Communication, @"\b(discord|slack technologies|zoom (video )?communications|skype|telegram|whatsapp|meta platforms|signal messenger|open whisper|new vector|viber|rakuten|teamspeak|mumble|webex|mzla|mailbird|em client|ringcentral|beeper|ferdium|rambox)\b"),
            R(Bureautique, @"\b(the document foundation|apache software foundation|ascensio|onlyoffice|kingsoft|softmaker|foxit|krzysztof kowalczyk|geek software|tracker software|nitro software|notion labs|obsidian|evernote|joplin|logseq|kovid goyal|xmind|corporation for digital scholarship|zotero|mendeley|grammarly|deepl|druide|languagetool|scribus|typora|doist|ticktick|literature (and|&) latte|miktex|intuit|cyanfish)\b"),
            R(Developpement, @"\b(jetbrains|github|git development community|python software foundation|node\.js foundation|openjs|docker|hashicorp|postman|sublime hq|anysphere|codeium|zed industries|unity technologies|the qt company|qt group|arduino|mathworks|posit|rstudio|anaconda|mongodb|postgresql|enterprisedb|dbeaver|ansgar becker|scooter software|winmerge|wireshark|insecure\.com|nmap project|telerik|progress software|atlassian|axosoft|gitkraken|ollama|element labs|kitware|msys2|cygwin|rubyinstaller|strawberry perl|activestate|apache friends|bitnami|godot)\b"),
            R(Multimedia, @"\b(videolan|obs project|spotify|audacity|muse group|the gimp|krita|dotpdn|blender foundation|blackmagic|handbrake|potplayer|kakao|daum|gom|peter pawlowski|musicbee|aimp|winamp|codec guide|cyberlink|corel|adobe|serif|inkscape|irfan skiljan|xnsoft|faststone|vb-audio|image-line|ableton|cockos|steinberg|bitwig|izotope|native instruments|plugin alliance|plex|xbmc|kodi|stremio|tidal|deezer|techsmith|bandicam|nero|magix|vegas creative|movavi|wondershare|bytedance|capcut|streamlabs|nch software|avid|reason studios|arturia|autodesk|maxon|sidefx|foundry|chaos software|trimble|apple)\b"),
            R(Utilitaires, @"\b(igor pavlov|win\.rar|rarlab|alexander roshal|giorgio tani|bandisoft|cpuid|realix|martin malik|finalwire|crystal dew world|hiyohiyo|voidtools|vs revo group|klocman|iobit|piriform|wisecleaner|glarysoft|antibody software|jam software|pete batard|akeo|ventoy|balena|teamviewer|anydesk|philandro|rustdesk|parsec|splashtop|realvnc|glavsoft|uvnc|qbittorrent|bittorrent|transmission|appwork|tonec|softdeluxe|dropbox|mega limited|pcloud|nextcloud|syncthing|resilio|sharex|skillbrains|autohotkey|f\.lux|flux software|rainmeter|stardock|startisback|open-shell|winaero|o&o software|sysinternals|cgsecurity|veeam|paramount software|macrium|acronis|easeus|chengdu yiwo|aomei|minitool|paragon|oracle|vmware|bitsum|code sector|ghisler|donald lessau|gpsoftware|ninite|secure age|patch my pc|devolutions|mobatek|nir sofer|nirsoft)\b")
        };
        static readonly Regex EditeurMicrosoft = new Regex(@"\bmicrosoft\b", O);

        static KeyValuePair<string, Regex> R(string type, string motif) { return new KeyValuePair<string, Regex>(type, new Regex(motif, O)); }

        // « Counter-Strike™ 2 (x64) » -> « counter-strike 2 (x64) » : minuscules, sans ™ ® ©, espaces simples.
        public static string Propre(string nom)
        {
            string s = (nom ?? "").Replace('\u2122', ' ').Replace('\u00AE', ' ').Replace('\u00A9', ' ').Replace('\u00A0', ' ');
            s = Regex.Replace(s, @"\((tm|r|c)\)", " ", O);
            s = Regex.Replace(s, @"\s+", " ").Trim();
            return s.ToLowerInvariant();
        }
        public static string Cle(string nom) { return Restes.Norm(Restes.SansVersion(Propre(nom))); }

        // Classement sans internet. null = inconnu.
        public static string Local(LogicielInstalle l, out string pourquoi)
        {
            pourquoi = null;
            string nom = Propre(l.Nom);
            // Jeux : dossier de jeux, désinstalleur d'un lanceur, entrée de Steam, d'Ubisoft ou de GOG.
            foreach (string f in new[] { l.Dossier, l.FichierIcone, l.Commande })
            {
                if (!string.IsNullOrEmpty(f) && JeuChemin.IsMatch(f)) { pourquoi = "d'après son dossier"; return Jeux; }
            }
            if ((!string.IsNullOrEmpty(l.Commande) && JeuCommande.IsMatch(l.Commande)) || JeuCle.IsMatch(l.CleNom ?? ""))
            {
                pourquoi = "d'après son désinstalleur"; return Jeux;
            }
            foreach (var r in ReglesNom) if (r.Value.IsMatch(nom)) { pourquoi = "d'après son nom"; return r.Key; }
            string c = Catalogue(nom);
            if (c != null) { pourquoi = "d'après le catalogue de la page Installer"; return c; }
            string ed = Propre(l.Editeur);
            if (ed.Length > 0)
            {
                foreach (var r in ReglesEditeur) if (r.Value.IsMatch(ed)) { pourquoi = "d'après son éditeur"; return r.Key; }
                if (EditeurMicrosoft.IsMatch(ed)) { pourquoi = "d'après son éditeur"; return Windows; }
            }
            return null;
        }

        public static Rangement Classer(LogicielInstalle l)
        {
            Charger();
            Retenu r;
            lock (verrou) cache.TryGetValue(Cle(l.Nom), out r);
            if (r != null && r.Source == "toi" && De(r.Type, Liste) != null) return new Rangement { Type = r.Type, Pourquoi = "rangé par toi", ParToi = true };
            string pourquoi;
            string t = Local(l, out pourquoi);
            if (t != null) return new Rangement { Type = t, Pourquoi = pourquoi };
            if (r != null && r.Source == "internet" && De(r.Type, Liste) != null)
                return new Rangement { Type = r.Type, Pourquoi = "d'après Wikidata : « " + r.Info + " »", Internet = true };
            return new Rangement { Type = Autres, Pourquoi = "type inconnu", Inconnu = true };
        }

        // Page Démarrage. noms : les noms sûrs (le premier sert de clé à retenir et de nom demandé à internet) ;
        // autres : des noms de secours (description du fichier, nom du fichier…). Les règles de nom passent sur tous
        // les noms avant l'éditeur. « Mises à jour » se lit seulement dans les noms sûrs : Discord, Slack ou Teams se
        // lancent par un « Update.exe » qui n'est pas une mise à jour.
        static readonly Regex ReMiseAJour = new Regex(@"^mise à jour de |\b(update|updater|updates|auto-?updater?|maintenance service|update ?(service|task|scheduler|checker|helper|notifier|agent|monitor))\b|googleupdate|edgeupdate|braveupdate|jusched|\bupdatetask", O);
        public static Rangement ClasserDemarrage(IList<string> noms, IList<string> autres, string editeur, string fichier, string commande)
        {
            Charger();
            var surs = (noms ?? new string[0]).Where(x => !string.IsNullOrEmpty(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var tous = surs.Concat(autres ?? new string[0]).Where(x => !string.IsNullOrEmpty(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            string principal = surs.Count > 0 ? surs[0] : "";
            Retenu r = null;
            if (principal.Length > 0) lock (verrou) cache.TryGetValue(Cle(principal), out r);
            if (r != null && r.Source == "toi" && De(r.Type, ListeDemarrage) != null) return new Rangement { Type = r.Type, Pourquoi = "rangé par toi", ParToi = true };
            string pourquoi;
            string t = LocalDemarrage(surs, tous, editeur, fichier, commande, out pourquoi);
            if (t != null) return new Rangement { Type = t, Pourquoi = pourquoi };
            if (r != null && r.Source == "internet" && De(r.Type, ListeDemarrage) != null)
                return new Rangement { Type = r.Type, Pourquoi = "d'après Wikidata : « " + r.Info + " »", Internet = true };
            return new Rangement { Type = Autres, Pourquoi = "type inconnu", Inconnu = true };
        }
        static string LocalDemarrage(List<string> surs, List<string> tous, string editeur, string fichier, string commande, out string pourquoi)
        {
            pourquoi = "d'après son nom";
            foreach (string n in surs) if (ReMiseAJour.IsMatch(Propre(n))) return MisesAJour;
            string principal = surs.Count > 0 ? surs[0] : "";
            string dossier = "";
            try { if (!string.IsNullOrEmpty(fichier)) dossier = Path.GetDirectoryName(fichier) + "\\"; } catch { }
            for (int i = 0; i <= tous.Count; i++)
            {
                // D'abord chaque nom sans l'éditeur, puis le nom principal avec l'éditeur.
                var l = new LogicielInstalle { Nom = i < tous.Count ? tous[i] : principal, Editeur = i < tous.Count ? "" : (editeur ?? ""), Dossier = dossier, FichierIcone = fichier, Commande = commande ?? "" };
                string t = Local(l, out pourquoi);
                if (t != null) return t;
            }
            pourquoi = null;
            return null;
        }

        // ---------- Catalogue de la page « Installer » (nom ou identifiant winget) ----------
        static Dictionary<string, string> catExacts;
        static List<KeyValuePair<string, string>> catDebuts;
        static int catNombre = -1;
        static string Catalogue(string nom)
        {
            var cat = Cat.Logiciels;
            if (cat == null || cat.Count == 0) return null;
            lock (verrou)
            {
                if (catNombre != cat.Count)
                {
                    catExacts = new Dictionary<string, string>(StringComparer.Ordinal);
                    catDebuts = new List<KeyValuePair<string, string>>();
                    foreach (var a in cat.ToList())
                    {
                        string t = TypeCatalogue(a.Categorie);
                        string n = Restes.SansVersion(Propre(a.Nom));
                        if (Restes.Norm(n).Length >= 3 && !catExacts.ContainsKey(Restes.Norm(n))) catExacts[Restes.Norm(n)] = t;
                        if (n.Length >= 3) catDebuts.Add(new KeyValuePair<string, string>(n + " ", t));
                        string w = (a.Winget ?? "");
                        if (w.Length > 0 && w.IndexOf(':') < 0)
                        {
                            string wn = Restes.Norm(w);
                            if (wn.Length >= 5 && !catExacts.ContainsKey(wn)) catExacts[wn] = t;
                        }
                    }
                    catNombre = cat.Count;
                }
                string sv = Restes.SansVersion(nom);
                string t2;
                if (catExacts.TryGetValue(Restes.Norm(sv), out t2)) return t2;
                foreach (var kv in catDebuts) if (sv.StartsWith(kv.Key, StringComparison.Ordinal)) return kv.Value;
                return null;
            }
        }
        static string TypeCatalogue(string categorie)
        {
            switch (categorie ?? "")
            {
                case "Communication": return Communication;
                case "Documents": return Bureautique;
                case "Développement": return Developpement;
                case "Jeux": return Jeux;
                case "Multimédia": return Multimedia;
                case "Navigateurs": return Navigateurs;
                default: return Utilitaires;
            }
        }

        // ---------- Ce que Tweakium a retenu (internet et rangements faits par toi) ----------
        class Retenu { public string Type = "", Source = "", Info = ""; public DateTime Date; }
        static Dictionary<string, Retenu> cache;
        static readonly object verrou = new object();
        static string Fichier { get { return Path.Combine(Programme.Dossier, "types-logiciels.txt"); } }
        static string FichierOptions { get { return Path.Combine(Programme.Dossier, "desinstaller.txt"); } }

        static void Charger()
        {
            lock (verrou)
            {
                if (cache != null) return;
                cache = new Dictionary<string, Retenu>(StringComparer.Ordinal);
                try
                {
                    if (!File.Exists(Fichier)) return;
                    foreach (string ligne in File.ReadAllLines(Fichier, Encoding.UTF8))
                    {
                        if (ligne.Length == 0 || ligne[0] == '#') continue;
                        string[] p = ligne.Split('\t');
                        if (p.Length < 4 || p[0].Length == 0) continue;
                        DateTime d;
                        if (!DateTime.TryParseExact(p[3], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) d = DateTime.MinValue;
                        cache[p[0]] = new Retenu { Type = p[1], Source = p[2], Date = d, Info = p.Length > 4 ? p[4] : "" };
                    }
                }
                catch (Exception e) { Programme.Trace("Types de logiciels : lecture impossible : " + e.Message); }
            }
        }

        static void Enregistrer()
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("# Tweakium : type de chaque logiciel (page Désinstaller). nom<TAB>type<TAB>source (internet = Wikidata, toi = rangé par toi)<TAB>date<TAB>info");
                lock (verrou)
                    foreach (var kv in cache.OrderBy(x => x.Key, StringComparer.Ordinal))
                        sb.AppendLine(kv.Key + "\t" + kv.Value.Type + "\t" + kv.Value.Source + "\t" + kv.Value.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "\t" + (kv.Value.Info ?? "").Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' '));
                Directory.CreateDirectory(Programme.Dossier);
                File.WriteAllText(Fichier, sb.ToString(), new UTF8Encoding(false));
            }
            catch (Exception e) { Programme.Trace("Types de logiciels : enregistrement impossible : " + e.Message); }
        }

        // Clic droit > ranger : null = revenir au rangement automatique.
        public static void Ranger(string nom, string type)
        {
            Charger();
            string cle = Cle(nom);
            if (cle.Length == 0) return;
            lock (verrou)
            {
                if (type == null) { Retenu r; if (cache.TryGetValue(cle, out r) && r.Source == "toi") cache.Remove(cle); }
                else cache[cle] = new Retenu { Type = type, Source = "toi", Date = DateTime.Today };
            }
            Enregistrer();
        }

        // ---------- Options de la page (C:\ProgramData\Tweakium\desinstaller.txt) ----------
        // « internet=non » : ne rien demander à Wikidata. « ouverts=Jeux;Navigateurs » : blocs ouverts.
        static Dictionary<string, string> options;
        static Dictionary<string, string> Options()
        {
            if (options != null) return options;
            options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (File.Exists(FichierOptions))
                    foreach (string l in File.ReadAllLines(FichierOptions, Encoding.UTF8))
                    {
                        int i = l.IndexOf('=');
                        if (i > 0) options[l.Substring(0, i).Trim()] = l.Substring(i + 1).Trim();
                    }
            }
            catch { }
            return options;
        }
        static void EcrireOptions()
        {
            try
            {
                Directory.CreateDirectory(Programme.Dossier);
                File.WriteAllLines(FichierOptions, Options().Select(kv => kv.Key + "=" + kv.Value).ToArray(), new UTF8Encoding(false));
            }
            catch (Exception e) { Programme.Trace("Désinstaller : options non enregistrées : " + e.Message); }
        }
        public static bool Internet
        {
            get { string v; return !Options().TryGetValue("internet", out v) || v != "non"; }
            set { Options()["internet"] = value ? "oui" : "non"; EcrireOptions(); }
        }
        // cle : « ouverts » pour Désinstaller, « ouverts-demarrage » pour Démarrage.
        public static HashSet<string> Ouverts(string cle)
        {
            string v;
            var r = new HashSet<string>(StringComparer.Ordinal);
            if (Options().TryGetValue(cle, out v)) foreach (string s in v.Split(';')) if (s.Trim().Length > 0) r.Add(s.Trim());
            return r;
        }
        public static void Ouverts(string cle, IEnumerable<string> types) { Options()[cle] = string.Join(";", types.ToArray()); EcrireOptions(); }

        // ---------- 4. Internet : Wikidata ----------
        public static bool HorsLigne { get { return erreurs >= 3 && (DateTime.Now - derniereErreur).TotalMinutes < 10; } }
        static int erreurs;
        static DateTime derniereErreur;

        // Faut-il demander ce logiciel à internet ? (inconnu, pas encore demandé ou pas trouvé il y a plus de 30 jours)
        public static bool AChercher(string nom)
        {
            Charger();
            if (Envoyable(Requete(nom)) == null) return false;
            Retenu r;
            lock (verrou) if (!cache.TryGetValue(Cle(nom), out r)) return true;
            if (r.Source == "toi" || r.Type.Length > 0) return false;
            return (DateTime.Today - r.Date).TotalDays > 30;
        }

        // Fil de fond : demande le type à Wikidata et le retient. false = internet ne répond pas.
        public static bool ChercherEtRetenir(string nom)
        {
            Charger();
            string info;
            string type;
            try { type = Chercher(nom, out info); }
            catch (Exception e)
            {
                erreurs++;
                derniereErreur = DateTime.Now;
                Programme.Trace("Types de logiciels : Wikidata ne répond pas (" + e.Message + ")");
                return false;
            }
            erreurs = 0;
            lock (verrou) cache[Cle(nom)] = new Retenu { Type = type ?? "", Source = "internet", Date = DateTime.Today, Info = info ?? "" };
            Enregistrer();
            return true;
        }

        // Le texte envoyé : le nom sans version, sans « (x64) », sans ™.
        static string Requete(string nom)
        {
            string s = Restes.SansVersion((nom ?? "").Replace('\u2122', ' ').Replace('\u00AE', ' ').Replace('\u00A9', ' '));
            s = Regex.Replace(s, @"\((tm|r|c)\)", " ", O);
            return Regex.Replace(s, @"\s+", " ").Trim(' ', '-', ':', ',');
        }
        // Rien de personnel ne part : ni ton nom d'utilisateur, ni celui du PC, ni un chemin, une adresse ou un identifiant.
        static string Envoyable(string q)
        {
            if (string.IsNullOrEmpty(q) || q.Length < 3 || q.Length > 90 || !q.Any(char.IsLetter)) return null;
            if (q.IndexOf('\\') >= 0 || q.IndexOf('/') >= 0 || q.IndexOf('@') >= 0 || Regex.IsMatch(q, @"[0-9a-f]{8}-[0-9a-f]{4}|\{|\}|\bS-1-\d+-\d|[0-9a-f]{12,}|\d{6,}", O)) return null;
            foreach (string p in new[] { Environment.UserName, Environment.MachineName })
                if (!string.IsNullOrEmpty(p) && p.Length >= 3 && q.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0) return null;
            return q;
        }
        static string Agent()
        {
            string depot = "";
            try { depot = MiseAJour.Depot() ?? ""; } catch { }
            return "Tweakium" + (depot.Length > 0 ? " (https://github.com/" + depot + ")" : "");
        }

        // Une ou deux questions à Wikidata (le nom, puis le nom sans « Pro », « Deluxe Edition »…). Renvoie le type, ou "" si rien trouvé.
        // Lance une exception si internet ne répond pas.
        public static string Chercher(string nom, out string info)
        {
            info = "";
            string q = Envoyable(Requete(nom));
            if (q == null) return "";
            var essais = new List<string> { q };
            string court = Regex.Replace(q, @"\s+-\s+.*$|\b(pro|free|premium|deluxe|ultimate|standard|professional|home|lite|portable|beta|edition|for windows|launcher|client|desktop|app)\b", " ", O);
            court = Regex.Replace(court, @"\s+", " ").Trim(' ', '-', ':', ',');
            if (court.Length >= 3 && !string.Equals(court, q, StringComparison.OrdinalIgnoreCase)) essais.Add(court);
            foreach (string e in essais)
            {
                string t = Wikidata(e, out info);
                if (t.Length > 0) return t;
            }
            info = "";
            return "";
        }

        static string Wikidata(string q, out string info)
        {
            info = "";
            try { System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12; } catch { }
            string url = "https://www.wikidata.org/w/api.php?action=wbsearchentities&format=json&type=item&limit=8&language=en&uselang=en&search=" + Uri.EscapeDataString(q);
            string json = Web.Texte(url, 8000, Agent());
            object o = J.Lire(json);
            string nq = Restes.Norm(q);
            var proches = new List<string[]>();
            foreach (object x in J.A(o, "search"))
            {
                string label = J.S(x, "label"), desc = J.S(x, "description");
                if (desc.Length == 0) continue;
                string nl = Restes.Norm(label), nm = Restes.Norm(J.S(J.V(x, "match"), "text"));
                bool exact = nl == nq || nm == nq;
                if (exact)
                {
                    string t = DepuisDescription(desc);
                    if (t != null) { info = desc; return t; }
                }
                else if (nl.Length >= 5 && (nq.StartsWith(nl, StringComparison.Ordinal) || nl.StartsWith(nq, StringComparison.Ordinal))) proches.Add(new[] { desc });
            }
            foreach (var p in proches)
            {
                string t = DepuisDescription(p[0]);
                if (t != null) { info = p[0]; return t; }
            }
            return "";
        }

        // Description anglaise de Wikidata (« 2020 video game », « web browser »…) -> type. null = pas un logiciel reconnu.
        static readonly KeyValuePair<string, Regex>[] ReglesDescription =
        {
            R(Jeux, @"\b(video ?games?|computer games?|pc games?|mmorpg|online games?|browser games?|indie games?)\b(?! (engine|console|publisher|developer|company|studio|journalist|music|soundtrack|character|designer|magazine|website|award))|\b(first|third)-person shooter\b|\brole-playing (video )?game\b|\b(simulation|strategy|survival|racing|sports|fighting|puzzle|platform|sandbox|horror|adventure|action|battle royale|shooter) (video )?game\b|\bgame (launcher|client|platform|store)\b|\bdigital (video game )?distribution (platform|service)\b|\bexpansion pack\b|\b(video game|console) emulator\b|\bgaming (platform|client)\b"),
            R(Navigateurs, @"\b(web|internet) browser\b|\bbrowser based on (chromium|firefox|gecko)\b"),
            R(Communication, @"\binstant messag|\bmessaging (app|application|service|software|client|platform)\b|\bmessenger\b|\bvoip\b|\bvoice over ip\b|\bvideo ?conferenc|\bvideotelephony\b|\b(chat|irc) (client|application|software|app)\b|\b(e-?mail|mail) client\b|\bcollaboration (software|platform|tool)\b|\bteam chat\b|\bsoftphone\b"),
            R(Securite, @"\banti-?virus\b|\banti-?malware\b|\bmalware (removal|scanner|protection)\b|\bfirewall\b|\bvpn\b|\bvirtual private network\b|\bpassword manager\b|\bencryption (software|tool|program)\b|\bsecurity (software|suite|program)\b|\bcomputer security software\b|\bauthenticator\b"),
            R(Pilotes, @"\bdevice drivers?\b|\b(graphics|audio|printer|network) drivers?\b|\bfirmware\b|\brgb (lighting|control)\b|\bovercl?ocking\b|\bgraphics card (utility|software)\b|\bgaming (mouse|keyboard|headset|peripherals?)\b|\bhardware (utility|configuration)\b"),
            R(Composants, @"\bruntime (library|environment|system)\b|\b(software|application) framework\b|\bredistributable\b|\bsoftware library\b|\bapplication programming interface\b|\bgraphics api\b"),
            R(Developpement, @"\bintegrated development environment\b|\bide\b|\bsource[- ]code editor\b|\bcode editor\b|\btext editor\b|\bprogramming language\b|\bcompiler\b|\binterpreter\b|\bdebugger\b|\bversion control\b|\bgit (client|gui)\b|\bsoftware development kit\b|\bsdk\b|\bdatabase (management system|software|engine)\b|\bdbms\b|\bsql (client|editor)\b|\bgame engine\b|\bterminal emulator\b|\bssh client\b|\bcontaineri[sz]ation\b|\bdevops\b|\bapi (client|platform|testing)\b|\bpackage manager\b|\bdeveloper tools?\b|\bbuild (tool|system|automation)\b|\bdisassembler\b|\breverse engineering\b|\bhex editor\b|\bfile comparison\b|\bdiff (tool|utility)\b|\bpacket (analy[sz]er|sniffer)\b|\bnetwork protocol analy[sz]er\b|\bweb server\b|\bscripting language\b|\bcommand-line shell\b"),
            R(Bureautique, @"\boffice suite\b|\bword processor\b|\bspreadsheet\b|\bpresentation (program|software)\b|\bpdf\b|\bnote[- ]taking\b|\bdocument (viewer|editor|management|reader)\b|\be-?book (reader|management|software)\b|\breference management\b|\bmind[- ]mapping\b|\bdesktop publishing\b|\btypesetting\b|\btex distribution\b|\b(machine )?translation (software|service|tool)\b|\bgrammar checker\b|\bspell(ing)? checker\b|\bproductivity (software|app|application|tool)\b|\btask management\b|\bto-?do list\b|\bproject management\b|\baccounting software\b|\bpersonal finance\b|\bscanning software\b|\bcalendar (app|application|software)\b"),
            R(Multimedia, @"\bmedia player\b|\b(audio|music|video|multimedia|mp3) player\b|\bmedia (center|centre|server)\b|\bvideo (editing|editor|converter|transcoder|recording|capture)\b|\baudio (editor|editing|software|workstation|plug-?in)\b|\bsound (editor|recorder)\b|\bdigital audio (workstation|editor)\b|\b(raster|vector|bitmap) graphics (editor|software)\b|\bgraphics (editor|software|suite)\b|\bimage (editor|viewer|editing|organi[sz]er|processing)\b|\bphoto(graph)? (editor|editing|management|viewer|organi[sz]er)\b|\b3d (computer graphics|modell?ing|creation|animation|rendering|graphics)\b|\banimation software\b|\bdigital (painting|art) (software|program)\b|\bmusic (streaming|software|production|notation|player)\b|\b(screencast|screen ?recording|broadcasting|streaming) software\b|\blive streaming\b|\bcodec\b|\bcomputer-aided design\b|\bcad (software|program)\b|\bvirtual (audio )?mixer\b|\btag editor\b|\bcd ripper\b"),
            R(Utilitaires, @"\bfile archiver\b|\bfile manager\b|\buninstaller\b|\bdisk (cleaner|clean-?up|analy[sz]er|space|partition|imaging|utility|management)\b|\bpartition (editor|manager)\b|\bbackup (software|utility|tool|program)\b|\bscreenshot\b|\bremote (desktop|access|administration|control) (software|tool|application|program)\b|\bbittorrent\b|\bpeer-to-peer\b|\bdownload manager\b|\bfile (synchroni[sz]ation|hosting|sharing|transfer)\b|\bcloud storage\b|\bsystem (utility|utilities|monitor|monitoring|information|optimi[sz]er|tool)\b|\butility software\b|\butility\b|\bbenchmark\b|\bhardware monitor\b|\bclipboard manager\b|\b(application|program) launcher\b|\bvirtuali[sz]ation\b|\bvirtual machine\b|\bhypervisor\b|\boptical disc\b|\bdata recovery\b|\bdefragment\b|\bregistry cleaner\b|\bdata compression\b|\bdesktop (customi[sz]ation|enhancement|search)\b|\bwallpaper\b|\bautomation (software|tool)\b|\bfile search\b|\bsearch (tool|utility)\b|\bdisc (burning|authoring)\b|\bdisk image\b|\bbootable usb\b")
        };
        // Mots trop vagues seuls (« video », « music ») : comptés seulement si la description parle aussi d'un logiciel.
        static readonly Regex MultimediaVague = new Regex(@"\b(video|audio|music|photo|image|multimedia|media|sound|graphics|streaming)\b", O);
        static readonly Regex Logiciel = new Regex(@"\b(software|program|application|app|player|editor|tool|client|suite|platform|service|freeware|shareware)\b", O);

        public static string DepuisDescription(string desc)
        {
            if (string.IsNullOrEmpty(desc)) return null;
            if (Regex.IsMatch(desc, @"\b(film|television series|tv series|novel|album|song|musical group|episode|painting|sculpture|family name|given name|company|corporation|organization|river|village|mountain|species|genus|taxon)\b", O)
                && !Logiciel.IsMatch(desc)) return null;
            foreach (var r in ReglesDescription) if (r.Value.IsMatch(desc)) return r.Key;
            if (MultimediaVague.IsMatch(desc) && Logiciel.IsMatch(desc)) return Multimedia;
            return null;
        }

        // ---------- Auto-test (sans rien changer sur le PC) ----------
        public static void AutoTest(Action<bool, string> verifier, Action<string> info)
        {
            var exemples = new[]
            {
                new[] { "Counter-Strike 2", "Valve", "\"C:\\Program Files (x86)\\Steam\\steam.exe\" steam://uninstall/730", "Steam App 730", Jeux },
                new[] { "The Witcher 3: Wild Hunt", "GOG.com", "", "1207664663_is1", Jeux },
                new[] { "Steam", "Valve Corporation", "C:\\Program Files (x86)\\Steam\\uninstall.exe", "Steam", Jeux },
                new[] { "Google Chrome", "Google LLC", "", "Google Chrome", Navigateurs },
                new[] { "Mozilla Firefox (x64 fr)", "Mozilla", "", "Mozilla Firefox 133.0 (x64 fr)", Navigateurs },
                new[] { "Microsoft Edge WebView2 Runtime", "Microsoft Corporation", "", "Microsoft EdgeWebView", Composants },
                new[] { "Microsoft Visual C++ 2015-2022 Redistributable (x64) - 14.40.33810", "Microsoft Corporation", "", "{GUID}", Composants },
                new[] { "Java 8 Update 431 (64-bit)", "Oracle Corporation", "", "{GUID}", Composants },
                new[] { "Microsoft .NET SDK 8.0.400 (x64)", "Microsoft Corporation", "", "{GUID}", Developpement },
                new[] { "Python 3.12.4 (64-bit)", "Python Software Foundation", "", "{GUID}", Developpement },
                new[] { "NVIDIA Graphics Driver 566.36", "NVIDIA Corporation", "", "{GUID}", Pilotes },
                new[] { "Logitech G HUB", "Logitech", "", "Logitech G HUB", Pilotes },
                new[] { "Discord", "Discord Inc.", "", "Discord", Communication },
                new[] { "VLC media player", "VideoLAN", "", "VLC media player", Multimedia },
                new[] { "LibreOffice 24.8.0.3", "The Document Foundation", "", "{GUID}", Bureautique },
                new[] { "7-Zip 24.08 (x64)", "Igor Pavlov", "", "7-Zip", Utilitaires },
                new[] { "Bitdefender Total Security", "Bitdefender", "", "Bitdefender", Securite },
                new[] { "Microsoft Update Health Tools", "Microsoft Corporation", "", "{GUID}", Windows },
                new[] { "Zxqv Truc Inconnu", "Zxqv", "", "Zxqv", null }
            };
            var faux = new List<string>();
            foreach (var e in exemples)
            {
                var l = new LogicielInstalle { Nom = e[0], Editeur = e[1], Commande = e[2], CleNom = e[3] };
                string p;
                string t = Local(l, out p);
                if (t != e[4]) faux.Add(e[0] + " -> " + (t ?? "inconnu") + " (attendu : " + (e[4] ?? "inconnu") + ")");
            }
            verifier(faux.Count == 0, "Désinstaller : logiciels rangés par type (" + (exemples.Length - faux.Count) + " sur " + exemples.Length + (faux.Count > 0 ? " ; faux : " + string.Join(" ; ", faux.ToArray()) : "") + ")");
            var sansTexte = Liste.Where(ty => string.IsNullOrEmpty(ty.Phrase) || string.IsNullOrEmpty(ty.Glyphe)).Select(ty => ty.Nom).ToList();
            verifier(sansTexte.Count == 0 && Liste.Count == Liste.Select(ty => ty.Nom).Distinct().Count(), "Désinstaller : chaque type a une icône et une phrase");
            verifier(Envoyable(Requete("Jeu de " + Environment.UserName)) == null || Environment.UserName.Length < 3, "Désinstaller : un nom qui contient le nom d'utilisateur ne part pas sur internet");
            verifier(Envoyable(Requete("OneDrive Reporting Task-S-1-5-21-1004336348-1177238915-682003330-1001")) == null && Envoyable(Requete("Firefox Background Update 308046B0AF4A39CB")) == null && Envoyable(Requete("Hollow Knight")) != null,
                     "Démarrage : un identifiant (SID, numéro d'installation) ne part pas sur internet");

            // Page Démarrage : { noms sûrs (séparés par |), autres noms, éditeur, fichier, type attendu }.
            var demarrage = new[]
            {
                new[] { "Mise à jour de Google|GoogleUpdaterTaskSystem", "", "Google LLC", "C:\\Program Files (x86)\\Google\\GoogleUpdater\\updater.exe", MisesAJour },
                new[] { "Microsoft OneDrive|OneDrive Standalone Update Task-S-1-5-21-1-2-3-1001", "", "Microsoft Corporation", "C:\\Users\\x\\AppData\\Local\\Microsoft\\OneDrive\\OneDriveStandaloneUpdater.exe", MisesAJour },
                new[] { "Discord", "Update", "GitHub", "C:\\Users\\x\\AppData\\Local\\Discord\\Update.exe", Communication },
                new[] { "Steam", "Steam Client Bootstrapper|steam", "Valve Corporation", "C:\\Program Files (x86)\\Steam\\steam.exe", Jeux },
                new[] { "SecurityHealth", "Windows Security notification icon|SecurityHealthSystray", "Microsoft Corporation", "C:\\Windows\\system32\\SecurityHealthSystray.exe", Windows },
                new[] { "RtkAudUService", "Realtek HD Audio Universal Service|RtkAudUService64", "Realtek Semiconductor", "C:\\Windows\\System32\\RtkAudUService64.exe", Pilotes },
                new[] { "ShareX", "ShareX", "ShareX Team", "C:\\Program Files\\ShareX\\ShareX.exe", Utilitaires },
                new[] { "Claude|Claude", "Claude", "", "", Utilitaires },
                new[] { "WhatsApp|WhatsApp", "WhatsAppDesktop|WhatsApp|Whats App Desktop", "", "", Communication },
                new[] { "Spotify|Spotify", "SpotifyMusic|Spotify|Spotify Music", "", "", Multimedia },
                new[] { "Microsoft Edge Auto Launch 0F3C2BC85D1A3B3B4CDA5A6C5D3E4F1A|MicrosoftEdgeAutoLaunch_0F3C2BC85D1A3B3B4CDA5A6C5D3E4F1A", "Microsoft Edge", "Microsoft Corporation", "C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe", Navigateurs },
                new[] { "Zxqv Truc Inconnu", "", "Zxqv", "", null }
            };
            var fauxD = new List<string>();
            foreach (var e in demarrage)
            {
                string p;
                var surs = e[0].Split('|').ToList();
                var tousN = surs.Concat(e[1].Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                string t = LocalDemarrage(surs, tousN, e[2], e[3], e[3], out p);
                if (t != e[4]) fauxD.Add(surs[0] + " -> " + (t ?? "inconnu") + " (attendu : " + (e[4] ?? "inconnu") + ")");
            }
            verifier(fauxD.Count == 0, "Démarrage : programmes rangés par type (" + (demarrage.Length - fauxD.Count) + " sur " + demarrage.Length + (fauxD.Count > 0 ? " ; faux : " + string.Join(" ; ", fauxD.ToArray()) : "") + ")");
            // Wikidata (internet) : seulement noté, sans compter comme un échec de Tweakium si le site ne répond pas.
            foreach (var e in new[] { new[] { "Hollow Knight", Jeux }, new[] { "VLC media player", Multimedia }, new[] { "Mozilla Firefox", Navigateurs }, new[] { "7-Zip", Utilitaires },
                                      new[] { "Visual Studio Code", Developpement }, new[] { "Bitwarden", Securite }, new[] { "LibreOffice", Bureautique }, new[] { "Discord", Communication }, new[] { "Stardew Valley", Jeux } })
            {
                try
                {
                    string d;
                    string t = Chercher(e[0], out d);
                    info((t == e[1] ? "OK      " : "INFO    ") + "Wikidata « " + e[0] + " » -> " + (t.Length > 0 ? t : "rien") + " (« " + d + " »)" + (t == e[1] ? "" : ", attendu : " + e[1]));
                }
                catch (Exception x) { info("INFO    Wikidata « " + e[0] + " » : " + x.Message); }
            }
        }
    }
}
