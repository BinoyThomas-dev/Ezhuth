# Changelog

All notable changes to **എഴുത്ത് (Ezhuth)** are documented in this file.

## [1.6.1] - 2026-12-18

### Added

* **Mac-Style Floating Bar & Editor Redesign:** Both `Ezhuth.exe` and `EzhuthEditor.exe` now share a cohesive macOS-inspired design — Lightly rounded corners (Windows 11 DWM + GDI+ rounded region with soft drop shadow), frosted light title bar, macOS-style traffic-light controls (Close, Minimize, Quick Toggle ML/EN with hover glyphs), rounded status pill badge, and a sleeker compact footprint (`~340px` × `56px`).
* **Adjustable Width Without Squeezing:** Drag the left or right edge of the floating bar to widen or narrow it smoothly; minimum width is locked to fit all menu items and buttons comfortably.
* **Standalone Windows Installer (`.exe`) on GitHub Releases:** Added Inno Setup script (`installer/EzhuthSetup.iss`) and updated GitHub Actions to publish **`Ezhuth-Setup-Windows.exe`** alongside `Ezhuth-Windows-Standalone.zip` on every release.

### Fixed

* Fixed Windows console `cp1252` encoding error in `tests/test_ezhuth.py` so GitHub Actions CI passes cleanly.

## [1.6.0] - 2026-12-18

### Added

* **One-Click Auto-Update (`EzhuthUpdater`)** integrated into both `Ezhuth.exe` and `EzhuthEditor.exe` (**Help → Check for Updates...**, system tray menu, and a toggleable 24-hour silent startup check).
* Displays GitHub Release notes directly in an update dialog, downloads the latest `Ezhuth-Windows-Standalone.zip` with a live progress bar, unblocks files (`Unblock-File`), preserves user `snippets.ini` and `dict/custom_words.txt`, and restarts Ezhuth automatically (with automatic UAC elevation if installed in a protected folder).

## [1.5.2] - 2026-12-18

### Fixed

* Fixed **Ezhuth Script (`F1` conjunct)** bug where typing `F1 + . + .` (`ള + ള`) produced `ള്ല` instead of `ള്ള` (e.g., `ഉള്ള`, `കള്ള`, `വെള്ള`), caused by a duplicate `9004646` rule in `MalayalamUnicodeEzhuthScript.ini`.
* Fixed `F1` conjunct backspace counts for `ഴ്ച` (`F1 + > + v`, rule `90062118`) and `ഴ്വ` (`F1 + > + r`, rule `90062114`) so preceding characters are no longer deleted.
* Added automated regression tests covering all 23 `F1` geminate conjuncts plus `ഉള്ള`, `കള്ള`, `വെള്ള`, `കാഴ്ച`, and `ഴ്വ`.

## [1.5.1] - 2026-12-03

### Added

* Set official publisher metadata to **Blue Moon foundation** across assemblies, About dialogs, local Authenticode signing helper (`sign_ezhuth.ps1`), and optional GitHub Actions release signing (`.github/workflows/release.yml`).
* Added `Unblock-File` handling in `install_ezhuth.bat` and `sign_ezhuth.ps1` to prevent Windows Mark-of-the-Web SmartScreen prompts during local setup.

## \[1.5.0\] - 2026-12-03

### Added

* **Offline Malayalam & English Spell, Grammar & Orthography Checker (`F7`)** in Ezhuth Editor with bundled offline dictionaries (`dict/ml_words.txt`, `dict/en_words.txt`, `dict/custom_words.txt`), suffix-aware matching, repeated-word detection, and one-click **Fix All Orthography**.

* **Optional AI Proofread & Grammar Assist** (`Tools → AI Proofread`) supporting local Ollama or user-supplied Gemini API key (100% opt-in, zero telemetry by default).

* **Per-App Language Memory** (`Tools → Per-App Language Memory`) to remember Malayalam vs. English mode per application window.

* **Global Quick Snippets / Text Expander** (`snippets.ini` + `Tools → Quick Snippets...`) with dynamic Malayalam/English date tokens (`{DATE_ML}`, `{DATE_EN}`).

* **One-Click Clean Copy** (`Convert → Clean Copy`) to normalize legacy ZWJ chillus to Unicode 5.1+, remove stray zero-width spaces, and fix punctuation spacing.

* **Live Malayalam Reading/Speaking Time** (`~135 wpm`) in the Editor status bar.

* **Focus Themes** (`View → Focus Theme`: Light, Sepia, Dark), **Export as HTML**, **Print / Save as PDF**, and **On-Screen Quick Keymap (`F12`)**.

## \[1.4.3\] - 2026-12-02

### Fixed

* Fixed blurry text and lagging cursor in Ezhuth Editor by enabling native High-DPI awareness (`SetProcessDPIAware()`) and upgrading the editor control to **`RICHEDIT50W` (`msftedit.dll`)** with a 250 ms debounced word counter.

* Fixed missing Ezhuth icon on the floating bar by rendering `Ezhuth.png` directly on the gradient header and using `.NET 4.0`-safe `Ezhuth.ico` frames.

* Fixed DPI scaling and horizontal shrinking on the floating bar (`-` Minimize and `×` Close buttons) and About dialog.

* Updated `install_ezhuth.bat` to stop running instances before compiling.

### Changed

* Consolidated all Malayalam Unicode keyboards directly under **`Tools → Keyboard`**, removed legacy 4C layouts, and added **Phonetic (Varityper / Mozhi)**, **Malayalam Typewriter (Remington)**, and **GIST / DOE InScript** layouts.

## \[1.3.0\] - 2026-12-02

### Added

* Compact aesthetic custom-themed floating bar matching the Ezhuth icon palette.

* Typeit!-inspired menu organization across both Ezhuth and Ezhuth Editor (including Find & Replace, Alignment, Bold/Italic/Underline, Character Picker, Copy to / Paste from Converter, and Always on Top).

## \[1.2.0\] - 2026-12-01

### Added

* Floating status and menu bar with Minimize/Close controls and synced System Tray icon.

* `Help → About` dialog with MIT Open Source license details, developer credit (**Binoy Thomas / ബിനോയ് തോമസ്**), and clickable LinkedIn link.

* Automated GitHub Actions workflow (`.github/workflows/release.yml`) to run tests and build Windows standalone releases.

### Fixed

* Fixed stuck-`Shift` vowel-sign bug in Script layout (`കെ`, `വെ`, `നെ`, `കേ`, `കൊ`, `കോ`, `കൈ`) using deterministic VK-to-ASCII mapping and live `WM_KEYDOWN`/`WM_KEYUP` Shift tracking.

## \[1.1.0\] - 2026-11-30

### Added

* Custom Ezhuth SVG/ICO icon applied to executables, tray icon, Editor window, and Desktop shortcuts.

* Bundled 4 additional open-source SMC Malayalam font families (**Manjari**, **Gayathri**, **Meera**, **Rachana**) — 25 open-source font files total.

* Ezhuth Editor **Settings** menu with 1-minute initial save prompt and configurable Auto-Save interval.

## \[1.0.0\] - 2026-11-30

### Added

* Initial open-source (MIT License) release of **എഴുത്ത് (Ezhuth)** with Panchami Script & InScript Malayalam Unicode layouts, ASCII ↔ Unicode converter tables, standalone offline Windows installer, and visual keyboard PDF charts.