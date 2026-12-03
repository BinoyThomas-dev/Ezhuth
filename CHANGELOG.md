# Changelog

All notable changes to **എഴുത്ത് (Ezhuth)** are documented in this file.

## [1.5.0] - 2026-12-03
### Added
- **Offline Malayalam & English Spell, Grammar & Orthography Checker (`F7`)** in Ezhuth Editor with bundled offline dictionaries (`dict/ml_words.txt`, `dict/en_words.txt`, `dict/custom_words.txt`), suffix-aware matching, repeated-word detection, and one-click **Fix All Orthography**.
- **Optional AI Proofread & Grammar Assist** (`Tools → AI Proofread`) supporting local Ollama or user-supplied Gemini API key (100% opt-in, zero telemetry by default).
- **Per-App Language Memory** (`Tools → Per-App Language Memory`) to remember Malayalam vs. English mode per application window.
- **Global Quick Snippets / Text Expander** (`snippets.ini` + `Tools → Quick Snippets...`) with dynamic Malayalam/English date tokens (`{DATE_ML}`, `{DATE_EN}`).
- **One-Click Clean Copy** (`Convert → Clean Copy`) to normalize legacy ZWJ chillus to Unicode 5.1+, remove stray zero-width spaces, and fix punctuation spacing.
- **Live Malayalam Reading/Speaking Time** (`~135 wpm`) in the Editor status bar.
- **Focus Themes** (`View → Focus Theme`: Light, Sepia, Dark), **Export as HTML**, **Print / Save as PDF**, and **On-Screen Quick Keymap (`F12`)**.

## [1.4.3] - 2026-12-02
### Fixed
- Fixed blurry text and lagging cursor in Ezhuth Editor by enabling native High-DPI awareness (`SetProcessDPIAware()`) and upgrading the editor control to **`RICHEDIT50W` (`msftedit.dll`)** with a 250 ms debounced word counter.
- Fixed missing Ezhuth icon on the floating bar by rendering `Ezhuth.png` directly on the gradient header and using `.NET 4.0`-safe `Ezhuth.ico` frames.
- Fixed DPI scaling and horizontal shrinking on the floating bar (`-` Minimize and `×` Close buttons) and About dialog.
- Updated `install_ezhuth.bat` to stop running instances before compiling.

### Changed
- Consolidated all Malayalam Unicode keyboards directly under **`Tools → Keyboard`**, removed legacy 4C layouts, and added **Phonetic (Varityper / Mozhi)**, **Malayalam Typewriter (Remington)**, and **GIST / DOE InScript** layouts.

## [1.3.0] - 2026-12-02
### Added
- Compact aesthetic custom-themed floating bar matching the Ezhuth icon palette.
- Typeit!-inspired menu organization across both Ezhuth and Ezhuth Editor (including Find & Replace, Alignment, Bold/Italic/Underline, Character Picker, Copy to / Paste from Converter, and Always on Top).

## [1.2.0] - 2026-12-01
### Added
- Floating status and menu bar with Minimize/Close controls and synced System Tray icon.
- `Help → About` dialog with MIT Open Source license details, developer credit (**Binoy Thomas / ബിനോയ് തോമസ്**), and clickable LinkedIn link.
- Automated GitHub Actions workflow (`.github/workflows/release.yml`) to run tests and build Windows standalone releases.

### Fixed
- Fixed stuck-`Shift` vowel-sign bug in Script layout (`കെ`, `വെ`, `നെ`, `കേ`, `കൊ`, `കോ`, `കൈ`) using deterministic VK-to-ASCII mapping and live `WM_KEYDOWN`/`WM_KEYUP` Shift tracking.

## [1.1.0] - 2026-11-30
### Added
- Custom Ezhuth SVG/ICO icon applied to executables, tray icon, Editor window, and Desktop shortcuts.
- Bundled 4 additional open-source SMC Malayalam font families (**Manjari**, **Gayathri**, **Meera**, **Rachana**) — 25 open-source font files total.
- Ezhuth Editor **Settings** menu with 1-minute initial save prompt and configurable Auto-Save interval.

## [1.0.0] - 2026-11-30
### Added
- Initial open-source (MIT License) release of **എഴുത്ത് (Ezhuth)** with Panchami Script & InScript Malayalam Unicode layouts, ASCII ↔ Unicode converter tables, standalone offline Windows installer, and visual keyboard PDF charts.
