# 🔨 build

Double-click `Build-Exe.cmd`: `Tweakium.exe` appears at the root of the repository.

- `Build-Exe.ps1` packs [`../engine`](../engine) and [`../languages`](../languages) into an archive, checks the script syntax, then compiles [`../app`](../app) with the C# compiler that ships with Windows. Nothing is downloaded.
- `Tweakium.manifest` asks for administrator rights; `Tweakium.ico` is the icon.

GitHub Actions runs the same script on every change ([`../.github/workflows`](../.github/workflows)).
