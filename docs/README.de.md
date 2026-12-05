<p align="center">
  <img src="banner-de.png" alt="Tweakium" width="100%">
</p>

<p align="center">
  <a href="../README.md">English</a> · <a href="README.fr.md">Français</a> · <a href="README.es.md">Español</a> · <a href="README.pt.md">Português</a> · <b>Deutsch</b>
</p>

<p align="center">
  <a href="https://github.com/ireptorr/Tweakium/releases/latest"><img src="https://img.shields.io/github/v/release/ireptorr/Tweakium?label=version&display_name=tag&color=3b6cf0&cacheSeconds=1800" alt="Neueste Version"></a>
  <a href="https://github.com/ireptorr/Tweakium/releases"><img src="https://img.shields.io/github/downloads/ireptorr/Tweakium/total?label=downloads&color=2ea44f" alt="Downloads"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows&logoColor=white" alt="Windows 10 und 11">
  <img src="https://img.shields.io/badge/sprachen-DE%20%7C%20EN%20%7C%20FR%20%7C%20ES%20%7C%20PT-6a4fd8" alt="5 Sprachen">
  <img src="https://img.shields.io/badge/installation-keine%2C%20eine%20.exe-8957e5" alt="Keine Installation">
  <a href="../LICENSE"><img src="https://img.shields.io/badge/lizenz-MIT-f0883e" alt="MIT-Lizenz"></a>
</p>

<h3 align="center">Die besten Windows-Einstellungen in einer App, in einfachen Worten erklärt.<br>Jeder Schalter zeigt deinen PC, wie er wirklich ist, und jede Änderung lässt sich mit einem Klick rückgängig machen.</h3>

<p align="center">
  <a href="https://github.com/ireptorr/Tweakium/releases/latest/download/Tweakium.exe"><img src="https://img.shields.io/badge/Herunterladen-Tweakium.exe-2ea44f?style=for-the-badge&logo=windows&logoColor=white" alt="Tweakium.exe herunterladen"></a>
</p>

**Tweakium** vereint die besten Einstellungen der bekanntesten Windows-Tweaker in einer schnellen App: Spiele, Leistung, Datenschutz, Oberfläche, Datei-Explorer, Dienste, Kontextmenü, Nvidia, Netzwerkadapter, Browser, Treiber, Software, Diagnose und eine saubere Neuinstallation von Windows. Jede Einstellung sagt, was sie tut und was du verlierst, damit Einsteiger wie Profis immer wissen, was sie einschalten.

## ⬇️ Herunterladen

