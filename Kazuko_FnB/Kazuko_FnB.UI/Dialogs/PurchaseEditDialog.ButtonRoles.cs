using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Chuẩn hóa màu vai trò (Tag), icon và bề rộng thanh nút lưới chi tiết cho <see cref="PurchaseEditDialog"/>
    /// (spec docs/specs/nut-chuan-man-con-lai.md §1.1, §2 Nhóm 2):
    /// Thêm, Xóa dòng (F8), Xuất excel; giữ nguyên thanh chân hộp.
    /// </summary>
    internal sealed partial class PurchaseEditDialog
    {
        internal FlatButton ExportExcelButtonForTest { get { return _btnExportExcel; } }

        private void ApplyDetailButtonRoles(SplitContainer split, TableLayoutPanel searchRow, FlowLayoutPanel lineFlow, float s)
        {
            SetDetailRole(_btnAddProduct, "plus", "add");
            SetDetailRole(_btnDeleteLine, "delete_row", "danger");
            SetDetailRole(_btnExportExcel, "export", "excel");

            FitSearchRowForAddButton(searchRow, s);

            _btnDeleteLine.Width = MeasureDetailRoleButtonWidth(_btnDeleteLine, _btnDeleteLine.Width, s, 26);
            _btnExportExcel.Width = MeasureDetailRoleButtonWidth(_btnExportExcel, _btnExportExcel.Width, s, 26);

            // Chạy sau ThemedDialog.Load → ApplyDialogTheme (nút danger đã in đậm, khung đã có ClientSize thật).
            Action applyResponsiveSearchRow = CreateResponsiveSearchRowUpdater(split, searchRow, s);
            Load += delegate
            {
                EnsureSearchRowHasRoom(split, searchRow, lineFlow, s);
                applyResponsiveSearchRow();
                if (split != null)
                    split.Panel1.SizeChanged += delegate { applyResponsiveSearchRow(); };
                if (lineFlow != null)
                    ToolbarFit.Attach(lineFlow);
            };
        }

        /// <summary>
        /// Khi Panel1 hẹp (ví dụ hộp 1320×760 ở 125% DPI) thì tách hàng tìm sang 2 dòng để ô Tìm (F3) và ô ĐVT
        /// đủ rộng và nút Thêm không bị cắt/tràn; khi Panel1 đủ rộng (phóng to 1920 ngang) giữ nguyên bố cục 1 dòng.
        /// </summary>
        private Action CreateResponsiveSearchRowUpdater(SplitContainer split, TableLayoutPanel searchRow, float s)
        {
            if (split == null || searchRow == null || searchRow.ColumnStyles.Count <= 5)
                return delegate { };

            var lblSearch = searchRow.GetControlFromPosition(0, 0) as Label;
            var lblQty = searchRow.GetControlFromPosition(2, 0) as Label;
            if (lblSearch == null || lblQty == null)
                return delegate { };

            float col0W = searchRow.ColumnStyles[0].Width;
            float col2W = searchRow.ColumnStyles[2].Width;
            float col3W = searchRow.ColumnStyles[3].Width;
            float col5W = searchRow.ColumnStyles[5].Width;
            int oneRowH = searchRow.Height;
            int twoRowH = (int)(80 * s);
            int oneRowMinW = (int)Math.Ceiling(col0W + col2W + col3W + col5W + searchRow.Padding.Horizontal)
                + (int)Math.Ceiling(140 * s);
            bool isTwoRow = false;

            return delegate
            {
                int panelW = split.Panel1.ClientSize.Width;
                if (panelW <= 0)
                    return;
                bool wantTwoRow = panelW < oneRowMinW;
                if (wantTwoRow == isTwoRow)
                    return;
                isTwoRow = wantTwoRow;

                searchRow.SuspendLayout();
                searchRow.Controls.Clear();
                searchRow.ColumnStyles.Clear();
                searchRow.RowStyles.Clear();
                if (wantTwoRow)
                {
                    searchRow.ColumnCount = 4;
                    searchRow.RowCount = 2;
                    searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Math.Max(col0W, col2W)));
                    searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, col3W));
                    searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
                    searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, col5W));
                    searchRow.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
                    searchRow.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
                    lblQty.TextAlign = ContentAlignment.MiddleLeft;
                    searchRow.Controls.Add(lblSearch, 0, 0);
                    searchRow.Controls.Add(_txtSearch, 1, 0);
                    searchRow.SetColumnSpan(_txtSearch, 3);
                    searchRow.Controls.Add(lblQty, 0, 1);
                    searchRow.Controls.Add(_numQty, 1, 1);
                    searchRow.Controls.Add(_cboAddUnit, 2, 1);
                    searchRow.Controls.Add(_btnAddProduct, 3, 1);
                    searchRow.Height = twoRowH;
                }
                else
                {
                    searchRow.ColumnCount = 6;
                    searchRow.RowCount = 1;
                    searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, col0W));
                    searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60f));
                    searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, col2W));
                    searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, col3W));
                    searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40f));
                    searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, col5W));
                    searchRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
                    lblQty.TextAlign = ContentAlignment.MiddleRight;
                    searchRow.Controls.Add(lblSearch, 0, 0);
                    searchRow.Controls.Add(_txtSearch, 1, 0);
                    searchRow.Controls.Add(lblQty, 2, 0);
                    searchRow.Controls.Add(_numQty, 3, 0);
                    searchRow.Controls.Add(_cboAddUnit, 4, 0);
                    searchRow.Controls.Add(_btnAddProduct, 5, 0);
                    searchRow.Height = oneRowH;
                }
                searchRow.ResumeLayout(true);
                split.Panel1.PerformLayout();
            };
        }

        private void FitSearchRowForAddButton(TableLayoutPanel searchRow, float s)
        {
            int addW = MeasureDetailRoleButtonWidth(_btnAddProduct, _btnAddProduct.Width, s, 26);
            if (searchRow == null || searchRow.ColumnStyles.Count <= 5)
            {
                _btnAddProduct.Width = addW;
                return;
            }

            // Đặt rộng cột trong SuspendLayout trước khi đặt Width nút để TableLayoutPanel không kẹp nút theo cột cũ;
            // đồng thời bỏ đệm thừa ở cột nhãn và ô SL để giữ đủ chỗ cho ô Tìm (F3) và ô ĐVT khi Panel1 hẹp.
            searchRow.SuspendLayout();
            var lblSearch = searchRow.GetControlFromPosition(0, 0) as Label;
            if (lblSearch != null)
            {
                int compactSearchLbl = TextRenderer.MeasureText(lblSearch.Text ?? "", lblSearch.Font).Width + (int)Math.Ceiling(10 * s);
                if (compactSearchLbl < searchRow.ColumnStyles[0].Width)
                    searchRow.ColumnStyles[0].Width = compactSearchLbl;
            }
            var lblQty = searchRow.GetControlFromPosition(2, 0) as Label;
            if (lblQty != null)
            {
                int compactQtyLbl = TextRenderer.MeasureText(lblQty.Text ?? "", lblQty.Font).Width + (int)Math.Ceiling(10 * s);
                if (compactQtyLbl < searchRow.ColumnStyles[2].Width)
                    searchRow.ColumnStyles[2].Width = compactQtyLbl;
            }
            int compactQtyBox = TextRenderer.MeasureText("999.99", _numQty.Font).Width
                + SystemInformation.VerticalScrollBarWidth + (int)Math.Ceiling(12 * s);
            if (compactQtyBox < searchRow.ColumnStyles[3].Width)
                searchRow.ColumnStyles[3].Width = compactQtyBox;

            searchRow.ColumnStyles[5].Width = addW + _btnAddProduct.Margin.Horizontal;
            _btnAddProduct.Width = addW;
            searchRow.ResumeLayout(true);
        }

        private void EnsureSearchRowHasRoom(SplitContainer split, TableLayoutPanel searchRow, FlowLayoutPanel lineFlow, float s)
        {
            if (split == null || searchRow == null)
                return;
            Body.PerformLayout();
            int availW = split.Width;
            if (availW <= split.Panel1MinSize + split.Panel2MinSize + split.SplitterWidth)
                return;

            float fixedCols = searchRow.Padding.Horizontal;
            for (int i = 0; i < searchRow.ColumnStyles.Count; i++)
            {
                if (searchRow.ColumnStyles[i].SizeType == SizeType.Absolute)
                    fixedCols += searchRow.ColumnStyles[i].Width;
            }

            int wantPanel1 = (int)Math.Ceiling(fixedCols) + (int)Math.Ceiling(150 * s);
            int minPanel2 = split.Panel2MinSize;
            if (lineFlow != null)
            {
                int flowW = lineFlow.Padding.Horizontal + (int)Math.Ceiling(8 * s);
                foreach (Control c in lineFlow.Controls)
                {
                    if (c.Visible)
                        flowW += c.Width + c.Margin.Horizontal;
                }
                if (flowW > minPanel2)
                    minPanel2 = flowW;
            }

            int maxPanel1 = availW - split.SplitterWidth - minPanel2;
            if (maxPanel1 < split.Panel1MinSize)
                maxPanel1 = availW - split.SplitterWidth - split.Panel2MinSize;
            int target = Math.Min(wantPanel1, maxPanel1);
            if (target >= split.Panel1MinSize
                && target <= availW - split.SplitterWidth - split.Panel2MinSize
                && split.SplitterDistance < target)
            {
                split.SplitterDistance = target;
            }
        }

        private static void SetDetailRole(FlatButton button, string iconName, string roleTag)
        {
            button.Icon = IconCatalog.Named(iconName);
            button.Tag = roleTag;
        }

        private static int MeasureDetailRoleButtonWidth(FlatButton button, int minWidth, float s, int padAt96)
        {
            Font f = button.Font;
            bool needBold = string.Equals(button.Tag as string, "danger", StringComparison.Ordinal)
                && !f.Bold && f.FontFamily.IsStyleAvailable(f.Style | FontStyle.Bold);
            int textW;
            if (needBold)
            {
                using (var bf = new Font(f, f.Style | FontStyle.Bold))
                    textW = TextRenderer.MeasureText(button.Text ?? "", bf).Width;
            }
            else
            {
                textW = TextRenderer.MeasureText(button.Text ?? "", f).Width;
            }
            int iconW = button.Icon != null ? (int)Math.Round((button.IconSize + 6) * s) : 0;
            return Math.Max(minWidth, textW + iconW + (int)Math.Ceiling(padAt96 * s));
        }
    }
}
