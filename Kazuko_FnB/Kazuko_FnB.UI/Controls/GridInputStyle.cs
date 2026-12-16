using System;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Làm nổi bật ô sửa được và ô đang gõ trên mọi <see cref="DataGridView"/> (spec fb1412-sua-nho S7):
    /// - Ô sửa được (lưới, dòng, cột, ô đều không ReadOnly): nền <see cref="ThemeTokens.GridInputFill"/> khác ô chỉ đọc;
    ///   giữ nguyên cột/ô đã được màn tự tô <c>DefaultCellStyle.BackColor</c> hoặc <c>Style.BackColor</c>.
    /// - Ô đang gõ (<see cref="DataGridView.EditingControlShowing"/>): nền sáng hơn <see cref="ThemeTokens.GridEditingFill"/>
    ///   và viền 2px màu nhấn <see cref="ThemeTokens.Primary"/> vẽ quanh <see cref="DataGridView.EditingPanel"/>.
    /// - Ô chỉ đọc: không vào chế độ sửa, giữ nguyên nền và con trỏ hiện có.
    /// Gắn một lần mỗi lưới từ <see cref="ThemeApplier.ApplyGrid"/>; đọc màu theo <see cref="ThemeManager.Current"/> lúc vẽ.
    /// </summary>
    internal static class GridInputStyle
    {
        private sealed class State
        {
            public Panel HookedPanel;
            public Control HookedEditor;
            public Rectangle LastClipRect;
            public bool HasClipRegion;
        }

        private static readonly ConditionalWeakTable<DataGridView, State> Attached =
            new ConditionalWeakTable<DataGridView, State>();

        /// <summary>Gắn bộ tô ô nhập một lần cho mỗi lưới; gọi lại khi đổi theme sẽ cập nhật cả ô đang gõ (nếu có).</summary>
        public static void Attach(DataGridView grid, ThemeTokens tokens)
        {
            if (grid == null)
                return;
            ThemeTokens active = tokens ?? ThemeManager.Current;
            State state;
            if (Attached.TryGetValue(grid, out state))
            {
                RefreshActiveEditor(grid, state, active);
                return;
            }
            state = new State();
            Attached.Add(grid, state);
            grid.CellFormatting += OnCellFormatting;
            grid.CellPainting += GridInputFrame.OnCellPainting;
            grid.EditingControlShowing += OnEditingControlShowing;
            grid.CellEndEdit += OnCellEndEdit;
            grid.Disposed += OnGridDisposed;
            RefreshActiveEditor(grid, state, active);
        }

        internal static bool IsAttached(DataGridView grid)
        {
            State ignored;
            return grid != null && Attached.TryGetValue(grid, out ignored);
        }

        /// <summary>Kiểm tra ô có phải ô nhập liệu sửa được hay không (lưới, dòng, cột, ô đều không ReadOnly).</summary>
        internal static bool IsEditableCell(DataGridView grid, int rowIndex, int columnIndex)
        {
            if (grid == null || grid.IsDisposed || grid.ReadOnly || !grid.Enabled)
                return false;
            if (rowIndex < 0 || rowIndex >= grid.Rows.Count)
                return false;
            if (columnIndex < 0 || columnIndex >= grid.Columns.Count)
                return false;
            DataGridViewRow row = grid.Rows[rowIndex];
            DataGridViewColumn col = grid.Columns[columnIndex];
            if (row == null || col == null || row.ReadOnly || col.ReadOnly)
                return false;
            DataGridViewCell cell = row.Cells[columnIndex];
            if (cell == null || cell.ReadOnly)
                return false;
            if (cell is DataGridViewButtonCell || cell is DataGridViewLinkCell || cell is DataGridViewImageCell)
                return false;
            return true;
        }

        internal static int BorderWidth(Control control)
        {
            float scale = control != null ? Math.Max(1f, control.DeviceDpi / 96f) : 1f;
            return Math.Max(2, (int)Math.Round(2f * scale));
        }

        internal static bool TryGetExplicitBackColor(DataGridView grid, int rowIndex, int columnIndex, out Color color)
        {
            color = Color.Empty;
            DataGridViewCell cell = grid.Rows[rowIndex].Cells[columnIndex];
            if (cell != null && cell.HasStyle && !cell.Style.BackColor.IsEmpty)
            {
                color = cell.Style.BackColor;
                return true;
            }
            DataGridViewColumn col = grid.Columns[columnIndex];
            if (col != null && col.HasDefaultCellStyle && !col.DefaultCellStyle.BackColor.IsEmpty)
            {
                color = col.DefaultCellStyle.BackColor;
                return true;
            }
            return false;
        }

        private static bool HasExplicitBackColor(DataGridView grid, int rowIndex, int columnIndex)
        {
            Color ignored;
            return TryGetExplicitBackColor(grid, rowIndex, columnIndex, out ignored);
        }

        private static void OnCellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            var grid = sender as DataGridView;
            if (grid == null || e == null || e.CellStyle == null)
                return;
            if (!IsEditableCell(grid, e.RowIndex, e.ColumnIndex))
                return;
            if (HasExplicitBackColor(grid, e.RowIndex, e.ColumnIndex))
                return;
            e.CellStyle.BackColor = ThemeManager.Current.GridInputFill;
        }

        private static void OnEditingControlShowing(object sender, DataGridViewEditingControlShowingEventArgs e)
        {
            var grid = sender as DataGridView;
            if (grid == null || e == null)
                return;
            State state;
            if (!Attached.TryGetValue(grid, out state))
                return;
            DataGridViewCell current = grid.CurrentCell;
            if (current == null || !IsEditableCell(grid, current.RowIndex, current.ColumnIndex))
                return;

            ThemeTokens t = ThemeManager.Current;
            ApplyEditorColors(grid, e.Control, e.CellStyle, t);
            HookEditingPanel(grid, state);
            HookEditingControl(state, e.Control);
            UpdateEditorClip(grid, state);
            if (grid.EditingPanel != null)
                grid.EditingPanel.Invalidate();
        }

        private static void OnCellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            var grid = sender as DataGridView;
            if (grid == null)
                return;
            State state;
            if (Attached.TryGetValue(grid, out state))
                UnhookEditingControl(state);
        }

        private static void OnGridDisposed(object sender, EventArgs e)
        {
            var grid = sender as DataGridView;
            if (grid == null)
                return;
            State state;
            if (!Attached.TryGetValue(grid, out state))
                return;
            grid.CellPainting -= GridInputFrame.OnCellPainting;
            UnhookEditingControl(state);
            UnhookEditingPanel(state);
        }

        private static void RefreshActiveEditor(DataGridView grid, State state, ThemeTokens tokens)
        {
            if (grid == null || grid.IsDisposed || !grid.IsCurrentCellInEditMode)
                return;
            DataGridViewCell current = grid.CurrentCell;
            if (current == null || !IsEditableCell(grid, current.RowIndex, current.ColumnIndex))
                return;
            ApplyEditorColors(grid, grid.EditingControl, null, tokens);
            HookEditingPanel(grid, state);
            HookEditingControl(state, grid.EditingControl);
            UpdateEditorClip(grid, state);
            if (grid.EditingPanel != null)
                grid.EditingPanel.Invalidate();
            if (grid.EditingControl != null)
                grid.EditingControl.Invalidate();
        }

        private static void ApplyEditorColors(
            DataGridView grid,
            Control editor,
            DataGridViewCellStyle cellStyle,
            ThemeTokens tokens)
        {
            Color back = tokens.GridEditingFill;
            Color fore = tokens.Text;
            if (cellStyle != null)
            {
                cellStyle.BackColor = back;
                cellStyle.ForeColor = fore;
            }
            if (grid.EditingPanel != null && !grid.EditingPanel.IsDisposed)
                grid.EditingPanel.BackColor = back;
            if (editor != null && !editor.IsDisposed)
            {
                editor.BackColor = back;
                editor.ForeColor = fore;
            }
        }

        private static void HookEditingPanel(DataGridView grid, State state)
        {
            Panel panel = grid.EditingPanel;
            if (panel == null || panel.IsDisposed || ReferenceEquals(state.HookedPanel, panel))
                return;
            UnhookEditingPanel(state);
            state.HookedPanel = panel;
            panel.Paint += OnEditingPanelPaint;
            panel.SizeChanged += OnEditingPanelSizeChanged;
            panel.VisibleChanged += OnEditingPanelVisibleChanged;
        }

        private static void UnhookEditingPanel(State state)
        {
            Panel panel = state.HookedPanel;
            if (panel == null)
                return;
            panel.Paint -= OnEditingPanelPaint;
            panel.SizeChanged -= OnEditingPanelSizeChanged;
            panel.VisibleChanged -= OnEditingPanelVisibleChanged;
            state.HookedPanel = null;
        }

        private static void HookEditingControl(State state, Control editor)
        {
            if (ReferenceEquals(state.HookedEditor, editor))
                return;
            UnhookEditingControl(state);
            if (editor == null || editor.IsDisposed)
                return;
            state.HookedEditor = editor;
            state.LastClipRect = Rectangle.Empty;
            state.HasClipRegion = false;
            editor.SizeChanged += OnEditorBoundsChanged;
            editor.LocationChanged += OnEditorBoundsChanged;
        }

        private static void UnhookEditingControl(State state)
        {
            Control editor = state.HookedEditor;
            if (editor == null)
                return;
            editor.SizeChanged -= OnEditorBoundsChanged;
            editor.LocationChanged -= OnEditorBoundsChanged;
            if (state.HasClipRegion && !editor.IsDisposed)
            {
                Region old = editor.Region;
                editor.Region = null;
                if (old != null)
                    old.Dispose();
            }
            state.HookedEditor = null;
            state.LastClipRect = Rectangle.Empty;
            state.HasClipRegion = false;
        }

        private static void OnEditingPanelSizeChanged(object sender, EventArgs e)
        {
            var panel = sender as Panel;
            if (panel == null || panel.IsDisposed)
                return;
            var grid = panel.Parent as DataGridView;
            State state;
            if (grid != null && Attached.TryGetValue(grid, out state))
                UpdateEditorClip(grid, state);
            panel.Invalidate();
        }

        private static void OnEditingPanelVisibleChanged(object sender, EventArgs e)
        {
            var panel = sender as Panel;
            if (panel == null || panel.IsDisposed)
                return;
            var grid = panel.Parent as DataGridView;
            State state;
            if (grid == null || !Attached.TryGetValue(grid, out state))
                return;
            if (!panel.Visible)
                UnhookEditingControl(state);
            else
            {
                UpdateEditorClip(grid, state);
                panel.Invalidate();
            }
        }

        private static void OnEditorBoundsChanged(object sender, EventArgs e)
        {
            var editor = sender as Control;
            if (editor == null || editor.IsDisposed)
                return;
            var panel = editor.Parent as Panel;
            var grid = panel != null ? panel.Parent as DataGridView : null;
            State state;
            if (grid != null && Attached.TryGetValue(grid, out state))
            {
                UpdateEditorClip(grid, state);
                panel.Invalidate();
            }
        }

        /// <summary>
        /// Nếu control sửa bên trong (ComboBox hoặc TextBox ở hàng thấp) chạm vào vùng viền 2px của EditingPanel,
        /// cắt Region của control sửa về phần ruột để viền nhấn 2px luôn rõ cả 4 cạnh mà không đổi vị trí bố cục.
        /// </summary>
        private static void UpdateEditorClip(DataGridView grid, State state)
        {
            Panel panel = grid.EditingPanel;
            Control editor = state.HookedEditor;
            if (panel == null || panel.IsDisposed || editor == null || editor.IsDisposed)
                return;
            if (!ReferenceEquals(editor.Parent, panel))
                return;
            int w = panel.ClientSize.Width;
            int h = panel.ClientSize.Height;
            int bw = BorderWidth(panel);
            if (bw * 2 >= w || bw * 2 >= h)
                bw = 1;
            var inner = new Rectangle(bw, bw, w - bw * 2, h - bw * 2);
            if (inner.Width <= 0 || inner.Height <= 0)
                return;

            Rectangle eb = editor.Bounds;
            if (eb.Left >= inner.Left && eb.Top >= inner.Top && eb.Right <= inner.Right && eb.Bottom <= inner.Bottom)
            {
                if (state.HasClipRegion)
                {
                    Region old = editor.Region;
                    editor.Region = null;
                    if (old != null)
                        old.Dispose();
                    state.HasClipRegion = false;
                    state.LastClipRect = Rectangle.Empty;
                }
                return;
            }

            Rectangle inter = Rectangle.Intersect(eb, inner);
            if (inter.Width <= 0 || inter.Height <= 0)
                return;
            var local = new Rectangle(inter.X - eb.X, inter.Y - eb.Y, inter.Width, inter.Height);
            if (state.HasClipRegion && state.LastClipRect == local)
                return;
            Region prev = editor.Region;
            editor.Region = new Region(local);
            if (prev != null)
                prev.Dispose();
            state.LastClipRect = local;
            state.HasClipRegion = true;
        }

        private static void OnEditingPanelPaint(object sender, PaintEventArgs e)
        {
            var panel = sender as Panel;
            if (panel == null || panel.IsDisposed || !panel.Visible)
                return;
            int w = panel.ClientSize.Width;
            int h = panel.ClientSize.Height;
            if (w <= 2 || h <= 2)
                return;
            int bw = BorderWidth(panel);
            if (bw * 2 >= w || bw * 2 >= h)
                bw = 1;
            Color accent = ThemeManager.Current.Primary;
            using (var brush = new SolidBrush(accent))
            {
                e.Graphics.FillRectangle(brush, 0, 0, w, bw);
                e.Graphics.FillRectangle(brush, 0, h - bw, w, bw);
                e.Graphics.FillRectangle(brush, 0, bw, bw, h - bw * 2);
                e.Graphics.FillRectangle(brush, w - bw, bw, bw, h - bw * 2);
            }
        }
    }
}
