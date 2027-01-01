#!/usr/bin/env python3
"""Automated verification test suite for Ezhuth (എഴുത്ത്) v1.4."""
import json
import os
import sys
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
sys.path.insert(0, ROOT)
from ezhuth_engine import KeyboardLayoutEngine, TextConvertor


def test_consolidated_keyboards():
    # Ensure 4C legacy INI files are removed
    for legacy in ["MalayalamUnicode4CScript.ini", "MalayalamUnicode4CInscript.ini", "Malayalam4CScript.ini", "Malayalam4CInscript.ini"]:
        assert not os.path.exists(os.path.join(ROOT, legacy)), f"Legacy file should be removed: {legacy}"

    # 1. Script (Panchami)
    eng = KeyboardLayoutEngine()
    c_scr = eng.load_ini(os.path.join(ROOT, "MalayalamUnicodeEzhuthScript.ini"))
    assert c_scr >= 2500
    for keys, exp in [(["?", "w"], "കെ"), (["?", "r"], "വെ"), (["?", "f"], "നെ"), (["F1", "1", "1"], "ഡ്ഡ")]:
        eng.reset()
        assert eng.type_sequence(keys) == exp

    # 2. InScript (ISM)
    c_ins = eng.load_ini(os.path.join(ROOT, "MalayalamUnicodeEzhuthInscript.ini"))
    assert c_ins >= 100
    eng.reset()
    assert eng.type_sequence(["k"]) == "ക"
    eng.reset()
    assert eng.type_sequence(["C", "d", "]"]) == "ൺ"

    # 3. Phonetic (Varityper / Mozhi)
    c_pho = eng.load_ini(os.path.join(ROOT, "MalayalamUnicodeEzhuthPhonetic.ini"))
    assert c_pho >= 800
    eng.reset()
    assert eng.type_sequence(["k", "a"]) == "ക"
    eng.reset()
    assert eng.type_sequence(["m", "a", "l", "a", "y", "a", "a", "L", "a", "M"]) == "മലയാളം"
    eng.reset()
    assert eng.type_sequence(["k", "e"]) == "കെ"

    # 4. Malayalam Typewriter
    c_tw = eng.load_ini(os.path.join(ROOT, "MalayalamUnicodeEzhuthTypewriter.ini"))
    assert c_tw >= 90
    eng.reset()
    assert eng.type_sequence(["u"]) == "ക"

    # 5. GIST / DOE InScript
    c_gist = eng.load_ini(os.path.join(ROOT, "MalayalamUnicodeEzhuthGist.ini"))
    assert c_gist >= 95
    eng.reset()
    assert eng.type_sequence(["k"]) == "ക"
    eng.reset()
    assert eng.type_sequence(["v", "d", "]"]) == "ൻ"

    print(f"[PASS] All 5 consolidated Unicode keyboards verified (Script={c_scr}, InScript={c_ins}, Phonetic={c_pho}, Typewriter={c_tw}, GIST={c_gist}).")


def test_converters():
    u2a = TextConvertor()
    u2a.load_table(os.path.join(ROOT, "convertor/UnicodetoASCII.txt"))
    a2u = TextConvertor()
    a2u.load_table(os.path.join(ROOT, "convertor/ASCIITOUNI.txt"))
    assert a2u.convert(u2a.convert("ക്ക")) == "ക്ക"
    print("[PASS] ASCII <-> Unicode converter tables verified.")


