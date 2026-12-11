using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Hộp chọn 48 màu đúng thứ tự gốc (banh-rang.md §2) và nút Thoát, dùng cho MÀU CHỮ và MÀU Ô.
    /// </summary>
    internal sealed class TouchColorChooserDialog : BaseForm
    {
        internal static Func<string, int, int?> PromptOverrideForTest { get; set; }

        private const int SwatchCols = 8;
        private const int SwatchRows = 6;

        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label();
        private readonly TouchButton[] _swatches;
        private readonly TouchButton _btnExit = new TouchButton { Text = "THOÁT" };

        private readonly Font _titleFont;
        private readonly Font _btnFont;
        private readonly bool _built;

        public int SelectedColorArgb { get; private set; }
        internal TouchButton[] SwatchesForTest { get { return _swatches; } }
        internal TouchButton ExitButtonForTest { get { return _btnExit; } }

        public TouchColorChooserDialog(string title, int currentColorArgb)
        {
            Text = title ?? "CHỌN MÀU";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.ColorDialogBack;

            float s = DeviceDpi / 96f;
            Size = new Size((int)(720 * s), (int)(460 * s));

            _titleFont = TouchPalette.CreateHeadingFont(2.5f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(1.5f, FontStyle.Bold);

            _header.BackColor = TouchPalette.ChooserHeaderBack;
            _lblTitle.Text = (title ?? "CHỌN MÀU").ToUpper();
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.ChooserHeaderBack;
            _lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            _lblTitle.AutoEllipsis = true;
            _header.Controls.Add(_lblTitle);
            Controls.Add(_header);

            Color[] choices = TouchPalette.GridColorChoices;
            _swatches = new TouchButton[choices.Length];
            for (int i = 0; i < choices.Length; i++)
            {
                Color c = choices[i];
                int argb = c.ToArgb();
                var btn = new TouchButton
                {
                    Text = "",
                    FillColor = c,
                    ForeColor = TouchPalette.ReadableForeColor(c),
                    SelectedBorderColor = TouchPalette.SelectedAreaBorder,
                    IsSelected = currentColorArgb != 0 && currentColorArgb == argb,
                    CornerRadius = 6
                };
                int capturedArgb = argb;
                btn.Click += delegate
                {
                    SelectedColorArgb = capturedArgb;
                    DialogResult = DialogResult.OK;
                    Close();
                };
                _swatches[i] = btn;
                Controls.Add(btn);
            }

            _btnExit.Font = _btnFont;
            _btnExit.FillColor = TouchPalette.ChooserExitBack;
            _btnExit.ForeColor = TouchPalette.TextLight;
            _btnExit.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(_btnExit);

            _built = true;
            PerformLayout();
        }

        public static int? Ask(IWin32Window owner, string title, int currentColorArgb, bool suppressPopup = false)
        {
            if (PromptOverrideForTest != null)
                return PromptOverrideForTest(title, currentColorArgb);
            if (suppressPopup)
                return null;
            using (var dlg = new TouchColorChooserDialog(title, currentColorArgb))
            {
                return dlg.ShowDialog(owner) == DialogResult.OK ? (int?)dlg.SelectedColorArgb : null;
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
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (!_built)
                return;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w < 200 || h < 180)
                return;

            float s = DeviceDpi / 96f;
            int pad = Math.Max(8, (int)(10 * s));
            int gap = Math.Max(4, (int)(6 * s));
            int headerH = Math.Max(38, (int)(44 * s));
            _header.SetBounds(0, 0, w, headerH);
            _lblTitle.SetBounds(pad, 0, Math.Max(40, w - pad * 2), headerH);

            int btnH = Math.Max(42, (int)(48 * s));
            int btnW = Math.Max(140, (int)(180 * s));
            int btnY = h - pad - btnH;
            _btnExit.SetBounds((w - btnW) / 2, btnY, btnW, btnH);

            int gridTop = headerH + pad;
            int gridW = Math.Max(80, w - pad * 2);
            int gridH = Math.Max(100, btnY - gridTop - pad);
            float cellW = (gridW - gap * (SwatchCols - 1)) / (float)SwatchCols;
            float cellH = (gridH - gap * (SwatchRows - 1)) / (float)SwatchRows;

            for (int i = 0; i < _swatches.Length; i++)
            {
                int r = i / SwatchCols;
                int c = i % SwatchCols;
                int x1 = pad + (int)Math.Round(c * (cellW + gap));
                int x2 = c == SwatchCols - 1 ? pad + gridW : pad + (int)Math.Round(c * (cellW + gap) + cellW);
                int y1 = gridTop + (int)Math.Round(r * (cellH + gap));
                int y2 = r == SwatchRows - 1 ? gridTop + gridH : gridTop + (int)Math.Round(r * (cellH + gap) + cellH);
                _swatches[i].SetBounds(x1, y1, Math.Max(16, x2 - x1), Math.Max(16, y2 - y1));
            }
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
                _btnFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
