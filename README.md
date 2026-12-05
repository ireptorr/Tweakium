<p align="center">
  <img src="docs/banner.png" alt="Tweakium" width="100%">
</p>

<p align="center">
  <b>English</b> · <a href="docs/README.fr.md">Français</a> · <a href="docs/README.es.md">Español</a> · <a href="docs/README.pt.md">Português</a> · <a href="docs/README.de.md">Deutsch</a>
</p>

<p align="center">
  <a href="https://github.com/ireptorr/Tweakium/releases/latest"><img src="https://img.shields.io/github/v/release/ireptorr/Tweakium?label=version&display_name=tag&color=3b6cf0" alt="Latest version"></a>
  <a href="https://github.com/ireptorr/Tweakium/releases"><img src="https://img.shields.io/github/downloads/ireptorr/Tweakium/total?label=downloads&color=2ea44f" alt="Downloads"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4" alt="Windows 10 and 11">
  <img src="https://img.shields.io/badge/languages-EN%20%7C%20FR%20%7C%20ES%20%7C%20PT%20%7C%20DE-6a4fd8" alt="5 languages">
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-f0883e" alt="MIT license"></a>
</p>

<h3 align="center">All the best Windows tweaks in one app. Every switch shows your PC as it really is, and every change undoes in one click.</h3>

**Tweakium** brings together the best settings from the most popular Windows tweakers: gaming, performance, privacy, interface, services, right-click menu, Nvidia, network adapter, drivers, software, diagnostics and a clean Windows reinstall. Everything is explained in plain words, for beginners and experts alike.

## ⬇️ Download

