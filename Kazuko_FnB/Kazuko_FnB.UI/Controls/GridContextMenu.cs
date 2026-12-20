using System;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows.Forms;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Menu chuột phải chung cho mọi bảng (DataGridView): Sao chép ô, Sao chép dòng · Tự động dãn cột, Cột hiển thị ·
    /// Xuất dữ liệu Excel, In danh sách. <see cref="AttachDefault"/> được ThemeApplier.ApplyGrid gọi một lần cho mỗi bảng:
    /// bảng nào màn hình đã tự gắn menu riêng (ContextMenuStrip hoặc ThemedContextMenu mở bằng tay) thì không bị đè.
    /// </summary>
    internal static class GridContextMenu
    {
        private sealed class Slot
        {
            public ThemedContextMenu Menu;
        }

        private static readonly ConditionalWeakTable<DataGridView, Slot> Attached =
            new ConditionalWeakTable<DataGridView, Slot>();

        /// <summary>Menu mặc định đã dựng của bảng (null nếu chưa gắn hoặc chưa chuột phải lần nào); cho selftest.</summary>
        internal static ThemedContextMenu DefaultMenuForTest(DataGridView grid)
        {
            Slot slot;
            return Attached.TryGetValue(grid, out slot) ? slot.Menu : null;
        }

        // Chụp OpeningCount ngay khi nút phải nhấn xuống, ở tầng thông điệp (trước mọi handler MouseDown của màn),
        // để menu màn tự mở ở MouseDown không bị tính nhầm là "chưa có menu nào".
        private static int _openingAtRightDown;
        private static bool _filterInstalled;

        private sealed class RightDownFilter : IMessageFilter
        {
            public bool PreFilterMessage(ref Message m)
            {
                if (m.Msg == 0x0204 || m.Msg == 0x00A4) // WM_RBUTTONDOWN, WM_NCRBUTTONDOWN
                    _openingAtRightDown = ThemedContextMenu.OpeningCount;
                return false;
            }
        }

        /// <summary>OpeningCount lúc nút phải vừa nhấn xuống (ghi ở tầng thông điệp); TreeContextMenu dùng chung.</summary>
        internal static int OpeningAtRightDown { get { return _openingAtRightDown; } }

        internal static void EnsureRightDownFilter()
        {
            if (_filterInstalled)
                return;
            _filterInstalled = true;
            Application.AddMessageFilter(new RightDownFilter());
        }

        /// <summary>Dựng menu cho bảng; fileName/title được hỏi lại lúc bấm (tiêu đề hộp thoại có thể đổi sau khi dựng).</summary>
        public static ThemedContextMenu Build(DataGridView grid, Func<string> fileName, Func<string> title)
        {
            var menu = new ThemedContextMenu();
            ToolStripMenuItem copyCell = menu.AddItem("Sao chép ô", delegate { DetailGridMenu.CopyCell(grid); });
            ToolStripMenuItem copyRow = menu.AddItem("Sao chép dòng", delegate { DetailGridMenu.CopySelection(grid); });
            menu.AddSeparator();
            menu.AddItem("Tự động dãn cột", delegate { DetailGridMenu.AutoFit(grid); });
            ToolStripMenuItem columns = menu.AddItem("Cột hiển thị", null);
            menu.AddSeparator();
            menu.AddItem("Xuất dữ liệu Excel", delegate
            {
                Control owner = grid.FindForm() ?? (Control)grid;
                GridExcelExporter.Export(owner, grid, fileName(), null, null);
            });
            menu.AddItem("In danh sách", delegate { ListPrintCoordinator.PrintGrid(grid, title()); });

            menu.Opening += delegate
            {
                copyCell.Enabled = DetailGridMenu.BuildCellCopyText(grid) != null;
                copyRow.Enabled = DetailGridMenu.BuildSelectionCopyText(grid) != null;
                DetailGridMenu.FillColumnsMenu(columns, grid, menu.Font);
            };
            grid.Disposed += delegate { menu.Dispose(); };
            return menu;
        }

        /// <summary>Chọn ô dưới con trỏ trước khi mở menu (như menu chuột phải của các màn đã có).</summary>
        public static void SelectCellAt(DataGridView grid, Point location)
        {
            DataGridView.HitTestInfo hit = grid.HitTest(location.X, location.Y);
            if (hit.RowIndex < 0 || hit.ColumnIndex < 0 || !grid.Columns[hit.ColumnIndex].Visible)
                return;
            try
            {
                grid.CurrentCell = grid.Rows[hit.RowIndex].Cells[hit.ColumnIndex];
            }
            catch (InvalidOperationException)
            {
                // Ô đang sửa chưa hợp lệ nên không rời được: vẫn mở menu ở ô hiện tại.
            }
        }

        /// <summary>
        /// Gắn menu mặc định một lần cho mỗi bảng. Chuột phải: đợi mọi xử lý chuột của màn xong (kể cả menu riêng mở bằng
        /// tay ở MouseDown/CellMouseClick), chỉ khi không có menu nào đã/đang mở mới hiện menu mặc định.
        /// </summary>
        public static void AttachDefault(DataGridView grid)
        {
            if (grid == null)
                return;
            Slot slot;
            if (Attached.TryGetValue(grid, out slot))
                return;
            slot = new Slot();
            Attached.Add(grid, slot);

            EnsureRightDownFilter();
            grid.MouseUp += delegate (object sender, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Right || !grid.IsHandleCreated)
                    return;
                Point where = e.Location;
                int mark = _openingAtRightDown;
                grid.BeginInvoke(new Action(delegate
                {
                    if (grid.IsDisposed || grid.ContextMenuStrip != null || ThemedContextMenu.OpeningCount != mark)
                        return;
                    if (slot.Menu == null)
                        slot.Menu = Build(grid, delegate { return DefaultFileName(grid); }, delegate { return DefaultTitle(grid); });
                    SelectCellAt(grid, where);
                    slot.Menu.Show(grid, where);
                }));
            };
        }

        private static string DefaultTitle(DataGridView grid)
        {
            Form form = grid.FindForm();
            string text = form == null ? null : form.Text;
            return string.IsNullOrWhiteSpace(text) ? "Danh sách" : text.Trim();
        }

        private static string DefaultFileName(DataGridView grid)
        {
            string name = DefaultTitle(grid);
            var sb = new StringBuilder();
            foreach (char c in name)
            {
                if (Array.IndexOf(System.IO.Path.GetInvalidFileNameChars(), c) < 0 && !char.IsWhiteSpace(c))
                    sb.Append(c);
            }
            return sb.Length == 0 ? "DanhSach" : sb.ToString();
        }
    }
}
