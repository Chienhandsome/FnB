using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Khối tổng dưới lưới món: tab dọc TỔNG / GHI CHÚ như màn Sử dụng dịch vụ và app gốc
    /// (docs/specs/dieu-chinh-hoa-don-bo-cuc.md mục 4, 5). Dòng Phí DV / Thuế chỉ hiện khi bật CoPhiDichVu / CoThueSuat.
    /// </summary>
    internal sealed partial class SalesManageView
    {
        private readonly VerticalTabStrip _bottomTabs = new VerticalTabStrip { Dock = DockStyle.Left };
        private readonly Panel _totalsPage = new Panel { Dock = DockStyle.Fill };
        private readonly Panel _notePage = new Panel { Dock = DockStyle.Fill, Visible = false };
        private Font _totalFont;

        internal VerticalTabStrip BottomTabsForTest { get { return _bottomTabs; } }

        private void BuildBottomPanel(float s)
        {
            int btnH = (int)(36 * s);
            _totalFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize * 1.5f, FontStyle.Bold);
            _bottomPanel.Padding = new Padding((int)(4 * s), (int)(4 * s), (int)(6 * s), (int)(4 * s));

            _bottomTabs.Width = (int)(30 * s);
            _bottomTabs.Font = _bodyFont;
            _bottomTabs.AddTab("TỔNG");
            _bottomTabs.AddTab("GHI CHÚ");
            _bottomTabs.SelectedIndexChanged += delegate
            {
                _totalsPage.Visible = _bottomTabs.SelectedIndex == 0;
                _notePage.Visible = _bottomTabs.SelectedIndex == 1;
            };

            // Khung phải có thể chỉ nửa màn: cột tiền co giãn, không đặt cứng (tránh cắt nhãn).
            _totalsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 0f));
            int labelW = Math.Max((int)(110 * s), TextRenderer.MeasureText("Tổng cộng", _totalFont).Width + (int)(12 * s));
            _totalsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, labelW));
            _totalsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70 * s));
            _totalsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 28 * s)); // đủ chữ "%" (StyleSt2)
            _totalsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            StyleTotalBox(_numTienHang, false);
            StyleTotalBox(_numTileGiam, false);
            StyleTotalBox(_numTienGiam, false);
            StyleTotalBox(_numTilePhi, false);
            StyleTotalBox(_numPhiDichVu, false);
            StyleTotalBox(_numTileThue, false);
            StyleTotalBox(_numTienThue, false);
            Control tongCong = StyleTotalBox(_numTongCong, true);
            _numTongCong.Font = _totalFont;

            int row = 0;
            float height = 0;
            AddTotalRow(row++, "Tiền hàng", null, _numTienHang, 34 * s, ref height);
            AddTotalRow(row++, "Giảm giá", _numTileGiam, _numTienGiam, 34 * s, ref height);
            if (SystemConfig.CoPhiDichVu)
                AddTotalRow(row++, "Phí DV", _numTilePhi, _numPhiDichVu, 34 * s, ref height);
            if (SystemConfig.CoThueSuat)
                AddTotalRow(row++, "Thuế", _numTileThue, _numTienThue, 34 * s, ref height);

            var lblTotal = MakeLabel("Tổng cộng");
            lblTotal.Font = _totalFont;
            _totalsGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 48 * s));
            height += 48 * s;
            _totalsGrid.Controls.Add(lblTotal, 1, row);
            _totalsGrid.Controls.Add(tongCong, 2, row);
            _totalsGrid.SetColumnSpan(tongCong, 3);
            _totalsGrid.RowCount = row + 1;
            _totalsGrid.Visible = _canViewPrice;
            _totalsPage.Controls.Add(_totalsGrid);

            _txtBillNote.Multiline = true;
            _txtBillNote.Dock = DockStyle.Fill;
            _txtBillNote.Font = _bodyFont;
            _notePage.Padding = new Padding((int)(4 * s));
            _notePage.Controls.Add(_txtBillNote);

            int btnW = (int)(164 * s);
            _bottomButtons.Width = btnW + (int)(14 * s);
            _bottomButtons.Padding = new Padding((int)(6 * s), (int)(4 * s), 0, 0);
            _btnUpdate.Size = new Size(btnW, btnH);
            _btnUpdate.Font = _headingFont;
            _btnUpdate.Margin = new Padding(0, (int)(2 * s), 0, (int)(6 * s));
            _btnReprint.Size = new Size(btnW, btnH);
            _btnReprint.Font = _bodyFont;
            _btnReprint.Margin = new Padding(0, (int)(2 * s), 0, 0);
            _bottomButtons.Controls.Add(_btnUpdate);
            _bottomButtons.Controls.Add(_btnReprint);

            int buttonsH = 2 * btnH + (int)(18 * s);
            _bottomPanel.Height = Math.Max((int)height, buttonsH) + _bottomPanel.Padding.Vertical;
            _bottomPanel.Controls.Add(_totalsPage);
            _bottomPanel.Controls.Add(_notePage);
            _bottomPanel.Controls.Add(_bottomTabs);
            _bottomPanel.Controls.Add(_bottomButtons);
        }

        private void AddTotalRow(int row, string label, NumberBox rate, NumberBox amount, float h, ref float height)
        {
            _totalsGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, h));
            height += h;
            _totalsGrid.Controls.Add(MakeLabel(label), 1, row);
            if (rate != null)
            {
                _totalsGrid.Controls.Add(rate.Parent, 2, row); // khung bo góc bọc ô
                var pct = MakeLabel("%");
                pct.TextAlign = ContentAlignment.MiddleLeft;
                pct.Padding = new Padding(0);
                _totalsGrid.Controls.Add(pct, 3, row);
            }
            _totalsGrid.Controls.Add(amount.Parent, 4, row);
        }

        /// <summary>
        /// Cột danh sách bill: 18 cột mặc định theo thứ tự app gốc; 11 cột còn lại ẩn, bật lại qua "Cột hiển thị".
        /// Chỉ đổi DisplayIndex/Visible, không đổi thứ tự thêm cột (RenderBillListGrid đổ dữ liệu theo vị trí).
        /// </summary>
        internal static readonly string[] DefaultBillColumns =
        {
            "colBillNo", "colBillDate", "colTable", "colBatDau", "colKetThuc", "colGioTT", "colTongCong", "colCustName",
            "colTienGiam", "colTileGiam", "colTienHang", "colKhachDua", "colTraLai", "colTienGiamGio", "colTienMat",
            "colGuests", "colOrderNo", "colTileGiamGio"
        };

        private void ApplyDefaultBillColumns()
        {
            int idx = 0;
            foreach (string name in DefaultBillColumns)
                _billGrid.Columns[name].DisplayIndex = idx++;
            foreach (DataGridViewColumn c in _billGrid.Columns)
            {
                if (Array.IndexOf(DefaultBillColumns, c.Name) < 0)
                    c.Visible = false;
            }
        }

        private void ApplyTotalsTheme(ThemeTokens t)
        {
            _bottomTabs.ApplyTheme(t);
            _totalsPage.BackColor = t.Surface;
            _notePage.BackColor = t.Surface;
            _lblTableName.ForeColor = t.Text;
        }
    }
}
