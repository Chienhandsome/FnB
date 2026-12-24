using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Panel đơn giản cho các mục báo cáo lá trong cây SREPORT chưa được triển khai nội dung (đợt B0).
    /// Dùng màu và font từ ThemeTokens / ThemeManager, tự cập nhật khi đổi bảng màu.
    /// </summary>
    internal sealed class ReportNotImplementedView : Panel
    {
        private readonly Panel _card = new Panel();
        private readonly Label _titleLabel = new Label();
        private readonly Label _messageLabel = new Label();
        private readonly Font _titleFont;
        private readonly Font _messageFont;

        internal Label TitleLabelForTest { get { return _titleLabel; } }
        internal Label MessageLabelForTest { get { return _messageLabel; } }
        internal Panel CardPanelForTest { get { return _card; } }

        public ReportNotImplementedView(string reportTitle, string message = null)
        {
            DoubleBuffered = true;
            _titleFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize + 4f, FontStyle.Bold);
            _messageFont = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);

            _titleLabel.Text = (reportTitle ?? "").Trim();
            _titleLabel.Font = _titleFont;
            _titleLabel.AutoSize = false;
            _titleLabel.TextAlign = ContentAlignment.BottomCenter;

            _messageLabel.Text = message ?? ReportMenuConstants.NotImplementedMessage;
            _messageLabel.Font = _messageFont;
            _messageLabel.AutoSize = false;
            _messageLabel.TextAlign = ContentAlignment.TopCenter;

            _card.BorderStyle = BorderStyle.FixedSingle;
            _card.Controls.Add(_titleLabel);
            _card.Controls.Add(_messageLabel);
            Controls.Add(_card);

            ThemeManager.ThemeChanged += OnThemeChanged;
            ApplyTheme(ThemeManager.Current);
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            if (!IsDisposed)
                ApplyTheme(ThemeManager.Current);
        }

        public void ApplyTheme(ThemeTokens tokens)
        {
            if (tokens == null)
                return;
            BackColor = tokens.Background;
            _card.BackColor = tokens.Surface;
            _titleLabel.BackColor = tokens.Surface;
            _titleLabel.ForeColor = tokens.Text;
            _messageLabel.BackColor = tokens.Surface;
            _messageLabel.ForeColor = tokens.TextMuted;
            Invalidate(true);
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            float scale = DeviceDpi / 96f;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w <= 0 || h <= 0)
                return;

            int pad = (int)(24 * scale);
            int cardW = Math.Min((int)(620 * scale), Math.Max((int)(260 * scale), w - pad * 2));
            int cardH = Math.Min((int)(180 * scale), Math.Max((int)(110 * scale), h - pad * 2));
            int cardX = Math.Max(0, (w - cardW) / 2);
            int cardY = Math.Max(0, (h - cardH) / 2);
            _card.SetBounds(cardX, cardY, cardW, cardH);

            int innerPad = (int)(16 * scale);
            int innerW = Math.Max(0, _card.ClientSize.Width - innerPad * 2);
            int mid = _card.ClientSize.Height / 2;
            int titleH = Math.Max((int)(40 * scale), mid - innerPad);
            int msgH = Math.Max((int)(36 * scale), _card.ClientSize.Height - mid - innerPad);

            _titleLabel.SetBounds(innerPad, Math.Max(0, mid - titleH - (int)(4 * scale)), innerW, titleH);
            _messageLabel.SetBounds(innerPad, mid + (int)(6 * scale), innerW, msgH);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ThemeManager.ThemeChanged -= OnThemeChanged;
                _titleFont.Dispose();
                _messageFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
