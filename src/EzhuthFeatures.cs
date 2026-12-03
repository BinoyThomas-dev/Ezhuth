// Ezhuth (എഴുത്ത്) v1.5 - Shared Productivity, Normalization, Snippets, Offline Spell/Grammar & Optional AI Assist
// Developed by Binoy Thomas | Open Source Software (MIT License)
// 100% .NET Framework 4.0 / C# 5.0 compatible — zero external dependencies.

using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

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
        private readonly HashSet<string> _mlWords = new HashSet<string>();
        private readonly HashSet<string> _enWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _customWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private string _customPath = string.Empty;

        private static readonly string[] MlSuffixes = new string[]
        {
            "കളുടെ", "കളിൽ", "കൾക്ക്", "കളെ", "കൾ", "യുടെ", "യിൽ", "യ്ക്ക്", "യ്ക്ക്",
            "ത്തിന്റെ", "ത്തിൽ", "ത്തിന്", "ത്തെ", "ത്തോട്", "ആണ്", "ആയി", "എന്ന്",
            "ഉള്ള", "ഇല്ല", "ഉം", "ഇൽ", "ഓട്", "ക്ക്", "ന്റെ", "ൽ", "ൻ", "ർ"
        };

        public int MalayalamWordCount { get { return _mlWords.Count; } }
        public int EnglishWordCount { get { return _enWords.Count; } }

        public void LoadDictionaries(string dictDir)
        {
            _mlWords.Clear();
            _enWords.Clear();
            _customWords.Clear();
            _customPath = Path.Combine(dictDir, "custom_words.txt");

            LoadWordList(Path.Combine(dictDir, "ml_words.txt"), _mlWords);
            LoadWordList(Path.Combine(dictDir, "en_words.txt"), _enWords);
            LoadWordList(_customPath, _customWords);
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

        private bool IsKnownMalayalam(string word)
        {
            if (_mlWords.Contains(word) || _customWords.Contains(word)) return true;
            foreach (string suf in MlSuffixes)
            {
                if (word.Length > suf.Length + 1 && word.EndsWith(suf, StringComparison.Ordinal))
                {
                    string stem = word.Substring(0, word.Length - suf.Length);
                    if (_mlWords.Contains(stem) || _customWords.Contains(stem)) return true;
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
            string best = "";
            int bestDist = 3;
            string probe = ignoreCase ? word.ToLowerInvariant() : word;
            foreach (string cand in dict)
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
}
