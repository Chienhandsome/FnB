using System;
using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Menu chuột phải lưới chi tiết hóa đơn, theo app gốc (grDetail_OnContextMenuShowing):
    /// Chuyển một phần / Chuyển tất cả sang hóa đơn khác · Sao chép ô, Sao chép dòng · Tự động dãn cột, Cột hiển thị ·
    /// Xuất dữ liệu Excel, In danh sách. Cột bị ẩn vì thiếu quyền xem giá không có trong "Cột hiển thị" và không bị chép/xuất.
    /// </summary>
    internal sealed partial class ServiceOrderView
    {
        private ThemedContextMenu _detailMenu;

        internal ThemedContextMenu DetailMenuForTest { get { return _detailMenu; } }

        private void AttachDetailGridMenu()
        {
            var menu = new ThemedContextMenu();
            ToolStripMenuItem editCup = menu.AddItem("Sửa ly trà sữa", delegate { EditSelectedCup(); });
            ToolStripMenuItem reprintLabel = menu.AddItem("In lại tem", delegate { ReprintSelectedCupLabel(); });
            ToolStripMenuItem partial = menu.AddItem("Chuyển một phần sang hóa đơn khác", delegate { if (_btnTransferItem.Enabled) DoTransferItem(false); });
            ToolStripMenuItem all = menu.AddItem("Chuyển tất cả sang hóa đơn khác", delegate { if (_btnTransferItem.Enabled) DoTransferItem(true); });
            menu.AddSeparator();
            ToolStripMenuItem copyCell = menu.AddItem("Sao chép ô", delegate { DetailGridMenu.CopyCell(_detailGrid); });
            ToolStripMenuItem copyRow = menu.AddItem("Sao chép dòng", delegate { DetailGridMenu.CopySelection(_detailGrid); });
            menu.AddSeparator();
            menu.AddItem("Tự động dãn cột", delegate { DetailGridMenu.AutoFit(_detailGrid); });
            ToolStripMenuItem columns = menu.AddItem("Cột hiển thị", null);
            menu.AddSeparator();
            menu.AddItem("Xuất dữ liệu Excel", delegate { GridExcelExporter.Export(this, _detailGrid, "HoaDon", null, null); });
            menu.AddItem("In danh sách", delegate { ListPrintCoordinator.PrintGrid(_detailGrid, "Chi tiết hóa đơn"); });

            menu.Opening += delegate
            {
                bool showEditCup = IsMilkTeaEnabled;
                editCup.Visible = showEditCup;
                editCup.Enabled = showEditCup && CanEditSelectedMilkTeaCup();
                reprintLabel.Visible = showEditCup;
                reprintLabel.Enabled = showEditCup && CanReprintSelectedMilkTeaLabel();
                partial.Enabled = _btnTransferItem.Enabled;
                all.Enabled = _btnTransferItem.Enabled;
                copyCell.Enabled = DetailGridMenu.BuildCellCopyText(_detailGrid) != null;
                copyRow.Enabled = DetailGridMenu.BuildSelectionCopyText(_detailGrid) != null;
                FillDetailColumnsMenu(columns, menu);
            };

            _detailGrid.MouseDown += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Right)
                    return;
                DataGridView.HitTestInfo hit = _detailGrid.HitTest(e.X, e.Y);
                if (hit.RowIndex >= 0 && hit.ColumnIndex >= 0)
                    _detailGrid.CurrentCell = _detailGrid.Rows[hit.RowIndex].Cells[hit.ColumnIndex];
                menu.Show(_detailGrid, e.Location);
            };
            _detailGrid.Disposed += delegate { menu.Dispose(); };
            _detailMenu = menu;
        }

        /// <summary>
        /// "Cột hiển thị" mở hộp Chọn cột hiển thị như các màn khác (Chiến 13/12/2026, thay menu con ô tích);
        /// thiếu quyền xem giá thì khóa các cột giá (không bật lại được).
        /// </summary>
        private void FillDetailColumnsMenu(ToolStripMenuItem columns, ThemedContextMenu menu)
        {
            if (!_canViewPrice)
                Dialogs.ColumnChooserDialog.SetLockedColumns(_detailGrid, new[] { "colPrice", "colDisc", "colAmount" });
            Dialogs.ColumnChooserDialog.Attach(columns, _detailGrid, null);
        }
    }
}
