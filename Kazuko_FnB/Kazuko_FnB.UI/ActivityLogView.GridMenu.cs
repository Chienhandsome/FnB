using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Menu chuột phải của hai lưới màn Lưu vết hoạt động, theo app gốc:
    /// Sao chép ô, Sao chép dòng · Tự động dãn cột, Cột hiển thị · Xuất dữ liệu Excel, In danh sách.
    /// </summary>
    internal sealed partial class ActivityLogView
    {
        private ThemedContextMenu _billMenu;
        private ThemedContextMenu _logMenu;

        internal ThemedContextMenu BillMenuForTest { get { return _billMenu; } }
        internal ThemedContextMenu LogMenuForTest { get { return _logMenu; } }

        private void AttachGridMenus()
        {
            _billMenu = AttachGridMenu(_billGrid, "HoaDon", "Danh sách hóa đơn");
            _logMenu = AttachGridMenu(_logGrid, "LuuVetHoatDong", "Lưu vết hoạt động");
        }

        private ThemedContextMenu AttachGridMenu(DataGridView grid, string fileName, string printTitle)
        {
            var menu = new ThemedContextMenu();
            ToolStripMenuItem copyCell = menu.AddItem("Sao chép ô", delegate { DetailGridMenu.CopyCell(grid); });
            ToolStripMenuItem copyRow = menu.AddItem("Sao chép dòng", delegate { DetailGridMenu.CopySelection(grid); });
            menu.AddSeparator();
            menu.AddItem("Tự động dãn cột", delegate { DetailGridMenu.AutoFit(grid); });
            ToolStripMenuItem columns = menu.AddItem("Cột hiển thị", null);
            menu.AddSeparator();
            menu.AddItem("Xuất dữ liệu Excel", delegate { GridExcelExporter.Export(this, grid, fileName, null, null); });
            menu.AddItem("In danh sách", delegate { ListPrintCoordinator.PrintGrid(grid, printTitle); });

            menu.Opening += delegate
            {
                copyCell.Enabled = DetailGridMenu.BuildCellCopyText(grid) != null;
                copyRow.Enabled = DetailGridMenu.BuildSelectionCopyText(grid) != null;
                DetailGridMenu.FillColumnsMenu(columns, grid, menu.Font);
            };

            grid.MouseDown += delegate (object sender, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Right)
                    return;
                DataGridView.HitTestInfo hit = grid.HitTest(e.X, e.Y);
                if (hit.RowIndex >= 0 && hit.ColumnIndex >= 0 && grid.Columns[hit.ColumnIndex].Visible)
                    grid.CurrentCell = grid.Rows[hit.RowIndex].Cells[hit.ColumnIndex];
                menu.Show(grid, e.Location);
            };
            grid.Disposed += delegate { menu.Dispose(); };
            return menu;
        }
    }
}
