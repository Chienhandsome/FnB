using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Reflection;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>Chế độ hiển thị của màn Lưu vết hoạt động (docs/specs/luu-vet-mo-rong/giao-dien.md).</summary>
    internal enum ActivityLogViewMode
    {
        All = 0,
        ByBill = 1
    }

    /// <summary>
    /// Màn "Lưu vết hoạt động" (spec gốc docs/specs/luu-vet-hoat-dong.md và mở rộng docs/specs/luu-vet-mo-rong/).
    /// Tách thành các partial: khung/luồng (.cs), thanh lọc chung (.Filters.cs),
    /// chế độ Theo hóa đơn (.BillMode.cs), lưới chi tiết &amp; tô màu (.LogGrid.cs), chân màn (.Footer.cs).
    /// Không chứa SQL; mọi màu và cỡ chữ lấy từ ThemeTokens / ThemeManager.
    /// </summary>
    internal sealed partial class ActivityLogView : Panel
    {
        public const string MenuId = ActivityConstants.MenuId;

        private static readonly CultureInfo ViCulture = CultureInfo.GetCultureInfo("vi-VN");

        private readonly UserSession _session;
        private readonly ActivityLogger _logger;
        private readonly bool _canDelete;

        // Cảnh báo tắt lưu vết
        private readonly Panel _warningPanel = new Panel { Dock = DockStyle.Top, Visible = false };
        private readonly Label _warningLabel = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };

        // Thanh lọc chung 2 hàng (.Filters.cs)
        private readonly Panel _filterBar = new Panel { Dock = DockStyle.Top };
        private readonly FlowLayoutPanel _filterRow1 = new FlowLayoutPanel { Dock = DockStyle.Top, WrapContents = false, AutoScroll = false };
        private readonly FlowLayoutPanel _filterRow2 = new FlowLayoutPanel { Dock = DockStyle.Top, WrapContents = false, AutoScroll = false };
        private readonly FlatButton _btnModeAll = new FlatButton { Text = "Tất cả thao tác" };
        private readonly FlatButton _btnModeByBill = new FlatButton { Text = "Theo hóa đơn" };
        private readonly DateBox _fromDate = new DateBox();
        private readonly DateBox _toDate = new DateBox();
        private readonly ComboBox _cboAccount = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        private readonly FlatButton _btnRefresh = new FlatButton { Text = "Tải dữ liệu", Tag = "primary" };
        private readonly FlatButton _btnDelete = new FlatButton { Text = "Xóa lưu vết", Tag = "danger", Visible = false };
        private readonly ComboBox _cboFunction = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        private readonly ComboBox _cboRiskLevel = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        private readonly InputBox _txtFilter = new InputBox();
        private readonly ThemedCheckBox _chkAlertsOnly = new ThemedCheckBox { Text = "Chỉ dòng cảnh báo", AutoSize = false };

        private readonly SplitContainer _split = new SplitContainer { Dock = DockStyle.Fill };

        // Khung trái: HÓA ĐƠN (.BillMode.cs)
        private readonly Label _leftTitle = new Label { Text = "HÓA ĐƠN", Dock = DockStyle.Top, TextAlign = ContentAlignment.MiddleLeft };
        private readonly TableLayoutPanel _billSearchPanel = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 2, RowCount = 1 };
        private readonly InputBox _txtBillNumber = new InputBox();
        private readonly DataGridView _billGrid = new DataGridView { Dock = DockStyle.Fill };
        private readonly Label _billEmpty = new Label { Dock = DockStyle.Bottom, TextAlign = ContentAlignment.MiddleCenter, Text = "Không có hóa đơn trong khoảng đã chọn", Visible = false };

        // Khung phải: CHI TIẾT THAO TÁC (.LogGrid.cs)
        private readonly Label _rightTitle = new Label { Text = "CHI TIẾT THAO TÁC", Dock = DockStyle.Top, TextAlign = ContentAlignment.MiddleLeft };
        private readonly DataGridView _logGrid = new DataGridView { Dock = DockStyle.Fill };
        private readonly Label _logEmpty = new Label { Dock = DockStyle.Bottom, TextAlign = ContentAlignment.MiddleCenter, Text = "Không có thao tác nào trong khoảng đã chọn", Visible = false };

        // Chân màn (.Footer.cs)
        private readonly Panel _truncatedPanel = new Panel { Dock = DockStyle.Bottom, Visible = false };
        private readonly Label _truncatedLabel = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
        private readonly Panel _footerPanel = new Panel { Dock = DockStyle.Bottom, Tag = "footer" };
        private readonly Panel _legendPanel = new Panel { Dock = DockStyle.Fill };
        private readonly Label _countLabel = new Label { Dock = DockStyle.Right, TextAlign = ContentAlignment.MiddleRight, UseMnemonic = false };

        private readonly List<FieldFrame> _frames = new List<FieldFrame>();
        private readonly Dictionary<string, int> _baseLogColumnWidths = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Font _bodyFont;
        private readonly Font _headingFont;
        private readonly Font _boldGridFont;
        private readonly Font _smallFont;
        private readonly Font _smallBoldFont;

        private ThemeTokens _theme = ThemeManager.Current;
        private ActivityLogViewMode _mode = ActivityLogViewMode.All;
        private List<ActivityBillItem> _bills = new List<ActivityBillItem>();
        private List<ActivityLogEntry> _logs = new List<ActivityLogEntry>();
        private bool _truncated;
        private bool _loggingEnabled = true;
        private bool _warningPopupShown;
        private bool _loading = true;
        private bool _syncingRiskFilter;
        private bool _splitPlaced;

        /// <summary>Tắt hộp thoại cảnh báo modal khi chụp màn hình (--render-screen) hoặc selftest.</summary>
        internal bool SuppressWarningPopup { get; set; }

        public ActivityLogView(UserSession session)
            : this(session, null)
        {
        }

        internal ActivityLogView(UserSession session, bool? forceCtrlShiftHeld)
        {
            if (session == null) throw new ArgumentNullException("session");
            _session = session;
            _logger = new ActivityLogger(session.DatabasePath, session.UserName, session.UserId);

            // Spec gốc §3.4: nút Xóa lưu vết chỉ hiện khi admin VÀ giữ Ctrl+Shift lúc mở màn.
            bool ctrlShiftHeld = forceCtrlShiftHeld.HasValue
                ? forceCtrlShiftHeld.Value
                : Control.ModifierKeys == (Keys.Control | Keys.Shift);
            _canDelete = ActivityLogger.CanShowDeleteButton(_session, ctrlShiftHeld);

            DoubleBuffered = true;
            float s = DeviceDpi / 96f;
            _bodyFont = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);
            _headingFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize);
            _boldGridFont = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize, FontStyle.Bold);
            _smallFont = new Font(ThemeManager.BodyFontName, ThemeManager.SmallFontSize);
            _smallBoldFont = new Font(ThemeManager.BodyFontName, ThemeManager.SmallFontSize, FontStyle.Bold);

            BuildWarningBanner(s);
            BuildFilterBar(s);
            BuildLeftPane(s);
            BuildRightPane(s);
            BuildFooter(s);
            AttachGridMenus();

            _split.FixedPanel = FixedPanel.Panel1;
            _split.SizeChanged += delegate { PlaceSplit(); };

            Controls.Add(_split);
            Controls.Add(_truncatedPanel);
            Controls.Add(_footerPanel);
            Controls.Add(_filterBar);
            Controls.Add(_warningPanel);
            _split.BringToFront();

            ApplyModeUi();

            ThemeManager.ThemeChanged += OnThemeChanged;
            ApplyTheme(ThemeManager.Current);

            InitializeData();
        }

        private void BuildWarningBanner(float s)
        {
            _warningPanel.Height = (int)(52 * s);
            _warningPanel.Padding = new Padding((int)(12 * s), (int)(5 * s), (int)(12 * s), (int)(5 * s));
            _warningLabel.Font = _headingFont;
            _warningLabel.Text = ActivityConstants.DisabledWarningText;
            _warningPanel.Controls.Add(_warningLabel);
        }

        private void ConfigureGrid(DataGridView grid, float s)
        {
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.RowHeadersVisible = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoGenerateColumns = false;
            grid.Font = _bodyFont;
            grid.ColumnHeadersDefaultCellStyle.Font = _headingFont;
            grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = (int)(34 * s);
            grid.RowTemplate.Height = (int)(34 * s);
            PropertyInfo prop = typeof(DataGridView).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic);
            if (prop != null)
                prop.SetValue(grid, true, null);
        }

        private static DataGridViewTextBoxColumn AddTextColumn(DataGridView grid, float s, string name, string header, int widthAt96)
        {
            var col = new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = header,
                Width = (int)(widthAt96 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            grid.Columns.Add(col);
            return col;
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            MaybeShowDisabledWarningPopup();
        }

        private void MaybeShowDisabledWarningPopup()
        {
            if (_loggingEnabled || _warningPopupShown || SuppressWarningPopup || !Visible || !IsHandleCreated)
                return;
            _warningPopupShown = true;
            BeginInvoke((Action)delegate
            {
                if (!IsDisposed)
                    Msg.Warning(this, ActivityConstants.DisabledWarningText);
            });
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.F5)
            {
                ReloadCurrentMode();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // ------------------------------------------------------------------ Khởi tạo & chuyển chế độ

        private void InitializeData()
        {
            _loading = true;
            try
            {
                DateTime dbToday = DateTime.Today;
                try
                {
                    dbToday = _logger.GetServerDate();
                    _loggingEnabled = _logger.IsEnabledFresh();
                }
                catch (DataAccessException)
                {
                    _loggingEnabled = SystemConfig.KichHoatLuuVetHoatDong;
                }
                _fromDate.Value = dbToday;
                _toDate.Value = dbToday;
                _warningPanel.Visible = !_loggingEnabled;

                LoadAccountDropdown();
                LoadFunctionDropdown(false);
            }
            finally
            {
                _loading = false;
            }
            ReloadCurrentMode();
        }

        internal void SetMode(ActivityLogViewMode mode)
        {
            if (_mode == mode)
                return;
            _mode = mode;
            ApplyModeUi();
            ApplyModeButtonTheme(_theme);
            ReloadCurrentMode();
        }

        private void ApplyModeUi()
        {
            bool isAll = _mode == ActivityLogViewMode.All;
            _split.Panel1Collapsed = isAll;
            if (!isAll)
                PlaceSplit();

            DataGridViewColumn tableCol = _logGrid.Columns["colBan"];
            if (tableCol != null)
                tableCol.HeaderText = isAll ? "Bàn / đối tượng" : "Bàn";

            _btnModeAll.Tag = isAll ? "selected" : null;
            _btnModeByBill.Tag = isAll ? null : "selected";
        }

        public void ReloadCurrentMode()
        {
            if (_mode == ActivityLogViewMode.All)
            {
                ReloadFunctionDropdownQuietly();
                ReloadAllLogs();
            }
            else
            {
                ReloadFunctionDropdownQuietly();
                ReloadBills();
            }
        }

        // ------------------------------------------------------------------ Xóa toàn bộ lưu vết (spec gốc §3.4 & mở rộng §5)

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (!_canDelete || !_session.IsAdmin)
                return;
            using (var dlg = new ConfirmDeleteActivityLogDialog())
            {
                if (dlg.ShowDialog(this) != DialogResult.OK)
                    return;
                try
                {
                    _logger.DeleteAll(_session, dlg.EnteredPassword);
                    ReloadCurrentMode();
                }
                catch (Exception ex) when (ex is DataAccessException || ex is UnauthorizedAccessException || ex is InvalidOperationException)
                {
                    Msg.Error(this, "Không xóa được lưu vết: " + ex.Message);
                }
            }
        }

        // ------------------------------------------------------------------ Giao diện / Theme

        private void OnThemeChanged(object sender, EventArgs e)
        {
            if (!IsDisposed)
                ApplyTheme(ThemeManager.Current);
        }

        public void ApplyTheme(ThemeTokens t)
        {
            if (t == null)
                return;
            _theme = t;
            ThemeApplier.Apply(this, t);
            BackColor = t.Background;

            _warningPanel.BackColor = Draw.Mix(t.Surface, t.Danger, 0.10f);
            _warningLabel.ForeColor = t.Danger;

            _filterBar.BackColor = t.Background;
            _filterRow1.BackColor = t.Background;
            _filterRow2.BackColor = t.Background;

            _split.BackColor = Draw.StrongBorder(t);
            _split.Panel1.BackColor = t.Background;
            _split.Panel2.BackColor = t.Background;
            _leftTitle.ForeColor = t.Primary;
            _rightTitle.ForeColor = t.Primary;
            _billSearchPanel.BackColor = t.Background;

            foreach (FieldFrame frame in _frames)
                frame.ApplyTheme(t, t.Background);

            Color strong = Draw.StrongBorder(t);
            ThemeApplier.ApplyInput(_txtBillNumber, t, t.Background, strong);
            ThemeApplier.ApplyInput(_txtFilter, t, t.Background, strong);
            ApplyModeButtonTheme(t);
            ThemeApplier.ApplyButton(_btnRefresh, t, _btnRefresh.Tag as string);
            ThemeApplier.ApplyButton(_btnDelete, t, _btnDelete.Tag as string);
            ThemeApplier.ApplyGrid(_billGrid, t);
            ThemeApplier.ApplyGrid(_logGrid, t);

            _chkAlertsOnly.BackColor = Color.Transparent;
            _chkAlertsOnly.ForeColor = t.Text;
            _chkAlertsOnly.Invalidate();

            _billEmpty.BackColor = t.Background;
            _billEmpty.ForeColor = t.TextMuted;
            _logEmpty.BackColor = t.Background;
            _logEmpty.ForeColor = t.TextMuted;

            ApplyFooterTheme(t);

            _billGrid.Invalidate();
            _logGrid.Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ThemeManager.ThemeChanged -= OnThemeChanged;
                _bodyFont.Dispose();
                _headingFont.Dispose();
                _boldGridFont.Dispose();
                _smallFont.Dispose();
                _smallBoldFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
