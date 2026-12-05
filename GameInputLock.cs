using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using Timer = System.Windows.Forms.Timer;

namespace GameInputLock
{
    [StructLayout(LayoutKind.Sequential)]
    public struct TF_INPUTPROCESSORPROFILE
    {
        public uint dwProfileType;
        public ushort langid;
        public Guid clsid;
        public Guid guidProfile;
        public Guid catid;
        public IntPtr hklSubstitute;
        public uint dwCaps;
        public IntPtr hkl;
        public uint dwFlags;
    }

    [ComImport]
    [Guid("71C6E74C-0F28-11D8-A82A-00065B84435C")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface ITfInputProcessorProfileMgr
    {
        [PreserveSig]
        int ActivateProfile(
            uint dwProfileType,
            ushort langid,
            [In] ref Guid clsid,
            [In] ref Guid guidProfile,
            IntPtr hkl,
            uint dwFlags);

        [PreserveSig]
        int DeactivateProfile(
            uint dwProfileType,
            ushort langid,
            [In] ref Guid clsid,
            [In] ref Guid guidProfile,
            IntPtr hkl,
            uint dwFlags);

        [PreserveSig]
        int GetProfile(
            uint dwProfileType,
            ushort langid,
            [In] ref Guid clsid,
            [In] ref Guid guidProfile,
            IntPtr hkl,
            out TF_INPUTPROCESSORPROFILE pProfile);

        [PreserveSig]
        int EnumProfiles(
            ushort langid,
            out IntPtr ppEnum);

        [PreserveSig]
        int ReleaseInputProcessor(
            [In] ref Guid rclsid,
            uint dwFlags);

        [PreserveSig]
        int RegisterProfile(
            [In] ref Guid rclsid,
            ushort langid,
            [In] ref Guid guidProfile,
            [MarshalAs(UnmanagedType.LPWStr)] string pchDesc,
            uint cchDesc,
            [MarshalAs(UnmanagedType.LPWStr)] string pchIconFile,
            uint cchFile,
            uint uIconIndex,
            IntPtr hklSubstitute,
            uint dwPreferredLayout,
            [MarshalAs(UnmanagedType.Bool)] bool bEnabledByDefault,
            uint dwFlags);

        [PreserveSig]
        int UnregisterProfile(
            [In] ref Guid rclsid,
            ushort langid,
            [In] ref Guid guidProfile,
            uint dwFlags);

        [PreserveSig]
        int GetActiveProfile(
            [In] ref Guid catid,
            out TF_INPUTPROCESSORPROFILE pProfile);
    }

    static class NativeMethods
    {
        public const ushort LANG_EN_US = 0x0409;
        public const uint WM_INPUTLANGCHANGEREQUEST = 0x0050;
        public const uint WM_IME_CONTROL = 0x0283;
        public static readonly IntPtr IMC_GETOPENSTATUS = new IntPtr(0x0005);
        public static readonly IntPtr IMC_SETOPENSTATUS = new IntPtr(0x0006);
        public const uint SMTO_ABORTIFHUNG = 0x0002;

        public const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
        public const uint WINEVENT_OUTOFCONTEXT = 0x0000;

        public const uint TF_PROFILETYPE_INPUTPROCESSOR = 0x00000001;
        public const uint TF_PROFILETYPE_KEYBOARDLAYOUT = 0x00000002;
        public const uint TF_IPPMF_FORSESSION = 0x20000000;

        public static readonly Guid CLSID_TF_InputProcessorProfiles = new Guid("33C53A68-FC56-4310-AA4B-3D279E5946DD");
        public static readonly Guid GUID_TFCAT_TIP_KEYBOARD = new Guid("34745C63-B2F0-4784-8B67-5E12C8701A31");

        public delegate void WinEventDelegate(
            IntPtr hWinEventHook,
            uint eventType,
            IntPtr hwnd,
            int idObject,
            int idChild,
            uint dwEventThread,
            uint dwmsEventTime);

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left, Top, Right, Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct GUITHREADINFO
        {
            public int cbSize;
            public uint flags;
            public IntPtr hwndActive;
            public IntPtr hwndFocus;
            public IntPtr hwndCapture;
            public IntPtr hwndMenuOwner;
            public IntPtr hwndMoveSize;
            public IntPtr hwndCaret;
            public RECT rcCaret;
        }

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        public static extern bool GetGUIThreadInfo(uint idThread, ref GUITHREADINFO lpgui);

        [DllImport("user32.dll")]
        public static extern IntPtr GetKeyboardLayout(uint idThread);

        [DllImport("user32.dll")]
        public static extern int GetKeyboardLayoutList(int nBuff, [Out] IntPtr[] lpList);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr LoadKeyboardLayout(string pwszKLID, uint Flags);

        [DllImport("user32.dll")]
        public static extern bool UnloadKeyboardLayout(IntPtr hkl);

        [DllImport("user32.dll")]
        public static extern IntPtr ActivateKeyboardLayout(IntPtr hkl, uint Flags);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SendMessageTimeout(
            IntPtr hWnd,
            uint Msg,
            IntPtr wParam,
            IntPtr lParam,
            uint fuFlags,
            uint uTimeout,
            out IntPtr lpdwResult);

        [DllImport("imm32.dll")]
        public static extern IntPtr ImmGetDefaultIMEWnd(IntPtr hWnd);

        [DllImport("msctf.dll")]
        public static extern int TF_CreateInputProcessorProfiles([MarshalAs(UnmanagedType.IUnknown)] out object ppipr);

        [DllImport("user32.dll")]
        public static extern IntPtr SetWinEventHook(
            uint eventMin,
            uint eventMax,
            IntPtr hmodWinEventProc,
            WinEventDelegate lpfnWinEventProc,
            uint idProcess,
            uint idThread,
            uint dwFlags);

        [DllImport("user32.dll")]
        public static extern bool UnhookWinEvent(IntPtr hWinEventHook);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool DestroyIcon(IntPtr hIcon);

        public static ushort GetLangId(IntPtr hkl)
        {
            return (ushort)(hkl.ToInt64() & 0xFFFF);
        }

        public static string DescribeHkl(IntPtr hkl)
        {
            if (hkl == IntPtr.Zero) return "Unknown";
            ushort langId = GetLangId(hkl);
            if (langId == 0x0409) return "English (US Keyboard)";
            if (langId == 0x0804) return "Chinese (Simplified IME)";
            if (langId == 0x0404) return "Chinese (Traditional IME)";
            try
            {
                CultureInfo ci = new CultureInfo(langId);
                return ci.EnglishName;
            }
            catch
            {
                return string.Format("Language 0x{0:X4}", langId);
            }
        }
    }

    public class ImeLockController : IDisposable
    {
        private ITfInputProcessorProfileMgr _profileMgr;
        private IntPtr _englishHkl = IntPtr.Zero;
        private bool _loadedTempEnglish = false;

        private bool _isLocked = false;
        private bool _hasSavedProfile = false;
        private TF_INPUTPROCESSORPROFILE _savedProfile;
        private IntPtr _savedHkl = IntPtr.Zero;
        private long _lastSessionSwitchTick = 0;
        private int _interceptCount = 0;

        public bool IsLocked { get { return _isLocked; } }
        public int InterceptCount { get { return _interceptCount; } }

        public ImeLockController()
        {
            try
            {
                object rawObj;
                if (NativeMethods.TF_CreateInputProcessorProfiles(out rawObj) == 0 && rawObj != null)
                {
                    _profileMgr = rawObj as ITfInputProcessorProfileMgr;
                }
            }
            catch
            {
                _profileMgr = null;
            }
        }

        public bool TryGetActiveProfile(out TF_INPUTPROCESSORPROFILE profile)
        {
            profile = new TF_INPUTPROCESSORPROFILE();
            if (_profileMgr == null) return false;
            try
            {
                Guid cat = NativeMethods.GUID_TFCAT_TIP_KEYBOARD;
                int hr = _profileMgr.GetActiveProfile(ref cat, out profile);
                return hr == 0;
            }
            catch
            {
                return false;
            }
        }

        private IntPtr EnsureEnglishHkl()
        {
            if (_englishHkl != IntPtr.Zero) return _englishHkl;

            // Prefer an already-installed US English layout so we don't add/remove layouts needlessly
            int count = NativeMethods.GetKeyboardLayoutList(0, null);
            if (count > 0)
            {
                IntPtr[] list = new IntPtr[count];
                int actual = NativeMethods.GetKeyboardLayoutList(count, list);
                for (int i = 0; i < actual; i++)
                {
                    if (NativeMethods.GetLangId(list[i]) == NativeMethods.LANG_EN_US)
                    {
                        _englishHkl = list[i];
                        _loadedTempEnglish = false;
                        return _englishHkl;
                    }
                }
            }

            // Fallback: temporarily load US English layout into current session only (never edits language list)
            _englishHkl = NativeMethods.LoadKeyboardLayout("00000409", 0);
            if (_englishHkl != IntPtr.Zero)
            {
                _loadedTempEnglish = true;
            }
            return _englishHkl;
        }

        public void Lock()
        {
            if (_isLocked) return;

            // Capture current non-English input profile in memory only (zero disk files!)
            IntPtr fg = NativeMethods.GetForegroundWindow();
            uint pid;
            uint tid = fg != IntPtr.Zero ? NativeMethods.GetWindowThreadProcessId(fg, out pid) : 0;
            IntPtr currentHkl = NativeMethods.GetKeyboardLayout(tid);

            _savedHkl = NativeMethods.GetLangId(currentHkl) != NativeMethods.LANG_EN_US ? currentHkl : IntPtr.Zero;
            _hasSavedProfile = false;

            TF_INPUTPROCESSORPROFILE activeProf;
            if (TryGetActiveProfile(out activeProf) && activeProf.langid != NativeMethods.LANG_EN_US)
            {
                _savedProfile = activeProf;
                _hasSavedProfile = true;
            }

            EnsureEnglishHkl();
            _interceptCount = 0;
            _isLocked = true;
            _lastSessionSwitchTick = 0;

            EnforceEnglishNow(false);
        }

        public void Unlock()
        {
            if (!_isLocked) return;
            _isLocked = false;

            // Restore the user's previous IME / layout smoothly
            bool restoredViaTsf = false;
            if (_hasSavedProfile && _profileMgr != null)
            {
                try
                {
                    Guid clsid = _savedProfile.clsid;
                    Guid guidProfile = _savedProfile.guidProfile;
                    int hr = _profileMgr.ActivateProfile(
                        _savedProfile.dwProfileType,
                        _savedProfile.langid,
                        ref clsid,
                        ref guidProfile,
                        _savedProfile.hkl,
                        NativeMethods.TF_IPPMF_FORSESSION);
                    restoredViaTsf = (hr == 0);
                }
                catch
                {
                    restoredViaTsf = false;
                }
            }

            IntPtr restoreHkl = _savedHkl;
            if (restoreHkl == IntPtr.Zero)
            {
                // If locked while already in English, find the first non-English (e.g. Chinese) HKL to keep ready,
                // or leave untouched if not needed.
                restoreHkl = FindNonEnglishHkl();
            }

            if (!restoredViaTsf && restoreHkl != IntPtr.Zero)
            {
                IntPtr fg = NativeMethods.GetForegroundWindow();
                if (fg != IntPtr.Zero)
                {
                    PostLayoutSwitch(fg, restoreHkl);
                }
                NativeMethods.ActivateKeyboardLayout(restoreHkl, 0);
            }

            if (_loadedTempEnglish && _englishHkl != IntPtr.Zero)
            {
                try { NativeMethods.UnloadKeyboardLayout(_englishHkl); } catch { }
                _englishHkl = IntPtr.Zero;
                _loadedTempEnglish = false;
            }
        }

        private static IntPtr FindNonEnglishHkl()
        {
            int count = NativeMethods.GetKeyboardLayoutList(0, null);
            if (count <= 0) return IntPtr.Zero;
            IntPtr[] list = new IntPtr[count];
            int actual = NativeMethods.GetKeyboardLayoutList(count, list);
            for (int i = 0; i < actual; i++)
            {
                if (NativeMethods.GetLangId(list[i]) != NativeMethods.LANG_EN_US)
                {
                    return list[i];
                }
            }
            return IntPtr.Zero;
        }

        public bool EnforceEnglishNow(bool countAsIntercept)
        {
            if (!_isLocked) return false;
            IntPtr enHkl = EnsureEnglishHkl();
            if (enHkl == IntPtr.Zero) return false;

            bool neededFix = false;
            IntPtr fg = NativeMethods.GetForegroundWindow();
            uint fgTid = 0;
            if (fg != IntPtr.Zero)
            {
                uint pid;
                fgTid = NativeMethods.GetWindowThreadProcessId(fg, out pid);
                IntPtr curHkl = NativeMethods.GetKeyboardLayout(fgTid);
                if (NativeMethods.GetLangId(curHkl) != NativeMethods.LANG_EN_US)
                {
                    neededFix = true;
                }
                else
                {
                    // Even if HKL looks English, make sure IME composition isn't somehow open
                    IntPtr imeWnd = NativeMethods.ImmGetDefaultIMEWnd(fg);
                    if (imeWnd != IntPtr.Zero)
                    {
                        IntPtr openStatus;
                        IntPtr res = NativeMethods.SendMessageTimeout(
                            imeWnd,
                            NativeMethods.WM_IME_CONTROL,
                            NativeMethods.IMC_GETOPENSTATUS,
                            IntPtr.Zero,
                            NativeMethods.SMTO_ABORTIFHUNG,
                            30,
                            out openStatus);
                        if (res != IntPtr.Zero && openStatus != IntPtr.Zero)
                        {
                            neededFix = true;
                        }
                    }
                }
            }

            if (!neededFix && countAsIntercept)
            {
                return false;
            }

            if (neededFix && countAsIntercept)
            {
                _interceptCount++;
            }

            // 1. Session-wide TSF profile switch (throttled to avoid flooding ctfmon)
            long now = Environment.TickCount;
            if (_profileMgr != null && (!countAsIntercept || unchecked(now - _lastSessionSwitchTick) >= 120))
            {
                _lastSessionSwitchTick = now;
                try
                {
                    Guid empty1 = Guid.Empty;
                    Guid empty2 = Guid.Empty;
                    _profileMgr.ActivateProfile(
                        NativeMethods.TF_PROFILETYPE_KEYBOARDLAYOUT,
                        NativeMethods.LANG_EN_US,
                        ref empty1,
                        ref empty2,
                        enHkl,
                        NativeMethods.TF_IPPMF_FORSESSION);
                }
                catch
                {
                    // Fallback to PostMessage below
                }
            }

            // 2. Switch our own thread and foreground window directly
            NativeMethods.ActivateKeyboardLayout(enHkl, 0);

            if (fg != IntPtr.Zero)
            {
                PostLayoutSwitch(fg, enHkl);
                ForceCloseIme(fg);

                NativeMethods.GUITHREADINFO gti = new NativeMethods.GUITHREADINFO();
                gti.cbSize = Marshal.SizeOf(typeof(NativeMethods.GUITHREADINFO));
                if (fgTid != 0 && NativeMethods.GetGUIThreadInfo(fgTid, ref gti))
                {
                    if (gti.hwndFocus != IntPtr.Zero && gti.hwndFocus != fg)
                    {
                        PostLayoutSwitch(gti.hwndFocus, enHkl);
                        ForceCloseIme(gti.hwndFocus);
                    }
                }
            }

            return neededFix;
        }

        private static void PostLayoutSwitch(IntPtr hwnd, IntPtr hkl)
        {
            NativeMethods.PostMessage(hwnd, NativeMethods.WM_INPUTLANGCHANGEREQUEST, IntPtr.Zero, hkl);
        }

        private static void ForceCloseIme(IntPtr hwnd)
        {
            IntPtr imeWnd = NativeMethods.ImmGetDefaultIMEWnd(hwnd);
            if (imeWnd != IntPtr.Zero)
            {
                IntPtr ignored;
                NativeMethods.SendMessageTimeout(
                    imeWnd,
                    NativeMethods.WM_IME_CONTROL,
                    NativeMethods.IMC_SETOPENSTATUS,
                    IntPtr.Zero,
                    NativeMethods.SMTO_ABORTIFHUNG,
                    30,
                    out ignored);
            }
        }

        public static IntPtr GetCurrentForegroundHkl()
        {
            IntPtr fg = NativeMethods.GetForegroundWindow();
            if (fg == IntPtr.Zero) return NativeMethods.GetKeyboardLayout(0);
            uint pid;
            uint tid = NativeMethods.GetWindowThreadProcessId(fg, out pid);
            return NativeMethods.GetKeyboardLayout(tid);
        }

        public void Dispose()
        {
            Unlock();
            if (_profileMgr != null)
            {
                try { Marshal.ReleaseComObject(_profileMgr); } catch { }
                _profileMgr = null;
            }
        }
    }

    public class MainForm : Form
    {
        private readonly ImeLockController _controller;
        private readonly bool _isAdmin;

        private IntPtr _winEventHook = IntPtr.Zero;
        private NativeMethods.WinEventDelegate _winEventDelegate;
        private Timer _guardTimer;
        private Timer _uiStatusTimer;

        private Panel _statusPanel;
        private Label _lblState;
        private Label _lblDetail;
        private Label _lblLiveIme;
        private Label _lblIntercepts;
        private Button _btnAction;
        private TextBox _txtTest;
        private CheckBox _chkTopMost;
        private CheckBox _chkTray;
        private Label _lblAdmin;
        private Button _btnAdmin;

        private NotifyIcon _trayIcon;
        private ContextMenuStrip _trayMenu;
        private ToolStripMenuItem _trayToggleItem;
        private Icon _iconUnlocked;
        private Icon _iconLocked;

        public MainForm()
        {
            _isAdmin = CheckIsAdministrator();
            _controller = new ImeLockController();

            InitializeIcons();
            InitializeUi();
            InitializeTray();
            InitializeHooksAndTimers();
            RefreshUi();

            SystemEvents.SessionEnding += OnSessionEnding;
        }

        private static bool CheckIsAdministrator()
        {
            try
            {
                WindowsIdentity id = WindowsIdentity.GetCurrent();
                WindowsPrincipal principal = new WindowsPrincipal(id);
                return principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch
            {
                return false;
            }
        }

        private void InitializeIcons()
        {
            _iconUnlocked = CreateBadgeIcon(Color.FromArgb(100, 116, 139), "IME");
            _iconLocked = CreateBadgeIcon(Color.FromArgb(16, 185, 129), "EN");
        }

        private static Icon CreateBadgeIcon(Color bgColor, string text)
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                using (SolidBrush br = new SolidBrush(bgColor))
                {
                    g.FillEllipse(br, 1, 1, 30, 30);
                }
                using (Pen pen = new Pen(Color.White, 2f))
                {
                    g.DrawEllipse(pen, 2, 2, 28, 28);
                }
                float fontSize = text.Length >= 3 ? 7.5f : (text.Length == 2 ? 9.5f : 11f);
                using (Font f = new Font("Segoe UI", fontSize, FontStyle.Bold))
                using (SolidBrush textBrush = new SolidBrush(Color.White))
                {
                    StringFormat sf = new StringFormat();
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    g.DrawString(text, f, textBrush, new RectangleF(0, 1, 32, 31), sf);
                }

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    using (Icon tmp = Icon.FromHandle(hIcon))
                    {
                        return (Icon)tmp.Clone();
                    }
                }
                finally
                {
                    NativeMethods.DestroyIcon(hIcon);
                }
            }
        }