1. Lade **[Tweakium.exe](https://github.com/ireptorr/Tweakium/releases/latest/download/Tweakium.exe)** herunter: eine einzige Datei, keine Installation.
2. Doppelklicke darauf und bestätige die Administrator-Abfrage.

Das war's. Beim ersten Start fügt sich Tweakium ins Startmenü ein und öffnet sich in der Sprache deines Windows (Deutsch, Englisch, Französisch, Spanisch oder Portugiesisch). Sprache und Design lassen sich jederzeit unten im Menü ändern.

🔄 **Tweakium hält sich selbst aktuell.** Erscheint eine neue Version, bietet ein Banner (und eine Windows-Benachrichtigung) die Installation an. Tweakium ersetzt sich selbst und startet von allein neu, und alles, was du eingestellt hast, bleibt erhalten.

> [!TIP]
> **Erst mal alles ansehen, ohne etwas zu ändern?** Starte `Tweakium.exe -Simulation`. Du kannst alles anklicken: Auf deinem PC wird nichts geschrieben.

> [!NOTE]
> **„Der Computer wurde durch Windows geschützt“?** Die .exe ist noch nicht signiert, daher kann SmartScreen diese Warnung anfangs zeigen. Klicke auf *Weitere Informationen* und dann auf *Trotzdem ausführen*. Der komplette Quellcode liegt hier, und du kannst [die .exe selbst erstellen](#-die-exe-selbst-erstellen).

<p align="center">
  <img src="screenshots/de/home-black.png" alt="Startseite von Tweakium" width="100%">
</p>

## 🎉 Neu in Tweakium 1.0

Die erste stabile Version, nach zwei Betas.

- 🪟 **Welches Windows soll ich nehmen?** Eine klare Tabelle nach Einsatz und nach ISO, mit Windows 11 IoT Enterprise LTSC 2024 als Empfehlung für einen schlanken und ruhigen PC, und ein ehrliches Wort dazu, was es bei den FPS bringt.
- ⚡ **Die Windows-ISO wird direkt in Tweakium heruntergeladen**, ohne Browser: Windows 11 und 10 direkt von Microsoft, die LTSC-Editionen aus geprüften Kopien von mehreren Servern gleichzeitig, jede Datei mit dem SHA-256 von Microsoft abgeglichen.
- 🔔 **Windows-Benachrichtigungen**, wenn eine lange Aufgabe fertig ist, eine neue Version erscheint oder Windows eine deiner Einstellungen zurücksetzt. Tweakium kann außerdem im Hintergrund neben der Uhr weiterarbeiten.
- 🔄 **Updates wie bei einer normalen App**: ein Klick, Tweakium ersetzt sich selbst und ist ein paar Sekunden später wieder da.
- 🎯 **Jede Einstellung mit unabhängigen Messungen geprüft**: Alles mit einem echten Nachteil ist orange und steht nicht in den Gaming-Profilen, und nichts, was Alt+Tab, Discord oder Overlays stört, wird Spielern empfohlen.
- 🪜 **Die Schritte der Neuinstallation greifen ineinander**: Klappt ein Schritt, gleitet die Seite zum nächsten.
- 🎨 **Ein ruhigerer Look**: eine Farbe pro Seite, die echten Logos der Programme, klarere Details.

<!-- update-1.0 -->

### 📦 Aktualisiert am 5. Dezember 2026

Die `Tweakium.exe` von Version 1.0 wurde durch einen neuen Build ersetzt, der Folgendes hinzufügt:

- 🧹 **Eine neue Seite Bereinigung** (*System*, ganz oben): Sie liest die Regeln von Winapp2 und FluentCleaner und zeigt nur die Apps, die auf deinem PC gefunden werden, mit der Größe, bevor etwas gelöscht wird. Jede Zeile sagt, was wegkommt, was danach passiert und wie riskant es ist. Nichts Oranges oder Rotes ist vorab angehakt, und Passwörter, Cookies, Verlauf und Tabs der Browser werden nie angefasst. Die Kachel *PC bereinigen* auf der Startseite nutzt jetzt die risikofreie Auswahl, zeigt zuerst die Größe und bleibt nicht mehr hängen.
- ✨ **Visuelle Effekte, ein Schalter pro Kästchen**: Die Seite *Interface* bekommt eine Kategorie *Visuelle Effekte* mit den 17 Kästchen der Leistungsoptionen von Windows, jedes mit eigenem Schalter, sofort übernommen, ohne Abmelden. *Alles abschalten* macht dasselbe wie „Für optimale Leistung anpassen“ von Windows, behält aber Schriftglättung und Miniaturansichten.
- 🗑️ **Deinstallation bis zum echten Ende**: Tweakium verfolgt das Deinstallationsprogramm auch dann, wenn es sich neu startet oder an Steam oder Epic Games übergibt, und sucht danach selbst nach Resten, jetzt auch nach Dateitypen, Links, Rechtsklick-Einträgen und Explorer-Erweiterungen.
- 🚀 **Tweakium mit Windows starten**, versteckt neben der Uhr und bereit, dich zu benachrichtigen. Standardmäßig aus, unter *Über › Benachrichtigungen*.
- 🖼️ **Keine schwarzen Quadrate mehr** auf den Desktopsymbolen, wenn die Verknüpfungspfeile entfernt werden: Tweakium nutzt ein wirklich transparentes Symbol und repariert PCs, auf denen die alte Einstellung sie hinterlassen hat.
- 💬 **Ein klareres Menü**: Der Tooltip jeder Zeile sagt, was ihre Zahl zählt, Browser zeigen ihre echten Logos, und Suchfelder haben eine Schaltfläche zum Leeren.

Die Versionsnummer bleibt 1.0, deshalb bietet das Update in der App diesen Build nicht an: Wenn du Tweakium 1.0 schon früher heruntergeladen hast, [lade es erneut herunter](https://github.com/ireptorr/Tweakium/releases/latest/download/Tweakium.exe) und ersetze die alte Datei. Deine Einstellungen bleiben erhalten.

<!-- /update-1.0 -->

## ✨ Highlights

- 🔘 **Ein Schalter pro Einstellung**, der den echten Zustand deines PCs zeigt, auch was Windows oder ein anderes Tool schon erledigt hat. Einschalten, und es ist sofort erledigt; ausschalten, und es ist rückgängig gemacht. Eine Meldung unten bestätigt jede Änderung, mit einer Schaltfläche zum Rückgängigmachen.
- 🟢 **Das Risiko in Klartext**: *Risikolos*, *Vorsicht*, *Riskant*. Orange und rote Einstellungen werden nie ohne Nachfrage eingeschaltet.
- 🚀 **Meinen PC optimieren**: Sag Tweakium, wofür dein PC da ist (Spielen, Streamen, Arbeiten oder so leicht wie möglich). Du siehst zuerst die Liste, dann wendet es das passende Profil an.
- 📖 **Für Einsteiger gemacht**: ein kurzer Satz unter jeder Einstellung und die ganze Erklärung (für wen, was du verlierst) unter *Details*. Jede Abkürzung wird erklärt.
- 🧩 **Alle Tweaker vereint, eine Zeile pro Sache**: Eine Einstellung aus mehreren Tools erscheint nur einmal, überall mit demselben Zustand.
- 🤖 **Copilot, Recall und Windows-KI** in einem eigenen Bereich, dazu App-Pakete zum Entfernen auf einen Schlag: alte Microsoft-Apps, vorinstallierte Spiele, gesponserte Apps, Hersteller-Tools.
- 🩺 **Diagnose**: warum dein PC hängt oder abstürzt (Windows-Protokolle, Bluescreens, Hardwarefehler), Zustand der Laufwerke, Grafikkarten-Temperaturen, Speichertest, was deine Hardware ausbremst, und die Bilder pro Sekunde in deinen Spielen vor und nach deinen Einstellungen.
- 🔁 **Überwachte Einstellungen**: Wenn ein Windows-Update etwas zurückstellt, meldet Tweakium es und stellt es mit einem Klick wieder her.
- 💿 **Windows stressfrei neu installieren**: Sicherung, ISO auswählen und herunterladen, USB-Stick mit allen Optionen von Rufus, und sogar **dein Profil und Tweakium in der ISO**, damit dein neues Windows ab dem ersten Start eingestellt ist.
- 📊 **Echte Fortschrittsbalken** überall: Prozent, Größe, Geschwindigkeit und Restzeit.
- ⚡ **Schnelle native Oberfläche** (C# und WPF): Seiten öffnen sich sofort, und nie erscheint ein PowerShell-Fenster.
- 🌓 **4 Designs** (System, Schwarz, Weiß, Nachtblau) und **5 Sprachen**, sofort umschaltbar.
- ♿ **Mit der Tastatur bedienbar**: immer sichtbarer Fokus, beschriftete Schaltflächen, WCAG-Kontraste in allen Designs.

## 🖼️ Screenshots

<table>
  <tr>
    <td width="50%"><img src="screenshots/de/gaming.png" alt="Spiel und Leistung"><br><sub>🎮 <b>Spiel und Leistung</b>: ein Schalter pro Einstellung und alle risikolosen Einstellungen der Seite mit einem Klick.</sub></td>
    <td width="50%"><img src="screenshots/de/optimize-my-pc.png" alt="Meinen PC optimieren"><br><sub>🚀 <b>Meinen PC optimieren</b>: Wähle, wofür dein PC da ist, Tweakium macht den Rest.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="screenshots/de/cleanup.png" alt="Bereinigung"><br><sub>🧹 <b>Bereinigung</b>: Caches, Protokolle und temporäre Dateien der Apps auf deinem PC, mit Größe und Risiko jeder Zeile.</sub></td>
    <td width="50%"><img src="screenshots/de/reinstall.png" alt="Windows neu installieren"><br><sub>💿 <b>Neuinstallation</b>: herunterladen, sichern, deine ISO und den USB-Stick erstellen, Schritt für Schritt.</sub></td>
  </tr>
</table>

<details>
<summary>📸 <b>Weitere Screenshots</b> (10)</summary>

<table>
  <tr>
    <td width="50%"><img src="screenshots/de/visual-effects.png" alt="Visuelle Effekte"><br><sub>✨ <b>Visuelle Effekte</b>: die 17 Kästchen der Leistungsoptionen von Windows, jedes mit eigenem Schalter, sofort übernommen.</sub></td>
    <td width="50%"><img src="screenshots/de/which-windows.png" alt="Welche Windows-Version wählen"><br><sub>🪟 <b>Welche Version wählen</b>: alle Editionen nebeneinander, nach Einsatz.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="screenshots/de/install.png" alt="Software installieren"><br><sub>📦 <b>Installieren</b>: Hunderte Apps mit ihren echten Logos, per winget installiert.</sub></td>
    <td width="50%"><img src="screenshots/de/file-explorer.png" alt="Einstellungen des Datei-Explorers"><br><sub>📁 <b>Datei-Explorer</b>: alles dazu auf einer Seite.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="screenshots/de/diagnostics.png" alt="Diagnose"><br><sub>🩺 <b>Diagnose</b>: Hänger, Abstürze, Laufwerke und Temperaturen, verständlich erklärt.</sub></td>
    <td width="50%"><img src="screenshots/de/browsers.png" alt="Browser-Einstellungen"><br><sub>🌐 <b>Browser</b>: Chrome, Brave, Firefox und Edge schlanker über ihre offiziellen Richtlinien.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="screenshots/de/uninstall.png" alt="Software deinstallieren"><br><sub>🗑️ <b>Deinstallieren</b>: der offizielle Deinstaller, danach alles, was er zurücklässt.</sub></td>
    <td width="50%"><img src="screenshots/de/startup.png" alt="Autostart-Programme"><br><sub>▶️ <b>Autostart</b>: ein Urteil in einer Zeile unter den Programmen, die Tweakium kennt.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="screenshots/de/update.png" alt="Eine neue Version ist verfügbar"><br><sub>🔄 <b>Updates</b>: Eine neue Version installiert sich mit einem Klick.</sub></td>
    <td width="50%"><img src="screenshots/de/home-white.png" alt="Design Weiß"><br><sub>🌓 <b>Design Weiß</b>: oder Schwarz, Nachtblau oder wie Windows.</sub></td>
  </tr>
</table>

</details>

## 🧰 Was drin ist

| | |
|---|---|
| 🎮 **Leistung** | Spiel und Leistung, Grafik, Energie und Start, Maus, Latenz, Spielmodus, GPU-Einstellungen. |
| 🟩 **Nvidia** | Die komplette Nvidia-Systemsteuerung (3D-Einstellungen, G-SYNC, Bildschirme, Farben, Skalierung, RTX Video) und ein eingebauter Profile Inspector, direkt über den Treiber, ohne weitere Installation. |
| 🔌 **Netzwerkadapter** | Die versteckten Einstellungen deiner Karte (Energiesparen, Flusssteuerung, Puffer, Interrupt-Moderation, Nagle), nur was dein Treiber anbietet, mit einem Tipp zu jeder. |
| 🔒 **Datenschutz** | Telemetrie, Werbung, Tracking, Copilot und Recall, Vorschläge, Verlauf, DNS, Firewall-Sperrlisten. |
| 🌐 **Browser** | Chrome, Brave, Firefox und Edge schlanker über ihre **offiziellen Richtlinien**: keine Hintergrundprozesse, keine Telemetrie, keine Werbung, kein Schnickschnack. |
| 🎨 **Darstellung** | Taskleiste, Startmenü, die **visuellen Effekte** von Windows mit einem Schalter pro Kästchen, eine Seite **Datei-Explorer**, die alles bündelt, und eine Vorschau des echten Kontextmenüs, um zu entfernen, was du nicht willst. |
| ⚙️ **System** | Eine Seite **Bereinigung** (Caches, Protokolle und temporäre Dateien der Apps auf deinem PC; jede Zeile sagt, was gelöscht wird und ob es riskant ist), Windows-Apps, Dienste nach Risiko gruppiert (Tweakium fragt, was du nutzt, bevor es etwas abschaltet), Updates, Sicherheit, Tools und einmalige Reparaturen. |
| 🩺 **Diagnose** | Hänger und Abstürze, Zustand der Laufwerke, Temperaturen, Speichertest, Hardware-Tipps sowie Messungen von FPS, Startzeit und Latenz. |
| 📦 **Software** | Hunderte Apps mit winget installieren, sauber samt Resten deinstallieren, den Autostart aufräumen und nur die nützlichen Treiber holen. |
| 💿 **Windows neu installieren** | Welche Version wählen, die ISO direkt in der App, die Sicherung, deine eigene ISO mit deiner Sprache und deinem Profil, der USB-Stick, und danach alles wieder einrichten. |
| 🔔 **Tweakium** | Updates mit einem Klick, Windows-Benachrichtigungen, Hintergrundmodus neben der Uhr, Start mit Windows und die Nennung jeder Quelle. |

## 🛡️ Gebaut, um nichts kaputtzumachen

- ↩️ Bevor Tweakium etwas schreibt, speichert es den alten Wert: Einen Schalter auszuschalten stellt genau den vorherigen Zustand wieder her, und **Alles rückgängig machen** auf der Startseite nimmt alle Änderungen zurück. Alles, was als *Bereits erledigt* markiert ist, kann zum Windows-Standard zurück.
- 🛟 Vor deiner ersten Änderung der Sitzung wird ein Windows-Wiederherstellungspunkt erstellt.
- 🔍 Deine Hardware wird erkannt: Was deinen PC nicht betrifft, wird ausgeblendet, und Einstellungen, die ihm schaden würden, werden nicht angeboten (Laptops eingeschlossen).
- ✅ Programme werden nur von der **offiziellen Website** ihres Herstellers geladen, und Signaturen oder SHA-256 werden geprüft (Rufus, PresentMon, Treiber, Windows-ISOs, Updates von Tweakium).
- 🚫 Keine Raubkopie-Aktivierung von Windows enthalten.

## 📂 Wo liegen meine Daten?

Tweakium läuft komplett aus seiner .exe und schreibt nur nach:

- `C:\ProgramData\Tweakium`: den Zustand vor deinen Einstellungen (zum Rückgängigmachen), deine Profile, Design, Sprache und Benachrichtigungswahl, das Protokoll `dernier-lancement.txt`, die auf deinen Wunsch geladenen offiziellen Tools und die Sicherungen vor einer Deinstallation;
- `C:\Program Files\Tweakium\WebView2`: die Bibliotheken des eingebauten Webfensters, dorthin kopiert, wenn sich zum ersten Mal die Seite eines Datei-Hosters öffnet;
- `%TEMP%`: temporäre Dateien (zum Beispiel eine ISO, die gerade erstellt wird), danach gelöscht.

## 🔨 Die .exe selbst erstellen

Alles nutzt den C#-Compiler, der schon in Windows steckt (.NET Framework 4), ohne Download:

1. Klone oder lade dieses Repository herunter.
2. Doppelklicke auf `build\Build-Exe.cmd`.

`Tweakium.exe` erscheint im Hauptordner des Repositorys. Die Oberfläche liegt in `app\` (C# und WPF); die Engine (`engine\Tweakium.ps1`), die Kataloge (`engine\catalogue\`), die Ultimate-Skripte (`engine\Ultimate\`) und die Übersetzungen (`languages\`) stecken in der .exe und laufen im Arbeitsspeicher mit der PowerShell von Windows. GitHub Actions baut und testet jede Änderung.

## ⚠️ Hinweis

Tweakium ändert tiefe Windows-Einstellungen. Lies die Beschreibung orangefarbener und roter Einstellungen, bevor du sie einschaltest. Die Software wird ohne Gewähr bereitgestellt (siehe [Lizenz](../LICENSE)).

## 🙏 Mitwirkende

Ohne diese Projekte gäbe es Tweakium nicht. Danke an ihre Autoren!

- **[WinUtil](https://github.com/ChrisTitusTech/winutil)** von Chris Titus Tech, MIT-Lizenz.
- **[Ultimate](https://github.com/FR33THYFR33THY/Ultimate)** von FR33THY, MIT-Lizenz. Seine Einstellungen wurden zu Schaltern und Tools-Schaltflächen; drei Skripte sind für bestimmte Spiele weiter enthalten.
- **Paket „OPTI W11“** von [CAPET](https://www.youtube.com/user/capetlevrai): Einstellungen übernommen und neu geschrieben.
- **[ThisIsWin11](https://github.com/builtbybel/ThisIsWin11)** von Builtbybel, MIT-Lizenz: Alle Einstellungen, Plugins und Skripte sind in Tweakium neu geschrieben.
- **[WindowsSpyBlocker](https://github.com/crazy-max/WindowsSpyBlocker)** von CrazyMax, MIT-Lizenz: seine Sperrlisten (Firewall und hosts-Datei).
- **[Win11Debloat](https://github.com/Raphire/Win11Debloat)** von Raphire, MIT-Lizenz: Einstellungen, App-Listen und Telemetrie-Aufgaben sind in Tweakium neu geschrieben, die Vorlage für das leere Startmenü wird unverändert genutzt.
- **[Winaero Tweaker](https://winaero.com/winaero-tweaker/)** von Sergey Tkachenko: Nur die Ideen wurden übernommen und neu geschrieben. Keine Datei von Winaero ist enthalten.
- **[GamingPCSetup](https://github.com/djdallmann/GamingPCSetup)** von djdallmann: die unabhängigen Messungen hinter den Tipps der Seite Netzwerkadapter und mehreren Einstellungen (Ton bei Anrufen, SSD-TRIM, NetBIOS, Shader-Caches, Leerlaufaufgaben). Keine Datei übernommen.
- Die Dokumentation von **Microsoft** und **Intel** zu Netzwerkadaptern: Tipps für die Seite Netzwerkadapter neu geschrieben.
- **[NVAPI](https://github.com/NVIDIA/nvapi)** von Nvidia, MIT-Lizenz: die offizielle Liste der Treibereinstellungen.
- **[Nvidia Profile Inspector](https://github.com/Orbmu2k/nvidiaProfileInspector)** von Orbmu2k, MIT-Lizenz: Namen und Werte versteckter Einstellungen und das `.nip`-Format. Seine .exe ist weder enthalten noch wird sie gestartet.
- **[RTX Video Tuner](https://github.com/marcmy/RTX-Video-Tuner)** von marcmy, MIT-Lizenz: wo der Treiber die RTX-Video-Einstellungen speichert.
- **[Rufus](https://github.com/pbatard/rufus)** und **[Fido](https://github.com/pbatard/Fido)** von Pete Batard, GPLv3: aus ihren offiziellen Repositorys genutzt, nicht enthalten.
- **[massgrave.dev](https://massgrave.dev/)**: die Liste der offiziellen Microsoft-ISOs (nur Downloads, kein Aktivierungsskript).
- **[Internet Archive](https://archive.org/)**: öffentliche Kopien von Windows-ISOs, nur genutzt, wenn ihre Prüfsumme die von Microsoft ist.
- **[WebView2](https://www.nuget.org/packages/Microsoft.Web.WebView2)** von Microsoft, BSD-Lizenz: das eingebaute Fenster, in dem sich die Seite eines Datei-Hosters öffnet.
- **[Winapp2](https://github.com/MoscaDotTo/Winapp2)**, Lizenz CC BY-SA 4.0: `Winapp2.ini`, die Liste der Caches, Protokolle und temporären Dateien tausender Apps, unverändert für die Seite Bereinigung enthalten (nur ihre sicheren Regeln werden gezeigt).
- **[FluentCleaner](https://github.com/builtbybel/FluentCleaner)** von Builtbybel, MIT-Lizenz: die Idee der Seite Bereinigung und ihre Regeln der Windows-Datenträgerbereinigung (`Winsys.ini`, `Winsys2.ini`), unverändert enthalten. Die Bereinigung selbst ist in Tweakium neu geschrieben; die .exe von FluentCleaner wird weder mitgeliefert noch gestartet.
- **[PresentMon](https://github.com/GameTechDev/PresentMon)** von Intel, MIT-Lizenz: Messung der Bilder pro Sekunde, aus dem offiziellen Repository geladen, nicht enthalten.
- **[Disable Passkeys](https://chromewebstore.google.com/detail/oapdndjfcfdeimbeemphceonhagcnlml)** von TheConfax, MIT-Lizenz: Erweiterung aus den offiziellen Browser-Stores, nur wenn du die Einstellung einschaltest, die Passkeys blockiert.

Details und Lizenztexte stehen in [`THIRD-PARTY-LICENSES.txt`](../THIRD-PARTY-LICENSES.txt) und auf der Seite **Mitwirkende** der App.

## 📄 Lizenz

[MIT](../LICENSE) © 2026 ireptorr
