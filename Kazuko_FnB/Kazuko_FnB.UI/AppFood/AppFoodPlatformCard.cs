using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Một thẻ nền tảng ở tab Cấu hình AppFood (docs/specs/hddt-appfood-kzpos §3.5, AC10):
    /// tên nền tảng + chấm màu theo ThemeTokens + "Đã bật · &lt;tên tài khoản&gt;" / "Chưa bật" + công tắc ON/OFF.
    /// </summary>
    internal sealed class AppFoodPlatformCard : CardPanel
    {
        private readonly Label _lblName = new Label
        {
            AutoSize = false,
            AutoEllipsis = true,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleLeft
        };
        private readonly Label _lblStatus = new Label
        {
            AutoSize = false,
            AutoEllipsis = true,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleLeft
        };
        private readonly FlatButton _btnToggle = new FlatButton { Text = "ON" };
        private readonly Font _nameFont;
        private readonly Font _statusFont;
        private readonly Font _toggleFont;

        private AppFoodConnection _connection;
        private bool _selected;
        private Color _dotColor;

        public event EventHandler CardSelected;
        public event EventHandler ToggleRequested;

        public AppFoodConnection Connection
        {
            get { return _connection; }
        }

        public bool IsSelected
        {
            get { return _selected; }
            set
            {
                if (_selected == value)
                    return;
                _selected = value;
                ApplyCardTheme(ThemeManager.Current);
            }
        }

        internal Label NameLabelForTest { get { return _lblName; } }
        internal Label StatusLabelForTest { get { return _lblStatus; } }
        internal FlatButton ToggleButtonForTest { get { return _btnToggle; } }
        internal Color DotColorForTest { get { return _dotColor; } }

        public AppFoodPlatformCard(AppFoodConnection connection, float s)
        {
            Radius = 8;
            Cursor = Cursors.Hand;
            _nameFont = AppFoodUi.Font(10f, true);
            _statusFont = AppFoodUi.Font(9f);
            _toggleFont = AppFoodUi.Font(8.5f, true);

            _lblName.Font = _nameFont;
            _lblName.Cursor = Cursors.Hand;
            _lblStatus.Font = _statusFont;
            _lblStatus.Cursor = Cursors.Hand;
            _btnToggle.Font = _toggleFont;

            Controls.Add(_lblName);
            Controls.Add(_lblStatus);
            Controls.Add(_btnToggle);

            Click += delegate { RaiseSelected(); };
            _lblName.Click += delegate { RaiseSelected(); };
            _lblStatus.Click += delegate { RaiseSelected(); };
            _btnToggle.Click += delegate
            {
                EventHandler h = ToggleRequested;
                if (h != null)
                    h(this, EventArgs.Empty);
            };

            SetConnection(connection);
            LayoutParts(s);
            ApplyCardTheme(ThemeManager.Current);
        }

        /// <summary>Dòng trạng thái trên thẻ theo §3.5: "Đã bật · &lt;tên tài khoản&gt;" hoặc "Chưa bật".</summary>
        public static string FormatStatusLine(AppFoodConnection c)
        {
            if (c == null || !c.Enabled)
                return "Chưa bật";
            string acc = (c.AccountName ?? "").Trim();
            return acc.Length > 0 ? ("Đã bật · " + acc) : "Đã bật";
        }

        /// <summary>Màu chấm trạng thái theo ThemeTokens (không hard-code màu).</summary>
        public static Color ComputeDotColor(AppFoodConnection c, ThemeTokens t, DateTime now)
        {
            if (c == null || !c.Enabled)
                return t.TextMuted;
            if (c.ConnState == AppFoodConnState.Disconnected || c.ConnState == AppFoodConnState.AuthError)
                return t.Danger;
            if (c.Automatic && c.ConnState == AppFoodConnState.Running)
                return AppFoodSyncRules.ComputeChipLevel(c, now) == AppFoodChipLevel.Yellow ? t.Warning : t.Success;
            return t.Success;
        }

        public void SetConnection(AppFoodConnection connection)
        {
            _connection = connection;
            _lblName.Text = connection == null ? "" : AppFoodText.Platform(connection.Platform);
            _lblStatus.Text = FormatStatusLine(connection);
            _btnToggle.Text = connection != null && connection.Enabled ? "ON" : "OFF";
            ApplyCardTheme(ThemeManager.Current);
        }

        public void ApplyCardTheme(ThemeTokens t)
        {
            if (t == null)
                return;
            ApplyTheme(t);
            SurfaceColor = t.Background;
            CardColor = _selected ? Draw.Mix(t.Surface, t.Primary, 0.10f) : t.Surface;
            BorderColor = _selected ? t.Primary : t.Border;

            _dotColor = ComputeDotColor(_connection, t, DateTime.Now);
            _lblName.BackColor = Color.Transparent;
            _lblName.ForeColor = t.Text;
            _lblStatus.BackColor = Color.Transparent;
            _lblStatus.ForeColor = _connection != null && _connection.Enabled ? t.Text : t.TextMuted;

            bool on = _connection != null && _connection.Enabled;
            _btnToggle.SurfaceColor = CardColor;
            _btnToggle.FillColor = on ? t.Success : t.Surface;
            _btnToggle.TextColor = on ? t.OnPrimary : t.TextMuted;
            _btnToggle.ForeColor = on ? t.OnPrimary : t.TextMuted;
            _btnToggle.BorderColor = on ? t.Success : Draw.FieldBorder(t);
            _btnToggle.Invalidate();
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutParts(Math.Max(1f, DeviceDpi / 96f));
        }

        private void LayoutParts(float s)
        {
            int padX = (int)(12 * s);
            int dotW = (int)(10 * s);
            int textX = padX + dotW + (int)(8 * s);
            int toggleW = (int)(52 * s);
            int toggleH = (int)(26 * s);
            int toggleX = Math.Max(textX + (int)(40 * s), Width - padX - toggleW);
            int textW = Math.Max(40, toggleX - textX - (int)(8 * s));

            _lblName.SetBounds(textX, (int)(8 * s), textW, (int)(22 * s));
            _lblStatus.SetBounds(textX, (int)(32 * s), textW, (int)(20 * s));
            _btnToggle.SetBounds(toggleX, Math.Max((int)(8 * s), (Height - toggleH) / 2), toggleW, toggleH);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            float s = Math.Max(1f, DeviceDpi / 96f);
            int padX = (int)(12 * s);
            int dotSize = (int)Math.Round(10 * s);
            int dotY = (int)(14 * s);

            SmoothingMode old = e.Graphics.SmoothingMode;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var br = new SolidBrush(_dotColor))
                e.Graphics.FillEllipse(br, padX, dotY, dotSize, dotSize);
            e.Graphics.SmoothingMode = old;
        }

        private void RaiseSelected()
        {
            EventHandler h = CardSelected;
            if (h != null)
                h(this, EventArgs.Empty);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _nameFont.Dispose();
                _statusFont.Dispose();
                _toggleFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