        private void InitializeUi()
        {
            this.SuspendLayout();
            this.Text = _isAdmin ? "Game Input Lock [Admin]" : "Game Input Lock";
            this.Icon = _iconUnlocked;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(248, 250, 252);
            this.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);

            // Top Status Card
            _statusPanel = new Panel();
            _statusPanel.Location = new Point(18, 16);
            _statusPanel.Size = new Size(454, 114);
            _statusPanel.BorderStyle = BorderStyle.FixedSingle;
            this.Controls.Add(_statusPanel);

            _lblState = new Label();
            _lblState.Location = new Point(16, 12);
            _lblState.Size = new Size(422, 30);
            _lblState.Font = new Font("Segoe UI", 13.5f, FontStyle.Bold);
            _statusPanel.Controls.Add(_lblState);

            _lblDetail = new Label();
            _lblDetail.Location = new Point(16, 46);
            _lblDetail.Size = new Size(422, 58);
            _lblDetail.Font = new Font("Segoe UI", 8.8f, FontStyle.Regular);
            _lblDetail.ForeColor = Color.FromArgb(71, 85, 105);
            _statusPanel.Controls.Add(_lblDetail);

            // Primary Action Button
            _btnAction = new Button();
            _btnAction.Location = new Point(18, 142);
            _btnAction.Size = new Size(454, 46);
            _btnAction.FlatStyle = FlatStyle.Flat;
            _btnAction.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
            _btnAction.Cursor = Cursors.Hand;
            _btnAction.Click += OnActionClicked;
            this.Controls.Add(_btnAction);

