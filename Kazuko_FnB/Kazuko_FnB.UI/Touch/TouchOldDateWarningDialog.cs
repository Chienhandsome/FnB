using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Hộp cảnh báo hóa đơn mở từ ngày cũ (goc-canh-bao-ngay-cu.jpg):
    /// tiêu đề "CẢNH BÁO" chữ vàng trên nền xanh nhạt, thân xanh đậm kèm biểu tượng chấm than đỏ và nút OK xanh lá.
    /// Chỉ mở khi luật OrderCalculator.ResolveBusinessDateForPayment trả needsTransferWarning = true.
    /// </summary>
    internal sealed class TouchOldDateWarningDialog : BaseForm
    {
        internal static Func<DateTime, DateTime, bool> PromptOverrideForTest { get; set; }

        private readonly bool _built;
        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label { Text = "CẢNH BÁO" };
        private readonly Panel _iconPanel = new Panel();
        private readonly Label _lblMessage = new Label();
        private readonly TouchButton _btnOk = new TouchButton { Text = "OK" };

        private readonly Font _titleFont;
        private readonly Font _msgFont;
        private readonly Font _btnFont;

        internal TouchButton OkButtonForTest { get { return _btnOk; } }
        internal Label MessageLabelForTest { get { return _lblMessage; } }

        public TouchOldDateWarningDialog(DateTime oldOpenDate, DateTime currentDate)
        {
            Text = "CẢNH BÁO";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.WarningDialogBodyBack;

            float s = DeviceDpi / 96f;
            Size = new Size((int)(520 * s), (int)(240 * s));

            _titleFont = TouchPalette.CreateHeadingFont(3f, FontStyle.Bold);
            _msgFont = TouchPalette.CreateHeadingFont(1.5f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);

            _header.BackColor = TouchPalette.WarningDialogHeaderBack;
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.WarningDialogTitleFore;
            _lblTitle.BackColor = TouchPalette.WarningDialogHeaderBack;
            _lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            _header.Controls.Add(_lblTitle);

            _iconPanel.BackColor = TouchPalette.WarningDialogBodyBack;
            _iconPanel.Paint += PaintExclamationIcon;

            _lblMessage.Text = string.Format(
                "Bạn đang thanh toán hóa đơn còn mở từ ngày cũ '{0:dd/MM/yyyy}'\nHệ thống sẽ chuyển hóa đơn này sang ngày hiện tại '{1:dd/MM/yyyy}'",
                oldOpenDate.Date, currentDate.Date);
            _lblMessage.Font = _msgFont;
            _lblMessage.ForeColor = TouchPalette.TextLight;
            _lblMessage.BackColor = TouchPalette.WarningDialogBodyBack;
            _lblMessage.TextAlign = ContentAlignment.MiddleLeft;

            _btnOk.Font = _btnFont;
            _btnOk.FillColor = TouchPalette.LineEditPlusBack;
            _btnOk.ForeColor = TouchPalette.TextLight;
            _btnOk.BorderColor = TouchPalette.ButtonLightBorder;
            _btnOk.CornerRadius = 6;
            _btnOk.Click += delegate { DialogResult = DialogResult.OK; Close(); };

            Controls.AddRange(new Control[] { _header, _iconPanel, _lblMessage, _btnOk });
            _built = true;
            PerformLayout();
        }

        public static bool Ask(IWin32Window owner, DateTime oldOpenDate, DateTime currentDate, bool suppressPopup = false)
        {
            if (PromptOverrideForTest != null)
                return PromptOverrideForTest(oldOpenDate, currentDate);
            if (suppressPopup)
                return false;
            using (var dlg = new TouchOldDateWarningDialog(oldOpenDate, currentDate))
            {
                return dlg.ShowDialog(owner) == DialogResult.OK;
            }
        }

        private void PaintExclamationIcon(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int d = Math.Min(_iconPanel.Width, _iconPanel.Height) - 8;
            if (d < 16)
                return;
            int x = (_iconPanel.Width - d) / 2;
            int y = (_iconPanel.Height - d) / 2;
            using (var bg = new SolidBrush(TouchPalette.InputSurface))
            using (var border = new Pen(TouchPalette.PayTotalBoxBack, Math.Max(3f, d * 0.1f)))
            using (var red = new SolidBrush(TouchPalette.PayTotalBoxBack))
            {
                g.FillEllipse(bg, x, y, d, d);
                g.DrawEllipse(border, x, y, d, d);
                int barW = Math.Max(4, d / 7);
                int barH = Math.Max(8, d * 36 / 100);
                int cx = x + d / 2;
                g.FillRectangle(red, cx - barW / 2, y + d * 20 / 100, barW, barH);
                int dot = Math.Max(5, barW + 1);
                g.FillEllipse(red, cx - dot / 2, y + d * 64 / 100, dot, dot);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
            }
            else if (e.KeyCode == Keys.Enter)
            {
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            float s = DeviceDpi / 96f;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (!_built || w < 220 || h < 140)
                return;

            int pad = (int)(16 * s);
            int headerH = (int)(44 * s);
            _header.SetBounds(2, 2, w - 4, headerH);
            _lblTitle.SetBounds(pad, 0, Math.Max(40, _header.Width - pad * 2), headerH);

            int btnH = (int)(48 * s);
            int btnW = (int)(130 * s);
            int btnY = h - pad - btnH;
            _btnOk.SetBounds(w - pad - btnW, btnY, btnW, btnH);

            int bodyY = _header.Bottom + (int)(10 * s);
            int bodyH = Math.Max(60, btnY - bodyY - (int)(10 * s));
            int iconSize = Math.Min((int)(64 * s), bodyH);
            _iconPanel.SetBounds(pad, bodyY + (bodyH - iconSize) / 2, iconSize, iconSize);
            int msgX = _iconPanel.Right + (int)(14 * s);
            _lblMessage.SetBounds(msgX, bodyY, Math.Max(80, w - msgX - pad), bodyH);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(TouchPalette.ButtonLightBorder, 2f))
                e.Graphics.DrawRectangle(pen, 1, 1, ClientSize.Width - 2, ClientSize.Height - 2);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _msgFont.Dispose();
                _btnFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
