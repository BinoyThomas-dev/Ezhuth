# Contributing to എഴുത്ത് (Ezhuth)

Thank you for your interest in contributing to **Ezhuth (എഴുത്ത്)**!

## Ways to Contribute
- **Report typing bugs or layout edge cases**: Open an Issue specifying the layout (`Script` or `InScript`), the exact keystrokes pressed, the output you got, and the expected Malayalam Unicode output.
- **Improve keyboard rules**: Edit `MalayalamUnicodeEzhuthScript.ini` or `MalayalamUnicodeEzhuthInscript.ini` and add a test case to `tests/test_ezhuth.py`.
- **Add open-source fonts**: Only fonts under open-source licenses (SIL OFL 1.1, GPLv3+ with Font Exception, Apache 2.0, or Public Domain) can be bundled in `fonts/`.

## Running Tests Locally
```bash
python tests/test_ezhuth.py
```

## Building on Windows
Run `build_exe.bat` to compile `Ezhuth.exe` and `EzhuthEditor.exe` locally with Windows' built-in `.NET Framework 4.x` compiler.