            // Live Detection Card
            GroupBox grpLive = new GroupBox();
            grpLive.Text = " Live Input Status && Test ";
            grpLive.Location = new Point(18, 200);
            grpLive.Size = new Size(454, 126);
            grpLive.BackColor = Color.White;
            grpLive.ForeColor = Color.FromArgb(51, 65, 85);
            this.Controls.Add(grpLive);

            _lblLiveIme = new Label();
            _lblLiveIme.Location = new Point(14, 26);
            _lblLiveIme.Size = new Size(290, 22);
            _lblLiveIme.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            _lblLiveIme.ForeColor = Color.FromArgb(30, 41, 59);
            grpLive.Controls.Add(_lblLiveIme);

            _lblIntercepts = new Label();
            _lblIntercepts.Location = new Point(306, 26);
            _lblIntercepts.Size = new Size(134, 22);
            _lblIntercepts.TextAlign = ContentAlignment.MiddleRight;
            _lblIntercepts.Font = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            _lblIntercepts.ForeColor = Color.FromArgb(100, 116, 139);
            grpLive.Controls.Add(_lblIntercepts);

            Label lblTestHint = new Label();
            lblTestHint.Text = "Test box (while locked, try Shift / Ctrl+Space / Alt+Shift — stays English):";
            lblTestHint.Location = new Point(14, 52);
            lblTestHint.Size = new Size(426, 20);
            lblTestHint.Font = new Font("Segoe UI", 8.3f, FontStyle.Regular);
            lblTestHint.ForeColor = Color.FromArgb(100, 116, 139);
            grpLive.Controls.Add(lblTestHint);

