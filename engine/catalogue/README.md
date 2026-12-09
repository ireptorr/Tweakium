# Catalog

The data behind every page of Tweakium, read by the engine (`Tweakium.ps1`) and packed into `Tweakium.exe`.

| File | What it holds |
|---|---|
| `Themes.ps1` | Where each setting goes (category, page, section) and how duplicates from several tweakers are merged into one line. |
| `Textes.ps1` | The plain-words texts of each setting: what it does, who it is for, what you lose. |
| `Apercus.ps1` | The drawn before and after previews of visual settings. |
| `MesReglages.ps1`, `Capet.ps1`, `Winaero.ps1`, `ThisIsWin11.ps1`, `Win11Debloat.ps1`, `WindowsSpyBlocker.ps1`, `Ultimate.ps1`, `WinUtil*.ps1` | Settings rewritten from each source, with backup and undo. |
| `Services.ps1` | Windows services grouped by risk, with what turning each one off breaks. |
| `Navigateurs.ps1` | Chrome, Brave, Firefox and Edge settings through their official policies. |
| `Logiciels.ps1`, `DNS.ps1` | Apps installable with winget (or, for ScreenApp, from its latest GitHub release, checked by Tweakium), and DNS providers. |

The source texts are written in French and translated at display time from the files in [`languages/`](../../languages). Credits and licenses: [`THIRD-PARTY-LICENSES.txt`](../../THIRD-PARTY-LICENSES.txt).
