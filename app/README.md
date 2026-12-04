# 🖥️ app

The source code of the Tweakium window: C# 5 and WPF on .NET Framework 4, which every Windows 10 and 11 PC already has.

- `Programme.cs` starts the app; `Fenetre.xaml` and `Fenetre.cs` are the main window.
- `Page*.cs` are the pages (home, settings, services, Nvidia, uninstall, diagnostics…).
- `Moteur.cs` runs the PowerShell engine ([`../engine`](../engine)) in its own thread; `Silencieux.cs` and `HotePS.cs` run the other scripts inside the app, with no window.
- `Langue.cs` translates the interface with the files in [`../languages`](../languages).
- `AutoTest.cs` is the self-test (`Tweakium.exe -Simulation -Test <file>`), run by GitHub Actions.

To build the exe, see [`../build`](../build).
