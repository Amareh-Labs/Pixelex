using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Forms;

namespace Pixelex
{
    internal sealed class CursorBank : IDisposable
    {
        public IntPtr NormalRing;
        public IntPtr NormalRingPressed;
        public IntPtr IBeam;
        public IntPtr Interactive;
        public IntPtr InteractivePressed;
        public IntPtr Drag;
        public IntPtr Wait;
        public IntPtr Denied;
        public IntPtr Cross;
        public IntPtr ResizeH;
        public IntPtr ResizeV;
        public IntPtr ResizeNWSE;
        public IntPtr ResizeNESW;
        public IntPtr ScrollUp;
        public IntPtr ScrollDown;

        public void Dispose()
        {
            Destroy(ref NormalRing);
            Destroy(ref NormalRingPressed);
            Destroy(ref IBeam);
            Destroy(ref Interactive);
            Destroy(ref InteractivePressed);
            Destroy(ref Drag);
            Destroy(ref Wait);
            Destroy(ref Denied);
            Destroy(ref Cross);
            Destroy(ref ResizeH);
            Destroy(ref ResizeV);
            Destroy(ref ResizeNWSE);
            Destroy(ref ResizeNESW);
            Destroy(ref ScrollUp);
            Destroy(ref ScrollDown);
        }

        private static void Destroy(ref IntPtr h)
        {
            if (h != IntPtr.Zero)
            {
                try { Win32.DestroyIcon(h); } catch { }
                h = IntPtr.Zero;
            }
        }
    }

    internal enum OverrideState
    {
        None = 0,
        UiaInteractive = 1,
        ScrollUp = 2,
        ScrollDown = 3
    }

    internal sealed class CursorOverlayForm : Form
    {
        private const int HotkeyId = 9001;

        private readonly object _settingsLock = new object();
        private readonly object _dibLock = new object();
        private readonly object _bankLock = new object();

        private CursorSettings _settings;
        private CursorTheme _theme;

        // Hardware cursor banks (Light & Dark surface variants)
        private CursorBank _lightBank;
        private CursorBank _darkBank;
        private float _bakedDpi = 1.0f;
        private string _bakedThemeId = "";
        private int _bakedExpandedSize = -1;
        private float _bakedScale = -1f;
        private bool _bakedShowLabel = true;

        // Pre-baked Halo DIB section (zero per-frame allocations!)
        private IntPtr _haloMemDc = IntPtr.Zero;
        private IntPtr _haloDib = IntPtr.Zero;
        private IntPtr _haloOldObj = IntPtr.Zero;
        private int _haloCanvasSize = 260;

        // Raw input scroll wheel tracking (100% asynchronous, zero mouse hook!)
        private volatile int _scrollDir = 0;
        private volatile int _lastScrollTicks = 0;

        // Active hardware cursor state tracking (avoid redundant SetSystemCursor calls)
        private volatile bool _isDarkSurface = false;
        private bool _appliedDarkSurface = false;
        private OverrideState _appliedOverride = OverrideState.None;
        private bool _appliedPressed = false;
        private bool _systemCursorsActive = false;

        // High-res halo animation thread
        private Thread _haloThread;
        private volatile bool _running = false;
        private float _haloX;
        private float _haloY;
        private bool _haloPosInit = false;
        private IntPtr _overlayHandle = IntPtr.Zero;

        // Background UIA + Luminance worker thread
        private Thread _probeThread;
        private volatile bool _uiaInteractive = false;
        private int _lastLumCheckTicks = 0;
        private int _lastSurfaceFlipTicks = 0;
        private IntPtr _hOrigArrow;

        public event Action<bool> EnabledToggledByHotkey;

        public CursorOverlayForm(CursorSettings initialSettings)
        {
            _settings = initialSettings.Clone();
            _theme = ThemeCatalog.GetById(_settings.ThemeId);

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(-2000, -2000);
            Size = new Size(260, 260);
            TopMost = true;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= Win32.WS_EX_LAYERED
                            | Win32.WS_EX_TRANSPARENT
                            | Win32.WS_EX_TOPMOST
                            | Win32.WS_EX_TOOLWINDOW
                            | Win32.WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            _overlayHandle = this.Handle;
            Win32.timeBeginPeriod(1);
            Win32.RegisterHotKey(this.Handle, HotkeyId, Win32.MOD_CONTROL | Win32.MOD_ALT, (uint)Keys.M);

            _hOrigArrow = Win32.LoadCursor(IntPtr.Zero, Win32.IDC_ARROW);

            Win32.POINT pt;
            if (Win32.GetCursorPos(out pt))
            {
                _bakedDpi = Win32.GetScaleForPoint(pt.X, pt.Y);
                _haloX = pt.X;
                _haloY = pt.Y;
                _haloPosInit = true;
            }

            RebuildAssets(_settings, _theme, _bakedDpi);
            RegisterRawMouseInput();

            if (_settings.Enabled)
            {
                ApplyFullCursorBank(true);
            }
            else
            {
                Visible = false;
            }

            _running = true;

            _probeThread = new Thread(BackgroundProbeLoop);
            _probeThread.IsBackground = true;
            _probeThread.SetApartmentState(ApartmentState.MTA);
            _probeThread.Start();

            _haloThread = new Thread(HaloAnimationLoop);
            _haloThread.IsBackground = true;
            _haloThread.Priority = ThreadPriority.Highest;
            _haloThread.Start();
        }

