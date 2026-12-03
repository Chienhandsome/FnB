using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Reflection;
using System.Windows.Forms;

namespace Kazuko_FnB.UI
{
    /// <summary>Giữ dòng đang chọn, sắp xếp, vị trí cuộn và mục trong ô chọn qua một lần nạp lại.</summary>
    internal sealed class ViewState
    {
        private sealed class GridState
        {
            public DataGridView Grid;
            public string Key;
            public int Column;
            public int FirstRow;
            public string SortColumn;
            public ListSortDirection SortDirection;
        }

        private readonly List<GridState> _grids = new List<GridState>();

        public static ViewState Capture(Control root)
        {
            var state = new ViewState();
            foreach (DataGridView grid in Find<DataGridView>(root))
            {
                var g = new GridState { Grid = grid };
                if (grid.CurrentRow != null)
                {
                    g.Key = RowKey(grid.CurrentRow);
                    g.Column = grid.CurrentCell == null ? 0 : grid.CurrentCell.ColumnIndex;
                }
                g.FirstRow = grid.FirstDisplayedScrollingRowIndex;
                if (grid.SortedColumn != null)
                {
                    g.SortColumn = grid.SortedColumn.Name;
                    g.SortDirection = grid.SortOrder == SortOrder.Descending
                        ? ListSortDirection.Descending : ListSortDirection.Ascending;
                }
                state._grids.Add(g);
            }
            return state;
        }

        public void Restore()
        {
            foreach (GridState g in _grids)
            {
                DataGridView grid = g.Grid;
                if (grid.IsDisposed)
                    continue;
                if (g.SortColumn != null && grid.Columns.Contains(g.SortColumn))
                    grid.Sort(grid.Columns[g.SortColumn], g.SortDirection);
                if (g.FirstRow >= 0 && g.FirstRow < grid.Rows.Count && grid.Rows[g.FirstRow].Visible
                    && grid.DisplayedRowCount(false) > 0)
                    grid.FirstDisplayedScrollingRowIndex = g.FirstRow;
                if (g.Key != null)
                    Select(grid, g.Key, g.Column);
            }
        }

        /// <summary>Chạy hàm đổ lại danh sách ô chọn rồi chọn lại mục cũ (mục đã bị xóa thì giữ mặc định).</summary>
        public static void KeepCombos(Control root, Action load)
        {
            var keep = new Dictionary<ComboBox, string>();
            foreach (ComboBox combo in Find<ComboBox>(root))
                keep[combo] = ItemKey(combo.SelectedItem);
            load();
            foreach (KeyValuePair<ComboBox, string> kv in keep)
            {
                if (kv.Value == null || ItemKey(kv.Key.SelectedItem) == kv.Value)
                    continue;
                for (int i = 0; i < kv.Key.Items.Count; i++)
                    if (ItemKey(kv.Key.Items[i]) == kv.Value)
                    {
                        kv.Key.SelectedIndex = i;
                        break;
                    }
            }
        }

        private static void Select(DataGridView grid, string key, int column)
        {
            foreach (DataGridViewRow row in grid.Rows)
            {
                if (!row.Visible || RowKey(row) != key)
                    continue;
                DataGridViewCell cell = column < row.Cells.Count && row.Cells[column].Visible ? row.Cells[column] : null;
                for (int i = 0; cell == null && i < row.Cells.Count; i++)
                    if (row.Cells[i].Visible)
                        cell = row.Cells[i];
                if (cell == null)
                    return;
                grid.CurrentCell = cell;
                row.Selected = true;
                return;
            }
        }

        private static string RowKey(DataGridViewRow row)
        {
            var bound = row.DataBoundItem as DataRowView;
            if (bound != null)
                return bound.Row.Table.Columns.Contains("_id") ? Convert.ToString(bound["_id"]) : null;
            return ItemKey(row.Tag ?? row.DataBoundItem);
        }

        /// <summary>Khóa nhận diện: thuộc tính/trường Id hoặc Key; chuỗi thì chính nó.</summary>
        private static string ItemKey(object item)
        {
            if (item == null)
                return null;
            var text = item as string;
            if (text != null)
                return text;
            Type type = item.GetType();
            foreach (string name in new[] { "Id", "Key" })
            {
                PropertyInfo p = type.GetProperty(name);
                if (p != null)
                    return Convert.ToString(p.GetValue(item, null));
                FieldInfo f = type.GetField(name);
                if (f != null)
                    return Convert.ToString(f.GetValue(item));
            }
            return null;
        }

        private static IEnumerable<T> Find<T>(Control root) where T : Control
        {
            foreach (Control c in root.Controls)
            {
                var match = c as T;
                if (match != null)
                    yield return match;
                foreach (T inner in Find<T>(c))
                    yield return inner;
            }
        }
    }
}
