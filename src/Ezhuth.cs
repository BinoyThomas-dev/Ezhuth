// Ezhuth (എഴുത്ത്) v1.6.0 - Compact DPI-Scaled Floating Bar & System Tray Typing Utility
// Developed by Binoy Thomas | Open Source Software (MIT License)
// New in v1.6.0:
// - Per-App Language Memory (auto-remembers Malayalam vs English per app window)
// - Global Quick Snippets / Text Expander (type ;krl + Space -> കേരളം anywhere on Windows)
// - One-Click Clean Copy (Unicode 5.1+ Malayalam normalizer)
// - Live Toggleable On-Screen Mini Keymap (F12)

using System;
using System.Collections.Generic;
using System.Configuration;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Ezhuth
{
    internal class EzhuthMenuColorTable : ProfessionalColorTable
    {
        public override Color MenuStripGradientBegin { get { return Color.FromArgb(247, 243, 232); } }
        public override Color MenuStripGradientEnd { get { return Color.FromArgb(247, 243, 232); } }
        public override Color ToolStripDropDownBackground { get { return Color.FromArgb(252, 250, 245); } }
        public override Color ImageMarginGradientBegin { get { return Color.FromArgb(240, 236, 224); } }
        public override Color ImageMarginGradientMiddle { get { return Color.FromArgb(240, 236, 224); } }
        public override Color ImageMarginGradientEnd { get { return Color.FromArgb(240, 236, 224); } }
        public override Color MenuItemSelected { get { return Color.FromArgb(215, 240, 234); } }
        public override Color MenuItemSelectedGradientBegin { get { return Color.FromArgb(215, 240, 234); } }
        public override Color MenuItemSelectedGradientEnd { get { return Color.FromArgb(215, 240, 234); } }
        public override Color MenuItemBorder { get { return Color.FromArgb(14, 138, 107); } }
        public override Color MenuBorder { get { return Color.FromArgb(14, 138, 107); } }
        public override Color MenuItemPressedGradientBegin { get { return Color.FromArgb(14, 138, 107); } }
        public override Color MenuItemPressedGradientEnd { get { return Color.FromArgb(10, 47, 87); } }
        public override Color CheckBackground { get { return Color.FromArgb(204, 240, 230); } }
        public override Color CheckSelectedBackground { get { return Color.FromArgb(180, 232, 218); } }
    }

    internal class EzhuthMenuRenderer : ToolStripProfessionalRenderer
    {
        public EzhuthMenuRenderer() : base(new EzhuthMenuColorTable()) { }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            if (e.Item.Pressed && e.ToolStrip is MenuStrip)
                e.TextColor = Color.White;
            else
                e.TextColor = Color.FromArgb(10, 61, 98);
            base.OnRenderItemText(e);
        }
    }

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
        private const int VK_CONTROL = 0x11;
        private const int VK_MENU = 0x12;
        private const int VK_CAPITAL = 0x14;
        private const int VK_ESCAPE = 0x1B;
        private const int VK_SPACE = 0x20;
        private const int VK_F1 = 0x70;
        private const int VK_F2 = 0x71;
        private const int VK_F4 = 0x73;
        private const int VK_F12 = 0x7B;
        private const int VK_LSHIFT = 0xA0;
        private const int VK_RSHIFT = 0xA1;

        private const uint INPUT_KEYBOARD = 1;
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const uint KEYEVENTF_UNICODE = 0x0004;

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HT_CAPTION = 0x2;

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

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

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

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        private readonly string _appDir;
        private readonly KeyboardLayoutEngine _engine;
        private readonly SnippetStore _snippets;
        private readonly NotifyIcon _trayIcon;
        private readonly LowLevelKeyboardProc _hookProc;
        private readonly Icon _baseAppIcon;
        private readonly Image _logoImage;
        private readonly float _dpiScale;
        private IntPtr _hookId = IntPtr.Zero;
        private IntPtr _lastForegroundHwnd = IntPtr.Zero;
        private string _lastProcessName = string.Empty;

        // Per-App Language Memory + Global Snippet Buffer
        private bool _perAppMemoryEnabled = true;
        private bool _snippetsEnabled = true;
        private readonly Dictionary<string, bool> _appLangMemory = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        private readonly StringBuilder _snippetBuf = new StringBuilder();
        private Form _keymapPopup = null;

        private bool _isActive = true;
        private bool _lShiftDown = false;
        private bool _rShiftDown = false;
        private string _currentLang = "MalayalamUnicode";
        private string _currentLayout = "EzhuthScript";
        private int _toggleVk = VK_F2;

        private Panel _headerPanel;
        private Label _lblTitle;
        private Label _lblBadge;
        private ToolStripMenuItem _mnuFileToggle;
        private ToolStripMenuItem _mnuAlwaysOnTop;
        private ToolStripMenuItem _mnuPerAppMemory;
        private ToolStripMenuItem _mnuSnippetsToggle;
        private ToolStripMenuItem _trayToggleItem;
        private readonly List<ToolStripMenuItem> _layoutMenuItems = new List<ToolStripMenuItem>();

        private struct KeyboardEntry
        {
            public string Lang;
            public string Layout;
            public string DisplayName;
            public string ShortName;
            public string ShortcutLabel;
            public KeyboardEntry(string lang, string layout, string display, string shortName, string shortcut)
            {
                Lang = lang; Layout = layout; DisplayName = display; ShortName = shortName; ShortcutLabel = shortcut;
            }
        }

        private static readonly KeyboardEntry[] Keyboards = new KeyboardEntry[]
        {
            new KeyboardEntry("MalayalamUnicode", "EzhuthScript",      "Ezhuth Script (Panchami)",       "Script",     "Ctrl+Alt+S"),
            new KeyboardEntry("MalayalamUnicode", "EzhuthInscript",    "Ezhuth InScript (ISM)",          "InScript",   "Ctrl+Alt+I"),
            new KeyboardEntry("MalayalamUnicode", "EzhuthPhonetic",    "Phonetic (Varityper / Mozhi)",   "Phonetic",   "Ctrl+Alt+P"),
            new KeyboardEntry("MalayalamUnicode", "EzhuthTypewriter",  "Malayalam Typewriter (Remington)","Typewriter", "Ctrl+Alt+T"),
            new KeyboardEntry("MalayalamUnicode", "EzhuthGist",        "GIST / DOE Standard InScript",   "GIST",       "Ctrl+Alt+G"),
            new KeyboardEntry("English",          "StandardQWERTY",    "English (Standard QWERTY)",      "English",    "Ctrl+Alt+E"),
        };

        private static float GetSystemDpiScale()
        {
            try { using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) { if (g.DpiX > 0) return g.DpiX / 96f; } } catch { }
            return 1.0f;
        }

        private int S(int px) { return (int)Math.Round(px * _dpiScale); }

        public EzhuthFloatingForm()
        {
            _dpiScale = GetSystemDpiScale();
            _appDir = AppDomain.CurrentDomain.BaseDirectory;
            _engine = new KeyboardLayoutEngine();
            _snippets = new SnippetStore();
            _snippets.Load(Path.Combine(_appDir, "snippets.ini"));
            _logoImage = LoadLogoImage(_appDir);
            _baseAppIcon = LoadAppIcon(_appDir, _logoImage);

            string cfgLang = ConfigurationManager.AppSettings["DefaultLanguage"];
            string cfgLayout = ConfigurationManager.AppSettings["DefaultLayout"];
            string cfgShortcut = ConfigurationManager.AppSettings["DefaultShortcut"];
            string cfgStartActive = ConfigurationManager.AppSettings["StartActive"];
            string cfgPerApp = ConfigurationManager.AppSettings["PerAppMemory"];

            if (!string.IsNullOrEmpty(cfgLang)) _currentLang = cfgLang;
            if (!string.IsNullOrEmpty(cfgLayout)) _currentLayout = cfgLayout;
            if (string.Equals(cfgStartActive, "N", StringComparison.OrdinalIgnoreCase)) _isActive = false;
            if (string.Equals(cfgPerApp, "N", StringComparison.OrdinalIgnoreCase)) _perAppMemoryEnabled = false;
            _toggleVk = ParseToggleKey(cfgShortcut);

            LoadSelectedLayout(_currentLang, _currentLayout);

            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            TopMost = true;
            ShowInTaskbar = true;
            DoubleBuffered = true;
            BackColor = Color.FromArgb(10, 47, 87);
            Padding = new Padding(1);
            if (_baseAppIcon != null) Icon = _baseAppIcon;

            MenuStrip mainMenu = BuildMainMenuBar();
            mainMenu.Dock = DockStyle.Fill;

            int headerH = S(34);
            int menuH = Math.Max(S(28), mainMenu.GetPreferredSize(Size.Empty).Height + S(4));
            int minBarW = S(410);
            int menuPrefW = mainMenu.GetPreferredSize(Size.Empty).Width + S(16);
            int barW = Math.Max(minBarW, menuPrefW);
            int barH = headerH + menuH + 2;

            ClientSize = new Size(barW, barH);
            StartPosition = FormStartPosition.Manual;
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(wa.Left + (wa.Width - barW) / 2, wa.Top + S(12));

            _headerPanel = new Panel() { Dock = DockStyle.Top, Height = headerH };
            _headerPanel.Paint += OnHeaderPaint;
            _headerPanel.MouseDown += OnHeaderDrag;

            Button btnClose = CreateChromeButton("×", Color.White, Color.FromArgb(185, 28, 28), Color.FromArgb(220, 38, 38));
            btnClose.Dock = DockStyle.Right;
            btnClose.Click += delegate { Close(); };

            Button btnMin = CreateChromeButton("-", Color.White, Color.FromArgb(40, 255, 255, 255), Color.FromArgb(80, 255, 255, 255));
            btnMin.Dock = DockStyle.Right;
            btnMin.Click += delegate { WindowState = FormWindowState.Minimized; };

            Panel badgeHost = new Panel() { Dock = DockStyle.Right, Width = S(104), BackColor = Color.Transparent, Padding = new Padding(S(2), S(5), S(6), S(5)) };
            badgeHost.MouseDown += OnHeaderDrag;

            _lblBadge = new Label()
            {
                Text = "ML • Script",
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(10, 47, 87),
                BackColor = Color.FromArgb(255, 233, 168),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand
            };
            _lblBadge.Click += delegate { ToggleActive(); };
            badgeHost.Controls.Add(_lblBadge);

            _lblTitle = new Label()
            {
                Text = "Ezhuth (എഴുത്ത്)",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                Dock = DockStyle.Fill,
                Padding = new Padding(S(30), 0, 0, 0),
                TextAlign = ContentAlignment.MiddleLeft
            };
            _lblTitle.MouseDown += OnHeaderDrag;

            _headerPanel.Controls.Add(_lblTitle);
            _headerPanel.Controls.Add(badgeHost);
            _headerPanel.Controls.Add(btnMin);
            _headerPanel.Controls.Add(btnClose);

            Controls.Add(mainMenu);
            Controls.Add(_headerPanel);
            MainMenuStrip = mainMenu;

            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = CreateTrayIcon(_isActive);
            _trayIcon.Visible = true;
            _trayIcon.ContextMenuStrip = BuildTrayContextMenu();
            _trayIcon.DoubleClick += delegate { RestoreFloatingBar(); };

            FormClosing += delegate { CleanupHookAndTray(); };
            Shown += delegate { EzhuthUpdater.CheckOnStartupAsync(this, _baseAppIcon, _dpiScale, "Ezhuth.exe"); };
            UpdateStatusDisplay();

            _hookProc = HookCallback;
            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
            {
                _hookId = SetWindowsHookEx(WH_KEYBOARD_LL, _hookProc, GetModuleHandle(curModule.ModuleName), 0);
            }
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

        private static Icon LoadAppIcon(string appDir, Image fallbackLogo)
        {
            string icoPath = Path.Combine(appDir, "Ezhuth.ico");
            if (File.Exists(icoPath)) { try { return new Icon(icoPath); } catch { } }
            if (fallbackLogo != null)
            {
                try
                {
                    using (Bitmap bmp = new Bitmap(32, 32))
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(fallbackLogo, 0, 0, 32, 32);
                        return Icon.FromHandle(bmp.GetHicon());
                    }
                }
                catch { }
            }
            try { return Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            return null;
        }

        private Button CreateChromeButton(string symbol, Color fg, Color bg, Color hoverBg)
        {
            Button btn = new Button();
            btn.Text = symbol;
            btn.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            btn.ForeColor = fg;
            btn.BackColor = bg;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = hoverBg;
            btn.FlatAppearance.MouseDownBackColor = hoverBg;
            btn.Width = S(32);
            btn.TabStop = false;
            btn.Cursor = Cursors.Hand;
            btn.TextAlign = ContentAlignment.MiddleCenter;
            return btn;
        }

        private void OnHeaderPaint(object sender, PaintEventArgs e)
        {
            Rectangle r = _headerPanel.ClientRectangle;
            if (r.Width <= 0 || r.Height <= 0) return;
            using (LinearGradientBrush br = new LinearGradientBrush(
                r, Color.FromArgb(14, 138, 107), Color.FromArgb(10, 47, 87), LinearGradientMode.Horizontal))
            {
                e.Graphics.FillRectangle(br, r);
            }
            if (_logoImage != null)
            {
                int sz = S(20);
                int y = (r.Height - sz) / 2;
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.DrawImage(_logoImage, new Rectangle(S(6), y, sz, sz));
            }
            using (Pen goldPen = new Pen(Color.FromArgb(244, 183, 64), 1.5f))
                e.Graphics.DrawLine(goldPen, 0, r.Height - 1, r.Width, r.Height - 1);
        }

        private void OnHeaderDrag(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0);
            }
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
            if (_logoImage != null)
            {
                Bitmap bmp = new Bitmap(32, 32);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.DrawImage(_logoImage, new Rectangle(0, 0, 32, 32));
                    if (!active)
                    {
                        using (SolidBrush b = new SolidBrush(Color.FromArgb(225, 100, 116, 139)))
                            g.FillEllipse(b, 17, 17, 14, 14);
                        using (Pen p = new Pen(Color.White, 1.5f))
                            g.DrawEllipse(p, 17, 17, 14, 14);
                    }
                }
                return Icon.FromHandle(bmp.GetHicon());
            }
            return _baseAppIcon ?? SystemIcons.Application;
        }

        private MenuStrip BuildMainMenuBar()
        {
            MenuStrip ms = new MenuStrip();
            ms.Renderer = new EzhuthMenuRenderer();
            ms.Font = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            ms.Padding = new Padding(S(4), S(2), S(4), S(2));

            ToolStripMenuItem mFile = new ToolStripMenuItem("&File");
            _mnuFileToggle = new ToolStripMenuItem("Active (Malayalam) [F2]");
            _mnuFileToggle.Checked = _isActive;
            _mnuFileToggle.Click += delegate { ToggleActive(); };
            mFile.DropDownItems.Add(_mnuFileToggle);
            mFile.DropDownItems.Add("Open Ezhuth &Editor...", null, delegate { LaunchFile("EzhuthEditor.exe"); });
            mFile.DropDownItems.Add(new ToolStripSeparator());
            mFile.DropDownItems.Add("&Minimize", null, delegate { WindowState = FormWindowState.Minimized; });
            mFile.DropDownItems.Add("&Quit", null, delegate { Close(); });

            ToolStripMenuItem mTools = new ToolStripMenuItem("&Tools");
            ToolStripMenuItem mKeyboard = new ToolStripMenuItem("&Keyboard");
            for (int i = 0; i < Keyboards.Length; i++)
            {
                KeyboardEntry k = Keyboards[i];
                if (string.Equals(k.Lang, "English", StringComparison.OrdinalIgnoreCase))
                    mKeyboard.DropDownItems.Add(new ToolStripSeparator());

                ToolStripMenuItem item = new ToolStripMenuItem(k.DisplayName + "   [" + k.ShortcutLabel + "]");
                item.Tag = k.Lang + "|" + k.Layout;
                item.Click += delegate
                {
                    LoadSelectedLayout(k.Lang, k.Layout);
                    _isActive = !string.Equals(k.Lang, "English", StringComparison.OrdinalIgnoreCase);
                    RecordCurrentAppState();
                    UpdateStatusDisplay();
                };
                _layoutMenuItems.Add(item);
                mKeyboard.DropDownItems.Add(item);
            }
            mTools.DropDownItems.Add(mKeyboard);
            mTools.DropDownItems.Add("On-Screen &Keymap Popup   [F12]", null, delegate { ToggleKeymapPopup(); });
            mTools.DropDownItems.Add(new ToolStripSeparator());

            _mnuPerAppMemory = new ToolStripMenuItem("Per-App &Language Memory");
            _mnuPerAppMemory.Checked = _perAppMemoryEnabled;
            _mnuPerAppMemory.Click += delegate { _perAppMemoryEnabled = !_perAppMemoryEnabled; _mnuPerAppMemory.Checked = _perAppMemoryEnabled; };
            mTools.DropDownItems.Add(_mnuPerAppMemory);

            _mnuSnippetsToggle = new ToolStripMenuItem("Enable &Quick Snippets (;krl + Space)");
            _mnuSnippetsToggle.Checked = _snippetsEnabled;
            _mnuSnippetsToggle.Click += delegate { _snippetsEnabled = !_snippetsEnabled; _mnuSnippetsToggle.Checked = _snippetsEnabled; };
            mTools.DropDownItems.Add(_mnuSnippetsToggle);
            mTools.DropDownItems.Add("Manage Quick &Snippets...", null, delegate { ShowSnippetsManager(); });
            mTools.DropDownItems.Add(new ToolStripSeparator());

            ToolStripMenuItem mHyphen = new ToolStripMenuItem("&Hyphenation");
            mHyphen.DropDownItems.Add("&Remove Soft Hyphens (Clipboard)", null, delegate
            {
                if (Clipboard.ContainsText())
                {
                    Clipboard.SetText(Clipboard.GetText().Replace("\u00AD", ""));
                    _trayIcon.ShowBalloonTip(1800, "Ezhuth", "Soft hyphens removed from clipboard text.", ToolTipIcon.Info);
                }
            });
            mTools.DropDownItems.Add(mHyphen);
            mTools.DropDownItems.Add("&Character Picker...", null, delegate { ShowCharacterPicker(); });

            _mnuAlwaysOnTop = new ToolStripMenuItem("&Always on Top");
            _mnuAlwaysOnTop.Checked = TopMost;
            _mnuAlwaysOnTop.Click += delegate { TopMost = !TopMost; _mnuAlwaysOnTop.Checked = TopMost; };
            mTools.DropDownItems.Add(_mnuAlwaysOnTop);
            mTools.DropDownItems.Add("Bundled Open-Source &Fonts Folder", null, delegate { LaunchFile("fonts"); });

            ToolStripMenuItem mConv = new ToolStripMenuItem("&Convert");
            mConv.DropDownItems.Add("&Clean Copy (Normalize Malayalam Clipboard)", null, delegate
            {
                if (!Clipboard.ContainsText()) return;
                Clipboard.SetText(MalayalamNormalizer.Clean(Clipboard.GetText()));
                _trayIcon.ShowBalloonTip(1800, "Ezhuth Clean Copy", "Malayalam Unicode normalized & cleaned — ready to paste!", ToolTipIcon.Info);
            });
            mConv.DropDownItems.Add(new ToolStripSeparator());
            mConv.DropDownItems.Add("&To Unicode (ASCII → Unicode)", null,
                delegate { ConvertClipboard(@"convertor\ASCIITOUNI.txt", "ASCII → Unicode"); });
            mConv.DropDownItems.Add("To &Legacy ASCII (Unicode → ASCII)", null,
                delegate { ConvertClipboard(@"convertor\UnicodetoASCII.txt", "Unicode → Legacy ASCII"); });
            mConv.DropDownItems.Add("To &ML-TT ASCII (Unicode → ML-TT)", null,
                delegate { ConvertClipboard(@"convertor\UnicodetoASCIIML.txt", "Unicode → ML-TT ASCII"); });

            ToolStripMenuItem mEditor = new ToolStripMenuItem("&Editor");
            mEditor.Click += delegate { LaunchFile("EzhuthEditor.exe"); };

            ToolStripMenuItem mHelp = new ToolStripMenuItem("&Help");
            mHelp.DropDownItems.Add("&Help Topics (README)", null, delegate { LaunchFile("README.md"); });
            ToolStripMenuItem mCharts = new ToolStripMenuItem("&Keyboard Layouts");
            mCharts.DropDownItems.Add("Script Layout (Script.pdf)", null, delegate { LaunchFile("Script.pdf"); });
            mCharts.DropDownItems.Add("InScript Layout (Inscript.pdf)", null, delegate { LaunchFile("Inscript.pdf"); });
            mHelp.DropDownItems.Add(mCharts);
            mHelp.DropDownItems.Add("Open Source &License (MIT)", null, delegate { LaunchFile("LICENSE"); });
            mHelp.DropDownItems.Add(new ToolStripSeparator());
            mHelp.DropDownItems.Add("Check for &Updates...", null,
                delegate { EzhuthUpdater.CheckNowAsync(this, _baseAppIcon, _dpiScale, "Ezhuth.exe"); });
            ToolStripMenuItem mAutoUpdate = new ToolStripMenuItem("Check for Updates on Startup");
            mAutoUpdate.Checked = EzhuthUpdater.IsAutoCheckEnabled();
            mAutoUpdate.Click += delegate
            {
                mAutoUpdate.Checked = !mAutoUpdate.Checked;
                EzhuthUpdater.SetAutoCheckEnabled(mAutoUpdate.Checked);
            };
            mHelp.DropDownItems.Add(mAutoUpdate);
            mHelp.DropDownItems.Add(new ToolStripSeparator());
            mHelp.DropDownItems.Add("&About Ezhuth (എഴുത്ത്)...", null,
                delegate { ShowAboutDialog(this, _baseAppIcon, _logoImage, _currentLang, _currentLayout, _engine.RuleCount, _dpiScale); });

            ms.Items.Add(mFile);
            ms.Items.Add(mTools);
            ms.Items.Add(mConv);
            ms.Items.Add(mEditor);
            ms.Items.Add(mHelp);
            return ms;
        }

        private void ToggleKeymapPopup()
        {
            if (InvokeRequired) { BeginInvoke(new Action(ToggleKeymapPopup)); return; }
            if (_keymapPopup != null && !_keymapPopup.IsDisposed)
            {
                _keymapPopup.Close();
                _keymapPopup = null;
                return;
            }
            _keymapPopup = new Form();
            _keymapPopup.AutoScaleMode = AutoScaleMode.None;
            _keymapPopup.Text = "Ezhuth Quick Keymap — " + GetShortLayoutName() + " (Press F12 to hide)";
            _keymapPopup.FormBorderStyle = FormBorderStyle.FixedToolWindow;
            _keymapPopup.TopMost = true;
            _keymapPopup.StartPosition = FormStartPosition.Manual;
            _keymapPopup.ClientSize = new Size(S(560), S(230));
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            _keymapPopup.Location = new Point(wa.Left + (wa.Width - _keymapPopup.Width) / 2, wa.Bottom - _keymapPopup.Height - S(16));
            _keymapPopup.BackColor = Color.FromArgb(247, 243, 232);
            if (_baseAppIcon != null) _keymapPopup.Icon = _baseAppIcon;

            TextBox tb = new TextBox();
            tb.Multiline = true;
            tb.ReadOnly = true;
            tb.Dock = DockStyle.Fill;
            tb.BorderStyle = BorderStyle.None;
            tb.BackColor = Color.FromArgb(247, 243, 232);
            tb.ForeColor = Color.FromArgb(10, 61, 98);
            tb.Font = new Font("Noto Sans Malayalam", 9.5f, FontStyle.Regular);
            tb.Text = GetQuickKeymapSummary(_currentLayout);
            _keymapPopup.Controls.Add(tb);
            _keymapPopup.Show();
        }

        private static string GetQuickKeymapSummary(string layout)
        {
            if (string.Equals(layout, "EzhuthScript", StringComparison.OrdinalIgnoreCase))
                return "EZHUTH SCRIPT (PANCHAMI) — F2: ML/EN | F1 or F4: Conjunct Prefix | Esc: Reset\r\n\r\n" +
                       "Top Row:   q=ഷ(ക്ഷ)  w=ക(:)  e=ാ(ആ)  r=വ(്വ)  t=ര(്ര)  y=ത(;)  u=യ(്യ)  i=ല(ൽ)  o=ി(ഇ)  p=ജ(ഉ)  [=ഒ  ]=ം\r\n" +
                       "Home Row:  a=അ  s=സ  d=ദ  f=ന(ൻ)  g=ണ(ൺ)  h=മ(ം)  j=ഗ(ാ)  k=ഏ  l=ീ(ൗ)  ;=ു(ൂ)  '=േ(ഋ)\r\n" +
                       "Bot Row:   z=ഹ(ൾ)  x=റ(ർ)  c=ഞ  v=ച  b=ബ(ഢ)  n=പ(ൽ)  m=എ(?)  ,=്(.)  .=ള(ഴ)  /=ശ(െ)\r\n" +
                       "Tip: Type ? before consonant for െ (e.g. ?w → കെ), ' for േ ('w → കേ), F1/F4 before 2 consonants for conjuncts.";
            if (string.Equals(layout, "EzhuthPhonetic", StringComparison.OrdinalIgnoreCase))
                return "EZHUTH PHONETIC (VARITYPER / MOZHI) — Ctrl+Alt+P\r\n\r\n" +
                       "Vowels:     a=അ  aa/A=ആ  i=ഇ  ee/I=ഈ  u=ഉ  oo/U=ഊ  e=എ  E=ഏ  ai=ഐ  o=ഒ  O=ഓ  au=ഔ  M=ം\r\n" +
                       "Consonants: ka=ക kha=ഖ ga=ഗ gha=ഘ nga=ങ | cha=ച ja=ജ nja=ഞ | Ta=ട Da=ഡ Na=ണ\r\n" +
                       "            ta/tha=ത da/dha=ദ na=ന | pa=പ pha=ഫ ba=ബ bha=ഭ ma=മ | ya=യ ra=ര la=ല va=വ sha=ഷ sa=സ ha=ഹ La=ള zha=ഴ rra=റ\r\n" +
                       "Chillus:    n_=ൻ   N_=ൺ   r_=ർ   l_=ൽ   L_=ൾ   k_=ൿ   (Example: malayaaLaM → മലയാളം)";
            if (string.Equals(layout, "EzhuthTypewriter", StringComparison.OrdinalIgnoreCase))
                return "MALAYALAM TYPEWRITER (REMINGTON) — Ctrl+Alt+T\r\n\r\n" +
                       "Top Row:   q=ഞ(ങ)  w=ഷ(ക്ഷ)  e=ണ(ൺ)  r=ത(ഥ)  t=പ(ഫ)  y=ര(ർ)  u=ക(ഖ)  i=ഗ(ഘ)  o=ദ(ധ)  p=ച(ഛ)  [=ട  ]=ഡ  \\=്(റ)\r\n" +
                       "Home Row:  a=ാ(ആ)  s=െ(എ)  d=േ(ഏ)  f=ി(ഇ)  g=ീ(ഈ)  h=മ(അ)  j=ന(ൻ)  k=വ(ഴ)  l=ല(ൽ)  ;=സ(ശ)  '=യ(ഭ)\r\n" +
                       "Bot Row:   z=ു(ഉ)  x=ൂ(ഊ)  c=ം(ൈ)  v=ജ(ഝ)  b=ബ(ഭ)  n=ള(ൾ)  m=ഹ(ഒ)  /=ൊ(ോ)";
            return "INSCRIPT / GIST MALAYALAM — Ctrl+Alt+I (InScript) | Ctrl+Alt+G (GIST)\r\n\r\n" +
                   "Left Hand (Vowels/Matras): q=ൗ(ഔ) w=ൈ(ഐ) e=ാ(ആ) r=ീ(ഈ) t=ൂ(ഊ) | a=ോ(ഓ) s=േ(ഏ) d=്(അ) f=ി(ഇ) g=ു(ഉ) | z=െ(എ) x=ം\r\n" +
                   "Right Hand (Consonants):   y=ബ(ഭ) u=ഹ(ങ) i=ഗ(ഘ) o=ദ(ധ) p=ജ(ഝ) [=ഡ(ഢ) |=ഞ\r\n" +
                   "                           h=പ(ഫ) j=ര(റ) k=ക(ഖ) l=ത(ഥ) ;=ച(ഛ) '=ട(ഠ) | c=മ(ണ) v=ന b=വ(ഴ) n=ല(ള) m=സ(ശ) /=യ\r\n" +
                   "Chillus: Consonant + d + ] (e.g. C+d+] → ൺ, v+d+] → ൻ, j+d+] → ർ, n+d+] → ൽ, N+d+] → ൾ)";
        }

        private void ShowSnippetsManager()
        {
            using (Form dlg = new Form())
            {
                dlg.AutoScaleMode = AutoScaleMode.None;
                dlg.Text = "Quick Snippets Manager — Ezhuth (എഴുത്ത്)";
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterScreen;
                dlg.ClientSize = new Size(S(480), S(370));
                if (_baseAppIcon != null) dlg.Icon = _baseAppIcon;

                Label info = new Label() { Text = "Type any trigger + Space anywhere on Windows to auto-expand ({DATE_ML}, {DATE_EN} supported):", Location = new Point(S(14), S(12)), Size = new Size(S(450), S(34)), Font = new Font("Segoe UI", 8.5f) };
                ListBox lb = new ListBox() { Location = new Point(S(14), S(48)), Size = new Size(S(450), S(190)), Font = new Font("Noto Sans Malayalam", 9.5f) };
                Action refresh = delegate
                {
                    lb.Items.Clear();
                    foreach (KeyValuePair<string, string> kv in _snippets.Items)
                        lb.Items.Add(kv.Key + "  →  " + kv.Value);
                };
                refresh();

                Label l1 = new Label() { Text = "Trigger:", Location = new Point(S(14), S(252)), AutoSize = true };
                TextBox tbKey = new TextBox() { Location = new Point(S(72), S(249)), Width = S(95), Text = ";" };
                Label l2 = new Label() { Text = "Expands to:", Location = new Point(S(178), S(252)), AutoSize = true };
                TextBox tbVal = new TextBox() { Location = new Point(S(258), S(249)), Width = S(206), Font = new Font("Noto Sans Malayalam", 9.5f) };

                Button btnAdd = new Button() { Text = "Add / Update", Location = new Point(S(14), S(296)), Size = new Size(S(110), S(32)) };
                Button btnDel = new Button() { Text = "Delete Selected", Location = new Point(S(134), S(296)), Size = new Size(S(120), S(32)) };
                Button btnClose = new Button() { Text = "Save & Close", DialogResult = DialogResult.OK, Location = new Point(S(354), S(296)), Size = new Size(S(110), S(32)) };

                btnAdd.Click += delegate
                {
                    string k = tbKey.Text.Trim();
                    string v = tbVal.Text;
                    if (k.Length >= 2 && v.Length > 0)
                    {
                        _snippets.Items[k] = v;
                        _snippets.Save();
                        refresh();
                        tbKey.Text = ";"; tbVal.Text = "";
                    }
                };
                btnDel.Click += delegate
                {
                    if (lb.SelectedItem == null) return;
                    string s = lb.SelectedItem.ToString();
                    int arrow = s.IndexOf("  →  ");
                    if (arrow > 0)
                    {
                        string k = s.Substring(0, arrow);
                        _snippets.Items.Remove(k);
                        _snippets.Save();
                        refresh();
                    }
                };

                dlg.Controls.AddRange(new Control[] { info, lb, l1, tbKey, l2, tbVal, btnAdd, btnDel, btnClose });
                dlg.AcceptButton = btnClose;
                dlg.ShowDialog(this);
            }
        }

        private void ShowCharacterPicker()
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
                dlg.Text = "Character Picker — Click to Copy";
                dlg.FormBorderStyle = FormBorderStyle.FixedToolWindow;
                dlg.StartPosition = FormStartPosition.CenterScreen;
                dlg.ClientSize = new Size(S(360), S(240));
                dlg.TopMost = true;
                if (_baseAppIcon != null) dlg.Icon = _baseAppIcon;

                FlowLayoutPanel fp = new FlowLayoutPanel() { Dock = DockStyle.Fill, Padding = new Padding(S(8)), AutoScroll = true };
                Font f = new Font("Noto Sans Malayalam", 11f, FontStyle.Regular);
                foreach (string ch in chars)
                {
                    string captured = ch;
                    Button b = new Button() { Text = captured, Font = f, Size = new Size(S(44), S(36)), Margin = new Padding(S(2)) };
                    b.Click += delegate { Clipboard.SetText(captured); dlg.Text = "Copied: " + captured; };
                    fp.Controls.Add(b);
                }
                dlg.Controls.Add(fp);
                dlg.ShowDialog(this);
            }
        }

        private ContextMenuStrip BuildTrayContextMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("Show Floating Bar", null, delegate { RestoreFloatingBar(); });
            _trayToggleItem = new ToolStripMenuItem("Active (Malayalam) [F2]");
            _trayToggleItem.Checked = _isActive;
            _trayToggleItem.Click += delegate { ToggleActive(); };
            menu.Items.Add(_trayToggleItem);
            menu.Items.Add("On-Screen Keymap [F12]", null, delegate { ToggleKeymapPopup(); });
            menu.Items.Add("Open Ezhuth Editor...", null, delegate { LaunchFile("EzhuthEditor.exe"); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Check for Updates...", null,
                delegate { EzhuthUpdater.CheckNowAsync(this, _baseAppIcon, _dpiScale, "Ezhuth.exe"); });
            menu.Items.Add("About Ezhuth (എഴുത്ത്)...", null,
                delegate { ShowAboutDialog(this, _baseAppIcon, _logoImage, _currentLang, _currentLayout, _engine.RuleCount, _dpiScale); });
            menu.Items.Add("Quit", null, delegate { Close(); });
            return menu;
        }

        private void RestoreFloatingBar()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        public static void ShowAboutDialog(IWin32Window owner, Icon appIcon, Image logoImg, string lang, string layout, int rules, float dpi)
        {
            Func<int, int> Px = delegate(int v) { return (int)Math.Round(v * dpi); };
            using (Form dlg = new Form())
            {
                dlg.AutoScaleMode = AutoScaleMode.None;
                dlg.Text = "About Ezhuth (എഴുത്ത്)";
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterScreen;
                dlg.BackColor = Color.White;
                dlg.Padding = new Padding(Px(20));
                if (appIcon != null) dlg.Icon = appIcon;

                int contentW = Px(520);
                TableLayoutPanel root = new TableLayoutPanel() { ColumnCount = 1, Dock = DockStyle.Fill };

                TableLayoutPanel hdr = new TableLayoutPanel() { ColumnCount = 2, RowCount = 2, AutoSize = true, Width = contentW, Margin = new Padding(0, 0, 0, Px(12)) };
                PictureBox pic = new PictureBox() { Size = new Size(Px(60), Px(60)), SizeMode = PictureBoxSizeMode.Zoom, Margin = new Padding(0, 0, Px(14), 0) };
                if (logoImg != null) pic.Image = logoImg;
                else if (appIcon != null) pic.Image = appIcon.ToBitmap();
                hdr.Controls.Add(pic, 0, 0);
                hdr.SetRowSpan(pic, 2);

                Label lblTitle = new Label() { Text = "Ezhuth (എഴുത്ത്) v1.6.0", Font = new Font("Segoe UI", 13f, FontStyle.Bold), ForeColor = Color.FromArgb(10, 61, 98), AutoSize = true, UseMnemonic = false, Margin = new Padding(0, Px(4), 0, Px(2)) };
                Label lblSub = new Label() { Text = "Open-Source Malayalam & English Typing Utility", Font = new Font("Segoe UI", 9.5f), ForeColor = Color.FromArgb(14, 138, 107), AutoSize = true, UseMnemonic = false };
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
                    Margin = new Padding(0, 0, 0, Px(12)),
                    Text =
                        "License: MIT Open Source License (Free & Open Source Software)\n" +
                        "Keyboards: Script, InScript, Phonetic, Typewriter, GIST, English\n" +
                        "Features: Offline Spell/Grammar, Per-App Memory, Snippets, Clean Copy\n" +
                        "Bundled Fonts: Manjari, Gayathri, Meera, Rachana, Noto, Inter, DejaVu\n\n" +
                        "Active Layout: " + lang + " — " + layout + (rules > 0 ? " (" + rules + " rules)" : "") + "\n" +
                        "Shortcuts: F2 (ML/EN) | F1/F4 (Conjuncts) | F12 (Keymap) | Esc (Reset)\n\n" +
                        "Publisher: Blue Moon foundation\nDeveloped by: Binoy Thomas (ബിനോയ് തോമസ്)"
                };
                root.Controls.Add(lblBody);

                LinkLabel lnk = new LinkLabel() { Text = "LinkedIn: " + DeveloperLinkedInUrl, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), AutoSize = true, Margin = new Padding(0, 0, 0, Px(14)) };
                lnk.LinkClicked += delegate { try { Process.Start(DeveloperLinkedInUrl); } catch { } };
                root.Controls.Add(lnk);

                Panel btnRow = new Panel() { Width = contentW, Height = Px(34) };
                Button btnClose = new Button() { Text = "Close", Font = new Font("Segoe UI", 9f), DialogResult = DialogResult.OK, Size = new Size(Px(88), Px(30)), Location = new Point(contentW - Px(88), 0) };
                btnRow.Controls.Add(btnClose);
                root.Controls.Add(btnRow);

                dlg.Controls.Add(root);
                dlg.AcceptButton = btnClose;
                dlg.ClientSize = new Size(Px(560), Px(380));
                dlg.ShowDialog(owner);
            }
        }

        private void ConvertClipboard(string relTablePath, string label)
        {
            if (!Clipboard.ContainsText())
            {
                MessageBox.Show("Copy text to the clipboard first, then run " + label + ".", "Ezhuth Convert", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string full = Path.Combine(_appDir, relTablePath);
            TextConvertor conv = new TextConvertor();
            if (!conv.LoadTable(full)) return;
            Clipboard.SetText(conv.Convert(Clipboard.GetText()));
            _trayIcon.ShowBalloonTip(2000, "Ezhuth Convert", label + " complete — paste with Ctrl+V.", ToolTipIcon.Info);
        }

        private void LaunchFile(string relativePath)
        {
            string full = Path.Combine(_appDir, relativePath);
            if (File.Exists(full) || Directory.Exists(full)) { try { Process.Start(full); } catch { } }
            else MessageBox.Show("Not found: " + full, "Ezhuth", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void LoadSelectedLayout(string lang, string layout)
        {
            _currentLang = lang;
            _currentLayout = layout;
            if (string.Equals(lang, "English", StringComparison.OrdinalIgnoreCase)) { _engine.ResetBuffer(); return; }
            string iniFile = Path.Combine(_appDir, lang + layout + ".ini");
            _engine.LoadIni(iniFile, layout, true);
        }

        private static string GetProcessNameForHwnd(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return string.Empty;
            try
            {
                uint pid;
                GetWindowThreadProcessId(hwnd, out pid);
                if (pid == 0) return string.Empty;
                using (Process p = Process.GetProcessById((int)pid))
                    return p.ProcessName ?? string.Empty;
            }
            catch { return string.Empty; }
        }

        private void RecordCurrentAppState()
        {
            if (!_perAppMemoryEnabled || string.IsNullOrEmpty(_lastProcessName)) return;
            if (string.Equals(_lastProcessName, "Ezhuth", StringComparison.OrdinalIgnoreCase)) return;
            _appLangMemory[_lastProcessName] = _isActive;
        }

        private void ToggleActive()
        {
            _isActive = !_isActive;
            _engine.ResetBuffer();
            _snippetBuf.Length = 0;
            RecordCurrentAppState();
            UpdateStatusDisplay();
        }

        private string GetShortLayoutName()
        {
            foreach (KeyboardEntry k in Keyboards)
                if (string.Equals(k.Layout, _currentLayout, StringComparison.OrdinalIgnoreCase)) return k.ShortName;
            return _currentLayout.Replace("Ezhuth", "");
        }

        private void UpdateStatusDisplay()
        {
            if (InvokeRequired) { BeginInvoke(new Action(UpdateStatusDisplay)); return; }
            string activeTag = _currentLang + "|" + _currentLayout;
            foreach (ToolStripMenuItem item in _layoutMenuItems)
                item.Checked = string.Equals(item.Tag as string, activeTag, StringComparison.OrdinalIgnoreCase);

            if (_mnuFileToggle != null) { _mnuFileToggle.Checked = _isActive; _mnuFileToggle.Text = _isActive ? "Active (Malayalam) [F2]" : "Paused (English) [F2]"; }
            if (_trayToggleItem != null) { _trayToggleItem.Checked = _isActive; _trayToggleItem.Text = _isActive ? "Active (Malayalam) [F2]" : "Paused (English) [F2]"; }

            string shortLayout = GetShortLayoutName();
            if (_isActive)
            {
                _lblBadge.Text = "ML • " + shortLayout;
                _lblBadge.BackColor = Color.FromArgb(255, 233, 168);
                _lblBadge.ForeColor = Color.FromArgb(10, 47, 87);
                Text = "Ezhuth — ML (" + shortLayout + ")";
            }
            else
            {
                _lblBadge.Text = "EN • Paused";
                _lblBadge.BackColor = Color.FromArgb(203, 213, 225);
                _lblBadge.ForeColor = Color.FromArgb(51, 65, 85);
                Text = "Ezhuth — EN (F2)";
            }

            _trayIcon.Icon = CreateTrayIcon(_isActive);
            string tip = _isActive ? ("Ezhuth: " + shortLayout + " (Malayalam)") : "Ezhuth: English (Paused - F2 to resume)";
            if (tip.Length > 63) tip = tip.Substring(0, 63);
            _trayIcon.Text = tip;
        }

        private static int MapVkToAscii(uint vk, bool shift, bool capsLock)
        {
            if (vk == VK_SPACE) return 32;
            if (vk >= 0x41 && vk <= 0x5A) { bool upper = shift ^ capsLock; return upper ? (int)vk : (int)(vk + 32); }
            if (vk >= 0x30 && vk <= 0x39) { const string shiftedNums = ")!@#$%^&*("; return shift ? (int)shiftedNums[(int)(vk - 0x30)] : (int)vk; }
            switch (vk)
            {
                case 0xBA: return shift ? ':' : ';';
                case 0xBB: return shift ? '+' : '=';
                case 0xBC: return shift ? '<' : ',';
                case 0xBD: return shift ? '_' : '-';
                case 0xBE: return shift ? '>' : '.';
                case 0xBF: return shift ? '?' : '/';
                case 0xC0: return shift ? '~' : '`';
                case 0xDB: return shift ? '{' : '[';
                case 0xDC: return shift ? '|' : '\\';
                case 0xDD: return shift ? '}' : ']';
                case 0xDE: return shift ? '"' : '\'';
                default: return -1;
            }
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                KBDLLHOOKSTRUCT kb = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));
                int msg = wParam.ToInt32();

                if ((kb.flags & LLKHF_INJECTED) != 0)
                    return CallNextHookEx(_hookId, nCode, wParam, lParam);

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
                    // Per-App Language Memory: detect foreground window switch
                    IntPtr fg = GetForegroundWindow();
                    if (fg != _lastForegroundHwnd)
                    {
                        _lastForegroundHwnd = fg;
                        _engine.ResetBuffer();
                        _snippetBuf.Length = 0;
                        string proc = GetProcessNameForHwnd(fg);
                        if (!string.IsNullOrEmpty(proc) && !string.Equals(proc, "Ezhuth", StringComparison.OrdinalIgnoreCase))
                        {
                            _lastProcessName = proc;
                            bool remembered;
                            if (_perAppMemoryEnabled && _appLangMemory.TryGetValue(proc, out remembered) && remembered != _isActive)
                            {
                                _isActive = remembered;
                                UpdateStatusDisplay();
                            }
                        }
                    }

                    bool ctrl = (GetAsyncKeyState(VK_CONTROL) & 0x8000) != 0;
                    bool alt = (GetAsyncKeyState(VK_MENU) & 0x8000) != 0;

                    if (ctrl && alt)
                    {
                        if (kb.vkCode == (uint)Keys.S) { LoadSelectedLayout("MalayalamUnicode", "EzhuthScript"); _isActive = true; RecordCurrentAppState(); UpdateStatusDisplay(); return (IntPtr)1; }
                        if (kb.vkCode == (uint)Keys.I) { LoadSelectedLayout("MalayalamUnicode", "EzhuthInscript"); _isActive = true; RecordCurrentAppState(); UpdateStatusDisplay(); return (IntPtr)1; }
                        if (kb.vkCode == (uint)Keys.P) { LoadSelectedLayout("MalayalamUnicode", "EzhuthPhonetic"); _isActive = true; RecordCurrentAppState(); UpdateStatusDisplay(); return (IntPtr)1; }
                        if (kb.vkCode == (uint)Keys.T) { LoadSelectedLayout("MalayalamUnicode", "EzhuthTypewriter"); _isActive = true; RecordCurrentAppState(); UpdateStatusDisplay(); return (IntPtr)1; }
                        if (kb.vkCode == (uint)Keys.G) { LoadSelectedLayout("MalayalamUnicode", "EzhuthGist"); _isActive = true; RecordCurrentAppState(); UpdateStatusDisplay(); return (IntPtr)1; }
                        if (kb.vkCode == (uint)Keys.E) { _isActive = false; _engine.ResetBuffer(); RecordCurrentAppState(); UpdateStatusDisplay(); return (IntPtr)1; }
                        return CallNextHookEx(_hookId, nCode, wParam, lParam);
                    }

                    if ((int)kb.vkCode == VK_F12)
                    {
                        ToggleKeymapPopup();
                        return (IntPtr)1;
                    }

                    if ((int)kb.vkCode == _toggleVk)
                    {
                        ToggleActive();
                        return (IntPtr)1;
                    }

                    if (ctrl || alt) return CallNextHookEx(_hookId, nCode, wParam, lParam);

                    bool shiftAsync = ((GetAsyncKeyState(VK_LSHIFT) & 0x8000) != 0) || ((GetAsyncKeyState(VK_RSHIFT) & 0x8000) != 0);
                    bool shift = (_lShiftDown || _rShiftDown) && shiftAsync;
                    bool caps = (GetKeyState(VK_CAPITAL) & 0x0001) != 0;
                    int ascii = MapVkToAscii(kb.vkCode, shift, caps);

                    // Global Quick Snippets (;trigger + Space) — works in English mode seamlessly!
                    if (_snippetsEnabled && !_isActive)
                    {
                        if (ascii == 32 && _snippetBuf.Length >= 2)
                        {
                            string tok = _snippetBuf.ToString();
                            _snippetBuf.Length = 0;
                            string expanded;
                            if (_snippets.TryExpand(tok, out expanded))
                            {
                                SendBackspacesAndText(tok.Length, expanded + " ");
                                return (IntPtr)1;
                            }
                        }
                        else if ((int)kb.vkCode == VK_BACK)
                        {
                            if (_snippetBuf.Length > 0) _snippetBuf.Length--;
                        }
                        else if (ascii >= 33 && ascii <= 126)
                        {
                            if ((char)ascii == ';') _snippetBuf.Length = 0;
                            if (_snippetBuf.Length < 24) _snippetBuf.Append((char)ascii);
                        }
                        else
                        {
                            _snippetBuf.Length = 0;
                        }
                    }

                    if (!_isActive || string.Equals(_currentLang, "English", StringComparison.OrdinalIgnoreCase))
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
                INPUT down = new INPUT() { type = INPUT_KEYBOARD };
                down.u.ki.wVk = VK_BACK; down.u.ki.wScan = 0x0E;
                inputs.Add(down);

                INPUT up = new INPUT() { type = INPUT_KEYBOARD };
                up.u.ki.wVk = VK_BACK; up.u.ki.wScan = 0x0E; up.u.ki.dwFlags = KEYEVENTF_KEYUP;
                inputs.Add(up);
            }
            if (!string.IsNullOrEmpty(text))
            {
                for (int i = 0; i < text.Length; i++)
                {
                    ushort ch = (ushort)text[i];
                    INPUT down = new INPUT() { type = INPUT_KEYBOARD };
                    down.u.ki.wScan = ch; down.u.ki.dwFlags = KEYEVENTF_UNICODE;
                    inputs.Add(down);

                    INPUT up = new INPUT() { type = INPUT_KEYBOARD };
                    up.u.ki.wScan = ch; up.u.ki.dwFlags = KEYEVENTF_UNICODE | KEYEVENTF_KEYUP;
                    inputs.Add(up);
                }
            }
            if (inputs.Count > 0) SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf(typeof(INPUT)));
        }

        private void CleanupHookAndTray()
        {
            if (_hookId != IntPtr.Zero) { UnhookWindowsHookEx(_hookId); _hookId = IntPtr.Zero; }
            if (_keymapPopup != null && !_keymapPopup.IsDisposed) { _keymapPopup.Close(); }
            if (_trayIcon != null) { _trayIcon.Visible = false; _trayIcon.Dispose(); }
        }

        [STAThread]
        public static void Main()
        {
            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new EzhuthFloatingForm());
        }
    }
}