        private void RegisterRawMouseInput()
        {
            try
            {
                Win32.RAWINPUTDEVICE[] rid = new Win32.RAWINPUTDEVICE[1];
                rid[0].usUsagePage = 0x01; // Generic Desktop Controls
                rid[0].usUsage = 0x02;     // Mouse
                rid[0].dwFlags = Win32.RIDEV_INPUTSINK;
                rid[0].hwndTarget = this.Handle;
                Win32.RegisterRawInputDevices(rid, 1, (uint)Marshal.SizeOf(typeof(Win32.RAWINPUTDEVICE)));
            }
            catch { }
        }

        private void HandleRawInput(IntPtr lParam)
        {
            uint size = 0;
            uint hdrSize = (uint)Marshal.SizeOf(typeof(Win32.RAWINPUTHEADER));
            Win32.GetRawInputData(lParam, Win32.RID_INPUT, IntPtr.Zero, ref size, hdrSize);
            if (size < hdrSize + 20 || size > 1024) return;

            IntPtr buf = Marshal.AllocHGlobal((int)size);
            try
            {
                if (Win32.GetRawInputData(lParam, Win32.RID_INPUT, buf, ref size, hdrSize) >= hdrSize)
                {
                    Win32.RAWINPUTHEADER hdr = (Win32.RAWINPUTHEADER)Marshal.PtrToStructure(buf, typeof(Win32.RAWINPUTHEADER));
                    if (hdr.dwType == Win32.RIM_TYPEMOUSE)
                    {
                        IntPtr mousePtr = new IntPtr(buf.ToInt64() + hdrSize);
                        Win32.RAWMOUSE mouse = (Win32.RAWMOUSE)Marshal.PtrToStructure(mousePtr, typeof(Win32.RAWMOUSE));
                        if ((mouse.usButtonFlags & Win32.RI_MOUSE_WHEEL) != 0)
                        {
                            short delta = (short)mouse.usButtonData;
                            if (delta != 0)
                            {
                                _scrollDir = (delta > 0) ? 1 : -1;
                                _lastScrollTicks = Environment.TickCount;
                            }
                        }
                    }
                }
            }
            catch { }
            finally
            {
                Marshal.FreeHGlobal(buf);
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Win32.WM_INPUT)
            {
                HandleRawInput(m.LParam);
                return;
            }
            if (m.Msg == Win32.WM_HOTKEY && m.WParam.ToInt32() == HotkeyId)
            {
                bool nowEnabled;
                lock (_settingsLock)
                {
                    _settings.Enabled = !_settings.Enabled;
                    nowEnabled = _settings.Enabled;
                }
                ApplyEnabledState(nowEnabled);
                if (EnabledToggledByHotkey != null) EnabledToggledByHotkey(nowEnabled);
                return;
            }
            base.WndProc(ref m);
        }

        public void UpdateSettings(CursorSettings newSettings)
        {
            bool enabledChanged;
            bool nowEnabled;
            bool needRebuild;
            CursorTheme newTheme;

            lock (_settingsLock)
            {
                enabledChanged = (_settings.Enabled != newSettings.Enabled);
                nowEnabled = newSettings.Enabled;
                needRebuild = _settings.ThemeId != newSettings.ThemeId
                           || Math.Abs(_settings.CursorScale - newSettings.CursorScale) > 0.005f
                           || _settings.ExpandedCircleSize != newSettings.ExpandedCircleSize
                           || _settings.ShowHoverLabel != newSettings.ShowHoverLabel
                           || _settings.FillStyle != newSettings.FillStyle
                           || _settings.ShowHalo != newSettings.ShowHalo
                           || Math.Abs(_settings.HaloOpacity - newSettings.HaloOpacity) > 0.01f;

                _settings = newSettings.Clone();
                _theme = ThemeCatalog.GetById(_settings.ThemeId);
                newTheme = _theme;

                if (_settings.Contrast == ContrastMode.Light) _isDarkSurface = false;
                else if (_settings.Contrast == ContrastMode.Dark) _isDarkSurface = true;
            }

            if (needRebuild)
            {
                RebuildAssets(newSettings, newTheme, _bakedDpi);
            }

            if (enabledChanged)
            {
                ApplyEnabledState(nowEnabled);
            }
            else if (nowEnabled)
            {
                if (needRebuild) ApplyFullCursorBank(true);
                if (newSettings.ShowHalo && newSettings.HaloOpacity > 0.02f)
                {
                    Visible = true;
                    if (_haloPosInit) CommitPrebakedHalo((int)Math.Round(_haloX), (int)Math.Round(_haloY), newSettings.HaloOpacity);
                }
                else
                {
                    Visible = false;
                }
            }
        }

        private void ApplyEnabledState(bool enable)
        {
            if (enable)
            {
                ApplyFullCursorBank(true);
                Visible = true;
            }
            else
            {
                RestoreSystemCursors();
                Visible = false;
            }
        }

        public void RestoreSystemCursors()
        {
            Win32.SystemParametersInfo(Win32.SPI_SETCURSORS, 0, IntPtr.Zero, Win32.SPIF_SENDCHANGE);
            _systemCursorsActive = false;
            _appliedOverride = OverrideState.None;
            _appliedPressed = false;
        }

