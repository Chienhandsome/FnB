using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class ServiceStatsDialog
    {
        private static readonly string[] SummaryCaptions =
        {
            "TIỀN MẶT", "CHUYỂN KHOẢN", "ATM", "VOUCHER", "THẺ TRẢ TRƯỚC",
            "TRỪ TÍCH LŨY", "CÔNG NỢ", "THU CHI", "TỔNG"
        };

        private void BuildSummary(float s)
        {
            _summary.Height = (int)(64 * s);
            _summary.Visible = _canSeeMoney;
            _summary.Padding = new Padding((int)(6 * s), (int)(4 * s), (int)(6 * s), (int)(4 * s));
            for (int i = 0; i < 9; i++)
            {
                _summary.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 9f));
                _sumCaptions[i] = new Label
                {
                    Text = SummaryCaptions[i], Dock = DockStyle.Fill, Font = _bodyFont,
                    TextAlign = ContentAlignment.BottomCenter
                };
                _sumValues[i] = new Label
                {
                    Text = "0", Dock = DockStyle.Fill, Font = _sumValueFont,
                    TextAlign = ContentAlignment.TopCenter
                };
                _summary.Controls.Add(_sumCaptions[i], i, 0);
                _summary.Controls.Add(_sumValues[i], i, 1);
            }
            _summary.RowStyles.Add(new RowStyle(SizeType.Percent, 40f));
            _summary.RowStyles.Add(new RowStyle(SizeType.Percent, 60f));
        }

        private void BuildGrids(float s)
        {
            foreach (DataGridView g in new[] { _gridBills, _gridItems, _gridCash })
            {
                g.ReadOnly = true;
                g.AllowUserToAddRows = false;
                g.AllowUserToDeleteRows = false;
                g.AllowUserToResizeRows = false;
                g.RowHeadersVisible = false;
                g.MultiSelect = false;
                g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                g.AutoGenerateColumns = false;
                g.Font = _bodyFont;
                g.ColumnHeadersDefaultCellStyle.Font = _headingFont;
                g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
                g.ColumnHeadersHeight = (int)(34 * s);
                g.RowTemplate.Height = (int)(32 * s);
                PropertyInfo prop = typeof(DataGridView).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic);
                if (prop != null)
                    prop.SetValue(g, true, null);
            }

            // Cột theo ViewConfig gốc (grHoaDon, grMatHang, grThuChi); thứ tự hiển thị gốc không đọc được, lấy theo thứ tự cấu hình.
            AddCol(_gridBills, "Ghi chú", 150, false, s);
            AddCol(_gridBills, "Số phiếu", 120, false, s);
            AddCol(_gridBills, "Ngày", 90, false, s);
            AddCol(_gridBills, "Khách hàng", 140, false, s);
            AddCol(_gridBills, "Địa chỉ", 150, false, s);
            AddCol(_gridBills, "Điện thoại", 100, false, s);
            AddCol(_gridBills, "Tổng cộng", 100, true, s);
            AddCol(_gridBills, "Phí vận chuyển", 110, true, s);
            AddCol(_gridBills, "Tiền giảm giá", 100, true, s);
            AddCol(_gridBills, "Tỉ lệ giảm giá", 100, true, s);
            AddCol(_gridBills, "Tiền thuế", 90, true, s);
            AddCol(_gridBills, "Tỉ lệ thuế", 90, true, s);
            AddCol(_gridBills, "Tiền hàng", 100, true, s);
            AddCol(_gridBills, "Giờ thanh toán", 130, false, s);
            AddCol(_gridBills, "Khách đưa", 100, true, s);
            AddCol(_gridBills, "Trả lại", 90, true, s);
            AddCol(_gridBills, "Thanh toán", 100, true, s);
            AddCol(_gridBills, "Voucher", 90, true, s);
            AddCol(_gridBills, "Thẻ tt", 90, true, s);
            AddCol(_gridBills, "Trừ tích lũy", 100, true, s);
            AddCol(_gridBills, "Tiền mặt", 100, true, s);
            AddCol(_gridBills, "Chuyển khoản", 110, true, s);
            AddCol(_gridBills, "Thẻ", 90, true, s);
            AddCol(_gridBills, "Bàn", 90, false, s);
            AddCol(_gridBills, "Bắt đầu", 70, false, s);
            AddCol(_gridBills, "Kết thúc", 70, false, s);
            AddCol(_gridBills, "Còn nợ", 90, true, s);

            AddCol(_gridItems, "Mã hàng", 110, false, s);
            AddCol(_gridItems, "Mã sẵn có", 110, false, s);
            AddCol(_gridItems, "Tên hàng", 260, false, s);
            AddCol(_gridItems, "ĐVT", 90, false, s);
            AddCol(_gridItems, "Đơn giá", 100, true, s);
            AddCol(_gridItems, "Giảm giá %", 90, true, s);
            AddCol(_gridItems, "Số lượng", 90, true, s);
            AddCol(_gridItems, "Thành tiền", 120, true, s);

            AddCol(_gridCash, "Số phiếu", 130, false, s);
            AddCol(_gridCash, "Tên đối tượng", 180, false, s);
            AddCol(_gridCash, "Diễn giải", 340, false, s);
            AddCol(_gridCash, "Thu", 120, true, s);
            AddCol(_gridCash, "Chi", 120, true, s);

            _gridBills.SelectionChanged += delegate { _btnOpen.Enabled = _gridBills.CurrentRow != null && _gridBills.Visible; };
            _gridBills.CellDoubleClick += delegate(object sender, DataGridViewCellEventArgs e) { if (e.RowIndex >= 0) DoOpen(); };
            _gridBills.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter && _gridBills.CurrentRow != null)
                {
                    DoOpen();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
            };
        }

        private static void AddCol(DataGridView g, string header, int widthAt96, bool right, float s)
        {
            var col = new DataGridViewTextBoxColumn
            {
                HeaderText = header,
                Width = (int)(widthAt96 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            col.DefaultCellStyle.Alignment = right
                ? DataGridViewContentAlignment.MiddleRight
                : DataGridViewContentAlignment.MiddleLeft;
            g.Columns.Add(col);
        }

        private void ShowActiveGrid()
        {
            int tab = _tabs.SelectedIndex;
            _gridBills.Visible = tab == 0;
            _gridItems.Visible = tab == 1;
            _gridCash.Visible = tab == 2;
            _btnOpen.Visible = tab == 0;
            _btnOpen.Enabled = tab == 0 && _gridBills.CurrentRow != null;
            DataGridView active = tab == 1 ? _gridItems : tab == 2 ? _gridCash : _gridBills;
            _lblEmpty.Visible = active.Rows.Count == 0;
        }

        private string M(decimal v)
        {
            return TouchStatsCalculator.FormatMoney(v, _usd);
        }

        private void Reload()
        {
            TouchStatsData data;
            try
            {
                data = _service.LoadForUser(_dtDate.Value.Date, SelectedUserId(), _canSeeMoney);
            }
            catch (DataAccessException ex)
            {
                if (!SuppressPopup)
                    Msg.Error(this, "Không đọc được dữ liệu thống kê: " + UserError.Text(ex));
                return;
            }
            _data = data;
            string keepId = _gridBills.CurrentRow != null && _gridBills.CurrentRow.Tag is TouchStatsBillRow
                ? ((TouchStatsBillRow)_gridBills.CurrentRow.Tag).Id : null;

            FillBills(keepId);
            FillItems();
            FillCash();
            FillSummary();
            ShowActiveGrid();
        }

        private void FillBills(string keepId)
        {
            _gridBills.Rows.Clear();
            int keepIdx = -1;
            foreach (TouchStatsBillRow b in _data.Bills)
            {
                int i = _gridBills.Rows.Add(
                    b.Note, b.Name, b.Ngay.ToString("dd/MM/yyyy"), b.CustomerName, b.CustomerAddress, b.CustomerPhone,
                    M(b.TongCong), M(b.PhiVanChuyen), M(b.TienGiamGia), b.TileGiamGia.ToString("0.##"),
                    M(b.TienThue), b.TileThue.ToString("0.##"), M(b.TienHang),
                    b.GioThanhToan.HasValue ? b.GioThanhToan.Value.ToString("dd/MM/yyyy HH:mm") : "",
                    M(b.KhachDua), M(b.TraLai), M(b.TienThanhToan), M(b.Voucher), M(b.TheTraTruoc),
                    M(b.TruTichLuy), M(b.TienMat), M(b.ChuyenKhoan), M(b.The), b.TableName,
                    b.BatDau.HasValue ? b.BatDau.Value.ToString("HH:mm") : "",
                    b.KetThuc.HasValue ? b.KetThuc.Value.ToString("HH:mm") : "",
                    M(b.CongNo));
                _gridBills.Rows[i].Tag = b;
                if (keepId != null && b.Id == keepId)
                    keepIdx = i;
            }
            if (_gridBills.Rows.Count > 0)
            {
                int pick = keepIdx >= 0 ? keepIdx : 0;
                _gridBills.CurrentCell = _gridBills.Rows[pick].Cells[0];
            }
        }

        private void FillItems()
        {
            _gridItems.Rows.Clear();
            foreach (TouchStatsItemRow r in _data.Items)
                _gridItems.Rows.Add(r.ProductCode, r.Barcode, r.ItemName, r.UnitName, M(r.UnitPrice),
                    r.DiscountRate.ToString("0.##"), r.Quantity.ToString("0.##"), M(r.Amount));
        }

        private void FillCash()
        {
            _gridCash.Rows.Clear();
            foreach (TouchStatsCashFlowRow c in _data.CashFlows)
                _gridCash.Rows.Add(c.Name, c.ObjectName, c.Description, M(c.Thu), M(c.Chi));
        }

        private void FillSummary()
        {
            TouchStatsSummary t = _data.Summary ?? new TouchStatsSummary();
            decimal[] v = { t.TienMat, t.ChuyenKhoan, t.The, t.Voucher, t.TheTraTruoc, t.TruTichLuy, t.CongNo, t.ThuChi, t.Tong };
            for (int i = 0; i < v.Length; i++)
                _sumValues[i].Text = M(v[i]);
        }
    }
}
