using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Thông báo nhẹ góc dưới phải của MainForm khi có bill mới chuyển sang Cần xuất tay
    /// (docs/specs/hddt-tu-dong/giao-dien.md §3). Không chặn thao tác bán hàng, tự ẩn sau 8 giây, bấm mở Danh sách HĐĐT.
    /// </summary>
    internal sealed class EInvoiceAutoToast : Panel
    {
        private readonly Panel _accent = new Panel { Dock = DockStyle.Left };
        private readonly Label _title = new Label { AutoSize = false, UseMnemonic = false };
        private readonly Label _body = new Label { AutoSize = false, AutoEllipsis = true, UseMnemonic = false };
        private readonly Label _close = new Label { AutoSize = false, Text = "✕", TextAlign = ContentAlignment.MiddleCenter, Cursor = Cursors.Hand };
        private readonly Timer _hideTimer = new Timer { Interval = 8000 };
        private readonly ToolTip _tip = new ToolTip();

        public event EventHandler ToastClicked;

        public EInvoiceAutoToast()
        {
            Visible = false;
            Cursor = Cursors.Hand;
            BorderStyle = BorderStyle.FixedSingle;

            float s = DeviceDpi / 96f;
            Size = new Size((int)(420 * s), (int)(74 * s));
            _accent.Width = Math.Max(4, (int)(5 * s));

            _title.Text = "HĐĐT tự động — Cần xuất tay";
            _title.Font = EInvoiceUi.Font(9.5f, true);
            _title.SetBounds((int)(14 * s), (int)(8 * s), Width - (int)(44 * s), (int)(20 * s));

            _body.Font = EInvoiceUi.Font(9.5f);
            _body.SetBounds((int)(14 * s), (int)(28 * s), Width - (int)(24 * s), (int)(38 * s));

            _close.Font = EInvoiceUi.Font(9.5f, true);
            _close.SetBounds(Width - (int)(28 * s), (int)(4 * s), (int)(24 * s), (int)(24 * s));
            _close.Click += delegate { HideToast(); };

            EventHandler open = delegate
            {
                HideToast();
                EventHandler h = ToastClicked;
                if (h != null)
                    h(this, EventArgs.Empty);
            };
            Click += open;
            _title.Click += open;
            _body.Click += open;

            Controls.Add(_close);
            Controls.Add(_title);
            Controls.Add(_body);
            Controls.Add(_accent);

            _hideTimer.Tick += delegate { HideToast(); };
            ThemeManager.ThemeChanged += OnThemeChanged;
            ApplyTheme(ThemeManager.Current);
        }

        public void ShowMessage(string message)
        {
            _body.Text = message ?? "";
            _tip.SetToolTip(_body, _body.Text);
            _tip.SetToolTip(this, _body.Text);
            ApplyTheme(ThemeManager.Current);
            Visible = true;
            BringToFront();
            _hideTimer.Stop();
            _hideTimer.Start();
        }

        public void HideToast()
        {
            _hideTimer.Stop();
            Visible = false;
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            ApplyTheme(ThemeManager.Current);
        }

        public void ApplyTheme(ThemeTokens t)
        {
            BackColor = t.Surface;
            _accent.BackColor = t.Danger;
            _title.BackColor = t.Surface;
            _title.ForeColor = t.Danger;
            _body.BackColor = t.Surface;
            _body.ForeColor = t.Text;
            _close.BackColor = t.Surface;
            _close.ForeColor = t.TextMuted;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ThemeManager.ThemeChanged -= OnThemeChanged;
                _hideTimer.Stop();
                _hideTimer.Dispose();
                _tip.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
