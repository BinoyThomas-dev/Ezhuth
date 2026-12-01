// Ezhuth Editor (എഴുത്ത് എഡിറ്റർ) v1.2 - Open Source Malayalam & English Unicode Editor
// Developed by Binoy Thomas | MIT License
// Features: Custom Ezhuth icon, Bundled Open-Source Malayalam & English fonts, ASCII<->Unicode Converter,
// Settings menu (1-minute initial save prompt & configurable Auto-Save), Help->About with LinkedIn link.

using System;
using System.Collections.Generic;
using System.Configuration;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Ezhuth
{
    public class EzhuthEditorForm : Form
    {
        private const string DeveloperLinkedInUrl = "https://www.linkedin.com/in/binoythomas7";

        private readonly RichTextBox _editor;
        private readonly ComboBox _fontBox;
        private readonly ComboBox _sizeBox;
        private readonly ToolStripStatusLabel _statusStats;
        private readonly ToolStripStatusLabel _statusFile;
        private readonly ToolStripStatusLabel _statusAutoSave;
        private readonly string _appDir;
        private readonly int _wordLimit;

        private string _currentFilePath = string.Empty;
        private bool _isDirty = false;
        private bool _initialPromptShown = false;

        private bool _autoSaveEnabled = true;
        private int _initialPromptMinutes = 1;
        private int _autoSaveIntervalMinutes = 1;
        private readonly Timer _initialPromptTimer;
        private readonly Timer _autoSaveTimer;

        private ToolStripMenuItem _mnuAutoSaveToggle;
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
            _appDir = AppDomain.CurrentDomain.BaseDirectory;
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

            Text = "Ezhuth Editor (എഴുത്ത്) - Open Source Malayalam & English Editor";
            Width = 1040;
            Height = 700;
            StartPosition = FormStartPosition.CenterScreen;
            ApplyWindowIcon();

            MenuStrip menu = BuildMenu();
            ToolStrip toolbar = new ToolStrip();

            _fontBox = new ComboBox();
            _fontBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _fontBox.Width = 220;
            PopulateFonts(_fontBox, defaultFont);
            _fontBox.SelectedIndexChanged += delegate { ApplySelectedFont(); };

            _sizeBox = new ComboBox();
            _sizeBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _sizeBox.Width = 65;
            foreach (string sz in new string[] { "10", "11", "12", "14", "16", "18", "20", "24", "28", "36" })
                _sizeBox.Items.Add(sz);
            _sizeBox.SelectedItem = ((int)defaultSize).ToString();
            if (_sizeBox.SelectedIndex < 0) _sizeBox.SelectedItem = "14";
            _sizeBox.SelectedIndexChanged += delegate { ApplySelectedFont(); };

            ToolStripButton btnNew = new ToolStripButton("New", null, delegate { NewDoc(); });
            ToolStripButton btnOpen = new ToolStripButton("Open", null, delegate { OpenDoc(); });
            ToolStripButton btnSave = new ToolStripButton("Save", null, delegate { SaveDoc(false); });
            ToolStripButton btnAscToUni = new ToolStripButton("ASCII → Unicode", null, delegate { RunConverter(@"convertor\ASCIITOUNI.txt", "ASCII to Unicode"); });
            ToolStripButton btnUniToAsc = new ToolStripButton("Unicode → ASCII", null, delegate { RunConverter(@"convertor\UnicodetoASCII.txt", "Unicode to 4C ASCII"); });
            ToolStripButton btnUniToMl = new ToolStripButton("Unicode → ML-ASCII", null, delegate { RunConverter(@"convertor\UnicodetoASCIIML.txt", "Unicode to ML ASCII"); });

            toolbar.Items.Add(btnNew);
            toolbar.Items.Add(btnOpen);
            toolbar.Items.Add(btnSave);
            toolbar.Items.Add(new ToolStripSeparator());
            toolbar.Items.Add(new ToolStripLabel("Font: "));
            toolbar.Items.Add(new ToolStripControlHost(_fontBox));
            toolbar.Items.Add(new ToolStripLabel(" Size: "));
            toolbar.Items.Add(new ToolStripControlHost(_sizeBox));
            toolbar.Items.Add(new ToolStripSeparator());
            toolbar.Items.Add(btnAscToUni);
            toolbar.Items.Add(btnUniToAsc);
            toolbar.Items.Add(btnUniToMl);

            _editor = new RichTextBox();
            _editor.Dock = DockStyle.Fill;
            _editor.BorderStyle = BorderStyle.None;
            _editor.Font = CreateSafeFont(defaultFont, defaultSize);
            _editor.TextChanged += delegate
            {
                _isDirty = true;
                UpdateStats();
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

        private void ApplyWindowIcon()
        {
            string icoPath = Path.Combine(_appDir, "Ezhuth.ico");
            if (File.Exists(icoPath))
            {
                try { Icon = new Icon(icoPath); return; } catch { }
            }
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        }

        private MenuStrip BuildMenu()
        {
            MenuStrip ms = new MenuStrip();

            ToolStripMenuItem mFile = new ToolStripMenuItem("&File");
            mFile.DropDownItems.Add("&New", null, delegate { NewDoc(); });
            mFile.DropDownItems.Add("&Open...", null, delegate { OpenDoc(); });
            mFile.DropDownItems.Add("&Save", null, delegate { SaveDoc(false); });
            mFile.DropDownItems.Add("Save &As...", null, delegate { SaveDoc(true); });
            mFile.DropDownItems.Add(new ToolStripSeparator());
            mFile.DropDownItems.Add("E&xit", null, delegate { Close(); });

            ToolStripMenuItem mEdit = new ToolStripMenuItem("&Edit");
            mEdit.DropDownItems.Add("&Copy", null, delegate { _editor.Copy(); });
            mEdit.DropDownItems.Add("&Paste", null, delegate { _editor.Paste(); });
            mEdit.DropDownItems.Add("Select &All", null, delegate { _editor.SelectAll(); });

            ToolStripMenuItem mConv = new ToolStripMenuItem("Font &Converter");
            mConv.DropDownItems.Add("4C ASCII → Malayalam Unicode", null, delegate { RunConverter(@"convertor\ASCIITOUNI.txt", "ASCII to Unicode"); });
            mConv.DropDownItems.Add("Malayalam Unicode → 4C ASCII", null, delegate { RunConverter(@"convertor\UnicodetoASCII.txt", "Unicode to 4C ASCII"); });
            mConv.DropDownItems.Add("Malayalam Unicode → ML-TT ASCII", null, delegate { RunConverter(@"convertor\UnicodetoASCIIML.txt", "Unicode to ML ASCII"); });
            mConv.DropDownItems.Add(new ToolStripSeparator());
            mConv.DropDownItems.Add("Remove Soft Hyphens", null, delegate { _editor.Text = _editor.Text.Replace("\u00AD", ""); });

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
            mHelp.DropDownItems.Add("Script Keyboard Chart (Script.pdf)", null, delegate { LaunchLocal("Script.pdf"); });
            mHelp.DropDownItems.Add("InScript Keyboard Chart (Inscript.pdf)", null, delegate { LaunchLocal("Inscript.pdf"); });
            mHelp.DropDownItems.Add("Open Source License (MIT)", null, delegate { LaunchLocal("LICENSE"); });
            mHelp.DropDownItems.Add(new ToolStripSeparator());
            mHelp.DropDownItems.Add("&About Ezhuth (എഴുത്ത്)...", null, delegate { ShowEditorAboutDialog(); });

            ms.Items.Add(mFile);
            ms.Items.Add(mEdit);
            ms.Items.Add(mConv);
            ms.Items.Add(mSettings);
            ms.Items.Add(mHelp);
            return ms;
        }

        private void LaunchLocal(string relPath)
        {
            string full = Path.Combine(_appDir, relPath);
            if (File.Exists(full)) { try { Process.Start(full); } catch { } }
        }

        private void ShowEditorAboutDialog()
        {
            using (Form dlg = new Form())
            {
                dlg.Text = "About Ezhuth (എഴുത്ത്)";
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.ClientSize = new Size(450, 270);
                dlg.BackColor = Color.White;
                if (Icon != null) dlg.Icon = Icon;

                PictureBox pic = new PictureBox();
                pic.Size = new Size(64, 64);
                pic.Location = new Point(22, 20);
                pic.SizeMode = PictureBoxSizeMode.Zoom;
                if (Icon != null) pic.Image = Icon.ToBitmap();

                Label lblTitle = new Label();
                lblTitle.Text = "Ezhuth Editor (എഴുത്ത്) v1.2.0";
                lblTitle.Font = new Font("Segoe UI", 14f, FontStyle.Bold);
                lblTitle.ForeColor = Color.FromArgb(10, 61, 98);
                lblTitle.Location = new Point(100, 20);
                lblTitle.AutoSize = true;

                Label lblSub = new Label();
                lblSub.Text = "Open-Source Malayalam & English Unicode Editor";
                lblSub.Font = new Font("Segoe UI", 9.5f);
                lblSub.ForeColor = Color.FromArgb(14, 138, 107);
                lblSub.Location = new Point(102, 48);
                lblSub.AutoSize = true;

                Label lblBody = new Label();
                lblBody.Text =
                    "License: MIT Open Source License (Free & Open Source Software)\n" +
                    "Includes 25 open-source Malayalam & English fonts (Manjari, Gayathri,\n" +
                    "Meera, Rachana, Noto Malayalam, Inter, Liberation, DejaVu).\n\n" +
                    "Developed by: Binoy Thomas (ബിനോയ് തോമസ്)";
                lblBody.Font = new Font("Segoe UI", 9f);
                lblBody.Location = new Point(22, 98);
                lblBody.Size = new Size(406, 98);

                LinkLabel lnk = new LinkLabel();
                lnk.Text = "LinkedIn: " + DeveloperLinkedInUrl;
                lnk.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
                lnk.Location = new Point(22, 202);
                lnk.AutoSize = true;
                lnk.LinkClicked += delegate { try { Process.Start(DeveloperLinkedInUrl); } catch { } };

                Button btnClose = new Button();
                btnClose.Text = "Close";
                btnClose.DialogResult = DialogResult.OK;
                btnClose.Location = new Point(348, 228);
                btnClose.Width = 80;

                dlg.Controls.Add(pic);
                dlg.Controls.Add(lblTitle);
                dlg.Controls.Add(lblSub);
                dlg.Controls.Add(lblBody);
                dlg.Controls.Add(lnk);
                dlg.Controls.Add(btnClose);
                dlg.AcceptButton = btnClose;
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
                dlg.ClientSize = new Size(380, 195);
                if (Icon != null) dlg.Icon = Icon;

                CheckBox chkEnable = new CheckBox();
                chkEnable.Text = "Enable automatic saving after document is saved";
                chkEnable.Checked = _autoSaveEnabled;
                chkEnable.Location = new Point(18, 18);
                chkEnable.AutoSize = true;

                Label lblInit = new Label();
                lblInit.Text = "Prompt to save new document after (minutes):";
                lblInit.Location = new Point(18, 56);
                lblInit.AutoSize = true;

                NumericUpDown numInit = new NumericUpDown();
                numInit.Minimum = 1;
                numInit.Maximum = 60;
                numInit.Value = _initialPromptMinutes;
                numInit.Location = new Point(290, 52);
                numInit.Width = 65;

                Label lblInterval = new Label();
                lblInterval.Text = "Auto-save time frame (every N minutes):";
                lblInterval.Location = new Point(18, 96);
                lblInterval.AutoSize = true;

                NumericUpDown numInterval = new NumericUpDown();
                numInterval.Minimum = 1;
                numInterval.Maximum = 60;
                numInterval.Value = _autoSaveIntervalMinutes;
                numInterval.Location = new Point(290, 92);
                numInterval.Width = 65;

                Button btnOk = new Button();
                btnOk.Text = "Save Settings";
                btnOk.DialogResult = DialogResult.OK;
                btnOk.Location = new Point(180, 145);
                btnOk.Width = 95;

                Button btnCancel = new Button();
                btnCancel.Text = "Cancel";
                btnCancel.DialogResult = DialogResult.Cancel;
                btnCancel.Location = new Point(282, 145);
                btnCancel.Width = 75;

                dlg.Controls.Add(chkEnable);
                dlg.Controls.Add(lblInit);
                dlg.Controls.Add(numInit);
                dlg.Controls.Add(lblInterval);
                dlg.Controls.Add(numInterval);
                dlg.Controls.Add(btnOk);
                dlg.Controls.Add(btnCancel);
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
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new EzhuthEditorForm());
        }
    }
}
