using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Chế độ cảm ứng của màn Cấu hình (docs/specs/pos-cam-ung/man-dot-3.md §3): toàn màn hình, dòng to,
    /// bàn phím ảo hiện khi chạm ô chữ hoặc ô số. Mục, giá trị và cách ghi giữ nguyên.
    /// </summary>
    internal sealed partial class ConfigDialog
    {
        private float _touchScale = 1f;
        private TouchQwertyKeyboard _touchKeyboard;
        private TextBox _touchTarget;
        private Font _touchFont;

        private float PageScale
        {
            get { return Dpi * _touchScale; }
        }

        internal void UseTouchLayout()
        {
            float s = Dpi;
            _touchScale = 1.3f;
            _touchFont = new Font(Kazuko_FnB.Theme.ThemeManager.BodyFontName, 12.5f);

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = Screen.PrimaryScreen.Bounds;
            SetTitle("THIẾT LẬP CẤU HÌNH HỆ THỐNG");

            _groups.Font = _touchFont;
            _groups.Width = (int)(260 * s);
            _groups.ItemHeight = (int)(44 * s);
            _flow.Font = _touchFont;
            _search.Font = _touchFont;

            _save.Text = "CẬP NHẬT";
            FooterPanel.Height = (int)(76 * s);
            var exit = (Control)CancelButton;
            exit.Text = "THOÁT";
            foreach (Control button in new[] { exit, _save })
            {
                button.Font = _touchFont;
                button.Size = new Size((int)(200 * s), (int)(54 * s));
            }

            _pageWidth = Bounds.Width - _groups.Width - (int)(70 * s);
            // Bề ngang trang theo vùng thật sau khi bố trí (màn hình có thể khác Bounds ban đầu).
            _flow.SizeChanged += delegate
            {
                int width = _flow.ClientSize.Width - (int)(24 * s);
                if (width > 0 && Math.Abs(width - _pageWidth) > (int)(8 * s))
                {
                    _pageWidth = width;
                    ShowCurrent();
                }
            };

            _touchKeyboard = new TouchQwertyKeyboard { Dock = DockStyle.Bottom, Height = Math.Max((int)(220 * s), Bounds.Height * 36 / 100), Visible = false };
            _touchKeyboard.AttachTarget(delegate { return _touchTarget; });
            _touchKeyboard.CloseRequested += delegate { _touchKeyboard.Visible = false; };
            Controls.Add(_touchKeyboard);
            // Dock theo thứ tự ngược: đặt bàn phím ngay sau thân để nằm trên thanh nút.
            Controls.SetChildIndex(_touchKeyboard, 1);

            ShowCurrent();
        }

        /// <summary>Hộp con mở từ màn cảm ứng cũng ở cỡ cảm ứng.</summary>
        private void ScaleSubDialog(ThemedDialog dialog)
        {
            if (_touchScale > 1f)
                dialog.UseTouchScale();
        }

        private void HookTouchKeyboard(Control root)
        {
            if (_touchKeyboard == null)
                return;
            foreach (Control control in root.Controls)
            {
                var box = control as TextBox;
                if (box != null && !box.ReadOnly)
                {
                    box.Enter += delegate { ShowTouchKeyboard(box); };
                    box.Click += delegate { ShowTouchKeyboard(box); };
                }
                HookTouchKeyboard(control);
            }
        }

        private void ShowTouchKeyboard(TextBox box)
        {
            if (_building)
                return;
            _touchTarget = box;
            _touchKeyboard.Visible = true;
            _flow.ScrollControlIntoView(box);
        }
    }
}