        private void ApplyFullCursorBank(bool force)
        {
            lock (_bankLock)
            {
                bool dark = _isDarkSurface;
                CursorBank bank = dark ? _darkBank : _lightBank;
                if (bank == null) return;
                if (!force && _systemCursorsActive && _appliedDarkSurface == dark) return;

                SetSysCur(bank.NormalRing, Win32.IDC_ARROW);
                SetSysCur(bank.IBeam, Win32.IDC_IBEAM);
                SetSysCur(bank.Interactive, Win32.IDC_HAND);
                SetSysCur(bank.Drag, Win32.IDC_SIZEALL);
                SetSysCur(bank.Wait, Win32.IDC_WAIT);
                SetSysCur(bank.Wait, Win32.IDC_APPSTARTING);
                SetSysCur(bank.Denied, Win32.IDC_NO);
                SetSysCur(bank.Cross, Win32.IDC_CROSS);
                SetSysCur(bank.ResizeH, Win32.IDC_SIZEWE);
                SetSysCur(bank.ResizeV, Win32.IDC_SIZENS);
                SetSysCur(bank.ResizeNWSE, Win32.IDC_SIZENWSE);
                SetSysCur(bank.ResizeNESW, Win32.IDC_SIZENESW);
                SetSysCur(bank.NormalRing, Win32.IDC_UPARROW);
                SetSysCur(bank.Interactive, Win32.IDC_HELP);

                _appliedDarkSurface = dark;
                _appliedOverride = OverrideState.None;
                _appliedPressed = false;
                _systemCursorsActive = true;
            }
        }

        private static void SetSysCur(IntPtr hTemplate, int ocrId)
        {
            if (hTemplate == IntPtr.Zero) return;
            IntPtr copy = Win32.CopyIcon(hTemplate);
            if (copy != IntPtr.Zero)
            {
                Win32.SetSystemCursor(copy, (uint)ocrId);
            }
        }

        private void HaloAnimationLoop()
        {
            IntPtr timer = IntPtr.Zero;
            try
            {
                timer = Win32.CreateWaitableTimerEx(IntPtr.Zero, null, Win32.CREATE_WAITABLE_TIMER_HIGH_RESOLUTION, Win32.TIMER_ALL_ACCESS);
                if (timer != IntPtr.Zero)
                {
                    long due = -70000; // 7ms (~142Hz)
                    Win32.SetWaitableTimer(timer, ref due, 7, IntPtr.Zero, IntPtr.Zero, false);
                }
            }
            catch { timer = IntPtr.Zero; }

            int lastZTicks = 0;
            int lastDpiCheck = 0;
            bool settled = false;

            while (_running)
            {
                if (timer != IntPtr.Zero)
                {
                    Win32.WaitForSingleObject(timer, 20);
                }
                else
                {
                    Thread.Sleep(7);
                }

                CursorSettings s;
                CursorTheme theme;
                lock (_settingsLock)
                {
                    s = _settings;
                    theme = _theme;
                }

                if (!s.Enabled) continue;

                Win32.POINT pt;
                if (!Win32.GetCursorPos(out pt)) continue;

                int now = Environment.TickCount;

                // Check DPI changes occasionally
                if (now - lastDpiCheck > 700)
                {
                    lastDpiCheck = now;
                    float curDpi = Win32.GetScaleForPoint(pt.X, pt.Y);
                    if (Math.Abs(curDpi - _bakedDpi) > 0.05f)
                    {
                        RebuildAssets(s, theme, curDpi);
                        ApplyFullCursorBank(true);
                    }
                }

                // Update dynamic hardware cursor states (Scroll arrows, UIA Buttons, Click press, Dark/Light flip)
                SyncDynamicHardwareCursor(s, now);

                if (!s.ShowHalo || s.HaloOpacity <= 0.02f) continue;

                if (!_haloPosInit)
                {
                    _haloX = pt.X;
                    _haloY = pt.Y;
                    _haloPosInit = true;
                }

                float dx = pt.X - _haloX;
                float dy = pt.Y - _haloY;

                if (Math.Abs(dx) > 0.25f || Math.Abs(dy) > 0.25f)
                {
                    settled = false;
                    float speedMul = Math.Max(0.45f, Math.Min(1.75f, s.Smoothness));
                    float lerp = Math.Min(0.85f, 0.24f * speedMul);
                    _haloX += dx * lerp;
                    _haloY += dy * lerp;

                    if (Math.Abs(pt.X - _haloX) < 0.3f && Math.Abs(pt.Y - _haloY) < 0.3f)
                    {
                        _haloX = pt.X;
                        _haloY = pt.Y;
                    }

                    CommitPrebakedHalo((int)Math.Round(_haloX), (int)Math.Round(_haloY), s.HaloOpacity);

                    // Keep halo above Taskbar without spamming SetWindowPos on idle
                    if (now - lastZTicks > 180)
                    {
                        lastZTicks = now;
                        if (Win32.GetWindow(_overlayHandle, Win32.GW_HWNDPREV) != IntPtr.Zero)
                        {
                            Win32.SetWindowPos(_overlayHandle, Win32.HWND_TOPMOST, 0, 0, 0, 0,
                                Win32.SWP_NOMOVE | Win32.SWP_NOSIZE | Win32.SWP_NOACTIVATE | Win32.SWP_NOREDRAW | Win32.SWP_NOSENDCHANGING);
                        }
                    }
                }
                else if (!settled)
                {
                    settled = true;
                    _haloX = pt.X;
                    _haloY = pt.Y;
                    CommitPrebakedHalo((int)Math.Round(_haloX), (int)Math.Round(_haloY), s.HaloOpacity);
                }
            }

            if (timer != IntPtr.Zero) Win32.CloseHandle(timer);
        }

