using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    internal enum TouchCustomerPickAction
    {
        Cancel = 0,
        Select = 1,
        Clear = 2
    }

    internal sealed class TouchCustomerPickResult
    {
        public TouchCustomerPickAction Action { get; set; }
        public string CustomerId { get; set; }
        public bool CustomerEdited { get; set; }
    }

    /// <summary>
    /// Hộp chọn khách hàng toàn màn hình "TÌM KIẾM" mở từ ô KHÁCH HÀNG trên màn gọi món cảm ứng
    /// (khach-hang-tru-diem.md §2, bố cục goc-chon-khach.jpg):
    /// lưới 4x4 (trái: mã khách, phải: tên) có bánh răng (khóa touch.customers), lọc không dấu theo tên/mã/SĐT,
    /// bàn phím QWERTY tự vẽ, và 4 nút THÊM MỚI, CHỈNH SỬA, XÓA TRỐNG, THOÁT.
    /// </summary>
    internal sealed class TouchCustomerSearchDialog : BaseForm, IScreenPreview
    {
        internal static Func<string, TouchCustomerPickResult> PromptOverrideForTest { get; set; }

        public const int DefaultColumns = 4;
        public const int DefaultRows = 4;

        private readonly UserSession _session;
        private readonly TableService _service;
        private readonly string _currentCustomerId;
        private readonly bool _built;

        private readonly List<CustomerLookupItem> _allCustomers = new List<CustomerLookupItem>();
        private readonly List<CustomerLookupItem> _filtered = new List<CustomerLookupItem>();
        private bool _anyEdited;

        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label { Text = "TÌM KIẾM" };
        private readonly TouchPagedGrid _resultGrid = new TouchPagedGrid(DefaultColumns, DefaultRows, -0.5f);
        private readonly Panel _searchBar = new Panel();
        private readonly Label _lblQuery = new Label { Text = "Tìm khách" };
        private readonly TextBox _txtQuery = new TextBox { MaxLength = 120 };
        private readonly TouchButton _btnClearQuery = new TouchButton { Text = "Xóa" };
        private readonly TouchQwertyKeyboard _keyboard = new TouchQwertyKeyboard();
        private readonly Panel _bottomBar = new Panel();
        private readonly TouchButton _btnAdd = new TouchButton { Text = "THÊM MỚI" };
        private readonly TouchButton _btnEdit = new TouchButton { Text = "CHỈNH SỬA" };
        private readonly TouchButton _btnClearCustomer = new TouchButton { Text = "XÓA TRỐNG" };
        private readonly TouchButton _btnExit = new TouchButton { Text = "THOÁT" };

        private readonly Font _titleFont;
        private readonly Font _labelFont;
        private readonly Font _inputFont;
        private readonly Font _btnFont;

        public TouchCustomerPickResult Result { get; private set; }
        internal bool SuppressPopup { get; set; }
        internal string LastWarningForTest { get; private set; }

        internal TouchPagedGrid ResultGridForTest { get { return _resultGrid; } }
        internal TextBox SearchBoxForTest { get { return _txtQuery; } }
        internal TouchQwertyKeyboard KeyboardForTest { get { return _keyboard; } }
        internal TouchButton ClearQueryButtonForTest { get { return _btnClearQuery; } }
        internal TouchButton AddButtonForTest { get { return _btnAdd; } }
        internal TouchButton EditButtonForTest { get { return _btnEdit; } }
        internal TouchButton ClearCustomerButtonForTest { get { return _btnClearCustomer; } }
        internal TouchButton ExitButtonForTest { get { return _btnExit; } }
        internal IList<CustomerLookupItem> FilteredCustomersForTest { get { return _filtered; } }

        public TouchCustomerSearchDialog(UserSession session, TableService service, string currentCustomerId)
        {
            if (session == null)
                throw new ArgumentNullException("session");
            _session = session;
            _service = service ?? new TableService(session);
            _currentCustomerId = currentCustomerId ?? "";
            Result = new TouchCustomerPickResult { Action = TouchCustomerPickAction.Cancel };

            Text = "TÌM KIẾM";
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.PayBackground;

            _titleFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);
            _labelFont = TouchPalette.CreateHeadingFont(0.5f, FontStyle.Bold);
            _inputFont = TouchPalette.CreateHeadingFont(2.5f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(1.5f, FontStyle.Bold);

            BuildControls();
            ApplySavedGridConfig();
            ReloadCustomers();
            UpdateActionPermissions();
            _built = true;
            PerformLayout();
        }

        public static TouchCustomerPickResult Ask(
            IWin32Window owner,
            UserSession session,
            TableService service,
            string currentCustomerId,
            bool suppressPopup = false)
        {
            if (PromptOverrideForTest != null)
                return PromptOverrideForTest(currentCustomerId);
            if (suppressPopup)
                return new TouchCustomerPickResult { Action = TouchCustomerPickAction.Cancel };
            using (var dlg = new TouchCustomerSearchDialog(session, service, currentCustomerId))
            {
                dlg.ShowDialog(owner);
                return dlg.Result ?? new TouchCustomerPickResult { Action = TouchCustomerPickAction.Cancel };
            }
        }

        public static TouchCustomerSearchDialog CreateForPreview(UserSession session)
        {
            var svc = new TableService(session);
            var form = new TouchCustomerSearchDialog(session, svc, null);
            form.SuppressPopup = true;
            form.WindowState = FormWindowState.Normal;
            form.Size = new Size(1366, 768);
            return form;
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

        internal int FindCustomerIndexForTest(string customerId)
        {
            for (int i = 0; i < _filtered.Count; i++)
            {
                if (string.Equals(_filtered[i].Id, customerId, StringComparison.Ordinal))
                    return i;
            }
            return -1;
        }

        private void BuildControls()
        {
            _header.BackColor = TouchPalette.PayHeaderBack;
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.PayHeaderBack;
            _lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            _header.Controls.Add(_lblTitle);

            _resultGrid.SurfaceBackColor = TouchPalette.BillSurface;
            _resultGrid.CellGap = 5;
            _resultGrid.EmptyText = "Không tìm thấy khách hàng phù hợp.";
            _resultGrid.ShowSettingsButton = true;
            _resultGrid.TileTapped += OnResultTapped;
            _resultGrid.SettingsRequested += delegate { OpenGridSettings(); };

            _searchBar.BackColor = TouchPalette.PayBackground;
            _lblQuery.Font = _labelFont;
            _lblQuery.ForeColor = TouchPalette.TextLight;
            _lblQuery.BackColor = TouchPalette.PayBackground;
            _lblQuery.TextAlign = ContentAlignment.MiddleLeft;

            _txtQuery.Font = _inputFont;
            _txtQuery.BackColor = TouchPalette.InputSurface;
            _txtQuery.ForeColor = TouchPalette.TextDark;
            _txtQuery.TextChanged += delegate { ApplyFilter(); };

            _btnClearQuery.Font = _btnFont;
            _btnClearQuery.FillColor = TouchPalette.WarningButtonBack;
            _btnClearQuery.ForeColor = TouchPalette.TextLight;
            _btnClearQuery.PreventFocus = true;
            _btnClearQuery.Click += delegate
            {
                _txtQuery.Text = "";
                _txtQuery.Focus();
            };
            _searchBar.Controls.AddRange(new Control[] { _lblQuery, _txtQuery, _btnClearQuery });

            _keyboard.AttachTarget(() => _txtQuery);
            _keyboard.CloseRequested += delegate { FinishCancel(); };

            _bottomBar.BackColor = TouchPalette.PayBackground;
            SetupBottomBtn(_btnAdd, TouchPalette.PayDenomBack);
            SetupBottomBtn(_btnEdit, TouchPalette.PayDenomBack);
            SetupBottomBtn(_btnClearCustomer, TouchPalette.NeutralButtonBack);
            SetupBottomBtn(_btnExit, TouchPalette.PayCancelBack);

            _btnAdd.Click += delegate { DoAddCustomer(); };
            _btnEdit.Click += delegate { DoEditCustomer(); };
            _btnClearCustomer.Click += delegate { FinishClear(); };
            _btnExit.Click += delegate { FinishCancel(); };

            _bottomBar.Controls.AddRange(new Control[] { _btnAdd, _btnEdit, _btnClearCustomer, _btnExit });

            Controls.AddRange(new Control[] { _header, _resultGrid, _searchBar, _keyboard, _bottomBar });
            Shown += delegate { _txtQuery.Focus(); };
        }

        private void SetupBottomBtn(TouchButton btn, Color fill)
        {
            btn.Font = _btnFont;
            btn.FillColor = fill;
            btn.ForeColor = TouchPalette.TextLight;
        }

        private void UpdateActionPermissions()
        {
            _btnAdd.Enabled = CustomerRules.Can(_session, RoleModes.Add);
            _btnEdit.Enabled = !string.IsNullOrEmpty(_currentCustomerId) && CustomerRules.Can(_session, RoleModes.Edit);
        }

        private void ReloadCustomers()
        {
            _allCustomers.Clear();
            List<CustomerLookupItem> loaded = _service.LoadCustomers();
            if (loaded != null)
                _allCustomers.AddRange(loaded);
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            _filtered.Clear();
            List<CustomerLookupItem> matched = CustomerRules.FilterLookup(_allCustomers, _txtQuery.Text);
            _filtered.AddRange(matched);

            var tiles = new List<TouchGridTile>(_filtered.Count);
            for (int i = 0; i < _filtered.Count; i++)
            {
                CustomerLookupItem c = _filtered[i];
                bool selected = !string.IsNullOrEmpty(_currentCustomerId)
                    && string.Equals(c.Id, _currentCustomerId, StringComparison.Ordinal);
                tiles.Add(new TouchGridTile
                {
                    Tag = c,
                    IsItemRow = true,
                    Title = c.Code ?? "",
                    RightTopText = c.Name ?? "",
                    BackColor = TouchPalette.OpenBillTileBack,
                    IsSelected = selected,
                    ColumnValues = BuildCustomerColumnValues(c)
                });
            }
            _resultGrid.SetItems(tiles, true);
        }

        private void OnResultTapped(object sender, TouchTileTapEventArgs e)
        {
            var cust = e.Tile != null ? e.Tile.Tag as CustomerLookupItem : null;
            if (cust == null || string.IsNullOrEmpty(cust.Id))
                return;
            Result = new TouchCustomerPickResult
            {
                Action = TouchCustomerPickAction.Select,
                CustomerId = cust.Id,
                CustomerEdited = _anyEdited
            };
            DialogResult = DialogResult.OK;
            Close();
        }

        private void DoAddCustomer()
        {
            if (!_btnAdd.Enabled)
                return;
            string savedId = TouchCustomerEditDialog.Ask(this, _session, null, SuppressPopup);
            if (string.IsNullOrEmpty(savedId))
                return;
            // §3: Lưu khách mới xong thì gắn luôn khách đó vào hóa đơn.
            Result = new TouchCustomerPickResult
            {
                Action = TouchCustomerPickAction.Select,
                CustomerId = savedId,
                CustomerEdited = true
            };
            DialogResult = DialogResult.OK;
            Close();
        }

        private void DoEditCustomer()
        {
            if (!_btnEdit.Enabled || string.IsNullOrEmpty(_currentCustomerId))
                return;
            string savedId = TouchCustomerEditDialog.Ask(this, _session, _currentCustomerId, SuppressPopup);
            if (string.IsNullOrEmpty(savedId))
                return;
            _anyEdited = true;
            ReloadCustomers();
        }

        private void FinishClear()
        {
            Result = new TouchCustomerPickResult
            {
                Action = TouchCustomerPickAction.Clear,
                CustomerId = null,
                CustomerEdited = _anyEdited
            };
            DialogResult = DialogResult.OK;
            Close();
        }

        private void FinishCancel()
        {
            Result = new TouchCustomerPickResult
            {
                Action = TouchCustomerPickAction.Cancel,
                CustomerId = null,
                CustomerEdited = _anyEdited
            };
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void ApplySavedGridConfig()
        {
            TouchGridConfig saved = TouchGridSettingsStore.Load(
                TouchGridDefaults.KeyCustomers,
                TouchGridDefaults.CreateCustomersDefault());
            if (saved != null)
                _resultGrid.ApplyGridConfig(saved);
        }

        private void OpenGridSettings()
        {
            TouchGridConfig defaultTemplate = TouchGridDefaults.CreateCustomersDefault();
            TouchGridConfig current = _resultGrid.GridConfig != null
                ? _resultGrid.GridConfig.Clone()
                : defaultTemplate.Clone();
            current.GridKey = TouchGridDefaults.KeyCustomers;

            TouchGridConfig updated = TouchColumnChooserForm.Ask(
                this,
                "Khách hàng",
                current,
                BuildSampleTile(),
                SuppressPopup);
            if (updated == null)
                return;
            updated.GridKey = TouchGridDefaults.KeyCustomers;
            try
            {
                TouchGridSettingsStore.Save(updated);
            }
            catch (IOException ex)
            {
                Warn("Không lưu được thiết lập lưới: " + UserError.Text(ex));
            }
            catch (UnauthorizedAccessException ex)
            {
                Warn("Không lưu được thiết lập lưới: " + UserError.Text(ex));
            }
            _resultGrid.ApplyGridConfig(updated);
        }

        private static Dictionary<string, string> BuildCustomerColumnValues(CustomerLookupItem cust)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            values[TouchGridDefaults.FieldMaKhach] = cust != null ? (cust.Code ?? "") : "";
            values[TouchGridDefaults.FieldName] = cust != null ? (cust.Name ?? "") : "";
            return values;
        }

        private TouchGridTile BuildSampleTile()
        {
            string sampleCode = "KH00001";
            string sampleName = "Nguyễn Văn An";
            if (_filtered.Count > 0)
            {
                CustomerLookupItem c = _filtered[0];
                if (!string.IsNullOrEmpty(c.Code)) sampleCode = c.Code;
                if (!string.IsNullOrEmpty(c.Name)) sampleName = c.Name;
            }
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            values[TouchGridDefaults.FieldMaKhach] = sampleCode;
            values[TouchGridDefaults.FieldName] = sampleName;
            return new TouchGridTile
            {
                IsItemRow = true,
                Title = sampleCode,
                RightTopText = sampleName,
                BackColor = TouchPalette.OpenBillTileBack,
                ColumnValues = values
            };
        }

        private void Warn(string message)
        {
            LastWarningForTest = message;
            if (!SuppressPopup)
                Msg.Warning(this, message);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
                FinishCancel();
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (!_built || w < 480 || h < 360)
                return;

            float s = DeviceDpi / 96f;
            int pad = Math.Max(6, (int)(8 * s));
            int gap = Math.Max(4, (int)(6 * s));
            int cw = w - pad * 2;

            int headerH = Math.Max(36, Math.Min((int)(44 * s), h * 6 / 100));
            _header.SetBounds(pad, pad, cw, headerH);
            _lblTitle.SetBounds(pad, 0, Math.Max(60, cw - pad * 2), headerH);

            int bottomH = Math.Max(44, Math.Min((int)(52 * s), h * 7 / 100));
            int bottomY = h - pad - bottomH;
            _bottomBar.SetBounds(pad, bottomY, cw, bottomH);
            int btnW = Math.Max((int)(120 * s), cw * 14 / 100);
            _btnAdd.SetBounds(0, 0, btnW, bottomH);
            _btnEdit.SetBounds(btnW + gap, 0, btnW, bottomH);
            _btnExit.SetBounds(cw - btnW, 0, btnW, bottomH);
            _btnClearCustomer.SetBounds(_btnExit.Left - gap - btnW, 0, btnW, bottomH);

            int kbH = Math.Max((int)(200 * s), Math.Min((int)(260 * s), h * 33 / 100));
            int kbY = bottomY - gap - kbH;
            _keyboard.SetBounds(pad, kbY, cw, kbH);

            int barH = Math.Max(38, (int)(42 * s));
            int barY = kbY - gap - barH;
            _searchBar.SetBounds(pad, barY, cw, barH);
            int lblW = (int)(108 * s);
            int clearW = (int)(92 * s);
            int txtW = Math.Max(120, cw - lblW - clearW - gap * 2);
            _lblQuery.SetBounds(0, 0, lblW, barH);
            _txtQuery.SetBounds(lblW + gap, (barH - _txtQuery.PreferredHeight) / 2, txtW, barH);
            _btnClearQuery.SetBounds(cw - clearW, 0, clearW, barH);

            int gridY = _header.Bottom + gap;
            int gridH = Math.Max(120, barY - gap - gridY);
            _resultGrid.SetBounds(pad, gridY, cw, gridH);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _labelFont.Dispose();
                _inputFont.Dispose();
                _btnFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
