<p align="center">
  <img src="Ezhuth.png" alt="Ezhuth (എഴുത്ത്) Icon" width="128" />
</p>

<h1 align="center">എഴുത്ത് (Ezhuth)</h1>
<p align="center">
  <strong>Open-Source Malayalam &amp; English Typing Utility and Unicode Editor for Windows</strong><br/>
  Developed by <a href="https://www.linkedin.com/in/binoythomas7">Binoy Thomas (ബിനോയ് തോമസ്)</a> &bull; MIT License
</p>

---

## Overview
**Ezhuth (എഴുത്ത്)** is a 100% free, open-source, standalone Windows typing utility and Unicode editor supporting **Panchami Script** and **Panchami InScript** Malayalam keyboard layouts, legacy ASCII ↔ Unicode conversion, and **25 bundled open-source Malayalam & English fonts**.

## Key Features
- **Floating Status & Menu Bar**: Compact always-on-top bar (`File | Language-Keyboard | Font Converter | Utilities | Help`) with Minimize/Close controls and synced System Tray icon.
- **Panchami Script & InScript Layouts**: 2,544+ Unicode Script rules (`F1`/`F4` conjunct dead-key) and 118+ InScript rules, plus legacy ASCII DTP layouts.
- **Ezhuth Unicode Editor**: Built-in font switcher, ASCII ↔ Unicode converter, word/character counter, and **Smart Auto-Save** (prompts to save 1 minute after opening, then auto-saves every 1 minute — customizable under `Settings → Auto-Save Settings`).
- **25 Bundled Open-Source Fonts (Offline Ready)**:
  - **Malayalam (6 families, 13 files)**: Manjari, Gayathri, Meera, Rachana, Noto Sans Malayalam, Noto Serif Malayalam
  - **English (8 families, 12 files)**: Inter, Noto Sans, Noto Serif, Noto Sans Mono, Liberation Sans, Liberation Serif, DejaVu Sans, DejaVu Serif
- **Zero Telemetry & Standalone**: Works completely offline with no license servers or background tracking.

## Download & Install (Windows)
1. Download the latest `Ezhuth-Windows-Standalone.zip` from the **Releases** page (or clone this repository).
2. Extract the ZIP folder anywhere on your PC.
3. Double-click **`install_ezhuth.bat`** to install to `C:\Ezhuth\`, register all 25 open-source fonts, create Desktop shortcuts, and launch Ezhuth.
   - Prefer portable mode? Run **`build_exe.bat`** to build `Ezhuth.exe` and `EzhuthEditor.exe` inside the extracted folder without touching `C:\`.

## Keyboard Shortcuts
| Shortcut | Action |
|---|---|
| `F2` | Toggle Malayalam / English globally |
| `F1` or `F4` | Script conjunct prefix key (press before two consonants, e.g. `F1` + `1` + `1` → `ഡ്ഡ`) |
| `Ctrl + Alt + S` | Switch to Malayalam Unicode **Script** |
| `Ctrl + Alt + I` | Switch to Malayalam Unicode **InScript** |
| `Ctrl + Alt + E` | Switch to **English** (Standard QWERTY) |
| `Esc` | Reset multi-key composition buffer |

## License
- **Software**: [MIT License](LICENSE) — Copyright © 2026 Binoy Thomas
- **Bundled Fonts**: SIL Open Font License 1.1 (SMC Manjari, Gayathri, Meera; Google Noto; Inter; Liberation), GPLv3+ with Font Exception (SMC Rachana), Bitstream Vera (DejaVu).
