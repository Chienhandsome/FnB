using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Media;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Hộp thông báo tự vẽ theo theme (docs/specs/style-st3.md). Giữ hành vi hộp Windows: nút mặc định nhận Enter,
    /// hộp OK đóng bằng Esc/✕ trả OK, hộp Có/Không không đóng được bằng Esc/✕, hộp Có/Không/Hủy bỏ trả Cancel,
    /// Ctrl+C chép nội dung, phím Y/N chọn Có/Không.
    /// </summary>
    internal sealed class ThemedMessageDialog : ThemedDialog
    {
        private const int MinWidth = 380;
        private const int MaxTextWidth = 480;
        private const int IconSize = 40;
        private const int Pad = 20;

        private readonly string _text;
        private readonly MessageBoxButtons _kind;
        private readonly MessageBoxIcon _iconKind;
        private readonly List<FlatButton> _choices = new List<FlatButton>();
        private readonly FlatButton _default;
        private readonly Panel _scroll = new Panel { AutoScroll = true };
        private readonly Label _message = new Label { AutoSize = false, UseMnemonic = false, UseCompatibleTextRendering = true };
        private readonly Panel _icon = new Panel();
        private readonly bool _customButtons;
        private bool _chosen;

        public ThemedMessageDialog(string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon,
            MessageBoxDefaultButton defaultButton)
            : base(caption, "", MinWidth, 200)
        {
            _text = text ?? "";
            _kind = buttons;
            _iconKind = icon;
            float s = Dpi;
            ControlBox = buttons != MessageBoxButtons.YesNo;
            AccessibleRole = AccessibleRole.Alert;

            // Hàng nút xếp phải sang trái nên thêm theo thứ tự ngược với thứ tự nhìn thấy.
            switch (buttons)
            {
                case MessageBoxButtons.OK:
                    _choices.Add(Choice("OK", DialogResult.OK));
                    break;
                case MessageBoxButtons.YesNo:
                    _choices.Insert(0, Choice("Không", DialogResult.No));
                    _choices.Insert(0, Choice("Có", DialogResult.Yes));
                    break;
                case MessageBoxButtons.YesNoCancel:
                    _choices.Insert(0, Choice("Hủy bỏ", DialogResult.Cancel));
                    _choices.Insert(0, Choice("Không", DialogResult.No));
                    _choices.Insert(0, Choice("Có", DialogResult.Yes));
                    break;
                default:
                    throw new NotSupportedException("Bộ nút chưa hỗ trợ: " + buttons);
            }
            for (int i = 0; i < _choices.Count; i++)
                _choices[i].TabIndex = i;
            int def = defaultButton == MessageBoxDefaultButton.Button3 ? 2
                : defaultButton == MessageBoxDefaultButton.Button2 ? 1 : 0;
            _default = _choices[Math.Min(def, _choices.Count - 1)];
            AcceptButton = _default;

            BuildBody(s, caption);
        }

        /// <summary>Hộp cảnh báo theo theme với nhãn nút tùy chỉnh (1 nút đóng hoặc 1 nút chính + 1 nút đóng).</summary>
        public ThemedMessageDialog(
            string text,
            string caption,
            MessageBoxIcon icon,
            string primaryButtonText,
            string closeButtonText)
            : base(caption, "", MinWidth, 200)
        {
            _text = text ?? "";
            _kind = MessageBoxButtons.OKCancel;
            _iconKind = icon;
            _customButtons = true;
            float s = Dpi;
            ControlBox = true;
            AccessibleRole = AccessibleRole.Alert;

            string closeText = string.IsNullOrWhiteSpace(closeButtonText) ? "Đóng" : closeButtonText.Trim();
            FlatButton btnClose = Choice(closeText, DialogResult.Cancel);
            _choices.Insert(0, btnClose);
            if (!string.IsNullOrWhiteSpace(primaryButtonText))
            {
                FlatButton btnPrimary = AddButton(primaryButtonText.Trim(), "primary", delegate
                {
                    _chosen = true;
                    DialogResult = DialogResult.OK;
                    Close();
                });
                _choices.Insert(0, btnPrimary);
            }
            for (int i = 0; i < _choices.Count; i++)
                _choices[i].TabIndex = i;
            _default = _choices[0];
            AcceptButton = _default;
            CancelButton = btnClose;

            BuildBody(s, caption);
        }

        /// <summary>Selftest/script đọc: các nút theo thứ tự nhìn thấy từ trái sang.</summary>
        internal IList<FlatButton> Choices
        {
            get { return _choices; }
        }

        internal FlatButton DefaultChoice
        {
            get { return _default; }
        }

        internal Control ScrollArea
        {
            get { return _scroll; }
        }

        private FlatButton Choice(string text, DialogResult result)
        {
            return AddButton(text, null, delegate
            {
                _chosen = true;
                DialogResult = result;
                Close();
            });
        }

        private void BuildBody(float s, string caption)
        {
            _message.Font = AppFonts.Body(10.5f);
            _message.Text = _text;
            bool hasIcon = _iconKind != MessageBoxIcon.None;
            int iconSpace = hasIcon ? (int)((IconSize + 14) * s) : 0;
            int pad = (int)(Pad * s);

            Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
            int maxText = Math.Min((int)(MaxTextWidth * s), area.Width - pad * 2 - iconSpace - (int)(40 * s));
            Size natural = Measure(maxText);
            int width = Math.Max((int)(MinWidth * s), natural.Width + iconSpace + pad * 2);
            // Tiêu đề dài (tên chức năng) không bị cắt.
            using (var titleFont = AppFonts.Body(12f))
                width = Math.Max(width, TextRenderer.MeasureText(caption ?? "", titleFont).Width + (int)(40 * s));
            width = Math.Min(width, area.Width - (int)(20 * s));

            int textWidth = width - iconSpace - pad * 2;
            int textHeight = Measure(textWidth).Height + (int)(4 * s);
            int bodyHeight = Math.Max(textHeight, hasIcon ? (int)(IconSize * s) : 0) + pad * 2;
            // Chừa chỗ cho tiêu đề, chân hộp và viền cửa sổ.
            int maxBody = area.Height - (int)(180 * s);
            bool overflow = bodyHeight > maxBody;
            if (overflow)
            {
                bodyHeight = maxBody;
                textWidth -= SystemInformation.VerticalScrollBarWidth;
                textHeight = Measure(textWidth).Height + (int)(4 * s);
            }
            FitBody((int)Math.Ceiling(width / s), (int)Math.Ceiling(bodyHeight / s));

            Body.Padding = new Padding(0);
            if (hasIcon)
            {
                _icon.SetBounds(pad, pad, (int)(IconSize * s), (int)(IconSize * s));
                _icon.Paint += PaintIcon;
                Body.Controls.Add(_icon);
            }
            _scroll.SetBounds(pad + iconSpace, pad, ClientSize.Width - pad * 2 - iconSpace, bodyHeight - pad * 2);
            // Chữ một dòng thì canh giữa theo biểu tượng.
            int top = Math.Max(0, ((hasIcon ? (int)(IconSize * s) : 0) - textHeight) / 2);
            _message.SetBounds(0, overflow ? 0 : top, textWidth, textHeight);
            _scroll.Controls.Add(_message);
            Body.Controls.Add(_scroll);
        }

        private Size Measure(int width)
        {
            // Đo bằng chính nhãn (GDI+) để khớp cách nó vẽ, kể cả đường dẫn dài không có khoảng trắng.
            Size size = _message.GetPreferredSize(new Size(width, 0));
            return new Size(Math.Min(width, size.Width + 4), size.Height);
        }

        private void PaintIcon(object sender, PaintEventArgs e)
        {
            ThemeTokens t = ThemeManager.Current;
            float s = Dpi;
            bool danger = _iconKind == MessageBoxIcon.Warning || _iconKind == MessageBoxIcon.Error;
            string glyph = _iconKind == MessageBoxIcon.Warning ? "!"
                : _iconKind == MessageBoxIcon.Error ? "✕"
                : _iconKind == MessageBoxIcon.Question ? "?" : "i";
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(1, 1, _icon.Width - 3, _icon.Height - 3);
            using (var back = new SolidBrush(danger ? t.Danger : t.Primary))
                e.Graphics.FillEllipse(back, r);
            using (var font = AppFonts.Bold(18f * s * 96f / DeviceDpi))
            using (var fore = new SolidBrush(t.OnPrimary))
            using (var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                e.Graphics.DrawString(glyph, font, fore, r, center);
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            _message.ForeColor = ThemeManager.Current.Text;
            _icon.Invalidate();
        }

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            // WM_CHANGEUISTATE, bỏ cờ ẩn khung tiêu điểm để thấy nút nào nhận Enter.
            SendMessage(Handle, 0x127, (IntPtr)(2 | (1 << 16)), IntPtr.Zero);
            ActiveControl = _default;
            _default.Focus();
            Invalidate(true);
            if (_iconKind == MessageBoxIcon.Error)
                SystemSounds.Hand.Play();
            else if (_iconKind == MessageBoxIcon.Warning)
                SystemSounds.Exclamation.Play();
            else if (_iconKind == MessageBoxIcon.Information)
                SystemSounds.Asterisk.Play();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                if (_kind != MessageBoxButtons.YesNo)
                    Close();
                return true;
            }
            if (keyData == (Keys.Control | Keys.C) || keyData == (Keys.Control | Keys.Insert))
            {
                CopyToClipboard();
                return true;
            }
            if (!_customButtons && _kind != MessageBoxButtons.OK && (keyData == Keys.Y || keyData == Keys.N))
            {
                _choices[keyData == Keys.Y ? 0 : 1].PerformClick();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        internal string CopyText()
        {
            const string line = "---------------------------";
            var sb = new StringBuilder();
            sb.AppendLine(line).AppendLine(Text).AppendLine(line).AppendLine(_text).AppendLine(line);
            return sb.ToString();
        }

        private void CopyToClipboard()
        {
            try
            {
                Clipboard.SetText(CopyText());
            }
            catch (ExternalException)
            {
                // Clipboard đang bị chương trình khác giữ: bỏ qua như hộp Windows.
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_chosen && e.CloseReason == CloseReason.UserClosing)
            {
                if (_kind == MessageBoxButtons.YesNo)
                    e.Cancel = true;
                else
                    DialogResult = _kind == MessageBoxButtons.OK ? DialogResult.OK : DialogResult.Cancel;
            }
            base.OnFormClosing(e);
        }

        /// <summary>Chỉ dùng cho --render-screen: hộp mẫu Có/Không/Hủy bỏ, nội dung nhiều dòng.</summary>
        internal static ThemedMessageDialog CreateForPreview()
        {
            return new ThemedMessageDialog("Dữ liệu đã thay đổi. Bạn có muốn lưu lại không?\nDòng 2: phiếu PN26/00001\nDòng 3: tổng 1.250.000",
                "Xác nhận", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1);
        }

        /// <summary>Mở hộp theo chủ đang có; chủ rỗng hoặc đã đóng thì hiện giữa màn hình.</summary>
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
            using (var dialog = new ThemedMessageDialog(text, caption, buttons, icon, defaultButton))
            {
                if (owner == null && Form.ActiveForm == null)
                {
                    dialog.StartPosition = FormStartPosition.CenterScreen;
                    dialog.ShowInTaskbar = true;
                }
                return owner == null ? dialog.ShowDialog() : dialog.ShowDialog(owner);
            }
        }
    }
}
