# 🔨 build

Double-click `Build-Exe.cmd`: `Tweakium.exe` appears at the root of the repository.

- `Build-Exe.ps1` packs [`../engine`](../engine) and [`../languages`](../languages) into an archive, checks the script syntax, then compiles [`../app`](../app) with the C# compiler that ships with Windows. Nothing is downloaded.
- `Tweakium.manifest` asks for administrator rights; `Tweakium.ico` is the icon.
- [`webview2`](webview2) holds Microsoft's WebView2 libraries (BSD license, unchanged, version 1.0.4370.26), embedded in the .exe: the window where a file host's page opens inside Tweakium ([`../app/FenetreWeb.cs`](../app/FenetreWeb.cs)).

GitHub Actions runs the same script on every change ([`../.github/workflows`](../.github/workflows)).
