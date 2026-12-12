using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Hộp "Thống kê" (F9) của màn Sử dụng dịch vụ bản desktop (docs/specs/thong-ke-su-dung-dich-vu/).
    /// Dùng lại dịch vụ và truy vấn của màn Thống kê cảm ứng; thêm chọn tài khoản, che tiền theo quyền,
    /// nút Mở (trả OK + SelectedBillId, màn Sử dụng dịch vụ nạp bill như gốc) và In báo cáo kết ca.
    /// </summary>
    internal sealed partial class ServiceStatsDialog : ThemedDialog
    {
        private readonly UserSession _session;
        private readonly TouchStatsService _service;
        private readonly bool _canSeeMoney;
        private readonly bool _canPickUser;
        private readonly ShiftClosingPrintCoordinator _printCoordinator = new ShiftClosingPrintCoordinator();

        private readonly Panel _topPanel = new Panel { Dock = DockStyle.Top };
        private readonly Label _lblDate = new Label { Text = "Ngày", AutoSize = true };
        private readonly DateBox _dtDate = new DateBox();
        private readonly Label _lblUser = new Label { Text = "Tài khoản", AutoSize = true };
        private readonly ComboBox _cboUser = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly Label _lblUserName = new Label { AutoSize = true };
        private readonly TableLayoutPanel _summary = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 9, RowCount = 2 };
        private readonly Label[] _sumCaptions = new Label[9];
        private readonly Label[] _sumValues = new Label[9];
        private readonly SegmentedTabs _tabs = new SegmentedTabs { Dock = DockStyle.Top };
        private readonly Panel _gridHost = new Panel { Dock = DockStyle.Fill };
        private readonly DataGridView _gridBills = new DataGridView { Dock = DockStyle.Fill };
        private readonly DataGridView _gridItems = new DataGridView { Dock = DockStyle.Fill, Visible = false };
        private readonly DataGridView _gridCash = new DataGridView { Dock = DockStyle.Fill, Visible = false };
        private readonly Label _lblEmpty = new Label { Dock = DockStyle.Bottom, TextAlign = ContentAlignment.MiddleCenter, Text = "Không có dữ liệu", Visible = false };

        private FlatButton _btnOpen;
        private FlatButton _btnPrint;
        private readonly Font _bodyFont;
        private readonly Font _headingFont;
        private readonly Font _sumValueFont;
        private ThemeTokens _theme = ThemeManager.Current;
        private TouchStatsData _data = new TouchStatsData();
        private bool _loading = true;
        private bool _usd;

        internal bool SuppressPopup { get; set; }

        /// <summary>Mã hóa đơn được chọn khi bấm Mở (DialogResult.OK).</summary>
        public string SelectedBillId { get; private set; }

        public ServiceStatsDialog(UserSession session)
            : base("Thống kê", "Hóa đơn, mặt hàng và thu chi trong ngày", 1100, 680)
        {
            if (session == null)
                throw new ArgumentNullException("session");
            _session = session;
            _service = new TouchStatsService(session);
            _canSeeMoney = TouchStatsCalculator.CanViewStats(session);
            _canPickUser = TouchStatsCalculator.CanViewOtherAccounts(session);
            _usd = SystemConfig.GiaBanLeUsd;

            float s = Dpi;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimumSize = new Size((int)(860 * s), (int)(520 * s));
            _bodyFont = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);
            _headingFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize, FontStyle.Bold);
            _sumValueFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize + 1f, FontStyle.Bold);

            BuildTop(s);
            BuildSummary(s);
            BuildGrids(s);

            _tabs.Dock = DockStyle.Top;
            _tabs.Height = (int)(40 * s);
            _tabs.Items = _canSeeMoney ? new[] { "Đơn hàng", "Mặt hàng", "Thu chi" } : new[] { "Đơn hàng" };
            _tabs.SelectedIndexChanged += delegate { ShowActiveGrid(); };

            _gridHost.Controls.Add(_gridBills);
            _gridHost.Controls.Add(_gridItems);
            _gridHost.Controls.Add(_gridCash);
            _gridHost.Controls.Add(_lblEmpty);
            Body.Controls.Add(_gridHost);
            Body.Controls.Add(_tabs);
            Body.Controls.Add(_summary);
            Body.Controls.Add(_topPanel);

            AddButton("Thoát", null, delegate { DialogResult = DialogResult.Cancel; Close(); });
            _btnPrint = AddButton("In báo cáo", null, delegate { DoPrint(); });
            _btnPrint.Visible = _canSeeMoney;
            _btnOpen = AddButton("Mở", "primary", delegate { DoOpen(); });
            _btnOpen.Enabled = false;

            KeyPreview = true;
            KeyDown += OnDialogKeyDown;
            ApplyDialogTheme();

            _loading = false;
            Reload();
        }

        private void BuildTop(float s)
        {
            _topPanel.Height = (int)(46 * s);
            _dtDate.Inner.Font = _bodyFont;
            _dtDate.Size = new Size((int)(150 * s), (int)(32 * s));
            _dtDate.Location = new Point((int)(60 * s), (int)(6 * s));
            _dtDate.Value = SafeServerDate();
            _dtDate.ValueChanged += delegate { if (!_loading) Reload(); };
            _lblDate.Location = new Point((int)(8 * s), (int)(12 * s));

            _lblUser.Location = new Point((int)(240 * s), (int)(12 * s));
            if (_canPickUser)
            {
                _cboUser.Width = (int)(240 * s);
                _cboUser.Location = new Point((int)(320 * s), (int)(8 * s));
                FillUsers();
                _cboUser.SelectedIndexChanged += delegate { if (!_loading) Reload(); };
                _topPanel.Controls.Add(_cboUser);
            }
            else
            {
                _lblUserName.Text = _session.UserName ?? "";
                _lblUserName.Location = new Point((int)(320 * s), (int)(12 * s));
                _topPanel.Controls.Add(_lblUserName);
            }
            _topPanel.Controls.Add(_lblDate);
            _topPanel.Controls.Add(_dtDate);
            _topPanel.Controls.Add(_lblUser);
        }

        private DateTime SafeServerDate()
        {
            try { return _service.GetServerDate().Date; }
            catch (DataAccessException) { return DateTime.Today; }
        }

        private void FillUsers()
        {
            List<LookupItem> users;
            try { users = _service.LoadUsers(); }
            catch (DataAccessException) { users = new List<LookupItem>(); }
            _cboUser.Items.Clear();
            int pick = -1;
            foreach (LookupItem u in users)
            {
                int i = _cboUser.Items.Add(u);
                if (string.Equals(u.Id, _session.UserId, StringComparison.OrdinalIgnoreCase))
                    pick = i;
            }
            if (pick < 0)
                pick = _cboUser.Items.Add(new LookupItem { Id = _session.UserId, Name = _session.UserName ?? "" });
            _cboUser.SelectedIndex = pick;
        }

        private string SelectedUserId()
        {
            LookupItem u = _cboUser.SelectedItem as LookupItem;
            return _canPickUser && u != null ? u.Id : _session.UserId;
        }

        private void OnDialogKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F5)
            {
                Reload();
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.P && _btnPrint.Visible)
            {
                DoPrint();
                e.Handled = true;
            }
        }

        private void DoOpen()
        {
            if (_gridBills.CurrentRow == null)
                return;
            var bill = _gridBills.CurrentRow.Tag as TouchStatsBillRow;
            if (bill == null || string.IsNullOrEmpty(bill.Id))
                return;
            SelectedBillId = bill.Id;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void DoPrint()
        {
            if (!_canSeeMoney)
                return;
            _printCoordinator.Print(this, _btnPrint, _session.DatabasePath, _session, _data,
                _service.GetServerTimestamp(), SuppressPopup, null, null, null, delegate { });
        }

        protected override void ApplyDialogTheme()
        {
            _theme = ThemeManager.Current;
            base.ApplyDialogTheme();
            ThemeApplier.ApplyGrid(_gridBills, _theme);
            ThemeApplier.ApplyGrid(_gridItems, _theme);
            ThemeApplier.ApplyGrid(_gridCash, _theme);
            _dtDate.ApplyTheme(_theme, _theme.Background);
            _tabs.SurfaceColor = _theme.Background;
            _tabs.TrackColor = Draw.Mix(_theme.Background, _theme.Primary, 0.11f);
            _tabs.PillColor = _theme.Primary;
            _tabs.SelectedTextColor = _theme.OnPrimary;
            _tabs.TextColor = _theme.TextMuted;
            _lblEmpty.BackColor = _theme.Background;
            _lblEmpty.ForeColor = _theme.TextMuted;
            for (int i = 0; i < _sumCaptions.Length; i++)
            {
                if (_sumCaptions[i] == null)
                    continue;
                _sumCaptions[i].ForeColor = _theme.TextMuted;
                _sumValues[i].ForeColor = i == 8 ? _theme.Primary : _theme.Text;
            }
            Invalidate(true);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _bodyFont.Dispose();
                _headingFont.Dispose();
                _sumValueFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