        private void SyncDynamicHardwareCursor(CursorSettings s, int now)
        {
            lock (_bankLock)
            {
                bool dark = _isDarkSurface;
                if (dark != _appliedDarkSurface)
                {
                    ApplyFullCursorBank(true);
                }

                CursorBank bank = dark ? _darkBank : _lightBank;
                if (bank == null) return;

                bool scrolling = (now - _lastScrollTicks) < 380 && _scrollDir != 0;
                bool leftDown = (Win32.GetAsyncKeyState(Win32.VK_LBUTTON) & 0x8000) != 0;

                OverrideState desiredOverride = OverrideState.None;
                if (scrolling)
                {
                    desiredOverride = (_scrollDir > 0) ? OverrideState.ScrollUp : OverrideState.ScrollDown;
                }
                else if (s.SmartButtonDetection && _uiaInteractive)
                {
                    desiredOverride = OverrideState.UiaInteractive;
                }

                if (desiredOverride != _appliedOverride || leftDown != _appliedPressed)
                {
                    if (desiredOverride == OverrideState.ScrollUp)
                    {
                        SetSysCur(bank.ScrollUp, Win32.IDC_ARROW);
                        SetSysCur(bank.ScrollUp, Win32.IDC_IBEAM);
                        SetSysCur(bank.ScrollUp, Win32.IDC_HAND);
                    }
                    else if (desiredOverride == OverrideState.ScrollDown)
                    {
                        SetSysCur(bank.ScrollDown, Win32.IDC_ARROW);
                        SetSysCur(bank.ScrollDown, Win32.IDC_IBEAM);
                        SetSysCur(bank.ScrollDown, Win32.IDC_HAND);
                    }
                    else if (desiredOverride == OverrideState.UiaInteractive)
                    {
                        SetSysCur(leftDown ? bank.InteractivePressed : bank.Interactive, Win32.IDC_ARROW);
                        SetSysCur(bank.IBeam, Win32.IDC_IBEAM);
                        SetSysCur(leftDown ? bank.InteractivePressed : bank.Interactive, Win32.IDC_HAND);
                    }
                    else
                    {
                        SetSysCur(leftDown ? bank.NormalRingPressed : bank.NormalRing, Win32.IDC_ARROW);
                        SetSysCur(bank.IBeam, Win32.IDC_IBEAM);
                        SetSysCur(leftDown ? bank.InteractivePressed : bank.Interactive, Win32.IDC_HAND);
                    }

                    _appliedOverride = desiredOverride;
                    _appliedPressed = leftDown;
                }
            }
        }

        private void CommitPrebakedHalo(int centerX, int centerY, float haloOpacity)
        {
            lock (_dibLock)
            {
                if (_haloMemDc == IntPtr.Zero || _overlayHandle == IntPtr.Zero) return;

                int half = _haloCanvasSize / 2;
                Win32.POINT topPos = new Win32.POINT(centerX - half, centerY - half);
                Win32.SIZE size = new Win32.SIZE(_haloCanvasSize, _haloCanvasSize);
                Win32.POINT srcPos = new Win32.POINT(0, 0);

                byte alpha = (byte)Math.Max(0, Math.Min(255, (int)Math.Round(255f * Math.Min(1.0f, haloOpacity))));
                Win32.BLENDFUNCTION blend = new Win32.BLENDFUNCTION
                {
                    BlendOp = Win32.AC_SRC_OVER,
                    BlendFlags = 0,
                    SourceConstantAlpha = alpha,
                    AlphaFormat = Win32.AC_SRC_ALPHA
                };

                Win32.UpdateLayeredWindow(_overlayHandle, IntPtr.Zero, ref topPos, ref size, _haloMemDc, ref srcPos, 0, ref blend, Win32.ULW_ALPHA);
            }
        }

        private void BackgroundProbeLoop()
        {
            while (_running)
            {
                CursorSettings s;
                lock (_settingsLock) { s = _settings; }

                if (s.Enabled)
                {
                    Win32.POINT pt;
                    if (Win32.GetCursorPos(out pt))
                    {
                        // 1. UI Automation interactive button check (when arrow cursor active)
                        if (s.SmartButtonDetection)
                        {
                            Win32.CURSORINFO ci = new Win32.CURSORINFO();
                            ci.cbSize = Marshal.SizeOf(ci);
                            Win32.GetCursorInfo(ref ci);

                            if (ci.hCursor == _hOrigArrow)
                            {
                                bool interactive = false;
                                try
                                {
                                    AutomationElement el = AutomationElement.FromPoint(new System.Windows.Point(pt.X, pt.Y));
                                    if (el != null)
                                    {
                                        ControlType ct = el.Current.ControlType;
                                        if (ct == ControlType.Button ||
                                            ct == ControlType.Hyperlink ||
                                            ct == ControlType.MenuItem ||
                                            ct == ControlType.TabItem ||
                                            ct == ControlType.SplitButton ||
                                            ct == ControlType.CheckBox ||
                                            ct == ControlType.RadioButton)
                                        {
                                            interactive = true;
                                        }
                                    }
                                }
                                catch { }
                                _uiaInteractive = interactive;
                            }
                            else
                            {
                                _uiaInteractive = false;
                            }
                        }
                        else
                        {
                            _uiaInteractive = false;
                        }

                        // 2. Async Auto-Contrast check (completely off cursor/halo thread — zero DWM stall!)
                        int now = Environment.TickCount;
                        if (s.Contrast == ContrastMode.Auto && (now - _lastLumCheckTicks) > 320)
                        {
                            _lastLumCheckTicks = now;
                            SampleSurfaceContrastAsync(pt.X, pt.Y, now);
                        }
                    }
                }
                Thread.Sleep(70);
            }
        }

