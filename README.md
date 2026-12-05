<p align="center">
  <img src="docs/banner.png" alt="Tweakium" width="100%">
</p>

<p align="center">
  <b>English</b> · <a href="docs/README.fr.md">Français</a> · <a href="docs/README.es.md">Español</a> · <a href="docs/README.pt.md">Português</a> · <a href="docs/README.de.md">Deutsch</a>
</p>

<p align="center">
  <a href="https://github.com/ireptorr/Tweakium/releases/latest"><img src="https://img.shields.io/github/v/release/ireptorr/Tweakium?label=version&display_name=tag&color=3b6cf0&cacheSeconds=1800" alt="Latest version"></a>
  <a href="https://github.com/ireptorr/Tweakium/releases"><img src="https://img.shields.io/github/downloads/ireptorr/Tweakium/total?label=downloads&color=2ea44f" alt="Downloads"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows&logoColor=white" alt="Windows 10 and 11">
  <img src="https://img.shields.io/badge/languages-EN%20%7C%20FR%20%7C%20ES%20%7C%20PT%20%7C%20DE-6a4fd8" alt="5 languages">
  <img src="https://img.shields.io/badge/install-none%2C%20one%20.exe-8957e5" alt="Nothing to install">
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-f0883e" alt="MIT license"></a>
</p>

<h3 align="center">All the best Windows tweaks in one app, explained in plain words.<br>Every switch shows your PC as it really is, and every change undoes in one click.</h3>

<p align="center">
  <a href="https://github.com/ireptorr/Tweakium/releases/latest/download/Tweakium.exe"><img src="https://img.shields.io/badge/Download-Tweakium.exe-2ea44f?style=for-the-badge&logo=windows&logoColor=white" alt="Download Tweakium.exe"></a>
</p>

**Tweakium** gathers the best settings of the most popular Windows tweakers in a single fast app: gaming, performance, privacy, interface, File Explorer, services, right-click menu, Nvidia, network adapter, browsers, drivers, software, diagnostics, and a clean Windows reinstall. Each setting says what it does and what you lose, so beginners and experts can both use it with confidence.

## ⬇️ Download

