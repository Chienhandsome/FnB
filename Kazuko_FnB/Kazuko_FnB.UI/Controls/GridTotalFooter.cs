using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Dòng TỔNG dưới lưới, bật/tắt bằng nút "Tổng" như app gốc: chữ TỔNG bên trái, dưới mỗi cột số
    /// (tiền, số lượng: kiểu decimal/double/float) là ô trắng ghi tổng các dòng đang hiện, căn phải đúng cột,
    /// trượt theo khi cuộn ngang. Cột số nguyên (STT, thứ tự…), chữ, ngày, ô tích không cộng.
    /// </summary>
    internal sealed class GridTotalFooter : Control
    {
        private readonly DataGridView _grid;
        private readonly Dictionary<int, decimal> _sums = new Dictionary<int, decimal>();
        private Font _font;
        private bool _dirty = true;

        private GridTotalFooter(DataGridView grid)
        {
            _grid = grid;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Dock = DockStyle.Bottom;
            Visible = false;
            TabStop = false;
            float s = grid.DeviceDpi / 96f;
            Height = (int)Math.Round(30 * s);
            _font = AppFonts.Bold(ThemeManager.BodyFontSize);

            EventHandler recalc = delegate { MarkDirty(); };
            grid.DataBindingComplete += delegate { MarkDirty(); };
            grid.RowsAdded += delegate { MarkDirty(); };
            grid.RowsRemoved += delegate { MarkDirty(); };
            grid.CellValueChanged += delegate { MarkDirty(); };
            grid.Sorted += recalc;
            grid.ColumnAdded += delegate { MarkDirty(); };
            grid.ColumnRemoved += delegate { MarkDirty(); };
            grid.Scroll += delegate { Invalidate(); };
            grid.ColumnWidthChanged += delegate { Invalidate(); };
            grid.ColumnDisplayIndexChanged += delegate { Invalidate(); };
            grid.ColumnStateChanged += delegate { Invalidate(); };
            grid.Resize += delegate { Invalidate(); };
            EventHandler onTheme = delegate { Invalidate(); };
            ThemeManager.ThemeChanged += onTheme;
            Disposed += delegate
            {
                ThemeManager.ThemeChanged -= onTheme;
                if (_font != null)
                    _font.Dispose();
                _font = null;
            };
        }

        /// <summary>
        /// Tạo dòng tổng ngay dưới lưới: bọc lưới vào một khung mới đúng chỗ cũ (cùng Dock, vị trí, thứ tự z),
        /// trong khung lưới Fill và dòng tổng neo đáy, nên dòng tổng luôn sát lưới dù khung cha còn pane khác.
        /// </summary>
        internal static GridTotalFooter Attach(DataGridView grid)
        {
            if (grid == null || grid.Parent == null)
                throw new InvalidOperationException("Lưới chưa nằm trong khung cha.");
            Control parent = grid.Parent;
            var host = new Panel
            {
                Dock = grid.Dock,
                Anchor = grid.Anchor,
                Bounds = grid.Bounds,
                Margin = grid.Margin,
                BackColor = Color.Transparent
            };
            int index = parent.Controls.GetChildIndex(grid);
            parent.SuspendLayout();
            parent.Controls.Add(host);
            parent.Controls.SetChildIndex(host, index);
            grid.Dock = DockStyle.Fill;
            host.Controls.Add(grid);
            var footer = new GridTotalFooter(grid);
            host.Controls.Add(footer);
            // Neo đáy phải được xếp trước lưới Fill: dòng tổng có chỉ số z lớn hơn lưới.
            host.Controls.SetChildIndex(grid, 0);
            parent.ResumeLayout(true);
            return footer;
        }

        /// <summary>Bật/tắt dòng tổng; trả trạng thái mới.</summary>
        internal bool Toggle()
        {
            Visible = !Visible;
            if (Visible)
                MarkDirty();
            return Visible;
        }

        internal decimal? SumForTest(string columnName)
        {
            Recalc();
            DataGridViewColumn c = _grid.Columns[columnName];
            decimal v;
            return c != null && _sums.TryGetValue(c.Index, out v) ? v : (decimal?)null;
        }

        private void MarkDirty()
        {
            _dirty = true;
            if (Visible)
                Invalidate();
        }

        private void Recalc()
        {
            if (!_dirty)
                return;
            _dirty = false;
            _sums.Clear();
            foreach (DataGridViewColumn c in _grid.Columns)
            {
                if (!c.Visible || !IsSummable(c))
                    continue;
                decimal sum = 0m;
                bool any = false;
                foreach (DataGridViewRow r in _grid.Rows)
                {
                    if (!r.Visible || r.IsNewRow)
                        continue;
                    decimal v;
                    if (TryNumber(r.Cells[c.Index].Value, out v))
                    {
                        sum += v;
                        any = true;
                    }
                }
                if (any || IsDecimalType(c.ValueType))
                    _sums[c.Index] = sum;
            }
        }

        /// <summary>Cột cộng được: kiểu khai báo là số thực, hoặc (không khai báo) ô đầu có giá trị là số thực.</summary>
        private bool IsSummable(DataGridViewColumn c)
        {
            if (c is DataGridViewCheckBoxColumn || c is DataGridViewImageColumn)
                return false;
            if (c.ValueType != null && c.ValueType != typeof(object))
                return IsDecimalType(c.ValueType);
            foreach (DataGridViewRow r in _grid.Rows)
            {
                object v = r.Cells[c.Index].Value;
                if (v == null || v is DBNull)
                    continue;
                return IsDecimalType(v.GetType());
            }
            return false;
        }

        private static bool IsDecimalType(Type t)
        {
            if (t == null)
                return false;
            t = Nullable.GetUnderlyingType(t) ?? t;
            return t == typeof(decimal) || t == typeof(double) || t == typeof(float);
        }

        private static bool TryNumber(object v, out decimal d)
        {
            d = 0m;
            if (v == null || v is DBNull)
                return false;
            if (v is decimal) { d = (decimal)v; return true; }
            if (v is double) { d = (decimal)(double)v; return true; }
            if (v is float) { d = (decimal)(float)v; return true; }
            return false;
        }

        private string FormatSum(DataGridViewColumn c, decimal v)
        {
            DataGridViewCellStyle st = c.InheritedStyle;
            string fmt = st != null && !string.IsNullOrEmpty(st.Format) ? st.Format : "#,##0.##";
            IFormatProvider fp = st != null && st.FormatProvider != null ? st.FormatProvider : CultureInfo.CurrentCulture;
            try
            {
                return v.ToString(fmt, fp);
            }
            catch (FormatException)
            {
                return v.ToString("#,##0.##", fp);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Recalc();
            ThemeTokens t = ThemeManager.Current;
            Graphics g = e.Graphics;
            float s = DeviceDpi / 96f;
            using (var bg = new SolidBrush(Draw.Mix(t.Surface, t.Primary, 0.08f)))
                g.FillRectangle(bg, ClientRectangle);
            using (var pen = new Pen(t.Border))
                g.DrawLine(pen, 0, 0, Width, 0);

            int pad = (int)Math.Round(4 * s);
            var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            int labelRight = (int)Math.Round(8 * s) + TextRenderer.MeasureText("TỔNG", _font).Width;
            TextRenderer.DrawText(g, "TỔNG", _font, new Rectangle((int)Math.Round(8 * s), 0, labelRight, Height), t.Text,
                flags | TextFormatFlags.Left);

            int offset = _grid.Left - Left;
            foreach (KeyValuePair<int, decimal> kv in _sums)
            {
                if (kv.Key >= _grid.Columns.Count)
                    continue;
                DataGridViewColumn c = _grid.Columns[kv.Key];
                Rectangle cr = _grid.GetColumnDisplayRectangle(c.Index, false);
                if (cr.Width <= 0)
                    continue;
                var box = new Rectangle(cr.Left + offset, pad, cr.Width - 1, Height - pad * 2);
                if (box.Right <= labelRight)
                    continue;
                using (var br = new SolidBrush(t.Surface))
                    g.FillRectangle(br, box);
                using (var pen = new Pen(t.Border))
                    g.DrawRectangle(pen, box);
                var textBox = new Rectangle(box.Left + pad, box.Top, Math.Max(0, box.Width - pad * 2), box.Height);
                TextRenderer.DrawText(g, FormatSum(c, kv.Value), _font, textBox, t.Text,
                    flags | TextFormatFlags.Right | TextFormatFlags.EndEllipsis);
            }
        }
    }
}
