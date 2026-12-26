# DESIGN.md · Tweakium

The source of truth for how Tweakium looks. It documents the app **as it is in the code** (version 1.0, with the fixes listed in the [journal](#6-journal)), measured on 5 December 2026. Read it before you create or change any part of the interface.

Tweakium is a WPF app: there is no CSS in it. The tokens below use CSS variable names so that every design tool and audit can read them; [section 5](#5-implementation-wpf--c) maps each one to the C# constant or XAML value that really draws it.

## 1. Identity

| | |
| :-- | :-- |
| Product | Tweakium, a free Windows 10/11 tweaker: settings, apps, drivers, reinstall, diagnostics. One self-contained `.exe`, five languages (FR, EN, ES, PT, DE). |
| Audience | Everyone, beginners included, on any PC. Texts and defaults never assume one machine. |
| Interface type | **Operate** (a desktop tool used to get tasks done fast) *(to confirm)* |
| Vibe | Sober, direct, readable *(to confirm)* |
| Direction chosen by the owner | "B · Noir et blanc" (2 Dec 2026): black background, white accent. Then coloured tiles on the home page (same evening). |
| References | Geek Uninstaller for the Uninstall page, NVIDIA Profile Inspector for the advanced Nvidia page; others *(to confirm)* |

**Rules that come from the owner's decisions, not from taste:**

- Corners are slightly rounded, from 2 to 12 px. **Never a pill or a circle** (`CornerRadius` 999 draws an oval in WPF). Icons sit in rounded squares.
- No gradients, no decorative colour. The interface is about 90 % neutral grey.
- Green, orange and red mean **state and risk** only ("Sans risque", "Prudence", "Risqué", done, error).
- Every coloured mark that is not a state comes from **one palette**, `Teinte` (tokens `--mark-*`). Each category has one of these colours; it appears only on that category's marks: home tile, menu chip, page header chip, toggles of that page, progress of a task started there.
- Short texts: a name and one short sentence; the full explanation goes into "Détails".
- Tweakium's own dialogs (`Boites.cs`), never the Windows message box. French typography: non-breaking space before `: ; ! ?` and inside `« »`, applied to every text by `U.Typo`.

## 2. Typography

| Token | Value | Use |
| :-- | :-- | :-- |
| `--font-text` | Segoe UI Variable Text, Segoe UI | Everything by default (window `FontFamily`) |
| `--font-display` | Segoe UI Variable Display, Segoe UI | Titles (`U.Titres`, `U.Titre`) |
| `--font-mono` | Cascadia Mono, Consolas | Codes, paths, commands (`U.Mono`) |
| `--font-icons` | Segoe Fluent Icons, Segoe MDL2 Assets | Glyphs by code point (`U.Glyphe`, style `BoutonIcone`) |

Weights in use: Normal and SemiBold only. Sizes are WPF device-independent pixels.

| Token | C# | Size | Weight | Use (examples) |
| :-- | :-- | --: | :-- | :-- |
| `--text-xs` | `Police.Petit` | 12 | Normal / SemiBold | Metadata, notes, pills, technical names, risk tag (`U.Pastille`, `U.Risque`, `U.NomTechnique`) |
| `--text-sm` | `Police.Corps` | 13 | Normal | **Base**: body, buttons, inputs (window `FontSize`) |
| `--text-md` | `Police.Nom` | 14 | SemiBold (Normal for a sentence put forward) | Names of settings and apps, banner sentence |
| `--text-lg` | `Police.Carte` | 16 | SemiBold | Card, block and tile titles |
| `--text-xl` | `Police.Section` | 20 | SemiBold, display | Section, step and dialog titles |
| `--text-2xl` | `Police.Page` | 30 | SemiBold, display | Page title, big number |
| `--text-display` | `Police.Accueil` | 34 | SemiBold, display | Home heading "Que veux-tu faire ?" |

Six sizes only (plus the Home heading): every `U.Texte`, `U.Gras`, `U.Titre` and `FontSize` takes a `Police` constant, never a number. Two exceptions: the language code in its 22 × 16 box (9.5) and glyph sizes.

## 3. Colour

### 3.1 How the palette is built

- **One source palette.** All code is written with the **Noir** values (`Coul.*` constants in `app/Outils.cs` and literal hex in `app/Fenetre.xaml`). At runtime `Apparence.Convertir` (`app/Apparence.cs`) derives the other themes:
  - greys go through a lightness ramp (`RampeBlanc`, `RampeNuit`);
  - state colours and their tints use fixed tables (`TableBlanc`, `TableNuit`);
  - any other colour in Blanc keeps its hue with lightness inverted (clamped 0.28 to 0.96); Bleu nuit keeps it as is.
- **Themes:** Système (follows Windows "AppsUseLightTheme"), Noir (dark, reference), Blanc (light), Bleu nuit (dark, navy). Saved in `C:\ProgramData\Tweakium\theme.txt`, switched live.
- **Neutrals:** pure greys (chroma 0) in Noir and Blanc; tinted towards hue ≈ 265 (navy) in Bleu nuit.
- **Accent = the text colour** (white on Noir, near black on Blanc). There is no brand hue.
- **Roles at least 30° apart in hue:** success ≈ 160°, warning ≈ 73°, danger ≈ 23° in the dark themes; success ≈ 158°, warning ≈ 62°, danger ≈ 27° in Blanc.
- **Fixed colours, never converted:** mark fills (`Teinte`) with their dark ink (`Coul.Fixe`), the theme swatches of the theme picker, and the Windows previews of `app/Apercus.cs` and of the right-click menu page, which imitate Windows on purpose.

### 3.2 Tokens

```css
/* Marks: one palette for every coloured mark that is not a state. Filled, they keep these values in every theme (Coul.Fixe). */
:root {
  --mark-ink:           oklch(0.183 0.008 274.4);   /* #111216 · Coul.Encre · glyph and text on a filled mark */
  --mark-white:         oklch(0.970 0.003 264.5);   /* #F4F5F7 · Teinte.Blanc */
  --mark-coral:         oklch(0.761 0.142 20.9);    /* #FF8A8A · Teinte.Corail */
  --mark-lime:          oklch(0.892 0.210 126.3);   /* #B8F33A · Teinte.Citron */
  --mark-azure:         oklch(0.771 0.138 234.3);   /* #46C2FF · Teinte.Azur */
  --mark-amber:         oklch(0.883 0.164 92.2);    /* #FFD43B · Teinte.Ambre */
  --mark-gold:          oklch(0.859 0.158 85.8);    /* #FFC83D · Teinte.Or */
  --mark-violet:        oklch(0.755 0.140 294.9);   /* #B69CFF · Teinte.Violet */
  --mark-mauve:         oklch(0.722 0.177 305.5);   /* #C084FC · Teinte.Mauve */
  --mark-lavender:      oklch(0.811 0.101 293.6);   /* #C4B5FD · Teinte.Lavande */
  --mark-fuchsia:       oklch(0.789 0.153 345.9);   /* #FF8FCF · Teinte.Fuchsia */
  --mark-rose:          oklch(0.823 0.110 346.0);   /* #F9A8D4 · Teinte.Rose */
  --mark-orchid:        oklch(0.833 0.132 321.4);   /* #F0ABFC · Teinte.Orchidee */
  --mark-periwinkle:    oklch(0.773 0.115 273.1);   /* #9DB0FF · Teinte.Pervenche */
  --mark-blue:          oklch(0.655 0.183 262.0);   /* #4F8BFF · Teinte.Bleu */
  --mark-sky:           oklch(0.828 0.101 230.3);   /* #7DD3FC · Teinte.Ciel */
  --mark-mint:          oklch(0.855 0.125 181.1);   /* #5EEAD4 · Teinte.Menthe */
  --mark-peach:         oklch(0.830 0.104 49.2);    /* #FFB38A · Teinte.Peche */
  --mark-nvidia:        oklch(0.713 0.194 130.8);   /* #76B900 · Teinte.VertNvidia */
  --mark-grey:          oklch(0.857 0.014 248.0);   /* #C9D1D9 · Teinte.Gris */
  --mark-pearl:         oklch(0.922 0 0);           /* #E5E5E5 · Teinte.Perle */
  --mark-slate:         oklch(0.711 0.035 256.8);   /* #94A3B8 · Teinte.Ardoise */
}

/* Noir: reference values, the ones written in the code */
[data-theme="noir"] {
  /* Surfaces */
  --bg-canvas:          oklch(0.115 0 0);           /* #050505 · Coul.Fond · window background */
  --bg-subtle:          oklch(0.145 0 0);           /* #0A0A0A · Coul.Barre · top bar, left menu */
  --bg-surface:         oklch(0.164 0 0);           /* #0E0E0E · Coul.Surface · panels, journal */
  --bg-elevated:        oklch(0.178 0 0);           /* #111111 · Coul.Carte · cards, tiles, dialogs */
  --bg-hover:           oklch(0.218 0 0);           /* #1A1A1A · Coul.Survol · hover, default button */
  --bg-selected:        oklch(0.260 0 0);           /* #242424 · Fenetre.xaml · open page in the menu */
  /* Borders */
  --border-subtle:      oklch(0.239 0 0);           /* #1F1F1F · Coul.Bord · cards, separators */
  --border-default:     oklch(0.301 0 0);           /* #2E2E2E · Coul.BordMoyen · button and chip edges, toggle track (off), menu icon frame */
  --border-control:     oklch(0.360 0 0);           /* #3D3D3D · Fenetre.xaml · toggle edge, mixed toggle track, scrollbar thumb */
  --border-strong:      oklch(0.496 0 0);           /* #626262 · Coul.BordFort · checkbox edge, hover edges */
  /* Text */
  --text-primary:       oklch(0.985 0 0);           /* #FAFAFA · Coul.Texte · titles, names, values */
  --text-nav:           oklch(0.870 0 0);           /* #D4D4D4 · Coul.Menu / Neutre / Script · menu items, link and icon buttons */
  --text-secondary:     oklch(0.715 0 0);           /* #A3A3A3 · Coul.Sous · one-line descriptions */
  --text-muted:         oklch(0.650 0 0);           /* #8F8F8F · Coul.Discret · metadata, technical names, hints */
  /* Accent (the accent is the text colour: white on Noir, near-black on Blanc) */
  --accent-solid:       oklch(0.985 0 0);           /* #FAFAFA · Coul.Accent · BoutonAccent, active step, ticked checkbox */
  --accent-solid-fg:    oklch(0.115 0 0);           /* #050505 · BoutonAccent text, toggle thumb when on */
  --focus-ring:         oklch(0.985 0 0);           /* #FAFAFA · Fenetre.xaml style Focus · 2 px keyboard outline */
  /* State and risk (the only meaningful colours) */
  --success:            oklch(0.797 0.164 159.7);   /* #3DDC97 · Coul.Vert · done, "Sans risque" */
  --warning:            oklch(0.824 0.149 73.3);    /* #FFB547 · Coul.Orange · "Prudence", simulation badge */
  --danger:             oklch(0.712 0.181 22.8);    /* #FF6B6B · Coul.Rouge · "Risqué", errors */
  --danger-fg:          oklch(0.761 0.142 20.9);    /* #FF8A8A · BoutonDanger text */
  --danger-bg:          oklch(0.192 0.027 15.9);    /* #1F0F10 · BoutonDanger background */
  --danger-border:      oklch(0.311 0.059 16.3);    /* #4A2326 · BoutonDanger border */
  --warning-bg:         oklch(0.229 0.031 80.7);    /* #241B0B · simulation badge background */
  --warning-border:     oklch(0.361 0.058 81.0);    /* #4D3A16 · simulation badge border */
}

/* Blanc: derived by Apparence.Convertir */
[data-theme="blanc"] {
  /* Surfaces */
  --bg-canvas:          oklch(0.967 0 0);           /* #F4F4F4 · from #050505 */
  --bg-subtle:          oklch(0.985 0 0);           /* #FAFAFA · from #0A0A0A */
  --bg-surface:         oklch(0.991 0 0);           /* #FCFCFC · from #0E0E0E */
  --bg-elevated:        oklch(1.000 0 0);           /* #FFFFFF · from #111111 */
  --bg-hover:           oklch(0.955 0 0);           /* #F0F0F0 · from #1A1A1A */
  --bg-selected:        oklch(0.898 0 0);           /* #DDDDDD · from #242424 */
  /* Borders */
  --border-subtle:      oklch(0.916 0 0);           /* #E3E3E3 · from #1F1F1F */
  --border-default:     oklch(0.861 0 0);           /* #D1D1D1 · from #2E2E2E */
  --border-control:     oklch(0.811 0 0);           /* #C1C1C1 · from #3D3D3D */
  --border-strong:      oklch(0.663 0 0);           /* #939393 · from #626262 */
  /* Text */
  --text-primary:       oklch(0.145 0 0);           /* #0A0A0A · from #FAFAFA */
  --text-nav:           oklch(0.269 0 0);           /* #262626 · from #D4D4D4 */
  --text-secondary:     oklch(0.439 0 0);           /* #525252 · from #A3A3A3 */
  --text-muted:         oklch(0.528 0 0);           /* #6B6B6B · from #8F8F8F */
  /* Accent (the accent is the text colour: white on Noir, near-black on Blanc) */
  --accent-solid:       oklch(0.145 0 0);           /* #0A0A0A · from #FAFAFA */
  --accent-solid-fg:    oklch(0.967 0 0);           /* #F4F4F4 · from #050505 */
  --focus-ring:         oklch(0.145 0 0);           /* #0A0A0A · from #FAFAFA */
  /* State and risk (the only meaningful colours) */
  --success:            oklch(0.505 0.117 158.2);   /* #01784A · from #3DDC97 */
  --warning:            oklch(0.511 0.118 62.0);    /* #955400 · from #FFB547 */
  --danger:             oklch(0.505 0.190 27.5);    /* #B91C1C · from #FF6B6B */
  --danger-fg:          oklch(0.524 0.197 27.4);    /* #C21F1F · from #FF8A8A */
  --danger-bg:          oklch(0.959 0.017 17.5);    /* #FDEDED · from #1F0F10 */
  --danger-border:      oklch(0.860 0.053 18.2);    /* #F2C4C4 · from #4A2326 */
  --warning-bg:         oklch(0.970 0.030 83.6);    /* #FFF4DF · from #241B0B */
  --warning-border:     oklch(0.854 0.088 84.5);    /* #EACB8C · from #4D3A16 */
}

/* Bleu nuit: derived by Apparence.Convertir */
[data-theme="bleu-nuit"] {
  /* Surfaces */
  --bg-canvas:          oklch(0.180 0.035 265.2);   /* #0A1121 · from #050505 */
  --bg-subtle:          oklch(0.199 0.040 265.6);   /* #0D1528 · from #0A0A0A */
  --bg-surface:         oklch(0.217 0.044 265.4);   /* #10192E · from #0E0E0E */
  --bg-elevated:        oklch(0.234 0.047 265.2);   /* #131D34 · from #111111 */
  --bg-hover:           oklch(0.278 0.056 265.9);   /* #1B2744 · from #1A1A1A */
  --bg-selected:        oklch(0.333 0.062 264.7);   /* #263556 · from #242424 */
  /* Borders */
  --border-subtle:      oklch(0.313 0.059 264.8);   /* #22304F · from #1F1F1F */
  --border-default:     oklch(0.372 0.067 265.5);   /* #2F3F64 · from #2E2E2E */
  --border-control:     oklch(0.423 0.067 265.2);   /* #3C4D73 · from #3D3D3D */
  --border-strong:      oklch(0.547 0.061 266.3);   /* #607095 · from #626262 */
  /* Text */
  --text-primary:       oklch(0.969 0.008 253.9);   /* #F1F5FA · from #FAFAFA */
  --text-nav:           oklch(0.881 0.022 263.2);   /* #D0D8E7 · from #D4D4D4 */
  --text-secondary:     oklch(0.756 0.037 264.3);   /* #A4B0C8 · from #A3A3A3 */
  --text-muted:         oklch(0.682 0.044 265.6);   /* #8C99B5 · from #8F8F8F */
  /* Accent (the accent is the text colour: white on Noir, near-black on Blanc) */
  --accent-solid:       oklch(0.969 0.008 253.9);   /* #F1F5FA · from #FAFAFA */
  --accent-solid-fg:    oklch(0.180 0.035 265.2);   /* #0A1121 · from #050505 */
  --focus-ring:         oklch(0.969 0.008 253.9);   /* #F1F5FA · from #FAFAFA */
  /* State and risk (the only meaningful colours) */
  --success:            oklch(0.797 0.164 159.7);   /* #3DDC97 · same as Noir */
  --warning:            oklch(0.824 0.149 73.3);    /* #FFB547 · same as Noir */
  --danger:             oklch(0.712 0.181 22.8);    /* #FF6B6B · same as Noir */
  --danger-fg:          oklch(0.761 0.142 20.9);    /* #FF8A8A · same as Noir */
  --danger-bg:          oklch(0.192 0.027 15.9);    /* #1F0F10 · same as Noir */
  --danger-border:      oklch(0.311 0.059 16.3);    /* #4A2326 · same as Noir */
  --warning-bg:         oklch(0.229 0.031 80.7);    /* #241B0B · same as Noir */
  --warning-border:     oklch(0.361 0.058 81.0);    /* #4D3A16 · same as Noir */
}
```

When a mark colour is used as **text or icon colour** (not filled), it goes through `Coul.P` and follows the theme: in Blanc it becomes the same hue with inverted lightness.

**Which mark each category uses** (`Coul.Rubrique`):

| Mark | Categories (page keys) |
| :-- | :-- |
| `--mark-white` | Accueil |
| `--mark-coral` | Diagnostic |
| `--mark-lime` | Jeu et performances, Démarrage |
| `--mark-azure` | Graphismes, Logiciels |
| `--mark-amber` | Alimentation et démarrage, Pilotes, Crédits |
| `--mark-gold` | Explorateur Windows |
| `--mark-violet` | Confidentialité (et réseau), Menu clic droit |
| `--mark-fuchsia` | Interface, Désinstaller |
| `--mark-periwinkle` | Mises à jour, Réinstallation |
| `--mark-mint` | Sécurité, Mesures |
| `--mark-peach` | Applis Windows, Outils |
| `--mark-sky` | Après réinstallation |
| `--mark-blue` | Navigateurs |
| `--mark-nvidia` | Nvidia, Nvidia avancé |
| `--mark-mauve` | Carte réseau |
| `--mark-lavender` | À propos, Espace disque |
| `--mark-grey` | Services, and any unknown key |

Reinstall steps (sky, mint, periwinkle, rose, lavender, orchid), colour cards (`Cartes`), home tiles, software types (pearl, slate and grey included) and task progress pick from the same palette.

### 3.3 Contrast

Measured with `contrast.mjs` on 5 December 2026. Lowest text contrast on the four surfaces: **5.83:1** in Noir, **4.84:1** in Blanc, **5.86:1** in Bleu nuit. **All 189 checks pass.**

Text roles are checked at 4.5:1 on the four surfaces (`--bg-canvas`, `--bg-subtle`, `--bg-surface`, `--bg-elevated`). Other checks: button and menu states, accent button, danger button, simulation badge, pills (colour on its own 14 % tint over a card), mark ink on every mark colour (4.5:1), focus ring and checkbox edge (3:1), sRGB gamut, hue gap between success, warning and danger (30°).

| Role (lowest of the 4 surfaces) | Noir | Blanc | Bleu nuit |
| :-- | --: | --: | --: |
| `--text-primary` | 18.07 | 17.99 | 15.34 |
| `--text-nav` | 12.73 | 13.74 | 11.72 |
| `--text-secondary` | 7.47 | 7.09 | 7.70 |
| `--text-muted` | 5.83 | 4.84 | 5.86 |
| `--success` | 10.69 | 5.03 | 9.50 |
| `--warning` | 10.72 | 5.39 | 9.53 |
| `--danger` | 6.81 | 5.89 | 6.05 |

## 4. Shape, space, depth, motion

```css
:root {
  /* Radius: never 999 (pill) */
  --radius-xs: 2px;    /* small squares, progress segments, risk square */
  --radius-sm: 6px;    /* pills, checkbox, toast mark, menu chips */
  --radius-md: 8px;    /* buttons, menu items, search, badges */
  --radius-lg: 12px;   /* cards, tiles, dialogs */
  /* Particular cases: toggle track 7, toggle thumb 4 (off) and 5 (on), focus outline 10 (8 + its 2 px gap),
     icon squares proportional to their size (about 0.28 × the side) */

  /* Space: a 2 px grid in practice, 4 px steps for layout */
  --space-1: 4px;  --space-2: 6px;  --space-3: 8px;  --space-4: 10px; --space-5: 12px;
  --space-6: 14px; --space-7: 16px; --space-8: 18px; --space-9: 20px; --space-10: 24px;
  /* Card padding 14 × 10, tile padding 18, button padding 16 × 8, small button 12 × 6, badge 12 × 8, accent CTA 22 × 11.
     Odd values only for the toggle thumb insets (5, 3) and 1 px nudges that align a small square with text */

  /* Borders */
  --border-width: 1px;         /* everywhere; checkbox 1.5px, focus outline 2px */

  /* Depth: cards have no shadow, only a 1px border. Shadows are for floating layers. */
  --shadow-overlay: 0 6px 28px rgb(0 0 0 / 0.55);   /* the only shadow: dialogs, profile panel, toast; Blanc 0.18 */

  /* Motion: QuadraticEase EaseOut everywhere */
  --ease-out: cubic-bezier(0.25, 0.46, 0.45, 0.94);  /* = QuadraticEase EaseOut */
  --ease-in-out-sine: cubic-bezier(0.37, 0, 0.63, 1); /* indeterminate progress loop */
  --duration-hover: 120ms;    /* hover overlay on buttons (8 %) and tiles (6 %) */
  --duration-enter: 160ms;    /* every entrance: page and toast fade, dialog slide 10px + fade, veil */
  --duration-banner: 220ms;   /* update banner */
  --duration-progress: 240ms; /* progress fill: slides (TranslateTransform) inside the clipped track, never a Width animation */
  --duration-scroll: 300-500ms; /* step-to-step scroll (Enchainement), by distance */

  /* States */
  --hover-overlay: 0.08;      /* text colour over the control (tiles 0.06); pressed adds 0.08 */
  --disabled-opacity: 0.4;    /* buttons, tiles, toggles and checkboxes */
}
```

**Components** (styles in `app/Fenetre.xaml`, builders in `app/Outils.cs`):

| Component | Look |
| :-- | :-- |
| `Bouton` (default) | `--bg-hover` fill, `--border-default` edge, `--text-primary`, radius 8, padding 16 × 8 |
| `BoutonAccent` | `--accent-solid` fill, `--accent-solid-fg` SemiBold text. One per view. |
| `BoutonNoir` | Black CTA on a coloured tile, SemiBold 14, padding 22 × 11 |
| `BoutonDanger` | `--danger-bg`, `--danger-border`, `--danger-fg` |
| `BoutonLien` | Transparent, `--text-primary` SemiBold, underlined on hover: a link must look clickable |
| `BoutonIcone` | Transparent, `--text-nav`; always a tooltip and an automation name. "Détails" of a list row = chevron `E70D` / `E70E` (`U.BoutonDetails`) next to the switch; the row's name opens it too |
| `Tuile` | `--bg-elevated` card, radius 12, padding 18, 6 % hover overlay |
| Toggle (`CheckBox`) | Track 46 × 26, radius 7. Off: small square thumb 14, radius 4, in `--text-muted`, on a `--border-default` track with a `--border-control` edge (`--border-strong` edge on hover): an off toggle is never louder than an on one. On: category colour (white by default), large thumb 18, radius 5, in `--accent-solid-fg`. Mixed: `--border-control` track, thumb 18 centred in `--text-primary`. |
| `Case` (checkbox) | 20 × 20, radius 6, `--border-strong` edge, ticked = `--accent-solid` |
| `Nav` (menu) | Transparent, hover `--bg-hover`, open page `--bg-selected` + SemiBold. Page icon: glyph in its `--mark-*` colour without a fill; only the open page gets the filled chip with `--mark-ink` (`PoserPastilleNav`). Category headers keep their framed grey icon |
| `Puce` (filter chip) | `--bg-elevated`, `--border-default` edge, `--border-strong` on hover, chosen = `--accent-solid` |
| `Recherche` (search box) | `--bg-elevated`, `--border-subtle` edge, `--border-default` on hover, `--text-muted` edge when focused |
| Card (`U.Carte`) | `--bg-elevated`, 1 px `--border-subtle`, radius 12, padding 14 × 10, hover `--bg-hover` |
| Pill (`U.Pastille`) | Colour at 14 % as background, 6 px square dot, 11.5 SemiBold text in the colour |
| Mark chip (`U.PastilleRubrique`) | Filled mark colour, glyph in `--mark-ink`, fixed in every theme |
| Toast | Inverted (text-colour background, canvas-colour text), radius 12, coloured square mark |
| Focus | 2 px outline in `--focus-ring`, 3 px outside the control, radius 10, on every focusable control |
| Title bar (`BarreTitre.cs`) | Replaces the Windows bar. Main window: a 48 px band, the left menu runs to the top (its logo row sits in the band), the pages start under it. Window buttons (`BoutonLegende`): visible 40 × 32, radius 8, glyphs `E921` / `E922` / `E923` / `E8BB` at 10 in `--text-nav` (`--text-muted` when the window is in the background), 8 % text-colour overlay on hover (16 % pressed), 120 ms; Close turns `--danger-bg` with a `--danger-fg` glyph. The click area runs to the window edge (a maximized window closes from the corner). Same Close button on every Tweakium dialog |
| Menu (`MenuTweakium.cs`) | Right-click menus drawn by Tweakium (icon near the clock, title bar, Alt+Space, taskbar): `--bg-elevated` card, `--border-default` edge, radius 12, padding 4, the overlay shadow; rows 34 high, radius 8, glyph 14 in `--text-nav`, text `--text-sm` in `--text-primary`, shortcut `--text-xs` in `--text-muted`; hover and keyboard choice share `--bg-hover`; disabled rows at 0.4; separators 1 px `--border-subtle`. Enters with a 4 px slide and fade, 160 ms |
| Startup screen (`EcranDemarrage.cs`) | Drawn by hand before WPF loads: `--bg-surface` card 320 × 100, logo 36, "Tweakium" `--text-xl` and the version in `--text-secondary`, "Chargement…" `--text-sm`, a 3 px `--border-default` track with a 72 px `--text-primary` segment that slides (`--ease-in-out-sine`, 1.6 s each way). Windows 11 rounds it and draws its edge in `--border-default`; Windows 10 gets a 1 px edge |

## 5. Implementation (WPF / C#)

- **Themed colour:** `Coul.P(Coul.X)` (or `Coul.PA(colour, alpha)` for a tint). One shared brush per colour, recoloured live when the theme changes.
- **Fixed colour:** `Coul.Fixe(hex)` or a string starting with `=`: category fills, Windows previews, theme swatches.
- **XAML:** literal hex in `Fenetre.xaml` is rewritten at load into `{DynamicResource C<HEX>}` and recoloured by `PoserCouleursXaml`. Only use hex values that exist in the Noir column below.
- **Category colour:** always `Coul.Rubrique("<page key>")`. **Any other coloured mark:** a `Teinte` constant. Never a hex string.
- **Builders first:** `U.Texte`, `U.Gras`, `U.Titre`, `U.Carte`, `U.Bouton`, `U.Pastille`, `U.Icone`, `U.PastilleRubrique`, `U.Risque`, and `StyleCartes.cs` for colour-card pages.

| Token | Code (Noir value) |
| :-- | :-- |
| `--bg-canvas` | `Coul.Fond` / `Coul.Noir` `#050505` |
| `--bg-subtle` | `Coul.Barre` `#0A0A0A` |
| `--bg-surface` | `Coul.Surface` `#0E0E0E` |
| `--bg-elevated` | `Coul.Carte` `#111111` |
| `--bg-hover` | `Coul.Survol` `#1A1A1A` |
| `--bg-selected` | XAML `#242424` |
| `--border-subtle` | `Coul.Bord` `#1F1F1F` |
| `--border-default` | `Coul.BordMoyen` `#2E2E2E` |
| `--border-control` | XAML `#3D3D3D` |
| `--border-strong` | `Coul.BordFort` `#626262` |
| `--text-primary`, `--accent-solid`, `--focus-ring` | `Coul.Texte` / `Coul.Accent` `#FAFAFA` |
| `--text-nav` | `Coul.Menu` / `Coul.Neutre` / `Coul.Script` `#D4D4D4` |
| `--text-secondary` | `Coul.Sous` `#A3A3A3` |
| `--text-muted` | `Coul.Discret` `#8F8F8F` |
| `--accent-solid-fg` | `#050505` |
| `--success`, `--warning`, `--danger` | `Coul.Vert`, `Coul.Orange`, `Coul.Rouge` (via `Coul.Niveau`) |
| `--danger-fg`, `--danger-bg`, `--danger-border` | XAML `BoutonDanger` |
| `--warning-bg`, `--warning-border` | XAML `BadgeSimulation` |
| `--mark-*`, `--mark-ink` | `Teinte.*` (names in the token comments), `Coul.Encre`; categories through `Coul.Rubrique(key)` |

`Coul.Script` and `Coul.Neutre` are other names of `--text-nav`. The old grey names (`Coul.Bleu`, `Violet`, `Lilas`, `Rose`) were removed on 5 December: use the tokens above.

**Checking:** `node contrast.mjs DESIGN.md` measures section 3 (exit code 1 when a check fails). The checker is not in the repository; it is kept with the project files.

## 6. Journal

### 2026-12-26 · Disk space page: folder tree and extensions

The owner compared the page with WizTree and asked for what was missing: a tree that unfolds, the date, the number of folders, the list by extension.
- **Tree.** The folder list unfolds in place: chevron `E76C` / `E70D` at 10 in `--text-muted` (`--text-primary` on hover), 16 px of indent per level up to the 8th. Choosing a block on the map unfolds the tree down to it, and folds back what the previous block had unfolded. Right and Left arrows do the same from the keyboard.
- **Row.** Still 48 px and two lines, now read as two columns on the right: the share of its folder ("43 %" in `--text-secondary` `--text-xs` over the neutral bar), then the size over the last modification date. A folder's second line is what it holds ("192 508 fichiers · 12 031 dossiers"); its explanation moved to the lock tooltip and to the card at the bottom. "Ouvrir ce dossier" (`E8A3`) shows on the hovered or selected row only: one arrow per row is enough.
- **Extensions.** A third chip next to "Dossiers" and "Plus gros fichiers". Same rows: the square in the colour of its type, the extension, the name Windows gives it, its share of the used space, its size over its number of files. Choosing one dims every other block of the map; the legend filters the list.
- **Widths.** From 900 px of content the list and the map now share 4 to 5 (it was 5 to 7).

### 2026-12-26 · Disk space page (treemap)

The owner asked for an analyser like WizTree inside Tweakium: a new page next to Nettoyage, in `--mark-lavender`.
- **Layout.** Drives in a row of tiles (name, used bar, free space; `--warning` text and bar when less than 10 % is free), then the list on the left and the map on the right (5 to 7), and one card at the bottom that says what the selected item is. Below 900 px of content they share the width in halves and the rows lose their bar, the legend its sizes; below 560 px the map goes above the list.
- **Colour exception.** The map is a chart: its block colours say the **type of file**, not the page. Seven `Teinte` marks in a fixed order (Nvidia green games, coral videos, amber images, mint music, blue programs, orchid archives, slate the rest), always with the named legend, checked for colour blindness (smallest gap between any two: ΔE 6.5, so never colour alone). The page colour stays on the selected drive, the selected row and the progress bar; the bars of the list are neutral. Bars that are read as a value (drive tiles) go through `Coul.P`, so they stay readable in Blanc.
- **Map.** Blocks are filled with the mark colour and written in `--mark-ink`; folders are `--bg-hover` / `--border-default` frames with their name and size in the usual text colours, radius 6 (2 for files), 1 to 3 px gaps. The many tiny files of a folder share one block at half opacity, in the colour of the type that takes the most space there. Hover and selection are an outline in `--text-primary`, never a new colour. Everything the map shows is also in the list, which works with the keyboard.
- **List.** 48 px rows (name in `--text-sm` semi-bold, one line under it, bar, size), lock glyph `E72E` when the item can't be deleted from here. Click selects, double-click or Enter opens, Backspace goes back up.
- **Deleting.** One `BoutonDanger`, always followed by a Tweakium dialog that says what goes and what happens next. Windows, installed programs, games and personal folders are refused, with the reason and a button to the page that handles them.

### 2026-12-08 · Software updates: a list to tick before updating

The owner asked that "Mettre à jour mes logiciels" no longer updates everything at once after a yes/no question, but first shows which programs have an update.
- **Window.** A Tweakium dialog (`FenetreTweakium`, 680 px), in the colour of the update tile (`--mark-amber`): 48 px mark chip, `--text-xl` title with the count, one `--text-secondary` sentence. The list is one card (`U.Carte`, scrolls past 420 px) with 1 px `--border-subtle` separators.
- **Rows.** Checkbox, the program's own icon (catalogue logo, else its icon from Windows, else `E7B8`), the name in `--text-md` semi-bold, its winget id (and "Microsoft Store" when it comes from there) in `--text-muted` `--text-xs`, then on the right the current version in `--text-secondary`, arrow `E72A`, the new version in `--text-primary` semi-bold. A click anywhere on the row ticks it; `--bg-hover` on hover. Programs winget leaves out of "update all" are shown unticked with a one-line hint.
- **Footer.** "Tout cocher" / "Tout décocher" links, "Annuler", and the only filled button (`BoutonAccent`) that says how many programs it will update; it is disabled with "Rien de coché" when nothing is ticked.
- **States.** Searching, nothing to update and the update itself use the existing progress bar and journal; no Windows message box.

### 2026-12-07 · Custom title bar, startup screen and right-click menus

The owner asked for the Windows title bar to go, replaced by one that belongs to the design, then for a cleaner startup screen and a right-click menu of the icon near the clock in the same style.
- **Title bar.** Windows keeps its frame on the left, right and bottom (invisible resize borders, 1 px edge, shadow, rounded corners on Windows 11); only the top of the frame is removed (`WM_NCCALCSIZE`). The bar tells Windows what is under the mouse (`WM_NCHITTEST`): empty parts of the band move the window (drag, double-click, Aero Snap, Win+arrows, shake), the Maximize button is reported as Windows' own so Windows 11 shows its Snap layouts on hover, and the top 8 px resize the window. On Windows 10, Tweakium draws the 1 px top edge (`--border-default`) that Windows no longer draws. The in-app download window gets the same bar on its `--bg-elevated` header; dialogs keep their own small bar with the same Close button.
- **Right-click menus.** The menu of the icon near the clock (logo and version in its header) and the window menu (right-click on the bar, Alt+Space, Shift+right-click on the taskbar button) are drawn by Tweakium instead of Windows Forms and Windows.
- **Startup screen.** No more green Windows progress bar: the logo, the name and version as at the top of the menu, and a thin bar that slides.

### 2026-12-05 · "What's new" window after an update

A Tweakium dialog (`FenetreTweakium`, 840 px) shown once, on the first launch after an update (`app/Nouveautes.cs`); never on a first launch. Asked by the owner: "well designed, not just text".
- **Header:** the update colour (`--mark-azure`, as the update banner) as a 48 px mark chip, a `--text-xl` title, one `--text-secondary` sentence, and the version change drawn as two 6 px boxes: old version bordered (`--border-default`, `--text-secondary`), new version filled (`--mark-azure`, `--mark-ink`).
- **Cards:** one per new feature, in its page's colour (`Coul.Rubrique`): mark chip with its own glyph (else its page's menu glyph), the kind ("Nouveau", "Amélioré") in that colour at `--text-xs`, a `--text-md` name, one sentence. A card that leads to a page is a `Tuile` button (6 % hover, focus ring, arrow `E72A` next to the kind, as on the home tiles that open a page) and opens it at the right category. The main feature is a wider card tinted with its colour (14 % fill, 35 % border, as the page banners). Two columns; a card alone on its row takes the full width.
- **Fixes:** one line each, `--success` tick (it is done), name in `--text-primary`, the rest in `--text-secondary`.
- **Footer:** "Notes complètes sur GitHub" (`BoutonLien`) and "Continuer" (`BoutonAccent`, the only filled button).
- **Motion:** cards enter one after the other (8 px slide and fade, 160 ms, 40 ms apart), off when Windows turns animations off.

### 2026-12-05 · Spacing on the 2 px grid, legacy greys removed

The two small points left after the audit, asked for by the owner.
- **Spacing.** About 70 odd margins and paddings in C# and the XAML (3, 5, 7, 9, 11, 15) now sit on the 2 px grid: gaps 3 → 4, 5 → 6, 7 → 8; card, row and banner padding 9 → 10 (the card token, `U.Carte()`); button padding 9 → 8 (the `Bouton` token, so a filled step button is as tall as the bordered buttons next to it); small "Détails" / "Que faire ?" buttons 12 × 6; status badges 12 × 8. Kept on purpose: the toggle thumb insets (5 and 3, part of the toggle drawing), the accent CTA `22,11`, and 1 px vertical nudges that align a small square with a line of text.
- **Legacy greys.** `Coul.Bleu`, `Coul.Violet`, `Coul.Lilas` and `Coul.Rose` are removed. Info states ("Déjà actif", "Déjà supprimée", PC advice, a harmless Diagnostic lead) use `--text-secondary` (`Coul.Sous`, already how their icons showed); the "on" label of a toggle and "Avec ce réglage" use `--text-primary`; the "work in progress" badge of the menu uses `--text-nav`.

### 2026-12-05 · UI audit, P1 and P2 applied

The owner asked for all of the audit's fixes. Before/after screenshots were taken in CI under the same conditions.

- **One colour per page.** Cards (`Cartes.Carte`), step numbers, main buttons and software-type blocks take `Coul.Rubrique` of their page; the pastel per section (rose, lavender, sky, orchid, mint…) is gone. Actions that only open a Windows tool are plain buttons, so a page keeps one filled call to action. Software types keep their own colour only where no page colour is given.
- **"Détails" without nested cards.** The block has no border (darker `--bg-subtle` only); "Pour qui", "Ce que tu perds" and "Revenir en arrière" are three columns separated by space, title 12 SemiBold in `--text-secondary`, a small glyph (grey; risk colour only for "Ce que tu perds"); "Effet réel" is a line with its icon.
- **No repeated buttons.** The bordered "Détails" on each row became a chevron; on Uninstall each row shows a bin, the full "Désinstaller" button appears on row hover or keyboard focus (its place is kept, nothing moves).
- **Six text sizes** (section 2) and **visible links** (`BoutonLien`).
- **Duplicates.** About: one summary line instead of four tiles that signalled no state, one update button. Diagnostic: "nothing is changed" said once, no warning glyph on a green "Nothing".
- **App logos.** A logo named after the winget id (`engine/icons/Mozilla.Firefox.png`) wins over the site's favicon; Uninstall uses it when the registry gives no icon.
- **Depth and motion.** One shadow, one disabled opacity, radii on 2 / 6 / 8 / 12; progress fill slides instead of resizing; scroll capped at 500 ms; one entrance duration.
- **"Scrollbar in the middle"** was a screenshot artefact (a scaled window saved at its unscaled size), fixed in `Captures.cs`; the app itself always filled the window.
- **Quieter left menu** (the owner chose it from a before / after on 5 December): up to 12 filled squares were visible at once, so the open page did not stand out. Closed pages show their glyph in their colour, the open page alone has the filled square.

Nothing is left open from the audit.

### 2026-12-05 · UI audit, first fixes (P0)

From the `design-kit-ui-audit` report (score 68/100). Three fixes where the state of a setting or a list was misread:

- **Toggle off state.** The off thumb was `--text-nav` (`#D4D4D4`, size 18). In Blanc that grey becomes near black, so an off toggle showed a solid dark square, louder than an on one. Now the off thumb is `--text-muted`, size 14 (as in Windows 11); it grows to 18 in `--accent-solid-fg` when on. Off thumb against its track: 4.2:1 in Noir, about 3.5:1 in Blanc (3:1 needed).
- **Bottom action bar.** The counter ("59 logiciels installés · 23,4 Go") was cut by the buttons: a `WrapPanel` in an `Auto` grid column never wraps. The bar is now a `DockPanel`: the counter keeps its text (max 460 px), the buttons take the rest and wrap to a second line when space runs out.
- **Install page.** "Installer" and "Désinstaller" are disabled (opacity 0.35) while no app is ticked.
- **Home, top area** (the owner disliked it): title, then two tight grey lines (the PC, the hidden settings with a SemiBold link); search, "settings done" line and "Windows undid" line all take the full width of the tiles, one line each (min height 38, padding 16 × 8, 8 px apart). Rule in these lines: *see* = a link (`--text-primary` SemiBold), *act* = a bordered button; no red link, no filled button (the lime tile stays the only filled action). "Windows undid": `--warning` at 8 % as background and 40 % as border, explanation in the tooltip and at the top of the opened list.

Still open from the audit (P1, P2): one colour per page instead of a pastel per section, a quieter left menu (owner to decide), no cards inside cards in "Détails", six text sizes, visible links, duplicates on À propos and Diagnostic, real app icons, progress bar scaled instead of resized.

### 2026-12-05 · Fixes applied

**Contrast and hue**, measured before and after:

| Token · theme | Before | After |
| :-- | :-- | :-- |
| `--success` · Blanc | `#0A8754`: 4.15:1 on canvas, 3.79:1 in its pill | `#01784A`: 5.04:1 on canvas, 4.53:1 in its pill |
| `--warning` · Blanc | `#A14A07`: only 21.8° from danger in hue | `#955400`: 34.5° from danger, 5.38:1 on canvas |
| `--border-strong` · Noir | `#5C5C5C`: 2.82:1 against a card | `#626262`: 3.10:1 |
| `--border-strong` · Blanc | `#9E9E9E`: 2.68:1 against a card | `#939393`: 3.07:1 |

Code: `TableBlanc` and a `RampeBlanc` point in `Apparence.cs`; `Coul.BordFort` and `Fenetre.xaml`.

**Hard-coded colours** (365 hex values, 115 distinct, before):
- All coloured marks now come from the new `Teinte` class: category colours (`Coul.Rubrique`), `Cartes`, home tiles, software types (`TypesLogiciels`, `PageLogiciels`), task progress (`Progression`), Reinstall steps, the update banner, the FPS card and the advanced-settings boxes. Same values: nothing changes on screen.
- `#2E2E2E` and `#5C5C5C` in C# became `Coul.BordMoyen` and `Coul.BordFort`.
- Toast mark: `Coul.Vert` / `Coul.Orange` instead of a second green `#4ADE80` and amber `#FBBF24`.
- Splash screen: `Coul.Barre`, `Coul.Texte`, `Coul.Sous`.
- `Fenetre.xaml`: nine stray greys merged into tokens: `#080808` → `--bg-subtle` (journal), `#141414` → `--bg-elevated` with a `--border-subtle` edge (search box), `#161616` → `--bg-hover` (menu hover, profile panel), `#262626` and `#2A2A2A` → `--border-default`, `#4A4A4A` and `#6B6B6B` → `--border-strong` (hover edges, scrollbar), `#3A3A3A` → `--border-control`, `#BDBDBD` → `--text-nav` (journal text).

Hex strings left in C# on purpose: the conversion tables (`Apparence.cs`), the theme swatches (`Fenetre.cs`), the Windows previews (`Apercus.cs`, right-click menu preview in `PageMenu.cs`) and the `#8A93A6` fallback of `Coul.P` for a missing colour.

**Still open**
- Text sizes outside the scale: `12` (about 34 uses, nearest `--text-xs` 12.5), `14` (about 34) and `14.5` (13) between `--text-md` and `--text-lg`, `16`, `16.5`, `17`, `19`, `22` (headings), `9.5` to `11` (nearest `--text-2xs`).
- Spacing: odd values `3` (about 22 uses), `5` (21), `7` (23), `9` (40), `11`, `13`, `15`, `17`: off the 2 px grid.
- Radius: `1.5`, `2.5`, `3`, `4`, `5`, `9`, `10`, `14` (profile panel) besides the four tokens.
- Three shadows (dialog, profile panel, toast) for one job; three disabled opacities (0.35, 0.4, 0.45); 150, 160 and 170 ms for entrances.
- Legacy grey aliases `Coul.Bleu`, `Coul.Violet`, `Coul.Lilas`, `Coul.Rose` are still used by old code.

### 2026-12-05 · DESIGN.md created from the code (existing project)

Written from `main` `556da27` without changing the app. First measurement: 7 of 174 checks failed (Blanc success, checkbox edge in Noir and Blanc, Blanc warning/danger hue gap), all fixed above. The first inventory missed the colour-card palette (`Cartes`: rose, lavender, orchid) and two software-type colours (pearl, slate); they are now `--mark-*` tokens.

**Suggested next step:** a UI audit of one or two screens with `design-kit-ui-audit`, then the text sizes and spacing above.
