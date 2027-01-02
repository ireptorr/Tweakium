# 🧹 nettoyage

Cleaning rules read by the **Cleanup** page (`app/Nettoyage.cs`, `app/PageNettoyage.cs`) and by the **Clean up the PC** tile on the home page. They are packed into `Tweakium.exe` byte for byte; nothing here is run.

| File | From | License |
|---|---|---|
| `Winapp2.ini` | [Winapp2](https://github.com/MoscaDotTo/Winapp2), version `261208-custom` as shipped with FluentCleaner 26.12.26 (commit `b222001`) | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) |
| `Winsys.ini`, `Winsys2.ini` | [FluentCleaner](https://github.com/builtbybel/FluentCleaner) 26.12.26 (commit `b222001`), Copyright (c) 2026 A Belim app creation | MIT |
| `ai-tools.ini` | FluentCleaner's "AI Tools" rule pack (`rules/ai-tools.ini`, commit `c0b21cc`): caches of the ChatGPT and Codex apps, Ollama logs. Never ticked by default | MIT |

The files are not modified. Their licenses stay theirs: `Winapp2.ini` remains under CC BY-SA 4.0 even inside Tweakium, the rest of Tweakium stays under MIT.

What Tweakium does with them (the cleaning engine is its own, FluentCleaner's exe is neither included nor started):

- only the rules of apps found on the PC are shown, with what goes, what happens afterwards and a risk level (safe, careful, risky);
- `RegKey` lines are ignored: the registry is never cleaned;
- browser passwords, cookies, history, sessions, autofill and site storage are never shown, and those files are skipped even when another rule points at them;
- Documents, Pictures, Videos, Music, Desktop, Downloads, OneDrive, Defender, the event logs and Tweakium's own folder are never touched;
- the `VolumeCache` rules call the Disk Cleanup handlers of Windows directly, each with a time limit. The Windows Error Reporting handler (which could hang `cleanmgr.exe`), the Defender handler and the handlers already covered by a Winapp2 rule are not used.

`Winapp3.ini` is not included: its authors ask to be asked first, and many of its entries remove languages or touch Defender, credentials and event logs.
