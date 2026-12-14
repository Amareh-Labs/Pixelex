using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PixelexInstaller
{
    internal static class Native
    {
        public const uint SPI_SETCURSORS = 0x0057;
        public const uint SPIF_SENDCHANGE = 0x0002;
        public const int CS_DROPSHADOW = 0x00020000;

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SystemParametersInfo(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);
    }

    internal static class InstallerFonts
    {
        private static string _display;
        private static string _body;
        private static string _mono;

        public static string Display { get { if (_display == null) Init(); return _display; } }
        public static string Body { get { if (_body == null) Init(); return _body; } }
        public static string Mono { get { if (_mono == null) Init(); return _mono; } }

        private static void Init()
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using (var fc = new InstalledFontCollection())
                {
                    for (int i = 0; i < fc.Families.Length; i++) set.Add(fc.Families[i].Name);
                }
            }
            catch { }
            _display = Pick(set, new string[] { "Segoe UI Variable Display", "Bahnschrift", "Segoe UI" });
            _body = Pick(set, new string[] { "Segoe UI Variable Text", "Segoe UI", "Calibri" });
            _mono = Pick(set, new string[] { "Cascadia Mono", "Cascadia Code", "Consolas" });
        }

        private static string Pick(HashSet<string> set, string[] list)
        {
            for (int i = 0; i < list.Length; i++) if (set.Contains(list[i])) return list[i];
            return "Segoe UI";
        }
    }

    internal static class InstallerConfig
    {
        public const string AppName = "Pixelex";
        public const string AppVersion = "1.0.0";
        public const string Publisher = "Amareh Labs";
        public const string ExeName = "Pixelex.exe";
        public const string UninstallKeyName = "Pixelex";
        public const string RunValueName = "Pixelex";
        public const string PayloadResourceName = "Pixelex.Payload.exe";
    }

    internal sealed class SetupToggle : Control
    {
        private bool _checked = true;
        private bool _hovered = false;

        public bool Checked { get { return _checked; } set { _checked = value; Invalidate(); } }

        public SetupToggle(string text, bool isChecked)
        {
            Text = text;
            _checked = isChecked;
            Size = new Size(460, 26);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnMouseEnter(EventArgs e) { _hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hovered = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnClick(EventArgs e) { _checked = !_checked; Invalidate(); base.OnClick(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color acc = Color.FromArgb(249, 216, 36);
            Color track = _checked ? acc : (_hovered ? Color.FromArgb(58, 60, 76) : Color.FromArgb(44, 46, 58));

            using (GraphicsPath p = RoundPath(new RectangleF(0, 4, 34, 18), 9f))
            using (SolidBrush b = new SolidBrush(track))
            {
                g.FillPath(b, p);
            }

            float kx = _checked ? 19f : 3f;
            using (SolidBrush kb = new SolidBrush(_checked ? Color.FromArgb(14, 14, 18) : Color.FromArgb(225, 228, 238)))
            {
                g.FillEllipse(kb, kx, 7f, 12f, 12f);
            }

            using (Font f = new Font(InstallerFonts.Body, 9.0f))
            using (SolidBrush tb = new SolidBrush(_hovered ? Color.White : Color.FromArgb(220, 224, 236)))
            using (StringFormat sf = new StringFormat { LineAlignment = StringAlignment.Center })
            {
                g.DrawString(Text, f, tb, new RectangleF(44, 0, Width - 44, Height), sf);
            }
        }

        private static GraphicsPath RoundPath(RectangleF bounds, float r)
        {
            GraphicsPath p = new GraphicsPath();
            float d = r * 2f;
            p.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            p.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            p.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            p.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    internal sealed class SetupBtn : Control
    {
        private bool _hovered = false;
        public Color FillColor { get; set; }
        public Color TextColor { get; set; }
        public Color BorderColor { get; set; }
        public float Radius { get; set; }

        public SetupBtn(string text)
        {
            Text = text;
            Radius = 9f;
            FillColor = Color.FromArgb(30, 32, 42);
            TextColor = Color.White;
            BorderColor = Color.FromArgb(50, 52, 66);
            Cursor = Cursors.Hand;
            Font = new Font(InstallerFonts.Display, 9.2f, FontStyle.Bold);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnMouseEnter(EventArgs e) { _hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hovered = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            Color bg = _hovered ? ControlPaint.Light(FillColor, 0.08f) : FillColor;
            float d = Radius * 2f;
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddArc(0.5f, 0.5f, d, d, 180, 90);
                p.AddArc(Width - d - 1.5f, 0.5f, d, d, 270, 90);
                p.AddArc(Width - d - 1.5f, Height - d - 1.5f, d, d, 0, 90);
                p.AddArc(0.5f, Height - d - 1.5f, d, d, 90, 90);
                p.CloseFigure();
                using (SolidBrush b = new SolidBrush(bg))
                using (Pen pen = new Pen(BorderColor, 1f))
                using (SolidBrush tb = new SolidBrush(TextColor))
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    g.FillPath(b, p);
                    g.DrawPath(pen, p);
                    g.DrawString(Text, Font, tb, new RectangleF(0, 0, Width, Height), sf);
                }
            }
        }
    }

    internal sealed class SetupForm : Form
    {
        private TextBox _txtPath;
        private SetupToggle _chkDesktop;
        private SetupToggle _chkStartMenu;
        private SetupToggle _chkStartup;
        private SetupToggle _chkLaunch;
        private SetupBtn _btnInstall;
        private SetupBtn _btnCancel;
        private Label _lblStatus;
        private Panel _progressTrack;
        private int _progressPct = 0;
        private bool _installed = false;
        private string _installedExePath = "";
        private bool _dragging = false;
        private Point _dragStart;

        public SetupForm()
        {
            Text = "Pixelex Setup";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.None;
            ClientSize = new Size(540, 444);
            BackColor = Color.FromArgb(11, 11, 15);
            ForeColor = Color.FromArgb(242, 244, 248);
            Font = new Font(InstallerFonts.Body, 9.0f);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);

            try { Icon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location); }
            catch { }

            BuildUi();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= Native.CS_DROPSHADOW;
                return cp;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen p = new Pen(Color.FromArgb(40, 42, 54), 1f))
            {
                e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
            }
        }

        private void BuildUi()
        {
            Panel banner = new Panel
            {
                Location = new Point(1, 1),
                Size = new Size(Width - 2, 84),
                BackColor = Color.FromArgb(16, 17, 22)
            };
            banner.MouseDown += delegate (object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _dragging = true; _dragStart = e.Location; } };
            banner.MouseMove += delegate (object s, MouseEventArgs e) { if (_dragging) Location = new Point(Location.X + e.X - _dragStart.X, Location.Y + e.Y - _dragStart.Y); };
            banner.MouseUp += delegate { _dragging = false; };
            banner.Paint += delegate (object s, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(13, 13, 16)))
                using (Pen ring = new Pen(Color.FromArgb(249, 216, 36), 2.5f))
                using (SolidBrush dot = new SolidBrush(Color.FromArgb(249, 216, 36)))
                {
                    g.FillEllipse(bg, 22, 24, 34, 34);
                    g.DrawEllipse(ring, 22, 24, 34, 34);
                    g.FillEllipse(dot, 36, 38, 6, 6);
                }
                using (Pen line = new Pen(Color.FromArgb(34, 36, 46)))
                {
                    g.DrawLine(line, 0, banner.Height - 1, banner.Width, banner.Height - 1);
                }
            };

            Label lblTitle = new Label
            {
                Text = "PIXELEX",
                Font = new Font(InstallerFonts.Display, 14f, FontStyle.Bold),
                ForeColor = Color.FromArgb(250, 250, 252),
                Location = new Point(68, 20),
                AutoSize = true
            };
            Label lblSub = new Label
            {
                Text = "Windows Setup Wizard  |  v" + InstallerConfig.AppVersion + "  |  14 Curated Themes",
                Font = new Font(InstallerFonts.Mono, 8.0f),
                ForeColor = Color.FromArgb(152, 158, 176),
                Location = new Point(69, 47),
                AutoSize = true
            };
            SetupBtn btnX = new SetupBtn("×")
            {
                Location = new Point(Width - 44, 18),
                Size = new Size(28, 28),
                Radius = 14f,
                FillColor = Color.FromArgb(38, 24, 28),
                TextColor = Color.FromArgb(255, 160, 170),
                BorderColor = Color.FromArgb(68, 38, 44)
            };
            btnX.Click += delegate { Close(); };

            banner.Controls.Add(lblTitle);
            banner.Controls.Add(lblSub);
            banner.Controls.Add(btnX);
            Controls.Add(banner);

            Label lblDir = new Label
            {
                Text = "INSTALLATION FOLDER",
                Font = new Font(InstallerFonts.Mono, 8.0f, FontStyle.Bold),
                Location = new Point(26, 104),
                AutoSize = true,
                ForeColor = Color.FromArgb(152, 158, 176)
            };
            Controls.Add(lblDir);

            string defaultDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs", "Pixelex");

            _txtPath = new TextBox
            {
                Text = defaultDir,
                Location = new Point(26, 128),
                Size = new Size(392, 26),
                Font = new Font(InstallerFonts.Body, 9.2f),
                BackColor = Color.FromArgb(22, 24, 32),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            Controls.Add(_txtPath);

            SetupBtn btnBrowse = new SetupBtn("Browse...")
            {
                Location = new Point(426, 127),
                Size = new Size(88, 27),
                FillColor = Color.FromArgb(28, 30, 38),
                BorderColor = Color.FromArgb(50, 52, 66)
            };
            btnBrowse.Click += delegate
            {
                using (FolderBrowserDialog fbd = new FolderBrowserDialog())
                {
                    fbd.SelectedPath = _txtPath.Text;
                    if (fbd.ShowDialog() == DialogResult.OK)
                    {
                        _txtPath.Text = Path.Combine(fbd.SelectedPath, "Pixelex");
                    }
                }
            };
            Controls.Add(btnBrowse);

            _chkDesktop = new SetupToggle("Create Desktop shortcut", true) { Location = new Point(26, 176) };
            _chkStartMenu = new SetupToggle("Create Start Menu shortcut", true) { Location = new Point(26, 208) };
            _chkStartup = new SetupToggle("Launch automatically when Windows starts", true) { Location = new Point(26, 240) };
            _chkLaunch = new SetupToggle("Open Pixelex after installation", true) { Location = new Point(26, 272) };

            Controls.Add(_chkDesktop);
            Controls.Add(_chkStartMenu);
            Controls.Add(_chkStartup);
            Controls.Add(_chkLaunch);

            _lblStatus = new Label
            {
                Text = "Ready to install. Includes clean Uninstaller in Windows Apps.",
                Font = new Font(InstallerFonts.Body, 8.8f),
                Location = new Point(26, 320),
                Size = new Size(488, 20),
                ForeColor = Color.FromArgb(165, 170, 188)
            };
            Controls.Add(_lblStatus);

            _progressTrack = new Panel
            {
                Location = new Point(26, 348),
                Size = new Size(488, 8),
                BackColor = Color.FromArgb(11, 11, 15)
            };
            _progressTrack.Paint += delegate (object s, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(34, 36, 46)))
                {
                    e.Graphics.FillRectangle(bg, 0, 0, _progressTrack.Width, _progressTrack.Height);
                }
                if (_progressPct > 0)
                {
                    int w = (int)Math.Round(_progressTrack.Width * (_progressPct / 100.0));
                    using (SolidBrush fg = new SolidBrush(Color.FromArgb(249, 216, 36)))
                    {
                        e.Graphics.FillRectangle(fg, 0, 0, w, _progressTrack.Height);
                    }
                }
            };
            Controls.Add(_progressTrack);

            _btnCancel = new SetupBtn("Cancel")
            {
                Location = new Point(284, 384),
                Size = new Size(106, 36),
                FillColor = Color.FromArgb(28, 30, 38),
                TextColor = Color.FromArgb(215, 218, 230),
                BorderColor = Color.FromArgb(46, 48, 60)
            };
            _btnCancel.Click += delegate { Close(); };

            _btnInstall = new SetupBtn("Install Now")
            {
                Location = new Point(400, 384),
                Size = new Size(114, 36),
                FillColor = Color.FromArgb(249, 216, 36),
                TextColor = Color.FromArgb(13, 13, 13),
                BorderColor = Color.FromArgb(249, 216, 36)
            };
            _btnInstall.Click += OnInstallOrFinishClick;

            Controls.Add(_btnCancel);
            Controls.Add(_btnInstall);
        }

        private void SetProgress(int pct)
        {
            _progressPct = pct;
            _progressTrack.Invalidate();
            Application.DoEvents();
        }

        private void OnInstallOrFinishClick(object sender, EventArgs e)
        {
            if (_installed)
            {
                if (_chkLaunch.Checked && File.Exists(_installedExePath))
                {
                    try { Process.Start(_installedExePath); } catch { }
                }
                Close();
                return;
            }

            string targetDir = _txtPath.Text.Trim();
            if (string.IsNullOrEmpty(targetDir))
            {
                MessageBox.Show("Please select a valid installation folder.", "Setup", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _btnInstall.Enabled = false;
            _btnCancel.Enabled = false;

            try
            {
                RunInstall(targetDir);
                _installed = true;
                SetProgress(100);
                _lblStatus.Text = "Installation completed successfully!";
                _lblStatus.ForeColor = Color.FromArgb(110, 240, 160);
                _btnInstall.Text = "Finish";
                _btnInstall.Enabled = true;
                _btnCancel.Visible = false;
            }
            catch (Exception ex)
            {
                _lblStatus.Text = "Installation failed: " + ex.Message;
                _lblStatus.ForeColor = Color.FromArgb(255, 110, 120);
                _btnInstall.Enabled = true;
                _btnCancel.Enabled = true;
            }
        }

        private void RunInstall(string targetDir)
        {
            _lblStatus.Text = "Closing any running instance...";
            SetProgress(20);
            StopRunningInstances();

            _lblStatus.Text = "Extracting application files...";
            SetProgress(50);

            if (!Directory.Exists(targetDir)) Directory.CreateDirectory(targetDir);
            string exeDest = Path.Combine(targetDir, InstallerConfig.ExeName);
            string uninstDest = Path.Combine(targetDir, "Uninstall.exe");

            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream resStream = asm.GetManifestResourceStream(InstallerConfig.PayloadResourceName))
            {
                if (resStream == null) throw new InvalidOperationException("Embedded payload missing.");
                using (FileStream fs = new FileStream(exeDest, FileMode.Create, FileAccess.Write))
                {
                    resStream.CopyTo(fs);
                }
            }

            string selfPath = asm.Location;
            if (!string.Equals(selfPath, uninstDest, StringComparison.OrdinalIgnoreCase))
            {
                File.Copy(selfPath, uninstDest, true);
            }

            _installedExePath = exeDest;

            _lblStatus.Text = "Creating shortcuts & Windows registration...";
            SetProgress(80);

            if (_chkDesktop.Checked)
            {
                string desktopLnk = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    InstallerConfig.AppName + ".lnk");
                CreateShortcut(desktopLnk, exeDest, targetDir, "Pixelex — Morphing Editorial Cursor");
            }

            if (_chkStartMenu.Checked)
            {
                string startFolder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                    InstallerConfig.AppName);
                if (!Directory.Exists(startFolder)) Directory.CreateDirectory(startFolder);
                CreateShortcut(Path.Combine(startFolder, InstallerConfig.AppName + ".lnk"), exeDest, targetDir, "Pixelex — Morphing Editorial Cursor");
                CreateShortcut(Path.Combine(startFolder, "Uninstall " + InstallerConfig.AppName + ".lnk"), uninstDest, targetDir, "Uninstall Pixelex", "--uninstall");
            }

            if (_chkStartup.Checked)
            {
                using (RegistryKey runKey = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                {
                    if (runKey != null) runKey.SetValue(InstallerConfig.RunValueName, "\"" + exeDest + "\" --minimized");
                }
            }

            string uninstReg = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + InstallerConfig.UninstallKeyName;
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(uninstReg))
            {
                if (key != null)
                {
                    key.SetValue("DisplayName", InstallerConfig.AppName);
                    key.SetValue("DisplayVersion", InstallerConfig.AppVersion);
                    key.SetValue("Publisher", InstallerConfig.Publisher);
                    key.SetValue("DisplayIcon", exeDest);
                    key.SetValue("InstallLocation", targetDir);
                    key.SetValue("UninstallString", "\"" + uninstDest + "\" --uninstall");
                    key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    key.SetValue("EstimatedSize", 256, RegistryValueKind.DWord);
                }
            }
        }

        public static void StopRunningInstances()
        {
            KillList(Process.GetProcessesByName("Pixelex"));
            KillList(Process.GetProcessesByName("Pixelex_Portable_Windows"));
            KillList(Process.GetProcessesByName("AmarehCursor"));
            KillList(Process.GetProcessesByName("AmarehCursor-Portable"));
            Native.SystemParametersInfo(Native.SPI_SETCURSORS, 0, IntPtr.Zero, Native.SPIF_SENDCHANGE);
        }

        private static void KillList(Process[] list)
        {
            if (list == null) return;
            for (int i = 0; i < list.Length; i++)
            {
                try
                {
                    list[i].Kill();
                    list[i].WaitForExit(1500);
                }
                catch { }
            }
        }

        private static void CreateShortcut(string lnkPath, string targetPath, string workDir, string desc, string args = "")
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return;
            object shell = Activator.CreateInstance(shellType);
            try
            {
                object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
                Type scType = shortcut.GetType();
                scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetPath });
                scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workDir });
                scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { desc });
                scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { targetPath + ",0" });
                if (!string.IsNullOrEmpty(args))
                {
                    scType.InvokeMember("Arguments", BindingFlags.SetProperty, null, shortcut, new object[] { args });
                }
                scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
            }
            finally
            {
                if (Marshal.IsComObject(shell)) Marshal.ReleaseComObject(shell);
            }
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool uninstallMode = false;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (string.Equals(args[i], "--uninstall", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(args[i], "/uninstall", StringComparison.OrdinalIgnoreCase))
                    {
                        uninstallMode = true;
                    }
                }
            }

            if (uninstallMode)
            {
                RunUninstaller();
                return;
            }

            Application.Run(new SetupForm());
        }

        private static void RunUninstaller()
        {
            DialogResult res = MessageBox.Show(
                "Are you sure you want to uninstall Pixelex and restore the default Windows cursor?",
                "Uninstall Pixelex",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (res != DialogResult.Yes) return;

            SetupForm.StopRunningInstances();

            try
            {
                using (RegistryKey runKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (runKey != null) runKey.DeleteValue(InstallerConfig.RunValueName, false);
                }
            }
            catch { }

            string installDir = AppDomain.CurrentDomain.BaseDirectory;
            try
            {
                string uninstReg = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + InstallerConfig.UninstallKeyName;
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(uninstReg, false))
                {
                    if (key != null)
                    {
                        object loc = key.GetValue("InstallLocation");
                        if (loc != null && !string.IsNullOrEmpty(loc.ToString()))
                        {
                            installDir = loc.ToString();
                        }
                    }
                }
                Registry.CurrentUser.DeleteSubKeyTree(uninstReg, false);
            }
            catch { }

            try
            {
                string desktopLnk = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    InstallerConfig.AppName + ".lnk");
                if (File.Exists(desktopLnk)) File.Delete(desktopLnk);

                string startFolder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                    InstallerConfig.AppName);
                if (Directory.Exists(startFolder)) Directory.Delete(startFolder, true);
            }
            catch { }

            try
            {
                string exeFile = Path.Combine(installDir, InstallerConfig.ExeName);
                if (File.Exists(exeFile)) File.Delete(exeFile);
            }
            catch { }

            try
            {
                string selfExe = Assembly.GetExecutingAssembly().Location;
                string cmd = string.Format("/c ping 127.0.0.1 -n 2 > nul & del /f /q \"{0}\" & rmdir \"{1}\"",
                    selfExe, installDir.TrimEnd('\\'));
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", cmd)
                {
                    WindowStyle = ProcessWindowStyle.Hidden,
                    CreateNoWindow = true
                };
                Process.Start(psi);
            }
            catch { }

            MessageBox.Show("Pixelex has been uninstalled cleanly.", "Uninstall Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
