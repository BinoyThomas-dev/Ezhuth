// Ezhuth (എഴുത്ത്) - Open Source Malayalam & English Typing Utility
// Copyright (c) 2026 Ezhuth Open Source Project (MIT License)
// Shared INI Layout Engine & ASCII<->Unicode Converter (C# 5 / .NET Framework 4.0 compatible)

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Ezhuth
{
    public class LayoutRuleResult
    {
        public int Backspaces;
        public string OutputText;
        public bool AppendStateMarker500;
        public bool Matched;

        public LayoutRuleResult()
        {
            Backspaces = 0;
            OutputText = string.Empty;
            AppendStateMarker500 = false;
            Matched = false;
        }
    }

    public class BaseConfig
    {
        public Dictionary<string, List<string>> Languages = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> HelpPaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> ConverterItems = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public List<KeyValuePair<string, string>> BundledFonts = new List<KeyValuePair<string, string>>();
        public string Caption = "Ezhuth (എഴുത്ത്)";
        public string Subtitle = "Open Source Malayalam & English Typing Utility";

        public static BaseConfig Load(string baseIniPath)
        {
            BaseConfig cfg = new BaseConfig();
            if (!File.Exists(baseIniPath)) return cfg;

            string section = string.Empty;
            string[] lines = File.ReadAllLines(baseIniPath, Encoding.UTF8);
            foreach (string raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("'")) continue;
                if (line.StartsWith("[") && line.EndsWith("]"))
                {
                    section = line.Substring(1, line.Length - 2).Trim();
                    continue;
                }

                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string key = line.Substring(0, eq).Trim();
                string val = line.Substring(eq + 1).Trim();

                if (string.Equals(section, "Language", StringComparison.OrdinalIgnoreCase))
                {
                    if (val.StartsWith("exit", StringComparison.OrdinalIgnoreCase)) continue;
                    string[] parts = val.Split('=');
                    if (parts.Length >= 2)
                    {
                        string lang = parts[0].Trim();
                        string[] layouts = parts[1].Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                        List<string> list = new List<string>();
                        foreach (string l in layouts) list.Add(l.Trim());
                        cfg.Languages[lang] = list;
                    }
                }
                else if (string.Equals(section, "Helppath", StringComparison.OrdinalIgnoreCase))
                {
                    if (val.StartsWith("exit", StringComparison.OrdinalIgnoreCase)) continue;
                    string[] parts = val.Split('=');
                    if (parts.Length >= 2) cfg.HelpPaths[parts[0].Trim()] = parts[1].Trim();
                }
                else if (string.Equals(section, "convertoritems", StringComparison.OrdinalIgnoreCase))
                {
                    if (val.StartsWith("exit", StringComparison.OrdinalIgnoreCase)) continue;
                    string[] parts = val.Split('=');
                    if (parts.Length >= 2) cfg.ConverterItems[parts[0].Trim()] = parts[1].Trim();
                }
                else if (string.Equals(section, "Fonts", StringComparison.OrdinalIgnoreCase))
                {
                    if (val.StartsWith("exit", StringComparison.OrdinalIgnoreCase)) continue;
                    string[] parts = val.Split('=');
                    if (parts.Length >= 3)
                    {
                        cfg.BundledFonts.Add(new KeyValuePair<string, string>(parts[0].Trim(), parts[1].Trim()));
                    }
                }
                else if (string.Equals(section, "USER", StringComparison.OrdinalIgnoreCase))
                {
                    if (string.Equals(key, "Caption", StringComparison.OrdinalIgnoreCase)) cfg.Caption = val;
                    if (string.Equals(key, "cap1", StringComparison.OrdinalIgnoreCase)) cfg.Subtitle = val;
                }
            }
            return cfg;
        }
    }

    public class KeyboardLayoutEngine
    {
        private readonly Dictionary<string, int[]> _rules = new Dictionary<string, int[]>();
        private readonly List<string> _history = new List<string>();
        private const int MaxHistory = 10;
        public string LayoutName { get; private set; }
        public bool IsUnicodeMode { get; private set; }
        public int RuleCount { get { return _rules.Count; } }

        public KeyboardLayoutEngine()
        {
            LayoutName = "English";
            IsUnicodeMode = true;
        }

        public static string ReadIniTextAuto(string path)
        {
            byte[] raw = File.ReadAllBytes(path);
            if (raw.Length >= 2 && raw[0] == 0xFF && raw[1] == 0xFE)
                return Encoding.Unicode.GetString(raw, 2, raw.Length - 2);
            if (raw.Length >= 2 && raw[0] == 0xFE && raw[1] == 0xFF)
                return Encoding.BigEndianUnicode.GetString(raw, 2, raw.Length - 2);
            if (raw.Length >= 3 && raw[0] == 0xEF && raw[1] == 0xBB && raw[2] == 0xBF)
                return Encoding.UTF8.GetString(raw, 3, raw.Length - 3);
            return Encoding.UTF8.GetString(raw);
        }

        public bool LoadIni(string iniPath, string layoutName, bool unicodeMode)
        {
            _rules.Clear();
            ResetBuffer();
            LayoutName = layoutName;
            IsUnicodeMode = unicodeMode;

            if (!File.Exists(iniPath)) return false;

            string text = ReadIniTextAuto(iniPath);
            string[] lines = text.Split(new string[] { "\r\n", "\n" }, StringSplitOptions.None);
            bool inConsonent = false;

            foreach (string raw in lines)
            {
                string line = raw.Trim().Trim('\uFEFF', '\u200B');
                if (line.Length == 0 || line.StartsWith("'") || line.StartsWith(";")) continue;

                if (line.StartsWith("[") && line.EndsWith("]"))
                {
                    string sec = line.Substring(1, line.Length - 2).Trim();
                    inConsonent = string.Equals(sec, "Consonent", StringComparison.OrdinalIgnoreCase);
                    continue;
                }
                if (!inConsonent) continue;

                int firstEq = line.IndexOf('=');
                if (firstEq <= 0) continue;
                string rest = line.Substring(firstEq + 1).Trim();
                if (rest.Equals("exit", StringComparison.OrdinalIgnoreCase)) break;

                int secondEq = rest.IndexOf('=');
                if (secondEq <= 0) continue;

                string keySeq = rest.Substring(0, secondEq).Trim();
                string rhs = rest.Substring(secondEq + 1).Trim();
                if (keySeq.Length == 0 || rhs.Length == 0) continue;

                string[] codeParts = rhs.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                List<int> codes = new List<int>();
                bool valid = true;
                foreach (string cp in codeParts)
                {
                    int val;
                    if (int.TryParse(cp.Trim(), out val)) codes.Add(val);
                    else { valid = false; break; }
                }
                if (valid && codes.Count > 0)
                {
                    _rules[keySeq] = codes.ToArray();
                }
            }
            return _rules.Count > 0;
        }

        public void ResetBuffer()
        {
            _history.Clear();
        }

        public void PushDeadKey900()
        {
            PushToken("900");
        }

        private void PushToken(string token)
        {
            _history.Add(token);
            while (_history.Count > MaxHistory)
                _history.RemoveAt(0);
        }

        public LayoutRuleResult ProcessAsciiKey(int asciiCode)
        {
            LayoutRuleResult res = new LayoutRuleResult();
            if (asciiCode == 27) // ESC resets buffer
            {
                ResetBuffer();
                return res;
            }
            if (asciiCode == 8) // Backspace pops last token
            {
                if (_history.Count > 0) _history.RemoveAt(_history.Count - 1);
                return res;
            }

            PushToken(asciiCode.ToString());

            // Longest-suffix match against [Consonent] rules (matching 4CLipika 10-slot rolling buffer)
            int[] matchedCodes = null;
            for (int start = 0; start < _history.Count; start++)
            {
                StringBuilder sb = new StringBuilder();
                for (int i = start; i < _history.Count; i++) sb.Append(_history[i]);
                string candidate = sb.ToString();
                int[] found;
                if (_rules.TryGetValue(candidate, out found))
                {
                    matchedCodes = found;
                    break;
                }
            }

            if (matchedCodes == null) return res;

            res.Matched = true;
            StringBuilder outSb = new StringBuilder();
            foreach (int code in matchedCodes)
            {
                if (code == 8)
                {
                    res.Backspaces++;
                }
                else if (code == 500)
                {
                    res.AppendStateMarker500 = true;
                }
                else if (code > 0 && code <= 0xFFFF)
                {
                    outSb.Append((char)code);
                }
            }
            res.OutputText = outSb.ToString();

            if (res.AppendStateMarker500)
            {
                PushToken("500");
            }
            return res;
        }
    }

    public class TextConvertor
    {
        private readonly List<KeyValuePair<string, string>> _mappings = new List<KeyValuePair<string, string>>();

        public int RuleCount { get { return _mappings.Count; } }

        private static string ParseSequence(string spec)
        {
            string[] parts = spec.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            StringBuilder sb = new StringBuilder();
            foreach (string raw in parts)
            {
                string tok = raw.Trim();
                if (tok.Length == 0) continue;
                int code = -1;
                if (tok.StartsWith("&H", StringComparison.OrdinalIgnoreCase))
                {
                    int.TryParse(tok.Substring(2), System.Globalization.NumberStyles.HexNumber, null, out code);
                }
                else
                {
                    int.TryParse(tok, out code);
                }
                if (code > 0 && code <= 0xFFFF)
                {
                    sb.Append((char)code);
                }
            }
            return sb.ToString();
        }

        public bool LoadTable(string path)
        {
            _mappings.Clear();
            if (!File.Exists(path)) return false;

            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            foreach (string raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("'") || line.StartsWith(";")) continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string src = ParseSequence(line.Substring(0, eq));
                string dst = ParseSequence(line.Substring(eq + 1));
                if (src.Length > 0 && dst.Length > 0)
                {
                    _mappings.Add(new KeyValuePair<string, string>(src, dst));
                }
            }

            // Sort longest source sequences first to guarantee greedy longest-match conversion
            _mappings.Sort(delegate(KeyValuePair<string, string> a, KeyValuePair<string, string> b)
            {
                return b.Key.Length.CompareTo(a.Key.Length);
            });
            return _mappings.Count > 0;
        }

        public string Convert(string input)
        {
            if (string.IsNullOrEmpty(input) || _mappings.Count == 0) return input;
            StringBuilder output = new StringBuilder(input.Length);
            int i = 0;
            while (i < input.Length)
            {
                bool matched = false;
                for (int m = 0; m < _mappings.Count; m++)
                {
                    string key = _mappings[m].Key;
                    if (i + key.Length <= input.Length &&
                        string.CompareOrdinal(input, i, key, 0, key.Length) == 0)
                    {
                        output.Append(_mappings[m].Value);
                        i += key.Length;
                        matched = true;
                        break;
                    }
                }
                if (!matched)
                {
                    output.Append(input[i]);
                    i++;
                }
            }
            return output.ToString();
        }
    }
}
