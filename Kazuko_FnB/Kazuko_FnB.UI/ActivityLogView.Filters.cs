using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    internal sealed partial class ActivityLogView
    {
        private const string AllItemLabel = "(Tất cả)";

        private sealed class RiskFilterItem
        {
            public string Text { get; set; }
            public ActivityRiskLevel MinLevel { get; set; }

            public override string ToString()
            {
                return Text ?? "";
            }
        }

        private void BuildFilterBar(float s)
        {
            int rowH = (int)(38 * s);
            int padX = (int)(8 * s);
            int padY = (int)(4 * s);

            _filterBar.Height = rowH * 2 + padY * 2;
            _filterBar.Padding = new Padding(padX, padY, padX, padY);

            _filterRow1.Height = rowH;
            _filterRow1.Margin = Padding.Empty;
            _filterRow1.Padding = Padding.Empty;

            _filterRow2.Height = rowH;
            _filterRow2.Margin = Padding.Empty;
            _filterRow2.Padding = Padding.Empty;

            // Hàng 1: [Tất cả thao tác | Theo hóa đơn]  Từ [..]  Đến [..]  Tài khoản [..]  [Tải dữ liệu]  [Xóa lưu vết (ẩn)]
            _btnModeAll.Font = _bodyFont;
            _btnModeAll.Size = new Size((int)(136 * s), (int)(32 * s));
            _btnModeAll.Margin = new Padding(0, (int)(3 * s), (int)(4 * s), (int)(3 * s));
            _btnModeAll.Click += delegate { SetMode(ActivityLogViewMode.All); };

            _btnModeByBill.Font = _bodyFont;
            _btnModeByBill.Size = new Size((int)(122 * s), (int)(32 * s));
            _btnModeByBill.Margin = new Padding(0, (int)(3 * s), (int)(14 * s), (int)(3 * s));
            _btnModeByBill.Click += delegate { SetMode(ActivityLogViewMode.ByBill); };

            _fromDate.Inner.Font = _bodyFont;
            _fromDate.Size = new Size((int)(122 * s), (int)(32 * s));
            _fromDate.Margin = new Padding((int)(2 * s), (int)(3 * s), (int)(8 * s), (int)(3 * s));
            _fromDate.ValueChanged += delegate { if (!_loading) OnDateRangeChanged(); };
            _frames.Add(_fromDate);

            _toDate.Inner.Font = _bodyFont;
            _toDate.Size = new Size((int)(122 * s), (int)(32 * s));
            _toDate.Margin = new Padding((int)(2 * s), (int)(3 * s), (int)(12 * s), (int)(3 * s));
            _toDate.ValueChanged += delegate { if (!_loading) OnDateRangeChanged(); };
            _frames.Add(_toDate);

            _cboAccount.Font = _bodyFont;
            var accountFrame = new FieldFrame(_cboAccount, 0);
            accountFrame.Size = new Size((int)(155 * s), (int)(32 * s));
            accountFrame.Margin = new Padding((int)(2 * s), (int)(3 * s), (int)(12 * s), (int)(3 * s));
            _frames.Add(accountFrame);
            _cboAccount.SelectedIndexChanged += delegate { if (!_loading) OnAccountChanged(); };

            _btnRefresh.Font = _bodyFont;
            _btnRefresh.Icon = IconCatalog.Named("refresh");
            int refreshIconW = _btnRefresh.Icon != null ? (int)Math.Round((_btnRefresh.IconSize + 6) * s) : 0;
            int refreshTextW = TextRenderer.MeasureText(_btnRefresh.Text, _bodyFont).Width;
            _btnRefresh.Size = new Size(Math.Max((int)(108 * s), refreshTextW + refreshIconW + (int)Math.Ceiling(26 * s)), (int)(32 * s));
            _btnRefresh.Margin = new Padding(0, (int)(3 * s), (int)(8 * s), (int)(3 * s));
            _btnRefresh.Click += delegate { ReloadCurrentMode(); };

            _btnDelete.Font = _bodyFont;
            _btnDelete.Icon = IconCatalog.Named("delete_row");
            int deleteIconW = _btnDelete.Icon != null ? (int)Math.Round((_btnDelete.IconSize + 6) * s) : 0;
            int deleteTextW = TextRenderer.MeasureText(_btnDelete.Text, _boldGridFont).Width;
            _btnDelete.Size = new Size(Math.Max((int)(108 * s), deleteTextW + deleteIconW + (int)Math.Ceiling(26 * s)), (int)(32 * s));
            _btnDelete.Margin = new Padding(0, (int)(3 * s), 0, (int)(3 * s));
            _btnDelete.Visible = _canDelete;
            _btnDelete.Click += BtnDelete_Click;

            _filterRow1.Controls.Add(_btnModeAll);
            _filterRow1.Controls.Add(_btnModeByBill);
            _filterRow1.Controls.Add(MakeFlowLabel("Từ", s));
            _filterRow1.Controls.Add(_fromDate);
            _filterRow1.Controls.Add(MakeFlowLabel("Đến", s));
            _filterRow1.Controls.Add(_toDate);
            _filterRow1.Controls.Add(MakeFlowLabel("Tài khoản", s));
            _filterRow1.Controls.Add(accountFrame);
            _filterRow1.Controls.Add(_btnRefresh);
            _filterRow1.Controls.Add(_btnDelete);

            // Hàng 2: Chức năng [..]  Mức độ [..]  Lọc dữ liệu [.............]  [■ Chỉ dòng cảnh báo]
            _cboFunction.Font = _bodyFont;
            var funcFrame = new FieldFrame(_cboFunction, 0);
            funcFrame.Size = new Size((int)(190 * s), (int)(32 * s));
            funcFrame.Margin = new Padding((int)(2 * s), (int)(3 * s), (int)(12 * s), (int)(3 * s));
            _frames.Add(funcFrame);
            _cboFunction.SelectedIndexChanged += delegate { if (!_loading) OnFunctionChanged(); };

            _cboRiskLevel.Font = _bodyFont;
            _cboRiskLevel.Items.Add(new RiskFilterItem { Text = AllItemLabel, MinLevel = ActivityRiskLevel.Normal });
            _cboRiskLevel.Items.Add(new RiskFilterItem { Text = "Nghiêm trọng", MinLevel = ActivityRiskLevel.Critical });
            _cboRiskLevel.Items.Add(new RiskFilterItem { Text = "Cảnh báo trở lên", MinLevel = ActivityRiskLevel.Warning });
            _cboRiskLevel.Items.Add(new RiskFilterItem { Text = "Lưu ý trở lên", MinLevel = ActivityRiskLevel.Notice });
            _cboRiskLevel.SelectedIndex = 0;
            var riskFrame = new FieldFrame(_cboRiskLevel, 0);
            riskFrame.Size = new Size((int)(160 * s), (int)(32 * s));
            riskFrame.Margin = new Padding((int)(2 * s), (int)(3 * s), (int)(12 * s), (int)(3 * s));
            _frames.Add(riskFrame);
            _cboRiskLevel.SelectedIndexChanged += delegate { if (!_loading) OnRiskComboChanged(); };

            _txtFilter.Inner.Font = _bodyFont;
            _txtFilter.Placeholder = "Gõ để lọc chi tiết...";
            _txtFilter.Size = new Size((int)(210 * s), (int)(32 * s));
            _txtFilter.Margin = new Padding((int)(2 * s), (int)(3 * s), (int)(14 * s), (int)(3 * s));
            _txtFilter.TextChanged += delegate { if (!_loading) ApplyLogFilter(); };

            _chkAlertsOnly.Font = _bodyFont;
            int chkW = TextRenderer.MeasureText(_chkAlertsOnly.Text, _bodyFont).Width + (int)(34 * s);
            _chkAlertsOnly.Size = new Size(chkW, (int)(32 * s));
            _chkAlertsOnly.Margin = new Padding(0, (int)(3 * s), 0, (int)(3 * s));
            _chkAlertsOnly.CheckedChanged += delegate { if (!_loading) OnAlertsOnlyChanged(); };

            _filterRow2.Controls.Add(MakeFlowLabel("Chức năng", s));
            _filterRow2.Controls.Add(funcFrame);
            _filterRow2.Controls.Add(MakeFlowLabel("Mức độ", s));
            _filterRow2.Controls.Add(riskFrame);
            _filterRow2.Controls.Add(MakeFlowLabel("Lọc dữ liệu", s));
            _filterRow2.Controls.Add(_txtFilter);
            _filterRow2.Controls.Add(_chkAlertsOnly);

            // Row1 ở trên cùng, Row2 ở dưới (Dock=Top sắp từ cuối lên đầu Controls).
            _filterBar.Controls.Add(_filterRow2);
            _filterBar.Controls.Add(_filterRow1);
        }

        private Label MakeFlowLabel(string text, float s)
        {
            return new Label
            {
                Text = text,
                AutoSize = false,
                Size = new Size(TextRenderer.MeasureText(text, _bodyFont).Width + (int)(6 * s), (int)(32 * s)),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = _bodyFont,
                Margin = new Padding(0, (int)(3 * s), (int)(2 * s), (int)(3 * s))
            };
        }

        private void ApplyModeButtonTheme(ThemeTokens t)
        {
            bool isAll = _mode == ActivityLogViewMode.All;
            ThemeApplier.ApplyButton(_btnModeAll, t, isAll ? "selected" : null);
            ThemeApplier.ApplyButton(_btnModeByBill, t, isAll ? null : "selected");
            // Nút chế độ không chọn: nền nhạt chữ thường (như nút gạt), để thấy rõ đang ở chế độ nào;
            // nếu cả hai cùng cam 3D thì nút chọn chỉ lún hơn chút, khó nhận ra.
            FlatButton off = isAll ? _btnModeByBill : _btnModeAll;
            off.FillColor = Draw.Mix(t.Surface, t.Primary, 0.18f);
            off.TextColor = t.Text;
            off.Invalidate();
        }

        private void LoadAccountDropdown()
        {
            _cboAccount.Items.Clear();
            _cboAccount.Items.Add(new ActivityAccountItem { Id = "", DisplayName = AllItemLabel, FilterValue = "" });
            try
            {
                foreach (ActivityAccountItem item in _logger.LoadAccounts())
                    _cboAccount.Items.Add(item);
            }
            catch (DataAccessException)
            {
                // Giữ mục (Tất cả) nếu không đọc được danh sách tài khoản.
            }
            _cboAccount.SelectedIndex = 0;
        }

        private void LoadFunctionDropdown(bool preserveSelection)
        {
            string prev = preserveSelection ? SelectedFunctionFilter() : "";
            _cboFunction.Items.Clear();
            _cboFunction.Items.Add(AllItemLabel);
            try
            {
                List<string> names = _logger.LoadFunctionNames(_fromDate.Value, _toDate.Value);
                foreach (string name in names)
                    _cboFunction.Items.Add(name);
            }
            catch (DataAccessException)
            {
                // Giữ mục (Tất cả) nếu không đọc được danh sách chức năng.
            }

            int targetIdx = 0;
            if (!string.IsNullOrEmpty(prev))
            {
                for (int i = 1; i < _cboFunction.Items.Count; i++)
                {
                    if (string.Equals(Convert.ToString(_cboFunction.Items[i]), prev, StringComparison.Ordinal))
                    {
                        targetIdx = i;
                        break;
                    }
                }
            }
            _cboFunction.SelectedIndex = targetIdx;
        }

        private void ReloadFunctionDropdownQuietly()
        {
            bool wasLoading = _loading;
            _loading = true;
            try
            {
                LoadFunctionDropdown(true);
            }
            finally
            {
                _loading = wasLoading;
            }
        }

        private string SelectedAccountFilter()
        {
            var item = _cboAccount.SelectedItem as ActivityAccountItem;
            return item == null ? "" : (item.FilterValue ?? "");
        }

        private string SelectedFunctionFilter()
        {
            if (_cboFunction.SelectedIndex <= 0)
                return "";
            return (Convert.ToString(_cboFunction.SelectedItem) ?? "").Trim();
        }

        private ActivityRiskLevel SelectedMinRiskLevel()
        {
            var item = _cboRiskLevel.SelectedItem as RiskFilterItem;
            return item == null ? ActivityRiskLevel.Normal : item.MinLevel;
        }

        private ActivityRiskLevel EffectiveMinRiskLevel()
        {
            ActivityRiskLevel level = SelectedMinRiskLevel();
            if (_chkAlertsOnly.Checked && level < ActivityRiskLevel.Notice)
                return ActivityRiskLevel.Notice;
            return level;
        }

        private void OnDateRangeChanged()
        {
            ReloadCurrentMode();
        }

        private void OnAccountChanged()
        {
            if (_mode == ActivityLogViewMode.All)
                ReloadAllLogs();
            else
                ReloadLogs();
        }

        private void OnFunctionChanged()
        {
            if (_mode == ActivityLogViewMode.All)
                ReloadAllLogs();
            else
                ApplyLogFilter();
        }

        private void OnRiskComboChanged()
        {
            if (_syncingRiskFilter)
                return;
            _syncingRiskFilter = true;
            try
            {
                ActivityRiskLevel level = SelectedMinRiskLevel();
                _chkAlertsOnly.Checked = level >= ActivityRiskLevel.Notice;
            }
            finally
            {
                _syncingRiskFilter = false;
            }
            ApplyLogFilter();
        }

        private void OnAlertsOnlyChanged()
        {
            if (_syncingRiskFilter)
                return;
            _syncingRiskFilter = true;
            try
            {
                if (_chkAlertsOnly.Checked)
                {
                    if (SelectedMinRiskLevel() == ActivityRiskLevel.Normal)
                        SelectRiskLevelInCombo(ActivityRiskLevel.Notice);
                }
                else
                {
                    SelectRiskLevelInCombo(ActivityRiskLevel.Normal);
                }
            }
            finally
            {
                _syncingRiskFilter = false;
            }
            ApplyLogFilter();
        }

        private void SelectRiskLevelInCombo(ActivityRiskLevel level)
        {
            for (int i = 0; i < _cboRiskLevel.Items.Count; i++)
            {
                var item = _cboRiskLevel.Items[i] as RiskFilterItem;
                if (item != null && item.MinLevel == level)
                {
                    _cboRiskLevel.SelectedIndex = i;
                    return;
                }
            }
        }

        // ------------------------------------------------------------------ Hỗ trợ selftest & --render-screen

        internal ActivityLogViewMode CurrentMode { get { return _mode; } }
        internal bool WarningBannerVisible { get { return _warningPanel.Visible; } }
        internal string WarningBannerText { get { return _warningLabel.Text; } }
        internal bool DeleteButtonVisible { get { return _btnDelete.Visible; } }
        internal FlatButton ModeAllButtonForTest { get { return _btnModeAll; } }
        internal FlatButton ModeByBillButtonForTest { get { return _btnModeByBill; } }
        internal FlatButton RefreshButtonForTest { get { return _btnRefresh; } }
        internal FlatButton DeleteButtonForTest { get { return _btnDelete; } }
        internal DateTime FromDateValue { get { return _fromDate.Value; } }
        internal DateTime ToDateValue { get { return _toDate.Value; } }

        internal void SetDateRangeForTest(DateTime fromDate, DateTime toDate)
        {
            _loading = true;
            try
            {
                _fromDate.Value = fromDate.Date;
                _toDate.Value = toDate.Date;
            }
            finally
            {
                _loading = false;
            }
            ReloadCurrentMode();
        }

        internal void SetFilterText(string text)
        {
            _txtFilter.Text = text ?? "";
            ApplyLogFilter();
        }

        internal void Preview(string option)
        {
            string[] parts = (option ?? "").Split(new[] { '=' }, 2);
            if (parts.Length != 2)
                return;
            DateTime d;
            if (parts[0] == "mode")
            {
                SetMode(string.Equals(parts[1], "bill", StringComparison.OrdinalIgnoreCase)
                    ? ActivityLogViewMode.ByBill
                    : ActivityLogViewMode.All);
            }
            else if (parts[0] == "from" && DateTime.TryParseExact(parts[1], "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
            {
                _fromDate.Value = d;
            }
            else if (parts[0] == "to" && DateTime.TryParseExact(parts[1], "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
            {
                _toDate.Value = d;
            }
            else if (parts[0] == "bill")
            {
                SetMode(ActivityLogViewMode.ByBill);
                _txtBillNumber.Text = parts[1];
                ReloadBills();
            }
            else if (parts[0] == "select")
            {
                SetMode(ActivityLogViewMode.ByBill);
                int idx;
                if (_billGrid.Rows.Count > 0 && int.TryParse(parts[1], out idx) && idx >= 0 && idx < _billGrid.Rows.Count)
                {
                    _billGrid.Rows[idx].Selected = true;
                    ReloadLogs();
                }
            }
        }
    }
}