1. Download **[Tweakium.exe](https://github.com/ireptorr/Tweakium/releases/latest/download/Tweakium.exe)**: one file, nothing to install.
2. Double-click it and accept the administrator prompt.

That's it. On first launch, Tweakium adds itself to the Start menu and opens in your Windows language (English, French, Spanish, Portuguese or German). You can change the language and the theme at any time at the bottom of the menu.

🔄 **Tweakium keeps itself up to date.** When a new version comes out, a banner (and a Windows notification) offers to install it. Tweakium replaces itself and restarts on its own, and everything you did is kept.

> [!TIP]
> **Want to look around without changing anything?** Run `Tweakium.exe -Simulation`. You can click everything: nothing is written to your PC.

> [!NOTE]
> **"Windows protected your PC"?** The .exe isn't code-signed yet, so SmartScreen may show this warning at first. Click *More info*, then *Run anyway*. All the source code is here, and you can [build the .exe yourself](#-build-the-exe).

<p align="center">
  <img src="docs/screenshots/en/home-black.png" alt="Tweakium home screen" width="100%">
</p>

## 🎉 New in Tweakium 1.0

The first stable version, after two betas.

- 🪟 **Which Windows should I pick?** A clear table by use and by ISO, with Windows 11 IoT Enterprise LTSC 2024 recommended for a light and quiet PC, and an honest word on what it changes for FPS.
- ⚡ **The Windows ISO downloads inside Tweakium**, without opening a browser: Windows 11 and 10 straight from Microsoft, the LTSC editions from verified copies on several servers at once, each file checked against Microsoft's SHA-256.
- 🔔 **Windows notifications** when a long task is done, when a new version comes out, or when Windows undoes one of your settings. Tweakium can also keep working in the background, next to the clock.
- 🔄 **Updates like a normal app**: one click, Tweakium replaces itself and comes back a few seconds later.
- 🎯 **Every setting checked against independent measurements**: anything with a real downside is orange and left out of the gaming profiles, and nothing that breaks Alt+Tab, Discord or game overlays is ever advised to gamers.
- 🪜 **Reinstall steps that follow each other**: when a step succeeds, the page slides to the next one.
- 🎨 **A calmer look**: one colour per page, real software logos, clearer details.

<!-- update-1.0 -->

### 📦 Updated on December 5, 2026

The `Tweakium.exe` of version 1.0 was replaced with a new build that adds:

- 🧹 **A new Cleanup page** (*System*, first entry): it reads the Winapp2 and FluentCleaner rules and only shows the apps found on your PC, with the size before anything is deleted. Every line says what goes, what happens afterwards and how risky it is. Nothing orange or red is checked by default, and browser passwords, cookies, history and tabs are never touched. The *Clean up the PC* tile on the home screen now runs the risk-free selection, shows the size first and no longer gets stuck.
- ✨ **Visual effects, one switch per box**: the *Interface* page gets a *Visual effects* category with the 17 boxes of Windows' Performance Options, each with its own switch, applied right away without signing out. *Turn all off* does what Windows' "Adjust for best performance" does, but keeps font smoothing and thumbnails.
- 🗑️ **Uninstall that waits for the real end**: Tweakium follows the uninstaller even when it relaunches itself or hands over to Steam or Epic Games, then looks for leftovers on its own, now including file types, links, right-click entries and File Explorer extensions.
- 🚀 **Start Tweakium with Windows**, hidden next to the clock and ready to notify you. Off by default, in *About › Notifications*.
- 🖼️ **No more black squares** on desktop icons when the shortcut arrows are removed: Tweakium uses a truly transparent icon, and repairs PCs where the old setting left them.
- 💬 **A clearer menu**: each line's tooltip says what its number counts, browsers show their real logos, and search boxes get a clear button.

The version number is still 1.0, so the in-app update doesn't offer this build: if you downloaded Tweakium 1.0 earlier, [download it again](https://github.com/ireptorr/Tweakium/releases/latest/download/Tweakium.exe) and put it in place of the old file. Your settings are kept.

<!-- /update-1.0 -->

## ✨ Highlights

- 🔘 **One switch per setting**, showing the real state of your PC, even what Windows or another tool already did. Turn it on, it's done right away; turn it off, it's undone. A message at the bottom confirms each change, with a button to undo it.
- 🟢 **Risk written in plain words**: *Risk-free*, *Caution*, *Risky*. Orange and red settings are never turned on without asking you first.
- 🚀 **Optimize my PC**: tell Tweakium what your PC is for (gaming, streaming, work, or as light as possible). You see the list first, then it applies the matching profile.
- 📖 **Made for beginners**: one short sentence under each setting, and the full story (who it's for, what you lose) in *Details*. Every acronym is explained.
- 🧩 **Every tweaker in one place, one line per thing**: a setting found in several tools appears only once, with the same state everywhere.
- 🤖 **Copilot, Recall and Windows AI** in their own section, plus bundles of apps to remove in one go: old Microsoft apps, preinstalled games, sponsored apps, manufacturer utilities.
- 🩺 **Diagnostics**: why your PC freezes or crashes (Windows logs, blue screens, hardware errors), disk health, GPU temperatures, memory test, what holds your hardware back, and frames per second in your games before and after your tweaks.
- 🔁 **Watched settings**: when a Windows update puts something back, Tweakium tells you and redoes it in one click.
- 💿 **Reinstall Windows the easy way**: back up, pick and download the ISO, create the USB stick with all of Rufus' options, and even **put your profile and Tweakium inside the ISO** so your new Windows is tweaked from the first start.
- 📊 **Real progress bars** everywhere: percentage, size, speed and time left.
- ⚡ **Fast native interface** (C# and WPF): pages open instantly, and no PowerShell window ever pops up.
- 🌓 **4 themes** (System, Black, White, Midnight blue) and **5 languages**, switched instantly.
- ♿ **Keyboard accessible**: visible focus, labelled buttons, WCAG contrast in every theme.

## 🖼️ Screenshots

<table>
  <tr>
    <td width="50%"><img src="docs/screenshots/en/gaming.png" alt="Gaming and performance"><br><sub>🎮 <b>Gaming and performance</b>: a switch per setting, and every risk-free setting of the page in one click.</sub></td>
    <td width="50%"><img src="docs/screenshots/en/optimize-my-pc.png" alt="Optimize my PC"><br><sub>🚀 <b>Optimize my PC</b>: pick what your PC is for, Tweakium does the rest.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/screenshots/en/cleanup.png" alt="Cleanup"><br><sub>🧹 <b>Cleanup</b>: caches, logs and temporary files of the apps on your PC, with the size and the risk of each line.</sub></td>
    <td width="50%"><img src="docs/screenshots/en/reinstall.png" alt="Reinstall Windows"><br><sub>💿 <b>Reinstall</b>: download, back up, build your ISO and the USB stick, step by step.</sub></td>
  </tr>
</table>

<details>
<summary>📸 <b>More screenshots</b> (10)</summary>

<table>
  <tr>
    <td width="50%"><img src="docs/screenshots/en/visual-effects.png" alt="Visual effects"><br><sub>✨ <b>Visual effects</b>: the 17 boxes of Windows' Performance Options, one switch each, applied right away.</sub></td>
    <td width="50%"><img src="docs/screenshots/en/which-windows.png" alt="Which version of Windows to pick"><br><sub>🪟 <b>Which Windows to pick</b>: every edition side by side, by use.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/screenshots/en/install.png" alt="Install software"><br><sub>📦 <b>Install</b>: hundreds of apps with their real logos, installed with winget.</sub></td>
    <td width="50%"><img src="docs/screenshots/en/file-explorer.png" alt="File Explorer settings"><br><sub>📁 <b>File Explorer</b>: everything about it on one page.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/screenshots/en/diagnostics.png" alt="Diagnostics"><br><sub>🩺 <b>Diagnostics</b>: freezes, crashes, disks and temperatures, explained.</sub></td>
    <td width="50%"><img src="docs/screenshots/en/browsers.png" alt="Browser settings"><br><sub>🌐 <b>Browsers</b>: Chrome, Brave, Firefox and Edge made lighter through their official policies.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/screenshots/en/uninstall.png" alt="Uninstall software"><br><sub>🗑️ <b>Uninstall</b>: the official uninstaller, then everything it leaves behind.</sub></td>
    <td width="50%"><img src="docs/screenshots/en/startup.png" alt="Startup programs"><br><sub>▶️ <b>Startup</b>: a one-line verdict under the programs Tweakium knows.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/screenshots/en/update.png" alt="A new version is available"><br><sub>🔄 <b>Updates</b>: a new version installs itself in one click.</sub></td>
    <td width="50%"><img src="docs/screenshots/en/home-white.png" alt="White theme"><br><sub>🌓 <b>White theme</b>: or Black, Midnight blue, or follow Windows.</sub></td>
  </tr>
</table>

</details>

## 🧰 What's inside

| | |
|---|---|
| 🎮 **Performance** | Gaming and performance, graphics, power plan and startup, mouse, latency, Game Mode, GPU settings. |
| 🟩 **Nvidia** | The whole Nvidia Control Panel (3D settings, G-SYNC, displays, colours, scaling, RTX Video) and a built-in Profile Inspector, straight to the driver, nothing else to install. |
| 🔌 **Network adapter** | Your card's hidden settings (power saving, flow control, buffers, interrupt moderation, Nagle), only what your driver offers, with advice for each. |
| 🔒 **Privacy** | Telemetry, ads, tracking, Copilot and Recall, suggestions, history, DNS, firewall block lists. |
| 🌐 **Browsers** | Chrome, Brave, Firefox and Edge made lighter through their **official policies**: no background apps, telemetry, ads or gimmicks. |
| 🎨 **Appearance** | Taskbar, Start menu, Windows' **visual effects** (one switch per box), a **File Explorer** page with everything about it, and a live preview of the real right-click menu to remove what you don't want. |
| ⚙️ **System** | A **Cleanup** page (caches, logs and temporary files of the apps on your PC, each line saying what goes and whether it is risky), Windows apps, services grouped by risk (Tweakium asks what you use before turning anything off), updates, security, and one-off tools and repairs. |
| 🩺 **Diagnostics** | Freezes and crashes, disk health, temperatures, memory test, hardware advice, and FPS, startup and latency measurements. |
| 📦 **Software** | Install hundreds of apps with winget, uninstall them cleanly with their leftovers, sort startup programs, get only the drivers you need. |
| 💿 **Reinstall Windows** | Which version to pick, the ISO downloaded in the app, backup, your own ISO with your language and profile, the USB stick, and putting everything back afterwards. |
| 🔔 **Tweakium** | Updates in one click, Windows notifications, background mode next to the clock, starting with Windows, and credits for every source. |

## 🛡️ Built not to break anything

- ↩️ Before writing anything, Tweakium saves the old value: turning a switch off restores exactly what was there, and **Undo all** on the home screen reverts all its changes. Anything marked *Already done* can go back to the Windows default.
- 🛟 A Windows restore point is created before your first change of the session.
- 🔍 Your hardware is detected: what doesn't apply to your PC is hidden, and settings that would hurt it are not offered (laptops included).
- ✅ Programs are only downloaded from their **publisher's official website**, and signatures or SHA-256 are checked (Rufus, PresentMon, drivers, Windows ISOs, Tweakium's own updates).
- 🚫 No pirate Windows activation is included.

## 📂 Where is my data?

Tweakium runs entirely from its .exe and only writes to:

- `C:\ProgramData\Tweakium`: the state before your changes (to undo them), your profiles, theme, language and notification choices, the `dernier-lancement.txt` log, the official tools downloaded at your request, and the backups made before an uninstall;
- `C:\Program Files\Tweakium\WebView2`: the libraries of the in-app web window, copied there the first time a file host's page opens;
- `%TEMP%`: temporary files (an ISO being built, for example), deleted afterwards.

## 🔨 Build the .exe

Everything uses the C# compiler already included in Windows (.NET Framework 4), nothing to download:

1. Clone or download this repository.
2. Double-click `build\Build-Exe.cmd`.

`Tweakium.exe` appears at the root of the repository. The interface lives in `app\` (C# and WPF); the engine (`engine\Tweakium.ps1`), the catalogs (`engine\catalogue\`), the Ultimate scripts (`engine\Ultimate\`) and the translations (`languages\`) are packed into the .exe and run in memory with Windows PowerShell. GitHub Actions builds and tests every change.

## ⚠️ Disclaimer

Tweakium changes deep Windows settings. Read the description of orange and red settings before turning them on. The software is provided as is, without warranty (see the [license](LICENSE)).

## 🙏 Credits

Tweakium wouldn't exist without these projects. Thanks to their authors!

- **[WinUtil](https://github.com/ChrisTitusTech/winutil)** by Chris Titus Tech, MIT license.
- **[Ultimate](https://github.com/FR33THYFR33THY/Ultimate)** by FR33THY, MIT license. Its tweaks became switches and Tools buttons; three scripts remain included, for specific games.
- **"OPTI W11" pack** by [CAPET](https://www.youtube.com/user/capetlevrai): tweaks taken over and rewritten.
- **[ThisIsWin11](https://github.com/builtbybel/ThisIsWin11)** by Builtbybel, MIT license: all its tweaks, plugins and scripts are rewritten in Tweakium.
- **[WindowsSpyBlocker](https://github.com/crazy-max/WindowsSpyBlocker)** by CrazyMax, MIT license: its block lists (firewall and hosts file).
- **[Win11Debloat](https://github.com/Raphire/Win11Debloat)** by Raphire, MIT license: its tweaks, app lists and telemetry tasks are rewritten in Tweakium, and its empty Start menu template is used as is.
- **[Winaero Tweaker](https://winaero.com/winaero-tweaker/)** by Sergey Tkachenko: only the ideas are taken and rewritten. No Winaero file is included.
- **[GamingPCSetup](https://github.com/djdallmann/GamingPCSetup)** by djdallmann: independent measurements behind the Network adapter advice and several settings (call audio, SSD TRIM, NetBIOS, shader caches, idle tasks). No file copied.
- **Microsoft** and **Intel** documentation on network adapters: advice rewritten for the Network adapter page.
- **[NVAPI](https://github.com/NVIDIA/nvapi)** by Nvidia, MIT license: the official list of driver settings.
- **[Nvidia Profile Inspector](https://github.com/Orbmu2k/nvidiaProfileInspector)** by Orbmu2k, MIT license: names and values of hidden settings and the `.nip` format. Its .exe is neither included nor run.
- **[RTX Video Tuner](https://github.com/marcmy/RTX-Video-Tuner)** by marcmy, MIT license: where the driver stores RTX Video settings.
- **[Rufus](https://github.com/pbatard/rufus)** and **[Fido](https://github.com/pbatard/Fido)** by Pete Batard, GPLv3: used from their official repositories, not included.
- **[massgrave.dev](https://massgrave.dev/)**: the list of official Microsoft ISOs (downloads only, no activation script).
- **[Internet Archive](https://archive.org/)**: public copies of Windows ISOs, used only when their checksum is Microsoft's.
- **[WebView2](https://www.nuget.org/packages/Microsoft.Web.WebView2)** by Microsoft, BSD license: the in-app window where a file host's page opens.
- **[Winapp2](https://github.com/MoscaDotTo/Winapp2)**, CC BY-SA 4.0 license: `Winapp2.ini`, the list of caches, logs and temporary files of thousands of apps, included unchanged for the Cleanup page (only its safe rules are shown).
- **[FluentCleaner](https://github.com/builtbybel/FluentCleaner)** by Builtbybel, MIT license: the idea of the Cleanup page and its Windows Disk Cleanup rules (`Winsys.ini`, `Winsys2.ini`), included unchanged. The cleaning engine is rewritten in Tweakium; FluentCleaner's exe is neither included nor run.
- **[PresentMon](https://github.com/GameTechDev/PresentMon)** by Intel, MIT license: frames per second measurement, downloaded from its official repository, not included.
- **[Disable Passkeys](https://chromewebstore.google.com/detail/oapdndjfcfdeimbeemphceonhagcnlml)** by TheConfax, MIT license: extension installed from the official browser stores, only if you turn on the setting that blocks passkeys.

Details and license texts are in [`THIRD-PARTY-LICENSES.txt`](THIRD-PARTY-LICENSES.txt) and on the app's **Credits** page.

## 📄 License

[MIT](LICENSE) © 2026 ireptorr
