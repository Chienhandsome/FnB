using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Bố cục: desktop theo ảnh mẫu Kivaro (682 điểm ngang); cảm ứng trải ngang, ba hàng ô để chừa chỗ bàn phím ảo.
    /// </summary>
    internal sealed partial class RegisterForm
    {
        private const int DesktopWidth = 682, DeclareHeight = 614, StatusHeight = 400;

        private float Scale96 { get { return DeviceDpi / 96f; } }

        private void ResizeForView()
        {
            if (_touch)
                return;
            float s = Scale96;
            var size = new Size((int)(DesktopWidth * s), (int)((_view == View.Declare ? DeclareHeight : StatusHeight) * s));
            if (size == Size)
                return;
            // Đổi chiều cao quanh tâm để cửa sổ không nhảy chỗ khi chuyển trạng thái.
            Point center = new Point(Left + Width / 2, Top + Height / 2);
            Size = size;
            if (IsHandleCreated)
                Location = new Point(center.X - Width / 2, center.Y - Height / 2);
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (!_built)
                return;
            float s = Scale96;
            if (_touch)
                LayoutTouch(s);
            else
                LayoutDesktop(s);
        }

        private void LayoutHeader(float s, int height)
        {
            _header.SetBounds(0, 0, ClientSize.Width, height);
            int icon = (int)(28 * s);
            _headerIcon.SetBounds((int)(24 * s), (height - icon) / 2, icon, icon);
            _title.SetBounds((int)(66 * s), 0, ClientSize.Width - (int)(70 * s), height);
        }

        // ------------------------------------------------------------------ desktop

        private void LayoutDesktop(float s)
        {
            int left = (int)(25 * s), full = ClientSize.Width - left * 2;
            int half = (full - (int)(16 * s)) / 2, right = left + full - half;
            LayoutHeader(s, (int)(65 * s));
            int buttonY = ClientSize.Height - (int)(61 * s);
            LayoutButtons(left, full, buttonY, (int)(33 * s), (int)(104 * s), (int)(128 * s), (int)(8 * s));
            _error.SetBounds(left, buttonY - (int)(38 * s), full, (int)(34 * s));
            _error.TextAlign = ContentAlignment.BottomLeft;
            if (_view != View.Declare)
            {
                LayoutStatus(s, left, full, (int)(65 * s), buttonY - (int)(40 * s));
                return;
            }
            _intro.SetBounds(left, (int)(73 * s), full, (int)(34 * s));
            _intro.TextAlign = ContentAlignment.MiddleLeft;
            int y = (int)(115 * s), step = (int)(64 * s);
            Place(RegistrationRules.Tax, left, y, half, s);
            _taxHint.SetBounds(right, y + (int)(18 * s), half, (int)(38 * s));
            _taxHint.TextAlign = ContentAlignment.MiddleLeft;
            Place(RegistrationRules.Shop, left, y += step, full, s);
            Place(RegistrationRules.Address, left, y += step, full, s);
            Place(RegistrationRules.Province, left, y += step, half, s);
            Place(RegistrationRules.Phone, right, y, half, s);
            Place(RegistrationRules.Contact, left, y += step, half, s);
            Place(RegistrationRules.Email, right, y, half, s);
            Place(RegistrationRules.MachineName, left, y += step, half, s);
            _note.SetBounds(left, y + (int)(54 * s), full, (int)(20 * s));
        }

        // ------------------------------------------------------------------ cảm ứng

        private void LayoutTouch(float s)
        {
            int w = ClientSize.Width, h = ClientSize.Height;
            int content = Math.Min(w - (int)(32 * s), (int)(1180 * s));
            int left = (w - content) / 2, gap = (int)(14 * s);
            int headerH = (int)(54 * s), buttonH = (int)(54 * s);
            bool typing = _keyboard.Visible;
            // Chỗ tối thiểu cho tiêu đề, ba hàng ô, dòng lỗi và nút; màn thấp hoặc 150% thì bỏ hai dòng chữ phụ trước.
            int free = h - headerH - buttonH - (int)(246 * s), texts = (int)(56 * s);
            int keyboardH = !typing ? 0
                : Math.Min(free, Math.Min(Math.Max((int)(200 * s), h * 34 / 100), Math.Max((int)(160 * s), free - texts)));
            bool roomy = free - keyboardH >= texts;
            LayoutHeader(s, headerH);
            _keyboard.SetBounds(left, h - keyboardH - (int)(6 * s), content, Math.Max(1, keyboardH));
            int buttonY = h - keyboardH - buttonH - (int)(16 * s);
            LayoutButtons(left, content, buttonY, buttonH, (int)(180 * s), (int)(200 * s), gap);
            _error.SetBounds(left, buttonY - (int)(32 * s), content, (int)(28 * s));
            _error.TextAlign = ContentAlignment.MiddleLeft;
            if (_view != View.Declare)
            {
                LayoutStatus(s * 1.2f, left, content, headerH, buttonY - (int)(34 * s));
                return;
            }
            int y = headerH + (int)(4 * s);
            // Kết quả tra mã số thuế hiện thay dòng giới thiệu, cạnh ô mã số thuế.
            _intro.SetBounds(left, y, content, roomy ? (int)(26 * s) : 0);
            _intro.TextAlign = _taxHint.TextAlign = ContentAlignment.MiddleLeft;
            _taxHint.Bounds = _intro.Bounds;
            _taxHint.BringToFront();
            y += roomy ? (int)(28 * s) : 0;
            int step = Math.Min((int)(78 * s), Math.Max((int)(65 * s), (buttonY - (int)(60 * s) - y) / 3));
            float f = s * 1.3f;
            int third = (content - gap * 2) / 3;
            int row = content - gap * 3, narrow = row * 165 / 1000, contact = row * 36 / 100;
            Place(RegistrationRules.Tax, left, y, third, f);
            Place(RegistrationRules.Shop, left + third + gap, y, content - third - gap, f);
            y += step;
            Place(RegistrationRules.Address, left, y, third * 2 + gap, f);
            Place(RegistrationRules.Province, left + (third + gap) * 2, y, third, f);
            y += step;
            Place(RegistrationRules.Phone, left, y, narrow, f);
            Place(RegistrationRules.Contact, left + narrow + gap, y, contact, f);
            int email = row - narrow * 2 - contact, x = left + narrow + contact + gap * 2;
            Place(RegistrationRules.Email, x, y, email, f);
            Place(RegistrationRules.MachineName, x + email + gap, y, narrow, f);
            _note.SetBounds(left, y + step, content, roomy ? (int)(26 * s) : 0);
        }

        // ------------------------------------------------------------------ dùng chung

        private void Place(string name, int x, int y, int width, float s)
        {
            Field f = Find(name);
            f.Label.SetBounds(x, y, width, (int)(20 * s));
            f.Box.SetBounds(x, y + (int)(21 * s), width, f.Box.Height);
        }

        private void LayoutStatus(float s, int left, int full, int top, int bottom)
        {
            int copyW = (int)(113 * s), rowH = Math.Max(_code.Height, (int)(33 * s));
            int codeY = _view == View.PasteKey ? top + (int)(38 * s) : bottom - rowH - (int)(8 * s);
            _codeLabel.SetBounds(left, codeY - (int)(22 * s), full, (int)(20 * s));
            _code.SetBounds(left, codeY + (rowH - _code.Height) / 2, full - copyW - (int)(8 * s), _code.Height);
            _copy.SetBounds(left + full - copyW, codeY, copyW, rowH);
            _heading.SetBounds(left, top + (int)(36 * s), full, (int)(36 * s));
            _detail.SetBounds(left, top + (int)(78 * s), full, Math.Max(1, codeY - (int)(24 * s) - top - (int)(78 * s)));
            int keyY = codeY + rowH + (int)(12 * s);
            _keyLabel.SetBounds(left, keyY, full, (int)(20 * s));
            _keyBox.SetBounds(left, keyY + (int)(22 * s), full, Math.Max((int)(40 * s), bottom - keyY - (int)(22 * s)));
        }

        private void LayoutButtons(int left, int full, int y, int height, int min, int primaryMin, int gap)
        {
            int primaryW = ButtonWidth(_primary, primaryMin);
            int secondW = ButtonWidth(_second, min);
            _primary.SetBounds(left + full - primaryW, y, primaryW, height);
            _second.SetBounds(_primary.Left - gap - secondW, y, secondW, height);
            _haveKey.SetBounds(left, y, ButtonWidth(_haveKey, min), height);
        }

        private int ButtonWidth(Control button, int min)
        {
            return Math.Max(min, TextRenderer.MeasureText(button.Text, _buttonFont).Width + (int)(24 * Scale96));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(KivaroPalette.FrameBorder))
                e.Graphics.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
        }

        /// <summary>--render-screen: size=1024x768, state=waiting|locked|active|paste|error|filled.</summary>
        public void Preview(string option)
        {
            Size size;
            if (Touch.TouchModeRunner.ParsePreviewSize(option, out size))
            {
                Size = size;
                return;
            }
            switch (option)
            {
                case "state=waiting":
                    ShowWaiting();
                    break;
                case "state=locked":
                    ShowWaiting();
                    _heading.Text = "Đang chờ Kivaro kích hoạt";
                    _heading.ForeColor = KivaroPalette.WaitText;
                    _detail.Text = "Kivaro đã nhận thông tin cửa hàng. Khi được kích hoạt, phần mềm tự mở khóa, không cần làm gì thêm.";
                    break;
                case "state=active":
                    ShowActivated(new KeyInfo { Valid = true, Customer = "Tiệm thử Shop", ExpiresUtc = new DateTime(2027, 12, 23, 10, 0, 0, DateTimeKind.Utc) });
                    break;
                case "state=paste":
                    OpenPasteKey();
                    SetError("Key không đúng. Kiểm tra lại đã chép đủ chưa.");
                    break;
                case "state=error":
                    _filling = true;
                    SetValue(RegistrationRules.Tax, "123");
                    _filling = false;
                    SetValue(RegistrationRules.Shop, "Tiệm thử Shop");
                    SetValue(RegistrationRules.Address, "12 Đường Thử, Phường Thử");
                    SetValue(RegistrationRules.Province, "Đắk Lắk");
                    SetValue(RegistrationRules.Phone, "0900000123");
                    _taxHint.Text = "Đã điền theo mã số thuế. Xem lại rồi thêm số điện thoại.";
                    Submit();
                    break;
            }
        }
    }
}
