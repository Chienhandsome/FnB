using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Form thêm/sửa khách hàng POS cảm ứng (khach-hang-tru-diem.md §3, bố cục goc-form-khach.jpg):
    /// đủ 15 trường như CustomerEditDialog desktop, mỗi ô có nút bàn phím chữ/số/lịch/chọn danh mục,
    /// nút LƯU, LƯU &amp; THOÁT, THOÁT (không Trước/Sau/Tạo mới/Sao chép/Xóa/Lưu &amp; Mới theo §5).
    /// Phần nạp dữ liệu, cấu hình, nhập chạm và lưu qua CustomerService nằm ở TouchCustomerEditDialog.Actions.cs.
    /// </summary>
    internal sealed partial class TouchCustomerEditDialog : BaseForm, IScreenPreview
    {
        internal static Func<string, string> PromptOverrideForTest { get; set; }

        private readonly UserSession _session;
        private readonly CustomerService _service;
        private readonly bool _readOnly;
        private readonly bool _built;

        private CustomerRow _row;
        private bool _isNew;
        private bool _loading;
        private bool _loadFailed;
        private string _original = "";

        private List<LookupItem> _groups = new List<LookupItem>();
        private List<LookupItem> _employees = new List<LookupItem>();
        private List<LookupItem> _provinces = new List<LookupItem>();
        private List<LookupItem> _prepaidCards = new List<LookupItem>();

        private string _selectedGroupId;
        private string _selectedEmployeeId;
        private string _selectedProvinceId;
        private string _selectedPrepaidCardId;
        private int _selectedPriceType;
        private DateTime? _birthday;

        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label { Text = "KHÁCH HÀNG" };

        private readonly Label _lblCode = new Label { Text = "MÃ KHÁCH *" };
        private readonly TextBox _txtCode = new TextBox { MaxLength = CustomerText.MaxTextLength };
        private readonly TouchButton _btnCodeKb = new TouchButton { Glyph = TouchGlyphKind.Keyboard, PreventFocus = true };

        private readonly Label _lblName = new Label { Text = "TÊN KHÁCH HÀNG *" };
        private readonly TextBox _txtName = new TextBox { MaxLength = CustomerText.MaxTextLength };
        private readonly TouchButton _btnNameKb = new TouchButton { Glyph = TouchGlyphKind.Keyboard, PreventFocus = true };

        private readonly Label _lblGroup = new Label { Text = "NHÓM KHÁCH HÀNG" };
        private readonly TextBox _txtGroup = new TextBox { ReadOnly = true };
        private readonly TouchButton _btnGroupPick = new TouchButton { Text = "Chọn" };

        private readonly Label _lblAddress = new Label { Text = "ĐỊA CHỈ" };
        private readonly TextBox _txtAddress = new TextBox { MaxLength = CustomerText.MaxTextLength };
        private readonly TouchButton _btnAddressKb = new TouchButton { Glyph = TouchGlyphKind.Keyboard, PreventFocus = true };

        private readonly Label _lblPhone = new Label { Text = "ĐIỆN THOẠI" };
        private readonly TextBox _txtPhone = new TextBox { MaxLength = CustomerText.MaxTextLength };
        private readonly TouchButton _btnPhoneKb = new TouchButton { Glyph = TouchGlyphKind.Keyboard, PreventFocus = true };

        private readonly Label _lblEmail = new Label { Text = "EMAIL" };
        private readonly TextBox _txtEmail = new TextBox { MaxLength = CustomerText.MaxTextLength };
        private readonly TouchButton _btnEmailKb = new TouchButton { Glyph = TouchGlyphKind.Keyboard, PreventFocus = true };

        private readonly Label _lblTaxCode = new Label { Text = "MÃ SỐ THUẾ" };
        private readonly TextBox _txtTaxCode = new TextBox { MaxLength = CustomerText.MaxTextLength };
        private readonly TouchButton _btnTaxCodeKb = new TouchButton { Glyph = TouchGlyphKind.Keyboard, PreventFocus = true };

        private readonly Label _lblEmployee = new Label { Text = "NHÂN VIÊN" };
        private readonly TextBox _txtEmployee = new TextBox { ReadOnly = true };
        private readonly TouchButton _btnEmployeePick = new TouchButton { Text = "Chọn" };

        private readonly Label _lblPoints = new Label { Text = "ĐIỂM TÍCH LŨY BAN ĐẦU" };
        private readonly TextBox _txtPoints = new TextBox { TextAlign = HorizontalAlignment.Right, MaxLength = 15 };
        private readonly TouchButton _btnPointsNum = new TouchButton { Text = "123", PreventFocus = true };

        private readonly Label _lblBirthday = new Label { Text = "NGÀY THÀNH LẬP/SINH NHẬT" };
        private readonly TextBox _txtBirthday = new TextBox { ReadOnly = true };
        private readonly TouchButton _btnBirthdayPick = new TouchButton { Text = "Ngày" };
        private readonly TouchButton _btnBirthdayClear = new TouchButton { Text = "X" };

        private readonly Label _lblProvince = new Label { Text = "TỈNH THÀNH" };
        private readonly TextBox _txtProvince = new TextBox { ReadOnly = true };
        private readonly TouchButton _btnProvincePick = new TouchButton { Text = "Chọn" };

        private readonly Label _lblFacebook = new Label { Text = "FACEBOOK" };
        private readonly TextBox _txtFacebook = new TextBox { MaxLength = CustomerText.MaxTextLength };
        private readonly TouchButton _btnFacebookKb = new TouchButton { Glyph = TouchGlyphKind.Keyboard, PreventFocus = true };

        private readonly Label _lblPriceType = new Label { Text = "GIÁ BÁN" };
        private readonly TextBox _txtPriceType = new TextBox { ReadOnly = true };
        private readonly TouchButton _btnPriceTypePick = new TouchButton { Text = "Chọn" };

        private readonly Label _lblPrepaidCard = new Label { Text = "THẺ TRẢ TRƯỚC" };
        private readonly TextBox _txtPrepaidCard = new TextBox { ReadOnly = true };
        private readonly TouchButton _btnPrepaidCardPick = new TouchButton { Text = "Chọn" };

        private readonly Label _lblNote = new Label { Text = "GHI CHÚ" };
        private readonly TextBox _txtNote = new TextBox { MaxLength = CustomerText.MaxTextLength };
        private readonly TouchButton _btnNoteKb = new TouchButton { Glyph = TouchGlyphKind.Keyboard, PreventFocus = true };

        private readonly Label _lblError = new Label();
        private readonly TouchButton _btnSave = new TouchButton { Text = "LƯU" };
        private readonly TouchButton _btnSaveClose = new TouchButton { Text = "LƯU & THOÁT" };
        private readonly TouchButton _btnExit = new TouchButton { Text = "THOÁT" };

        private readonly Font _titleFont;
        private readonly Font _labelFont;
        private readonly Font _inputFont;
        private readonly Font _helperBtnFont;
        private readonly Font _bottomBtnFont;
        private readonly Font _errorFont;

        public string SavedId { get; private set; }
        internal bool SuppressPopup { get; set; }
        internal string LastErrorForTest { get; private set; }
        internal bool IsReadOnlyForTest { get { return _readOnly; } }

        internal TextBox CodeBoxForTest { get { return _txtCode; } }
        internal TextBox NameBoxForTest { get { return _txtName; } }
        internal TextBox GroupBoxForTest { get { return _txtGroup; } }
        internal TextBox AddressBoxForTest { get { return _txtAddress; } }
        internal TextBox PhoneBoxForTest { get { return _txtPhone; } }
        internal TextBox EmailBoxForTest { get { return _txtEmail; } }
        internal TextBox TaxCodeBoxForTest { get { return _txtTaxCode; } }
        internal TextBox EmployeeBoxForTest { get { return _txtEmployee; } }
        internal TextBox PointsBoxForTest { get { return _txtPoints; } }
        internal TextBox BirthdayBoxForTest { get { return _txtBirthday; } }
        internal TextBox ProvinceBoxForTest { get { return _txtProvince; } }
        internal TextBox FacebookBoxForTest { get { return _txtFacebook; } }
        internal TextBox PriceTypeBoxForTest { get { return _txtPriceType; } }
        internal TextBox PrepaidCardBoxForTest { get { return _txtPrepaidCard; } }
        internal TextBox NoteBoxForTest { get { return _txtNote; } }
        internal TouchButton PriceTypePickButtonForTest { get { return _btnPriceTypePick; } }
        internal TouchButton PrepaidCardPickButtonForTest { get { return _btnPrepaidCardPick; } }
        internal TouchButton PointsNumButtonForTest { get { return _btnPointsNum; } }
        internal TouchButton SaveButtonForTest { get { return _btnSave; } }
        internal TouchButton SaveCloseButtonForTest { get { return _btnSaveClose; } }
        internal TouchButton ExitButtonForTest { get { return _btnExit; } }
        internal Label ErrorLabelForTest { get { return _lblError; } }

        public TouchCustomerEditDialog(UserSession session, string customerId)
        {
            if (session == null)
                throw new ArgumentNullException("session");
            _session = session;
            _service = new CustomerService(_session);
            _isNew = string.IsNullOrEmpty(customerId);
            _readOnly = _isNew ? !_service.CanAdd() : !_service.CanEdit();

            Text = _isNew ? "KHÁCH HÀNG - THÊM MỚI" : "KHÁCH HÀNG - CHỈNH SỬA";
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.PayBackground;

            _titleFont = TouchPalette.CreateHeadingFont(2.5f, FontStyle.Bold);
            _labelFont = TouchPalette.CreateHeadingFont(-0.5f, FontStyle.Bold);
            _inputFont = TouchPalette.CreateBodyFont(1.5f, FontStyle.Regular);
            _helperBtnFont = TouchPalette.CreateHeadingFont(-1f, FontStyle.Bold);
            _bottomBtnFont = TouchPalette.CreateHeadingFont(1.5f, FontStyle.Bold);
            _errorFont = TouchPalette.CreateBodyFont(0f, FontStyle.Bold);

            BuildControls();
            LoadLookups();
            if (_isNew)
                InitNewRecord();
            else
                LoadExistingRecord(customerId);

            ApplyPermissionsAndConfig();
            WireEvents();
            _original = Snapshot();
            UpdateButtons();
            _built = true;
            PerformLayout();

            Shown += delegate
            {
                if (_loadFailed)
                {
                    if (!SuppressPopup)
                        Msg.Error(this, "Khách hàng không còn tồn tại.");
                    Close();
                    return;
                }
                if (!_readOnly)
                    _txtName.Focus();
            };
        }

        public static string Ask(IWin32Window owner, UserSession session, string customerId, bool suppressPopup = false)
        {
            if (PromptOverrideForTest != null)
                return PromptOverrideForTest(customerId);
            if (suppressPopup)
                return null;
            using (var dlg = new TouchCustomerEditDialog(session, customerId))
            {
                dlg.ShowDialog(owner);
                return dlg.SavedId;
            }
        }

        public static TouchCustomerEditDialog CreateForPreview(UserSession session)
        {
            var dlg = new TouchCustomerEditDialog(session, null);
            dlg.SuppressPopup = true;
            dlg.WindowState = FormWindowState.Normal;
            dlg.Size = new Size(1366, 768);
            return dlg;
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

        private void BuildControls()
        {
            _header.BackColor = TouchPalette.PayHeaderBack;
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.PayHeaderBack;
            _lblTitle.TextAlign = ContentAlignment.MiddleLeft;
            _lblTitle.AutoEllipsis = true;
            _header.Controls.Add(_lblTitle);

            Label[] labels =
            {
                _lblCode, _lblName, _lblGroup, _lblAddress, _lblPhone, _lblEmail, _lblTaxCode,
                _lblEmployee, _lblPoints, _lblBirthday, _lblProvince, _lblFacebook,
                _lblPriceType, _lblPrepaidCard, _lblNote
            };
            for (int i = 0; i < labels.Length; i++)
            {
                labels[i].Font = _labelFont;
                labels[i].ForeColor = TouchPalette.TextLight;
                labels[i].BackColor = TouchPalette.PayBackground;
                labels[i].TextAlign = ContentAlignment.MiddleLeft;
                labels[i].AutoEllipsis = true;
                Controls.Add(labels[i]);
            }

            TextBox[] boxes =
            {
                _txtCode, _txtName, _txtGroup, _txtAddress, _txtPhone, _txtEmail, _txtTaxCode,
                _txtEmployee, _txtPoints, _txtBirthday, _txtProvince, _txtFacebook,
                _txtPriceType, _txtPrepaidCard, _txtNote
            };
            for (int i = 0; i < boxes.Length; i++)
            {
                boxes[i].Font = _inputFont;
                boxes[i].BackColor = TouchPalette.InputSurface;
                boxes[i].ForeColor = TouchPalette.TextDark;
                Controls.Add(boxes[i]);
            }

            TouchButton[] helpers =
            {
                _btnCodeKb, _btnNameKb, _btnGroupPick, _btnAddressKb, _btnPhoneKb, _btnEmailKb, _btnTaxCodeKb,
                _btnEmployeePick, _btnPointsNum, _btnBirthdayPick, _btnBirthdayClear, _btnProvincePick,
                _btnFacebookKb, _btnPriceTypePick, _btnPrepaidCardPick, _btnNoteKb
            };
            for (int i = 0; i < helpers.Length; i++)
            {
                helpers[i].Font = _helperBtnFont;
                helpers[i].FillColor = helpers[i] == _btnBirthdayClear
                    ? TouchPalette.PayPrepaidClearBack
                    : TouchPalette.NumpadKeyBack;
                helpers[i].ForeColor = TouchPalette.TextLight;
                Controls.Add(helpers[i]);
            }

            _lblError.Font = _errorFont;
            _lblError.ForeColor = TouchPalette.LoginErrorFore;
            _lblError.BackColor = TouchPalette.PayBackground;
            _lblError.TextAlign = ContentAlignment.MiddleLeft;
            _lblError.AutoEllipsis = true;

            SetupBottomBtn(_btnSave, TouchPalette.PayDenomBack);
            SetupBottomBtn(_btnSaveClose, TouchPalette.SuccessButtonBack);
            SetupBottomBtn(_btnExit, TouchPalette.PayCancelBack);

            Controls.AddRange(new Control[] { _header, _lblError, _btnSave, _btnSaveClose, _btnExit });
        }

        private void SetupBottomBtn(TouchButton btn, Color fill)
        {
            btn.Font = _bottomBtnFont;
            btn.FillColor = fill;
            btn.ForeColor = TouchPalette.TextLight;
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (!_built || w < 500 || h < 420)
                return;

            float s = DeviceDpi / 96f;
            int pad = Math.Max(8, (int)(12 * s));
            int gap = Math.Max(4, (int)(6 * s));
            int headerH = Math.Max(36, Math.Min((int)(46 * s), h * 6 / 100));
            _header.SetBounds(0, 0, w, headerH);
            _lblTitle.SetBounds(pad, 0, Math.Max(80, w - pad * 2), headerH);

            int bottomH = Math.Max(42, Math.Min((int)(50 * s), h * 7 / 100));
            int bottomY = h - pad - bottomH;
            int btnW = Math.Max((int)(120 * s), (w - pad * 2) * 14 / 100);
            _btnExit.SetBounds(w - pad - btnW, bottomY, btnW, bottomH);
            _btnSaveClose.SetBounds(_btnExit.Left - gap - btnW, bottomY, btnW, bottomH);
            _btnSave.SetBounds(_btnSaveClose.Left - gap - btnW, bottomY, btnW, bottomH);

            int errH = Math.Max(20, (int)(22 * s));
            int errY = bottomY - errH - gap;
            _lblError.SetBounds(pad, errY, Math.Max(100, w - pad * 2), errH);

            int rowsTop = headerH + pad;
            int rowsH = Math.Max(240, errY - rowsTop - gap);
            const int rowCount = 12;
            float rowStep = (rowsH - gap * (rowCount - 1)) / (float)rowCount;

            int innerW = w - pad * 2;
            int capW = Math.Max((int)(180 * s), innerW * 18 / 100);
            int helperW = Math.Max(44, (int)(54 * s));
            int rightAreaX = pad + capW + gap;
            int rightAreaW = Math.Max(200, innerW - capW - gap);

            LayoutSingleRow(0, rowsTop, rowStep, gap, pad, capW, rightAreaX, Math.Min((int)(340 * s), rightAreaW), helperW, _lblCode, _txtCode, _btnCodeKb);
            LayoutSingleRow(1, rowsTop, rowStep, gap, pad, capW, rightAreaX, rightAreaW, helperW, _lblName, _txtName, _btnNameKb);
            LayoutSingleRow(2, rowsTop, rowStep, gap, pad, capW, rightAreaX, rightAreaW, helperW, _lblGroup, _txtGroup, _btnGroupPick);
            LayoutSingleRow(3, rowsTop, rowStep, gap, pad, capW, rightAreaX, rightAreaW, helperW, _lblAddress, _txtAddress, _btnAddressKb);
            LayoutSingleRow(4, rowsTop, rowStep, gap, pad, capW, rightAreaX, rightAreaW, helperW, _lblPhone, _txtPhone, _btnPhoneKb);
            LayoutSplitRow(5, rowsTop, rowStep, gap, pad, capW, rightAreaX, rightAreaW, helperW, _lblEmail, _txtEmail, _btnEmailKb, _lblTaxCode, _txtTaxCode, _btnTaxCodeKb, null);
            LayoutSingleRow(6, rowsTop, rowStep, gap, pad, capW, rightAreaX, rightAreaW, helperW, _lblEmployee, _txtEmployee, _btnEmployeePick);
            LayoutSplitRow(7, rowsTop, rowStep, gap, pad, capW, rightAreaX, rightAreaW, helperW, _lblPoints, _txtPoints, _btnPointsNum, _lblBirthday, _txtBirthday, _btnBirthdayPick, _btnBirthdayClear);
            LayoutSingleRow(8, rowsTop, rowStep, gap, pad, capW, rightAreaX, rightAreaW, helperW, _lblProvince, _txtProvince, _btnProvincePick);
            LayoutSingleRow(9, rowsTop, rowStep, gap, pad, capW, rightAreaX, rightAreaW, helperW, _lblFacebook, _txtFacebook, _btnFacebookKb);
            LayoutSplitRow(10, rowsTop, rowStep, gap, pad, capW, rightAreaX, rightAreaW, helperW, _lblPriceType, _txtPriceType, _btnPriceTypePick, _lblPrepaidCard, _txtPrepaidCard, _btnPrepaidCardPick, null);
            LayoutSingleRow(11, rowsTop, rowStep, gap, pad, capW, rightAreaX, rightAreaW, helperW, _lblNote, _txtNote, _btnNoteKb);
        }

        private static void LayoutSingleRow(
            int rowIndex, int top, float rowStep, int gap, int pad, int capW, int areaX, int areaW, int helperW,
            Label lbl, TextBox box, TouchButton helper)
        {
            int y = top + (int)Math.Round(rowIndex * (rowStep + gap));
            int rh = Math.Max(26, (int)Math.Round(rowStep));
            lbl.SetBounds(pad, y, capW, rh);
            int boxW = Math.Max(60, areaW - helperW - gap);
            int boxH = Math.Min(rh, Math.Max(box.PreferredHeight, rh - 4));
            box.SetBounds(areaX, y + (rh - boxH) / 2, boxW, boxH);
            helper.SetBounds(areaX + boxW + gap, y, helperW, rh);
        }

        private static void LayoutSplitRow(
            int rowIndex, int top, float rowStep, int gap, int pad, int capW, int areaX, int areaW, int helperW,
            Label leftLbl, TextBox leftBox, TouchButton leftBtn,
            Label rightLbl, TextBox rightBox, TouchButton rightBtn, TouchButton rightClearBtn)
        {
            int y = top + (int)Math.Round(rowIndex * (rowStep + gap));
            int rh = Math.Max(26, (int)Math.Round(rowStep));

            int leftAreaW = Math.Max(140, areaW * 38 / 100);
            int rightStart = areaX + leftAreaW + gap * 2;
            int rightCapW = Math.Max(120, areaW * 22 / 100);
            int rightBoxX = rightStart + rightCapW + gap;
            int rightAvailW = Math.Max(100, areaX + areaW - rightBoxX);

            leftLbl.SetBounds(pad, y, capW, rh);
            int lBoxW = Math.Max(60, leftAreaW - helperW - gap);
            int lBoxH = Math.Min(rh, Math.Max(leftBox.PreferredHeight, rh - 4));
            leftBox.SetBounds(areaX, y + (rh - lBoxH) / 2, lBoxW, lBoxH);
            leftBtn.SetBounds(areaX + lBoxW + gap, y, helperW, rh);

            rightLbl.SetBounds(rightStart, y, rightCapW, rh);
            int clearW = rightClearBtn != null && rightClearBtn.Visible ? Math.Max(34, helperW * 70 / 100) : 0;
            int rBoxW = Math.Max(60, rightAvailW - helperW - gap - (clearW > 0 ? clearW + gap : 0));
            int rBoxH = Math.Min(rh, Math.Max(rightBox.PreferredHeight, rh - 4));
            rightBox.SetBounds(rightBoxX, y + (rh - rBoxH) / 2, rBoxW, rBoxH);
            rightBtn.SetBounds(rightBoxX + rBoxW + gap, y, helperW, rh);
            if (rightClearBtn != null && clearW > 0)
                rightClearBtn.SetBounds(rightBtn.Right + gap, y, clearW, rh);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _labelFont.Dispose();
                _inputFont.Dispose();
                _helperBtnFont.Dispose();
                _bottomBtnFont.Dispose();
                _errorFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
