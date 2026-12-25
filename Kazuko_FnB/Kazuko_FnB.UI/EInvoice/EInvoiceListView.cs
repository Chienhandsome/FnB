using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Tab "Danh sách hóa đơn điện tử" (docs/specs/hoa-don-dien-tu/giao-dien.md §3): bill đã thanh toán trong kỳ
    /// kèm trạng thái HĐĐT; nút Xuất, Kiểm tra lại, Gửi tiếp, Tải PDF, Đánh dấu bỏ (admin), Nhật ký.
    /// </summary>
    internal sealed partial class EInvoiceListView : Panel
    {
        private sealed class StatusOption
        {
            public string Text;
            public EInvoiceStatus? Status;
            public bool NeedsManualOnly;
            public override string ToString() { return Text; }
        }

        private readonly UserSession _session;
        private EInvoiceService _service;
        private readonly DateBox _from = new DateBox();
        private readonly DateBox _to = new DateBox();
        private readonly LookupCombo _store = new LookupCombo { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        private readonly ComboBox _status = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        private readonly InputBox _search = new InputBox { Placeholder = "Số bill, số HĐ, người mua" };
        private readonly FlatButton _reload = new FlatButton { Text = "Tải lại (F5)", Tag = "primary" };
        private readonly FlowLayoutPanel _filters = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true };
        private readonly FlowLayoutPanel _actions = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true };
        private readonly Label _note = new Label { Dock = DockStyle.Top, AutoSize = false, AutoEllipsis = true, UseMnemonic = false };
        private readonly DataGridView _grid = new DataGridView { Dock = DockStyle.Fill };
        private readonly Label _footer = new Label { Dock = DockStyle.Bottom, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
        private readonly List<FieldFrame> _frames = new List<FieldFrame>();
        private readonly List<FlatButton> _buttons = new List<FlatButton>();
        private readonly FlatButton _btnIssue;
        private readonly FlatButton _btnCheck;
        private readonly FlatButton _btnSend;
        private readonly FlatButton _btnPdf;
        private readonly FlatButton _btnReplace;
        private readonly FlatButton _btnAbandon;
        private readonly FlatButton _btnRetryAuto;
        private readonly FlatButton _btnLog;
        private readonly FlatButton _btnExcel;

        private List<EInvoiceListRow> _rows = new List<EInvoiceListRow>();
        private bool _loading = true;
        private bool _busy;

        public EInvoiceListView(UserSession session)
        {
            _session = session;
            DoubleBuffered = true;
            float s = DeviceDpi / 96f;
            Font font = EInvoiceUi.Font();

            BuildFilters(s, font);
            _btnIssue = AddAction(s, font, "Xuất HĐĐT", "primary", delegate { DoIssue(); });
            _btnCheck = AddAction(s, font, "Kiểm tra lại", null, delegate { DoCheck(); });
            _btnSend = AddAction(s, font, "Gửi tiếp", null, delegate { DoSend(); });
            _btnPdf = AddAction(s, font, "Tải PDF", null, delegate { DoPdf(); });
            _btnReplace = AddAction(s, font, "Lập HĐ thay thế", null, delegate { DoReplace(); });
            _btnAbandon = AddAction(s, font, "Đánh dấu bỏ", "danger", delegate { DoAbandon(); });
            _btnRetryAuto = AddAction(s, font, "Thử tự động lại", null, delegate { DoRetryAuto(); });
            _btnLog = AddAction(s, font, "Nhật ký", null, delegate { DoLog(); });
            _btnExcel = AddAction(s, font, "Xuất Excel", "excel", delegate { DoExportExcel(); });
            // Đặt cạnh "Tải lại" ở hàng lọc (còn chỗ) để hàng nút thao tác không xuống dòng, lưới không bị đẩy thấp.
            _actions.Controls.Remove(_btnExcel);
            _btnExcel.Height = _reload.Height;
            _btnExcel.Margin = new Padding((int)(8 * s), (int)(2 * s), 0, (int)(2 * s));
            _filters.Controls.Add(_btnExcel);
            _btnAbandon.Visible = session.IsAdmin;
            _actions.Padding = new Padding((int)(8 * s), 0, (int)(8 * s), (int)(4 * s));
            BuildSummaryStrip(s);
            _note.Height = (int)(26 * s);
            _note.Padding = new Padding((int)(10 * s), 0, (int)(10 * s), 0);
            _note.Font = font;
            _footer.Height = (int)(30 * s);
            _footer.Padding = new Padding((int)(10 * s), 0, 0, 0);
            _footer.Font = EInvoiceUi.Font(10f, true);
            BuildGrid(s, font);

            Controls.Add(_grid);
            Controls.Add(_footer);
            Controls.Add(_note);
            Controls.Add(_summaryStrip);
            Controls.Add(_actions);
            Controls.Add(_filters);
            _grid.BringToFront();

            ThemeManager.ThemeChanged += OnThemeChanged;
            ApplyTheme(ThemeManager.Current);
            _loading = false;
            Reload();
        }

        // ------------------------------------------------------------------ Dựng giao diện

        private void BuildFilters(float s, Font font)
        {
            _filters.Padding = new Padding((int)(8 * s), (int)(6 * s), (int)(8 * s), (int)(4 * s));
            _from.Value = ServerClock.Today;
            _to.Value = ServerClock.Today;
            _from.Inner.Font = font;
            _to.Inner.Font = font;
            _store.Font = font;
            _status.Font = font;
            _search.Inner.Font = font;
            _store.SetItems(BuildSessionStoreItems());
            _store.SelectedIndex = 0;
            _store.CatalogLink = CatalogLinks.ForFilter(CatalogLinks.Stores(_session, LoadStoreFilterItems));
            _status.Items.Add(new StatusOption { Text = "Tất cả" });
            _status.Items.Add(new StatusOption { Text = "Cần xuất tay", NeedsManualOnly = true });
            foreach (EInvoiceStatus st in Enum.GetValues(typeof(EInvoiceStatus)))
                _status.Items.Add(new StatusOption { Text = EInvoiceStatusText.Of(st), Status = st });
            _status.SelectedIndex = 0;
            var storeFrame = new FieldFrame(_store, 0);
            var statusFrame = new FieldFrame(_status, 0);
            _frames.Add(_from);
            _frames.Add(_to);
            _frames.Add(storeFrame);
            _frames.Add(statusFrame);

            AddFilter(s, font, "Từ ngày", _from, 130);
            AddFilter(s, font, "Đến ngày", _to, 130);
            AddFilter(s, font, "Cửa hàng", storeFrame, 200);
            AddFilter(s, font, "Trạng thái", statusFrame, 150);
            AddFilter(s, font, "Tìm", _search, 200);
            _reload.Font = font;
            _reload.Icon = IconCatalog.Named("refresh");
            int reloadIconW = _reload.Icon != null ? (int)Math.Round((_reload.IconSize + 6) * s) : 0;
            int reloadW = Math.Max((int)(120 * s) + reloadIconW, TextRenderer.MeasureText(_reload.Text, font).Width + reloadIconW + (int)Math.Ceiling(26 * s));
            _reload.Size = new Size(reloadW, (int)(34 * s));
            _reload.Margin = new Padding((int)(6 * s), (int)(2 * s), 0, (int)(2 * s));
            _reload.Click += delegate { Reload(); };
            _filters.Controls.Add(_reload);

            _from.ValueChanged += delegate { if (!_loading) Reload(); };
            _to.ValueChanged += delegate { if (!_loading) Reload(); };
            _store.SelectedIndexChanged += delegate { if (!_loading) Reload(); };
            _status.SelectedIndexChanged += delegate { if (!_loading) ShowRows(); };
            _search.TextChanged += delegate { if (!_loading) ShowRows(); };
        }

        private void AddFilter(float s, Font font, string caption, Control field, int width)
        {
            // Nhãn và ô cùng một cụm để khi hẹp thì xuống dòng cùng nhau.
            int labelW = TextRenderer.MeasureText(caption, font).Width + (int)(6 * s);
            var group = new Panel
            {
                Size = new Size(labelW + (int)(2 * s) + (int)(width * s), (int)(38 * s)),
                Margin = new Padding((int)(4 * s), 0, (int)(8 * s), 0)
            };
            group.Controls.Add(new Label
            {
                Text = caption,
                AutoSize = false,
                Bounds = new Rectangle(0, (int)(2 * s), labelW, (int)(34 * s)),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = font
            });
            field.Bounds = new Rectangle(labelW + (int)(2 * s), (int)(3 * s), (int)(width * s), (int)(32 * s));
            group.Controls.Add(field);
            _filters.Controls.Add(group);
        }

        private FlatButton AddAction(float s, Font font, string text, string kind, EventHandler click)
        {
            var b = new FlatButton
            {
                Text = text,
                Tag = kind,
                Font = font,
                Size = new Size(Math.Max((int)(110 * s), TextRenderer.MeasureText(text, font).Width + (int)(28 * s)), (int)(36 * s)),
                Margin = new Padding((int)(4 * s), (int)(2 * s), (int)(4 * s), (int)(2 * s))
            };
            b.Click += click;
            _actions.Controls.Add(b);
            _buttons.Add(b);
            return b;
        }

        private void BuildGrid(float s, Font font)
        {
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.RowHeadersVisible = false;
            _grid.MultiSelect = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.AutoGenerateColumns = false;
            _grid.ShowCellToolTips = true;
            _grid.Font = font;
            _grid.RowTemplate.Height = (int)(30 * s);
            _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            _grid.ColumnHeadersHeight = (int)(32 * s);
            AddColumn(s, "Ngày", 140, false);
            AddColumn(s, "Số bill", 90, false);
            AddColumn(s, "Bàn", 90, false);
            AddColumn(s, "Tổng tiền", 110, true);
            AddColumn(s, "Trạng thái", 130, false);
            AddColumn(s, "Tự động", 125, false);
            AddColumn(s, "Loại", 75, false);
            AddColumn(s, "Ký hiệu", 85, false);
            AddColumn(s, "Số HĐ", 75, false);
            AddColumn(s, "Mã CQT", 150, false);
            AddColumn(s, "Người mua", 170, false);
            AddColumn(s, "Nhà cung cấp", 110, false);
            AddColumn(s, "Lỗi", 200, false);
            _grid.Columns[_grid.Columns.Count - 1].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            _grid.Columns[_grid.Columns.Count - 1].MinimumWidth = (int)(120 * s);
            _grid.SelectionChanged += delegate { UpdateButtons(); };
            _grid.CellDoubleClick += delegate(object sender, DataGridViewCellEventArgs e) { if (e.RowIndex >= 0 && _btnIssue.Enabled) DoIssue(); };
        }

        private void AddColumn(float s, string header, int width, bool money)
        {
            var col = new DataGridViewTextBoxColumn { HeaderText = header, Width = (int)(width * s), SortMode = DataGridViewColumnSortMode.NotSortable };
            if (money)
            {
                col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
            _grid.Columns.Add(col);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.F5)
            {
                Reload();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // ------------------------------------------------------------------ Dữ liệu

        private EInvoiceService Service
        {
            get
            {
                if (_service == null)
                    _service = new EInvoiceService(_session.DatabasePath);
                return _service;
            }
        }

        private IList<LookupItem> BuildSessionStoreItems()
        {
            var items = new List<LookupItem> { new LookupItem { Id = "", Name = "Tất cả" } };
            if (_session.Stores != null)
                foreach (StoreRecord st in _session.Stores)
                    items.Add(new LookupItem { Id = st.Id, Name = st.Name });
            return items;
        }

        private IList<LookupItem> LoadStoreFilterItems()
        {
            if (_session == null || string.IsNullOrEmpty(_session.DatabasePath))
                return BuildSessionStoreItems();
            try
            {
                var repo = new FormRepository(_session.DatabasePath);
                List<LookupItem> allStores = repo.LoadAll("DCUAHANG");
                List<string> userIds = _session.Stores == null
                    ? new List<string>()
                    : _session.Stores.Select(x => x.Id).ToList();
                if (!_session.IsAdmin && userIds.Count == 0 && !string.IsNullOrEmpty(_session.UserId))
                    userIds = repo.LoadStoresOfUser(_session.UserId).Select(x => x.Id).ToList();
                List<string> allowed = FundLedgerRules.AllowedStores(_session.IsAdmin, allStores.Select(x => x.Id).ToList(), userIds);
                var items = new List<LookupItem> { new LookupItem { Id = "", Name = "Tất cả" } };
                foreach (LookupItem st in allStores)
                    if (allowed.Contains(st.Id))
                        items.Add(st);
                return items;
            }
            catch (DataAccessException)
            {
                return BuildSessionStoreItems();
            }
        }

        private void Reload()
        {
            if (_busy)
                return;
            var selStore = _store.SelectedItem as LookupItem;
            string storeId = selStore == null ? "" : (selStore.Id ?? "");
            try
            {
                _rows = Service.ListRows(_from.Value, _to.Value, storeId);
                bool configured = Service.LoadConnections().Any(c => c.IsActive);
                _note.Text = !configured
                    ? "Chưa cấu hình kết nối hóa đơn điện tử." + (_session.IsAdmin ? " Vào HĐĐT > Cấu hình kết nối." : " Báo quản trị viên cấu hình.")
                    : "";
                _note.Visible = _note.Text.Length > 0;
            }
            catch (Exception ex)
            {
                _rows = new List<EInvoiceListRow>();
                _note.Text = "Không tải được danh sách hóa đơn điện tử: " + UserError.Text(ex);
                _note.Visible = true;
            }
            ShowRows();
        }

        private IEnumerable<EInvoiceListRow> Filtered()
        {
            var opt = _status.SelectedItem as StatusOption;
            string q = (_search.Text ?? "").Trim();
            foreach (EInvoiceListRow r in _rows)
            {
                if (opt != null && opt.NeedsManualOnly)
                {
                    if (r.AutoItem == null || r.AutoItem.State != EInvoiceAutoState.NeedsManual)
                        continue;
                }
                else if (opt != null && opt.Status.HasValue && r.Status != opt.Status.Value)
                {
                    continue;
                }
                if (q.Length > 0 && !Matches(r, q))
                    continue;
                yield return r;
            }
        }

        private static bool Matches(EInvoiceListRow r, string q)
        {
            Func<string, bool> has = v => !string.IsNullOrEmpty(v) && v.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
            if (has(r.Bill.BillNumber))
                return true;
            EInvoiceRecord rec = r.Record;
            return rec != null && (has(rec.InvoiceNumber) || (rec.Buyer != null
                && (has(rec.Buyer.BuyerName) || has(rec.Buyer.CompanyName) || has(rec.Buyer.TaxCode))));
        }

        private void ShowRows()
        {
            string keep = Selected() == null ? null : Selected().Bill.Id;
            _grid.Rows.Clear();
            List<EInvoiceListRow> visibleRows = Filtered().ToList();
            int count = 0, needsManual = 0;
            foreach (EInvoiceListRow r in visibleRows)
            {
                EInvoiceRecord rec = r.Record;
                string status = EInvoiceStatusText.Of(r.Status) + (r.BillChanged ? " · Bill đã đổi" : "");
                string autoText = EInvoiceAutoRules.FormatAutoStateText(r.AutoItem);
                string errorText = rec != null
                    ? (string.IsNullOrEmpty(rec.LastError) ? r.ReplacesText : rec.LastError)
                    : (r.AutoItem != null ? (r.AutoItem.Reason ?? "") : "");
                int i = _grid.Rows.Add(
                    r.Bill.Ngay.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
                    r.Bill.BillNumber,
                    r.Bill.TableName,
                    EInvoiceUi.Money(r.Bill.TongCong),
                    status,
                    autoText,
                    rec == null ? "" : rec.IsReplacement ? "Thay thế" : "Gốc",
                    rec == null ? "" : rec.Symbol,
                    rec == null ? "" : rec.InvoiceNumber,
                    rec == null ? "" : rec.TaxAuthorityCode,
                    rec == null ? "" : (rec.Buyer == null ? "Khách lẻ" : rec.Buyer.DisplayName),
                    rec == null ? "" : EInvoiceProviderRegistry.NameOf(rec.ProviderCode),
                    errorText);
                DataGridViewRow row = _grid.Rows[i];
                row.Tag = r;
                row.Cells[AutoColumn].ToolTipText = EInvoiceAutoRules.FormatAutoTooltip(r.AutoItem);
                row.Cells[ErrorColumn].ToolTipText = rec != null ? rec.LastError : (r.AutoItem != null ? r.AutoItem.Reason : "");
                count++;
                if (r.AutoItem != null && r.AutoItem.State == EInvoiceAutoState.NeedsManual)
                    needsManual++;
                if (keep != null && r.Bill.Id == keep)
                {
                    _grid.ClearSelection();
                    row.Selected = true;
                    _grid.CurrentCell = row.Cells[0];
                }
            }
            EInvoiceListSummary summary = EInvoiceListSummaryCalculator.Calculate(visibleRows);
            UpdateSummaryCards(summary);
            _footer.Text = "Số bill: " + count + "     Đã xuất thành công: " + summary.IssuedBillCount
                + "     Tổng tiền đã xuất: " + EInvoiceUi.Money(summary.Total)
                + "     Cần xuất tay: " + needsManual;
            PaintRows(ThemeManager.Current);
            UpdateButtons();
        }

        private const int StatusColumn = 4;
        private const int AutoColumn = 5;
        private const int ErrorColumn = 12;

        private EInvoiceListRow Selected()
        {
            return _grid.SelectedRows.Count == 0 ? null : _grid.SelectedRows[0].Tag as EInvoiceListRow;
        }

        // ------------------------------------------------------------------ Giao diện

        private void OnThemeChanged(object sender, EventArgs e)
        {
            ApplyTheme(ThemeManager.Current);
        }

        public void ApplyTheme(ThemeTokens t)
        {
            ThemeApplier.Apply(this, t);
            BackColor = t.Background;
            _filters.BackColor = t.Background;
            _actions.BackColor = t.Background;
            foreach (FieldFrame frame in _frames)
                frame.ApplyTheme(t, t.Background);
            foreach (FlatButton b in _buttons)
                ThemeApplier.ApplyButton(b, t, b.Tag as string);
            ThemeApplier.ApplyButton(_reload, t, "primary");
            ThemeApplier.ApplyGrid(_grid, t);
            _note.ForeColor = t.Danger;
            _footer.BackColor = t.Surface;
            _footer.ForeColor = t.Text;
            ApplySummaryTheme(t);
            PaintRows(t);
        }

        /// <summary>Dòng "Bill đã đổi" nền cảnh báo; Lỗi/Bị từ chối chữ đỏ (theo token).</summary>
        private void PaintRows(ThemeTokens t)
        {
            Color warn = Draw.Mix(t.Surface, t.Danger, 0.18f);
            foreach (DataGridViewRow row in _grid.Rows)
            {
                var r = row.Tag as EInvoiceListRow;
                if (r == null)
                    continue;
                row.DefaultCellStyle.BackColor = r.BillChanged ? warn : Color.Empty;
                bool bad = r.Status == EInvoiceStatus.Failed || r.Status == EInvoiceStatus.Rejected || r.Status == EInvoiceStatus.Unknown;
                row.Cells[StatusColumn].Style.ForeColor = bad ? t.Danger : r.Status == EInvoiceStatus.Succeeded ? t.Success : Color.Empty;
                EInvoiceAutoItem ai = r.AutoItem;
                row.Cells[AutoColumn].Style.ForeColor = ai == null ? Color.Empty
                    : ai.State == EInvoiceAutoState.NeedsManual ? t.Danger
                    : ai.State == EInvoiceAutoState.Done ? t.Success
                    : Color.Empty;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ThemeManager.ThemeChanged -= OnThemeChanged;
                DisposeSummaryStrip();
            }
            base.Dispose(disposing);
        }
    }
}