1. Download **[Tweakium.exe](https://github.com/ireptorr/Tweakium/releases/latest/download/Tweakium.exe)** (one file, nothing to install).
2. Double-click it and accept the administrator prompt.

That's it. On first launch, Tweakium adds itself to the Start menu and opens in your Windows language (English, French, Spanish, Portuguese or German), which you can change at any time at the bottom of the menu.

> [!TIP]
> **Want to look around without changing anything?** Run `Tweakium.exe -Simulation`. You can click everything: nothing is written to your PC.

> [!NOTE]
> **"Windows protected your PC"?** The .exe isn't code-signed yet, so SmartScreen may show this warning at first. Click *More info*, then *Run anyway*. The full source code is here, and you can [build the .exe yourself](#-build-the-exe).

<p align="center">
  <img src="docs/screenshots/en/home-black.png" alt="Tweakium home screen" width="100%">
</p>

## ✨ Highlights

- 🔘 **One switch per setting**, showing the real state of your PC. Turn it on, it's done right away; turn it off, it's undone. A message at the bottom confirms each change, with a button to undo it.
- 🟢 **Risk written in plain words**: *Risk-free*, *Caution*, *Risky*. Orange and red settings are never turned on without asking you first.
- 🚀 **Optimize my PC**: tell Tweakium what your PC is for (gaming, streaming, work, or as light as possible) and it applies the matching profile.
- 📖 **Made for beginners**: every setting says what it does, who it's for and what you lose. Every acronym is explained.
- 🧩 **Every tweaker in one place, one line per thing**: a setting found in several tools appears only once, with the same state everywhere.
- 🤖 **Copilot, Recall and Windows AI** in their own section, plus bundles of apps to remove in one go: old Microsoft apps, preinstalled games, sponsored apps, manufacturer utilities.
- 🩺 **Diagnostics menu**: why your PC freezes or crashes (Windows logs, blue screens, hardware errors), disk health, GPU temperatures, memory test, what holds your hardware back, and frames per second in your games before and after your tweaks.
- 🔁 **Watched settings**: when a Windows update puts something back, Tweakium tells you on the home screen and redoes it in one click.
- 💿 **Reinstall Windows the easy way**: back up, download the Windows ISO inside the app, create the USB stick with all of Rufus' options, and even **put your profile and Tweakium inside the ISO** so your new Windows is tweaked from the first start.
- ⚡ **Fast native interface** (C# and WPF): pages open instantly, and no PowerShell window ever pops up.
- 🌓 **4 themes** (System, Black, White, Midnight blue) and **5 languages**, switched instantly.
- ♿ **Keyboard accessible**: visible focus, labelled buttons, WCAG contrast in the White theme.

## 🖼️ Screenshots

<table>
  <tr>
    <td width="50%"><img src="docs/screenshots/en/gaming.png" alt="Gaming and performance"><br><sub><b>Gaming and performance</b>: a switch per setting, and every risk-free setting of the page in one click.</sub></td>
    <td width="50%"><img src="docs/screenshots/en/optimize-my-pc.png" alt="Optimize my PC"><br><sub><b>Optimize my PC</b>: pick what your PC is for, Tweakium does the rest.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/screenshots/en/interface-preview.png" alt="Interface settings with a before and after preview"><br><sub><b>Interface</b>: a before and after preview for visual settings.</sub></td>
    <td width="50%"><img src="docs/screenshots/en/home-white.png" alt="White theme"><br><sub><b>White theme</b>: or Black, Midnight blue, or follow Windows.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/screenshots/en/startup.png" alt="Startup programs"><br><sub><b>Startup programs</b>: a one-line verdict under the programs Tweakium knows.</sub></td>
    <td width="50%"><img src="docs/screenshots/en/uninstall.png" alt="Uninstall software"><br><sub><b>Uninstall</b>: the official uninstaller, then everything it leaves behind.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/screenshots/en/network-adapter.png" alt="Network adapter"><br><sub><b>Network adapter</b>: the hidden settings of your card, for a steadier ping.</sub></td>
    <td width="50%"><img src="docs/screenshots/en/measurements.png" alt="Measurements"><br><sub><b>Measurements</b>: FPS in your games, startup, memory and latency, before and after.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/screenshots/en/tools.png" alt="Tools"><br><sub><b>Tools</b>: one-off repairs and official websites, without any pop-up window.</sub></td>
    <td width="50%"><img src="docs/screenshots/en/services-collapsed-menu.png" alt="Services with the menu collapsed"><br><sub><b>Services</b>: grouped by risk, with the menu collapsed to icons (Ctrl+B).</sub></td>
  </tr>
</table>

## 🧰 What's inside

| | |
|---|---|
| 🎮 **Performance** | Gaming and performance, graphics, power plan, mouse, latency, Game Mode, GPU settings. |
| 🟩 **Nvidia** | The whole Nvidia Control Panel (3D settings, G-SYNC, displays, colors, scaling, RTX Video) and a built-in Profile Inspector, straight to the driver, nothing else to install. |
| 🔌 **Network adapter** | Your card's hidden settings (power saving, flow control, buffers, interrupt moderation, Nagle), only what your driver offers, with advice for each. |
| 🔒 **Privacy** | Telemetry, ads, tracking, Copilot, suggestions, history, DNS, firewall block lists. |
| 🌐 **Browsers** | Chrome, Brave, Firefox and Edge made lighter through their **official policies**: no background apps, telemetry, ads or gimmicks. |
| 🎨 **Appearance** | Taskbar, Start menu, File Explorer, and a live preview of the real right-click menu to remove what you don't want. |
| ⚙️ **System** | Windows apps, services grouped by risk (Tweakium asks what you use before turning anything off), updates, security and tools. |
| 🩺 **Diagnostics** | Freezes and crashes, disk health, temperatures, memory test, hardware advice, and FPS / startup / latency measurements. |
| 📦 **Software** | Install hundreds of apps with winget, uninstall them cleanly with their leftovers, control startup programs, get only the drivers you need. |
| 💿 **Reinstall Windows** | Backup, Windows ISO, USB stick, your profile inside the ISO, and putting everything back after the reinstall. |

## 🛡️ Built not to break anything

- ↩️ Before writing anything, Tweakium saves the old value: turning a switch off restores exactly what was there, and **Undo all** on the home screen reverts all its changes (except removed Windows apps).
- 🛟 A Windows restore point is created before your first change of the session.
- 🔍 Your hardware is detected: what doesn't apply to your PC is hidden, and settings that would hurt your hardware are not offered.
- ✅ Programs are only downloaded from their **publisher's official website**, and signatures are checked (Rufus, PresentMon, drivers).
- 🚫 No pirate Windows activation is included.

## 📂 Where is my data?

Tweakium runs entirely from its .exe and only writes to:

- `C:\ProgramData\Tweakium`: the state before your changes (to undo them), your profiles, theme and language, the `dernier-lancement.txt` log, the official tools downloaded at your request, and the backups made before an uninstall;
- `%TEMP%`: temporary files (an ISO being built, the Ultimate scripts while they run), deleted afterwards.

## 🔨 Build the .exe

Everything uses the C# compiler already included in Windows (.NET Framework 4), nothing to download:

1. Clone or download this repository.
2. Double-click `build\Build-Exe.cmd`.

`Tweakium.exe` appears at the root of the repository. The interface lives in `app\` (C# and WPF); the engine (`engine\Tweakium.ps1`), the catalogs (`engine\catalogue\`), the Ultimate scripts (`engine\Ultimate\`) and the translations (`languages\`) are packed into the .exe and run in memory with Windows PowerShell.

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
- **[Rufus](https://github.com/pbatard/rufus)** and **[Fido](https://github.com/pbatard/Fido)** by Pete Batard: used from their official repositories, not included.
- **[NVAPI](https://github.com/NVIDIA/nvapi)** by Nvidia, MIT license: the official list of driver settings.
- **[Nvidia Profile Inspector](https://github.com/Orbmu2k/nvidiaProfileInspector)** by Orbmu2k, MIT license: names and values of hidden settings and the `.nip` format. Its .exe is neither included nor run.
- **Microsoft** and **Intel** documentation on network adapters, and the measurements of **[GamingPCSetup](https://github.com/djdallmann/GamingPCSetup)** by djdallmann: advice rewritten for the Network adapter page, and the post-install guide behind the call-audio, SSD TRIM, NetBIOS, shader-cache exclusion and idle-task items (no file copied).
- **[RTX Video Tuner](https://github.com/marcmy/RTX-Video-Tuner)** by marcmy, MIT license: where the driver stores RTX Video settings.
- **[PresentMon](https://github.com/GameTechDev/PresentMon)** by Intel, MIT license: frames per second measurement, downloaded from its official repository, not included.
- **[Disable Passkeys](https://chromewebstore.google.com/detail/oapdndjfcfdeimbeemphceonhagcnlml)** by TheConfax, MIT license: extension installed from the official browser stores, only if you turn on the setting that blocks passkeys.

Details and license texts are in [`THIRD-PARTY-LICENSES.txt`](THIRD-PARTY-LICENSES.txt) and on the app's **Credits** page.

## 📄 License

[MIT](LICENSE) © 2026 ireptorr
