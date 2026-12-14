using System;
using System.Drawing;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Pixelex
{
    internal static class Program
    {
        private const string MutexName = "Pixelex_SingleInstance_Mutex";
        private const string ShowEventName = "Pixelex_ShowSettings_Event";

        private static CursorOverlayForm _overlay;
        private static SettingsForm _settingsForm;
        private static NotifyIcon _trayIcon;
        private static ToolStripMenuItem _toggleMenuItem;
        private static ToolStripMenuItem _themesMenuItem;
        private static CursorSettings _currentSettings;
        private static Form _uiAnchor;

        [STAThread]
        private static void Main(string[] args)
        {
            bool startMinimized = false;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (string.Equals(args[i], "--restore", StringComparison.OrdinalIgnoreCase))
                    {
                        Win32.SystemParametersInfo(Win32.SPI_SETCURSORS, 0, IntPtr.Zero, Win32.SPIF_SENDCHANGE);
                        return;
                    }
                    if (string.Equals(args[i], "--minimized", StringComparison.OrdinalIgnoreCase))
                    {
                        startMinimized = true;
                    }
                }
            }

            bool createdNew;
            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    try
                    {
                        using (EventWaitHandle ev = EventWaitHandle.OpenExisting(ShowEventName))
                        {
                            ev.Set();
                        }
                    }
                    catch { }
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                // Safety restoration handlers
                AppDomain.CurrentDomain.ProcessExit += delegate { SafeRestoreSystemCursors(); };
                SystemEvents.SessionEnding += delegate { SafeRestoreSystemCursors(); };
                Application.ThreadException += delegate { SafeRestoreSystemCursors(); };

                _currentSettings = SettingsStorage.Load();
                string exePath = Assembly.GetExecutingAssembly().Location;

                // Start dedicated overlay thread for uninterrupted 120fps motion
                ManualResetEvent overlayReady = new ManualResetEvent(false);
                Thread overlayThread = new Thread(delegate ()
                {
                    _overlay = new CursorOverlayForm(_currentSettings);
                    _overlay.Load += delegate { overlayReady.Set(); };
                    _overlay.EnabledToggledByHotkey += OnOverlayHotkeyToggled;
                    Application.Run(_overlay);
                });
                overlayThread.IsBackground = true;
                overlayThread.SetApartmentState(ApartmentState.STA);
                overlayThread.Priority = ThreadPriority.AboveNormal;
                overlayThread.Start();
                overlayReady.WaitOne(3000);

                // Main UI anchor & Settings window
                _uiAnchor = new Form
                {
                    ShowInTaskbar = false,
                    FormBorderStyle = FormBorderStyle.None,
                    Size = new Size(1, 1),
                    StartPosition = FormStartPosition.Manual,
                    Location = new Point(-32000, -32000)
                };
                IntPtr ensureHandle = _uiAnchor.Handle;

                _settingsForm = new SettingsForm(_currentSettings, exePath);
                _settingsForm.SettingsChanged += OnSettingsChanged;
                _settingsForm.RequestRestoreSystemCursor += delegate
                {
                    _currentSettings.Enabled = false;
                    SettingsStorage.Save(_currentSettings);
                    PushSettingsToOverlay();
                    UpdateTrayState();
                };
                _settingsForm.RequestExitApplication += ExitAppCleanly;

                BuildTrayIcon(exePath);

                // Listen for second instance launch signal
                EventWaitHandle showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
                Thread waitThread = new Thread(delegate ()
                {
                    while (true)
                    {
                        showEvent.WaitOne();
                        try
                        {
                            if (_uiAnchor != null && !_uiAnchor.IsDisposed)
                            {
                                _uiAnchor.BeginInvoke(new Action(ShowSettingsWindow));
                            }
                        }
                        catch { break; }
                    }
                });
                waitThread.IsBackground = true;
                waitThread.Start();

                if (!startMinimized)
                {
                    ShowSettingsWindow();
                }

                Application.Run();
                showEvent.Close();
            }
        }

        private static void BuildTrayIcon(string exePath)
        {
            _trayIcon = new NotifyIcon();
            try { _trayIcon.Icon = Icon.ExtractAssociatedIcon(exePath); }
            catch { _trayIcon.Icon = SystemIcons.Application; }
            _trayIcon.Text = "Pixelex";
            _trayIcon.Visible = true;
            _trayIcon.DoubleClick += delegate { ShowSettingsWindow(); };

            ContextMenuStrip menu = new ContextMenuStrip();

            ToolStripMenuItem openItem = new ToolStripMenuItem("Open Pixelex Studio");
            openItem.Font = new Font(menu.Font, FontStyle.Bold);
            openItem.Click += delegate { ShowSettingsWindow(); };
            menu.Items.Add(openItem);

            _toggleMenuItem = new ToolStripMenuItem("Pause Custom Cursor (Ctrl+Alt+M)");
            _toggleMenuItem.Click += delegate
            {
                _currentSettings.Enabled = !_currentSettings.Enabled;
                SettingsStorage.Save(_currentSettings);
                PushSettingsToOverlay();
                if (_settingsForm != null && !_settingsForm.IsDisposed)
                {
                    _settingsForm.SyncEnabledFromExternal(_currentSettings.Enabled);
                }
                UpdateTrayState();
            };
            menu.Items.Add(_toggleMenuItem);

            _themesMenuItem = new ToolStripMenuItem("Themes");
            for (int i = 0; i < ThemeCatalog.All.Count; i++)
            {
                CursorTheme t = ThemeCatalog.All[i];
                ToolStripMenuItem ti = new ToolStripMenuItem(t.Name);
                ti.Tag = t.Id;
                ti.Click += delegate (object sender, EventArgs e)
                {
                    ToolStripMenuItem clicked = (ToolStripMenuItem)sender;
                    _currentSettings.ThemeId = (string)clicked.Tag;
                    SettingsStorage.Save(_currentSettings);
                    PushSettingsToOverlay();
                    if (_settingsForm != null && !_settingsForm.IsDisposed)
                    {
                        _settingsForm.SyncThemeFromExternal(_currentSettings.ThemeId);
                    }
                    UpdateTrayState();
                };
                _themesMenuItem.DropDownItems.Add(ti);
            }
            menu.Items.Add(_themesMenuItem);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem restoreItem = new ToolStripMenuItem("Restore Windows Cursor");
            restoreItem.Click += delegate
            {
                _currentSettings.Enabled = false;
                SettingsStorage.Save(_currentSettings);
                PushSettingsToOverlay();
                if (_settingsForm != null && !_settingsForm.IsDisposed)
                {
                    _settingsForm.SyncEnabledFromExternal(false);
                }
                UpdateTrayState();
            };
            menu.Items.Add(restoreItem);

            ToolStripMenuItem exitItem = new ToolStripMenuItem("Exit");
            exitItem.Click += delegate { ExitAppCleanly(); };
            menu.Items.Add(exitItem);

            _trayIcon.ContextMenuStrip = menu;
            UpdateTrayState();
        }

        private static void ShowSettingsWindow()
        {
            if (_settingsForm == null || _settingsForm.IsDisposed) return;
            if (!_settingsForm.Visible) _settingsForm.Show();
            if (_settingsForm.WindowState == FormWindowState.Minimized)
            {
                _settingsForm.WindowState = FormWindowState.Normal;
            }
            _settingsForm.Activate();
            _settingsForm.BringToFront();
        }

        private static void OnSettingsChanged(CursorSettings updated)
        {
            _currentSettings = updated.Clone();
            PushSettingsToOverlay();
            UpdateTrayState();
        }

        private static void PushSettingsToOverlay()
        {
            if (_overlay != null && !_overlay.IsDisposed)
            {
                try
                {
                    _overlay.BeginInvoke(new Action<CursorSettings>(_overlay.UpdateSettings), _currentSettings.Clone());
                }
                catch { }
            }
        }

        private static void OnOverlayHotkeyToggled(bool nowEnabled)
        {
            if (_uiAnchor != null && !_uiAnchor.IsDisposed)
            {
                _uiAnchor.BeginInvoke(new Action(delegate ()
                {
                    _currentSettings.Enabled = nowEnabled;
                    SettingsStorage.Save(_currentSettings);
                    if (_settingsForm != null && !_settingsForm.IsDisposed)
                    {
                        _settingsForm.SyncEnabledFromExternal(nowEnabled);
                    }
                    UpdateTrayState();
                }));
            }
        }

        private static void UpdateTrayState()
        {
            if (_toggleMenuItem != null)
            {
                _toggleMenuItem.Text = _currentSettings.Enabled
                    ? "Pause Custom Cursor (Ctrl+Alt+M)"
                    : "Resume Custom Cursor (Ctrl+Alt+M)";
            }
            if (_trayIcon != null)
            {
                _trayIcon.Text = _currentSettings.Enabled
                    ? "Pixelex (Active)"
                    : "Pixelex (Paused)";
            }
            if (_themesMenuItem != null)
            {
                for (int i = 0; i < _themesMenuItem.DropDownItems.Count; i++)
                {
                    ToolStripMenuItem ti = _themesMenuItem.DropDownItems[i] as ToolStripMenuItem;
                    if (ti != null)
                    {
                        ti.Checked = string.Equals((string)ti.Tag, _currentSettings.ThemeId, StringComparison.OrdinalIgnoreCase);
                    }
                }
            }
        }

        private static void ExitAppCleanly()
        {
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
            if (_overlay != null && !_overlay.IsDisposed)
            {
                try
                {
                    _overlay.Invoke(new Action(delegate ()
                    {
                        _overlay.CleanupAll();
                        _overlay.Close();
                    }));
                }
                catch { }
            }
            SafeRestoreSystemCursors();
            Application.Exit();
        }

        private static void SafeRestoreSystemCursors()
        {
            try
            {
                Win32.SystemParametersInfo(Win32.SPI_SETCURSORS, 0, IntPtr.Zero, Win32.SPIF_SENDCHANGE);
            }
            catch { }
        }
    }
}
