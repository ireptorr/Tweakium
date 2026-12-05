# 🪟 webview2

Microsoft's WebView2 SDK, version **1.0.4370.26** ([NuGet](https://www.nuget.org/packages/Microsoft.Web.WebView2)), unchanged. License: [`LICENSE.txt`](LICENSE.txt) (BSD).

| File | From the NuGet package | SHA-256 |
|---|---|---|
| `Microsoft.Web.WebView2.Core.dll` | `lib/net462` | `43319abb99f77a74cc7e05c987e8e3dc9029bfd95bb2bbb9eef61c4976998313` |
| `Microsoft.Web.WebView2.Wpf.dll` | `lib/net462` | `bacbc2252b260d20329b8bedc09390e61df21b7e8aef3fc1411862d86ddbae03` |
| `WebView2Loader.dll` | `runtimes/win-x64/native` | `37996d81f0f3a13e93549f74f722fce25d70b00e93e4a470c34b75d7231bfd1d` |

`Build-Exe.ps1` compiles against the first two and embeds all three in `Tweakium.exe`. At the first use, Tweakium copies them to `Program Files\Tweakium\WebView2\1.0.4370.26` (only administrators can write there) and loads them from that folder. The WebView2 engine itself ships with Windows 10 and 11; without it, the page opens in the browser as before.
