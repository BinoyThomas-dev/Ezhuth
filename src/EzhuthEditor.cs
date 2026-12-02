// Ezhuth Editor (എഴുത്ത് എഡിറ്റർ) v1.4 - High-DPI Modern Malayalam & English Unicode Editor
// Developed by Binoy Thomas | MIT License
// Critical Fixes in v1.4:
// - SetProcessDPIAware() for razor-sharp, non-blurred Malayalam & English text on Windows 10/11
// - ModernRichTextBox using Msftedit.dll (RICHEDIT50W / RichEdit 4.1+) instead of legacy RichEdit20W:
//   completely fixes overlapping/blurred Malayalam conjuncts and lagging caret/cursor!
// - Debounced 250ms status-bar word counter for zero typing lag.

using System;
using System.Collections.Generic;
using System.Configuration;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Ezhuth
{
    /// <summary>
    /// Modern RichTextBox backed by Msftedit.dll (RICHEDIT50W / RichEdit 4.1+ DirectWrite/Uniscribe),
    /// eliminating legacy RichEdit20W Malayalam glyph overlap, blur, and caret lag.
    /// </summary>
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
                if (_msftEditHandle == IntPtr.Zero)
                {
                    _msftEditHandle = LoadLibrary("msftedit.dll");
                }
                CreateParams cp = base.CreateParams;
                if (_msftEditHandle != IntPtr.Zero)
                {
                    cp.ClassName = "RICHEDIT50W";
                }
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            // Disable aggressive font auto-switching that causes jitter when mixing Malayalam & punctuation
            try
            {
                SendMessage(Handle, EM_SETLANGOPTIONS, IntPtr.Zero, (IntPtr)(IMF_AUTOFONT | IMF_DUALFONT));
            }
            catch { }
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
        private readonly string _appDir;
        private readonly int _wordLimit;
        private readonly Image _logoImage;
        private readonly float _dpiScale;

        private static float GetSystemDpiScale()
        {
            try { using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) { if (g.DpiX > 0) return g.DpiX / 96f; } } catch { }
            return 1.0f;
        }
        private int S(int px) { return (int)Math.Round(px * _dpiScale); }

        private string _currentFilePath = string.Empty;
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

        private static readonly string[] PreferredOpenFonts = new string[]
        {
            "Manjari",
            "Gayathri",
            "Meera",
            "Rachana",
            "Noto Sans Malayalam",
            "Noto Serif Malayalam",
            "Chilanka",
            "Anek Malayalam",
            "Tiro Malayalam",
            "Inter",
            "Noto Sans",
            "Noto Serif",
            "Noto Sans Mono",
            "Liberation Sans",
            "Liberation Serif",
            "DejaVu Sans",
            "DejaVu Serif"
        };

        public EzhuthEditorForm()
        {
            _dpiScale = GetSystemDpiScale();
            _appDir = AppDomain.CurrentDomain.BaseDirectory;
            _logoImage = LoadLogoImage(_appDir);
            int.TryParse(ConfigurationManager.AppSettings["Totalwordlimit"], out _wordLimit);
            string defaultFont = ConfigurationManager.AppSettings["Editorfont"] ?? "Manjari";
            float defaultSize = 14f;
            float.TryParse(ConfigurationManager.AppSettings["Fontsize"], out defaultSize);
            if (defaultSize < 8f) defaultSize = 14f;

            string cfgAuto = ConfigurationManager.AppSettings["AutoSaveEnabled"];
            if (string.Equals(cfgAuto, "N", StringComparison.OrdinalIgnoreCase)) _autoSaveEnabled = false;
            int parsedInit;
            if (int.TryParse(ConfigurationManager.AppSettings["InitialSavePromptMinutes"], out parsedInit) && parsedInit >= 1 && parsedInit <= 60)
                _initialPromptMinutes = parsedInit;
            int parsedInt;
            if (int.TryParse(ConfigurationManager.AppSettings["AutoSaveIntervalMinutes"], out parsedInt) && parsedInt >= 1 && parsedInt <= 60)
                _autoSaveIntervalMinutes = parsedInt;

            Text = "Ezhuth Editor (എഴുത്ത്) v1.4.3 — Open Source Malayalam & English Editor";
            Width = 1040;
            Height = 700;
            StartPosition = FormStartPosition.CenterScreen;
            ApplyWindowIcon();

            MenuStrip menu = BuildMenu();
            ToolStrip toolbar = new ToolStrip();
            toolbar.BackColor = Color.FromArgb(247, 243, 232);

            _fontBox = new ComboBox();
            _fontBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _fontBox.Width = 210;
            PopulateFonts(_fontBox, defaultFont);
            _fontBox.SelectedIndexChanged += delegate { ApplySelectedFont(); };

            _sizeBox = new ComboBox();
            _sizeBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _sizeBox.Width = 60;
            foreach (string sz in new string[] { "10", "11", "12", "14", "16", "18", "20", "24", "28", "36" })
                _sizeBox.Items.Add(sz);
            _sizeBox.SelectedItem = ((int)defaultSize).ToString();
            if (_sizeBox.SelectedIndex < 0) _sizeBox.SelectedItem = "14";
            _sizeBox.SelectedIndexChanged += delegate { ApplySelectedFont(); };

            toolbar.Items.Add(new ToolStripButton("New", null, delegate { NewDoc(); }));
            toolbar.Items.Add(new ToolStripButton("Open", null, delegate { OpenDoc(); }));
            toolbar.Items.Add(new ToolStripButton("Save", null, delegate { SaveDoc(false); }));
            toolbar.Items.Add(new ToolStripSeparator());
            toolbar.Items.Add(new ToolStripLabel("Font: "));
            toolbar.Items.Add(new ToolStripControlHost(_fontBox));
            toolbar.Items.Add(new ToolStripLabel(" Size: "));
            toolbar.Items.Add(new ToolStripControlHost(_sizeBox));
            toolbar.Items.Add(new ToolStripSeparator());
            ToolStripButton btnBold = new ToolStripButton("B", null, delegate { ToggleFontStyle(FontStyle.Bold); });
            btnBold.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            ToolStripButton btnItalic = new ToolStripButton("I", null, delegate { ToggleFontStyle(FontStyle.Italic); });
            btnItalic.Font = new Font("Segoe UI", 9f, FontStyle.Italic);
            ToolStripButton btnUnder = new ToolStripButton("U", null, delegate { ToggleFontStyle(FontStyle.Underline); });
            btnUnder.Font = new Font("Segoe UI", 9f, FontStyle.Underline);
            toolbar.Items.Add(btnBold);
            toolbar.Items.Add(btnItalic);
            toolbar.Items.Add(btnUnder);
            toolbar.Items.Add(new ToolStripSeparator());
            toolbar.Items.Add(new ToolStripButton("ASCII → Unicode", null, delegate { RunConverter(@"convertor\ASCIITOUNI.txt", "ASCII to Unicode"); }));
            toolbar.Items.Add(new ToolStripButton("Unicode → ASCII", null, delegate { RunConverter(@"convertor\UnicodetoASCII.txt", "Unicode to Legacy ASCII"); }));

            // Debounced stats timer (250ms) so keystrokes never block on word counting
            _statsDebounceTimer = new Timer();
            _statsDebounceTimer.Interval = 250;
            _statsDebounceTimer.Tick += delegate
            {
                _statsDebounceTimer.Stop();
                UpdateStats();
            };

            _editor = new ModernRichTextBox();
            _editor.Dock = DockStyle.Fill;
            _editor.BorderStyle = BorderStyle.None;
            _editor.BackColor = Color.White;
            _editor.AcceptsTab = true;
            _editor.DetectUrls = false;
            _editor.Font = CreateSafeFont(defaultFont, defaultSize);
            _editor.TextChanged += delegate
            {
                _isDirty = true;
                _statsDebounceTimer.Stop();
                _statsDebounceTimer.Start();
            };

            StatusStrip status = new StatusStrip();
            _statusFile = new ToolStripStatusLabel("Untitled");
            _statusAutoSave = new ToolStripStatusLabel("");
            _statusStats = new ToolStripStatusLabel("Words: 0 | Chars: 0");
            _statusStats.Spring = true;
            _statusStats.TextAlign = ContentAlignment.MiddleRight;
            status.Items.Add(_statusFile);
            status.Items.Add(new ToolStripStatusLabel("  |  "));
            status.Items.Add(_statusAutoSave);
            status.Items.Add(_statusStats);

            Controls.Add(_editor);
            Controls.Add(toolbar);
            Controls.Add(menu);
            Controls.Add(status);
            MainMenuStrip = menu;

            _initialPromptTimer = new Timer();
            _initialPromptTimer.Interval = _initialPromptMinutes * 60 * 1000;
            _initialPromptTimer.Tick += OnInitialSavePromptTick;
            _initialPromptTimer.Start();

            _autoSaveTimer = new Timer();
            _autoSaveTimer.Interval = _autoSaveIntervalMinutes * 60 * 1000;
            _autoSaveTimer.Tick += OnAutoSaveTick;
            if (_autoSaveEnabled) _autoSaveTimer.Start();

            FormClosing += OnEditorFormClosing;
            UpdateAutoSaveUi();
            UpdateStats();
        }

        private static Image LoadLogoImage(string appDir)
        {
            string pngPath = Path.Combine(appDir, "Ezhuth.png");
            if (File.Exists(pngPath))
            {
                try
                {
                    using (FileStream fs = new FileStream(pngPath, FileMode.Open, FileAccess.Read))
                        return new Bitmap(Image.FromStream(fs));
                }
                catch { }
            }
            return null;
        }

        private void ApplyWindowIcon()
        {
            string icoPath = Path.Combine(_appDir, "Ezhuth.ico");
            if (File.Exists(icoPath))
            {
                try { Icon = new Icon(icoPath); return; } catch { }
            }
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
            mFile.DropDownItems.Add("A&uto Save Settings...", null, delegate { ShowAutoSaveSettingsDialog(); });
            mFile.DropDownItems.Add(new ToolStripSeparator());
            mFile.DropDownItems.Add("&Quit", null, delegate { Close(); });

            ToolStripMenuItem mEdit = new ToolStripMenuItem("&Edit");
            mEdit.DropDownItems.Add(MakeItem("Cu&t", Keys.Control | Keys.X, delegate { _editor.Cut(); }));
            mEdit.DropDownItems.Add(MakeItem("&Copy", Keys.Control | Keys.C, delegate { _editor.Copy(); }));
            mEdit.DropDownItems.Add(MakeItem("&Paste", Keys.Control | Keys.V, delegate { _editor.Paste(); }));
            mEdit.DropDownItems.Add(new ToolStripSeparator());
            mEdit.DropDownItems.Add(MakeItem("Select &All", Keys.Control | Keys.A, delegate { _editor.SelectAll(); }));
            mEdit.DropDownItems.Add(MakeItem("&Find && Replace...", Keys.Control | Keys.H, delegate { ShowFindReplaceDialog(); }));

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
            mFormat.DropDownItems.Add("&Autoformat (Clean Extra Spaces)", null, delegate
            {
                string cleaned = _editor.Text;
                while (cleaned.Contains("  ")) cleaned = cleaned.Replace("  ", " ");
                _editor.Text = cleaned.Trim();
                _statusFile.Text = "Autoformatted";
            });

            ToolStripMenuItem mTools = new ToolStripMenuItem("&Tools");
            ToolStripMenuItem mKbdInfo = new ToolStripMenuItem("&Keyboard Shortcuts");
            mKbdInfo.DropDownItems.Add("Ezhuth Script (Panchami)  [Ctrl+Alt+S]").Enabled = false;
            mKbdInfo.DropDownItems.Add("Ezhuth InScript (ISM)  [Ctrl+Alt+I]").Enabled = false;
            mKbdInfo.DropDownItems.Add("Phonetic (Varityper / Mozhi)  [Ctrl+Alt+P]").Enabled = false;
            mKbdInfo.DropDownItems.Add("Malayalam Typewriter  [Ctrl+Alt+T]").Enabled = false;
            mKbdInfo.DropDownItems.Add("GIST / DOE InScript  [Ctrl+Alt+G]").Enabled = false;
            mKbdInfo.DropDownItems.Add("English (QWERTY)  [Ctrl+Alt+E] | Toggle [F2]").Enabled = false;
            mTools.DropDownItems.Add(mKbdInfo);

            ToolStripMenuItem mHyphen = new ToolStripMenuItem("&Hyphenation");
            mHyphen.DropDownItems.Add("&Remove Hyphens", null, delegate
            {
                _editor.Text = _editor.Text.Replace("\u00AD", "");
                _statusFile.Text = "Soft hyphens removed";
            });
            mTools.DropDownItems.Add(mHyphen);
            mTools.DropDownItems.Add("&Character Picker...", null, delegate { ShowEditorCharacterPicker(); });

            _mnuAlwaysOnTop = new ToolStripMenuItem("&Always on Top");
            _mnuAlwaysOnTop.Checked = TopMost;
            _mnuAlwaysOnTop.Click += delegate { TopMost = !TopMost; _mnuAlwaysOnTop.Checked = TopMost; };
            mTools.DropDownItems.Add(_mnuAlwaysOnTop);
            mTools.DropDownItems.Add(new ToolStripSeparator());
            mTools.DropDownItems.Add("Open Bundled &Fonts Folder", null, delegate { LaunchLocal("fonts"); });

            ToolStripMenuItem mConv = new ToolStripMenuItem("&Convert");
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
            _mnuAutoSaveToggle.Click += delegate
            {
                _autoSaveEnabled = !_autoSaveEnabled;
                ApplyAutoSaveTimers();
                PersistAutoSaveSettings();
                UpdateAutoSaveUi();
            };
            mSettings.DropDownItems.Add(_mnuAutoSaveToggle);

            ToolStripMenuItem mInterval = new ToolStripMenuItem("Auto-Save Interval");
            foreach (int mins in new int[] { 1, 2, 5, 10, 15, 30 })
            {
                int captured = mins;
                string label = mins == 1 ? "Every 1 minute (Default)" : string.Format("Every {0} minutes", mins);
                ToolStripMenuItem item = new ToolStripMenuItem(label);
                item.Click += delegate
                {
                    _autoSaveIntervalMinutes = captured;
                    _autoSaveEnabled = true;
                    ApplyAutoSaveTimers();
                    PersistAutoSaveSettings();
                    UpdateAutoSaveUi();
                };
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
            mHelp.DropDownItems.Add("&About Ezhuth (എഴുത്ത്)...", null, delegate { ShowEditorAboutDialog(); });

            ms.Items.Add(mFile);
            ms.Items.Add(mEdit);
            ms.Items.Add(mFormat);
            ms.Items.Add(mTools);
            ms.Items.Add(mConv);
            ms.Items.Add(mSettings);
            ms.Items.Add(mHelp);
            return ms;
        }

        private static ToolStripMenuItem MakeItem(string text, Keys shortcut, EventHandler onClick)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text, null, onClick);
            item.ShortcutKeys = shortcut;
            return item;
        }

        private void ToggleFontStyle(FontStyle style)
        {
            Font current = _editor.SelectionFont ?? _editor.Font;
            FontStyle next = current.Style ^ style;
            _editor.SelectionFont = new Font(current.FontFamily, current.Size, next);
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
            using (FontDialog fd = new FontDialog())
            {
                fd.Font = _editor.SelectionFont ?? _editor.Font;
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
                dlg.Text = "Find & Replace — Ezhuth Editor";
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.AutoScaleMode = AutoScaleMode.None; dlg.ClientSize = new Size(S(400), S(170));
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
                dlg.Text = "Character Picker — Click to Insert";
                dlg.FormBorderStyle = FormBorderStyle.FixedToolWindow;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.ClientSize = new Size(340, 220);
                if (Icon != null) dlg.Icon = Icon;

                FlowLayoutPanel fp = new FlowLayoutPanel() { Dock = DockStyle.Fill, Padding = new Padding(8), AutoScroll = true };
                Font f = CreateSafeFont("Manjari", 12f);
                foreach (string ch in chars)
                {
                    string captured = ch;
                    Button b = new Button() { Text = captured, Font = f, Size = new Size(42, 34), Margin = new Padding(2) };
                    b.Click += delegate { _editor.SelectedText = captured; _isDirty = true; };
                    fp.Controls.Add(b);
                }
                dlg.Controls.Add(fp);
                dlg.ShowDialog(this);
            }
        }

        private void CopyConverted(string relTablePath, string label)
        {
            string full = Path.Combine(_appDir, relTablePath);
            TextConvertor conv = new TextConvertor();
            if (!conv.LoadTable(full)) return;
            string src = _editor.SelectionLength > 0 ? _editor.SelectedText : _editor.Text;
            Clipboard.SetText(conv.Convert(src));
            _statusFile.Text = "Copied as " + label;
        }

        private void PasteConverted(string relTablePath, string label)
        {
            if (!Clipboard.ContainsText()) return;
            string full = Path.Combine(_appDir, relTablePath);
            TextConvertor conv = new TextConvertor();
            if (!conv.LoadTable(full)) return;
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
                TableLayoutPanel root = new TableLayoutPanel() { ColumnCount = 1, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Top, Width = contentW };

                TableLayoutPanel hdr = new TableLayoutPanel() { ColumnCount = 2, RowCount = 2, AutoSize = true, Width = contentW, Margin = new Padding(0, 0, 0, S(12)) };
                PictureBox pic = new PictureBox() { Size = new Size(S(60), S(60)), SizeMode = PictureBoxSizeMode.Zoom, Margin = new Padding(0, 0, S(14), 0) };
                if (_logoImage != null) pic.Image = _logoImage;
                else if (Icon != null) pic.Image = Icon.ToBitmap();
                hdr.Controls.Add(pic, 0, 0);
                hdr.SetRowSpan(pic, 2);

                Label lblTitle = new Label() { Text = "Ezhuth Editor (എഴുത്ത്) v1.4.3", Font = new Font("Segoe UI", 13f, FontStyle.Bold), ForeColor = Color.FromArgb(10, 61, 98), AutoSize = true, UseMnemonic = false, Margin = new Padding(0, S(4), 0, S(2)) };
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
                        "Includes 25 open-source Malayalam & English fonts (Manjari, Gayathri,\n" +
                        "Meera, Rachana, Noto Malayalam, Inter, Liberation, DejaVu).\n\n" +
                        "Developed by: Binoy Thomas (ബിനോയ് തോമസ്)"
                };
                root.Controls.Add(lblBody);

                LinkLabel lnk = new LinkLabel() { Text = "LinkedIn: " + DeveloperLinkedInUrl, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), AutoSize = true, Margin = new Padding(0, 0, 0, S(16)) };
                lnk.LinkClicked += delegate { try { Process.Start(DeveloperLinkedInUrl); } catch { } };
                root.Controls.Add(lnk);

                Panel btnRow = new Panel() { Width = contentW, Height = S(34) };
                Button btnClose = new Button() { Text = "Close", Font = new Font("Segoe UI", 9.5f), DialogResult = DialogResult.OK, Size = new Size(S(88), S(30)), Location = new Point(contentW - S(88), 0) };
                btnRow.Controls.Add(btnClose);
                root.Controls.Add(btnRow);

                root.Dock = DockStyle.Fill;
                dlg.Controls.Add(root);
                dlg.AcceptButton = btnClose;
                dlg.ClientSize = new Size(S(560), S(330));
                dlg.ShowDialog(this);
            }
        }

        private void OnInitialSavePromptTick(object sender, EventArgs e)
        {
            _initialPromptTimer.Stop();
            if (_initialPromptShown || !string.IsNullOrEmpty(_currentFilePath)) return;
            _initialPromptShown = true;

            DialogResult ans = MessageBox.Show(
                string.Format(
                    "It has been {0} minute(s) since you opened this document.\n" +
                    "Would you like to save it now so Ezhuth Editor can automatically save your changes every {1} minute(s)?",
                    _initialPromptMinutes, _autoSaveIntervalMinutes),
                "Save Document - Ezhuth Editor",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (ans == DialogResult.Yes) SaveDoc(true);
        }

        private void OnAutoSaveTick(object sender, EventArgs e)
        {
            if (!_autoSaveEnabled || string.IsNullOrEmpty(_currentFilePath) || !_isDirty) return;
            try
            {
                WriteCurrentFile();
                _isDirty = false;
                _statusFile.Text = string.Format("Auto-saved {0} at {1}",
                    Path.GetFileName(_currentFilePath), DateTime.Now.ToString("HH:mm:ss"));
            }
            catch { }
        }

        private void ShowAutoSaveSettingsDialog()
        {
            using (Form dlg = new Form())
            {
                dlg.Text = "Auto-Save Settings - Ezhuth Editor";
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.AutoScaleMode = AutoScaleMode.None; dlg.ClientSize = new Size(S(410), S(215));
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
                    PersistAutoSaveSettings();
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

        private void PersistAutoSaveSettings()
        {
            try
            {
                Configuration cfg = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                SetAppSetting(cfg, "AutoSaveEnabled", _autoSaveEnabled ? "Y" : "N");
                SetAppSetting(cfg, "InitialSavePromptMinutes", _initialPromptMinutes.ToString());
                SetAppSetting(cfg, "AutoSaveIntervalMinutes", _autoSaveIntervalMinutes.ToString());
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
            _statusAutoSave.Text = _autoSaveEnabled
                ? string.Format("Auto-Save: Every {0} min", _autoSaveIntervalMinutes)
                : "Auto-Save: Off";
        }

        private void OnEditorFormClosing(object sender, FormClosingEventArgs e)
        {
            if (_isDirty && _editor.TextLength > 0)
            {
                DialogResult res = MessageBox.Show(
                    "You have unsaved changes. Save before closing?",
                    "Ezhuth Editor", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (res == DialogResult.Cancel) { e.Cancel = true; return; }
                if (res == DialogResult.Yes) SaveDoc(false);
            }
        }

        private static void PopulateFonts(ComboBox box, string defaultFont)
        {
            HashSet<string> installed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            InstalledFontCollection ifc = new InstalledFontCollection();
            foreach (FontFamily ff in ifc.Families) installed.Add(ff.Name);

            foreach (string pf in PreferredOpenFonts)
                if (installed.Contains(pf)) box.Items.Add(pf);
            foreach (FontFamily ff in ifc.Families)
                if (!box.Items.Contains(ff.Name)) box.Items.Add(ff.Name);
            if (box.Items.Contains(defaultFont)) box.SelectedItem = defaultFont;
            else if (box.Items.Count > 0) box.SelectedIndex = 0;
        }

        private static Font CreateSafeFont(string family, float size)
        {
            try { return new Font(family, size); }
            catch { return new Font("Segoe UI", size); }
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
            string full = Path.Combine(_appDir, relTablePath);
            TextConvertor conv = new TextConvertor();
            if (!conv.LoadTable(full))
            {
                MessageBox.Show("Converter table not found: " + full, "Ezhuth Converter", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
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
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Filter = "Text Files (*.txt)|*.txt|Rich Text (*.rtf)|*.rtf|All Files (*.*)|*.*";
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    _currentFilePath = dlg.FileName;
                    if (_currentFilePath.EndsWith(".rtf", StringComparison.OrdinalIgnoreCase))
                        _editor.LoadFile(_currentFilePath, RichTextBoxStreamType.RichText);
                    else
                        _editor.Text = File.ReadAllText(_currentFilePath, Encoding.UTF8);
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
            if (_currentFilePath.EndsWith(".rtf", StringComparison.OrdinalIgnoreCase))
                _editor.SaveFile(_currentFilePath, RichTextBoxStreamType.RichText);
            else
                File.WriteAllText(_currentFilePath, _editor.Text, new UTF8Encoding(true));
        }

        private void SaveDoc(bool saveAs)
        {
            if (saveAs || string.IsNullOrEmpty(_currentFilePath))
            {
                using (SaveFileDialog dlg = new SaveFileDialog())
                {
                    dlg.Filter = "UTF-8 Text (*.txt)|*.txt|Rich Text (*.rtf)|*.rtf";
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
            string limitNote = _wordLimit > 0 ? string.Format(" / {0}", _wordLimit) : "";
            _statusStats.Text = string.Format("Words: {0}{1} | Chars: {2}", words, limitNote, t.Length);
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
