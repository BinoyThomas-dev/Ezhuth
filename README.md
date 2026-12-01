# എഴുത്ത് (Ezhuth) v1.2 — Open-Source Malayalam & English Typing Utility

**Ezhuth (എഴുത്ത്)** is a 100% open-source (MIT License), standalone Windows typing utility and Unicode editor built as a clean drop-in replacement for **4CLipika**, preserving the exact same **Panchami Script** and **Panchami InScript** Malayalam keyboard layouts and INI file configuration while bundling **25 open-source Malayalam & English fonts** and a custom **Ezhuth** icon.

## What's Included in v1.2
- **Custom Ezhuth Icon Everywhere**: `Ezhuth.ico` (multi-resolution 16–256px generated from `Ezhuth.svg`) is embedded in both `Ezhuth.exe` and `EzhuthEditor.exe`, the system tray icon, Editor window title bar, and Desktop shortcuts.
- **25 Bundled Open-Source Fonts (Offline Ready)**:
  - **Malayalam (13 files across 6 families)**: **Manjari** (Regular, Bold, Thin), **Gayathri** (Regular, Bold, Thin), **Meera** (Regular), **Rachana** (Regular, Bold), **Noto Sans Malayalam** (Regular, Bold), **Noto Serif Malayalam** (Regular, Bold).
  - **English / Latin (12 files across 8 families)**: **Inter** (Regular, Bold, Italic), **Noto Sans** (Regular, Bold), **Noto Serif** (Regular, Bold), **Noto Sans Mono**, **Liberation Sans**, **Liberation Serif**, **DejaVu Sans**, **DejaVu Serif**.
- **Smart Auto-Save & Settings Tab in Ezhuth Editor**:
  - Prompts you to save a newly opened unsaved document **1 minute after opening**.
  - Once saved, automatically saves changes **every 1 minute** by default.
  - Customize the Auto-Save toggle, preset intervals (`1, 2, 5, 10, 15, 30 min`), or exact **Initial Prompt** and **Auto-Save time frame** (`1–60 min`) under **`Settings` → `Auto-Save Settings...`** in the main menu bar (saved automatically to `EzhuthEditor.exe.config`).
- **Standalone Offline Installation & Portable EXE Builder**:
  - **`install_ezhuth.bat`**: Compiles native `Ezhuth.exe` and `EzhuthEditor.exe` (with `Ezhuth.ico` and MIT `AssemblyInfo.cs` metadata) using Windows' built-in `.NET Framework 4.x` `csc.exe`, installs all 25 open-source fonts, creates Desktop shortcuts, installs to `C:\Ezhuth\`, and launches Ezhuth.
  - **`build_exe.bat`**: Compiles portable `Ezhuth.exe` and `EzhuthEditor.exe` directly in the extracted folder without modifying `C:\`.

## Quick Shortcuts
| Shortcut | Action |
|---|---|
| `F2` | Toggle Malayalam / English typing globally |
| `F1` or `F4` | Conjunct prefix dead-key (`900`) in Script layout (e.g., `F1` + `1` + `1` → `ഡ്ഡ`) |
| `Ctrl + Alt + S` | Switch to Malayalam Unicode **Script** layout |
| `Ctrl + Alt + I` | Switch to Malayalam Unicode **InScript** layout |
| `Ctrl + Alt + E` | Switch to **English** Standard QWERTY |
| `Esc` | Reset multi-key composition buffer |