            _txtTest = new TextBox();
            _txtTest.Location = new Point(14, 78);
            _txtTest.Size = new Size(426, 28);
            _txtTest.Font = new Font("Segoe UI", 10f, FontStyle.Regular);
            grpLive.Controls.Add(_txtTest);

            // Options
            _chkTray = new CheckBox();
            _chkTray.Text = "Minimize to system tray (recommended)";
            _chkTray.Checked = true;
            _chkTray.Location = new Point(20, 336);
            _chkTray.Size = new Size(280, 24);
            this.Controls.Add(_chkTray);

            _chkTopMost = new CheckBox();
            _chkTopMost.Text = "Always on top";
            _chkTopMost.Checked = false;
            _chkTopMost.Location = new Point(352, 336);
            _chkTopMost.Size = new Size(120, 24);
            _chkTopMost.CheckedChanged += delegate { this.TopMost = _chkTopMost.Checked; };
            this.Controls.Add(_chkTopMost);

            // Footer
            _lblAdmin = new Label();
            _lblAdmin.Location = new Point(18, 372);
            _lblAdmin.Size = new Size(330, 28);
            _lblAdmin.Font = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            if (_isAdmin)
            {
                _lblAdmin.Text = "Privileges: Administrator (works with elevated games)";
                _lblAdmin.ForeColor = Color.FromArgb(21, 128, 61);
            }
            else
            {
                _lblAdmin.Text = "Standard user (elevate if blocked by admin games)";
                _lblAdmin.ForeColor = Color.FromArgb(180, 83, 9);
            }
            this.Controls.Add(_lblAdmin);

