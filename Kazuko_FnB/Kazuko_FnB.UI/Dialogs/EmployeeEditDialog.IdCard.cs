using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Theme;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Nhóm giấy tờ của <see cref="EmployeeEditDialog"/> (docs/specs/quet-cccd-nhan-vien.md §2):
    /// Số CCCD, Ngày cấp, Ngày sinh, Giới tính và nút "Quét CCCD" (máy quét 2D giả lập bàn phím).
    /// CSDL chưa có cột thì không dựng nhóm này.
    /// </summary>
    internal sealed partial class EmployeeEditDialog
    {
        internal const string IdCardOverwriteQuestion = "Ghi đè Tên/Địa chỉ đang có bằng thông tin trên CCCD?";

        private readonly TextBox _idCard = new TextBox { MaxLength = 12 };
        private readonly DateBox _issueDate = new DateBox(true);
        private readonly DateBox _birthDate = new DateBox(true);
        private readonly ComboBox _gender = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private FlatButton _btnScan;
        private bool _idCardSupported;

        /// <summary>Selftest/tay: thay hộp quét, trả chuỗi QR (null = bỏ).</summary>
        internal Func<string> ScanInputForTest { get; set; }
        internal TextBox IdCardBoxForTest { get { return _idCard; } }
        internal DateBox BirthDateForTest { get { return _birthDate; } }
        internal DateBox IssueDateForTest { get { return _issueDate; } }
        internal ComboBox GenderComboForTest { get { return _gender; } }

        private void BuildIdCardRows(int leftPad, int labelW, int editX, int editW, int rowH, int step, ref int y, ref int tab)
        {
            _idCardSupported = _service.IdCardSupported;
            if (!_idCardSupported)
                return;
            float s = Dpi;
            int gap = (int)(8 * s);
            int firstW = (int)(150 * s);
            int lbl2W = Math.Max(TextRenderer.MeasureText("Ngày cấp", Font).Width, TextRenderer.MeasureText("Giới tính", Font).Width) + (int)(12 * s);
            int x2 = editX + firstW + (int)(12 * s);
            int edit2X = x2 + lbl2W + gap;

            PlaceRow("Số CCCD", _idCard, leftPad, y, labelW, editX, firstW, rowH, ref tab);
            PlaceRow("Ngày cấp", _issueDate, x2, y, lbl2W, edit2X, (int)(130 * s), rowH, ref tab);
            y += step;

            PlaceRow("Ngày sinh", _birthDate, leftPad, y, labelW, editX, firstW, rowH, ref tab);
            _gender.Items.AddRange(new object[] { "", "Nam", "Nữ" });
            PlaceRow("Giới tính", _gender, x2, y, lbl2W, edit2X, (int)(70 * s), rowH, ref tab);
            int btnW = (int)(110 * s);
            _btnScan = new FlatButton { Text = "Quét CCCD", Radius = (int)(6 * s) };
            _btnScan.SetBounds(Math.Max(edit2X + (int)(76 * s), editX + editW - btnW), y, btnW, rowH);
            _btnScan.TabIndex = tab++;
            _btnScan.Click += delegate { ScanIdCard(); };
            Body.Controls.Add(_btnScan);
            y += step;
        }

        private void BindIdCard()
        {
            if (!_idCardSupported)
                return;
            _idCard.Text = _row.IdCardNumber ?? "";
            SetDate(_birthDate, _row.BirthDate);
            SetDate(_issueDate, _row.IdCardIssueDate);
            _gender.SelectedIndex = _row.Gender == 1 ? 1 : _row.Gender == 0 ? 2 : 0;
        }

        private void ReadIdCardInto()
        {
            if (!_idCardSupported)
                return;
            _row.IdCardNumber = (_idCard.Text ?? "").Trim();
            _row.BirthDate = _birthDate.NullableValue;
            _row.IdCardIssueDate = _issueDate.NullableValue;
            _row.Gender = _gender.SelectedIndex == 1 ? 1 : _gender.SelectedIndex == 2 ? 0 : (int?)null;
        }

        private string IdCardSnapshot()
        {
            if (!_idCardSupported)
                return "";
            return _idCard.Text + "|" + DateKey(_birthDate.NullableValue)
                + "|" + DateKey(_issueDate.NullableValue) + "|" + _gender.SelectedIndex;
        }

        private void HookIdCardChanges(EventHandler onChanged)
        {
            _idCard.TextChanged += onChanged;
            _birthDate.ValueChanged += onChanged;
            _issueDate.ValueChanged += onChanged;
            _gender.SelectedIndexChanged += onChanged;
        }

        private void ApplyIdCardPermissions()
        {
            _idCard.ReadOnly = _readOnly;
            _birthDate.Enabled = !_readOnly;
            _issueDate.Enabled = !_readOnly;
            _gender.Enabled = !_readOnly;
            if (_btnScan != null)
                _btnScan.Visible = !_readOnly;
        }

        private void ScanIdCard()
        {
            string raw;
            if (ScanInputForTest != null)
                raw = ScanInputForTest();
            else
            {
                using (var dlg = new IdCardScanDialog())
                    raw = dlg.ShowDialog(this) == DialogResult.OK ? dlg.ScannedText : null;
            }
            if (raw == null)
                return;

            IdCardQrInfo info;
            if (!IdCardQrParser.TryParse(raw, out info))
            {
                ShowValidationError(IdCardQrParser.InvalidMessage);
                return;
            }

            bool nameDiffers = !string.IsNullOrWhiteSpace(_name.Text) && !string.Equals(_name.Text.Trim(), info.FullName, StringComparison.Ordinal);
            bool addrDiffers = !string.IsNullOrWhiteSpace(_address.Text) && !string.Equals(_address.Text.Trim(), info.Address, StringComparison.Ordinal);
            bool overwrite = true;
            if ((nameDiffers || addrDiffers) && !SuppressPopup)
                overwrite = Msg.Confirm(this, IdCardOverwriteQuestion);
            if (overwrite || string.IsNullOrWhiteSpace(_name.Text))
                _name.Text = info.FullName;
            if (overwrite || string.IsNullOrWhiteSpace(_address.Text))
                _address.Text = info.Address;

            _idCard.Text = info.Number;
            SetDate(_birthDate, info.BirthDate);
            SetDate(_issueDate, info.IssueDate);
            _gender.SelectedIndex = info.Gender == 1 ? 1 : info.Gender == 0 ? 2 : 0;
            ClearError();
        }

        private static string DateKey(DateTime? d)
        {
            return d.HasValue ? d.Value.ToString("yyyyMMdd") : "";
        }

        private static void SetDate(DateBox box, DateTime? value)
        {
            box.NullableValue = value.HasValue ? value.Value.Date : (DateTime?)null;
        }

        /// <summary>Ô ngày dùng DateBox theo theme (ST4-3: không tạo DateTimePicker thô).</summary>
        private void ApplyIdCardTheme(ThemeTokens t, Color disabledBack)
        {
            if (!_idCardSupported)
                return;
            foreach (DateBox box in new[] { _birthDate, _issueDate })
            {
                box.ApplyTheme(t, t.Background);
                if (!box.Enabled)
                {
                    box.FieldColor = disabledBack;
                    box.Inner.BackColor = disabledBack;
                    box.Invalidate();
                }
            }
        }
    }
}