def test_v14_fixes_icon_dpi_richedit50w_and_csharp():
    ico_path = os.path.join(ROOT, "Ezhuth.ico")
    png_path = os.path.join(ROOT, "Ezhuth.png")
    assert os.path.exists(ico_path) and os.path.exists(png_path)
    with Image.open(ico_path) as im:
        assert im.format == "ICO"
        # Ensure .NET 4.0-safe sizes (max 64x64 BMP frames, no 256px PNG frame)
        assert max(im.size) <= 64

    cat = json.load(open(os.path.join(ROOT, "fonts/FONTS_CATALOG.json"), "r", encoding="utf-8"))
    total_fonts = sum(len(fam["files"]) for g in ("malayalam", "english") for fam in cat["bundled_offline_fonts"][g])
    assert total_fonts == 25

    for cs in ["src/AssemblyInfo.cs", "src/EzhuthEngine.cs", "src/EzhuthFeatures.cs", "src/Ezhuth.cs", "src/EzhuthEditor.cs"]:
        src = open(os.path.join(ROOT, cs), "r", encoding="utf-8").read()
        assert "mdmerp.com" not in src and "216.15.199.42" not in src
        assert '$"' not in src, f"C# 6+ interpolated string found in {cs}"
        assert src.count("{") == src.count("}"), f"Unbalanced braces in {cs}"

    main_src = open(os.path.join(ROOT, "src/Ezhuth.cs"), "r", encoding="utf-8").read()
    assert "SetProcessDPIAware" in main_src
    assert "DrawImage(_logoImage" in main_src
    assert "EzhuthPhonetic" in main_src and "EzhuthTypewriter" in main_src and "EzhuthGist" in main_src
    assert "4CScript" not in main_src and "4CInscript" not in main_src

    ed_src = open(os.path.join(ROOT, "src/EzhuthEditor.cs"), "r", encoding="utf-8").read()
    assert "SetProcessDPIAware" in ed_src
    assert "RICHEDIT50W" in ed_src and "msftedit.dll" in ed_src
    assert "_statsDebounceTimer" in ed_src

    feat_src = open(os.path.join(ROOT, "src/EzhuthFeatures.cs"), "r", encoding="utf-8").read()
    assert "class EzhuthUpdater" in feat_src
    assert "api.github.com/repos/BinoyThomas-dev/Ezhuth/releases/latest" in feat_src
    assert "Unblock-File" in feat_src and "snippets.ini" in feat_src
    assert "EzhuthUpdater.CheckNowAsync" in main_src and "EzhuthUpdater.CheckOnStartupAsync" in main_src
    assert "EzhuthUpdater.CheckNowAsync" in ed_src

    assert "DwmSetWindowAttribute" in main_src and "ApplyRoundedRegion" in main_src
    assert "WM_NCHITTEST" in main_src and "HTLEFT" in main_src and "HTRIGHT" in main_src
    assert "DrawTrafficDot" in main_src and "DrawTrafficDot" in ed_src and "OnMacHeaderPaint" in ed_src
    iss_path = os.path.join(ROOT, "installer/EzhuthSetup.iss")
    assert os.path.exists(iss_path), "Inno Setup script missing"
    iss_src = open(iss_path, "r", encoding="utf-8-sig").read()
    assert "Blue Moon foundation" in iss_src and "Ezhuth-Setup-Windows" in iss_src
    wf_src = open(os.path.join(ROOT, ".github/workflows/release.yml"), "r", encoding="utf-8").read()
    assert "Ezhuth-Setup-Windows.exe" in wf_src and "EzhuthSetup.iss" in wf_src

    assert "class DocxExporter" in feat_src and "class EzhuthUiState" in feat_src
    assert "SetMiniPillMode" in main_src and "ShowClipboardHistoryDialog" in main_src and "SetToggleShortcutKey" in main_src
    assert "ExportAsDocx" in ed_src and "ShowTeleprompterMode" in ed_src and "CheckCrashRecovery" in ed_src
    assert os.path.exists(os.path.join(ROOT, "packaging/winget/BlueMoonFoundation.Ezhuth.yaml"))

    ml_dict = [l.strip() for l in open(os.path.join(ROOT, "dict/ml_words.txt"), "r", encoding="utf-8") if l.strip() and not l.startswith("#")]
    assert len(ml_dict) >= 70000, f"Expected full mlmorph lexicon (>=70k words), got {len(ml_dict)}"
    assert os.path.exists(os.path.join(ROOT, "dict/MLMORPH_LICENSE.txt"))

    assert os.path.exists(os.path.join(ROOT, "packaging/msix/AppxManifest.xml"))
    assert os.path.exists(os.path.join(ROOT, "packaging/msix/build_msix.ps1"))
    assert os.path.exists(os.path.join(ROOT, "packaging/msix/Assets/StoreLogo.png"))
    assert "STORE_BUILD" in main_src and "STORE_BUILD" in ed_src
    assert "Ezhuth-Store.msix" in wf_src

    assert "IsTrustedGitHubUrl" in feat_src and "VerifySha256IfAvailable" in feat_src
    assert "Blocked unsafe archive path traversal" in feat_src
    assert "SetDefaultDllDirectories" in main_src and "SetDefaultDllDirectories" in ed_src
    assert "SHA256SUMS.txt" in wf_src
    assert "Santhosh Thottingal" in main_src and "Swathanthra Malayalam Computing" in main_src
    assert "Santhosh Thottingal" in ed_src and "Swathanthra Malayalam Computing" in ed_src

    print(f"[PASS] Ezhuth v1.4 DPI awareness, RICHEDIT50W anti-lag/anti-blur, direct PNG header icon, & {total_fonts} fonts verified.")



def test_script_f1_conjuncts_regression():
    """Regression tests for v1.5.2 F1 conjunct fixes (ള്ള, ഴ്ച, ഴ്വ, and all 23 geminates)."""
    eng = KeyboardLayoutEngine()
    eng.load_ini(os.path.join(ROOT, "MalayalamUnicodeEzhuthScript.ini"))

    # Direct conjunct & real Malayalam word checks
    cases = [
        (["F1", ".", "."], "ള്ള"),
        (["P", "F1", ".", "."], "ഉള്ള"),
        (["w", "F1", ".", "."], "കള്ള"),
        (["?", "r", "F1", ".", "."], "വെള്ള"),
        (["w", "e", "F1", ">", "v"], "കാഴ്ച"),
        (["w", "F1", ">", "r"], "കഴ്വ"),
    ]
    for keys, expected in cases:
        eng.reset()
        actual = eng.type_sequence(keys)
        assert actual == expected, f"Keys {keys} produced {actual!r}, expected {expected!r}"

    # Verify all 23 F1 geminate conjuncts (F1 + X + X == C + virama + C)
    geminates = [
        (".", "ള"), ("/", "ശ"), ("1", "ഡ"), ("2", "ട"), ("b", "ബ"),
        ("c", "ഞ"), ("d", "ദ"), ("f", "ന"), ("g", "ണ"), ("h", "മ"),
        ("i", "ല"), ("j", "ഗ"), ("n", "പ"), ("p", "ജ"), ("r", "വ"),
        ("s", "സ"), ("t", "ര"), ("u", "യ"), ("v", "ച"), ("w", "ക"),
        ("x", "റ"), ("y", "ത"), ("~", "ങ"),
    ]
    for key, ch in geminates:
        eng.reset()
        actual = eng.type_sequence(["F1", key, key])
        expected = ch + "്" + ch
        assert actual == expected, f"Geminate F1+{key}+{key} produced {actual!r}, expected {expected!r}"

    print(f"[PASS] All {len(geminates)} F1 geminates + lla/zhcha/zhva conjunct regression tests verified.")


if __name__ == "__main__":
    test_consolidated_keyboards()
    test_script_f1_conjuncts_regression()
    test_converters()
    test_v14_fixes_icon_dpi_richedit50w_and_csharp()
    print("\nALL EZHUTH v1.8.0 VERIFICATION TESTS PASSED!")