            _btnAdmin = new Button();
            _btnAdmin.Text = "Run as Admin";
            _btnAdmin.Location = new Point(356, 368);
            _btnAdmin.Size = new Size(116, 28);
            _btnAdmin.FlatStyle = FlatStyle.Flat;
            _btnAdmin.BackColor = Color.FromArgb(254, 243, 199);
            _btnAdmin.ForeColor = Color.FromArgb(146, 64, 14);
            _btnAdmin.FlatAppearance.BorderColor = Color.FromArgb(252, 211, 77);
            _btnAdmin.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _btnAdmin.Cursor = Cursors.Hand;
            _btnAdmin.Visible = !_isAdmin;
            _btnAdmin.Click += OnRestartAdminClicked;
            this.Controls.Add(_btnAdmin);

            this.AutoScaleDimensions = new SizeF(96F, 96F);
            this.AutoScaleMode = AutoScaleMode.Dpi;
            this.ClientSize = new Size(490, 412);
            this.Resize += OnFormResize;
            this.FormClosing += OnFormClosing;
            this.ResumeLayout(false);
        }

        private void InitializeTray()
        {
            _trayMenu = new ContextMenuStrip();

            ToolStripMenuItem showItem = new ToolStripMenuItem("Show Window");
            showItem.Click += delegate { RestoreFromTray(); };
            _trayMenu.Items.Add(showItem);

            _trayToggleItem = new ToolStripMenuItem("Lock to US English");
            _trayToggleItem.Click += delegate { ToggleLock(); };
            _trayMenu.Items.Add(_trayToggleItem);

            _trayMenu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem exitItem = new ToolStripMenuItem("Restore && Exit");
            exitItem.Click += delegate
            {
                this.Close();
            };
            _trayMenu.Items.Add(exitItem);

            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = _iconUnlocked;
            _trayIcon.Text = "Game Input Lock - Unlocked";
            _trayIcon.ContextMenuStrip = _trayMenu;
            _trayIcon.Visible = true;
            _trayIcon.DoubleClick += delegate { RestoreFromTray(); };
        }

        private void InitializeHooksAndTimers()
        {
            _winEventDelegate = new NativeMethods.WinEventDelegate(OnForegroundChanged);
            _winEventHook = NativeMethods.SetWinEventHook(
                NativeMethods.EVENT_SYSTEM_FOREGROUND,
                NativeMethods.EVENT_SYSTEM_FOREGROUND,
                IntPtr.Zero,
                _winEventDelegate,
                0,
                0,
                NativeMethods.WINEVENT_OUTOFCONTEXT);

            // Fast 45ms guard timer on STA UI thread (0.0% CPU, instantly bounces back Alt+Shift / Win+Space)
            _guardTimer = new Timer();
            _guardTimer.Interval = 45;
            _guardTimer.Tick += OnGuardTick;
            _guardTimer.Start();

            // 250ms live UI status monitor
            _uiStatusTimer = new Timer();
            _uiStatusTimer.Interval = 250;
            _uiStatusTimer.Tick += OnUiStatusTick;
            _uiStatusTimer.Start();
        }

        private void OnForegroundChanged(
            IntPtr hWinEventHook,
            uint eventType,
            IntPtr hwnd,
            int idObject,
            int idChild,
            uint dwEventThread,
            uint dwmsEventTime)
        {
            if (_controller.IsLocked)
            {
                _controller.EnforceEnglishNow(true);
            }
        }

        private void OnGuardTick(object sender, EventArgs e)
        {
            if (_controller.IsLocked)
            {
                _controller.EnforceEnglishNow(true);
            }
        }

        private void OnUiStatusTick(object sender, EventArgs e)
        {
            IntPtr curHkl = ImeLockController.GetCurrentForegroundHkl();
            _lblLiveIme.Text = "Active Layout: " + NativeMethods.DescribeHkl(curHkl);
            _lblIntercepts.Text = _controller.IsLocked
                ? string.Format("Blocked switches: {0}", _controller.InterceptCount)
                : "";
        }

        private void OnActionClicked(object sender, EventArgs e)
        {
            ToggleLock();
        }

        private void ToggleLock()
        {
            if (_controller.IsLocked)
            {
                _controller.Unlock();
            }
            else
            {
                _controller.Lock();
            }
            RefreshUi();
        }

        private void RefreshUi()
        {
            if (_controller.IsLocked)
            {
                _statusPanel.BackColor = Color.FromArgb(236, 253, 245);
                _lblState.Text = "🔒 Locked to US English";
                _lblState.ForeColor = Color.FromArgb(6, 95, 70);
                _lblDetail.Text = "Pressing Shift / Ctrl / Space / Alt+Shift / Win+Space won't trigger IME or switch layouts in-game.\nClick below (or close the app / reboot) to restore immediately.";

                _btnAction.Text = "Restore Normal Input (Unlock)";
                _btnAction.BackColor = Color.FromArgb(220, 38, 38);
                _btnAction.ForeColor = Color.White;
                _btnAction.FlatAppearance.BorderColor = Color.FromArgb(185, 28, 28);

                _trayToggleItem.Text = "Restore Normal Input (Unlock)";
                _trayIcon.Icon = _iconLocked;
                _trayIcon.Text = "Game Input Lock - Locked (EN)";
                this.Icon = _iconLocked;
            }
            else
            {
                _statusPanel.BackColor = Color.FromArgb(241, 245, 249);
                _lblState.Text = "🔓 Unlocked (Normal Mode)";
                _lblState.ForeColor = Color.FromArgb(51, 65, 85);
                _lblDetail.Text = "System IME and keyboard layouts work normally.\nZero system language edits and zero disk files — closing or rebooting always restores normal input.";

                _btnAction.Text = "Lock to US English (Click Before Gaming)";
                _btnAction.BackColor = Color.FromArgb(16, 185, 129);
                _btnAction.ForeColor = Color.White;
                _btnAction.FlatAppearance.BorderColor = Color.FromArgb(5, 150, 105);

                _trayToggleItem.Text = "Lock to US English";
                _trayIcon.Icon = _iconUnlocked;
                _trayIcon.Text = "Game Input Lock - Unlocked";
                this.Icon = _iconUnlocked;
            }

            OnUiStatusTick(this, EventArgs.Empty);
        }

        private void OnRestartAdminClicked(object sender, EventArgs e)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = Application.ExecutablePath;
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                Process.Start(psi);
                this.Close();
            }
            catch
            {
                MessageBox.Show("Administrator permission was not granted. Continuing with standard privileges.", "Notice",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void OnFormResize(object sender, EventArgs e)
        {
            if (this.WindowState == FormWindowState.Minimized && _chkTray.Checked)
            {
                this.Hide();
            }
        }

        private void RestoreFromTray()
        {
            this.Show();
            this.WindowState = FormWindowState.Normal;
            this.Activate();
        }

        private void OnSessionEnding(object sender, SessionEndingEventArgs e)
        {
            _controller.Unlock();
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            // Closing always unlocks cleanly so system is never left locked
            SystemEvents.SessionEnding -= OnSessionEnding;

            if (_guardTimer != null) { _guardTimer.Stop(); _guardTimer.Dispose(); }
            if (_uiStatusTimer != null) { _uiStatusTimer.Stop(); _uiStatusTimer.Dispose(); }

            if (_winEventHook != IntPtr.Zero)
            {
                NativeMethods.UnhookWinEvent(_winEventHook);
                _winEventHook = IntPtr.Zero;
            }

            _controller.Dispose();

            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }
            if (_iconUnlocked != null) _iconUnlocked.Dispose();
            if (_iconLocked != null) _iconLocked.Dispose();
        }
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, "Local\\GameInputLockV2SingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show("Game Input Lock is already running. Check the taskbar or system tray.",
                        "Already Running", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                try { NativeMethods.SetProcessDPIAware(); } catch { }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
            }
        }
    }
}
