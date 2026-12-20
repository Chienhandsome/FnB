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
            ThemedContextMenu menu = GridContextMenu.Build(grid, delegate { return fileName; }, delegate { return printTitle; });
            grid.MouseDown += delegate (object sender, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Right)
                    return;
                GridContextMenu.SelectCellAt(grid, e.Location);
                menu.Show(grid, e.Location);
            };
            return menu;
        }
    }
}
