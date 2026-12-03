using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Menu chuột phải của lưới chỉ-xem ở các pane dưới (menu "mnuReadOnly" của No1DataGrid app gốc, đã decompile):
    /// Sao chép ▸ (Sao chép ô, Sao chép vùng chọn) · Cột hiển thị ▸ · — · Refresh · Tìm kiếm… (tắt) · In danh sách · — ·
    /// Tự động dãn cột · Thuộc tính (mở hộp thuộc tính bản ghi khi nháy phải vào ô dữ liệu của bảng hỗ trợ).
    /// </summary>
    internal static class DetailGridMenu
    {
        /// <summary>Hook cho selftest kiểm tra nội dung hộp Thuộc tính mà không chặn vòng lặp sự kiện; trả false để bỏ qua ShowDialog.</summary>
        internal static Func<RecordPropertiesDialog, bool> BeforeShowPropertiesForTest { get; set; }

        /// <summary>Gắn menu vào lưới; <paramref name="refresh"/> null thì mục Refresh bị mờ.</summary>
        public static void Attach(DataGridView grid, IWin32Window owner, Action refresh)
        {
            AttachMenu(grid, owner, refresh, null, null);
        }

        /// <summary>Gắn menu vào lưới kèm nguồn đọc hộp Thuộc tính.</summary>
        public static void Attach(DataGridView grid, IWin32Window owner, Action refresh,
            string databasePath, Func<DataGridViewRow, DetailRecordRef> recordResolver)
        {
            AttachMenu(grid, owner, refresh, databasePath, recordResolver);
        }

        /// <summary>Gắn menu vào lưới và trả về thể hiện menu (để kiểm thử kiểm tra mục menu thật).</summary>
        internal static ThemedContextMenu AttachMenu(DataGridView grid, IWin32Window owner, Action refresh)
        {
            return AttachMenu(grid, owner, refresh, null, null);
        }

        /// <summary>Gắn menu vào lưới kèm nguồn đọc hộp Thuộc tính và trả về thể hiện menu.</summary>
        internal static ThemedContextMenu AttachMenu(DataGridView grid, IWin32Window owner, Action refresh,
            string databasePath, Func<DataGridViewRow, DetailRecordRef> recordResolver)
        {
            var menu = new ThemedContextMenu();
            ToolStripMenuItem copy = menu.AddItem("Sao chép", null);
            copy.DropDownItems.Add(Sub(menu, "Sao chép ô", delegate { CopyCell(grid); }));
            copy.DropDownItems.Add(Sub(menu, "Sao chép vùng chọn", delegate { CopySelection(grid); }));
            ToolStripMenuItem columns = menu.AddItem("Cột hiển thị", null);
            menu.AddSeparator();
            ToolStripMenuItem refreshItem = menu.AddItem("Refresh", delegate { if (refresh != null) refresh(); });
            refreshItem.Enabled = refresh != null;
            ToolStripMenuItem searchItem = menu.AddItem("Tìm kiếm...", null);
            searchItem.Enabled = false;
            menu.AddItem("In danh sách", delegate { Printing.ListPrintCoordinator.PrintGrid(grid, "Danh sách"); });
            menu.AddSeparator();
            menu.AddItem("Tự động dãn cột", delegate { AutoFit(grid); });

            bool openedByMouse = false;
            int rightClickedRow = -1;
            int rightClickedCol = -1;
            DetailRecordRef currentRecordRef = null;

            Func<DetailRecordRef> resolveTarget = delegate
            {
                if (recordResolver == null || string.IsNullOrEmpty(databasePath))
                    return null;
                int rowIndex;
                int colIndex;
                if (openedByMouse)
                {
                    rowIndex = rightClickedRow;
                    colIndex = rightClickedCol;
                }
                else if (grid.CurrentCell != null)
                {
                    rowIndex = grid.CurrentCell.RowIndex;
                    colIndex = grid.CurrentCell.ColumnIndex;
                }
                else
                {
                    return null;
                }
                if (rowIndex < 0 || colIndex < 0 || rowIndex >= grid.Rows.Count)
                    return null;
                DataGridViewRow row = grid.Rows[rowIndex];
                if (row == null || row.IsNewRow)
                    return null;
                DetailRecordRef rec = recordResolver(row);
                if (rec == null || string.IsNullOrEmpty(rec.RecordId) || !RecordAuditRepository.IsSupportedTable(rec.TableName))
                    return null;
                return rec;
            };

            ToolStripMenuItem propsItem = menu.AddItem("Thuộc tính", delegate
            {
                DetailRecordRef target = currentRecordRef ?? resolveTarget();
                if (target == null)
                    return;
                ShowRecordProperties(owner, databasePath, target);
            });
            propsItem.Enabled = false;

            menu.Opening += delegate
            {
                bool hasVisibleCell = BuildCellCopyText(grid) != null;
                bool hasVisibleSelection = BuildSelectionCopyText(grid) != null;
                if (copy.DropDownItems.Count >= 2)
                {
                    copy.DropDownItems[0].Enabled = hasVisibleCell;
                    copy.DropDownItems[1].Enabled = hasVisibleSelection;
                }
                FillColumnsMenu(columns, grid, menu.Font);
                searchItem.Enabled = false;
                currentRecordRef = resolveTarget();
                propsItem.Enabled = currentRecordRef != null;
            };

            menu.Closed += delegate
            {
                openedByMouse = false;
                rightClickedRow = -1;
                rightClickedCol = -1;
            };

            grid.MouseDown += delegate (object sender, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Right)
                    return;
                DataGridView.HitTestInfo hit = grid.HitTest(e.X, e.Y);
                openedByMouse = true;
                rightClickedRow = hit.RowIndex;
                rightClickedCol = hit.ColumnIndex;
                if (hit.RowIndex >= 0 && hit.ColumnIndex >= 0)
                {
                    grid.ClearSelection();
                    grid.CurrentCell = grid.Rows[hit.RowIndex].Cells[hit.ColumnIndex];
                    grid.Rows[hit.RowIndex].Selected = true;
                }
                menu.Show(grid, e.Location);
            };
            grid.Disposed += delegate { menu.Dispose(); };
            return menu;
        }

        private static void ShowRecordProperties(IWin32Window owner, string databasePath, DetailRecordRef target)
        {
            RecordAuditInfo info;
            try
            {
                info = new RecordAuditRepository(databasePath).Load(target.TableName, target.RecordId, target.DisplayTypeName);
            }
            catch (Exception ex)
            {
                Msg.Error(owner, "Không đọc được thông tin bản ghi: " + ex.Message);
                return;
            }
            if (info == null)
            {
                Msg.Info(owner, "Không tìm thấy thông tin bản ghi.");
                return;
            }
            using (var dlg = new RecordPropertiesDialog(info))
            {
                if (BeforeShowPropertiesForTest != null && !BeforeShowPropertiesForTest(dlg))
                    return;
                dlg.ShowDialog(owner);
            }
        }

        private static ToolStripMenuItem Sub(ThemedContextMenu menu, string text, EventHandler onClick)
        {
            var item = new ToolStripMenuItem(text) { Font = menu.Font };
            item.Click += onClick;
            return item;
        }

        /// <summary>Đổ danh sách cột (đánh dấu = đang hiện) vào menu con "Cột hiển thị".</summary>
        internal static void FillColumnsMenu(ToolStripMenuItem columns, DataGridView grid, Font font)
        {
            columns.DropDownItems.Clear();
            foreach (DataGridViewColumn col in grid.Columns)
            {
                if (string.IsNullOrEmpty(col.HeaderText))
                    continue;
                DataGridViewColumn target = col;
                var item = new ToolStripMenuItem(col.HeaderText) { Font = font, CheckOnClick = true, Checked = col.Visible };
                item.Click += delegate { target.Visible = !target.Visible; };
                columns.DropDownItems.Add(item);
            }
            columns.Enabled = columns.DropDownItems.Count > 0;
        }

        /// <summary>Dựng chuỗi sao chép cho ô hiện tại; trả null nếu không có ô hoặc cột đang ẩn.</summary>
        internal static string BuildCellCopyText(DataGridView grid)
        {
            if (grid == null || grid.CurrentCell == null)
                return null;
            DataGridViewColumn col = grid.CurrentCell.OwningColumn;
            if (col == null || !col.Visible)
                return null;
            object v = grid.CurrentCell.Value;
            return v == null ? "" : Convert.ToString(v, CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Dựng chuỗi sao chép vùng chọn (phân tách tab giữa các cột, CRLF giữa các dòng),
        /// chỉ gồm các ô thuộc cột đang hiện (Visible = true). Dòng chỉ còn ô ẩn không sinh dòng trống.
        /// Trả null nếu không có ô nào thuộc cột đang hiện.
        /// </summary>
        internal static string BuildSelectionCopyText(DataGridView grid)
        {
            if (grid == null || grid.SelectedCells.Count == 0)
                return null;
            var cells = new List<DataGridViewCell>();
            foreach (DataGridViewCell c in grid.SelectedCells)
            {
                if (c != null && c.OwningColumn != null && c.OwningColumn.Visible)
                    cells.Add(c);
            }
            if (cells.Count == 0)
                return null;
            cells.Sort(delegate(DataGridViewCell a, DataGridViewCell b)
            {
                int r = a.RowIndex.CompareTo(b.RowIndex);
                return r != 0 ? r : a.ColumnIndex.CompareTo(b.ColumnIndex);
            });
            var sb = new StringBuilder();
            int lastRow = -1;
            foreach (DataGridViewCell c in cells)
            {
                if (lastRow >= 0)
                    sb.Append(c.RowIndex == lastRow ? "\t" : "\r\n");
                object v = c.Value;
                sb.Append(v == null ? "" : Convert.ToString(v, CultureInfo.InvariantCulture));
                lastRow = c.RowIndex;
            }
            return sb.ToString();
        }

        internal static void CopyCell(DataGridView grid)
        {
            string text = BuildCellCopyText(grid);
            if (!string.IsNullOrEmpty(text))
                Clipboard.SetText(text);
        }

        internal static void CopySelection(DataGridView grid)
        {
            string text = BuildSelectionCopyText(grid);
            if (!string.IsNullOrEmpty(text))
                Clipboard.SetText(text);
        }

        internal static void AutoFit(DataGridView grid)
        {
            foreach (DataGridViewColumn col in grid.Columns)
            {
                if (col.Visible)
                    col.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
            }
            if (grid.Columns.Count > 0)
                grid.Columns[grid.Columns.Count - 1].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        }
    }
}
