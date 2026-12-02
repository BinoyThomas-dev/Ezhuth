// Ezhuth (എഴുത്ത്) v1.4.3 - Compact DPI-Scaled Floating Bar & System Tray Typing Utility
// Developed by Binoy Thomas | Open Source Software (MIT License)
// Fixes in v1.4.3:
// - Full DPI-proportional scaling (100% / 125% / 150% / 200%) for floating bar, chrome buttons, and About dialog
// - Zero text clipping on 'Help' menu, Malayalam title, Minimize/Close buttons, and About dialog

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

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        private readonly string _appDir;
        private readonly KeyboardLayoutEngine _engine;
        private readonly NotifyIcon _trayIcon;
        private readonly LowLevelKeyboardProc _hookProc;
        private readonly Icon _baseAppIcon;
        private readonly Image _logoImage;
        private readonly float _dpiScale;
        private IntPtr _hookId = IntPtr.Zero;
        private IntPtr _lastForegroundHwnd = IntPtr.Zero;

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
            try
            {
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                {
                    if (g.DpiX > 0) return g.DpiX / 96f;
                }
            }
            catch { }
            return 1.0f;
        }

        private int S(int px)
        {
            return (int)Math.Round(px * _dpiScale);
        }

        public EzhuthFloatingForm()
        {
            _dpiScale = GetSystemDpiScale();
            _appDir = AppDomain.CurrentDomain.BaseDirectory;
            _engine = new KeyboardLayoutEngine();
            _logoImage = LoadLogoImage(_appDir);
            _baseAppIcon = LoadAppIcon(_appDir, _logoImage);

            string cfgLang = ConfigurationManager.AppSettings["DefaultLanguage"];
            string cfgLayout = ConfigurationManager.AppSettings["DefaultLayout"];
            string cfgShortcut = ConfigurationManager.AppSettings["DefaultShortcut"];
            string cfgStartActive = ConfigurationManager.AppSettings["StartActive"];

            if (!string.IsNullOrEmpty(cfgLang)) _currentLang = cfgLang;
            if (!string.IsNullOrEmpty(cfgLayout)) _currentLayout = cfgLayout;
            if (string.Equals(cfgStartActive, "N", StringComparison.OrdinalIgnoreCase)) _isActive = false;
            _toggleVk = ParseToggleKey(cfgShortcut);

            LoadSelectedLayout(_currentLang, _currentLayout);

            // DPI-scaled compact aesthetic floating bar (355 x 58 logical px -> scales cleanly to any Windows DPI!)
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

            // Compute exact required width & height based on DPI and actual MenuStrip preferred size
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

            // Gradient header bar with docked Minimize/Close buttons so nothing EVER clips at any DPI
            _headerPanel = new Panel();
            _headerPanel.Dock = DockStyle.Top;
            _headerPanel.Height = headerH;
            _headerPanel.Paint += OnHeaderPaint;
            _headerPanel.MouseDown += OnHeaderDrag;

            Button btnClose = CreateChromeButton("×", Color.White, Color.FromArgb(185, 28, 28), Color.FromArgb(220, 38, 38));
            btnClose.Dock = DockStyle.Right;
            btnClose.Click += delegate { Close(); };

            Button btnMin = CreateChromeButton("-", Color.White, Color.FromArgb(40, 255, 255, 255), Color.FromArgb(80, 255, 255, 255));
            btnMin.Dock = DockStyle.Right;
            btnMin.Click += delegate { WindowState = FormWindowState.Minimized; };

            Panel badgeHost = new Panel();
            badgeHost.Dock = DockStyle.Right;
            badgeHost.Width = S(104);
            badgeHost.BackColor = Color.Transparent;
            badgeHost.Padding = new Padding(S(2), S(5), S(6), S(5));
            badgeHost.MouseDown += OnHeaderDrag;

            _lblBadge = new Label();
            _lblBadge.Text = "ML • Script";
            _lblBadge.Font = new Font("Segoe UI", 7.5f, FontStyle.Bold);
            _lblBadge.ForeColor = Color.FromArgb(10, 47, 87);
            _lblBadge.BackColor = Color.FromArgb(255, 233, 168);
            _lblBadge.Dock = DockStyle.Fill;
            _lblBadge.TextAlign = ContentAlignment.MiddleCenter;
            _lblBadge.Cursor = Cursors.Hand;
            _lblBadge.Click += delegate { ToggleActive(); };
            badgeHost.Controls.Add(_lblBadge);

            _lblTitle = new Label();
            _lblTitle.Text = "Ezhuth (എഴുത്ത്)";
            _lblTitle.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _lblTitle.ForeColor = Color.White;
            _lblTitle.BackColor = Color.Transparent;
            _lblTitle.Dock = DockStyle.Fill;
            _lblTitle.Padding = new Padding(S(30), 0, 0, 0);
            _lblTitle.TextAlign = ContentAlignment.MiddleLeft;
            _lblTitle.MouseDown += OnHeaderDrag;

            // Add docked controls in reverse right-to-left order, then Fill title last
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
                try
                {
                    using (FileStream fs = new FileStream(pngPath, FileMode.Open, FileAccess.Read))
                        return new Bitmap(Image.FromStream(fs));
                }
                catch { }
            }
            return null;
        }

        private static Icon LoadAppIcon(string appDir, Image fallbackLogo)
        {
            string icoPath = Path.Combine(appDir, "Ezhuth.ico");
            if (File.Exists(icoPath))
            {
                try { return new Icon(icoPath); } catch { }
            }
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
            {
                e.Graphics.DrawLine(goldPen, 0, r.Height - 1, r.Width, r.Height - 1);
            }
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
                    UpdateStatusDisplay();
                };
                _layoutMenuItems.Add(item);
                mKeyboard.DropDownItems.Add(item);
            }
            mTools.DropDownItems.Add(mKeyboard);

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
            mTools.DropDownItems.Add(new ToolStripSeparator());
            mTools.DropDownItems.Add("Bundled Open-Source &Fonts Folder", null, delegate { LaunchFile("fonts"); });

            ToolStripMenuItem mConv = new ToolStripMenuItem("&Convert");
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
            mHelp.DropDownItems.Add("&About Ezhuth (എഴുത്ത്)...", null,
                delegate { ShowAboutDialog(this, _baseAppIcon, _logoImage, _currentLang, _currentLayout, _engine.RuleCount, _dpiScale); });

            ms.Items.Add(mFile);
            ms.Items.Add(mTools);
            ms.Items.Add(mConv);
            ms.Items.Add(mEditor);
            ms.Items.Add(mHelp);
            return ms;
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
                    b.Click += delegate
                    {
                        Clipboard.SetText(captured);
                        dlg.Text = "Copied: " + captured + " (Ctrl+V to paste)";
                    };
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
            menu.Items.Add("Open Ezhuth Editor...", null, delegate { LaunchFile("EzhuthEditor.exe"); });
            menu.Items.Add(new ToolStripSeparator());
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

                // Auto-sizing vertical stack so NO text can EVER overlap or clip at any Windows DPI!
                TableLayoutPanel root = new TableLayoutPanel();
                root.ColumnCount = 1;
                root.AutoSize = true;
                root.AutoSizeMode = AutoSizeMode.GrowAndShrink;
                root.Dock = DockStyle.Top;
                root.Width = contentW;

                // Row 1: Icon + Title/Subtitle
                TableLayoutPanel hdr = new TableLayoutPanel();
                hdr.ColumnCount = 2;
                hdr.RowCount = 2;
                hdr.AutoSize = true;
                hdr.Width = contentW;
                hdr.Margin = new Padding(0, 0, 0, Px(12));

                PictureBox pic = new PictureBox();
                pic.Size = new Size(Px(60), Px(60));
                pic.SizeMode = PictureBoxSizeMode.Zoom;
                pic.Margin = new Padding(0, 0, Px(14), 0);
                if (logoImg != null) pic.Image = logoImg;
                else if (appIcon != null) pic.Image = appIcon.ToBitmap();
                hdr.Controls.Add(pic, 0, 0);
                hdr.SetRowSpan(pic, 2);

                Label lblTitle = new Label();
                lblTitle.Text = "Ezhuth (എഴുത്ത്) v1.4.3";
                lblTitle.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
                lblTitle.ForeColor = Color.FromArgb(10, 61, 98);
                lblTitle.AutoSize = true;
                lblTitle.UseMnemonic = false;
                lblTitle.Margin = new Padding(0, Px(4), 0, Px(2));
                hdr.Controls.Add(lblTitle, 1, 0);

                Label lblSub = new Label();
                lblSub.Text = "Open-Source Malayalam & English Typing Utility";
                lblSub.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
                lblSub.ForeColor = Color.FromArgb(14, 138, 107);
                lblSub.AutoSize = true;
                lblSub.UseMnemonic = false;
                hdr.Controls.Add(lblSub, 1, 1);

                root.Controls.Add(hdr);

                // Row 2: Body info (AutoSize with MaximumSize wrapping + UseMnemonic=false so '&' renders cleanly)
                Label lblBody = new Label();
                lblBody.UseMnemonic = false;
                lblBody.AutoSize = true;
                lblBody.MaximumSize = new Size(contentW, 0);
                lblBody.Font = new Font("Segoe UI", 9.5f);
                lblBody.ForeColor = Color.FromArgb(30, 41, 59);
                lblBody.Margin = new Padding(0, 0, 0, Px(12));
                lblBody.Text =
                    "License: MIT Open Source License (Free & Open Source Software)\n" +
                    "Keyboards: Script, InScript, Phonetic, Typewriter, GIST, English\n" +
                    "Bundled Fonts: Manjari, Gayathri, Meera, Rachana, Noto Malayalam,\n" +
                    "Inter, Noto Sans/Serif/Mono, Liberation, DejaVu (SIL OFL / GPLv3+)\n\n" +
                    "Active Layout: " + lang + " — " + layout + (rules > 0 ? " (" + rules + " rules)" : "") + "\n" +
                    "Shortcuts: F2 (ML/EN) | F1/F4 (Script Conjuncts) | Esc (Reset)\n\n" +
                    "Developed by: Binoy Thomas (ബിനോയ് തോമസ്)";
                root.Controls.Add(lblBody);

                // Row 3: Clickable LinkedIn URL
                LinkLabel lnk = new LinkLabel();
                lnk.Text = "LinkedIn: " + DeveloperLinkedInUrl;
                lnk.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
                lnk.AutoSize = true;
                lnk.Margin = new Padding(0, 0, 0, Px(16));
                lnk.LinkClicked += delegate { try { Process.Start(DeveloperLinkedInUrl); } catch { } };
                root.Controls.Add(lnk);

                // Row 4: Right-aligned Close button
                Panel btnRow = new Panel();
                btnRow.Width = contentW;
                btnRow.Height = Px(34);
                Button btnClose = new Button();
                btnClose.Text = "Close";
                btnClose.Font = new Font("Segoe UI", 9f);
                btnClose.DialogResult = DialogResult.OK;
                btnClose.Size = new Size(Px(88), Px(30));
                btnClose.Location = new Point(contentW - Px(88), 0);
                btnRow.Controls.Add(btnClose);
                root.Controls.Add(btnRow);

                root.Dock = DockStyle.Fill;
                dlg.Controls.Add(root);
                dlg.AcceptButton = btnClose;
                dlg.ClientSize = new Size(Px(560), Px(360));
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
            if (!conv.LoadTable(full))
            {
                MessageBox.Show("Converter table not found: " + full, "Ezhuth Convert", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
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
            if (string.Equals(lang, "English", StringComparison.OrdinalIgnoreCase))
            {
                _engine.ResetBuffer();
                return;
            }
            string iniFile = Path.Combine(_appDir, lang + layout + ".ini");
            _engine.LoadIni(iniFile, layout, true);
        }

        private void ToggleActive()
        {
            _isActive = !_isActive;
            _engine.ResetBuffer();
            UpdateStatusDisplay();
        }

        private string GetShortLayoutName()
        {
            foreach (KeyboardEntry k in Keyboards)
            {
                if (string.Equals(k.Layout, _currentLayout, StringComparison.OrdinalIgnoreCase))
                    return k.ShortName;
            }
            return _currentLayout.Replace("Ezhuth", "");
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
            if (vk >= 0x41 && vk <= 0x5A)
            {
                bool upper = shift ^ capsLock;
                return upper ? (int)vk : (int)(vk + 32);
            }
            if (vk >= 0x30 && vk <= 0x39)
            {
                const string shiftedNums = ")!@#$%^&*(";
                return shift ? (int)shiftedNums[(int)(vk - 0x30)] : (int)vk;
            }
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
                        if (kb.vkCode == (uint)Keys.P) { LoadSelectedLayout("MalayalamUnicode", "EzhuthPhonetic"); _isActive = true; UpdateStatusDisplay(); return (IntPtr)1; }
                        if (kb.vkCode == (uint)Keys.T) { LoadSelectedLayout("MalayalamUnicode", "EzhuthTypewriter"); _isActive = true; UpdateStatusDisplay(); return (IntPtr)1; }
                        if (kb.vkCode == (uint)Keys.G) { LoadSelectedLayout("MalayalamUnicode", "EzhuthGist"); _isActive = true; UpdateStatusDisplay(); return (IntPtr)1; }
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
                down.u.ki.wScan = 0x0E;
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
            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new EzhuthFloatingForm());
        }
    }
}
