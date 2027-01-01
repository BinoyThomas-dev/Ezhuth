// Ezhuth (എഴുത്ത്) v1.5 - Shared Productivity, Normalization, Snippets, Offline Spell/Grammar & Optional AI Assist
// Developed by Binoy Thomas | Open Source Software (MIT License)
// 100% .NET Framework 4.0 / C# 5.0 compatible — zero external dependencies.

using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace Ezhuth
{
    public static class MalayalamNormalizer
    {
        private static readonly string[] MlMonths = new string[]
        {
            "ജനുവരി", "ഫെബ്രുവരി", "മാർച്ച്", "ഏപ്രിൽ", "മെയ്", "ജൂൺ",
            "ജൂലൈ", "ഓഗസ്റ്റ്", "സെപ്റ്റംബർ", "ഒക്ടോബർ", "നവംബർ", "ഡിസംബർ"
        };

        public static string GetMalayalamDate(DateTime dt)
        {
            return string.Format("{0} {1} {2}", dt.Year, MlMonths[dt.Month - 1], dt.Day);
        }

        /// <summary>
        /// Normalizes Malayalam Unicode text for Web, CMS, WhatsApp, Word, and InDesign:
        /// - Converts legacy ZWJ chillu sequences to Unicode 5.1+ atomic chillus
        /// - Strips stray zero-width spaces (U+200B) and soft hyphens (U+00AD)
        /// - Fixes duplicate viramas (്്) and collapses extra spaces
        /// - Cleans spacing before punctuation
        /// </summary>
        public static string Clean(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;
            string s = input;

            // Legacy ZWJ chillu -> Unicode 5.1+ atomic chillu
            s = s.Replace("\u0D23\u0D4D\u200D", "\u0D7A"); // ൺ
            s = s.Replace("\u0D28\u0D4D\u200D", "\u0D7B"); // ൻ
            s = s.Replace("\u0D30\u0D4D\u200D", "\u0D7C"); // ർ
            s = s.Replace("\u0D32\u0D4D\u200D", "\u0D7D"); // ൽ
            s = s.Replace("\u0D33\u0D4D\u200D", "\u0D7E"); // ൾ
            s = s.Replace("\u0D15\u0D4D\u200D", "\u0D7F"); // ൿ

            // Strip invisible junk characters
            s = s.Replace("\u200B", ""); // ZWSP
            s = s.Replace("\u00AD", ""); // Soft hyphen

            // Fix duplicate virama (chandrakkala)
            while (s.Contains("\u0D4D\u0D4D"))
                s = s.Replace("\u0D4D\u0D4D", "\u0D4D");

            // Collapse multiple spaces (preserving newlines)
            s = Regex.Replace(s, @"[ \t]{2,}", " ");
            // Remove stray space before punctuation
            s = Regex.Replace(s, @" +([,\.\?!;:])", "$1");
            return s;
        }
    }

    public class SnippetStore
    {
        private readonly Dictionary<string, string> _snippets = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public string FilePath { get; private set; }

        public Dictionary<string, string> Items { get { return _snippets; } }

        public void Load(string path)
        {
            FilePath = path;
            _snippets.Clear();
            if (!File.Exists(path)) return;
            foreach (string raw in File.ReadAllLines(path, Encoding.UTF8))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";=")) continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string key = line.Substring(0, eq).Trim();
                string val = line.Substring(eq + 1);
                if (key.Length > 0) _snippets[key] = val;
            }
        }

        public void Save()
        {
            if (string.IsNullOrEmpty(FilePath)) return;
            List<string> lines = new List<string>();
            lines.Add("# Ezhuth (എഴുത്ത്) Quick Snippets / Text Expander");
            lines.Add("# Format: trigger=replacement (Dynamic tokens: {DATE_ML}, {DATE_EN})");
            foreach (KeyValuePair<string, string> kv in _snippets)
            {
                lines.Add(kv.Key + "=" + kv.Value);
            }
            File.WriteAllLines(FilePath, lines.ToArray(), new UTF8Encoding(true));
        }

        public bool TryExpand(string token, out string expanded)
        {
            expanded = null;
            if (string.IsNullOrEmpty(token)) return false;
            string raw;
            if (!_snippets.TryGetValue(token, out raw)) return false;
            DateTime now = DateTime.Now;
            expanded = raw
                .Replace("{DATE_ML}", MalayalamNormalizer.GetMalayalamDate(now))
                .Replace("{DATE_EN}", now.ToString("dd MMM yyyy"));
            return true;
        }
    }

    public class ProofIssue
    {
        public string Category;   // "Orthography", "Grammar", "Spelling"
        public string Word;
        public string Message;
        public string Suggestion;
        public int Index;
        public int Length;

        public override string ToString()
        {
            return string.Format("[{0}] \"{1}\" — {2}{3}",
                Category, Word, Message,
                string.IsNullOrEmpty(Suggestion) ? "" : (" → " + Suggestion));
        }
    }

    public class SpellGrammarChecker
    {
        public const string MlMorphCredit = "Santhosh Thottingal and the Swathanthra Malayalam Computing (SMC) community";
        public const string MlMorphUrl = "https://github.com/smc/mlmorph";

        private readonly HashSet<string> _mlWords = new HashSet<string>();
        private readonly Dictionary<char, List<string>> _mlBuckets = new Dictionary<char, List<string>>();
        private readonly HashSet<string> _enWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _customWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private string _customPath = string.Empty;

        // Enclitics / postpositions stripped in pass 1
        private static readonly string[] MlEnclitics = new string[]
        {
            "ായിരുന്നു", "ില്ലാതെ", "ില്ലാത്ത", "ആയിരുന്നു", "എന്നാണ്", "എന്നത്",
            "ആണ്", "ആയി", "എന്ന്", "എന്ന", "ഉള്ള", "ഇല്ല", "യാണ്", "യായി",
            "ാണ്", "ായി", "െന്ന്", "െന്ന", "ുള്ള", "ില്ല", "യും", "വും", "ും", "ോ", "േ"
        };

        // Case/plural suffixes that restore anusvara (-ം) on the root (e.g., കേരളത്തിന്റെ -> കേരളം)
        private static readonly string[] MlAmRestoreSuffixes = new string[]
        {
            "ത്തിലേക്ക്", "ത്തിന്റെ", "ത്തിലൂടെ", "ത്തിൽ", "ത്തിലെ", "ത്തിന്", "ത്തോട്", "ത്താൽ", "ത്തെ",
            "ങ്ങളിലേക്ക്", "ങ്ങളുടെ", "ങ്ങളിലൂടെ", "ങ്ങളിൽ", "ങ്ങളിലെ", "ങ്ങൾക്ക്", "ങ്ങളോട്", "ങ്ങളാൽ", "ങ്ങളെ", "ങ്ങൾ"
        };

        // Geminated -ട്ട്- case endings that restore -ട് (e.g., വീട്ടിൽ -> വീട്)
        private static readonly string[] MlDuRestoreSuffixes = new string[]
        {
            "ട്ടിലേക്ക്", "ട്ടിന്റെ", "ട്ടിലൂടെ", "ട്ടിൽ", "ട്ടിലെ", "ട്ടിന്", "ട്ടോട്", "ട്ടാൽ", "ട്ടെ"
        };

        // General Malayalam noun/verb inflection suffixes
        private static readonly string[] MlGeneralSuffixes = new string[]
        {
            "കളിലേക്ക്", "കളുടെ", "കളിലൂടെ", "കളിൽ", "കളിലെ", "കൾക്ക്", "കളോട്", "കളാൽ", "കളെ", "കൾ",
            "യിലേക്ക്", "യുടെ", "യിലൂടെ", "യിൽ", "യിലെ", "യ്ക്ക്", "യോട്", "യാൽ", "യെ",
            "ലേക്ക്", "ലൂടെ", "ന്റെ", "നോട്", "നാൽ", "നെ", "ന്", "ക്ക്", "ൽ", "ലെ",
            "ുന്നുണ്ട്", "ിട്ടുണ്ട്", "ുന്നു", "ുന്ന", "ിച്ചു", "ിച്ച", "ിയ", "ുക", "ുവാൻ", "ാൻ", "ാം", "ണം", "രുത്",
            "ൻ", "ർ", "ൾ"
        };

        public int MalayalamWordCount { get { return _mlWords.Count; } }
        public int EnglishWordCount { get { return _enWords.Count; } }

        public void LoadDictionaries(string dictDir)
        {
            _mlWords.Clear();
            _mlBuckets.Clear();
            _enWords.Clear();
            _customWords.Clear();
            string userDataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Ezhuth");
            try { if (!Directory.Exists(userDataDir)) Directory.CreateDirectory(userDataDir); } catch { }
            string bundledCustom = Path.Combine(dictDir, "custom_words.txt");
            _customPath = Path.Combine(userDataDir, "custom_words.txt");
            try
            {
                if (!File.Exists(_customPath) && File.Exists(bundledCustom))
                    File.Copy(bundledCustom, _customPath, false);
            }
            catch { _customPath = bundledCustom; }

            LoadWordList(Path.Combine(dictDir, "ml_words.txt"), _mlWords);
            LoadWordList(Path.Combine(dictDir, "en_words.txt"), _enWords);
            LoadWordList(_customPath, _customWords);

            foreach (string w in _mlWords)
            {
                if (w.Length == 0) continue;
                char key = w[0];
                List<string> bucket;
                if (!_mlBuckets.TryGetValue(key, out bucket))
                {
                    bucket = new List<string>();
                    _mlBuckets[key] = bucket;
                }
                bucket.Add(w);
            }
        }

        private static void LoadWordList(string path, HashSet<string> target)
        {
            if (!File.Exists(path)) return;
            foreach (string raw in File.ReadAllLines(path, Encoding.UTF8))
            {
                string w = raw.Trim();
                if (w.Length == 0 || w.StartsWith("#")) continue;
                target.Add(w);
            }
        }

        public void AddCustomWord(string word)
        {
            if (string.IsNullOrWhiteSpace(word)) return;
            string w = word.Trim();
            if (_customWords.Add(w) && !string.IsNullOrEmpty(_customPath))
            {
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(_customPath));
                    File.AppendAllText(_customPath, w + Environment.NewLine, Encoding.UTF8);
                }
                catch { }
            }
        }

        private static bool IsMalayalamWord(string w)
        {
            for (int i = 0; i < w.Length; i++)
                if (w[i] >= '\u0D00' && w[i] <= '\u0D7F') return true;
            return false;
        }

        private static bool IsEnglishWord(string w)
        {
            if (w.Length < 2) return false;
            for (int i = 0; i < w.Length; i++)
                if (!((w[i] >= 'a' && w[i] <= 'z') || (w[i] >= 'A' && w[i] <= 'Z'))) return false;
            return true;
        }

        private bool ContainsMlRoot(string stem)
        {
            if (string.IsNullOrEmpty(stem)) return false;
            return _mlWords.Contains(stem) || _customWords.Contains(stem);
        }

        private bool CheckMlInflected(string w)
        {
            if (ContainsMlRoot(w)) return true;

            // 1. -ം sandhi restoration (e.g., കേരളത്തിന്റെ -> കേരളം, പുസ്തകങ്ങൾ -> പുസ്തകം)
            for (int i = 0; i < MlAmRestoreSuffixes.Length; i++)
            {
                string suf = MlAmRestoreSuffixes[i];
                if (w.Length > suf.Length + 1 && w.EndsWith(suf, StringComparison.Ordinal))
                {
                    string stem = w.Substring(0, w.Length - suf.Length);
                    if (ContainsMlRoot(stem + "ം") || ContainsMlRoot(stem)) return true;
                }
            }

            // 2. -ട് geminate sandhi restoration (e.g., വീട്ടിൽ -> വീട്, നാട്ടിലെ -> നാട്)
            for (int i = 0; i < MlDuRestoreSuffixes.Length; i++)
            {
                string suf = MlDuRestoreSuffixes[i];
                if (w.Length > suf.Length + 1 && w.EndsWith(suf, StringComparison.Ordinal))
                {
                    string stem = w.Substring(0, w.Length - suf.Length);
                    if (ContainsMlRoot(stem + "ട്") || ContainsMlRoot(stem + "ടു")) return true;
                }
            }

            // 3. General noun/verb suffix stripping + stem restoration
            for (int i = 0; i < MlGeneralSuffixes.Length; i++)
            {
                string suf = MlGeneralSuffixes[i];
                if (w.Length > suf.Length + 1 && w.EndsWith(suf, StringComparison.Ordinal))
                {
                    string stem = w.Substring(0, w.Length - suf.Length);
                    if (ContainsMlRoot(stem) || ContainsMlRoot(stem + "്") || ContainsMlRoot(stem + "ു")
                        || ContainsMlRoot(stem + "ുക") || ContainsMlRoot(stem + "്ക") || ContainsMlRoot(stem + "ം"))
                        return true;
                }
            }

            return false;
        }

        private bool IsKnownMalayalam(string word)
        {
            if (CheckMlInflected(word)) return true;

            // Strip outer enclitic (-ഉം, -ആണ്, -ഉള്ള, -എന്ന്, etc.) and re-check morphology
            for (int i = 0; i < MlEnclitics.Length; i++)
            {
                string enc = MlEnclitics[i];
                if (word.Length > enc.Length + 2 && word.EndsWith(enc, StringComparison.Ordinal))
                {
                    string baseW = word.Substring(0, word.Length - enc.Length);
                    if (CheckMlInflected(baseW) || CheckMlInflected(baseW + "്") || CheckMlInflected(baseW + "ം") || CheckMlInflected(baseW + "ു"))
                        return true;
                }
            }

            // Compound-word check (two valid roots joined, e.g., മലയാളഭാഷ)
            if (word.Length >= 6)
            {
                for (int split = 3; split <= word.Length - 3; split++)
                {
                    string left = word.Substring(0, split);
                    string right = word.Substring(split);
                    if ((ContainsMlRoot(left) || ContainsMlRoot(left + "ം") || ContainsMlRoot(left + "്")) && CheckMlInflected(right))
                        return true;
                }
            }

            return false;
        }

        private static int Levenshtein(string a, string b)
        {
            int n = a.Length, m = b.Length;
            if (Math.Abs(n - m) > 2) return 99;
            int[,] d = new int[n + 1, m + 1];
            for (int i = 0; i <= n; i++) d[i, 0] = i;
            for (int j = 0; j <= m; j++) d[0, j] = j;
            for (int i = 1; i <= n; i++)
            {
                for (int j = 1; j <= m; j++)
                {
                    int cost = (a[i - 1] == b[j - 1]) ? 0 : 1;
                    int del = d[i - 1, j] + 1;
                    int ins = d[i, j - 1] + 1;
                    int sub = d[i - 1, j - 1] + cost;
                    d[i, j] = Math.Min(Math.Min(del, ins), sub);
                }
            }
            return d[n, m];
        }

        private string SuggestClosest(string word, HashSet<string> dict, bool ignoreCase)
        {
            if (string.IsNullOrEmpty(word)) return "";
            string best = "";
            int bestDist = 3;
            string probe = ignoreCase ? word.ToLowerInvariant() : word;

            // Fast first-char bucket lookup for the 75k+ Malayalam lexicon
            IEnumerable<string> candidates = dict;
            if (!ignoreCase && ReferenceEquals(dict, _mlWords))
            {
                List<string> bucket;
                if (_mlBuckets.TryGetValue(probe[0], out bucket))
                    candidates = bucket;
                else
                    return "";
            }

            foreach (string cand in candidates)
            {
                if (Math.Abs(cand.Length - probe.Length) > 2) continue;
                int dist = Levenshtein(probe, ignoreCase ? cand.ToLowerInvariant() : cand);
                if (dist > 0 && dist < bestDist)
                {
                    bestDist = dist;
                    best = cand;
                    if (dist == 1) break;
                }
            }
            return best;
        }

        public List<ProofIssue> Analyze(string text)
        {
            List<ProofIssue> issues = new List<ProofIssue>();
            if (string.IsNullOrEmpty(text)) return issues;

            // 1. Orthography: Legacy ZWJ chillu sequences
            string[] legacyChillus = new string[]
            {
                "\u0D23\u0D4D\u200D", "\u0D28\u0D4D\u200D", "\u0D30\u0D4D\u200D",
                "\u0D32\u0D4D\u200D", "\u0D33\u0D4D\u200D", "\u0D15\u0D4D\u200D"
            };
            string[] atomicChillus = new string[] { "\u0D7A", "\u0D7B", "\u0D7C", "\u0D7D", "\u0D7E", "\u0D7F" };
            for (int c = 0; c < legacyChillus.Length; c++)
            {
                int pos = 0;
                while ((pos = text.IndexOf(legacyChillus[c], pos, StringComparison.Ordinal)) >= 0)
                {
                    issues.Add(new ProofIssue()
                    {
                        Category = "Orthography",
                        Word = legacyChillus[c],
                        Message = "Legacy ZWJ chillu sequence (convert to Unicode 5.1+ chillu)",
                        Suggestion = atomicChillus[c],
                        Index = pos,
                        Length = legacyChillus[c].Length
                    });
                    pos += legacyChillus[c].Length;
                }
            }

            // 2. Orthography: Double virama (്്)
            int dv = 0;
            while ((dv = text.IndexOf("\u0D4D\u0D4D", dv, StringComparison.Ordinal)) >= 0)
            {
                issues.Add(new ProofIssue()
                {
                    Category = "Orthography",
                    Word = "\u0D4D\u0D4D",
                    Message = "Duplicate virama (chandrakkala)",
                    Suggestion = "\u0D4D",
                    Index = dv,
                    Length = 2
                });
                dv += 2;
            }

            // 3. Orthography: Stray zero-width space (U+200B)
            int zw = text.IndexOf('\u200B');
            if (zw >= 0)
            {
                issues.Add(new ProofIssue()
                {
                    Category = "Orthography",
                    Word = "[ZWSP]",
                    Message = "Invisible zero-width space character found",
                    Suggestion = "",
                    Index = zw,
                    Length = 1
                });
            }

            // 4. Grammar: Repeated consecutive words (e.g., "അത് അത്" or "the the")
            MatchCollection wordMatches = Regex.Matches(text, @"[\u0D00-\u0D7F\u200C\u200D]+|[A-Za-z]+");
            string prevWord = null;
            for (int i = 0; i < wordMatches.Count; i++)
            {
                Match m = wordMatches[i];
                string w = m.Value;
                if (prevWord != null && string.Equals(prevWord, w, StringComparison.OrdinalIgnoreCase))
                {
                    // Check only whitespace between previous and current match
                    int prevEnd = wordMatches[i - 1].Index + wordMatches[i - 1].Length;
                    string between = text.Substring(prevEnd, m.Index - prevEnd);
                    if (between.Trim().Length == 0)
                    {
                        issues.Add(new ProofIssue()
                        {
                            Category = "Grammar",
                            Word = w + " " + w,
                            Message = "Repeated consecutive word",
                            Suggestion = w,
                            Index = wordMatches[i - 1].Index,
                            Length = (m.Index + m.Length) - wordMatches[i - 1].Index
                        });
                    }
                }
                prevWord = w;

                // 5. Spelling: Check English words against offline dictionary
                if (IsEnglishWord(w) && !_enWords.Contains(w) && !_customWords.Contains(w))
                {
                    string sug = SuggestClosest(w, _enWords, true);
                    if (!string.IsNullOrEmpty(sug))
                    {
                        issues.Add(new ProofIssue()
                        {
                            Category = "Spelling",
                            Word = w,
                            Message = "Possible English misspelling",
                            Suggestion = sug,
                            Index = m.Index,
                            Length = m.Length
                        });
                    }
                }
                // 6. Spelling: Suggest close Malayalam corrections when edit distance == 1
                else if (IsMalayalamWord(w) && w.Length >= 3 && !IsKnownMalayalam(w))
                {
                    string sug = SuggestClosest(w, _mlWords, false);
                    if (!string.IsNullOrEmpty(sug) && Levenshtein(w, sug) == 1)
                    {
                        issues.Add(new ProofIssue()
                        {
                            Category = "Spelling",
                            Word = w,
                            Message = "Possible Malayalam typo",
                            Suggestion = sug,
                            Index = m.Index,
                            Length = m.Length
                        });
                    }
                }
            }

            return issues;
        }
    }

    public static class AiProofreader
    {
        private static string EscapeJson(string s)
        {
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t");
        }

        private static string ExtractJsonField(string json, string field)
        {
            // Minimal dependency-free extractor for "text": "..." (Gemini) or "response": "..." (Ollama)
            string pat = "\"" + field + "\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"";
            Match m = Regex.Match(json, pat, RegexOptions.Singleline);
            if (!m.Success) return json;
            return Regex.Unescape(m.Groups[1].Value);
        }

        public static string ProofreadWithOllama(string endpointUrl, string model, string text)
        {
            string url = endpointUrl.TrimEnd('/') + "/api/generate";
            string prompt = "Proofread and fix spelling, Malayalam/English grammar, and punctuation cleanly. Return ONLY the corrected text without commentary:\n\n" + text;
            string payload = "{\"model\":\"" + EscapeJson(model) + "\",\"prompt\":\"" + EscapeJson(prompt) + "\",\"stream\":false}";
            return PostJson(url, payload, "response");
        }

        public static string ProofreadWithGemini(string apiKey, string text)
        {
            string url = "https://generativelanguage.googleapis.com/v1beta/models/gemini-2.0-flash:generateContent?key=" + Uri.EscapeDataString(apiKey.Trim());
            string prompt = "Proofread and fix spelling, Malayalam/English grammar, and punctuation cleanly. Return ONLY the corrected text without commentary:\n\n" + text;
            string payload = "{\"contents\":[{\"parts\":[{\"text\":\"" + EscapeJson(prompt) + "\"}]}]}";
            return PostJson(url, payload, "text");
        }

        private static string PostJson(string url, string payload, string responseField)
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "POST";
            req.ContentType = "application/json; charset=utf-8";
            req.Timeout = 30000;
            byte[] bytes = Encoding.UTF8.GetBytes(payload);
            req.ContentLength = bytes.Length;
            using (Stream reqStream = req.GetRequestStream())
                reqStream.Write(bytes, 0, bytes.Length);
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
            {
                string raw = sr.ReadToEnd();
                return ExtractJsonField(raw, responseField).Trim();
            }
        }
    }
    public class ReleaseUpdateInfo
    {
        public string TagName;
        public Version ParsedVersion;
        public string ReleaseUrl;
        public string DownloadUrl;
        public string ChecksumsUrl;
        public string ReleaseNotes;
    }

    /// <summary>
    /// One-Click Auto-Updater for Ezhuth (checks GitHub Releases API, shows changelog,
    /// downloads ZIP, unblocks files, preserves user snippets/custom dictionary, and relaunches).
    /// 100% .NET Framework 4.0 / C# 5.0 compatible with zero external dependencies.
    /// </summary>
    public static class EzhuthUpdater
    {
        public const string RepoOwner = "BinoyThomas-dev";
        public const string RepoName = "Ezhuth";
        public const string ReleasesApiUrl = "https://api.github.com/repos/BinoyThomas-dev/Ezhuth/releases/latest";
        public const string ReleasesPageUrl = "https://github.com/BinoyThomas-dev/Ezhuth/releases/latest";

        private static string GetSettingsPath()
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Ezhuth");
            try { if (!Directory.Exists(dir)) Directory.CreateDirectory(dir); } catch { }
            return Path.Combine(dir, "updater.ini");
        }

        public static bool IsAutoCheckEnabled()
        {
            try
            {
                string p = GetSettingsPath();
                if (!File.Exists(p)) return true;
                foreach (string line in File.ReadAllLines(p, Encoding.UTF8))
                {
                    if (line.StartsWith("AutoCheck=", StringComparison.OrdinalIgnoreCase))
                        return line.Substring(10).Trim() != "0";
                }
            }
            catch { }
            return true;
        }

        public static void SetAutoCheckEnabled(bool enabled)
        {
            SaveUpdaterState(enabled, GetLastCheckUtc());
        }

        private static DateTime GetLastCheckUtc()
        {
            try
            {
                string p = GetSettingsPath();
                if (!File.Exists(p)) return DateTime.MinValue;
                foreach (string line in File.ReadAllLines(p, Encoding.UTF8))
                {
                    if (line.StartsWith("LastCheckUtc=", StringComparison.OrdinalIgnoreCase))
                    {
                        DateTime dt;
                        if (DateTime.TryParse(line.Substring(13).Trim(), null, System.Globalization.DateTimeStyles.RoundtripKind, out dt))
                            return dt.ToUniversalTime();
                    }
                }
            }
            catch { }
            return DateTime.MinValue;
        }

        private static void SaveUpdaterState(bool autoCheck, DateTime lastCheckUtc)
        {
            try
            {
                string p = GetSettingsPath();
                string content = "AutoCheck=" + (autoCheck ? "1" : "0") + Environment.NewLine
                               + "LastCheckUtc=" + lastCheckUtc.ToString("o") + Environment.NewLine;
                File.WriteAllText(p, content, Encoding.UTF8);
            }
            catch { }
        }

        public static Version GetCurrentVersion()
        {
            try
            {
                Version v = Assembly.GetExecutingAssembly().GetName().Version;
                if (v != null) return NormalizeVersion(v);
            }
            catch { }
            return new Version(1, 6, 0, 0);
        }

        public static string GetCurrentVersionString()
        {
            Version v = GetCurrentVersion();
            return string.Format("{0}.{1}.{2}", v.Major, v.Minor, v.Build < 0 ? 0 : v.Build);
        }

        public static Version ParseTagVersion(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return null;
            string s = tag.Trim();
            if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase)) s = s.Substring(1);
            int dash = s.IndexOf('-');
            if (dash > 0) s = s.Substring(0, dash);
            string[] parts = s.Split('.');
            int maj = 0, min = 0, bld = 0, rev = 0;
            if (parts.Length < 2) return null;
            if (!int.TryParse(parts[0], out maj)) return null;
            if (!int.TryParse(parts[1], out min)) return null;
            if (parts.Length >= 3) int.TryParse(parts[2], out bld);
            if (parts.Length >= 4) int.TryParse(parts[3], out rev);
            return new Version(maj, min, bld, rev);
        }

        private static Version NormalizeVersion(Version v)
        {
            return new Version(v.Major, v.Minor, v.Build < 0 ? 0 : v.Build, v.Revision < 0 ? 0 : v.Revision);
        }

        private static string UnescapeJsonString(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            StringBuilder sb = new StringBuilder(raw.Length);
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (c == '\\' && i + 1 < raw.Length)
                {
                    char n = raw[++i];
                    switch (n)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            if (i + 4 < raw.Length)
                            {
                                string hex = raw.Substring(i + 1, 4);
                                int code;
                                if (int.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out code))
                                {
                                    sb.Append((char)code);
                                    i += 4;
                                    break;
                                }
                            }
                            sb.Append("\\u");
                            break;
                        default:
                            sb.Append(n);
                            break;
                    }
                }
                else
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        public static ReleaseUpdateInfo FetchLatestRelease()
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(ReleasesApiUrl);
            req.Method = "GET";
            req.UserAgent = "Ezhuth-Updater/" + GetCurrentVersionString();
            req.Accept = "application/vnd.github+json";
            req.Timeout = 12000;
            req.ReadWriteTimeout = 12000;

            string json;
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
            {
                json = sr.ReadToEnd();
            }

            ReleaseUpdateInfo info = new ReleaseUpdateInfo();
            Match mTag = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
            if (!mTag.Success) return null;
            info.TagName = UnescapeJsonString(mTag.Groups[1].Value).Trim();
            info.ParsedVersion = ParseTagVersion(info.TagName);
            if (info.ParsedVersion == null) return null;

            Match mUrl = Regex.Match(json, "\"html_url\"\\s*:\\s*\"(https://github\\.com/[^\"]+/releases/[^\"]+)\"");
            info.ReleaseUrl = mUrl.Success ? UnescapeJsonString(mUrl.Groups[1].Value) : ReleasesPageUrl;

            Match mBody = Regex.Match(json, "\"body\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"", RegexOptions.Singleline);
            info.ReleaseNotes = mBody.Success ? UnescapeJsonString(mBody.Groups[1].Value).Trim() : "";
            if (string.IsNullOrEmpty(info.ReleaseNotes))
                info.ReleaseNotes = "A new version of Ezhuth is ready to install.";

            // Prefer Ezhuth-Windows-Standalone.zip on trusted GitHub HTTPS hosts only
            MatchCollection assets = Regex.Matches(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]+\\.zip)\"", RegexOptions.IgnoreCase);
            string bestZip = null;
            foreach (Match am in assets)
            {
                string u = UnescapeJsonString(am.Groups[1].Value);
                if (!IsTrustedGitHubUrl(u)) continue;
                if (bestZip == null) bestZip = u;
                if (u.IndexOf("Windows", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    bestZip = u;
                    break;
                }
            }
            info.DownloadUrl = bestZip;

            // Discover optional SHA256SUMS.txt asset for integrity verification
            Match mSha = Regex.Match(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]*SHA256SUMS\\.txt)\"", RegexOptions.IgnoreCase);
            if (mSha.Success)
            {
                string shaUrl = UnescapeJsonString(mSha.Groups[1].Value);
                if (IsTrustedGitHubUrl(shaUrl)) info.ChecksumsUrl = shaUrl;
            }
            return info;
        }

        public static void CheckOnStartupAsync(Form owner, Icon appIcon, float dpiScale, string relaunchExeName)
        {
            if (!IsAutoCheckEnabled()) return;
            DateTime last = GetLastCheckUtc();
            if ((DateTime.UtcNow - last).TotalDays < 7.0) return;

            Thread t = new Thread(delegate()
            {
                try
                {
                    Thread.Sleep(3000);
                    ReleaseUpdateInfo info = FetchLatestRelease();
                    SaveUpdaterState(IsAutoCheckEnabled(), DateTime.UtcNow);
                    if (info != null && info.ParsedVersion > GetCurrentVersion())
                    {
                        if (owner != null && !owner.IsDisposed && owner.IsHandleCreated)
                        {
                            owner.BeginInvoke((MethodInvoker)delegate()
                            {
                                if (!owner.IsDisposed)
                                    ShowUpdateAvailableDialog(owner, appIcon, dpiScale, info, relaunchExeName);
                            });
                        }
                    }
                }
                catch
                {
                    // Silent failure when offline or rate-limited during background startup check
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        public static void CheckNowAsync(Form owner, Icon appIcon, float dpiScale, string relaunchExeName)
        {
            Thread t = new Thread(delegate()
            {
                ReleaseUpdateInfo info = null;
                string err = null;
                try
                {
                    info = FetchLatestRelease();
                    SaveUpdaterState(IsAutoCheckEnabled(), DateTime.UtcNow);
                }
                catch (Exception ex)
                {
                    err = ex.Message;
                }

                if (owner == null || owner.IsDisposed || !owner.IsHandleCreated) return;
                owner.BeginInvoke((MethodInvoker)delegate()
                {
                    if (owner.IsDisposed) return;
                    if (err != null)
                    {
                        DialogResult r = MessageBox.Show(owner,
                            "Could not check GitHub for updates right now.\n\nDetails: " + err + "\n\nWould you like to open the Ezhuth Releases page in your browser?",
                            "Check for Updates — Ezhuth", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                        if (r == DialogResult.Yes)
                        {
                            try { Process.Start(ReleasesPageUrl); } catch { }
                        }
                        return;
                    }

                    if (info != null && info.ParsedVersion > GetCurrentVersion())
                    {
                        ShowUpdateAvailableDialog(owner, appIcon, dpiScale, info, relaunchExeName);
                    }
                    else
                    {
                        MessageBox.Show(owner,
                            "You are already using the latest version of Ezhuth (v" + GetCurrentVersionString() + ").",
                            "Ezhuth is Up to Date", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                });
            });
            t.IsBackground = true;
            t.Start();
        }

        private static bool CanWriteToDirectory(string dir)
        {
            try
            {
                string testFile = Path.Combine(dir, ".ezhuth_write_test_" + Guid.NewGuid().ToString("N") + ".tmp");
                File.WriteAllText(testFile, "ok");
                File.Delete(testFile);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool IsTrustedGitHubUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return false;
            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri)) return false;
            if (!string.Equals(uri.Scheme, "https", StringComparison.OrdinalIgnoreCase)) return false;
            string host = (uri.Host ?? "").ToLowerInvariant();
            return host == "github.com"
                || host == "objects.githubusercontent.com"
                || host == "release-assets.githubusercontent.com";
        }

        private static string ComputeFileSha256Hex(string filePath)
        {
            using (System.Security.Cryptography.SHA256 sha = System.Security.Cryptography.SHA256.Create())
            using (FileStream fs = File.OpenRead(filePath))
            {
                byte[] hash = sha.ComputeHash(fs);
                StringBuilder sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                    sb.Append(hash[i].ToString("x2"));
                return sb.ToString();
            }
        }

        private static bool VerifySha256IfAvailable(string zipPath, string downloadUrl, string checksumsUrl)
        {
            if (string.IsNullOrEmpty(checksumsUrl) || !IsTrustedGitHubUrl(checksumsUrl))
                return true; // No checksums file published for this release
            string sumsText;
            using (WebClient wc = new WebClient())
            {
                wc.Headers.Add("User-Agent", "Ezhuth-Updater/" + GetCurrentVersionString());
                sumsText = wc.DownloadString(checksumsUrl);
            }
            string expectedName = Path.GetFileName(new Uri(downloadUrl).AbsolutePath);
            string expectedHash = null;
            foreach (string rawLine in (sumsText ?? "").Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                Match m = Regex.Match(rawLine.Trim(), "^([A-Fa-f0-9]{64})\\s+\\*?(.+)" + (char)36);
                if (m.Success && string.Equals(m.Groups[2].Value.Trim(), expectedName, StringComparison.OrdinalIgnoreCase))
                {
                    expectedHash = m.Groups[1].Value.ToLowerInvariant();
                    break;
                }
            }
            if (string.IsNullOrEmpty(expectedHash)) return true;
            string actualHash = ComputeFileSha256Hex(zipPath);
            return string.Equals(actualHash, expectedHash, StringComparison.OrdinalIgnoreCase);
        }

        private static string PsEscape(string s)
        {
            return (s ?? "").Replace("'", "''");
        }

        private static void ShowUpdateAvailableDialog(Form owner, Icon appIcon, float dpi, ReleaseUpdateInfo info, string relaunchExeName)
        {
            Func<int, int> Px = delegate(int v) { return (int)Math.Round(v * dpi); };
            using (Form dlg = new Form())
            {
                dlg.AutoScaleMode = AutoScaleMode.None;
                dlg.Text = "Update Available — Ezhuth (എഴുത്ത്)";
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterScreen;
                dlg.BackColor = Color.White;
                dlg.ClientSize = new Size(Px(500), Px(370));
                if (appIcon != null) dlg.Icon = appIcon;

                Label lblHeader = new Label()
                {
                    Text = "Ezhuth " + info.TagName + " is available!",
                    Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
                    ForeColor = Color.FromArgb(10, 61, 98),
                    Location = new Point(Px(18), Px(16)),
                    AutoSize = true
                };

                Label lblSub = new Label()
                {
                    Text = string.Format("Installed: v{0}   →   Latest: {1}   (User snippets & custom words are preserved)",
                        GetCurrentVersionString(), info.TagName),
                    Font = new Font("Segoe UI", 8.8f),
                    ForeColor = Color.FromArgb(75, 85, 99),
                    Location = new Point(Px(18), Px(44)),
                    AutoSize = true
                };

                TextBox txtNotes = new TextBox()
                {
                    Multiline = true,
                    ReadOnly = true,
                    ScrollBars = ScrollBars.Vertical,
                    BackColor = Color.FromArgb(248, 250, 252),
                    BorderStyle = BorderStyle.FixedSingle,
                    Font = new Font("Segoe UI", 9f),
                    Location = new Point(Px(18), Px(72)),
                    Size = new Size(Px(464), Px(188)),
                    Text = info.ReleaseNotes.Replace("\r\n", "\n").Replace("\n", Environment.NewLine)
                };

                Label lblStatus = new Label()
                {
                    Text = string.IsNullOrEmpty(info.DownloadUrl)
                        ? "No ZIP package attached to this release — click 'View on GitHub' to download."
                        : "Ready for one-click download and installation.",
                    Font = new Font("Segoe UI", 8.5f),
                    ForeColor = Color.FromArgb(15, 118, 110),
                    Location = new Point(Px(18), Px(270)),
                    Size = new Size(Px(464), Px(20))
                };

                ProgressBar progress = new ProgressBar()
                {
                    Location = new Point(Px(18), Px(294)),
                    Size = new Size(Px(464), Px(16)),
                    Minimum = 0,
                    Maximum = 100,
                    Visible = false
                };

                Button btnUpdate = new Button()
                {
                    Text = "Update Now (One-Click)",
                    Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                    BackColor = Color.FromArgb(10, 61, 98),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Location = new Point(Px(18), Px(322)),
                    Size = new Size(Px(190), Px(32)),
                    Enabled = !string.IsNullOrEmpty(info.DownloadUrl),
                    Cursor = Cursors.Hand
                };
                btnUpdate.FlatAppearance.BorderSize = 0;

                Button btnGitHub = new Button()
                {
                    Text = "View on GitHub",
                    Font = new Font("Segoe UI", 9f),
                    Location = new Point(Px(218), Px(322)),
                    Size = new Size(Px(130), Px(32)),
                    Cursor = Cursors.Hand
                };
                btnGitHub.Click += delegate { if (IsTrustedGitHubUrl(info.ReleaseUrl)) { try { Process.Start(info.ReleaseUrl); } catch { } } };

                Button btnLater = new Button()
                {
                    Text = "Later",
                    Font = new Font("Segoe UI", 9f),
                    Location = new Point(Px(358), Px(322)),
                    Size = new Size(Px(124), Px(32)),
                    DialogResult = DialogResult.Cancel,
                    Cursor = Cursors.Hand
                };

                WebClient activeClient = null;
                dlg.FormClosing += delegate
                {
                    if (activeClient != null && activeClient.IsBusy)
                    {
                        try { activeClient.CancelAsync(); } catch { }
                    }
                };

                btnUpdate.Click += delegate
                {
                    btnUpdate.Enabled = false;
                    btnGitHub.Enabled = false;
                    btnLater.Text = "Cancel";
                    progress.Visible = true;
                    progress.Value = 0;
                    lblStatus.Text = "Downloading Ezhuth " + info.TagName + "...";

                    string safeTag = Regex.Replace(info.TagName, "[^A-Za-z0-9._-]", "_");
                    string workDir = Path.Combine(Path.GetTempPath(), "EzhuthUpdate_" + safeTag + "_" + DateTime.UtcNow.Ticks);
                    Directory.CreateDirectory(workDir);
                    string zipPath = Path.Combine(workDir, "EzhuthUpdate.zip");

                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
                    WebClient wc = new WebClient();
                    activeClient = wc;
                    wc.Headers.Add("User-Agent", "Ezhuth-Updater/" + GetCurrentVersionString());

                    wc.DownloadProgressChanged += delegate(object s, DownloadProgressChangedEventArgs e)
                    {
                        if (!dlg.IsDisposed)
                        {
                            progress.Value = Math.Max(0, Math.Min(100, e.ProgressPercentage));
                            lblStatus.Text = string.Format("Downloading Ezhuth {0}... {1}% ({2:N0} KB)",
                                info.TagName, e.ProgressPercentage, e.BytesReceived / 1024);
                        }
                    };

                    wc.DownloadFileCompleted += delegate(object s, System.ComponentModel.AsyncCompletedEventArgs e)
                    {
                        activeClient = null;
                        wc.Dispose();
                        if (e.Cancelled) return;
                        if (e.Error != null)
                        {
                            if (!dlg.IsDisposed)
                            {
                                lblStatus.ForeColor = Color.FromArgb(185, 28, 28);
                                lblStatus.Text = "Download failed: " + e.Error.Message;
                                btnUpdate.Enabled = true;
                                btnGitHub.Enabled = true;
                                btnLater.Text = "Close";
                            }
                            return;
                        }

                        try
                        {
                            FileInfo fi = new FileInfo(zipPath);
                            if (!fi.Exists || fi.Length < 10240)
                                throw new Exception("Downloaded package is incomplete.");

                            lblStatus.Text = "Verifying package integrity (SHA-256)...";
                            if (!VerifySha256IfAvailable(zipPath, info.DownloadUrl, info.ChecksumsUrl))
                            {
                                try { File.Delete(zipPath); } catch { }
                                throw new Exception("SHA-256 integrity verification failed! Update aborted.");
                            }
                            lblStatus.Text = "Applying update and restarting Ezhuth...";
                            LaunchUpdaterScriptAndExit(workDir, zipPath, relaunchExeName);
                        }
                        catch (Exception ex)
                        {
                            if (!dlg.IsDisposed)
                            {
                                lblStatus.ForeColor = Color.FromArgb(185, 28, 28);
                                lblStatus.Text = "Update failed: " + ex.Message;
                                btnUpdate.Enabled = true;
                                btnGitHub.Enabled = true;
                                btnLater.Text = "Close";
                            }
                        }
                    };

                    wc.DownloadFileAsync(new Uri(info.DownloadUrl), zipPath);
                };

                dlg.Controls.Add(lblHeader);
                dlg.Controls.Add(lblSub);
                dlg.Controls.Add(txtNotes);
                dlg.Controls.Add(lblStatus);
                dlg.Controls.Add(progress);
                dlg.Controls.Add(btnUpdate);
                dlg.Controls.Add(btnGitHub);
                dlg.Controls.Add(btnLater);
                dlg.CancelButton = btnLater;
                dlg.ShowDialog(owner);
            }
        }

        private static void LaunchUpdaterScriptAndExit(string workDir, string zipPath, string relaunchExeName)
        {
            string appDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
            string extractDir = Path.Combine(workDir, "extracted");
            string scriptPath = Path.Combine(workDir, "apply_update.ps1");
            string exeName = string.Equals(relaunchExeName, "EzhuthEditor.exe", StringComparison.OrdinalIgnoreCase) ? "EzhuthEditor.exe" : "Ezhuth.exe";

            StringBuilder ps = new StringBuilder();
            ps.AppendLine("$ErrorActionPreference = 'Stop'");
            ps.AppendLine("$zipPath = '" + PsEscape(zipPath) + "'");
            ps.AppendLine("$extractDir = '" + PsEscape(extractDir) + "'");
            ps.AppendLine("$appDir = '" + PsEscape(appDir) + "'");
            ps.AppendLine("$workDir = '" + PsEscape(workDir) + "'");
            ps.AppendLine("$relaunchExe = '" + PsEscape(exeName) + "'");
            ps.AppendLine("Start-Sleep -Milliseconds 900");
            ps.AppendLine("Get-Process -Name 'Ezhuth','EzhuthEditor' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue");
            ps.AppendLine("for ($i = 0; $i -lt 16; $i++) {");
            ps.AppendLine("    $running = Get-Process -Name 'Ezhuth','EzhuthEditor' -ErrorAction SilentlyContinue");
            ps.AppendLine("    if (-not $running) { break }");
            ps.AppendLine("    Start-Sleep -Milliseconds 400");
            ps.AppendLine("}");
            ps.AppendLine("Unblock-File -Path $zipPath -ErrorAction SilentlyContinue");
            ps.AppendLine("Add-Type -AssemblyName System.IO.Compression.FileSystem");
            ps.AppendLine("New-Item -ItemType Directory -Path $extractDir -Force | Out-Null");
            ps.AppendLine("$fullDest = [System.IO.Path]::GetFullPath($extractDir).TrimEnd('\\') + '\\'");
            ps.AppendLine("$zip = [System.IO.Compression.ZipFile]::OpenRead($zipPath)");
            ps.AppendLine("try {");
            ps.AppendLine("    foreach ($entry in $zip.Entries) {");
            ps.AppendLine("        $target = [System.IO.Path]::GetFullPath((Join-Path $extractDir $entry.FullName))");
            ps.AppendLine("        if (-not $target.StartsWith($fullDest, [System.StringComparison]::OrdinalIgnoreCase)) { throw 'Blocked unsafe archive path traversal entry.' }");
            ps.AppendLine("        if ([string]::IsNullOrEmpty($entry.Name)) { New-Item -ItemType Directory -Path $target -Force | Out-Null }");
            ps.AppendLine("        else {");
            ps.AppendLine("            $parent = Split-Path -Path $target -Parent");
            ps.AppendLine("            if (-not (Test-Path $parent)) { New-Item -ItemType Directory -Path $parent -Force | Out-Null }");
            ps.AppendLine("            [System.IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $target, $true)");
            ps.AppendLine("        }");
            ps.AppendLine("    }");
            ps.AppendLine("} finally { $zip.Dispose() }");
            ps.AppendLine("$srcRoot = $extractDir");
            ps.AppendLine("if (Test-Path (Join-Path $extractDir 'Ezhuth\\Ezhuth.exe')) { $srcRoot = Join-Path $extractDir 'Ezhuth' }");
            ps.AppendLine("$preserve = @('snippets.ini', 'dict\\custom_words.txt')");
            ps.AppendLine("Get-ChildItem -Path $srcRoot -Recurse -File | ForEach-Object {");
            ps.AppendLine("    $rel = $_.FullName.Substring($srcRoot.Length).TrimStart('\\')");
            ps.AppendLine("    $dest = Join-Path $appDir $rel");
            ps.AppendLine("    if (($preserve -contains $rel.ToLowerInvariant()) -and (Test-Path $dest)) { return }");
            ps.AppendLine("    $destDir = Split-Path -Path $dest -Parent");
            ps.AppendLine("    if (-not (Test-Path $destDir)) { New-Item -ItemType Directory -Path $destDir -Force | Out-Null }");
            ps.AppendLine("    Copy-Item -Path $_.FullName -Destination $dest -Force");
            ps.AppendLine("}");
            ps.AppendLine("Get-ChildItem -Path $appDir -Recurse -File -ErrorAction SilentlyContinue | Unblock-File -ErrorAction SilentlyContinue");
            ps.AppendLine("$targetExe = Join-Path $appDir $relaunchExe");
            ps.AppendLine("if (Test-Path $targetExe) { Start-Process -FilePath $targetExe -WorkingDirectory $appDir }");
            ps.AppendLine("Start-Sleep -Milliseconds 500");
            ps.AppendLine("Remove-Item -Path $workDir -Recurse -Force -ErrorAction SilentlyContinue");

            File.WriteAllText(scriptPath, ps.ToString(), new UTF8Encoding(true));

            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = "powershell.exe";
            psi.Arguments = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + scriptPath + "\"";
            psi.UseShellExecute = true;
            psi.WindowStyle = ProcessWindowStyle.Hidden;
            if (!CanWriteToDirectory(appDir))
            {
                psi.Verb = "runas";
            }
            Process.Start(psi);
            Application.Exit();
        }
    }
    /// <summary>
    /// Persistent per-user UI state (%LOCALAPPDATA%\Ezhuth\ui_state.ini) for floating bar
    /// position, width, Mini-Pill mode, and toggle shortcut key.
    /// </summary>
    public static class EzhuthUiState
    {
        private static string GetPath()
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Ezhuth");
            try { if (!Directory.Exists(dir)) Directory.CreateDirectory(dir); } catch { }
            return Path.Combine(dir, "ui_state.ini");
        }

        public static Dictionary<string, string> Load()
        {
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                string p = GetPath();
                if (!File.Exists(p)) return map;
                foreach (string line in File.ReadAllLines(p, Encoding.UTF8))
                {
                    int eq = line.IndexOf('=');
                    if (eq > 0) map[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
                }
            }
            catch { }
            return map;
        }

        public static void Save(Dictionary<string, string> map)
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                foreach (KeyValuePair<string, string> kv in map)
                    sb.AppendLine(kv.Key + "=" + kv.Value);
                File.WriteAllText(GetPath(), sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }
    }

    /// <summary>
    /// Zero-dependency OpenXML (.docx) exporter using standard ZIP STORE + IEEE CRC-32.
    /// 100% .NET Framework 4.0 / C# 5.0 compatible — preserves Malayalam Unicode UTF-8 cleanly.
    /// </summary>
    public static class DocxExporter
    {
        private static readonly uint[] CrcTable = BuildCrcTable();

        private static uint[] BuildCrcTable()
        {
            uint[] table = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                uint c = i;
                for (int k = 0; k < 8; k++)
                    c = ((c & 1) != 0) ? (0xEDB88320u ^ (c >> 1)) : (c >> 1);
                table[i] = c;
            }
            return table;
        }

        private static uint ComputeCrc32(byte[] data)
        {
            uint c = 0xFFFFFFFFu;
            for (int i = 0; i < data.Length; i++)
                c = CrcTable[(c ^ data[i]) & 0xFF] ^ (c >> 8);
            return c ^ 0xFFFFFFFFu;
        }

        private static string XmlEscape(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("'", "&apos;");
        }

        public static void WriteDocx(string filePath, string plainText, string fontFamily, float fontSizePt)
        {
            string safeFont = string.IsNullOrEmpty(fontFamily) ? "Manjari" : fontFamily;
            int halfPts = Math.Max(16, (int)Math.Round(fontSizePt * 2.0f));

            string contentTypes = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>"
                + "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">"
                + "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>"
                + "<Default Extension=\"xml\" ContentType=\"application/xml\"/>"
                + "<Override PartName=\"/word/document.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml\"/>"
                + "</Types>";

            string rels = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>"
                + "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">"
                + "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"word/document.xml\"/>"
                + "</Relationships>";

            StringBuilder body = new StringBuilder();
            body.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            body.Append("<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"><w:body>");

            string norm = (plainText ?? "").Replace("\r\n", "\n").Replace("\r", "\n");
            string[] lines = norm.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                body.Append("<w:p><w:r><w:rPr>");
                body.Append("<w:rFonts w:ascii=\"").Append(XmlEscape(safeFont))
                    .Append("\" w:hAnsi=\"").Append(XmlEscape(safeFont))
                    .Append("\" w:cs=\"").Append(XmlEscape(safeFont)).Append("\"/>");
                body.Append("<w:sz w:val=\"").Append(halfPts).Append("\"/>");
                body.Append("<w:szCs w:val=\"").Append(halfPts).Append("\"/>");
                body.Append("</w:rPr><w:t xml:space=\"preserve\">")
                    .Append(XmlEscape(lines[i]))
                    .Append("</w:t></w:r></w:p>");
            }
            body.Append("<w:sectPr/></w:body></w:document>");

            List<KeyValuePair<string, byte[]>> entries = new List<KeyValuePair<string, byte[]>>();
            entries.Add(new KeyValuePair<string, byte[]>("[Content_Types].xml", Encoding.UTF8.GetBytes(contentTypes)));
            entries.Add(new KeyValuePair<string, byte[]>("_rels/.rels", Encoding.UTF8.GetBytes(rels)));
            entries.Add(new KeyValuePair<string, byte[]>("word/document.xml", Encoding.UTF8.GetBytes(body.ToString())));

            using (FileStream fs = new FileStream(filePath, FileMode.Create, FileAccess.Write))
            using (BinaryWriter bw = new BinaryWriter(fs))
            {
                List<byte[]> centralDir = new List<byte[]>();
                for (int i = 0; i < entries.Count; i++)
                {
                    byte[] nameBytes = Encoding.UTF8.GetBytes(entries[i].Key);
                    byte[] data = entries[i].Value;
                    uint crc = ComputeCrc32(data);
                    uint offset = (uint)fs.Position;

                    // Local file header
                    bw.Write(0x04034B50u);
                    bw.Write((ushort)20);
                    bw.Write((ushort)0x0800); // UTF-8 filename flag
                    bw.Write((ushort)0);      // STORE
                    bw.Write((ushort)0);
                    bw.Write((ushort)0);
                    bw.Write(crc);
                    bw.Write((uint)data.Length);
                    bw.Write((uint)data.Length);
                    bw.Write((ushort)nameBytes.Length);
                    bw.Write((ushort)0);
                    bw.Write(nameBytes);
                    bw.Write(data);

                    using (MemoryStream cms = new MemoryStream())
                    using (BinaryWriter cbw = new BinaryWriter(cms))
                    {
                        cbw.Write(0x02014B50u);
                        cbw.Write((ushort)20);
                        cbw.Write((ushort)20);
                        cbw.Write((ushort)0x0800);
                        cbw.Write((ushort)0);
                        cbw.Write((ushort)0);
                        cbw.Write((ushort)0);
                        cbw.Write(crc);
                        cbw.Write((uint)data.Length);
                        cbw.Write((uint)data.Length);
                        cbw.Write((ushort)nameBytes.Length);
                        cbw.Write((ushort)0);
                        cbw.Write((ushort)0);
                        cbw.Write((ushort)0);
                        cbw.Write((ushort)0);
                        cbw.Write(0u);
                        cbw.Write(offset);
                        cbw.Write(nameBytes);
                        centralDir.Add(cms.ToArray());
                    }
                }

                uint cdStart = (uint)fs.Position;
                uint cdSize = 0;
                for (int i = 0; i < centralDir.Count; i++)
                {
                    bw.Write(centralDir[i]);
                    cdSize += (uint)centralDir[i].Length;
                }

                // End of central directory record
                bw.Write(0x06054B50u);
                bw.Write((ushort)0);
                bw.Write((ushort)0);
                bw.Write((ushort)entries.Count);
                bw.Write((ushort)entries.Count);
                bw.Write(cdSize);
                bw.Write(cdStart);
                bw.Write((ushort)0);
            }
        }
    }
}
