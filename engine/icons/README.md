# 🖼️ icons

The small logos shown next to each app on the **Install** page and next to each site on the **Tools** page.
They are packed into `Tweakium.exe`: Tweakium never contacts the publishers' websites to show them.

- One PNG per website, at most 40 × 40 pixels, named after the host of the app's link without `www.`:
  `https://www.videolan.org/vlc/` → `videolan.org.png`.
- GitHub projects use the owner's name: `https://github.com/TokTok/qTox` → `github.com_toktok.png`.
- When several apps share a website, a PNG named after the app's winget id wins:
  `Mozilla.Firefox.png`, `Google.Chrome.png`, `Microsoft.Edge.png` (otherwise Firefox would show the mozilla.org flag,
  Chrome the Google "G" and Edge the Microsoft squares). The **Uninstall** page uses them too when the registry gives no icon.
  These three come from the official logos collected in [alrra/browser-logos](https://github.com/alrra/browser-logos).
- An app without an icon here simply shows a grey symbol.

To add one, save the favicon of the app's official website as a PNG of 40 × 40 pixels or less, with the name above.

These logos belong to their owners and are only used to show which app is which. They are not covered by Tweakium's MIT license (see [`THIRD-PARTY-LICENSES.txt`](../../THIRD-PARTY-LICENSES.txt)).
