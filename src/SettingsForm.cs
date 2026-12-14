using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Pixelex
{
    internal static class DrawUtils
    {
        public static GraphicsPath RoundedRect(RectangleF bounds, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float r = Math.Max(0.5f, Math.Min(radius, Math.Min(bounds.Width, bounds.Height) * 0.5f));
            float d = r * 2f;
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    internal sealed class ModernSlider : Control
    {
        private int _min = 0;
        private int _max = 100;
        private int _val = 50;
        private bool _dragging = false;
        private bool _hovered = false;
        private Color _accent = Color.FromArgb(249, 216, 36);

        public int Minimum { get { return _min; } set { _min = value; Invalidate(); } }
        public int Maximum { get { return _max; } set { _max = value; Invalidate(); } }
        public int Value
        {
            get { return _val; }
            set
            {
                int clamped = Math.Max(_min, Math.Min(_max, value));
                if (_val != clamped) { _val = clamped; Invalidate(); }
            }
        }
        public Color AccentColor { get { return _accent; } set { _accent = value; Invalidate(); } }

        public event EventHandler ValueChanged;

        public ModernSlider()
        {
            Size = new Size(190, 24);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnMouseEnter(EventArgs e) { _hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hovered = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _dragging = true;
                UpdateFromX(e.X);
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_dragging) UpdateFromX(e.X);
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _dragging = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        private void UpdateFromX(int x)
        {
            float pad = 9f;
            float usable = Math.Max(1f, Width - pad * 2f);
            float t = Math.Max(0f, Math.Min(1f, (x - pad) / usable));
            int next = _min + (int)Math.Round(t * (_max - _min));
            if (next != _val)
            {
                _val = next;
                Invalidate();
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float pad = 9f;
            float trackH = 5f;
            float cy = Height * 0.5f;
            float trackW = Math.Max(4f, Width - pad * 2f);
            float t = (_max > _min) ? (float)(_val - _min) / (_max - _min) : 0f;
            float thumbX = pad + t * trackW;

            using (GraphicsPath bgPath = DrawUtils.RoundedRect(new RectangleF(pad, cy - trackH * 0.5f, trackW, trackH), trackH * 0.5f))
            using (SolidBrush bgBrush = new SolidBrush(Color.FromArgb(40, 42, 54)))
            {
                g.FillPath(bgBrush, bgPath);
            }

            float fillW = Math.Max(trackH, thumbX - pad);
            using (GraphicsPath fillPath = DrawUtils.RoundedRect(new RectangleF(pad, cy - trackH * 0.5f, fillW, trackH), trackH * 0.5f))
            using (SolidBrush fillBrush = new SolidBrush(_accent))
            {
                g.FillPath(fillBrush, fillPath);
            }

            float r = (_dragging || _hovered) ? 7.5f : 6.5f;
            if (_dragging || _hovered)
            {
                using (SolidBrush glow = new SolidBrush(Color.FromArgb(55, _accent)))
                {
                    g.FillEllipse(glow, thumbX - r - 3.5f, cy - r - 3.5f, (r + 3.5f) * 2f, (r + 3.5f) * 2f);
                }
            }
            using (SolidBrush thumbBrush = new SolidBrush(Color.FromArgb(248, 248, 252)))
            using (Pen thumbBorder = new Pen(_accent, 2.0f))
            {
                g.FillEllipse(thumbBrush, thumbX - r, cy - r, r * 2f, r * 2f);
                g.DrawEllipse(thumbBorder, thumbX - r, cy - r, r * 2f, r * 2f);
            }
        }
    }

    internal sealed class ModernToggleRow : Control
    {
        private bool _checked;
        private bool _hovered;
        private string _label;
        private Color _accent = Color.FromArgb(249, 216, 36);

        public bool Checked
        {
            get { return _checked; }
            set { if (_checked != value) { _checked = value; Invalidate(); } }
        }
        public string LabelText { get { return _label; } set { _label = value; Invalidate(); } }
        public Color AccentColor { get { return _accent; } set { _accent = value; Invalidate(); } }

        public event EventHandler CheckedChanged;

        public ModernToggleRow(string text)
        {
            _label = text;
            Size = new Size(192, 26);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnMouseEnter(EventArgs e) { _hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hovered = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnClick(EventArgs e)
        {
            _checked = !_checked;
            Invalidate();
            if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            float swW = 34f;
            float swH = 18f;
            float swX = 0f;
            float swY = (Height - swH) * 0.5f;

            Color trackCol = _checked ? _accent : (_hovered ? Color.FromArgb(56, 58, 74) : Color.FromArgb(44, 46, 58));
            using (GraphicsPath trackPath = DrawUtils.RoundedRect(new RectangleF(swX, swY, swW, swH), swH * 0.5f))
            using (SolidBrush tb = new SolidBrush(trackCol))
            {
                g.FillPath(tb, trackPath);
            }

            float knobD = 12f;
            float knobX = _checked ? (swX + swW - knobD - 3f) : (swX + 3f);
            float knobY = swY + (swH - knobD) * 0.5f;
            Color knobCol = _checked ? Color.FromArgb(14, 14, 18) : Color.FromArgb(220, 224, 236);
            using (SolidBrush kb = new SolidBrush(knobCol))
            {
                g.FillEllipse(kb, knobX, knobY, knobD, knobD);
            }

            using (Font f = new Font(FontHelper.BodyFamily, 8.8f, FontStyle.Regular))
            using (SolidBrush textB = new SolidBrush(_hovered ? Color.White : Color.FromArgb(214, 218, 230)))
            using (StringFormat sf = new StringFormat { LineAlignment = StringAlignment.Center })
            {
                g.DrawString(_label, f, textB, new RectangleF(swW + 9f, 0f, Width - swW - 9f, Height), sf);
            }
        }
    }

    internal sealed class ModernSegment : Control
    {
        private readonly string[] _items;
        private int _selectedIndex = 0;
        private int _hoverIndex = -1;
        private Color _accent = Color.FromArgb(249, 216, 36);

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set { if (value >= 0 && value < _items.Length && _selectedIndex != value) { _selectedIndex = value; Invalidate(); } }
        }
        public Color AccentColor { get { return _accent; } set { _accent = value; Invalidate(); } }

        public event EventHandler SelectedIndexChanged;

        public ModernSegment(string[] items)
        {
            _items = items;
            Size = new Size(246, 30);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int segW = Width / _items.Length;
            int idx = Math.Max(0, Math.Min(_items.Length - 1, e.X / Math.Max(1, segW)));
            if (idx != _hoverIndex) { _hoverIndex = idx; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e) { _hoverIndex = -1; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            int segW = Width / _items.Length;
            int idx = Math.Max(0, Math.Min(_items.Length - 1, e.X / Math.Max(1, segW)));
            if (idx != _selectedIndex)
            {
                _selectedIndex = idx;
                Invalidate();
                if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
            }
            base.OnMouseDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            using (GraphicsPath outer = DrawUtils.RoundedRect(new RectangleF(0, 0, Width - 1, Height - 1), 8f))
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(28, 30, 38)))
            using (Pen border = new Pen(Color.FromArgb(46, 48, 62), 1f))
            {
                g.FillPath(bg, outer);
                g.DrawPath(border, outer);
            }

            float segW = (Width - 4f) / _items.Length;
            using (Font f = new Font(FontHelper.BodyFamily, 8.5f, FontStyle.Bold))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                for (int i = 0; i < _items.Length; i++)
                {
                    RectangleF r = new RectangleF(2f + i * segW, 2f, segW, Height - 4f);
                    if (i == _selectedIndex)
                    {
                        using (GraphicsPath pill = DrawUtils.RoundedRect(r, 6f))
                        using (SolidBrush pb = new SolidBrush(_accent))
                        {
                            g.FillPath(pb, pill);
                        }
                        using (SolidBrush tb = new SolidBrush(Color.FromArgb(14, 14, 18)))
                        {
                            g.DrawString(_items[i], f, tb, r, sf);
                        }
                    }
                    else
                    {
                        Color tc = (i == _hoverIndex) ? Color.White : Color.FromArgb(168, 172, 188);
                        using (SolidBrush tb = new SolidBrush(tc))
                        {
                            g.DrawString(_items[i], f, tb, r, sf);
                        }
                    }
                }
            }
        }
    }

    internal sealed class ModernButton : Control
    {
        private bool _hovered = false;
        private bool _pressed = false;
        private Color _bg = Color.FromArgb(30, 32, 42);
        private Color _fg = Color.FromArgb(230, 232, 240);
        private Color _borderCol = Color.FromArgb(52, 54, 68);
        private float _radius = 9f;

        public Color FillColor { get { return _bg; } set { _bg = value; Invalidate(); } }
        public Color TextColor { get { return _fg; } set { _fg = value; Invalidate(); } }
        public Color BorderColor { get { return _borderCol; } set { _borderCol = value; Invalidate(); } }
        public float CornerRadius { get { return _radius; } set { _radius = value; Invalidate(); } }

        public ModernButton(string text)
        {
            Text = text;
            Cursor = Cursors.Hand;
            Font = new Font(FontHelper.DisplayFamily, 9.0f, FontStyle.Bold);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnMouseEnter(EventArgs e) { _hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hovered = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _pressed = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color c = _bg;
            if (_pressed) c = ControlPaint.Dark(c, 0.08f);
            else if (_hovered) c = ControlPaint.Light(c, 0.08f);

            using (GraphicsPath path = DrawUtils.RoundedRect(new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f), _radius))
            using (SolidBrush b = new SolidBrush(c))
            using (Pen p = new Pen(_borderCol, 1f))
            using (SolidBrush tb = new SolidBrush(_fg))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.FillPath(b, path);
                if (_borderCol.A > 0) g.DrawPath(p, path);
                g.DrawString(Text, Font, tb, new RectangleF(0, 0, Width, Height), sf);
            }
        }
    }

    internal sealed class ThemeCardControl : Control
    {
        private readonly CursorTheme _theme;
        private bool _selected;
        private bool _hovered;

        public CursorTheme Theme { get { return _theme; } }
        public bool Selected { get { return _selected; } set { _selected = value; Invalidate(); } }
        public event EventHandler ThemeSelected;

        public ThemeCardControl(CursorTheme theme)
        {
            _theme = theme;
            Size = new Size(210, 56);
            Margin = new Padding(0, 0, 8, 8);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnMouseEnter(EventArgs e) { _hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hovered = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnClick(EventArgs e)
        {
            if (ThemeSelected != null) ThemeSelected(this, EventArgs.Empty);
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            RectangleF rect = new RectangleF(1f, 1f, Width - 3f, Height - 3f);
            Color bg = _selected
                ? Color.FromArgb(30, 32, 42)
                : (_hovered ? Color.FromArgb(24, 26, 34) : Color.FromArgb(18, 19, 25));
            Color border = _selected
                ? _theme.SwatchAccent
                : (_hovered ? Color.FromArgb(72, 75, 92) : Color.FromArgb(38, 40, 50));

            using (GraphicsPath path = DrawUtils.RoundedRect(rect, 11f))
            using (SolidBrush b = new SolidBrush(bg))
            using (Pen p = new Pen(border, _selected ? 1.8f : 1.0f))
            {
                g.FillPath(b, path);
                g.DrawPath(p, path);
            }

            int sx = 12;
            int sy = (Height - 28) / 2;
            using (SolidBrush glow = new SolidBrush(Color.FromArgb(_selected ? 65 : 30, _theme.SwatchAccent)))
            {
                g.FillEllipse(glow, sx - 3, sy - 3, 34, 34);
            }
            using (SolidBrush sb = new SolidBrush(_theme.SwatchPrimary))
            using (Pen sp = new Pen(_theme.SwatchAccent, 2.1f))
            {
                g.FillEllipse(sb, sx, sy, 28, 28);
                g.DrawEllipse(sp, sx, sy, 28, 28);
            }
            using (SolidBrush dot = new SolidBrush(_theme.SwatchAccent))
            {
                g.FillEllipse(dot, sx + 10, sy + 10, 8, 8);
            }

            using (Font fTitle = new Font(FontHelper.DisplayFamily, 9.2f, FontStyle.Bold))
            using (Font fSub = new Font(FontHelper.BodyFamily, 7.5f, FontStyle.Regular))
            using (SolidBrush bTitle = new SolidBrush(Color.FromArgb(246, 247, 252)))
            using (SolidBrush bSub = new SolidBrush(Color.FromArgb(148, 154, 170)))
            {
                g.DrawString(_theme.Name, fTitle, bTitle, new RectangleF(48, 9, Width - 54, 19));
                g.DrawString(_theme.Subtitle, fSub, bSub, new RectangleF(48, 28, Width - 54, 20));
            }
        }
    }

    internal sealed class SettingsForm : Form
    {
        private readonly CursorSettings _settings;
        private readonly List<ThemeCardControl> _themeCards = new List<ThemeCardControl>();
        private readonly string _exePath;
        private bool _updatingUi = false;
        private Point _dragStart;
        private bool _draggingWin = false;

        private ModernButton _btnPower;
        private ModernSlider _trkExpandedSize;
        private Label _lblExpandedVal;
        private ModernSlider _trkScale;
        private Label _lblScaleVal;
        private ModernSlider _trkHalo;
        private Label _lblHaloVal;
        private ModernSlider _trkSmooth;
        private Label _lblSmoothVal;

        private ModernToggleRow _chkHalo;
        private ModernToggleRow _chkLabel;
        private ModernToggleRow _chkSmartUia;
        private ModernToggleRow _chkRipple;
        private ModernToggleRow _chkAutoHide;
        private ModernToggleRow _chkStartup;
        private ModernSegment _segContrast;
        private ModernSegment _segFillStyle;
        private System.Windows.Forms.Timer _debounceTimer;

        public event Action<CursorSettings> SettingsChanged;
        public event Action RequestRestoreSystemCursor;
        public event Action RequestExitApplication;

        public SettingsForm(CursorSettings settings, string exePath)
        {
            _settings = settings.Clone();
            _exePath = exePath;

            Text = "Pixelex";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.None;
            ClientSize = new Size(920, 672);
            BackColor = Color.FromArgb(11, 11, 15);
            ForeColor = Color.FromArgb(242, 244, 248);
            Font = new Font(FontHelper.BodyFamily, 9.0f);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);

            try { Icon = Icon.ExtractAssociatedIcon(exePath); }
            catch { }

            BuildLayout();
            SyncControlsFromSettings();

            _debounceTimer = new System.Windows.Forms.Timer();
            _debounceTimer.Interval = 55;
            _debounceTimer.Tick += delegate
            {
                _debounceTimer.Stop();
                SettingsStorage.Save(_settings);
                if (SettingsChanged != null) SettingsChanged(_settings.Clone());
            };
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= Win32.CS_DROPSHADOW;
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

        private void BuildLayout()
        {
            // Custom Top Title Bar
            Panel header = new Panel
            {
                Location = new Point(1, 1),
                Size = new Size(Width - 2, 66),
                BackColor = Color.FromArgb(16, 17, 22)
            };
            header.MouseDown += delegate (object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) { _draggingWin = true; _dragStart = e.Location; }
            };
            header.MouseMove += delegate (object s, MouseEventArgs e)
            {
                if (_draggingWin) Location = new Point(Location.X + e.X - _dragStart.X, Location.Y + e.Y - _dragStart.Y);
            };
            header.MouseUp += delegate { _draggingWin = false; };
            header.Paint += delegate (object s, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                // Emblem ring on top-left
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(13, 13, 16)))
                using (Pen ring = new Pen(Color.FromArgb(249, 216, 36), 2.4f))
                using (SolidBrush dot = new SolidBrush(Color.FromArgb(249, 216, 36)))
                {
                    g.FillEllipse(bg, 20, 17, 32, 32);
                    g.DrawEllipse(ring, 20, 17, 32, 32);
                    g.FillEllipse(dot, 33, 30, 6, 6);
                }
                using (Pen line = new Pen(Color.FromArgb(34, 36, 46)))
                {
                    g.DrawLine(line, 0, header.Height - 1, header.Width, header.Height - 1);
                }
            };

            Label lblTitle = new Label
            {
                Text = "PIXELEX",
                Font = new Font(FontHelper.DisplayFamily, 14.0f, FontStyle.Bold),
                ForeColor = Color.FromArgb(250, 250, 252),
                Location = new Point(62, 12),
                AutoSize = true,
                BackColor = Color.Transparent
            };
            Label lblSub = new Label
            {
                Text = "Morphing Editorial Cursor by Amareh Labs",
                Font = new Font(FontHelper.BodyFamily, 8.4f),
                ForeColor = Color.FromArgb(148, 154, 172),
                Location = new Point(63, 37),
                AutoSize = true,
                BackColor = Color.Transparent
            };

            Label lblHotkey = new Label
            {
                Text = "CTRL + ALT + M",
                Font = new Font(FontHelper.MonoFamily, 8.0f, FontStyle.Bold),
                ForeColor = Color.FromArgb(170, 176, 194),
                BackColor = Color.FromArgb(26, 28, 36),
                Location = new Point(542, 21),
                Size = new Size(116, 25),
                TextAlign = ContentAlignment.MiddleCenter
            };

            _btnPower = new ModernButton("ACTIVE")
            {
                Location = new Point(668, 17),
                Size = new Size(156, 32),
                CornerRadius = 16f
            };
            _btnPower.Click += delegate
            {
                _settings.Enabled = !_settings.Enabled;
                UpdatePowerButtonVisual();
                EmitChanged();
            };

            ModernButton btnMinWin = new ModernButton("—")
            {
                Location = new Point(836, 19),
                Size = new Size(28, 28),
                CornerRadius = 14f,
                FillColor = Color.FromArgb(28, 30, 38),
                BorderColor = Color.FromArgb(46, 48, 60)
            };
            btnMinWin.Click += delegate { WindowState = FormWindowState.Minimized; };

            ModernButton btnCloseTray = new ModernButton("×")
            {
                Location = new Point(870, 19),
                Size = new Size(28, 28),
                CornerRadius = 14f,
                FillColor = Color.FromArgb(38, 24, 28),
                TextColor = Color.FromArgb(255, 160, 170),
                BorderColor = Color.FromArgb(68, 38, 44)
            };
            btnCloseTray.Click += delegate { Hide(); };

            header.Controls.Add(lblTitle);
            header.Controls.Add(lblSub);
            header.Controls.Add(lblHotkey);
            header.Controls.Add(_btnPower);
            header.Controls.Add(btnMinWin);
            header.Controls.Add(btnCloseTray);
            Controls.Add(header);

            // Left Column: Theme Gallery (2 x 7 grid — all 14 themes visible with ZERO scrollbars!)
            Label lblThemesHeader = new Label
            {
                Text = "CURATED THEMES (14)",
                Font = new Font(FontHelper.MonoFamily, 8.2f, FontStyle.Bold),
                ForeColor = Color.FromArgb(152, 158, 176),
                Location = new Point(24, 82),
                AutoSize = true
            };
            Controls.Add(lblThemesHeader);

            FlowLayoutPanel themeFlow = new FlowLayoutPanel
            {
                Location = new Point(24, 106),
                Size = new Size(444, 466),
                AutoScroll = false,
                BackColor = Color.FromArgb(11, 11, 15),
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true
            };

            for (int i = 0; i < ThemeCatalog.All.Count; i++)
            {
                ThemeCardControl card = new ThemeCardControl(ThemeCatalog.All[i]);
                card.ThemeSelected += delegate (object sender, EventArgs args)
                {
                    ThemeCardControl clicked = (ThemeCardControl)sender;
                    _settings.ThemeId = clicked.Theme.Id;
                    HighlightSelectedThemeCard();
                    UpdateThemeAccents();
                    EmitChanged();
                };
                _themeCards.Add(card);
                themeFlow.Controls.Add(card);
            }
            Controls.Add(themeFlow);

            // Right Column: Behavior Tuning Card
            Label lblTuneHeader = new Label
            {
                Text = "BEHAVIOR & PRECISION",
                Font = new Font(FontHelper.MonoFamily, 8.2f, FontStyle.Bold),
                ForeColor = Color.FromArgb(152, 158, 176),
                Location = new Point(484, 82),
                AutoSize = true
            };
            Controls.Add(lblTuneHeader);

            Panel tunePanel = new Panel
            {
                Location = new Point(484, 106),
                Size = new Size(412, 326),
                BackColor = Color.FromArgb(17, 18, 24)
            };
            tunePanel.Paint += delegate (object s, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath p = DrawUtils.RoundedRect(new RectangleF(0.5f, 0.5f, tunePanel.Width - 2f, tunePanel.Height - 2f), 12f))
                using (Pen pen = new Pen(Color.FromArgb(38, 40, 52), 1f))
                {
                    e.Graphics.DrawPath(pen, p);
                }
            };

            int y = 14;
            AddSliderRow(tunePanel, "Hover Circle Size", 30, 64, ref y, out _trkExpandedSize, out _lblExpandedVal, delegate
            {
                if (_updatingUi) return;
                _settings.ExpandedCircleSize = _trkExpandedSize.Value;
                _lblExpandedVal.Text = string.Format("{0} px", _settings.ExpandedCircleSize);
                EmitChanged();
            });

            AddSliderRow(tunePanel, "Overall Scale", 70, 140, ref y, out _trkScale, out _lblScaleVal, delegate
            {
                if (_updatingUi) return;
                _settings.CursorScale = _trkScale.Value / 100.0f;
                _lblScaleVal.Text = string.Format("{0}%", _trkScale.Value);
                EmitChanged();
            });

            AddSliderRow(tunePanel, "Halo Glow", 10, 140, ref y, out _trkHalo, out _lblHaloVal, delegate
            {
                if (_updatingUi) return;
                _settings.HaloOpacity = _trkHalo.Value / 100.0f;
                _lblHaloVal.Text = string.Format("{0}%", _trkHalo.Value);
                EmitChanged();
            });

            AddSliderRow(tunePanel, "Follow Smoothness", 50, 160, ref y, out _trkSmooth, out _lblSmoothVal, delegate
            {
                if (_updatingUi) return;
                _settings.Smoothness = _trkSmooth.Value / 100.0f;
                _lblSmoothVal.Text = string.Format("{0}%", _trkSmooth.Value);
                EmitChanged();
            });

            Label lblFillStyle = new Label
            {
                Text = "Circle Style",
                Location = new Point(16, y + 5),
                Size = new Size(124, 20),
                Font = new Font(FontHelper.BodyFamily, 9.0f),
                ForeColor = Color.FromArgb(212, 216, 228)
            };
            _segFillStyle = new ModernSegment(new string[] { "Filled", "Glass", "Ring" })
            {
                Location = new Point(146, y + 1),
                Size = new Size(248, 26)
            };
            _segFillStyle.SelectedIndexChanged += delegate
            {
                if (_updatingUi) return;
                _settings.FillStyle = (CursorFillStyle)_segFillStyle.SelectedIndex;
                EmitChanged();
            };
            tunePanel.Controls.Add(lblFillStyle);
            tunePanel.Controls.Add(_segFillStyle);
            y += 34;

            Label lblContrast = new Label
            {
                Text = "Surface Contrast",
                Location = new Point(16, y + 5),
                Size = new Size(124, 20),
                Font = new Font(FontHelper.BodyFamily, 9.0f),
                ForeColor = Color.FromArgb(212, 216, 228)
            };
            _segContrast = new ModernSegment(new string[] { "Auto", "Light", "Dark" })
            {
                Location = new Point(146, y + 1),
                Size = new Size(248, 26)
            };
            _segContrast.SelectedIndexChanged += delegate
            {
                if (_updatingUi) return;
                _settings.Contrast = (ContrastMode)_segContrast.SelectedIndex;
                EmitChanged();
            };
            tunePanel.Controls.Add(lblContrast);
            tunePanel.Controls.Add(_segContrast);
            y += 36;

            _chkHalo = new ModernToggleRow("Show Halo Glow") { Location = new Point(16, y) };
            _chkHalo.CheckedChanged += delegate { if (!_updatingUi) { _settings.ShowHalo = _chkHalo.Checked; EmitChanged(); } };

            _chkLabel = new ModernToggleRow("Show Label (OPEN)") { Location = new Point(210, y) };
            _chkLabel.CheckedChanged += delegate { if (!_updatingUi) { _settings.ShowHoverLabel = _chkLabel.Checked; EmitChanged(); } };
            y += 28;

            _chkSmartUia = new ModernToggleRow("Detect App Buttons") { Location = new Point(16, y) };
            _chkSmartUia.CheckedChanged += delegate { if (!_updatingUi) { _settings.SmartButtonDetection = _chkSmartUia.Checked; EmitChanged(); } };

            _chkRipple = new ModernToggleRow("Click Ripple Wave") { Location = new Point(210, y) };
            _chkRipple.CheckedChanged += delegate { if (!_updatingUi) { _settings.ClickRipple = _chkRipple.Checked; EmitChanged(); } };
            y += 28;

            _chkAutoHide = new ModernToggleRow("Hide Idle Cursor") { Location = new Point(16, y) };
            _chkAutoHide.CheckedChanged += delegate { if (!_updatingUi) { _settings.AutoHideWhenSuppressed = _chkAutoHide.Checked; EmitChanged(); } };

            _chkStartup = new ModernToggleRow("Start with Windows") { Location = new Point(210, y) };
            _chkStartup.CheckedChanged += delegate
            {
                if (!_updatingUi) SettingsStorage.SetStartupEnabled(_chkStartup.Checked, _exePath);
            };

            tunePanel.Controls.Add(_chkHalo);
            tunePanel.Controls.Add(_chkLabel);
            tunePanel.Controls.Add(_chkSmartUia);
            tunePanel.Controls.Add(_chkRipple);
            tunePanel.Controls.Add(_chkAutoHide);
            tunePanel.Controls.Add(_chkStartup);
            Controls.Add(tunePanel);

            // Live Interactive Test Pad
            Label lblTestHeader = new Label
            {
                Text = "INTERACTIVE TEST PAD (HOVER, TEXT, SCROLL)",
                Font = new Font(FontHelper.MonoFamily, 8.2f, FontStyle.Bold),
                ForeColor = Color.FromArgb(152, 158, 176),
                Location = new Point(484, 444),
                AutoSize = true
            };
            Controls.Add(lblTestHeader);

            Panel testPad = new Panel
            {
                Location = new Point(484, 466),
                Size = new Size(412, 120),
                BackColor = Color.FromArgb(17, 18, 24)
            };

            Panel lightZone = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(202, 120),
                BackColor = Color.FromArgb(244, 240, 228)
            };
            ModernButton btnTestLight = new ModernButton("HOVER LINK")
            {
                Location = new Point(14, 14),
                Size = new Size(174, 34),
                FillColor = Color.FromArgb(249, 216, 36),
                TextColor = Color.FromArgb(13, 13, 13),
                BorderColor = Color.FromArgb(13, 13, 13),
                CornerRadius = 17f
            };
            TextBox txtLight = new TextBox
            {
                Text = "Hover text -> crisp I-Beam",
                Location = new Point(14, 58),
                Size = new Size(174, 24),
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font(FontHelper.BodyFamily, 8.8f),
                BackColor = Color.White,
                ForeColor = Color.FromArgb(18, 18, 20)
            };
            Label lblDragLight = new Label
            {
                Text = "Drag badge (LIFT)",
                Location = new Point(14, 90),
                Size = new Size(174, 24),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.FromArgb(228, 222, 204),
                ForeColor = Color.FromArgb(25, 25, 25),
                Font = new Font(FontHelper.MonoFamily, 8.0f, FontStyle.Bold),
                Cursor = Cursors.SizeAll
            };
            lightZone.Controls.Add(btnTestLight);
            lightZone.Controls.Add(txtLight);
            lightZone.Controls.Add(lblDragLight);

            Panel darkZone = new Panel
            {
                Location = new Point(210, 0),
                Size = new Size(202, 120),
                BackColor = Color.FromArgb(15, 16, 22)
            };
            darkZone.Paint += delegate (object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Color.FromArgb(40, 42, 54)))
                {
                    e.Graphics.DrawRectangle(p, 0, 0, darkZone.Width - 1, darkZone.Height - 1);
                }
            };
            ModernButton btnTestDark = new ModernButton("DARK BUTTON")
            {
                Location = new Point(14, 14),
                Size = new Size(174, 34),
                FillColor = Color.FromArgb(26, 28, 36),
                TextColor = Color.FromArgb(249, 216, 36),
                BorderColor = Color.FromArgb(249, 216, 36),
                CornerRadius = 17f
            };
            TextBox txtDark = new TextBox
            {
                Text = "Scroll wheel anywhere!",
                Location = new Point(14, 58),
                Size = new Size(174, 24),
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font(FontHelper.BodyFamily, 8.8f),
                BackColor = Color.FromArgb(24, 26, 34),
                ForeColor = Color.FromArgb(236, 238, 244)
            };
            Label lblDarkInfo = new Label
            {
                Text = "Auto Dark Surface",
                Location = new Point(14, 90),
                Size = new Size(174, 24),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.FromArgb(24, 26, 34),
                ForeColor = Color.FromArgb(158, 164, 182),
                Font = new Font(FontHelper.MonoFamily, 8.0f)
            };
            darkZone.Controls.Add(btnTestDark);
            darkZone.Controls.Add(txtDark);
            darkZone.Controls.Add(lblDarkInfo);

            testPad.Controls.Add(lightZone);
            testPad.Controls.Add(darkZone);
            Controls.Add(testPad);

            // Bottom Footer Bar
            Panel footer = new Panel
            {
                Location = new Point(1, Height - 64),
                Size = new Size(Width - 2, 63),
                BackColor = Color.FromArgb(15, 16, 21)
            };
            footer.Paint += delegate (object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Color.FromArgb(34, 36, 46)))
                {
                    e.Graphics.DrawLine(p, 0, 0, footer.Width, 0);
                }
            };

            ModernButton btnReset = new ModernButton("Reset Defaults")
            {
                Location = new Point(23, 14),
                Size = new Size(134, 35),
                FillColor = Color.FromArgb(26, 28, 36),
                TextColor = Color.FromArgb(215, 218, 230),
                BorderColor = Color.FromArgb(46, 48, 60)
            };
            btnReset.Click += delegate
            {
                CursorSettings def = new CursorSettings();
                def.Enabled = _settings.Enabled;
                CopySettings(def, _settings);
                SyncControlsFromSettings();
                EmitChanged();
            };

            ModernButton btnRestore = new ModernButton("Restore Windows Cursor")
            {
                Location = new Point(167, 14),
                Size = new Size(184, 35),
                FillColor = Color.FromArgb(46, 22, 26),
                TextColor = Color.FromArgb(255, 166, 174),
                BorderColor = Color.FromArgb(84, 38, 44)
            };
            btnRestore.Click += delegate
            {
                _settings.Enabled = false;
                UpdatePowerButtonVisual();
                EmitChanged();
                if (RequestRestoreSystemCursor != null) RequestRestoreSystemCursor();
            };

            ModernButton btnExit = new ModernButton("Quit App")
            {
                Location = new Point(626, 14),
                Size = new Size(106, 35),
                FillColor = Color.FromArgb(28, 30, 38),
                TextColor = Color.FromArgb(215, 218, 230),
                BorderColor = Color.FromArgb(46, 48, 60)
            };
            btnExit.Click += delegate
            {
                if (RequestExitApplication != null) RequestExitApplication();
            };

            ModernButton btnHide = new ModernButton("Minimize to Tray")
            {
                Location = new Point(742, 14),
                Size = new Size(154, 35),
                FillColor = Color.FromArgb(249, 216, 36),
                TextColor = Color.FromArgb(13, 13, 13),
                BorderColor = Color.FromArgb(249, 216, 36)
            };
            btnHide.Click += delegate { Hide(); };

            footer.Controls.Add(btnReset);
            footer.Controls.Add(btnRestore);
            footer.Controls.Add(btnExit);
            footer.Controls.Add(btnHide);
            Controls.Add(footer);
        }

        private static void AddSliderRow(Panel parent, string title, int min, int max, ref int y,
            out ModernSlider trk, out Label valLbl, EventHandler onChanged)
        {
            Label lbl = new Label
            {
                Text = title,
                Location = new Point(16, y + 3),
                Size = new Size(130, 20),
                Font = new Font(FontHelper.BodyFamily, 9.0f),
                ForeColor = Color.FromArgb(214, 218, 230)
            };
            trk = new ModernSlider
            {
                Location = new Point(146, y),
                Size = new Size(188, 24),
                Minimum = min,
                Maximum = max
            };
            valLbl = new Label
            {
                Location = new Point(340, y + 3),
                Size = new Size(54, 20),
                TextAlign = ContentAlignment.TopRight,
                ForeColor = Color.FromArgb(249, 216, 36),
                Font = new Font(FontHelper.MonoFamily, 8.6f, FontStyle.Bold)
            };
            trk.ValueChanged += onChanged;
            parent.Controls.Add(lbl);
            parent.Controls.Add(trk);
            parent.Controls.Add(valLbl);
            y += 31;
        }

        public void SyncEnabledFromExternal(bool enabled)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<bool>(SyncEnabledFromExternal), enabled);
                return;
            }
            _settings.Enabled = enabled;
            UpdatePowerButtonVisual();
        }

        public void SyncThemeFromExternal(string themeId)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(SyncThemeFromExternal), themeId);
                return;
            }
            _settings.ThemeId = themeId;
            HighlightSelectedThemeCard();
            UpdateThemeAccents();
        }

        private void SyncControlsFromSettings()
        {
            _updatingUi = true;
            try
            {
                HighlightSelectedThemeCard();
                UpdateThemeAccents();
                UpdatePowerButtonVisual();

                _trkExpandedSize.Value = ClampInt(_settings.ExpandedCircleSize, _trkExpandedSize.Minimum, _trkExpandedSize.Maximum);
                _lblExpandedVal.Text = string.Format("{0} px", _trkExpandedSize.Value);

                int scalePct = (int)Math.Round(_settings.CursorScale * 100f);
                _trkScale.Value = ClampInt(scalePct, _trkScale.Minimum, _trkScale.Maximum);
                _lblScaleVal.Text = string.Format("{0}%", _trkScale.Value);

                int haloPct = (int)Math.Round(_settings.HaloOpacity * 100f);
                _trkHalo.Value = ClampInt(haloPct, _trkHalo.Minimum, _trkHalo.Maximum);
                _lblHaloVal.Text = string.Format("{0}%", _trkHalo.Value);

                int smoothPct = (int)Math.Round(_settings.Smoothness * 100f);
                _trkSmooth.Value = ClampInt(smoothPct, _trkSmooth.Minimum, _trkSmooth.Maximum);
                _lblSmoothVal.Text = string.Format("{0}%", _trkSmooth.Value);

                _segFillStyle.SelectedIndex = ClampInt((int)_settings.FillStyle, 0, 2);
                _segContrast.SelectedIndex = ClampInt((int)_settings.Contrast, 0, 2);
                _chkHalo.Checked = _settings.ShowHalo;
                _chkLabel.Checked = _settings.ShowHoverLabel;
                _chkSmartUia.Checked = _settings.SmartButtonDetection;
                _chkRipple.Checked = _settings.ClickRipple;
                _chkAutoHide.Checked = _settings.AutoHideWhenSuppressed;
                _chkStartup.Checked = SettingsStorage.IsStartupEnabled();
            }
            finally
            {
                _updatingUi = false;
            }
        }

        private void UpdateThemeAccents()
        {
            CursorTheme t = ThemeCatalog.GetById(_settings.ThemeId);
            Color acc = t.SwatchAccent;
            _trkExpandedSize.AccentColor = acc;
            _trkScale.AccentColor = acc;
            _trkHalo.AccentColor = acc;
            _trkSmooth.AccentColor = acc;
            _lblExpandedVal.ForeColor = acc;
            _lblScaleVal.ForeColor = acc;
            _lblHaloVal.ForeColor = acc;
            _lblSmoothVal.ForeColor = acc;
            _segFillStyle.AccentColor = acc;
            _segContrast.AccentColor = acc;
            _chkHalo.AccentColor = acc;
            _chkLabel.AccentColor = acc;
            _chkSmartUia.AccentColor = acc;
            _chkRipple.AccentColor = acc;
            _chkAutoHide.AccentColor = acc;
            _chkStartup.AccentColor = acc;
        }

        private void HighlightSelectedThemeCard()
        {
            for (int i = 0; i < _themeCards.Count; i++)
            {
                _themeCards[i].Selected = string.Equals(_themeCards[i].Theme.Id, _settings.ThemeId, StringComparison.OrdinalIgnoreCase);
            }
        }

        private void UpdatePowerButtonVisual()
        {
            if (_settings.Enabled)
            {
                _btnPower.Text = "CURSOR: ACTIVE";
                _btnPower.FillColor = Color.FromArgb(249, 216, 36);
                _btnPower.TextColor = Color.FromArgb(13, 13, 13);
                _btnPower.BorderColor = Color.FromArgb(249, 216, 36);
            }
            else
            {
                _btnPower.Text = "CURSOR: PAUSED";
                _btnPower.FillColor = Color.FromArgb(32, 34, 44);
                _btnPower.TextColor = Color.FromArgb(200, 204, 216);
                _btnPower.BorderColor = Color.FromArgb(66, 68, 84);
            }
        }

        private void EmitChanged()
        {
            if (_debounceTimer != null)
            {
                _debounceTimer.Stop();
                _debounceTimer.Start();
            }
            else
            {
                SettingsStorage.Save(_settings);
                if (SettingsChanged != null) SettingsChanged(_settings.Clone());
            }
        }

        private static void CopySettings(CursorSettings src, CursorSettings dst)
        {
            dst.ThemeId = src.ThemeId;
            dst.Enabled = src.Enabled;
            dst.CursorScale = src.CursorScale;
            dst.ExpandedCircleSize = src.ExpandedCircleSize;
            dst.ShowHalo = src.ShowHalo;
            dst.HaloOpacity = src.HaloOpacity;
            dst.ShowHoverLabel = src.ShowHoverLabel;
            dst.Contrast = src.Contrast;
            dst.FillStyle = src.FillStyle;
            dst.SmartButtonDetection = src.SmartButtonDetection;
            dst.ClickRipple = src.ClickRipple;
            dst.Smoothness = src.Smoothness;
            dst.AutoHideWhenSuppressed = src.AutoHideWhenSuppressed;
        }

        private static int ClampInt(int v, int min, int max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            base.OnFormClosing(e);
        }
    }
}
