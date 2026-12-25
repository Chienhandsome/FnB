using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.MilkTea
{
    /// <summary>
    /// Hộp thoại "ĐƠN ĐANG CHỜ" (bản Desktop, docs/specs/kivaro-tra-sua/giao-dien.md §2):
    /// liệt kê các đơn chưa thanh toán tại quầy (số đơn, giờ mở, số ly, tổng tiền), mới nhất trước;
    /// chọn hoặc nhấp đúp để mở lại đơn. Ẩn cột tổng tiền khi thiếu quyền FuncXemDonGia.
    /// </summary>
    internal sealed class CounterWaitingOrdersDialog : ThemedDialog
    {
        internal static Func<TableService, CounterOpenOrder> PromptOverrideForTest { get; set; }

        private readonly TableService _service;
        private readonly bool _canViewPrice;
        private readonly DataGridView _grid = new DataGridView { Dock = DockStyle.Fill };
        private readonly Label _lblEmpty = new Label
        {
            Dock = DockStyle.Fill,
            Text = "Hiện chưa có đơn đang chờ tại quầy.",
            TextAlign = ContentAlignment.MiddleCenter,
            Visible = false
        };
        private readonly FlatButton _btnOpen;
        private readonly FlatButton _btnRefresh;
        private readonly Font _bodyFont;
        private readonly Font _boldFont;
        private List<CounterOpenOrder> _orders = new List<CounterOpenOrder>();

        public CounterOpenOrder SelectedOrder { get; private set; }
        internal DataGridView GridForTest { get { return _grid; } }
        internal IList<CounterOpenOrder> OrdersForTest { get { return _orders; } }
        internal FlatButton OpenButtonForTest { get { return _btnOpen; } }

        public CounterWaitingOrdersDialog(TableService service)
            : base("ĐƠN ĐANG CHỜ", "Chọn đơn tại quầy chưa thanh toán để mở lại (nhấp đúp để mở nhanh)", 560, 420)
        {
            if (service == null)
                throw new ArgumentNullException("service");
            _service = service;
            _canViewPrice = _service.CanViewPrice();

            float s = Dpi;
            _bodyFont = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);
            _boldFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize, FontStyle.Bold);

            FlatButton btnClose = AddButton("Đóng", null, delegate { DialogResult = DialogResult.Cancel; Close(); });
            _btnOpen = AddButton("Mở đơn", "primary", delegate { AcceptSelected(); });
            _btnRefresh = AddButton("Làm mới", null, delegate { ReloadData(); });
            CancelButton = btnClose;
            AcceptButton = _btnOpen;

            BuildGrid(s);
            _lblEmpty.Font = _bodyFont;
            Body.Controls.Add(_grid);
            Body.Controls.Add(_lblEmpty);
            _grid.BringToFront();

            ApplyDialogTheme();
            ReloadData();
        }

        public static CounterOpenOrder Ask(IWin32Window owner, TableService service, bool suppressPopup = false)
        {
            if (PromptOverrideForTest != null)
                return PromptOverrideForTest(service);
            if (suppressPopup || service == null)
                return null;
            using (var dlg = new CounterWaitingOrdersDialog(service))
            {
                return dlg.ShowDialog(owner) == DialogResult.OK ? dlg.SelectedOrder : null;
            }
        }

        private void BuildGrid(float s)
        {
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.MultiSelect = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.RowHeadersVisible = false;
            _grid.AutoGenerateColumns = false;
            _grid.Font = _bodyFont;
            _grid.ColumnHeadersDefaultCellStyle.Font = _boldFont;
            _grid.ColumnHeadersHeight = (int)(32 * s);
            _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            _grid.RowTemplate.Height = Math.Max((int)(34 * s), 32);
            _grid.DataError += delegate (object sender, DataGridViewDataErrorEventArgs e) { e.ThrowException = false; };
            _grid.CellDoubleClick += delegate (object sender, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex >= 0)
                    AcceptSelected();
            };
            _grid.SelectionChanged += delegate { UpdateOpenButton(); };

            var colOrder = new DataGridViewTextBoxColumn
            {
                Name = "colOrderNo",
                HeaderText = "Số đơn",
                Width = (int)(110 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            colOrder.DefaultCellStyle.Font = _boldFont;
            _grid.Columns.Add(colOrder);

            var colTime = new DataGridViewTextBoxColumn
            {
                Name = "colOpenedAt",
                HeaderText = "Giờ mở",
                Width = (int)(120 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            colTime.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            _grid.Columns.Add(colTime);

            var colCups = new DataGridViewTextBoxColumn
            {
                Name = "colCupCount",
                HeaderText = "Số ly",
                Width = (int)(90 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            colCups.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _grid.Columns.Add(colCups);

            var colTotal = new DataGridViewTextBoxColumn
            {
                Name = "colTotal",
                HeaderText = "Tổng tiền",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                SortMode = DataGridViewColumnSortMode.NotSortable,
                Visible = _canViewPrice
            };
            colTotal.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _grid.Columns.Add(colTotal);
        }

        public void ReloadData()
        {
            _orders = _service.LoadCounterOpenOrders() ?? new List<CounterOpenOrder>();
            _grid.Rows.Clear();
            for (int i = 0; i < _orders.Count; i++)
            {
                CounterOpenOrder o = _orders[i];
                string totalCell = _canViewPrice ? NumberInput.FormatForDisplay(o.TotalAmount, 0, true) : "";
                int idx = _grid.Rows.Add(
                    o.OrderNo ?? "",
                    o.OpenedAt.ToString("HH:mm"),
                    NumberInput.FormatForDisplay(o.CupCount, 2, true),
                    totalCell);
                _grid.Rows[idx].Tag = o;
            }

            bool empty = _orders.Count == 0;
            _lblEmpty.Visible = empty;
            _grid.Visible = !empty;
            if (!empty)
            {
                _grid.ClearSelection();
                _grid.Rows[0].Selected = true;
                _grid.CurrentCell = _grid.Rows[0].Cells[0];
            }
            UpdateOpenButton();
        }

        private void UpdateOpenButton()
        {
            _btnOpen.Enabled = _grid.CurrentRow != null && _grid.CurrentRow.Tag is CounterOpenOrder;
        }

        private void AcceptSelected()
        {
            if (_grid.CurrentRow == null)
                return;
            var picked = _grid.CurrentRow.Tag as CounterOpenOrder;
            if (picked == null)
                return;
            SelectedOrder = picked;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            ThemeTokens t = ThemeManager.Current;
            ThemeApplier.Apply(_grid, t);
            _lblEmpty.ForeColor = t.TextMuted;
            _lblEmpty.BackColor = t.Surface;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _bodyFont.Dispose();
                _boldFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
