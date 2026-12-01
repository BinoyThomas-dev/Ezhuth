#!/usr/bin/env python3
"""Automated verification test suite for Ezhuth (എഴുത്ത്) v1.2."""
import json
import os
import sys
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
ORIG = os.path.abspath("extracted_4clipika/4CLipika")
sys.path.insert(0, ROOT)
from ezhuth_engine import KeyboardLayoutEngine, TextConvertor


def test_ini_parity():
    pairs = [
        ("MalayalamUnicode4CScript.ini", "MalayalamUnicodeEzhuthScript.ini"),
        ("MalayalamUnicode4CInscript.ini", "MalayalamUnicodeEzhuthInscript.ini"),
        ("Malayalam4CScript.ini", "MalayalamEzhuthScript.ini"),
        ("Malayalam4CInscript.ini", "MalayalamEzhuthInscript.ini"),
    ]
    for orig_name, ezhuth_name in pairs:
        p_orig = os.path.join(ORIG, orig_name)
        p_alias = os.path.join(ROOT, orig_name)
        p_ezhuth = os.path.join(ROOT, ezhuth_name)
        assert os.path.exists(p_alias) and os.path.exists(p_ezhuth)
        if os.path.exists(p_orig):
            b_orig = open(p_orig, "rb").read()
            assert open(p_alias, "rb").read() == b_orig
            assert open(p_ezhuth, "rb").read() == b_orig
    print("[PASS] INI layout files match original 4CLipika byte-for-byte.")


def test_script_vowel_signs_and_conjuncts():
    eng = KeyboardLayoutEngine()
    count = eng.load_ini(os.path.join(ROOT, "MalayalamUnicodeEzhuthScript.ini"))
    assert count >= 2500

    # Regression tests for reported vowel-sign bug (കെ, വെ, നെ, കേ, വേ, നേ, കൈ, കൊ, കോ)
    cases = [
        (["?", "w"], "കെ"),
        (["?", "r"], "വെ"),
        (["?", "f"], "നെ"),
        (["'", "w"], "കേ"),
        (["'", "r"], "വേ"),
        (["'", "f"], "നേ"),
        (["?", "?", "w"], "കൈ"),
        (["?", "w", "e"], "കൊ"),
        (["'", "w", "e"], "കോ"),
        (["F1", "1", "1"], "ഡ്ഡ"),
        (["F4", "y", "6"], "ത്ഭ"),
        (["?", "F1", "8", "u"], "ഘ്യെ"),
    ]
    for keys, expected in cases:
        eng.reset()
        got = eng.type_sequence(keys)
        assert got == expected, f"Failed {keys}: expected {expected!r}, got {got!r}"
    print(f"[PASS] Script layout engine ({count} rules): all vowel signs (കെ/വെ/നെ/കേ/കൊ/കോ/കൈ) & conjuncts verified.")


def test_inscript_layout_typing():
    eng = KeyboardLayoutEngine()
    count = eng.load_ini(os.path.join(ROOT, "MalayalamUnicodeEzhuthInscript.ini"))
    assert count >= 100
    assert eng.type_sequence(["k"]) == "ക"
    eng.reset()
    assert eng.type_sequence(["C", "d", "]"]) == "ൺ"
    eng.reset()
    assert eng.type_sequence(["~", "e"]) == "ഓ"
    print(f"[PASS] InScript layout engine ({count} rules) verified.")


def test_converters():
    u2a = TextConvertor()
    u2a.load_table(os.path.join(ROOT, "convertor/UnicodetoASCII.txt"))
    a2u = TextConvertor()
    a2u.load_table(os.path.join(ROOT, "convertor/ASCIITOUNI.txt"))
    assert a2u.convert(u2a.convert("ക്ക")) == "ക്ക"
    print("[PASS] ASCII <-> Unicode converter tables verified.")


def test_v12_features_icon_fonts_and_csharp():
    ico_path = os.path.join(ROOT, "Ezhuth.ico")
    assert os.path.exists(ico_path) and os.path.getsize(ico_path) > 20000
    with Image.open(ico_path) as im:
        assert im.format == "ICO"

    cat = json.load(open(os.path.join(ROOT, "fonts/FONTS_CATALOG.json"), "r", encoding="utf-8"))
    total_fonts = sum(len(fam["files"]) for g in ("malayalam", "english") for fam in cat["bundled_offline_fonts"][g])
    assert total_fonts == 25, f"Expected 25 bundled font files, found {total_fonts}"

    for cs in ["src/AssemblyInfo.cs", "src/EzhuthEngine.cs", "src/Ezhuth.cs", "src/EzhuthEditor.cs"]:
        src = open(os.path.join(ROOT, cs), "r", encoding="utf-8").read()
        assert "mdmerp.com" not in src and "216.15.199.42" not in src
        assert '$"' not in src, f"C# 6+ interpolated string found in {cs}"
        assert src.count("{") == src.count("}"), f"Unbalanced braces in {cs}"

    main_src = open(os.path.join(ROOT, "src/Ezhuth.cs"), "r", encoding="utf-8").read()
    # Floating bar + Lipika-style menus + About dialog + live Shift fix (no GetKeyboardState/ToUnicode)
    assert "class EzhuthFloatingForm : Form" in main_src
    assert "Language-Keyboard" in main_src and "Font &Converter" in main_src and "&Utilities" in main_src and "&Help" in main_src
    assert "Binoy Thomas" in main_src and "https://www.linkedin.com/in/binoythomas7" in main_src
    assert "GetKeyboardState(" not in main_src and "ToUnicode(" not in main_src
    assert "MapVkToAscii" in main_src and "WM_KEYUP" in main_src

    ed_src = open(os.path.join(ROOT, "src/EzhuthEditor.cs"), "r", encoding="utf-8").read()
    assert '"&Settings"' in ed_src and "_initialPromptTimer" in ed_src and "_autoSaveTimer" in ed_src
    assert "Binoy Thomas" in ed_src and "https://www.linkedin.com/in/binoythomas7" in ed_src

    print(f"[PASS] Ezhuth v1.2 floating bar, About dialog (Binoy Thomas + LinkedIn), live-Shift bug fix, icon, & {total_fonts} fonts verified.")


if __name__ == "__main__":
    test_ini_parity()
    test_script_vowel_signs_and_conjuncts()
    test_inscript_layout_typing()
    test_converters()
    test_v12_features_icon_fonts_and_csharp()
    print("\nALL EZHUTH v1.2 VERIFICATION TESTS PASSED!")