        private void SampleSurfaceContrastAsync(int x, int y, int now)
        {
            if (now - _lastSurfaceFlipTicks < 450) return;
            IntPtr screenDc = IntPtr.Zero;
            try
            {
                screenDc = Win32.GetDC(IntPtr.Zero);
                if (screenDc == IntPtr.Zero) return;

                int[] dx = new int[] { -28, 28, -28, 28 };
                int[] dy = new int[] { -28, -28, 28, 28 };
                float total = 0f;
                int count = 0;

                for (int i = 0; i < 4; i++)
                {
                    uint px = Win32.GetPixel(screenDc, x + dx[i], y + dy[i]);
                    if (px != 0xFFFFFFFF)
                    {
                        int r = (int)(px & 0x000000FF);
                        int g = (int)((px & 0x0000FF00) >> 8);
                        int b = (int)((px & 0x00FF0000) >> 16);
                        total += (0.299f * r + 0.587f * g + 0.114f * b);
                        count++;
                    }
                }
                if (count == 0) return;

                float lum = total / count;
                if (_isDarkSurface && lum > 158f)
                {
                    _isDarkSurface = false;
                    _lastSurfaceFlipTicks = now;
                    RebuildHaloOnly();
                }
                else if (!_isDarkSurface && lum < 92f)
                {
                    _isDarkSurface = true;
                    _lastSurfaceFlipTicks = now;
                    RebuildHaloOnly();
                }
            }
            catch { }
            finally
            {
                if (screenDc != IntPtr.Zero) Win32.ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        private void RebuildAssets(CursorSettings s, CursorTheme theme, float dpi)
        {
            _bakedDpi = dpi;
            _bakedThemeId = theme.Id;
            _bakedExpandedSize = s.ExpandedCircleSize;
            _bakedScale = s.CursorScale;
            _bakedShowLabel = s.ShowHoverLabel;

            float unit = dpi * s.CursorScale;
            int curCanvas = Math.Max(96, ((int)Math.Ceiling(96 * unit) + 3) & ~3);
            if (curCanvas > 160) curCanvas = 160;

            CursorBank newLight = BuildBank(curCanvas, unit, s, theme, false);
            CursorBank newDark = BuildBank(curCanvas, unit, s, theme, true);

            lock (_bankLock)
            {
                CursorBank oldLight = _lightBank;
                CursorBank oldDark = _darkBank;
                _lightBank = newLight;
                _darkBank = newDark;
                if (oldLight != null) oldLight.Dispose();
                if (oldDark != null) oldDark.Dispose();
            }

            RebuildHaloDib(s, theme, unit, _isDarkSurface);
        }

        private void RebuildHaloOnly()
        {
            CursorSettings s;
            CursorTheme theme;
            lock (_settingsLock)
            {
                s = _settings;
                theme = _theme;
            }
            RebuildHaloDib(s, theme, _bakedDpi * s.CursorScale, _isDarkSurface);
        }

        private void RebuildHaloDib(CursorSettings s, CursorTheme theme, float unit, bool darkSurface)
        {
            int size = Math.Max(160, Math.Min(360, ((int)Math.Ceiling(260 * unit) + 3) & ~3));
            float radius = size * 0.48f;

            using (Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppPArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                if (s.ShowHalo && s.HaloOpacity > 0.02f)
                {
                    Color cInner = darkSurface ? theme.HaloInnerDark : theme.HaloInnerLight;
                    Color cMid = darkSurface ? theme.HaloMidDark : theme.HaloMidLight;
                    float boost = Math.Min(1.35f, s.HaloOpacity);
                    cInner = Color.FromArgb(ClampByte(cInner.A * boost), cInner);
                    cMid = Color.FromArgb(ClampByte(cMid.A * boost), cMid);

                    float c = size * 0.5f;
                    using (GraphicsPath gp = new GraphicsPath())
                    {
                        gp.AddEllipse(c - radius, c - radius, radius * 2f, radius * 2f);
                        using (PathGradientBrush pgb = new PathGradientBrush(gp))
                        {
                            pgb.CenterPoint = new PointF(c, c);
                            pgb.CenterColor = cInner;
                            ColorBlend cb = new ColorBlend(4);
                            cb.Colors = new Color[]
                            {
                                Color.FromArgb(0, cMid),
                                Color.FromArgb(ClampByte(cMid.A * 0.35f), cMid),
                                cMid,
                                cInner
                            };
                            cb.Positions = new float[] { 0.0f, 0.38f, 0.66f, 1.0f };
                            pgb.InterpolationColors = cb;
                            g.FillPath(pgb, gp);
                        }
                    }
                }

                lock (_dibLock)
                {
                    FreeHaloDib();
                    _haloCanvasSize = size;

                    IntPtr screenDc = Win32.GetDC(IntPtr.Zero);
                    _haloMemDc = Win32.CreateCompatibleDC(screenDc);

                    Win32.BITMAPINFOHEADER bmi = new Win32.BITMAPINFOHEADER
                    {
                        biSize = (uint)Marshal.SizeOf(typeof(Win32.BITMAPINFOHEADER)),
                        biWidth = size,
                        biHeight = -size, // top-down DIB
                        biPlanes = 1,
                        biBitCount = 32,
                        biCompression = 0
                    };

                    IntPtr bits;
                    _haloDib = Win32.CreateDIBSection(screenDc, ref bmi, 0, out bits, IntPtr.Zero, 0);
                    Win32.ReleaseDC(IntPtr.Zero, screenDc);

                    if (_haloDib != IntPtr.Zero && bits != IntPtr.Zero)
                    {
                        _haloOldObj = Win32.SelectObject(_haloMemDc, _haloDib);
                        BitmapData bd = bmp.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
                        try
                        {
                            int byteCount = size * size * 4;
                            byte[] raw = new byte[byteCount];
                            Marshal.Copy(bd.Scan0, raw, 0, byteCount);
                            Marshal.Copy(raw, 0, bits, byteCount);
                        }
                        finally
                        {
                            bmp.UnlockBits(bd);
                        }
                    }
                }
            }
        }

        private void FreeHaloDib()
        {
            if (_haloMemDc != IntPtr.Zero)
            {
                if (_haloOldObj != IntPtr.Zero)
                {
                    Win32.SelectObject(_haloMemDc, _haloOldObj);
                    _haloOldObj = IntPtr.Zero;
                }
                if (_haloDib != IntPtr.Zero)
                {
                    Win32.DeleteObject(_haloDib);
                    _haloDib = IntPtr.Zero;
                }
                Win32.DeleteDC(_haloMemDc);
                _haloMemDc = IntPtr.Zero;
            }
        }

        private static CursorBank BuildBank(int size, float unit, CursorSettings s, CursorTheme t, bool dark)
        {
            CursorBank bank = new CursorBank();
            Color ringFill = dark ? t.RingFillDark : t.RingFillLight;
            Color ringBorder = dark ? t.RingBorderDark : t.RingBorderLight;
            Color ringContrast = dark ? Color.FromArgb(140, 0, 0, 0) : Color.FromArgb(145, 255, 255, 255);
            Color textFill = dark ? t.TextBarDark : t.TextBarLight;
            Color textOutline = dark ? t.TextBarOutlineDark : t.TextBarOutlineLight;

            bank.NormalRing = RenderCursorHandle(size, delegate (Graphics g, float c)
            {
                DrawNormalCircle(g, c, 21f * unit, unit, s.FillStyle, t, dark);
            });

            bank.NormalRingPressed = RenderCursorHandle(size, delegate (Graphics g, float c)
            {
                DrawNormalCircle(g, c, 17.5f * unit, unit, s.FillStyle, t, dark);
            });

            bank.IBeam = RenderCursorHandle(size, delegate (Graphics g, float c)
            {
                DrawIBeam(g, c, unit, textFill, textOutline, 0);
            });

            bank.ScrollUp = RenderCursorHandle(size, delegate (Graphics g, float c)
            {
                DrawIBeam(g, c, unit, textFill, textOutline, 1);
            });

            bank.ScrollDown = RenderCursorHandle(size, delegate (Graphics g, float c)
            {
                DrawIBeam(g, c, unit, textFill, textOutline, -1);
            });

            float expSize = s.ExpandedCircleSize * unit;
            bank.Interactive = RenderCursorHandle(size, delegate (Graphics g, float c)
            {
                DrawExpanded(g, c, expSize, unit, t.ExpandedFill, t.ExpandedBorder, t.ExpandedText, s.ShowHoverLabel ? "OPEN" : "");
            });

            bank.InteractivePressed = RenderCursorHandle(size, delegate (Graphics g, float c)
            {
                DrawExpanded(g, c, expSize * 0.88f, unit, t.ExpandedFill, t.ExpandedBorder, t.ExpandedText, s.ShowHoverLabel ? "OPEN" : "");
            });

            bank.Drag = RenderCursorHandle(size, delegate (Graphics g, float c)
            {
                DrawExpanded(g, c, expSize, unit, t.ExpandedFill, t.ExpandedBorder, t.ExpandedText, s.ShowHoverLabel ? "LIFT" : "");
            });

            bank.Wait = RenderCursorHandle(size, delegate (Graphics g, float c)
            {
                DrawExpanded(g, c, Math.Max(34f * unit, expSize * 0.92f), unit, t.ExpandedFill, t.ExpandedBorder, t.ExpandedText, s.ShowHoverLabel ? "WAIT" : "");
            });

            bank.Denied = RenderCursorHandle(size, delegate (Graphics g, float c)
            {
                DrawExpanded(g, c, Math.Max(32f * unit, expSize * 0.86f), unit, t.ExpandedFill, t.ExpandedBorder, t.ExpandedText, s.ShowHoverLabel ? "NO" : "");
            });

            bank.Cross = RenderCursorHandle(size, delegate (Graphics g, float c)
            {
                DrawRing(g, c, 17f * unit, ringFill, ringBorder, ringContrast, 1.8f * unit);
                float dr = 2.0f * unit;
                using (SolidBrush db = new SolidBrush(ringBorder))
                {
                    g.FillEllipse(db, c - dr, c - dr, dr * 2f, dr * 2f);
                }
            });

            bank.ResizeH = RenderCursorHandle(size, delegate (Graphics g, float c)
            {
                DrawPill(g, c, 24f * unit, 6.5f * unit, ringBorder, ringContrast);
            });

            bank.ResizeV = RenderCursorHandle(size, delegate (Graphics g, float c)
            {
                DrawPill(g, c, 6.5f * unit, 24f * unit, ringBorder, ringContrast);
            });

            bank.ResizeNWSE = RenderCursorHandle(size, delegate (Graphics g, float c)
            {
                g.TranslateTransform(c, c);
                g.RotateTransform(45f);
                DrawPill(g, 0, 24f * unit, 6.5f * unit, ringBorder, ringContrast);
            });

            bank.ResizeNESW = RenderCursorHandle(size, delegate (Graphics g, float c)
            {
                g.TranslateTransform(c, c);
                g.RotateTransform(-45f);
                DrawPill(g, 0, 24f * unit, 6.5f * unit, ringBorder, ringContrast);
            });

            return bank;
        }

        private static void DrawNormalCircle(Graphics g, float c, float d, float unit, CursorFillStyle style, CursorTheme t, bool dark)
        {
            if (style == CursorFillStyle.Ring)
            {
                Color rf = dark ? t.RingFillDark : t.RingFillLight;
                Color rb = dark ? t.RingBorderDark : t.RingBorderLight;
                Color rc = dark ? Color.FromArgb(140, 0, 0, 0) : Color.FromArgb(145, 255, 255, 255);
                DrawRing(g, c, d, rf, rb, rc, 2.1f * unit);
                return;
            }

            float r = d * 0.5f;
            float left = c - r;
            float top = c - r;

            // Subtle drop shadow
            using (SolidBrush sh = new SolidBrush(Color.FromArgb(style == CursorFillStyle.Filled ? 54 : 30, 0, 0, 0)))
            {
                g.FillEllipse(sh, left, top + 2.0f * unit, d, d);
            }

            if (style == CursorFillStyle.Filled)
            {
                // Sleek rich filled circle matching the theme swatch aesthetic
                Color coreInner = Color.FromArgb(242, t.SwatchPrimary);
                Color coreEdge = Color.FromArgb(236, t.ExpandedFill);
                Color rimCol = t.SwatchAccent;
                Color outerHairline = dark ? Color.FromArgb(130, 0, 0, 0) : Color.FromArgb(165, 255, 255, 255);

                using (GraphicsPath gp = new GraphicsPath())
                {
                    gp.AddEllipse(left, top, d, d);
                    using (PathGradientBrush pgb = new PathGradientBrush(gp))
                    {
                        pgb.CenterPoint = new PointF(c - r * 0.22f, c - r * 0.22f);
                        pgb.CenterColor = Color.FromArgb(242,
                            Math.Min(255, t.SwatchPrimary.R + 28),
                            Math.Min(255, t.SwatchPrimary.G + 28),
                            Math.Min(255, t.SwatchPrimary.B + 32));
                        pgb.SurroundColors = new Color[] { coreEdge };
                        g.FillPath(pgb, gp);
                    }
                }

                using (Pen outerPen = new Pen(outerHairline, 2.6f * unit))
                using (Pen rimPen = new Pen(rimCol, 1.85f * unit))
                {
                    g.DrawEllipse(outerPen, left, top, d, d);
                    g.DrawEllipse(rimPen, left, top, d, d);
                }

                // Crisp luminous center dot for pixel-exact aiming
                float dotR = 2.0f * unit;
                using (SolidBrush dotBrush = new SolidBrush(Color.FromArgb(245, rimCol)))
                {
                    g.FillEllipse(dotBrush, c - dotR, c - dotR, dotR * 2f, dotR * 2f);
                }
            }
            else
            {
                // SoftGlass translucent fill
                Color glassCore = Color.FromArgb(136, t.SwatchPrimary);
                Color rimCol = dark ? t.RingBorderDark : t.SwatchAccent;
                Color outerHairline = dark ? Color.FromArgb(110, 0, 0, 0) : Color.FromArgb(145, 255, 255, 255);

                using (SolidBrush fb = new SolidBrush(glassCore))
                using (Pen outerPen = new Pen(outerHairline, 2.4f * unit))
                using (Pen rimPen = new Pen(rimCol, 1.8f * unit))
                {
                    g.FillEllipse(fb, left, top, d, d);
                    g.DrawEllipse(outerPen, left, top, d, d);
                    g.DrawEllipse(rimPen, left, top, d, d);
                }

                float dotR = 1.6f * unit;
                using (SolidBrush dotBrush = new SolidBrush(Color.FromArgb(230, rimCol)))
                {
                    g.FillEllipse(dotBrush, c - dotR, c - dotR, dotR * 2f, dotR * 2f);
                }
            }
        }

        private static void DrawRing(Graphics g, float c, float d, Color fill, Color border, Color outerHairline, float strokeW)
        {
            float r = d * 0.5f;
            using (SolidBrush fb = new SolidBrush(fill))
            using (Pen outerPen = new Pen(outerHairline, strokeW + 1.4f))
            using (Pen mainPen = new Pen(border, strokeW))
            {
                g.FillEllipse(fb, c - r, c - r, d, d);
                g.DrawEllipse(outerPen, c - r, c - r, d, d);
                g.DrawEllipse(mainPen, c - r, c - r, d, d);
            }
        }

        private static void DrawExpanded(Graphics g, float c, float d, float unit, Color fill, Color border, Color textCol, string label)
        {
            float r = d * 0.5f;
            float left = c - r;
            float top = c - r;

            using (SolidBrush sh = new SolidBrush(Color.FromArgb(58, 0, 0, 0)))
            {
                g.FillEllipse(sh, left, top + 3.0f * unit, d, d);
            }

            using (SolidBrush fb = new SolidBrush(fill))
            using (Pen bp = new Pen(border, 1.9f * unit))
            {
                g.FillEllipse(fb, left, top, d, d);
                g.DrawEllipse(bp, left, top, d, d);
            }

            if (!string.IsNullOrEmpty(label))
            {
                float fontSize = Math.Max(6.5f, (d * 0.19f));
                using (Font f = new Font(FontHelper.MonoFamily, fontSize, FontStyle.Bold, GraphicsUnit.Pixel))
                using (SolidBrush tb = new SolidBrush(textCol))
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    g.DrawString(label, f, tb, new RectangleF(left, top + 0.5f * unit, d, d), sf);
                }
            }
        }

        private static void DrawIBeam(Graphics g, float c, float unit, Color fill, Color outline, int scrollDir)
        {
            float stemW = 3.2f * unit;
            float stemH = 22.0f * unit;
            float capW = 12.5f * unit;
            float capH = 2.4f * unit;
            float left = c - stemW * 0.5f;
            float top = c - stemH * 0.5f;
            float capX = c - capW * 0.5f;
            float botCapY = top + stemH - capH;
            float pad = 1.2f * unit;

            // Pass 1: Contrast outline (zero internal seams)
            using (SolidBrush ob = new SolidBrush(outline))
            {
                FillRound(g, ob, left - pad, top - pad, stemW + pad * 2f, stemH + pad * 2f, stemW * 0.5f + pad);
                FillRound(g, ob, capX - pad, top - pad, capW + pad * 2f, capH + pad * 2f, capH * 0.5f + pad);
                FillRound(g, ob, capX - pad, botCapY - pad, capW + pad * 2f, capH + pad * 2f, capH * 0.5f + pad);
            }

            // Pass 2: Solid I-Beam core
            using (SolidBrush fb = new SolidBrush(fill))
            {
                FillRound(g, fb, left, top, stemW, stemH, stemW * 0.5f);
                FillRound(g, fb, capX, top, capW, capH, capH * 0.5f);
                FillRound(g, fb, capX, botCapY, capW, capH, capH * 0.5f);
            }

            // Optional Scroll Direction Arrow above or below I-Beam
            if (scrollDir != 0)
            {
                float arrowW = 10.0f * unit;
                float arrowH = 5.5f * unit;
                float gap = 3.8f * unit;
                PointF[] pts;
                if (scrollDir > 0)
                {
                    float baseY = top - gap;
                    pts = new PointF[]
                    {
                        new PointF(c, baseY - arrowH),
                        new PointF(c + arrowW * 0.5f, baseY),
                        new PointF(c - arrowW * 0.5f, baseY)
                    };
                }
                else
                {
                    float baseY = top + stemH + gap;
                    pts = new PointF[]
                    {
                        new PointF(c - arrowW * 0.5f, baseY),
                        new PointF(c + arrowW * 0.5f, baseY),
                        new PointF(c, baseY + arrowH)
                    };
                }

                using (Pen ap = new Pen(outline, 2.2f * unit))
                using (SolidBrush ab = new SolidBrush(fill))
                {
                    ap.LineJoin = LineJoin.Round;
                    g.DrawPolygon(ap, pts);
                    g.FillPolygon(ab, pts);
                }
            }
        }

        private static void DrawPill(Graphics g, float c, float w, float h, Color fill, Color outline)
        {
            float pad = 1.2f;
            using (SolidBrush ob = new SolidBrush(outline))
            using (SolidBrush fb = new SolidBrush(fill))
            {
                FillRound(g, ob, c - w * 0.5f - pad, c - h * 0.5f - pad, w + pad * 2f, h + pad * 2f, Math.Min(w, h) * 0.5f + pad);
                FillRound(g, fb, c - w * 0.5f, c - h * 0.5f, w, h, Math.Min(w, h) * 0.5f);
            }
        }

        private static void FillRound(Graphics g, Brush b, float x, float y, float w, float h, float r)
        {
            using (GraphicsPath p = new GraphicsPath())
            {
                float rad = Math.Max(0.4f, Math.Min(r, Math.Min(w, h) * 0.5f));
                float d = rad * 2f;
                p.AddArc(x, y, d, d, 180, 90);
                p.AddArc(x + w - d, y, d, d, 270, 90);
                p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
                p.AddArc(x, y + h - d, d, d, 90, 90);
                p.CloseFigure();
                g.FillPath(b, p);
            }
        }

        private static IntPtr RenderCursorHandle(int size, Action<Graphics, float> drawAction)
        {
            using (Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
            using (Bitmap mask = new Bitmap(size, size, PixelFormat.Format1bppIndexed))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    g.Clear(Color.Transparent);
                    drawAction(g, size * 0.5f);
                }

                IntPtr hColor = bmp.GetHbitmap(Color.FromArgb(0));
                IntPtr hMask = mask.GetHbitmap();
                try
                {
                    Win32.ICONINFO ii = new Win32.ICONINFO
                    {
                        fIcon = false,
                        xHotspot = size / 2,
                        yHotspot = size / 2,
                        hbmMask = hMask,
                        hbmColor = hColor
                    };
                    return Win32.CreateIconIndirect(ref ii);
                }
                finally
                {
                    Win32.DeleteObject(hColor);
                    Win32.DeleteObject(hMask);
                }
            }
        }

        private static int ClampByte(float v)
        {
            if (v <= 0f) return 0;
            if (v >= 255f) return 255;
            return (int)Math.Round(v);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            CleanupAll();
            base.OnFormClosing(e);
        }

        public void CleanupAll()
        {
            _running = false;
            RestoreSystemCursors();
            try { Win32.timeEndPeriod(1); } catch { }

            lock (_dibLock)
            {
                FreeHaloDib();
            }

            if (_lightBank != null) { _lightBank.Dispose(); _lightBank = null; }
            if (_darkBank != null) { _darkBank.Dispose(); _darkBank = null; }
        }
    }
}
