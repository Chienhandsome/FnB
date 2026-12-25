using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Phần nạp dữ liệu, quy tắc cấu hình, nút nhập cảm ứng và lưu qua <see cref="CustomerService"/>
    /// của <see cref="TouchCustomerEditDialog"/> (dùng chung đường lưu và kiểm tra với bản desktop).
    /// </summary>
    internal sealed partial class TouchCustomerEditDialog
    {
        private void LoadLookups()
        {
            _groups = _service.LoadGroups();
            _employees = _service.LoadEmployees();
            _prepaidCards = _service.LoadPrepaidCards();
        }

        private void InitNewRecord()
        {
            _isNew = true;
            _row = _service.PrepareNewCustomer(null);
            _lblTitle.Text = "KHÁCH HÀNG - THÊM MỚI";
            BindRowToControls();
        }

        private void LoadExistingRecord(string customerId)
        {
            _isNew = false;
            _row = _service.LoadCustomer(customerId);
            if (_row == null)
            {
                _loadFailed = true;
                _row = CustomerRow.NewDefault();
                return;
            }
            _lblTitle.Text = _readOnly ? "KHÁCH HÀNG - XEM CHI TIẾT" : "KHÁCH HÀNG - CHỈNH SỬA";
            BindRowToControls();
        }

        private void BindRowToControls()
        {
            _loading = true;
            try
            {
                _txtCode.Text = _row.Code ?? "";
                _txtName.Text = _row.Name ?? "";
                _selectedGroupId = _row.GroupId;
                _txtAddress.Text = _row.Address ?? "";
                _txtPhone.Text = _row.Phone ?? "";
                _txtEmail.Text = _row.Email ?? "";
                _txtTaxCode.Text = _row.TaxCode ?? "";
                _selectedEmployeeId = _row.EmployeeId;
                int pts = _row.InitialPoints < 0 ? 0 : _row.InitialPoints;
                _txtPoints.Text = pts.ToString(CultureInfo.InvariantCulture);
                _birthday = _row.Birthday;
                _provinces = _service.LoadProvinces(_row.ProvinceId);
                _selectedProvinceId = _row.ProvinceId;
                _txtFacebook.Text = _row.Facebook ?? "";
                _selectedPriceType = _row.PriceType >= 0 && _row.PriceType < CustomerText.PriceTypeNames.Length
                    ? _row.PriceType
                    : 0;
                _selectedPrepaidCardId = _row.PrepaidCardId;
                _txtNote.Text = _row.Note ?? "";

                RefreshLookupDisplays();
                RefreshBirthdayDisplay();
                ClearError();
            }
            finally
            {
                _loading = false;
            }
        }

        private void ApplyPermissionsAndConfig()
        {
            bool allowPrice = _service.CanEditPriceType(_readOnly);
            bool allowCard = _service.CanEditPrepaidCard(_readOnly);

            _txtCode.ReadOnly = _readOnly;
            _txtName.ReadOnly = _readOnly;
            _txtAddress.ReadOnly = _readOnly;
            _txtPhone.ReadOnly = _readOnly;
            _txtEmail.ReadOnly = _readOnly;
            _txtTaxCode.ReadOnly = _readOnly;
            _txtPoints.ReadOnly = _readOnly;
            _txtFacebook.ReadOnly = _readOnly;
            _txtNote.ReadOnly = _readOnly;

            _btnCodeKb.Enabled = !_readOnly;
            _btnNameKb.Enabled = !_readOnly;
            _btnGroupPick.Enabled = !_readOnly;
            _btnAddressKb.Enabled = !_readOnly;
            _btnPhoneKb.Enabled = !_readOnly;
            _btnEmailKb.Enabled = !_readOnly;
            _btnTaxCodeKb.Enabled = !_readOnly;
            _btnEmployeePick.Enabled = !_readOnly;
            _btnPointsNum.Enabled = !_readOnly;
            _btnBirthdayPick.Enabled = !_readOnly;
            _btnBirthdayClear.Enabled = !_readOnly;
            _btnProvincePick.Enabled = !_readOnly;
            _btnFacebookKb.Enabled = !_readOnly;
            _btnNoteKb.Enabled = !_readOnly;

            _txtPriceType.Enabled = allowPrice;
            _btnPriceTypePick.Enabled = allowPrice;
            _txtPriceType.BackColor = allowPrice ? TouchPalette.InputSurface : TouchPalette.ReadOnlySurface;

            _txtPrepaidCard.Enabled = allowCard;
            _btnPrepaidCardPick.Enabled = allowCard;
            _txtPrepaidCard.BackColor = allowCard ? TouchPalette.InputSurface : TouchPalette.ReadOnlySurface;

            _btnSave.Visible = !_readOnly;
            _btnSaveClose.Visible = !_readOnly;
        }

        private void WireEvents()
        {
            EventHandler onChanged = delegate
            {
                if (_loading)
                    return;
                ClearError();
                UpdateButtons();
            };

            _txtCode.TextChanged += onChanged;
            _txtName.TextChanged += onChanged;
            _txtAddress.TextChanged += onChanged;
            _txtPhone.TextChanged += onChanged;
            _txtEmail.TextChanged += onChanged;
            _txtTaxCode.TextChanged += onChanged;
            _txtPoints.TextChanged += onChanged;
            _txtFacebook.TextChanged += onChanged;
            _txtNote.TextChanged += onChanged;

            _btnCodeKb.Click += delegate { PromptTextField("NHẬP MÃ KHÁCH", _txtCode, true); };
            _btnNameKb.Click += delegate { PromptTextField("NHẬP TÊN KHÁCH HÀNG", _txtName, true); };
            _btnAddressKb.Click += delegate { PromptTextField("NHẬP ĐỊA CHỈ", _txtAddress, false); };
            _btnPhoneKb.Click += delegate { PromptTextField("NHẬP ĐIỆN THOẠI", _txtPhone, false); };
            _btnEmailKb.Click += delegate { PromptTextField("NHẬP EMAIL", _txtEmail, false); };
            _btnTaxCodeKb.Click += delegate { PromptTextField("NHẬP MÃ SỐ THUẾ", _txtTaxCode, false); };
            _btnFacebookKb.Click += delegate { PromptTextField("NHẬP FACEBOOK", _txtFacebook, false); };
            _btnNoteKb.Click += delegate { PromptTextField("NHẬP GHI CHÚ", _txtNote, false); };

            _btnGroupPick.Click += delegate { PickLookup("CHỌN NHÓM KHÁCH HÀNG", _groups, ref _selectedGroupId); };
            _btnEmployeePick.Click += delegate { PickLookup("CHỌN NHÂN VIÊN", _employees, ref _selectedEmployeeId); };
            _btnProvincePick.Click += delegate { PickLookup("CHỌN TỈNH THÀNH", _provinces, ref _selectedProvinceId); };
            _btnPrepaidCardPick.Click += delegate
            {
                if (_btnPrepaidCardPick.Enabled)
                    PickLookup("CHỌN THẺ TRẢ TRƯỚC", _prepaidCards, ref _selectedPrepaidCardId);
            };
            _btnPriceTypePick.Click += delegate { PickPriceType(); };
            _btnPointsNum.Click += delegate { PickInitialPoints(); };
            _btnBirthdayPick.Click += delegate { PickBirthday(); };
            _btnBirthdayClear.Click += delegate
            {
                if (_readOnly)
                    return;
                _birthday = null;
                RefreshBirthdayDisplay();
                ClearError();
                UpdateButtons();
                PerformLayout();
            };

            _btnSave.Click += delegate { DoSave(); };
            _btnSaveClose.Click += delegate { SaveAndClose(); };
            _btnExit.Click += delegate { HandleExit(); };
        }

        private void PromptTextField(string title, TextBox target, bool required)
        {
            if (_readOnly || target == null)
                return;
            string entered = TouchTextPromptDialog.Ask(this, title, "", target.Text, required, SuppressPopup);
            if (entered == null)
                return;
            if (entered.Length > CustomerText.MaxTextLength)
                entered = entered.Substring(0, CustomerText.MaxTextLength);
            target.Text = entered;
        }

        private void PickLookup(string title, List<LookupItem> items, ref string fieldId)
        {
            if (_readOnly)
                return;
            string picked;
            if (!TouchLookupPickerDialog.Ask(this, title, items, fieldId, true, out picked, SuppressPopup))
                return;
            fieldId = string.IsNullOrEmpty(picked) ? null : picked;
            RefreshLookupDisplays();
            ClearError();
            UpdateButtons();
        }

        private void PickPriceType()
        {
            if (_readOnly || !_btnPriceTypePick.Enabled)
                return;
            var items = new List<LookupItem>(CustomerText.PriceTypeNames.Length);
            for (int i = 0; i < CustomerText.PriceTypeNames.Length; i++)
                items.Add(new LookupItem { Id = i.ToString(CultureInfo.InvariantCulture), Name = CustomerText.PriceTypeNames[i] });
            string picked;
            if (!TouchLookupPickerDialog.Ask(
                this,
                "CHỌN GIÁ BÁN",
                items,
                _selectedPriceType.ToString(CultureInfo.InvariantCulture),
                false,
                out picked,
                SuppressPopup))
            {
                return;
            }
            int idx;
            if (int.TryParse(picked, NumberStyles.Integer, CultureInfo.InvariantCulture, out idx)
                && idx >= 0 && idx < CustomerText.PriceTypeNames.Length)
            {
                _selectedPriceType = idx;
                RefreshLookupDisplays();
                ClearError();
                UpdateButtons();
            }
        }

        private void PickInitialPoints()
        {
            if (_readOnly)
                return;
            decimal current;
            if (!TryParsePointsText(_txtPoints.Text, out current) || current < 0m)
                current = 0m;
            decimal? entered = TouchNumpadDialog.Ask(this, new TouchNumpadRequest
            {
                Title = "ĐIỂM TÍCH LŨY BAN ĐẦU",
                InitialValue = current,
                MinValue = 0m,
                MaxValue = int.MaxValue,
                AllowDecimal = false,
                DecimalPlaces = 0
            }, SuppressPopup);
            if (!entered.HasValue)
                return;
            _txtPoints.Text = decimal.Truncate(entered.Value).ToString("0", CultureInfo.InvariantCulture);
        }

        private void PickBirthday()
        {
            if (_readOnly)
                return;
            DateTime initDate = _birthday.HasValue ? _birthday.Value.Date : ServerClock.Today;
            DateTime? picked = TouchDatePickerDialog.Ask(this, initDate, ServerClock.Today, SuppressPopup);
            if (!picked.HasValue)
                return;
            _birthday = picked.Value.Date;
            RefreshBirthdayDisplay();
            ClearError();
            UpdateButtons();
            PerformLayout();
        }

        private void RefreshLookupDisplays()
        {
            _txtGroup.Text = FindLookupName(_groups, _selectedGroupId);
            _txtEmployee.Text = FindLookupName(_employees, _selectedEmployeeId);
            _txtProvince.Text = FindLookupName(_provinces, _selectedProvinceId);
            _txtPriceType.Text = _selectedPriceType >= 0 && _selectedPriceType < CustomerText.PriceTypeNames.Length
                ? CustomerText.PriceTypeNames[_selectedPriceType]
                : CustomerText.PriceTypeNames[0];
            _txtPrepaidCard.Text = FindLookupName(_prepaidCards, _selectedPrepaidCardId);
        }

        private void RefreshBirthdayDisplay()
        {
            _txtBirthday.Text = _birthday.HasValue ? _birthday.Value.ToString("dd/MM/yyyy") : "";
            _btnBirthdayClear.Visible = !_readOnly && _birthday.HasValue;
        }

        private static string FindLookupName(List<LookupItem> items, string id)
        {
            if (items == null || string.IsNullOrEmpty(id))
                return "";
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && string.Equals(items[i].Id, id, StringComparison.Ordinal))
                    return items[i].Name ?? "";
            }
            return "";
        }

        private static bool TryParsePointsText(string text, out decimal value)
        {
            value = 0m;
            string s = (text ?? "").Trim();
            if (s.Length == 0)
                return true;
            return NumberInput.TryParse(s, out value);
        }

        private string Snapshot()
        {
            var sb = new StringBuilder();
            sb.Append(_txtCode.Text).Append('|');
            sb.Append(_txtName.Text).Append('|');
            sb.Append(_selectedGroupId ?? "").Append('|');
            sb.Append(_txtAddress.Text).Append('|');
            sb.Append(_txtPhone.Text).Append('|');
            sb.Append(_txtEmail.Text).Append('|');
            sb.Append(_txtTaxCode.Text).Append('|');
            sb.Append(_selectedEmployeeId ?? "").Append('|');
            sb.Append(_txtPoints.Text).Append('|');
            sb.Append(_birthday.HasValue ? _birthday.Value.ToString("yyyy-MM-dd") : "").Append('|');
            sb.Append(_selectedProvinceId ?? "").Append('|');
            sb.Append(_txtFacebook.Text).Append('|');
            sb.Append(_selectedPriceType).Append('|');
            sb.Append(_selectedPrepaidCardId ?? "").Append('|');
            sb.Append(_txtNote.Text);
            return sb.ToString();
        }

        private bool Dirty
        {
            get { return !_readOnly && Snapshot() != _original; }
        }

        private void UpdateButtons()
        {
            if (_readOnly)
                return;
            bool canSave = Dirty || _isNew;
            _btnSave.Enabled = canSave;
            _btnSaveClose.Enabled = canSave;
        }

        private void SaveAndClose()
        {
            if (!DoSave())
                return;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void HandleExit()
        {
            if (!_readOnly && Dirty && !SuppressPopup)
            {
                if (!TouchConfirmDialog.Ask(this, "XÁC NHẬN THOÁT", "Dữ liệu đã thay đổi nhưng chưa lưu. Bạn có muốn thoát không?", false))
                    return;
            }
            DialogResult = DialogResult.Cancel;
            Close();
        }

        internal bool DoSave()
        {
            if (_readOnly)
                return false;

            decimal rawPoints;
            if (!TryParsePointsText(_txtPoints.Text, out rawPoints) || !CustomerRules.IsValidInitialPoints(rawPoints))
            {
                ShowValidationError(CustomerText.PointsInvalid);
                _txtPoints.Focus();
                return false;
            }

            _row.Code = _txtCode.Text ?? "";
            _row.Name = _txtName.Text ?? "";
            _row.GroupId = _selectedGroupId;
            _row.EmployeeId = _selectedEmployeeId;
            _row.Phone = _txtPhone.Text ?? "";
            _row.Email = _txtEmail.Text ?? "";
            _row.Address = _txtAddress.Text ?? "";
            _row.ProvinceId = _selectedProvinceId;
            _row.TaxCode = _txtTaxCode.Text ?? "";
            _row.Facebook = _txtFacebook.Text ?? "";
            _row.Birthday = _birthday;
            if (_btnPriceTypePick.Enabled)
                _row.PriceType = _selectedPriceType;
            if (_btnPrepaidCardPick.Enabled)
                _row.PrepaidCardId = _selectedPrepaidCardId;
            _row.Note = _txtNote.Text ?? "";

            CustomerSaveResult res = _service.SaveCustomer(
                _row,
                rawPoints,
                _isNew,
                _btnPriceTypePick.Enabled,
                _btnPrepaidCardPick.Enabled);

            if (!res.Ok)
            {
                ShowValidationError(res.ErrorMessage);
                if (res.ErrorMessage == CustomerText.PointsInvalid) { _txtPoints.Focus(); }
                else if (res.HasNameError) { _txtName.Focus(); _txtName.SelectAll(); }
                else if (res.HasCodeError) { _txtCode.Focus(); _txtCode.SelectAll(); }
                return false;
            }

            ClearError();
            SavedId = res.SavedId;
            _row.Id = res.SavedId;
            _isNew = false;
            _lblTitle.Text = "KHÁCH HÀNG - CHỈNH SỬA";
            _original = Snapshot();
            UpdateButtons();
            return true;
        }

        private void ShowValidationError(string message)
        {
            LastErrorForTest = message;
            _lblError.Text = (message ?? "").Replace(Environment.NewLine, "  |  ");
            if (!SuppressPopup)
                Msg.Warning(this, message);
        }

        private void ClearError()
        {
            LastErrorForTest = null;
            _lblError.Text = "";
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
                HandleExit();
        }
    }
}
