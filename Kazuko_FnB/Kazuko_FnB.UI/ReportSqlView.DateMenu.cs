using System;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Nút mũi tên ▼ mở menu chọn nhanh khoảng ngày cho <see cref="ReportSqlView"/>
    /// khi báo cáo có đủ hai tham số ngày <c>@FromDate</c> và <c>@ToDate</c> (so tên không phân biệt hoa thường).
    /// Menu theo spec docs/specs/bao-cao/moc-ngay.md §2 (bỏ Từ trước ngày hôm nay, Quý ▸ và Tất cả).
    /// </summary>
    internal sealed partial class ReportSqlView
    {
        private DateRangeMenuButton _dateMenuButton;
        private DateBox _fromDateBoxForMenu;
        private DateBox _toDateBoxForMenu;
        private DateTime _serverDateForMenu;
        private bool _hasServerDateForMenu;

        private void AttachDateRangeMenuIfApplicable(float s)
        {
            DateBox fromBox = null;
            DateBox toBox = null;

            for (int i = 0; i < _filterFields.Count; i++)
            {
                FilterFieldEntry f = _filterFields[i];
                if (f == null || f.Definition == null || f.Definition.ControlType != SqlReportParamControl.Date)
                    continue;
                var box = f.InputControl as DateBox;
                if (box == null)
                    continue;

                string name = (f.Definition.Name ?? "").Trim();
                if (string.Equals(name, "@FromDate", StringComparison.OrdinalIgnoreCase))
                    fromBox = box;
                else if (string.Equals(name, "@ToDate", StringComparison.OrdinalIgnoreCase))
                    toBox = box;
            }

            if (fromBox == null || toBox == null)
                return;

            _fromDateBoxForMenu = fromBox;
            _toDateBoxForMenu = toBox;
            toBox.Margin = new Padding((int)(2 * s), (int)(3 * s), (int)(2 * s), (int)(3 * s));

            _dateMenuButton = new DateRangeMenuButton(DateRangeMenuMode.SqlReport, GetServerDateForDateMenu);
            _dateMenuButton.Margin = new Padding(0, (int)(3 * s), (int)(10 * s), (int)(3 * s));
            _dateMenuButton.RangeSelected += OnDateMenuRangeSelected;

            _topBar.Controls.Add(_dateMenuButton);
            int toIdx = _topBar.Controls.GetChildIndex(toBox, false);
            if (toIdx >= 0)
                _topBar.Controls.SetChildIndex(_dateMenuButton, toIdx + 1);
        }

        private void OnDateMenuRangeSelected(object sender, DateRangeSelectedEventArgs e)
        {
            if (_fromDateBoxForMenu != null && (e.FromDate.HasValue || _fromDateBoxForMenu.AllowEmpty))
                _fromDateBoxForMenu.NullableValue = e.FromDate;
            if (_toDateBoxForMenu != null && (e.ToDate.HasValue || _toDateBoxForMenu.AllowEmpty))
                _toDateBoxForMenu.NullableValue = e.ToDate;
        }

        private void SetServerDateForDateMenu(DateTime serverDate)
        {
            _serverDateForMenu = serverDate.Date;
            _hasServerDateForMenu = true;
        }

        private DateTime GetServerDateForDateMenu()
        {
            if (_hasServerDateForMenu)
                return _serverDateForMenu;
            try
            {
                _serverDateForMenu = _service.GetServerDate().Date;
                _hasServerDateForMenu = true;
                return _serverDateForMenu;
            }
            catch
            {
                return ServerClock.Today;
            }
        }

        private void ApplyDateRangeMenuTheme(ThemeTokens t)
        {
            if (_dateMenuButton != null)
                ThemeApplier.ApplyButton(_dateMenuButton, t, null);
        }

        // ------------------------------------------------------------------ Hỗ trợ selftest menu mốc ngày

        internal FlowLayoutPanel TopBarForTest
        {
            get { return _topBar; }
        }

        internal DateRangeMenuButton FindDateMenuButtonForTest()
        {
            return _dateMenuButton;
        }

        internal DateTime ServerDateForTest
        {
            get { return GetServerDateForDateMenu(); }
            set { SetServerDateForDateMenu(value); }
        }
    }
}
