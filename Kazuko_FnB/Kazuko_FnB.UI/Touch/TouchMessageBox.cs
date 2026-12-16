using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Media;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Hộp thông báo và xác nhận chế độ POS cảm ứng (docs/specs/pos-cam-ung/man-dot-1.md §5):
    /// thay cho <see cref="ThemedMessageDialog"/> khi chạy chế độ cảm ứng qua điểm cắm của <see cref="Msg"/>.
    /// Giữ nguyên giá trị trả về, nút mặc định (Confirm mặc định Không), hành vi Enter/Esc/Y/N/Ctrl+C;
    /// dải tiêu đề và biểu tượng theo loại, tự xuống dòng và giãn chiều cao theo nội dung, nút to dùng <see cref="TouchButton"/>.
    /// </summary>
    internal sealed partial class TouchMessageBox : BaseForm, IScreenPreview
    {
        private const int MinWidthTwoBtn = 460;
        private const int MinWidthThreeBtn = 540;
        private const int MaxDialogWidth = 720;
        private const int IconSizeAt96 = 48;
        private const int PadAt96 = 20;
        private const int BorderPx = 2;

        private readonly string _text;
        private readonly string _caption;
        private readonly MessageBoxButtons _kind;
        private readonly MessageBoxIcon _iconKind;
        private readonly List<TouchButton> _choices = new List<TouchButton>();
        private readonly List<DialogResult> _choiceResults = new List<DialogResult>();
        private readonly TouchButton _default;
        private readonly bool _customButtons;
        private readonly bool _built;

        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label { AutoSize = false, UseMnemonic = false, AutoEllipsis = true };
        private readonly Panel _icon = new Panel();
        private readonly Panel _scroll = new Panel();
        private readonly Label _lblMessage = new Label { AutoSize = false, UseMnemonic = false, UseCompatibleTextRendering = true };
        private readonly Panel _footer = new Panel();

        private readonly Font _titleFont;
        private readonly Font _msgFont;
        private readonly Font _btnFont;

        private int _selectedIndex;
        private bool _chosen;

        public TouchMessageBox(string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon,
            MessageBoxDefaultButton defaultButton)
            : this(text, caption, buttons, icon, false, null, null, defaultButton)
        {
        }

        /// <summary>Hộp cảnh báo cảm ứng theo theme với nhãn nút tùy chỉnh (1 nút đóng hoặc 1 nút chính + 1 nút đóng).</summary>
        public TouchMessageBox(string text, string caption, MessageBoxIcon icon, string primaryButtonText, string closeButtonText)
            : this(text, caption, MessageBoxButtons.OKCancel, icon, true, primaryButtonText, closeButtonText, MessageBoxDefaultButton.Button1)
        {
        }

        private TouchMessageBox(string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon,
            bool customButtons, string primaryButtonText, string closeButtonText, MessageBoxDefaultButton defaultButton)
        {
            _text = text ?? "";
            _caption = string.IsNullOrWhiteSpace(caption) ? "Thông báo" : caption.Trim();
            _kind = buttons;
            _iconKind = icon;
            _customButtons = customButtons;

            Text = _caption;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            DoubleBuffered = true;
            KeyPreview = true;
            ShowInTaskbar = false;
            AccessibleRole = AccessibleRole.Alert;

            _titleFont = TouchPalette.CreateHeadingFont(3f, FontStyle.Bold);
            _msgFont = TouchPalette.CreateBodyFont(2f, FontStyle.Regular);
            _btnFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);

            if (customButtons)
            {
                if (!string.IsNullOrWhiteSpace(primaryButtonText))
                    AddChoice(primaryButtonText.Trim(), DialogResult.OK);
                AddChoice(string.IsNullOrWhiteSpace(closeButtonText) ? "Đóng" : closeButtonText.Trim(), DialogResult.Cancel);
                _selectedIndex = 0;
                _default = _choices[0];
            }
            else
            {
                BuildChoices(buttons, defaultButton, out _default, out _selectedIndex);
            }
            BuildControls();
            _built = true;

            ApplyFormTheme();
            SizeToContent();
            LayoutWithinCurrentSize();
            UpdateSelectedVisuals();
        }

        internal IList<TouchButton> ChoicesForTest { get { return _choices; } }
        internal TouchButton DefaultChoiceForTest { get { return _default; } }
        internal Panel HeaderPanelForTest { get { return _header; } }
        internal Label TitleLabelForTest { get { return _lblTitle; } }
        internal Label MessageLabelForTest { get { return _lblMessage; } }
        internal Panel ScrollPanelForTest { get { return _scroll; } }

        internal void SendKeyForTest(Keys keyData)
        {
            var m = new Message();
            ProcessCmdKey(ref m, keyData);
        }

        private void BuildChoices(MessageBoxButtons buttons, MessageBoxDefaultButton defaultButton,
            out TouchButton defaultBtn, out int defaultIndex)
        {
            switch (buttons)
            {
                case MessageBoxButtons.OK:
                    AddChoice("OK", DialogResult.OK);
                    break;
                case MessageBoxButtons.OKCancel:
                    AddChoice("OK", DialogResult.OK);
                    AddChoice("Hủy bỏ", DialogResult.Cancel);
                    break;
                case MessageBoxButtons.YesNo:
                    AddChoice("Có", DialogResult.Yes);
                    AddChoice("Không", DialogResult.No);
                    break;
                case MessageBoxButtons.YesNoCancel:
                    AddChoice("Có", DialogResult.Yes);
                    AddChoice("Không", DialogResult.No);
                    AddChoice("Hủy bỏ", DialogResult.Cancel);
                    break;
                default:
                    throw new NotSupportedException("Bộ nút chưa hỗ trợ: " + buttons);
            }

            int def = defaultButton == MessageBoxDefaultButton.Button3 ? 2
                : defaultButton == MessageBoxDefaultButton.Button2 ? 1 : 0;
            defaultIndex = Math.Min(def, _choices.Count - 1);
            defaultBtn = _choices[defaultIndex];
        }

        private void AddChoice(string text, DialogResult result)
        {
            var btn = new TouchButton
            {
                Text = text,
                Font = _btnFont,
                SelectedBorderColor = TouchPalette.SelectedAreaBorder
            };
            btn.Click += delegate
            {
                _chosen = true;
                DialogResult = result;
                Close();
            };
            _choices.Add(btn);
            _choiceResults.Add(result);
            _footer.Controls.Add(btn);
        }

        private void BuildControls()
        {
            _lblTitle.Text = _caption.ToUpper(CultureInfo.CurrentCulture);
            _lblTitle.Font = _titleFont;
            _lblTitle.TextAlign = ContentAlignment.MiddleLeft;
            _header.Controls.Add(_lblTitle);

            _icon.Paint += PaintIcon;
            _lblMessage.Font = _msgFont;
            _lblMessage.Text = _text;
            _scroll.Controls.Add(_lblMessage);

            Controls.Add(_header);
            if (_iconKind != MessageBoxIcon.None)
                Controls.Add(_icon);
            Controls.Add(_scroll);
            Controls.Add(_footer);
        }

        private void SizeToContent()
        {
            float s = DeviceDpi / 96f;
            int pad = Math.Max(14, (int)(PadAt96 * s));
            bool hasIcon = _iconKind != MessageBoxIcon.None;
            int iconSize = hasIcon ? (int)(IconSizeAt96 * s) : 0;
            int iconSpace = hasIcon ? iconSize + (int)(16 * s) : 0;
            int headerH = Math.Max(46, (int)(52 * s));
            int btnH = Math.Max(48, (int)(54 * s));
            int footerPad = Math.Max(12, (int)(16 * s));
            int footerH = btnH + footerPad * 2;

            Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
            int minW = (int)((_choices.Count >= 3 ? MinWidthThreeBtn : MinWidthTwoBtn) * s);
            int maxW = Math.Max(minW, Math.Min((int)(MaxDialogWidth * s), area.Width - (int)(40 * s)));
            int maxTextW = Math.Max(160, maxW - BorderPx * 2 - pad * 2 - iconSpace);

            Size natural = MeasureMessage(maxTextW);
            int width = Math.Max(minW, natural.Width + iconSpace + pad * 2 + BorderPx * 2);
            int titleNeed = TextRenderer.MeasureText(_lblTitle.Text, _titleFont).Width + pad * 2 + BorderPx * 2 + (int)(16 * s);
            width = Math.Max(width, titleNeed);
            width = Math.Min(width, maxW);

            int textW = Math.Max(120, width - BorderPx * 2 - pad * 2 - iconSpace);
            int textH = MeasureMessage(textW).Height + (int)(6 * s);
            int bodyH = Math.Max(textH, iconSize) + pad * 2;

            int maxBodyH = Math.Max((int)(120 * s), area.Height - headerH - footerH - BorderPx * 2 - (int)(48 * s));
            if (bodyH > maxBodyH)
                bodyH = maxBodyH;

            int totalH = BorderPx * 2 + headerH + bodyH + footerH;
            Size = new Size(width, totalH);
        }

        private void LayoutWithinCurrentSize()
        {
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (!_built || w < 220 || h < 140)
                return;

            float s = DeviceDpi / 96f;
            int pad = Math.Max(12, (int)(PadAt96 * s));
            int headerH = Math.Max(46, (int)(52 * s));
            int btnH = Math.Max(48, (int)(54 * s));
            int footerPad = Math.Max(12, (int)(16 * s));
            int footerH = btnH + footerPad * 2;

            int innerW = Math.Max(100, w - BorderPx * 2);
            _header.SetBounds(BorderPx, BorderPx, innerW, headerH);
            _lblTitle.SetBounds(pad, 0, Math.Max(40, innerW - pad * 2), headerH);

            int footerY = Math.Max(_header.Bottom + 40, h - BorderPx - footerH);
            _footer.SetBounds(BorderPx, footerY, innerW, footerH);

            int bodyTop = _header.Bottom;
            int bodyH = Math.Max(40, _footer.Top - bodyTop);
            bool hasIcon = _iconKind != MessageBoxIcon.None;
            int iconSize = hasIcon ? Math.Min((int)(IconSizeAt96 * s), Math.Max(24, bodyH - pad)) : 0;
            int iconSpace = hasIcon ? iconSize + (int)(16 * s) : 0;

            if (hasIcon)
                _icon.SetBounds(BorderPx + pad, bodyTop + pad, iconSize, iconSize);

            int scrollW = Math.Max(80, innerW - pad * 2 - iconSpace);
            int scrollH = Math.Max(28, bodyH - pad * 2);
            int textW = scrollW;
            int textH = MeasureMessage(textW).Height + (int)(6 * s);
            bool overflow = textH > scrollH;
            _scroll.AutoScroll = overflow;
            if (overflow)
            {
                textW = Math.Max(60, scrollW - SystemInformation.VerticalScrollBarWidth - 2);
                textH = MeasureMessage(textW).Height + (int)(6 * s);
            }

            _scroll.SetBounds(BorderPx + pad + iconSpace, bodyTop + pad, scrollW, scrollH);
            int topOffset = (!overflow && hasIcon && textH < iconSize) ? (iconSize - textH) / 2 : 0;
            _lblMessage.SetBounds(0, Math.Max(0, topOffset), textW, textH);

            LayoutButtons(innerW, footerPad, btnH, s);
        }

        private void LayoutButtons(int innerW, int footerPad, int btnH, float s)
        {
            int count = _choices.Count;
            if (count == 0)
                return;
            int padX = Math.Max(12, (int)(PadAt96 * s));
            int availW = Math.Max(80, innerW - padX * 2);
            int gap = Math.Max(8, (int)(12 * s));

            if (count == 1)
            {
                int bw = Math.Min(availW, Math.Max((int)(180 * s), availW * 42 / 100));
                int bx = (innerW - bw) / 2;
                _choices[0].SetBounds(bx, footerPad, bw, btnH);
                return;
            }

            int eachW = Math.Max(70, (availW - gap * (count - 1)) / count);
            for (int i = 0; i < count; i++)
            {
                int x = padX + i * (eachW + gap);
                int bw = (i == count - 1) ? Math.Max(70, padX + availW - x) : eachW;
                _choices[i].SetBounds(x, footerPad, bw, btnH);
            }
        }

        private Size MeasureMessage(int maxWidth)
        {
            Size measured = _lblMessage.GetPreferredSize(new Size(Math.Max(40, maxWidth), 0));
            return new Size(Math.Min(maxWidth, measured.Width + 4), Math.Max(16, measured.Height));
        }

        private Color HeaderBackColor(ThemeTokens t)
        {
            switch (_iconKind)
            {
                case MessageBoxIcon.Error:
                    return t.Danger;
                case MessageBoxIcon.Warning:
                    return t.Warning;
                case MessageBoxIcon.Information:
                    return t.Info;
                default:
                    return t.Primary;
            }
        }

        protected override void ApplyFormTheme()
        {
            base.ApplyFormTheme();
            if (!_built)
                return;

            ThemeTokens t = ThemeManager.Current;
            Color hdr = HeaderBackColor(t);

            BackColor = t.Surface;
            ForeColor = t.Text;

            _header.BackColor = hdr;
            _lblTitle.BackColor = hdr;
            _lblTitle.ForeColor = t.OnPrimary;

            _icon.BackColor = t.Surface;
            _scroll.BackColor = t.Surface;
            _lblMessage.BackColor = t.Surface;
            _lblMessage.ForeColor = t.Text;

            _footer.BackColor = Draw.Mix(t.Background, t.Surface, 0.45f);
            for (int i = 0; i < _choices.Count; i++)
            {
                TouchButton btn = _choices[i];
                DialogResult res = _choiceResults[i];
                btn.ForeColor = t.OnPrimary;
                if (_customButtons)
                    btn.FillColor = res == DialogResult.OK ? t.Primary : t.TextMuted;
                else if (_kind == MessageBoxButtons.OK)
                    btn.FillColor = t.Primary;
                else if (res == DialogResult.OK || res == DialogResult.Yes)
                    btn.FillColor = t.Success;
                else if (res == DialogResult.No || (_kind == MessageBoxButtons.OKCancel && res == DialogResult.Cancel))
                    btn.FillColor = t.Danger;
                else
                    btn.FillColor = t.TextMuted;
                btn.Invalidate();
            }

            _icon.Invalidate();
            Invalidate();
        }

        private void PaintIcon(object sender, PaintEventArgs e)
        {
            ThemeTokens t = ThemeManager.Current;
            float s = DeviceDpi / 96f;
            Color badgeColor = HeaderBackColor(t);
            string glyph = _iconKind == MessageBoxIcon.Warning ? "!"
                : _iconKind == MessageBoxIcon.Error ? "✕"
                : _iconKind == MessageBoxIcon.Question ? "?" : "i";

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(1f, 1f, Math.Max(4f, _icon.Width - 3f), Math.Max(4f, _icon.Height - 3f));
            using (var back = new SolidBrush(badgeColor))
                e.Graphics.FillEllipse(back, r);
            using (var font = new Font(ThemeManager.HeadingFontName, 20f * s * 96f / DeviceDpi, FontStyle.Bold))
            using (var fore = new SolidBrush(t.OnPrimary))
            using (var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                e.Graphics.DrawString(glyph, font, fore, r, center);
        }

        private void UpdateSelectedVisuals()
        {
            for (int i = 0; i < _choices.Count; i++)
            {
                _choices[i].IsSelected = (i == _selectedIndex);
                _choices[i].Invalidate();
            }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            LayoutWithinCurrentSize();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            ThemeTokens t = ThemeManager.Current;
            Color border = HeaderBackColor(t);
            using (var pen = new Pen(border, BorderPx))
                e.Graphics.DrawRectangle(pen, 1, 1, Math.Max(2, ClientSize.Width - 2), Math.Max(2, ClientSize.Height - 2));
        }

        public static DialogResult ShowBox(IWin32Window owner, string text, string caption, MessageBoxButtons buttons,
            MessageBoxIcon icon, MessageBoxDefaultButton defaultButton)
        {
            var control = owner as Control;
            if (control != null && (control.IsDisposed || control.Disposing || !control.IsHandleCreated || !control.Visible))
            {
                owner = null;
                control = null;
            }
            if (control != null && control.InvokeRequired)
                return (DialogResult)control.Invoke(new Func<DialogResult>(
                    () => ShowBox(control, text, caption, buttons, icon, defaultButton)));
            using (var dialog = new TouchMessageBox(text, caption, buttons, icon, defaultButton))
            {
                if (owner == null && Form.ActiveForm == null)
                {
                    dialog.StartPosition = FormStartPosition.CenterScreen;
                    dialog.ShowInTaskbar = true;
                }
                return owner == null ? dialog.ShowDialog() : dialog.ShowDialog(owner);
            }
        }

        internal static TouchMessageBox CreateForPreview()
        {
            return new TouchMessageBox(
                "DỮ LIỆU ĐÃ THAY ĐỔI, BẠN CÓ MUỐN THOÁT KHÔNG?\nMọi thay đổi chưa lưu sẽ bị bỏ qua nếu bạn chọn Có.",
                "Xác nhận",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2);
        }

        public void Preview(string option)
        {
            Size sz;
            if (TouchModeRunner.ParsePreviewSize(option, out sz))
            {
                WindowState = FormWindowState.Normal;
                Size = sz;
                PerformLayout();
            }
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
