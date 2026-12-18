// Ezhuth Editor (എഴുത്ത് എഡിറ്റർ) v1.6.0 - High-DPI Modern Malayalam & English Unicode Editor
// Developed by Binoy Thomas | MIT License
// New in v1.6.0:
// - Offline Malayalam & English Spell + Grammar + Orthography Checker (F7)
// - Optional AI Proofread & Grammar Assist (Local Ollama or Gemini API — 100% opt-in)
// - One-Click Clean Copy (Unicode 5.1+ Malayalam normalizer)
// - Live Malayalam Reading/Speaking Time Estimator (~135 wpm) in status bar
// - Export as HTML & Print / Save as PDF (PrintDocument)
// - Dark / Sepia / Light Focus Mode Themes (View -> Theme)

using System;
using System.Collections.Generic;
using System.Configuration;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Ezhuth
{
    public class ModernRichTextBox : RichTextBox
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr LoadLibrary(string lpFileName);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private const int EM_SETLANGOPTIONS = 0x0478;
        private const int IMF_AUTOFONT = 0x0002;
        private const int IMF_DUALFONT = 0x0080;

        private static IntPtr _msftEditHandle = IntPtr.Zero;

        protected override CreateParams CreateParams
        {
            get
            {
                if (_msftEditHandle == IntPtr.Zero) _msftEditHandle = LoadLibrary("msftedit.dll");
                CreateParams cp = base.CreateParams;
                if (_msftEditHandle != IntPtr.Zero) cp.ClassName = "RICHEDIT50W";
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try { SendMessage(Handle, EM_SETLANGOPTIONS, IntPtr.Zero, (IntPtr)(IMF_AUTOFONT | IMF_DUALFONT)); } catch { }
        }
    }

    public class EzhuthEditorForm : Form
    {
        private const string DeveloperLinkedInUrl = "https://www.linkedin.com/in/binoythomas7";

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        private readonly ModernRichTextBox _editor;
        private readonly ComboBox _fontBox;
        private readonly ComboBox _sizeBox;
        private readonly ToolStripStatusLabel _statusStats;
        private readonly ToolStripStatusLabel _statusFile;
        private readonly ToolStripStatusLabel _statusAutoSave;
        private readonly ToolStrip _toolbar;
        private readonly MenuStrip _menu;
        private readonly StatusStrip _statusBar;
        private readonly string _appDir;
        private readonly int _wordLimit;
        private readonly Image _logoImage;
        private readonly float _dpiScale;
        private readonly SpellGrammarChecker _checker;

        private string _currentFilePath = string.Empty;
        private string _currentTheme = "Light";
        private bool _isDirty = false;
        private bool _initialPromptShown = false;

        private bool _autoSaveEnabled = true;
        private int _initialPromptMinutes = 1;
        private int _autoSaveIntervalMinutes = 1;
        private readonly Timer _initialPromptTimer;
        private readonly Timer _autoSaveTimer;
        private readonly Timer _statsDebounceTimer;

        private ToolStripMenuItem _mnuAutoSaveToggle;
        private ToolStripMenuItem _mnuAlwaysOnTop;
        private readonly Dictionary<int, ToolStripMenuItem> _intervalMenuItems = new Dictionary<int, ToolStripMenuItem>();
        private readonly Dictionary<string, ToolStripMenuItem> _themeMenuItems = new Dictionary<string, ToolStripMenuItem>(StringComparer.OrdinalIgnoreCase);

        private string _printBuffer = string.Empty;
        private int _printCharIndex = 0;

        private static readonly string[] PreferredOpenFonts = new string[]
        {
            "Manjari", "Gayathri", "Meera", "Rachana",
            "Noto Sans Malayalam", "Noto Serif Malayalam",
            "Chilanka", "Anek Malayalam", "Tiro Malayalam",
            "Inter", "Noto Sans", "Noto Serif", "Noto Sans Mono",
            "Liberation Sans", "Liberation Serif", "DejaVu Sans", "DejaVu Serif"
        };

        private static float GetSystemDpiScale()
        {
            try { using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) { if (g.DpiX > 0) return g.DpiX / 96f; } } catch { }
            return 1.0f;
        }
        private int S(int px) { return (int)Math.Round(px * _dpiScale); }

        public EzhuthEditorForm()
        {
            _dpiScale = GetSystemDpiScale();
            _appDir = AppDomain.CurrentDomain.BaseDirectory;
            _logoImage = LoadLogoImage(_appDir);
            _checker = new SpellGrammarChecker();
            _checker.LoadDictionaries(Path.Combine(_appDir, "dict"));

            int.TryParse(ConfigurationManager.AppSettings["Totalwordlimit"], out _wordLimit);
            string defaultFont = ConfigurationManager.AppSettings["Editorfont"] ?? "Manjari";
            float defaultSize = 14f;
            float.TryParse(ConfigurationManager.AppSettings["Fontsize"], out defaultSize);
            if (defaultSize < 8f) defaultSize = 14f;
            string cfgTheme = ConfigurationManager.AppSettings["EditorTheme"];
            if (!string.IsNullOrEmpty(cfgTheme)) _currentTheme = cfgTheme;

            string cfgAuto = ConfigurationManager.AppSettings["AutoSaveEnabled"];
            if (string.Equals(cfgAuto, "N", StringComparison.OrdinalIgnoreCase)) _autoSaveEnabled = false;
            int parsedInit;
            if (int.TryParse(ConfigurationManager.AppSettings["InitialSavePromptMinutes"], out parsedInit) && parsedInit >= 1 && parsedInit <= 60)
                _initialPromptMinutes = parsedInit;
            int parsedInt;
            if (int.TryParse(ConfigurationManager.AppSettings["AutoSaveIntervalMinutes"], out parsedInt) && parsedInt >= 1 && parsedInt <= 60)
                _autoSaveIntervalMinutes = parsedInt;

            Text = "Ezhuth Editor (എഴുത്ത്) v1.6.0 — Open Source Malayalam & English Editor";
            Width = S(1060);
            Height = S(700);
            StartPosition = FormStartPosition.CenterScreen;
            ApplyWindowIcon();

            _menu = BuildMenu();
            _toolbar = new ToolStrip();
            _toolbar.BackColor = Color.FromArgb(247, 243, 232);

            _fontBox = new ComboBox() { DropDownStyle = ComboBoxStyle.DropDownList, Width = S(200) };
            PopulateFonts(_fontBox, defaultFont);
            _fontBox.SelectedIndexChanged += delegate { ApplySelectedFont(); };

            _sizeBox = new ComboBox() { DropDownStyle = ComboBoxStyle.DropDownList, Width = S(58) };
            foreach (string sz in new string[] { "10", "11", "12", "14", "16", "18", "20", "24", "28", "36" }) _sizeBox.Items.Add(sz);
            _sizeBox.SelectedItem = ((int)defaultSize).ToString();
            if (_sizeBox.SelectedIndex < 0) _sizeBox.SelectedItem = "14";
            _sizeBox.SelectedIndexChanged += delegate { ApplySelectedFont(); };

            _toolbar.Items.Add(new ToolStripButton("New", null, delegate { NewDoc(); }));
            _toolbar.Items.Add(new ToolStripButton("Open", null, delegate { OpenDoc(); }));
            _toolbar.Items.Add(new ToolStripButton("Save", null, delegate { SaveDoc(false); }));
            _toolbar.Items.Add(new ToolStripSeparator());
            _toolbar.Items.Add(new ToolStripLabel("Font: "));
            _toolbar.Items.Add(new ToolStripControlHost(_fontBox));
            _toolbar.Items.Add(new ToolStripLabel(" Size: "));
            _toolbar.Items.Add(new ToolStripControlHost(_sizeBox));
            _toolbar.Items.Add(new ToolStripSeparator());

            ToolStripButton btnBold = new ToolStripButton("B", null, delegate { ToggleFontStyle(FontStyle.Bold); }) { Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
            ToolStripButton btnItalic = new ToolStripButton("I", null, delegate { ToggleFontStyle(FontStyle.Italic); }) { Font = new Font("Segoe UI", 9f, FontStyle.Italic) };
            ToolStripButton btnUnder = new ToolStripButton("U", null, delegate { ToggleFontStyle(FontStyle.Underline); }) { Font = new Font("Segoe UI", 9f, FontStyle.Underline) };
            _toolbar.Items.Add(btnBold);
            _toolbar.Items.Add(btnItalic);
            _toolbar.Items.Add(btnUnder);
            _toolbar.Items.Add(new ToolStripSeparator());
            _toolbar.Items.Add(new ToolStripButton("Spell/Grammar (F7)", null, delegate { ShowSpellGrammarDialog(); }));
            _toolbar.Items.Add(new ToolStripButton("Clean Copy", null, delegate { CleanCopyToClipboard(); }));

            _statsDebounceTimer = new Timer() { Interval = 250 };
            _statsDebounceTimer.Tick += delegate { _statsDebounceTimer.Stop(); UpdateStats(); };

            _editor = new ModernRichTextBox();
            _editor.Dock = DockStyle.Fill;
            _editor.BorderStyle = BorderStyle.None;
            _editor.AcceptsTab = true;
            _editor.DetectUrls = false;
            _editor.Font = CreateSafeFont(defaultFont, defaultSize);
            _editor.TextChanged += delegate
            {
                _isDirty = true;
                _statsDebounceTimer.Stop();
                _statsDebounceTimer.Start();
            };

            _statusBar = new StatusStrip();
            _statusFile = new ToolStripStatusLabel("Untitled");
            _statusAutoSave = new ToolStripStatusLabel("");
            _statusStats = new ToolStripStatusLabel("Words: 0 | ~0s read | Chars: 0") { Spring = true, TextAlign = ContentAlignment.MiddleRight };
            _statusBar.Items.Add(_statusFile);
            _statusBar.Items.Add(new ToolStripStatusLabel("  |  "));
            _statusBar.Items.Add(_statusAutoSave);
            _statusBar.Items.Add(_statusStats);

            Controls.Add(_editor);
            Controls.Add(_toolbar);
            Controls.Add(_menu);
            Controls.Add(_statusBar);
            MainMenuStrip = _menu;

            _initialPromptTimer = new Timer() { Interval = _initialPromptMinutes * 60 * 1000 };
            _initialPromptTimer.Tick += OnInitialSavePromptTick;
            _initialPromptTimer.Start();

            _autoSaveTimer = new Timer() { Interval = _autoSaveIntervalMinutes * 60 * 1000 };
            _autoSaveTimer.Tick += OnAutoSaveTick;
            if (_autoSaveEnabled) _autoSaveTimer.Start();

            FormClosing += OnEditorFormClosing;
            ApplyTheme(_currentTheme, false);
            UpdateAutoSaveUi();
            UpdateStats();
        }

        private static Image LoadLogoImage(string appDir)
        {
            string pngPath = Path.Combine(appDir, "Ezhuth.png");
            if (File.Exists(pngPath))
            {
                try { using (FileStream fs = new FileStream(pngPath, FileMode.Open, FileAccess.Read)) return new Bitmap(Image.FromStream(fs)); }
                catch { }
            }
            return null;
        }

        private void ApplyWindowIcon()
        {
            string icoPath = Path.Combine(_appDir, "Ezhuth.ico");
            if (File.Exists(icoPath)) { try { Icon = new Icon(icoPath); return; } catch { } }
            if (_logoImage != null)
            {
                try
                {
                    using (Bitmap bmp = new Bitmap(32, 32))
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(_logoImage, 0, 0, 32, 32);
                        Icon = Icon.FromHandle(bmp.GetHicon());
                        return;
                    }
                }
                catch { }
            }
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        }

        private MenuStrip BuildMenu()
        {
            MenuStrip ms = new MenuStrip();
            ms.BackColor = Color.FromArgb(247, 243, 232);

            ToolStripMenuItem mFile = new ToolStripMenuItem("&File");
            mFile.DropDownItems.Add(MakeItem("&New", Keys.Control | Keys.N, delegate { NewDoc(); }));
            mFile.DropDownItems.Add(MakeItem("&Open...", Keys.Control | Keys.O, delegate { OpenDoc(); }));
            mFile.DropDownItems.Add(MakeItem("&Save", Keys.Control | Keys.S, delegate { SaveDoc(false); }));
            mFile.DropDownItems.Add("Save &As...", null, delegate { SaveDoc(true); });
            mFile.DropDownItems.Add(new ToolStripSeparator());
            mFile.DropDownItems.Add("Export as &HTML...", null, delegate { ExportAsHtml(); });
            mFile.DropDownItems.Add(MakeItem("&Print / Save as PDF...", Keys.Control | Keys.P, delegate { PrintDocumentDialog(); }));
            mFile.DropDownItems.Add(new ToolStripSeparator());
            mFile.DropDownItems.Add("A&uto Save Settings...", null, delegate { ShowAutoSaveSettingsDialog(); });
            mFile.DropDownItems.Add("&Quit", null, delegate { Close(); });

            ToolStripMenuItem mEdit = new ToolStripMenuItem("&Edit");
            mEdit.DropDownItems.Add(MakeItem("Cu&t", Keys.Control | Keys.X, delegate { _editor.Cut(); }));
            mEdit.DropDownItems.Add(MakeItem("&Copy", Keys.Control | Keys.C, delegate { _editor.Copy(); }));
            mEdit.DropDownItems.Add(MakeItem("&Paste", Keys.Control | Keys.V, delegate { _editor.Paste(); }));
            mEdit.DropDownItems.Add(new ToolStripSeparator());
            mEdit.DropDownItems.Add(MakeItem("Select &All", Keys.Control | Keys.A, delegate { _editor.SelectAll(); }));
            mEdit.DropDownItems.Add(MakeItem("&Find && Replace...", Keys.Control | Keys.H, delegate { ShowFindReplaceDialog(); }));

            ToolStripMenuItem mView = new ToolStripMenuItem("&View");
            ToolStripMenuItem mTheme = new ToolStripMenuItem("&Focus Theme");
            foreach (string tName in new string[] { "Light", "Sepia", "Dark" })
            {
                string cap = tName;
                ToolStripMenuItem ti = new ToolStripMenuItem(cap);
                ti.Click += delegate { ApplyTheme(cap, true); };
                _themeMenuItems[cap] = ti;
                mTheme.DropDownItems.Add(ti);
            }
            mView.DropDownItems.Add(mTheme);

            ToolStripMenuItem mFormat = new ToolStripMenuItem("F&ormat");
            ToolStripMenuItem mAlign = new ToolStripMenuItem("&Alignment");
            mAlign.DropDownItems.Add("&Left", null, delegate { _editor.SelectionAlignment = HorizontalAlignment.Left; });
            mAlign.DropDownItems.Add("&Centre", null, delegate { _editor.SelectionAlignment = HorizontalAlignment.Center; });
            mAlign.DropDownItems.Add("&Right", null, delegate { _editor.SelectionAlignment = HorizontalAlignment.Right; });
            mFormat.DropDownItems.Add(mAlign);

            ToolStripMenuItem mStyle = new ToolStripMenuItem("Font &Style");
            mStyle.DropDownItems.Add(MakeItem("&Bold", Keys.Control | Keys.B, delegate { ToggleFontStyle(FontStyle.Bold); }));
            mStyle.DropDownItems.Add(MakeItem("&Italic", Keys.Control | Keys.I, delegate { ToggleFontStyle(FontStyle.Italic); }));
            mStyle.DropDownItems.Add(MakeItem("&Underline", Keys.Control | Keys.U, delegate { ToggleFontStyle(FontStyle.Underline); }));
            mFormat.DropDownItems.Add(mStyle);

            ToolStripMenuItem mType = new ToolStripMenuItem("Font &Type");
            mType.DropDownItems.Add("&Malayalam Font (Manjari)", null, delegate { SelectFontFamily("Manjari"); });
            mType.DropDownItems.Add("&English Font (Inter)", null, delegate { SelectFontFamily("Inter"); });
            mFormat.DropDownItems.Add(mType);

            mFormat.DropDownItems.Add("Set &Font...", null, delegate { ShowFontDialog(); });
            mFormat.DropDownItems.Add("&Normalize & Clean Malayalam Text", null, delegate
            {
                _editor.Text = MalayalamNormalizer.Clean(_editor.Text);
                _isDirty = true;
                _statusFile.Text = "Malayalam Unicode normalized";
            });

            ToolStripMenuItem mTools = new ToolStripMenuItem("&Tools");
            mTools.DropDownItems.Add(MakeItem("&Spell && Grammar Check (Offline)...", Keys.F7, delegate { ShowSpellGrammarDialog(); }));
            mTools.DropDownItems.Add("&AI Proofread && Grammar (Optional)...", null, delegate { ShowAiProofreadDialog(); });
            mTools.DropDownItems.Add(new ToolStripSeparator());
            mTools.DropDownItems.Add("&Character Picker...", null, delegate { ShowEditorCharacterPicker(); });
            mTools.DropDownItems.Add("&Voice Typing Tip (Windows: Win + H)", null, delegate
            {
                MessageBox.Show("Press Windows Key + H anywhere in Ezhuth Editor to start Windows Voice Typing (Malayalam & English dictation supported on Windows 10/11).",
                    "Voice Typing — Ezhuth Editor", MessageBoxButtons.OK, MessageBoxIcon.Information);
            });
            ToolStripMenuItem mHyphen = new ToolStripMenuItem("&Hyphenation");
            mHyphen.DropDownItems.Add("&Remove Hyphens", null, delegate { _editor.Text = _editor.Text.Replace("\u00AD", ""); _statusFile.Text = "Soft hyphens removed"; });
            mTools.DropDownItems.Add(mHyphen);

            _mnuAlwaysOnTop = new ToolStripMenuItem("&Always on Top");
            _mnuAlwaysOnTop.Checked = TopMost;
            _mnuAlwaysOnTop.Click += delegate { TopMost = !TopMost; _mnuAlwaysOnTop.Checked = TopMost; };
            mTools.DropDownItems.Add(_mnuAlwaysOnTop);
            mTools.DropDownItems.Add("Open Bundled &Fonts Folder", null, delegate { LaunchLocal("fonts"); });

            ToolStripMenuItem mConv = new ToolStripMenuItem("&Convert");
            mConv.DropDownItems.Add("&Clean Copy (Normalized Unicode for Web / WhatsApp / InDesign)", null, delegate { CleanCopyToClipboard(); });
            mConv.DropDownItems.Add(new ToolStripSeparator());
            mConv.DropDownItems.Add("ASCII → Malayalam &Unicode", null, delegate { RunConverter(@"convertor\ASCIITOUNI.txt", "ASCII to Unicode"); });
            mConv.DropDownItems.Add("Malayalam Unicode → &Legacy ASCII", null, delegate { RunConverter(@"convertor\UnicodetoASCII.txt", "Unicode to Legacy ASCII"); });
            mConv.DropDownItems.Add("Malayalam Unicode → &ML-TT ASCII", null, delegate { RunConverter(@"convertor\UnicodetoASCIIML.txt", "Unicode to ML-TT ASCII"); });
            mConv.DropDownItems.Add(new ToolStripSeparator());

            ToolStripMenuItem mCopyTo = new ToolStripMenuItem("&Copy to...");
            mCopyTo.DropDownItems.Add("&Unicode", null, delegate { CopyConverted(@"convertor\ASCIITOUNI.txt", "Unicode"); });
            mCopyTo.DropDownItems.Add("&Legacy ASCII", null, delegate { CopyConverted(@"convertor\UnicodetoASCII.txt", "Legacy ASCII"); });
            mCopyTo.DropDownItems.Add("&ML-TT ASCII", null, delegate { CopyConverted(@"convertor\UnicodetoASCIIML.txt", "ML-TT ASCII"); });
            mConv.DropDownItems.Add(mCopyTo);

            ToolStripMenuItem mPasteFrom = new ToolStripMenuItem("&Paste from...");
            mPasteFrom.DropDownItems.Add("ASCII → &Unicode", null, delegate { PasteConverted(@"convertor\ASCIITOUNI.txt", "Unicode"); });
            mPasteFrom.DropDownItems.Add("Unicode → &Legacy ASCII", null, delegate { PasteConverted(@"convertor\UnicodetoASCII.txt", "Legacy ASCII"); });
            mPasteFrom.DropDownItems.Add("Unicode → &ML-TT ASCII", null, delegate { PasteConverted(@"convertor\UnicodetoASCIIML.txt", "ML-TT ASCII"); });
            mConv.DropDownItems.Add(mPasteFrom);

            ToolStripMenuItem mSettings = new ToolStripMenuItem("&Settings");
            _mnuAutoSaveToggle = new ToolStripMenuItem("Enable Auto-Save");
            _mnuAutoSaveToggle.Checked = _autoSaveEnabled;
            _mnuAutoSaveToggle.Click += delegate { _autoSaveEnabled = !_autoSaveEnabled; ApplyAutoSaveTimers(); PersistSettings(); UpdateAutoSaveUi(); };
            mSettings.DropDownItems.Add(_mnuAutoSaveToggle);

            ToolStripMenuItem mInterval = new ToolStripMenuItem("Auto-Save Interval");
            foreach (int mins in new int[] { 1, 2, 5, 10, 15, 30 })
            {
                int captured = mins;
                ToolStripMenuItem item = new ToolStripMenuItem(mins == 1 ? "Every 1 minute (Default)" : string.Format("Every {0} minutes", mins));
                item.Click += delegate { _autoSaveIntervalMinutes = captured; _autoSaveEnabled = true; ApplyAutoSaveTimers(); PersistSettings(); UpdateAutoSaveUi(); };
                _intervalMenuItems[mins] = item;
                mInterval.DropDownItems.Add(item);
            }
            mSettings.DropDownItems.Add(mInterval);
            mSettings.DropDownItems.Add(new ToolStripSeparator());
            mSettings.DropDownItems.Add("Auto-Save Settings...", null, delegate { ShowAutoSaveSettingsDialog(); });

            ToolStripMenuItem mHelp = new ToolStripMenuItem("&Help");
            mHelp.DropDownItems.Add("&Help Topics (README)", null, delegate { LaunchLocal("README.md"); });
            ToolStripMenuItem mKbdHelp = new ToolStripMenuItem("&Keyboard Layouts");
            mKbdHelp.DropDownItems.Add("Script Layout (Script.pdf)", null, delegate { LaunchLocal("Script.pdf"); });
            mKbdHelp.DropDownItems.Add("InScript Layout (Inscript.pdf)", null, delegate { LaunchLocal("Inscript.pdf"); });
            mHelp.DropDownItems.Add(mKbdHelp);
            mHelp.DropDownItems.Add("Open Source &License (MIT)", null, delegate { LaunchLocal("LICENSE"); });
            mHelp.DropDownItems.Add(new ToolStripSeparator());
            mHelp.DropDownItems.Add("Check for &Updates...", null,
                delegate { EzhuthUpdater.CheckNowAsync(this, Icon, _dpiScale, "EzhuthEditor.exe"); });
            ToolStripMenuItem mAutoUpdate = new ToolStripMenuItem("Check for Updates on Startup");
            mAutoUpdate.Checked = EzhuthUpdater.IsAutoCheckEnabled();
            mAutoUpdate.Click += delegate
            {
                mAutoUpdate.Checked = !mAutoUpdate.Checked;
                EzhuthUpdater.SetAutoCheckEnabled(mAutoUpdate.Checked);
            };
            mHelp.DropDownItems.Add(mAutoUpdate);
            mHelp.DropDownItems.Add(new ToolStripSeparator());
            mHelp.DropDownItems.Add("&About Ezhuth (എഴുത്ത്)...", null, delegate { ShowEditorAboutDialog(); });

            ms.Items.AddRange(new ToolStripItem[] { mFile, mEdit, mView, mFormat, mTools, mConv, mSettings, mHelp });
            return ms;
        }

        private static ToolStripMenuItem MakeItem(string text, Keys shortcut, EventHandler onClick)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text, null, onClick);
            item.ShortcutKeys = shortcut;
            return item;
        }

        private void ApplyTheme(string themeName, bool persist)
        {
            _currentTheme = themeName;
            foreach (KeyValuePair<string, ToolStripMenuItem> kv in _themeMenuItems)
                kv.Value.Checked = string.Equals(kv.Key, themeName, StringComparison.OrdinalIgnoreCase);

            if (string.Equals(themeName, "Dark", StringComparison.OrdinalIgnoreCase))
            {
                _editor.BackColor = Color.FromArgb(24, 28, 36);
                _editor.ForeColor = Color.FromArgb(236, 240, 245);
            }
            else if (string.Equals(themeName, "Sepia", StringComparison.OrdinalIgnoreCase))
            {
                _editor.BackColor = Color.FromArgb(250, 244, 230);
                _editor.ForeColor = Color.FromArgb(46, 38, 28);
            }
            else
            {
                _editor.BackColor = Color.White;
                _editor.ForeColor = Color.FromArgb(15, 23, 42);
            }
            if (persist) PersistSettings();
        }

        private void CleanCopyToClipboard()
        {
            string src = _editor.SelectionLength > 0 ? _editor.SelectedText : _editor.Text;
            if (string.IsNullOrEmpty(src)) return;
            Clipboard.SetText(MalayalamNormalizer.Clean(src));
            _statusFile.Text = "Clean Copy complete (Unicode normalized)";
        }

        private void ShowSpellGrammarDialog()
        {
            List<ProofIssue> issues = _checker.Analyze(_editor.Text);
            using (Form dlg = new Form())
            {
                dlg.AutoScaleMode = AutoScaleMode.None;
                dlg.Text = "Offline Spell & Grammar Check — Ezhuth Editor";
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.ClientSize = new Size(S(560), S(390));
                if (Icon != null) dlg.Icon = Icon;

                Label lblHeader = new Label()
                {
                    Text = issues.Count == 0
                        ? "No spelling, orthography, or repeated-word issues found!"
                        : string.Format("Found {0} issue(s). Select an item to review or fix:", issues.Count),
                    Location = new Point(S(16), S(14)),
                    AutoSize = true,
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
                };

                ListBox lb = new ListBox() { Location = new Point(S(16), S(44)), Size = new Size(S(528), S(245)), Font = new Font("Noto Sans Malayalam", 9.5f) };
                foreach (ProofIssue iss in issues) lb.Items.Add(iss);

                Button btnFix = new Button() { Text = "Replace Selected", Location = new Point(S(16), S(304)), Size = new Size(S(130), S(34)) };
                Button btnFixOrtho = new Button() { Text = "Fix All Orthography", Location = new Point(S(154), S(304)), Size = new Size(S(145), S(34)) };
                Button btnAddDict = new Button() { Text = "Add to Dictionary", Location = new Point(S(307), S(304)), Size = new Size(S(130), S(34)) };
                Button btnClose = new Button() { Text = "Close", DialogResult = DialogResult.OK, Location = new Point(S(454), S(304)), Size = new Size(S(90), S(34)) };

                btnFix.Click += delegate
                {
                    ProofIssue sel = lb.SelectedItem as ProofIssue;
                    if (sel == null) return;
                    if (sel.Index >= 0 && sel.Index + sel.Length <= _editor.Text.Length)
                    {
                        _editor.Select(sel.Index, sel.Length);
                        _editor.SelectedText = sel.Suggestion ?? "";
                        _isDirty = true;
                        issues = _checker.Analyze(_editor.Text);
                        lb.Items.Clear();
                        foreach (ProofIssue x in issues) lb.Items.Add(x);
                        lblHeader.Text = issues.Count == 0 ? "All issues fixed!" : string.Format("{0} issue(s) remaining:", issues.Count);
                    }
                };
                btnFixOrtho.Click += delegate
                {
                    _editor.Text = MalayalamNormalizer.Clean(_editor.Text);
                    _isDirty = true;
                    issues = _checker.Analyze(_editor.Text);
                    lb.Items.Clear();
                    foreach (ProofIssue x in issues) lb.Items.Add(x);
                    lblHeader.Text = issues.Count == 0 ? "Orthography cleaned — no issues left!" : string.Format("{0} issue(s) remaining:", issues.Count);
                };
                btnAddDict.Click += delegate
                {
                    ProofIssue sel = lb.SelectedItem as ProofIssue;
                    if (sel == null) return;
                    _checker.AddCustomWord(sel.Word);
                    lb.Items.Remove(sel);
                    lblHeader.Text = "Added \"" + sel.Word + "\" to custom dictionary.";
                };

                dlg.Controls.AddRange(new Control[] { lblHeader, lb, btnFix, btnFixOrtho, btnAddDict, btnClose });
                dlg.AcceptButton = btnClose;
                dlg.ShowDialog(this);
            }
        }

        private void ShowAiProofreadDialog()
        {
            string targetText = _editor.SelectionLength > 0 ? _editor.SelectedText : _editor.Text;
            if (string.IsNullOrWhiteSpace(targetText))
            {
                MessageBox.Show("Type or select some text first to proofread.", "AI Proofread", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string savedProv = ConfigurationManager.AppSettings["AiProvider"] ?? "Ollama";
            string savedEndpoint = ConfigurationManager.AppSettings["AiEndpoint"] ?? "http://localhost:11434";
            string savedModel = ConfigurationManager.AppSettings["AiModel"] ?? "llama3";
            string savedKey = ConfigurationManager.AppSettings["AiApiKey"] ?? "";

            using (Form dlg = new Form())
            {
                dlg.AutoScaleMode = AutoScaleMode.None;
                dlg.Text = "Optional AI Proofread & Grammar Assist (Opt-In)";
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.ClientSize = new Size(S(560), S(430));
                if (Icon != null) dlg.Icon = Icon;

                Label lProv = new Label() { Text = "Provider:", Location = new Point(S(16), S(16)), AutoSize = true };
                ComboBox cbProv = new ComboBox() { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(S(96), S(13)), Width = S(170) };
                cbProv.Items.AddRange(new object[] { "Ollama (Local Offline)", "Gemini API (Your Key)" });
                cbProv.SelectedIndex = savedProv.StartsWith("Gemini", StringComparison.OrdinalIgnoreCase) ? 1 : 0;

                Label lKey = new Label() { Text = "API Key / URL:", Location = new Point(S(16), S(50)), AutoSize = true };
                TextBox tbKeyOrUrl = new TextBox() { Location = new Point(S(118), S(47)), Width = S(260), Text = cbProv.SelectedIndex == 1 ? savedKey : savedEndpoint };
                Label lMod = new Label() { Text = "Model:", Location = new Point(S(388), S(50)), AutoSize = true };
                TextBox tbModel = new TextBox() { Location = new Point(S(438), S(47)), Width = S(104), Text = savedModel };

                cbProv.SelectedIndexChanged += delegate
                {
                    tbKeyOrUrl.Text = cbProv.SelectedIndex == 1 ? savedKey : savedEndpoint;
                    tbModel.Enabled = (cbProv.SelectedIndex == 0);
                };
                tbModel.Enabled = (cbProv.SelectedIndex == 0);

                TextBox tbPreview = new TextBox() { Multiline = true, ScrollBars = ScrollBars.Vertical, Location = new Point(S(16), S(88)), Size = new Size(S(526), S(270)), Font = new Font("Noto Sans Malayalam", 10f), Text = "(Click 'Run Proofread' to review suggested Malayalam/English grammar improvements here...)" };

                Button btnRun = new Button() { Text = "Run Proofread", Location = new Point(S(16), S(374)), Size = new Size(S(125), S(34)) };
                Button btnApply = new Button() { Text = "Apply to Editor", Enabled = false, Location = new Point(S(304), S(374)), Size = new Size(S(130), S(34)) };
                Button btnCancel = new Button() { Text = "Close", DialogResult = DialogResult.Cancel, Location = new Point(S(444), S(374)), Size = new Size(S(98), S(34)) };

                btnRun.Click += delegate
                {
                    btnRun.Enabled = false;
                    tbPreview.Text = "Checking grammar & spelling...";
                    Application.DoEvents();
                    try
                    {
                        string result;
                        if (cbProv.SelectedIndex == 1)
                            result = AiProofreader.ProofreadWithGemini(tbKeyOrUrl.Text, targetText);
                        else
                            result = AiProofreader.ProofreadWithOllama(tbKeyOrUrl.Text, tbModel.Text, targetText);
                        tbPreview.Text = result;
                        btnApply.Enabled = !string.IsNullOrWhiteSpace(result);
                    }
                    catch (Exception ex)
                    {
                        tbPreview.Text = "Could not connect to AI provider: " + ex.Message;
                    }
                    finally { btnRun.Enabled = true; }
                };

                btnApply.Click += delegate
                {
                    if (_editor.SelectionLength > 0) _editor.SelectedText = tbPreview.Text;
                    else _editor.Text = tbPreview.Text;
                    _isDirty = true;
                    _statusFile.Text = "Applied AI Proofread suggestions";
                    dlg.DialogResult = DialogResult.OK;
                };

                dlg.Controls.AddRange(new Control[] { lProv, cbProv, lKey, tbKeyOrUrl, lMod, tbModel, tbPreview, btnRun, btnApply, btnCancel });
                dlg.ShowDialog(this);
            }
        }

        private void ExportAsHtml()
        {
            using (SaveFileDialog dlg = new SaveFileDialog() { Filter = "HTML Document (*.html)|*.html", FileName = "document.html" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                string escaped = _editor.Text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\n", "<br/>\n");
                string html =
                    "<!DOCTYPE html><html lang=\"ml\"><head><meta charset=\"utf-8\"/><title>Ezhuth Document</title>" +
                    "<style>body{font-family:'Manjari','Noto Sans Malayalam','Inter',sans-serif;font-size:16px;line-height:1.7;max-width:780px;margin:40px auto;padding:0 20px;color:#111;}</style>" +
                    "</head><body>\n" + escaped + "\n</body></html>";
                File.WriteAllText(dlg.FileName, html, new UTF8Encoding(true));
                _statusFile.Text = "Exported HTML: " + Path.GetFileName(dlg.FileName);
            }
        }

        private void PrintDocumentDialog()
        {
            _printBuffer = _editor.Text;
            _printCharIndex = 0;
            using (PrintDocument pd = new PrintDocument())
            {
                pd.DocumentName = string.IsNullOrEmpty(_currentFilePath) ? "Ezhuth Document" : Path.GetFileName(_currentFilePath);
                pd.PrintPage += delegate(object s, PrintPageEventArgs e)
                {
                    int charsFitted, linesFilled;
                    string remaining = _printBuffer.Substring(_printCharIndex);
                    e.Graphics.MeasureString(remaining, _editor.Font, e.MarginBounds.Size, StringFormat.GenericTypographic, out charsFitted, out linesFilled);
                    e.Graphics.DrawString(remaining.Substring(0, charsFitted), _editor.Font, Brushes.Black, e.MarginBounds, StringFormat.GenericTypographic);
                    _printCharIndex += charsFitted;
                    e.HasMorePages = (_printCharIndex < _printBuffer.Length);
                };
                using (PrintDialog dlg = new PrintDialog() { Document = pd })
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        try { pd.Print(); } catch (Exception ex) { MessageBox.Show("Print error: " + ex.Message, "Print", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                    }
                }
            }
        }

        private void ToggleFontStyle(FontStyle style)
        {
            Font current = _editor.SelectionFont ?? _editor.Font;
            _editor.SelectionFont = new Font(current.FontFamily, current.Size, current.Style ^ style);
        }

        private void SelectFontFamily(string family)
        {
            if (_fontBox.Items.Contains(family)) _fontBox.SelectedItem = family;
            else
            {
                Font f = CreateSafeFont(family, _editor.Font.Size);
                if (_editor.SelectionLength > 0) _editor.SelectionFont = f;
                else _editor.Font = f;
            }
        }

        private void ShowFontDialog()
        {
            using (FontDialog fd = new FontDialog() { Font = _editor.SelectionFont ?? _editor.Font })
            {
                if (fd.ShowDialog(this) == DialogResult.OK)
                {
                    if (_editor.SelectionLength > 0) _editor.SelectionFont = fd.Font;
                    else _editor.Font = fd.Font;
                }
            }
        }

        private void ShowFindReplaceDialog()
        {
            using (Form dlg = new Form())
            {
                dlg.AutoScaleMode = AutoScaleMode.None;
                dlg.Text = "Find & Replace — Ezhuth Editor";
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.ClientSize = new Size(S(400), S(170));
                if (Icon != null) dlg.Icon = Icon;

                Label l1 = new Label() { Text = "Find What:", Location = new Point(S(14), S(18)), AutoSize = true };
                TextBox tbFind = new TextBox() { Location = new Point(S(115), S(15)), Width = S(265) };
                Label l2 = new Label() { Text = "Replace With:", Location = new Point(S(14), S(56)), AutoSize = true };
                TextBox tbRep = new TextBox() { Location = new Point(S(115), S(53)), Width = S(265) };

                Button btnFind = new Button() { Text = "Find Next", Location = new Point(S(55), S(112)), Size = new Size(S(95), S(32)) };
                Button btnRep = new Button() { Text = "Replace All", Location = new Point(S(160), S(112)), Size = new Size(S(105), S(32)) };
                Button btnClose = new Button() { Text = "Close", DialogResult = DialogResult.Cancel, Location = new Point(S(275), S(112)), Size = new Size(S(85), S(32)) };

                btnFind.Click += delegate
                {
                    if (string.IsNullOrEmpty(tbFind.Text)) return;
                    int start = _editor.SelectionStart + _editor.SelectionLength;
                    int idx = _editor.Find(tbFind.Text, start, RichTextBoxFinds.None);
                    if (idx < 0) idx = _editor.Find(tbFind.Text, 0, RichTextBoxFinds.None);
                    if (idx >= 0) { _editor.Select(idx, tbFind.Text.Length); _editor.Focus(); }
                    else MessageBox.Show("Text not found.", "Find", MessageBoxButtons.OK, MessageBoxIcon.Information);
                };
                btnRep.Click += delegate
                {
                    if (string.IsNullOrEmpty(tbFind.Text)) return;
                    _editor.Text = _editor.Text.Replace(tbFind.Text, tbRep.Text);
                    _isDirty = true;
                    _statusFile.Text = "Replaced all occurrences";
                };

                dlg.Controls.AddRange(new Control[] { l1, tbFind, l2, tbRep, btnFind, btnRep, btnClose });
                dlg.CancelButton = btnClose;
                dlg.ShowDialog(this);
            }
        }

        private void ShowEditorCharacterPicker()
        {
            string[] chars = new string[]
            {
                "ൺ", "ൻ", "ർ", "ൽ", "ൾ", "ൿ",
                "അ", "ആ", "ഇ", "ഈ", "ഉ", "ഊ", "ഋ", "എ", "ഏ", "ഐ", "ഒ", "ഓ", "ഔ",
                "ക്ഷ", "ങ്ക", "ങ്ങ", "ഞ്ച", "ഞ്ഞ", "ണ്ട", "ന്ത", "ന്ദ", "മ്പ", "ന്റ", "റ്റ", "ത്ത", "ക്ക", "പ്പ",
                "₹", "—", "‘", "’", "“", "”"
            };
            using (Form dlg = new Form())
            {
                dlg.AutoScaleMode = AutoScaleMode.None;
                dlg.Text = "Character Picker — Click to Insert";
                dlg.FormBorderStyle = FormBorderStyle.FixedToolWindow;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.ClientSize = new Size(S(360), S(240));
                if (Icon != null) dlg.Icon = Icon;

                FlowLayoutPanel fp = new FlowLayoutPanel() { Dock = DockStyle.Fill, Padding = new Padding(S(8)), AutoScroll = true };
                Font f = CreateSafeFont("Manjari", 11f);
                foreach (string ch in chars)
                {
                    string captured = ch;
                    Button b = new Button() { Text = captured, Font = f, Size = new Size(S(44), S(36)), Margin = new Padding(S(2)) };
                    b.Click += delegate { _editor.SelectedText = captured; _isDirty = true; };
                    fp.Controls.Add(b);
                }
                dlg.Controls.Add(fp);
                dlg.ShowDialog(this);
            }
        }

        private void CopyConverted(string relTablePath, string label)
        {
            TextConvertor conv = new TextConvertor();
            if (!conv.LoadTable(Path.Combine(_appDir, relTablePath))) return;
            string src = _editor.SelectionLength > 0 ? _editor.SelectedText : _editor.Text;
            Clipboard.SetText(conv.Convert(src));
            _statusFile.Text = "Copied as " + label;
        }

        private void PasteConverted(string relTablePath, string label)
        {
            if (!Clipboard.ContainsText()) return;
            TextConvertor conv = new TextConvertor();
            if (!conv.LoadTable(Path.Combine(_appDir, relTablePath))) return;
            _editor.SelectedText = conv.Convert(Clipboard.GetText());
            _isDirty = true;
            _statusFile.Text = "Pasted as " + label;
        }

        private void LaunchLocal(string relPath)
        {
            string full = Path.Combine(_appDir, relPath);
            if (File.Exists(full) || Directory.Exists(full)) { try { Process.Start(full); } catch { } }
        }

        private void ShowEditorAboutDialog()
        {
            using (Form dlg = new Form())
            {
                dlg.AutoScaleMode = AutoScaleMode.None;
                dlg.Text = "About Ezhuth (എഴുത്ത്)";
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.BackColor = Color.White;
                dlg.Padding = new Padding(S(20));
                if (Icon != null) dlg.Icon = Icon;

                int contentW = S(520);
                TableLayoutPanel root = new TableLayoutPanel() { ColumnCount = 1, Dock = DockStyle.Fill };

                TableLayoutPanel hdr = new TableLayoutPanel() { ColumnCount = 2, RowCount = 2, AutoSize = true, Width = contentW, Margin = new Padding(0, 0, 0, S(12)) };
                PictureBox pic = new PictureBox() { Size = new Size(S(60), S(60)), SizeMode = PictureBoxSizeMode.Zoom, Margin = new Padding(0, 0, S(14), 0) };
                if (_logoImage != null) pic.Image = _logoImage;
                else if (Icon != null) pic.Image = Icon.ToBitmap();
                hdr.Controls.Add(pic, 0, 0);
                hdr.SetRowSpan(pic, 2);

                Label lblTitle = new Label() { Text = "Ezhuth Editor (എഴുത്ത്) v1.6.0", Font = new Font("Segoe UI", 13f, FontStyle.Bold), ForeColor = Color.FromArgb(10, 61, 98), AutoSize = true, UseMnemonic = false, Margin = new Padding(0, S(4), 0, S(2)) };
                Label lblSub = new Label() { Text = "Open-Source Malayalam & English Unicode Editor", Font = new Font("Segoe UI", 9.5f), ForeColor = Color.FromArgb(14, 138, 107), AutoSize = true, UseMnemonic = false };
                hdr.Controls.Add(lblTitle, 1, 0);
                hdr.Controls.Add(lblSub, 1, 1);
                root.Controls.Add(hdr);

                Label lblBody = new Label()
                {
                    UseMnemonic = false,
                    AutoSize = true,
                    MaximumSize = new Size(contentW, 0),
                    Font = new Font("Segoe UI", 9.5f),
                    ForeColor = Color.FromArgb(30, 41, 59),
                    Margin = new Padding(0, 0, 0, S(12)),
                    Text =
                        "License: MIT Open Source License (Free & Open Source Software)\n" +
                        "Features: Offline Spell/Grammar (F7), Optional AI Assist, Clean Copy,\n" +
                        "Reading Time, Dark/Sepia Themes, HTML/PDF Export, Auto-Save.\n" +
                        "Bundled Fonts: Manjari, Gayathri, Meera, Rachana, Noto, Inter, DejaVu.\n\n" +
                        "Publisher: Blue Moon foundation\nDeveloped by: Binoy Thomas (ബിനോയ് തോമസ്)"
                };
                root.Controls.Add(lblBody);

                LinkLabel lnk = new LinkLabel() { Text = "LinkedIn: " + DeveloperLinkedInUrl, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), AutoSize = true, Margin = new Padding(0, 0, 0, S(14)) };
                lnk.LinkClicked += delegate { try { Process.Start(DeveloperLinkedInUrl); } catch { } };
                root.Controls.Add(lnk);

                Panel btnRow = new Panel() { Width = contentW, Height = S(34) };
                Button btnClose = new Button() { Text = "Close", Font = new Font("Segoe UI", 9f), DialogResult = DialogResult.OK, Size = new Size(S(88), S(30)), Location = new Point(contentW - S(88), 0) };
                btnRow.Controls.Add(btnClose);
                root.Controls.Add(btnRow);

                dlg.Controls.Add(root);
                dlg.AcceptButton = btnClose;
                dlg.ClientSize = new Size(S(560), S(360));
                dlg.ShowDialog(this);
            }
        }

        private void OnInitialSavePromptTick(object sender, EventArgs e)
        {
            _initialPromptTimer.Stop();
            if (_initialPromptShown || !string.IsNullOrEmpty(_currentFilePath)) return;
            _initialPromptShown = true;
            DialogResult ans = MessageBox.Show(
                string.Format("It has been {0} minute(s) since you opened this document.\nSave now to enable automatic saving every {1} minute(s)?",
                    _initialPromptMinutes, _autoSaveIntervalMinutes),
                "Save Document - Ezhuth Editor", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (ans == DialogResult.Yes) SaveDoc(true);
        }

        private void OnAutoSaveTick(object sender, EventArgs e)
        {
            if (!_autoSaveEnabled || string.IsNullOrEmpty(_currentFilePath) || !_isDirty) return;
            try
            {
                WriteCurrentFile();
                _isDirty = false;
                _statusFile.Text = string.Format("Auto-saved {0} at {1}", Path.GetFileName(_currentFilePath), DateTime.Now.ToString("HH:mm:ss"));
            }
            catch { }
        }

        private void ShowAutoSaveSettingsDialog()
        {
            using (Form dlg = new Form())
            {
                dlg.AutoScaleMode = AutoScaleMode.None;
                dlg.Text = "Auto-Save Settings - Ezhuth Editor";
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.ClientSize = new Size(S(410), S(215));
                if (Icon != null) dlg.Icon = Icon;

                CheckBox chkEnable = new CheckBox() { Text = "Enable automatic saving after document is saved", Checked = _autoSaveEnabled, Location = new Point(S(18), S(18)), AutoSize = true };
                Label lblInit = new Label() { Text = "Prompt to save new document after (minutes):", Location = new Point(S(18), S(58)), AutoSize = true };
                NumericUpDown numInit = new NumericUpDown() { Minimum = 1, Maximum = 60, Value = _initialPromptMinutes, Location = new Point(S(315), S(54)), Width = S(70) };
                Label lblInterval = new Label() { Text = "Auto-save time frame (every N minutes):", Location = new Point(S(18), S(100)), AutoSize = true };
                NumericUpDown numInterval = new NumericUpDown() { Minimum = 1, Maximum = 60, Value = _autoSaveIntervalMinutes, Location = new Point(S(315), S(96)), Width = S(70) };
                Button btnOk = new Button() { Text = "Save Settings", DialogResult = DialogResult.OK, Location = new Point(S(190), S(156)), Size = new Size(S(105), S(32)) };
                Button btnCancel = new Button() { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(S(305), S(156)), Size = new Size(S(80), S(32)) };

                dlg.Controls.AddRange(new Control[] { chkEnable, lblInit, numInit, lblInterval, numInterval, btnOk, btnCancel });
                dlg.AcceptButton = btnOk;
                dlg.CancelButton = btnCancel;

                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _autoSaveEnabled = chkEnable.Checked;
                    _initialPromptMinutes = (int)numInit.Value;
                    _autoSaveIntervalMinutes = (int)numInterval.Value;
                    ApplyAutoSaveTimers();
                    PersistSettings();
                    UpdateAutoSaveUi();
                }
            }
        }

        private void ApplyAutoSaveTimers()
        {
            _initialPromptTimer.Interval = _initialPromptMinutes * 60 * 1000;
            _autoSaveTimer.Stop();
            _autoSaveTimer.Interval = _autoSaveIntervalMinutes * 60 * 1000;
            if (_autoSaveEnabled) _autoSaveTimer.Start();
        }

        private void PersistSettings()
        {
            try
            {
                Configuration cfg = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                SetAppSetting(cfg, "AutoSaveEnabled", _autoSaveEnabled ? "Y" : "N");
                SetAppSetting(cfg, "InitialSavePromptMinutes", _initialPromptMinutes.ToString());
                SetAppSetting(cfg, "AutoSaveIntervalMinutes", _autoSaveIntervalMinutes.ToString());
                SetAppSetting(cfg, "EditorTheme", _currentTheme);
                cfg.Save(ConfigurationSaveMode.Modified);
                ConfigurationManager.RefreshSection("appSettings");
            }
            catch { }
        }

        private static void SetAppSetting(Configuration cfg, string key, string value)
        {
            if (cfg.AppSettings.Settings[key] == null) cfg.AppSettings.Settings.Add(key, value);
            else cfg.AppSettings.Settings[key].Value = value;
        }

        private void UpdateAutoSaveUi()
        {
            if (_mnuAutoSaveToggle != null) _mnuAutoSaveToggle.Checked = _autoSaveEnabled;
            foreach (KeyValuePair<int, ToolStripMenuItem> kv in _intervalMenuItems)
                kv.Value.Checked = _autoSaveEnabled && (kv.Key == _autoSaveIntervalMinutes);
            _statusAutoSave.Text = _autoSaveEnabled ? string.Format("Auto-Save: Every {0} min", _autoSaveIntervalMinutes) : "Auto-Save: Off";
        }

        private void OnEditorFormClosing(object sender, FormClosingEventArgs e)
        {
            if (_isDirty && _editor.TextLength > 0)
            {
                DialogResult res = MessageBox.Show("You have unsaved changes. Save before closing?", "Ezhuth Editor", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (res == DialogResult.Cancel) { e.Cancel = true; return; }
                if (res == DialogResult.Yes) SaveDoc(false);
            }
        }

        private static void PopulateFonts(ComboBox box, string defaultFont)
        {
            HashSet<string> installed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            InstalledFontCollection ifc = new InstalledFontCollection();
            foreach (FontFamily ff in ifc.Families) installed.Add(ff.Name);

            foreach (string pf in PreferredOpenFonts) if (installed.Contains(pf)) box.Items.Add(pf);
            foreach (FontFamily ff in ifc.Families) if (!box.Items.Contains(ff.Name)) box.Items.Add(ff.Name);
            if (box.Items.Contains(defaultFont)) box.SelectedItem = defaultFont;
            else if (box.Items.Count > 0) box.SelectedIndex = 0;
        }

        private static Font CreateSafeFont(string family, float size)
        {
            try { return new Font(family, size); } catch { return new Font("Segoe UI", size); }
        }

        private void ApplySelectedFont()
        {
            if (_fontBox.SelectedItem == null || _sizeBox.SelectedItem == null) return;
            string fam = _fontBox.SelectedItem.ToString();
            float sz = 14f;
            float.TryParse(_sizeBox.SelectedItem.ToString(), out sz);
            Font f = CreateSafeFont(fam, sz);
            if (_editor.SelectionLength > 0) _editor.SelectionFont = f;
            else _editor.Font = f;
        }

        private void RunConverter(string relTablePath, string label)
        {
            TextConvertor conv = new TextConvertor();
            if (!conv.LoadTable(Path.Combine(_appDir, relTablePath))) return;
            if (_editor.SelectionLength > 0) _editor.SelectedText = conv.Convert(_editor.SelectedText);
            else _editor.Text = conv.Convert(_editor.Text);
            _isDirty = true;
            _statusFile.Text = "Converted (" + label + ")";
        }

        private void NewDoc()
        {
            _editor.Clear();
            _currentFilePath = string.Empty;
            _isDirty = false;
            _initialPromptShown = false;
            _statusFile.Text = "Untitled";
            _initialPromptTimer.Stop();
            _initialPromptTimer.Interval = _initialPromptMinutes * 60 * 1000;
            _initialPromptTimer.Start();
            UpdateStats();
        }

        private void OpenDoc()
        {
            using (OpenFileDialog dlg = new OpenFileDialog() { Filter = "Text Files (*.txt)|*.txt|Rich Text (*.rtf)|*.rtf|All Files (*.*)|*.*" })
            {
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    _currentFilePath = dlg.FileName;
                    if (_currentFilePath.EndsWith(".rtf", StringComparison.OrdinalIgnoreCase)) _editor.LoadFile(_currentFilePath, RichTextBoxStreamType.RichText);
                    else _editor.Text = File.ReadAllText(_currentFilePath, Encoding.UTF8);
                    _isDirty = false;
                    _initialPromptShown = true;
                    _initialPromptTimer.Stop();
                    _statusFile.Text = Path.GetFileName(_currentFilePath);
                    UpdateStats();
                }
            }
        }

        private void WriteCurrentFile()
        {
            if (_currentFilePath.EndsWith(".rtf", StringComparison.OrdinalIgnoreCase)) _editor.SaveFile(_currentFilePath, RichTextBoxStreamType.RichText);
            else File.WriteAllText(_currentFilePath, _editor.Text, new UTF8Encoding(true));
        }

        private void SaveDoc(bool saveAs)
        {
            if (saveAs || string.IsNullOrEmpty(_currentFilePath))
            {
                using (SaveFileDialog dlg = new SaveFileDialog() { Filter = "UTF-8 Text (*.txt)|*.txt|Rich Text (*.rtf)|*.rtf" })
                {
                    if (dlg.ShowDialog() != DialogResult.OK) return;
                    _currentFilePath = dlg.FileName;
                }
            }
            WriteCurrentFile();
            _isDirty = false;
            _initialPromptShown = true;
            _initialPromptTimer.Stop();
            _statusFile.Text = "Saved: " + Path.GetFileName(_currentFilePath);
        }

        private void UpdateStats()
        {
            string t = _editor.Text;
            int words = t.Split(new char[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Length;
            int totalSec = (int)Math.Round(words * 60.0 / 135.0); // ~135 wpm Malayalam broadcast/reading pace
            string readTime = totalSec >= 60
                ? string.Format("~{0}m {1}s read", totalSec / 60, totalSec % 60)
                : string.Format("~{0}s read", totalSec);
            string limitNote = _wordLimit > 0 ? string.Format(" / {0}", _wordLimit) : "";
            _statusStats.Text = string.Format("Words: {0}{1}  |  {2}  |  Chars: {3}", words, limitNote, readTime, t.Length);
        }

        [STAThread]
        public static void Main()
        {
            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new EzhuthEditorForm());
        }
    }
}
