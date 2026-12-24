using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI
{
    internal sealed partial class ActivityLogView
    {
        private void BuildLeftPane(float s)
        {
            _leftTitle.Font = _headingFont;
            _leftTitle.Height = (int)(30 * s);
            _leftTitle.Padding = new Padding((int)(10 * s), 0, (int)(8 * s), 0);

            _billSearchPanel.Padding = new Padding((int)(8 * s), (int)(4 * s), (int)(8 * s), (int)(6 * s));
            _billSearchPanel.Height = (int)(46 * s);
            _billSearchPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 58 * s));
            _billSearchPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            _billSearchPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 36 * s));

            _txtBillNumber.Inner.Font = _bodyFont;
            _txtBillNumber.Placeholder = "Nhập số HĐ...";
            _txtBillNumber.Height = (int)(32 * s);
            _txtBillNumber.Dock = DockStyle.Fill;
            _txtBillNumber.Margin = new Padding(0, (int)(2 * s), 0, (int)(2 * s));
            _txtBillNumber.Inner.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    ReloadBills();
                }
            };

            var lblBill = new Label
            {
                Text = "Số HĐ",
                AutoSize = false,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = _bodyFont,
                Margin = new Padding(0, (int)(2 * s), 0, (int)(2 * s))
            };
            _billSearchPanel.Controls.Add(lblBill, 0, 0);
            _billSearchPanel.Controls.Add(_txtBillNumber, 1, 0);

            ConfigureGrid(_billGrid, s);
            AddTextColumn(_billGrid, s, "colBillName", "Hóa đơn", 118);
            AddTextColumn(_billGrid, s, "colBillTable", "Bàn", 92);
            DataGridViewTextBoxColumn statusCol = AddTextColumn(_billGrid, s, "colBillStatus", "Trạng thái", 120);
            statusCol.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            statusCol.MinimumWidth = (int)(110 * s);

            _billGrid.CellFormatting += BillGrid_CellFormatting;
            _billGrid.SelectionChanged += delegate
            {
                if (!_loading && _mode == ActivityLogViewMode.ByBill)
                    ReloadLogs();
            };

            _billEmpty.Font = _bodyFont;
            _billEmpty.Height = (int)(32 * s);

            _split.Panel1.Controls.Add(_billGrid);
            _split.Panel1.Controls.Add(_billEmpty);
            _split.Panel1.Controls.Add(_billSearchPanel);
            _split.Panel1.Controls.Add(_leftTitle);
            _billGrid.BringToFront();
        }

        private void PlaceSplit()
        {
            if (_splitPlaced || _split.Panel1Collapsed)
                return;
            float s = DeviceDpi / 96f;
            int want = (int)(380 * s);
            if (_split.Width > want + (int)(320 * s))
            {
                _split.SplitterDistance = want;
                _splitPlaced = true;
            }
        }

        public void ReloadBills()
        {
            _loading = true;
            try
            {
                _truncated = false;
                _bills = _logger.LoadBills(_fromDate.Value, _toDate.Value, _txtBillNumber.Text);
                _billGrid.Rows.Clear();
                foreach (ActivityBillItem bill in _bills)
                {
                    int idx = _billGrid.Rows.Add(bill.Number, bill.TableName, bill.StatusText);
                    _billGrid.Rows[idx].Tag = bill;
                }
                _billGrid.ClearSelection();
                _billGrid.CurrentCell = null;
                _billEmpty.Visible = _bills.Count == 0;

                // Chưa chọn hóa đơn ở lưới trái → lưới phải trống (spec gốc §1).
                _logs.Clear();
                _logGrid.Rows.Clear();
                _logEmpty.Text = "Chọn một hóa đơn bên trái để xem chi tiết thao tác";
                _logEmpty.Visible = true;
                UpdateFooter(0, 0);
            }
            catch (DataAccessException ex)
            {
                _bills.Clear();
                _billGrid.Rows.Clear();
                _logs.Clear();
                _logGrid.Rows.Clear();
                _billEmpty.Visible = true;
                _logEmpty.Visible = true;
                UpdateFooter(0, 0);
                if (!SuppressWarningPopup)
                    Msg.Error(this, "Không đọc được danh sách hóa đơn: " + UserError.Text(ex));
            }
            finally
            {
                _loading = false;
            }
        }

        private ActivityBillItem SelectedBill()
        {
            if (_billGrid.SelectedRows.Count == 0)
                return null;
            return _billGrid.SelectedRows[0].Tag as ActivityBillItem;
        }

        /// <summary>
        /// Từ chế độ Tất cả: nhấp đúp dòng có hóa đơn → chuyển chế độ Theo hóa đơn và chọn đúng bill đó;
        /// nếu bill ngoài khoảng ngày thì nạp bằng ô Số HĐ = tên bill (nghiep-vu.md §1.3).
        /// </summary>
        internal void OpenBillInByBillMode(string billId, string billNumber)
        {
            if (string.IsNullOrEmpty(billId))
                return;
            string number = (billNumber ?? "").Trim();
            if (number.Length == 0)
                return;

            _mode = ActivityLogViewMode.ByBill;
            ApplyModeUi();
            ApplyModeButtonTheme(_theme);

            _loading = true;
            try
            {
                _txtBillNumber.Text = "";
            }
            finally
            {
                _loading = false;
            }

            ReloadBills();
            if (SelectBillById(billId))
                return;

            _loading = true;
            try
            {
                _txtBillNumber.Text = number;
            }
            finally
            {
                _loading = false;
            }
            ReloadBills();
            SelectBillById(billId);
        }

        internal bool SelectBillById(string billId)
        {
            for (int i = 0; i < _billGrid.Rows.Count; i++)
            {
                var bill = _billGrid.Rows[i].Tag as ActivityBillItem;
                if (bill != null && string.Equals(bill.Id, billId, StringComparison.Ordinal))
                {
                    bool wasLoading = _loading;
                    _loading = true;
                    try
                    {
                        _billGrid.ClearSelection();
                        _billGrid.Rows[i].Selected = true;
                        if (_billGrid.Columns.Count > 0)
                            _billGrid.CurrentCell = _billGrid.Rows[i].Cells[0];
                        if (_billGrid.IsHandleCreated && _billGrid.DisplayedRowCount(false) > 0 && !_billGrid.Rows[i].Displayed)
                            _billGrid.FirstDisplayedScrollingRowIndex = i;
                    }
                    finally
                    {
                        _loading = wasLoading;
                    }
                    ReloadLogs();
                    return true;
                }
            }
            return false;
        }

        private void BillGrid_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            try
            {
                if (e.RowIndex < 0 || e.RowIndex >= _billGrid.Rows.Count)
                    return;
                var bill = _billGrid.Rows[e.RowIndex].Tag as ActivityBillItem;
                if (bill == null)
                    return;
                if (bill.Kind == ActivityBillKind.Cancelled)
                    e.CellStyle.ForeColor = _theme.Danger;
                else if (bill.Kind == ActivityBillKind.InUse)
                    e.CellStyle.ForeColor = _theme.Info;
                else
                    e.CellStyle.ForeColor = _theme.Text;
            }
            catch (Exception)
            {
                // Lỗi định dạng một dòng không làm sập lưới.
            }
        }

        // ------------------------------------------------------------------ Hỗ trợ selftest (lưới hóa đơn)

        internal int BillRowCount { get { return _billGrid.Rows.Count; } }

        internal int FindBillRowIndex(string billId)
        {
            for (int i = 0; i < _billGrid.Rows.Count; i++)
            {
                var bill = _billGrid.Rows[i].Tag as ActivityBillItem;
                if (bill != null && string.Equals(bill.Id, billId, StringComparison.Ordinal))
                    return i;
            }
            return -1;
        }

        internal DataGridViewCellStyle GetBillCellStyle(int rowIndex, int columnIndex = 0)
        {
            return CaptureFormattedCellStyle(_billGrid, rowIndex, columnIndex);
        }
    }
}
