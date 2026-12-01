// Ezhuth (എഴുത്ത്) v1.2 - Floating Bar & System Tray Malayalam/English Typing Utility
// Developed by Binoy Thomas | Open Source Software (MIT License)
// Fixes: Deterministic US-QWERTY VK->ASCII mapping with live WM_KEYDOWN/WM_KEYUP Shift tracking
// (eliminates stuck-Shift bug on vowel signs like കെ, വെ, നെ, കേ, വേ, നേ).

using System;
using System.Collections.Generic;
using System.Configuration;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Ezhuth
{
    public class EzhuthFloatingForm : Form
    {
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;
        private const uint LLKHF_INJECTED = 0x00000010;

        private const int VK_BACK = 0x08;
        private const int VK_TAB = 0x09;
        private const int VK_RETURN = 0x0D;
        private const int VK_SHIFT = 0x10;
        private const int VK_CONTROL = 0x11;
        private const int VK_MENU = 0x12;
        private const int VK_CAPITAL = 0x14;
        private const int VK_ESCAPE = 0x1B;
        private const int VK_SPACE = 0x20;
        private const int VK_F1 = 0x70;
        private const int VK_F2 = 0x71;
        private const int VK_F4 = 0x73;
        private const int VK_LSHIFT = 0xA0;
        private const int VK_RSHIFT = 0xA1;

        private const uint INPUT_KEYBOARD = 1;
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const uint KEYEVENTF_UNICODE = 0x0004;

        public const string DeveloperLinkedInUrl = "https://www.linkedin.com/in/binoythomas7";

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public uint type;
            public InputUnion u;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct InputUnion
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
            [FieldOffset(0)] public HARDWAREINPUT hi;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT
        {
            public int dx, dy;
            public uint mouseData, dwFlags, time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct HARDWAREINPUT
        {
            public uint uMsg;
            public ushort wParamL, wParamH;
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        private static extern short GetKeyState(int nVirtKey);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        private readonly string _appDir;
        private readonly BaseConfig _baseConfig;
        private readonly KeyboardLayoutEngine _engine;
        private readonly NotifyIcon _trayIcon;
        private readonly LowLevelKeyboardProc _hookProc;
        private readonly Icon _baseAppIcon;
        private IntPtr _hookId = IntPtr.Zero;
        private IntPtr _lastForegroundHwnd = IntPtr.Zero;

        private bool _isActive = true;
        private bool _lShiftDown = false;
        private bool _rShiftDown = false;
        private string _currentLang = "MalayalamUnicode";
        private string _currentLayout = "EzhuthScript";
        private int _toggleVk = VK_F2;

        private ToolStripMenuItem _mnuFileToggle;
        private ToolStripMenuItem _trayToggleItem;
        private readonly List<ToolStripMenuItem> _layoutMenuItems = new List<ToolStripMenuItem>();

        public EzhuthFloatingForm()
        {
            _appDir = AppDomain.CurrentDomain.BaseDirectory;
            _baseConfig = BaseConfig.Load(Path.Combine(_appDir, "BASE.INI"));
            _engine = new KeyboardLayoutEngine();
            _baseAppIcon = LoadAppIcon(_appDir);

            string cfgLang = ConfigurationManager.AppSettings["DefaultLanguage"];
            string cfgLayout = ConfigurationManager.AppSettings["DefaultLayout"];
            string cfgShortcut = ConfigurationManager.AppSettings["DefaultShortcut"];
            string cfgStartActive = ConfigurationManager.AppSettings["StartActive"];

            if (!string.IsNullOrEmpty(cfgLang)) _currentLang = cfgLang;
            if (!string.IsNullOrEmpty(cfgLayout)) _currentLayout = cfgLayout;
            if (string.Equals(cfgStartActive, "N", StringComparison.OrdinalIgnoreCase)) _isActive = false;
            _toggleVk = ParseToggleKey(cfgShortcut);

            LoadSelectedLayout(_currentLang, _currentLayout);

            // Compact Floating Bar matching 4CLipika reference screenshot
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = true;
            TopMost = true;
            ShowInTaskbar = true;
            ClientSize = new Size(470, 28);
            StartPosition = FormStartPosition.Manual;
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(wa.Left + (wa.Width - 486) / 2, wa.Top + 18);
            if (_baseAppIcon != null) Icon = _baseAppIcon;

            MenuStrip mainMenu = BuildMainMenuBar();
            Controls.Add(mainMenu);
            MainMenuStrip = mainMenu;

            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = CreateTrayIcon(_isActive);
            _trayIcon.Visible = true;
            _trayIcon.ContextMenuStrip = BuildTrayContextMenu();
            _trayIcon.DoubleClick += delegate { RestoreFloatingBar(); };

            Resize += delegate
            {
                if (WindowState == FormWindowState.Minimized)
                {
                    // Keep visible in taskbar AND tray so user can restore from either
                    UpdateStatusDisplay();
                }
            };
            FormClosing += delegate { CleanupHookAndTray(); };

            UpdateStatusDisplay();

            _hookProc = HookCallback;
            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
            {
                _hookId = SetWindowsHookEx(WH_KEYBOARD_LL, _hookProc, GetModuleHandle(curModule.ModuleName), 0);
            }
        }

        private static Icon LoadAppIcon(string appDir)
        {
            string icoPath = Path.Combine(appDir, "Ezhuth.ico");
            if (File.Exists(icoPath))
            {
                try { return new Icon(icoPath); } catch { }
            }
            try { return Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            return null;
        }

        private static int ParseToggleKey(string name)
        {
            if (string.IsNullOrEmpty(name)) return VK_F2;
            string n = name.Trim().ToUpperInvariant();
            if (n == "SCROLL LOCK") return 0x91;
            if (n == "CAPS LOCK") return VK_CAPITAL;
            if (n == "NUM LOCK") return 0x90;
            return VK_F2;
        }

        private Icon CreateTrayIcon(bool active)
        {
            if (_baseAppIcon != null)
            {
                if (active) return _baseAppIcon;
                Bitmap bmp = new Bitmap(32, 32);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    g.DrawIcon(_baseAppIcon, new Rectangle(0, 0, 32, 32));
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(220, 100, 116, 139)))
                        g.FillEllipse(b, 17, 17, 14, 14);
                    using (Pen p = new Pen(Color.White, 1.5f))
                        g.DrawEllipse(p, 17, 17, 14, 14);
                }
                return Icon.FromHandle(bmp.GetHicon());
            }
            return SystemIcons.Application;
        }

        private MenuStrip BuildMainMenuBar()
        {
            MenuStrip ms = new MenuStrip();
            ms.Dock = DockStyle.Top;
            ms.BackColor = Color.White;

            // 1. File
            ToolStripMenuItem mFile = new ToolStripMenuItem("&File");
            _mnuFileToggle = new ToolStripMenuItem("Active (Malayalam) [F2]");
            _mnuFileToggle.Checked = _isActive;
            _mnuFileToggle.Click += delegate { ToggleActive(); };
            mFile.DropDownItems.Add(_mnuFileToggle);
            mFile.DropDownItems.Add("Minimize", null, delegate { WindowState = FormWindowState.Minimized; });
            mFile.DropDownItems.Add(new ToolStripSeparator());
            mFile.DropDownItems.Add("E&xit", null, delegate { Close(); });

            // 2. Language-Keyboard (matching Lipika screenshot)
            ToolStripMenuItem mLang = new ToolStripMenuItem("&Language-Keyboard");
            foreach (KeyValuePair<string, List<string>> kv in _baseConfig.Languages)
            {
                ToolStripMenuItem langSub = new ToolStripMenuItem(kv.Key);
                foreach (string layout in kv.Value)
                {
                    string cLang = kv.Key;
                    string cLayout = layout;
                    ToolStripMenuItem item = new ToolStripMenuItem(layout);
                    item.Tag = cLang + "|" + cLayout;
                    item.Click += delegate
                    {
                        LoadSelectedLayout(cLang, cLayout);
                        _isActive = !string.Equals(cLang, "English", StringComparison.OrdinalIgnoreCase);
                        UpdateStatusDisplay();
                    };
                    _layoutMenuItems.Add(item);
                    langSub.DropDownItems.Add(item);
                }
                mLang.DropDownItems.Add(langSub);
            }

            // 3. Font Converter (matching Lipika screenshot)
            ToolStripMenuItem mConv = new ToolStripMenuItem("Font &Converter");
            mConv.DropDownItems.Add("Clipboard: 4C ASCII → Malayalam Unicode", null,
                delegate { ConvertClipboard(@"convertor\ASCIITOUNI.txt", "4C ASCII → Unicode"); });
            mConv.DropDownItems.Add("Clipboard: Malayalam Unicode → 4C ASCII", null,
                delegate { ConvertClipboard(@"convertor\UnicodetoASCII.txt", "Unicode → 4C ASCII"); });
            mConv.DropDownItems.Add("Clipboard: Malayalam Unicode → ML-TT ASCII", null,
                delegate { ConvertClipboard(@"convertor\UnicodetoASCIIML.txt", "Unicode → ML-TT ASCII"); });
            mConv.DropDownItems.Add(new ToolStripSeparator());
            mConv.DropDownItems.Add("Open Ezhuth Unicode Editor...", null, delegate { LaunchFile("EzhuthEditor.exe"); });

            // 4. Utilities (matching Lipika screenshot)
            ToolStripMenuItem mUtil = new ToolStripMenuItem("&Utilities");
            mUtil.DropDownItems.Add("Ezhuth Unicode Editor", null, delegate { LaunchFile("EzhuthEditor.exe"); });
            mUtil.DropDownItems.Add("Bundled Open-Source Fonts Folder", null, delegate { LaunchFile("fonts"); });
            mUtil.DropDownItems.Add(new ToolStripSeparator());
            mUtil.DropDownItems.Add("Script Keyboard Chart (Script.pdf)", null, delegate { LaunchFile("Script.pdf"); });
            mUtil.DropDownItems.Add("InScript Keyboard Chart (Inscript.pdf)", null, delegate { LaunchFile("Inscript.pdf"); });

            // 5. Help (with About section crediting Binoy Thomas & LinkedIn profile)
            ToolStripMenuItem mHelp = new ToolStripMenuItem("&Help");
            mHelp.DropDownItems.Add("Script Keyboard Layout (Script.pdf)", null, delegate { LaunchFile("Script.pdf"); });
            mHelp.DropDownItems.Add("InScript Keyboard Layout (Inscript.pdf)", null, delegate { LaunchFile("Inscript.pdf"); });
            mHelp.DropDownItems.Add("User Guide (README.md)", null, delegate { LaunchFile("README.md"); });
            mHelp.DropDownItems.Add("Open Source License (MIT)", null, delegate { LaunchFile("LICENSE"); });
            mHelp.DropDownItems.Add(new ToolStripSeparator());
            mHelp.DropDownItems.Add("&About Ezhuth (എഴുത്ത്)...", null, delegate { ShowAboutDialog(this, _baseAppIcon, _currentLang, _currentLayout, _engine.RuleCount); });

            ms.Items.Add(mFile);
            ms.Items.Add(mLang);
            ms.Items.Add(mConv);
            ms.Items.Add(mUtil);
            ms.Items.Add(mHelp);
            return ms;
        }

        private ContextMenuStrip BuildTrayContextMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("Show Floating Bar", null, delegate { RestoreFloatingBar(); });
            _trayToggleItem = new ToolStripMenuItem("Active (Malayalam) [F2]");
            _trayToggleItem.Checked = _isActive;
            _trayToggleItem.Click += delegate { ToggleActive(); };
            menu.Items.Add(_trayToggleItem);
            menu.Items.Add("Open Ezhuth Unicode Editor...", null, delegate { LaunchFile("EzhuthEditor.exe"); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("About Ezhuth (എഴുത്ത്)...", null, delegate { ShowAboutDialog(this, _baseAppIcon, _currentLang, _currentLayout, _engine.RuleCount); });
            menu.Items.Add("Exit", null, delegate { Close(); });
            return menu;
        }

        private void RestoreFloatingBar()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        public static void ShowAboutDialog(IWin32Window owner, Icon appIcon, string lang, string layout, int rules)
        {
            using (Form dlg = new Form())
            {
                dlg.Text = "About Ezhuth (എഴുത്ത്)";
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterScreen;
                dlg.ClientSize = new Size(450, 290);
                dlg.BackColor = Color.White;
                if (appIcon != null) dlg.Icon = appIcon;

                PictureBox pic = new PictureBox();
                pic.Size = new Size(64, 64);
                pic.Location = new Point(22, 20);
                pic.SizeMode = PictureBoxSizeMode.Zoom;
                if (appIcon != null) pic.Image = appIcon.ToBitmap();

                Label lblTitle = new Label();
                lblTitle.Text = "Ezhuth (എഴുത്ത്) v1.2.0";
                lblTitle.Font = new Font("Segoe UI", 14f, FontStyle.Bold);
                lblTitle.ForeColor = Color.FromArgb(10, 61, 98);
                lblTitle.Location = new Point(100, 20);
                lblTitle.AutoSize = true;

                Label lblSub = new Label();
                lblSub.Text = "Open-Source Malayalam & English Typing Utility";
                lblSub.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
                lblSub.ForeColor = Color.FromArgb(14, 138, 107);
                lblSub.Location = new Point(102, 48);
                lblSub.AutoSize = true;

                Label lblBody = new Label();
                lblBody.Text =
                    "License: MIT Open Source License (Free & Open Source Software)\n" +
                    "Bundled Fonts: Manjari, Gayathri, Meera, Rachana, Noto Malayalam,\n" +
                    "Inter, Noto Sans/Serif/Mono, Liberation, DejaVu (SIL OFL / GPLv3+)\n\n" +
                    "Active Layout: " + lang + " — " + layout + (rules > 0 ? " (" + rules + " rules)" : "") + "\n" +
                    "Shortcuts: F2 (ML/EN) | F1/F4 (Script Conjuncts) | Esc (Reset)\n\n" +
                    "Developed by: Binoy Thomas (ബിനോയ് തോമസ്)";
                lblBody.Font = new Font("Segoe UI", 9f);
                lblBody.Location = new Point(22, 98);
                lblBody.Size = new Size(406, 125);

                LinkLabel lnk = new LinkLabel();
                lnk.Text = "LinkedIn: " + DeveloperLinkedInUrl;
                lnk.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
                lnk.Location = new Point(22, 226);
                lnk.AutoSize = true;
                lnk.LinkClicked += delegate
                {
                    try { Process.Start(DeveloperLinkedInUrl); } catch { }
                };

                Button btnClose = new Button();
                btnClose.Text = "Close";
                btnClose.DialogResult = DialogResult.OK;
                btnClose.Location = new Point(348, 250);
                btnClose.Width = 80;

                dlg.Controls.Add(pic);
                dlg.Controls.Add(lblTitle);
                dlg.Controls.Add(lblSub);
                dlg.Controls.Add(lblBody);
                dlg.Controls.Add(lnk);
                dlg.Controls.Add(btnClose);
                dlg.AcceptButton = btnClose;
                dlg.ShowDialog(owner);
            }
        }

        private void ConvertClipboard(string relTablePath, string label)
        {
            if (!Clipboard.ContainsText())
            {
                MessageBox.Show("Copy text to the clipboard first, then run " + label + ".", "Ezhuth Font Converter", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string full = Path.Combine(_appDir, relTablePath);
            TextConvertor conv = new TextConvertor();
            if (!conv.LoadTable(full))
            {
                MessageBox.Show("Converter table not found: " + full, "Ezhuth Font Converter", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string converted = conv.Convert(Clipboard.GetText());
            Clipboard.SetText(converted);
            _trayIcon.ShowBalloonTip(2000, "Ezhuth Font Converter", label + " complete — paste with Ctrl+V.", ToolTipIcon.Info);
        }

        private void LaunchFile(string relativePath)
        {
            string full = Path.Combine(_appDir, relativePath);
            if (File.Exists(full) || Directory.Exists(full))
            {
                try { Process.Start(full); } catch { }
            }
            else
            {
                MessageBox.Show("Not found: " + full, "Ezhuth", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void LoadSelectedLayout(string lang, string layout)
        {
            _currentLang = lang;
            _currentLayout = layout;
            if (string.Equals(lang, "English", StringComparison.OrdinalIgnoreCase))
            {
                _engine.ResetBuffer();
                return;
            }
            string iniFile = Path.Combine(_appDir, lang + layout + ".ini");
            bool unicodeMode = lang.IndexOf("Unicode", StringComparison.OrdinalIgnoreCase) >= 0;
            _engine.LoadIni(iniFile, layout, unicodeMode);
        }

        private void ToggleActive()
        {
            _isActive = !_isActive;
            _engine.ResetBuffer();
            UpdateStatusDisplay();
        }

        private void UpdateStatusDisplay()
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(UpdateStatusDisplay));
                return;
            }
            string activeTag = _currentLang + "|" + _currentLayout;
            foreach (ToolStripMenuItem item in _layoutMenuItems)
            {
                item.Checked = string.Equals(item.Tag as string, activeTag, StringComparison.OrdinalIgnoreCase);
            }

            if (_mnuFileToggle != null)
            {
                _mnuFileToggle.Checked = _isActive;
                _mnuFileToggle.Text = _isActive ? "Active (Malayalam) [F2]" : "Paused (English) [F2]";
            }
            if (_trayToggleItem != null)
            {
                _trayToggleItem.Checked = _isActive;
                _trayToggleItem.Text = _isActive ? "Active (Malayalam) [F2]" : "Paused (English) [F2]";
            }

            Text = _isActive
                ? string.Format("Ezhuth (എഴുത്ത്) — {0} [ML ON | F2]", _currentLayout)
                : "Ezhuth (എഴുത്ത്) — English [F2 to resume]";

            _trayIcon.Icon = CreateTrayIcon(_isActive);
            string tip = _isActive
                ? string.Format("Ezhuth: {0} ({1})", _currentLayout, _currentLang)
                : "Ezhuth: English (Paused - F2 to resume)";
            if (tip.Length > 63) tip = tip.Substring(0, 63);
            _trayIcon.Text = tip;
        }

        /// <summary>
        /// Deterministic US-QWERTY virtual-key to ASCII mapper using LIVE tracked Shift & CapsLock state.
        /// Completely eliminates the Windows GetKeyboardState/ToUnicode stale-Shift bug that caused
        /// vowel sign sequences like ?+w (കെ) to emit െ: instead of കെ.
        /// </summary>
        private static int MapVkToAscii(uint vk, bool shift, bool capsLock)
        {
            if (vk == VK_SPACE) return 32;

            // Letters A-Z (0x41..0x5A)
            if (vk >= 0x41 && vk <= 0x5A)
            {
                bool upper = shift ^ capsLock;
                return upper ? (int)vk : (int)(vk + 32);
            }

            // Top number row 0-9 (0x30..0x39)
            if (vk >= 0x30 && vk <= 0x39)
            {
                const string shiftedNums = ")!@#$%^&*(";
                return shift ? (int)shiftedNums[(int)(vk - 0x30)] : (int)vk;
            }

            // Standard US QWERTY OEM punctuation keys
            switch (vk)
            {
                case 0xBA: return shift ? ':' : ';';   // VK_OEM_1
                case 0xBB: return shift ? '+' : '=';   // VK_OEM_PLUS
                case 0xBC: return shift ? '<' : ',';   // VK_OEM_COMMA
                case 0xBD: return shift ? '_' : '-';   // VK_OEM_MINUS
                case 0xBE: return shift ? '>' : '.';   // VK_OEM_PERIOD
                case 0xBF: return shift ? '?' : '/';   // VK_OEM_2
                case 0xC0: return shift ? '~' : '`';   // VK_OEM_3
                case 0xDB: return shift ? '{' : '[';   // VK_OEM_4
                case 0xDC: return shift ? '|' : '\\';  // VK_OEM_5
                case 0xDD: return shift ? '}' : ']';   // VK_OEM_6
                case 0xDE: return shift ? '"' : '\'';  // VK_OEM_7
                default: return -1;
            }
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                KBDLLHOOKSTRUCT kb = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));
                int msg = wParam.ToInt32();

                // Ignore our own injected keystrokes
                if ((kb.flags & LLKHF_INJECTED) != 0)
                    return CallNextHookEx(_hookId, nCode, wParam, lParam);

                // Track physical Shift key state in real time on BOTH keydown and keyup
                if (kb.vkCode == VK_LSHIFT)
                {
                    if (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN) _lShiftDown = true;
                    else if (msg == WM_KEYUP || msg == WM_SYSKEYUP) _lShiftDown = false;
                    return CallNextHookEx(_hookId, nCode, wParam, lParam);
                }
                if (kb.vkCode == VK_RSHIFT)
                {
                    if (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN) _rShiftDown = true;
                    else if (msg == WM_KEYUP || msg == WM_SYSKEYUP) _rShiftDown = false;
                    return CallNextHookEx(_hookId, nCode, wParam, lParam);
                }

                if (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN)
                {
                    // Reset multi-key buffer whenever user switches active window
                    IntPtr fg = GetForegroundWindow();
                    if (fg != _lastForegroundHwnd)
                    {
                        _lastForegroundHwnd = fg;
                        _engine.ResetBuffer();
                    }

                    bool ctrl = (GetAsyncKeyState(VK_CONTROL) & 0x8000) != 0;
                    bool alt = (GetAsyncKeyState(VK_MENU) & 0x8000) != 0;

                    if (ctrl && alt)
                    {
                        if (kb.vkCode == (uint)Keys.S) { LoadSelectedLayout("MalayalamUnicode", "EzhuthScript"); _isActive = true; UpdateStatusDisplay(); return (IntPtr)1; }
                        if (kb.vkCode == (uint)Keys.I) { LoadSelectedLayout("MalayalamUnicode", "EzhuthInscript"); _isActive = true; UpdateStatusDisplay(); return (IntPtr)1; }
                        if (kb.vkCode == (uint)Keys.E) { _isActive = false; _engine.ResetBuffer(); UpdateStatusDisplay(); return (IntPtr)1; }
                        return CallNextHookEx(_hookId, nCode, wParam, lParam);
                    }

                    if ((int)kb.vkCode == _toggleVk)
                    {
                        ToggleActive();
                        return (IntPtr)1;
                    }

                    if (!_isActive || string.Equals(_currentLang, "English", StringComparison.OrdinalIgnoreCase))
                        return CallNextHookEx(_hookId, nCode, wParam, lParam);

                    if (ctrl || alt)
                        return CallNextHookEx(_hookId, nCode, wParam, lParam);

                    if ((int)kb.vkCode == VK_F1 || (int)kb.vkCode == VK_F4)
                    {
                        _engine.PushDeadKey900();
                        return (IntPtr)1;
                    }

                    if ((int)kb.vkCode == VK_ESCAPE || (int)kb.vkCode == VK_RETURN || (int)kb.vkCode == VK_TAB ||
                        (kb.vkCode >= 0x21 && kb.vkCode <= 0x28))
                    {
                        _engine.ResetBuffer();
                        return CallNextHookEx(_hookId, nCode, wParam, lParam);
                    }

                    if ((int)kb.vkCode == VK_BACK)
                    {
                        _engine.ProcessAsciiKey(8);
                        return CallNextHookEx(_hookId, nCode, wParam, lParam);
                    }

                    // Live Shift check: true ONLY when physically held right now
                    bool shiftAsync = ((GetAsyncKeyState(VK_LSHIFT) & 0x8000) != 0) || ((GetAsyncKeyState(VK_RSHIFT) & 0x8000) != 0);
                    bool shift = (_lShiftDown || _rShiftDown) && shiftAsync;
                    bool caps = (GetKeyState(VK_CAPITAL) & 0x0001) != 0;

                    int ascii = MapVkToAscii(kb.vkCode, shift, caps);
                    if (ascii >= 32 && ascii <= 126)
                    {
                        LayoutRuleResult res = _engine.ProcessAsciiKey(ascii);
                        if (res.Matched)
                        {
                            SendBackspacesAndText(res.Backspaces, res.OutputText);
                            return (IntPtr)1;
                        }
                    }
                }
            }
            return CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        private static void SendBackspacesAndText(int backspaces, string text)
        {
            List<INPUT> inputs = new List<INPUT>();
            for (int i = 0; i < backspaces; i++)
            {
                INPUT down = new INPUT();
                down.type = INPUT_KEYBOARD;
                down.u.ki.wVk = VK_BACK;
                down.u.ki.wScan = 0x0E; // Hardware scan code for Backspace
                inputs.Add(down);

                INPUT up = new INPUT();
                up.type = INPUT_KEYBOARD;
                up.u.ki.wVk = VK_BACK;
                up.u.ki.wScan = 0x0E;
                up.u.ki.dwFlags = KEYEVENTF_KEYUP;
                inputs.Add(up);
            }

            if (!string.IsNullOrEmpty(text))
            {
                for (int i = 0; i < text.Length; i++)
                {
                    ushort ch = (ushort)text[i];
                    INPUT down = new INPUT();
                    down.type = INPUT_KEYBOARD;
                    down.u.ki.wScan = ch;
                    down.u.ki.dwFlags = KEYEVENTF_UNICODE;
                    inputs.Add(down);

                    INPUT up = new INPUT();
                    up.type = INPUT_KEYBOARD;
                    up.u.ki.wScan = ch;
                    up.u.ki.dwFlags = KEYEVENTF_UNICODE | KEYEVENTF_KEYUP;
                    inputs.Add(up);
                }
            }

            if (inputs.Count > 0)
            {
                SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf(typeof(INPUT)));
            }
        }

        private void CleanupHookAndTray()
        {
            if (_hookId != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_hookId);
                _hookId = IntPtr.Zero;
            }
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }
        }

        [STAThread]
        public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new EzhuthFloatingForm());
        }
    }
}
