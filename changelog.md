# Changelog

All notable changes to **എഴുത്ത് (Ezhuth)** are documented in this file.

## [1.8.0] - 2027-01-01

### Added

* **Microsoft Store MSIX Packaging (`Ezhuth-Store.msix`):** Added `packaging/msix/AppxManifest.xml`, 7 Store tile PNG assets, `packaging/msix/build_msix.ps1`, and `STORE_SUBMISSION_GUIDE.md`. GitHub Actions now automatically compiles a Store-compliant MSIX package (`/define:STORE_BUILD`) alongside `Ezhuth-Setup-Windows.exe` and `Ezhuth-Windows-Standalone.zip`.
* **Store-Safe Writable Paths:** User `snippets.ini` and `custom_words.txt` now initialize and save in `%LOCALAPPDATA%\Ezhuth\` (seeded from bundled defaults on first run) so MSIX installs never hit read-only directory errors.
* **Store Compliance Guard (`STORE_BUILD`):**
* **Security Hardening:** Added strict HTTPS & GitHub host allow-listing (`IsTrustedGitHubUrl`), SHA-256 checksum verification (`SHA256SUMS.txt`), Zip-Slip path-traversal protection during auto-update extraction, `SetDefaultDllDirectories` DLL-hijacking protection, `LaunchFile`/`LaunchLocal` path containment checks, XML-escaped MSIX manifest patching, and automated `SHA256SUMS.txt` publishing in GitHub Actions. Hides the third-party GitHub self-updater inside Microsoft Store MSIX builds while keeping One-Click Auto-Update enabled in GitHub `.exe`/ZIP releases.

## [1.7.2] - 2026-12-30

### Fixed

* **Normal Window Layering (No Longer Always-on-Top by Default):** Disabled forced `TopMost` on the Ezhuth floating bar and child dialogs so other Windows apps open cleanly above Ezhuth. Users who want the bar pinned on top can still toggle **Tools → Always on Top** (saved in `ui_state.ini`).
* **Weekly Auto-Update Check:** Changed automatic startup update checks to run once every **7 days** (manual **Help → Check for Updates...** still checks immediately anytime).
* **About Dialog Close Button Alignment:** Replaced the misaligned Close button row with a docked bottom footer bar and crisp right-aligned Close button in both `Ezhuth.exe` and `EzhuthEditor.exe`.

### Added

* **Windows Notepad Alternative Features (`EzhuthEditor.exe`):**
  * Instant startup by loading the 75,017-word `mlmorph` dictionary asynchronously in the background.
  * Command-line file opening (`EzhuthEditor.exe "file.txt"`) and drag-and-drop file opening.
  * Classic Notepad shortcuts: **Go To Line (`Ctrl+G`)**, **Insert Time/Date (`F5`)**, **Format → Word Wrap**, and live **`Ln X, Col Y | UTF-8`** status bar indicator.
  * Optional Windows Explorer integration in `Ezhuth-Setup-Windows.exe`: **"Edit with Ezhuth Editor"** right-click menu and optional `.txt` file association.

## [1.7.1] - 2026-12-30

### Added

* **Complete Offline Malayalam Spell Checker (`mlmorph` Lexicon):** Expanded `dict/ml_words.txt` from 267 words to **75,017 Malayalam root words** sourced from the MIT-licensed **[mlmorph](https://github.com/smc/mlmorph)** lexicon (`dict/MLMORPH_LICENSE.txt` included).
* **Malayalam Morphological & Sandhi Analyzer + Fast Suggestions:** Upgraded `SpellGrammarChecker` with `-ം` / `-ട്` sandhi restoration, multi-pass enclitic/case/verb inflection stripping, compound-word recognition, and first-character bucketed Levenshtein suggestions for instant offline spell checking.
* **Credits in About Dialogs:** Added explicit spell-checker credit to **Santhosh Thottingal and the Swathanthra Malayalam Computing (SMC) community** with a clickable link to `https://github.com/smc/mlmorph` in both `Ezhuth.exe` and `EzhuthEditor.exe`.

## [1.7.0] - 2026-12-30

### Added

* **Remember Position, Width & Compact Mini-Pill Mode (`Ezhuth.exe`):** Persists the floating bar's last screen position, resized width, toggle key, and Mini-Pill state in `%LOCALAPPDATA%\Ezhuth\ui_state.ini`. Double-click the floating bar header (or use **File → Compact Mini-Pill Mode**) to collapse to a sleek `~178 × 32 px` pill and expand back anytime.
* **Interactive Toggle Shortcut Switcher:** Switch between `F2`, `Scroll Lock`, `Caps Lock`, and `F8` directly from **Tools → Toggle Shortcut Key** without editing config files.
* **Smart Malayalam Clipboard History:** Tracks the last 15 copied items (**Convert → Smart Malayalam Clipboard History...** and tray menu) with one-click **Copy Clean Unicode**, **Copy Legacy ASCII (ML-TT)**, or **Copy Original**.
* **Native Word (`.docx`) Export (`EzhuthEditor.exe`):** Export clean Malayalam & English Unicode Word documents (**File → Export as Word (.docx)...**) with zero external dependencies.
* **Auto-Scrolling Teleprompter Mode (`F11`):** Full-screen dark reading view (**View → Teleprompter Mode...**) with `Space` Play/Pause, adjustable scrolling speed (`↑`/`↓`), font size (`A-`/`A+`), and a reading focus guide.
* **Automatic Crash Recovery:** Snapshots unsaved drafts to `%LOCALAPPDATA%\Ezhuth\recovery.rtf` and offers one-click recovery on next launch after an unexpected close.
* **Winget Packaging Manifests:** Added `packaging/winget/` templates for submitting `BlueMoonFoundation.Ezhuth` to `winget-pkgs`.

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