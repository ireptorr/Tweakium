# ⚙️ engine

Everything here is packed into `Tweakium.exe` and runs in memory with Windows PowerShell, inside the app.

| | |
|---|---|
| `Tweakium.ps1` | The engine: reads the catalogue, applies and undoes the tweaks, keeps track of what was changed. |
| [`catalogue/`](catalogue) | Every tweak, service, app and preset shown in Tweakium, one file per topic or source. |
| [`Ultimate/`](Ultimate) | Three scripts kept as they are, for tweaks that need the name of a specific game. |
| [`nvidia/`](nvidia) | Nvidia driver setting lists, read by the Nvidia pages. |
| [`nettoyage/`](nettoyage) | Cleaning rules of the Cleanup page: `Winapp2.ini` (Winapp2 project, CC BY-SA 4.0) and `Winsys.ini` / `Winsys2.ini` / `ai-tools.ini` (FluentCleaner, MIT), unchanged. |
| [`icons/`](icons) | Logos of the apps on the Install and Tools pages, so Tweakium never contacts their websites to show them. |
| `github-repo.txt` | The GitHub repository used to check for updates. |

The interface is in [`../app`](../app), the translations in [`../languages`](../languages).
