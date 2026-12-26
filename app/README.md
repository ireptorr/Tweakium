# 🖥️ app

The source code of the Tweakium window: C# 5 and WPF on .NET Framework 4, which every Windows 10 and 11 PC already has.

- `Programme.cs` starts the app; `Fenetre.xaml` and `Fenetre.cs` are the main window.
- `Page*.cs` are the pages (home, settings, services, Nvidia, uninstall, diagnostics…).
- `Moteur.cs` runs the PowerShell engine ([`../engine`](../engine)) in its own thread; `Silencieux.cs` and `HotePS.cs` run the other scripts inside the app, with no window.
- `Nettoyage.cs` is the engine of the Cleanup page and of the "Clean up the PC" tile: it reads the Winapp2 rules, keeps only the safe ones for the apps found on the PC, explains each one, and calls the Disk Cleanup handlers of Windows directly (no `cleanmgr.exe`).
- `EspaceDisque.cs` is the engine of the Disk space page: it reads the file table (MFT) of an NTFS drive directly, read only and never the content of a file, and adds up the size of every folder and every extension in a few seconds; other drives (exFAT, FAT32…) are walked folder by folder. `EspaceRegles.cs` says what each known folder is and which ones can't be deleted from there, `CarteBlocs.cs` draws the map, and `EspaceEssai.cs` is their part of the self-test.
- `Notifications.cs` shows Windows notifications when Tweakium is not in front of you (new version, new Nvidia driver, long task finished, settings undone by Windows), and keeps Tweakium in the background next to the clock when you choose it.
- `VeilleNvidia.cs` asks Nvidia once a day for the latest driver of the PC's Nvidia card, and puts a small number on Tweakium's taskbar and tray icons when a new driver or a new Tweakium version is there to install.
- `MinuteriesDemarrage.cs` finds the boot timers (bcdedit) that scripts and tweakers set and Windows never does (forced HPET, no dynamic tick…), shows them on the Diagnostics page and puts Windows' own values back in one click.
- `Nouveautes.cs` is the "What's new" window shown once after an update (never on a first launch): the new features of each version are written there, in French, and translated like the rest of the interface.
- `Langue.cs` translates the interface with the files in [`../languages`](../languages).
- `AutoTest.cs` is the self-test (`Tweakium.exe -Simulation -Test <file>`), run by GitHub Actions.

To build the exe, see [`../build`](../build).
