using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Cửa sổ toàn màn hình bọc một màn nội dung desktop (<see cref="Control"/> từ <c>ScreenFactory.CreateView</c>):
    /// thanh tiêu đề ở trên kèm nút "Thoát" to cho cảm ứng, tôn trọng <see cref="IConfirmCloseView"/> khi đóng.
    /// </summary>
    internal sealed class TouchScreenHostForm : BaseForm
    {
        private readonly Control _hostedView;
        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label();
        private readonly TouchButton _btnExit = new TouchButton { Text = "Thoát" };
        private readonly Panel _contentHost = new Panel();

        private readonly Font _titleFont;
        private readonly Font _btnFont;
        private bool _closeConfirmed;

        internal Control HostedViewForTest { get { return _hostedView; } }
        internal TouchButton ExitButtonForTest { get { return _btnExit; } }

        public TouchScreenHostForm(string title, Control view)
        {
            if (view == null)
                throw new ArgumentNullException("view");
            _hostedView = view;

            string displayTitle = string.IsNullOrWhiteSpace(title) ? AppBrand.Name : title.Trim();
            Text = displayTitle;
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            KeyPreview = true;

            _titleFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(0.5f, FontStyle.Bold);

            _header.BackColor = TouchPalette.MenuHostHeaderBack;

            _lblTitle.Text = displayTitle;
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.MenuHostHeaderBack;
            _lblTitle.TextAlign = ContentAlignment.MiddleLeft;
            _lblTitle.AutoEllipsis = true;
            _lblTitle.UseMnemonic = false;

            _btnExit.Font = _btnFont;
            _btnExit.FillColor = TouchPalette.MenuHostExitBack;
            _btnExit.ForeColor = TouchPalette.TextLight;
            _btnExit.Click += delegate { Close(); };

            _header.Controls.Add(_lblTitle);
            _header.Controls.Add(_btnExit);

            _hostedView.Dock = DockStyle.Fill;
            _contentHost.Controls.Add(_hostedView);

            Controls.Add(_contentHost);
            Controls.Add(_header);

            ApplyFormTheme();
        }

        protected override void ApplyFormTheme()
        {
            base.ApplyFormTheme();
            ThemeTokens t = ThemeManager.Current;
            _contentHost.BackColor = t.Background;

            var cv = _hostedView as CatalogView;
            if (cv != null)
                cv.ApplyTheme(t, t.Background);
            var pv = _hostedView as PlaceholderView;
            if (pv != null)
                pv.ApplyTheme(t, t.Background);
            var te = _hostedView as TemplateEditorView;
            if (te != null)
                te.ApplyTheme(t);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_closeConfirmed && _hostedView != null)
            {
                var guard = _hostedView as IConfirmCloseView;
                if (guard != null && !guard.ConfirmClose())
                {
                    e.Cancel = true;
                    return;
                }
                _closeConfirmed = true;
            }
            base.OnFormClosing(e);
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w < 200 || h < 160)
                return;

            float s = DeviceDpi / 96f;
            int pad = Math.Max(6, (int)(8 * s));
            int headerH = Math.Max(44, (int)(52 * s));
            _header.SetBounds(0, 0, w, headerH);

            int btnW = Math.Max(104, (int)(124 * s));
            int btnInset = Math.Max(5, (int)(6 * s));
            int btnH = Math.Max(32, headerH - btnInset * 2);
            _btnExit.SetBounds(w - pad - btnW, btnInset, btnW, btnH);
            _lblTitle.SetBounds(pad, 0, Math.Max(60, _btnExit.Left - pad * 2), headerH);

            _contentHost.SetBounds(0, headerH, w, Math.Max(60, h - headerH));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _btnFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
