using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Theme;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>Nội dung bảng chọn ảnh: ô tìm theo tên, lưới 7 cột × 5 hàng (cuộn), tên ảnh và nút "Bỏ ảnh".</summary>
    internal sealed class ImageGridPanel : Panel
    {
        private const int Columns = 7;
        private const int VisibleRows = 5;

        private readonly float _s;
        private readonly int _cell;
        private readonly PlaceholderTextBox _search = new PlaceholderTextBox { Placeholder = "Tìm theo tên ảnh…", BorderStyle = BorderStyle.FixedSingle };
        private readonly Grid _grid = new Grid();
        private readonly Label _name = new Label { AutoSize = false, AutoEllipsis = true, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
        private readonly FlatButton _clear = new FlatButton { Text = "Bỏ ảnh" };
        private readonly ToolTip _tip = new ToolTip();

        private IList<ImageEntry> _all = new List<ImageEntry>();
        private readonly List<int> _shown = new List<int>();
        private int _selected;
        private int _cursor;
        private int _hover = -1;

        /// <summary>Chỉ số mục được chọn trong danh sách đã <see cref="Bind"/> (0 = không ảnh).</summary>
        public event Action<int> Picked;
        public event Action Cancelled;

        public ImageGridPanel(float scale)
        {
            _s = scale;
            _cell = (int)(44 * scale);
            int pad = (int)(8 * scale);
            int gridWidth = Columns * _cell + SystemInformation.VerticalScrollBarWidth;
            int searchHeight = (int)(28 * scale);
            int footHeight = (int)(36 * scale);
            Size = new Size(gridWidth + pad * 2, pad + searchHeight + pad + VisibleRows * _cell + pad + footHeight + pad);
            Font = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);

            _search.SetBounds(pad, pad, gridWidth, searchHeight);
            _grid.SetBounds(pad, pad * 2 + searchHeight, gridWidth, VisibleRows * _cell);
            int footTop = _grid.Bottom + pad;
            int buttonWidth = (int)(96 * scale);
            _name.SetBounds(pad, footTop, gridWidth - buttonWidth - pad, footHeight);
            _clear.SetBounds(pad + gridWidth - buttonWidth, footTop, buttonWidth, footHeight);
            Controls.Add(_search);
            Controls.Add(_grid);
            Controls.Add(_name);
            Controls.Add(_clear);

            _search.TextChanged += delegate { Filter(); };
            _clear.Click += delegate { Pick(0); };
            _grid.Paint += PaintGrid;
            _grid.MouseMove += delegate(object sender, MouseEventArgs e) { Hover(CellAt(e.Location)); };
            _grid.MouseLeave += delegate { Hover(-1); };
            _grid.MouseClick += delegate(object sender, MouseEventArgs e)
            {
                int cell = CellAt(e.Location);
                if (cell >= 0)
                    Pick(_shown[cell]);
            };
        }

        public void Bind(IList<ImageEntry> entries, int selected)
        {
            ThemeTokens t = ThemeManager.Current;
            BackColor = t.Surface;
            _grid.BackColor = t.Surface;
            _search.BackColor = t.Surface;
            _search.ForeColor = t.Text;
            _search.PlaceholderColor = t.TextMuted;
            _name.ForeColor = t.Text;
            ThemeApplier.ApplyButton(_clear, t, null);
            _clear.SurfaceColor = t.Surface;

            _all = entries;
            _selected = selected;
            _search.Text = "";
            Filter();
            int at = _shown.IndexOf(selected);
            MoveCursor(at < 0 ? 0 : at);
        }

        public void FocusSearch()
        {
            _search.Focus();
        }

        // Mục 0 ("không ảnh") không nằm trong lưới: đã có nút "Bỏ ảnh".
        private void Filter()
        {
            string key = _search.Text.Trim();
            CompareInfo compare = AppCulture.Vi.CompareInfo;
            _shown.Clear();
            for (int i = 1; i < _all.Count; i++)
                if (key.Length == 0
                    || compare.IndexOf(_all[i].Name ?? "", key, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0)
                    _shown.Add(i);
            int rows = (_shown.Count + Columns - 1) / Columns;
            _grid.AutoScrollPosition = Point.Empty;
            _grid.AutoScrollMinSize = new Size(0, rows * _cell);
            _cursor = 0;
            _hover = -1;
            ShowName();
            _grid.Invalidate();
        }

        private int CellAt(Point p)
        {
            int col = p.X / _cell;
            int row = (p.Y - _grid.AutoScrollPosition.Y) / _cell;
            int index = row * Columns + col;
            return col < Columns && p.X >= 0 && index >= 0 && index < _shown.Count ? index : -1;
        }

        private void Hover(int cell)
        {
            if (cell == _hover)
                return;
            _hover = cell;
            _tip.SetToolTip(_grid, cell < 0 ? "" : _all[_shown[cell]].Name);
            ShowName();
            _grid.Invalidate();
        }

        private void ShowName()
        {
            int cell = _hover >= 0 ? _hover : _cursor;
            _name.Text = cell < _shown.Count ? _all[_shown[cell]].Name : "Không tìm thấy ảnh";
        }

        private void MoveCursor(int cell)
        {
            if (_shown.Count == 0)
                return;
            _cursor = Math.Max(0, Math.Min(_shown.Count - 1, cell));
            _hover = -1;
            int top = _cursor / Columns * _cell;
            int viewTop = -_grid.AutoScrollPosition.Y;
            if (top < viewTop)
                _grid.AutoScrollPosition = new Point(0, top);
            else if (top + _cell > viewTop + _grid.Height)
                _grid.AutoScrollPosition = new Point(0, top + _cell - _grid.Height);
            ShowName();
            _grid.Invalidate();
        }

        private void PaintGrid(object sender, PaintEventArgs e)
        {
            ThemeTokens t = ThemeManager.Current;
            int offset = _grid.AutoScrollPosition.Y;
            int pad = (int)(6 * _s);
            for (int i = 0; i < _shown.Count; i++)
            {
                var cell = new Rectangle(i % Columns * _cell, i / Columns * _cell + offset, _cell, _cell);
                if (cell.Bottom < 0 || cell.Top > _grid.Height)
                    continue;
                bool selected = _shown[i] == _selected;
                if (selected || i == _cursor || i == _hover)
                    using (var back = new SolidBrush(Draw.Mix(t.Surface, t.Primary, selected ? 0.30f : 0.14f)))
                        e.Graphics.FillRectangle(back, cell);
                if (selected || i == _cursor)
                    using (var pen = new Pen(t.Primary, 2f))
                        e.Graphics.DrawRectangle(pen, cell.X + 1, cell.Y + 1, cell.Width - 3, cell.Height - 3);
                Bitmap thumb = _all[_shown[i]].Thumb;
                if (thumb != null)
                    e.Graphics.DrawImage(thumb, Rectangle.Inflate(cell, -pad, -pad));
            }
        }

        private void Pick(int index)
        {
            if (Picked != null)
                Picked(index);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Left: MoveCursor(_cursor - 1); return true;
                case Keys.Right: MoveCursor(_cursor + 1); return true;
                case Keys.Up: MoveCursor(_cursor - Columns); return true;
                case Keys.Down: MoveCursor(_cursor + Columns); return true;
                case Keys.Enter:
                    if (_clear.Focused)
                        Pick(0);
                    else if (_cursor < _shown.Count)
                        Pick(_shown[_cursor]);
                    return true;
                case Keys.Escape:
                    if (Cancelled != null)
                        Cancelled();
                    return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _tip.Dispose();
                Font.Dispose();
            }
            base.Dispose(disposing);
        }

        private sealed class Grid : Panel
        {
            public Grid()
            {
                AutoScroll = true;
                DoubleBuffered = true;
            }

            protected override void OnScroll(ScrollEventArgs se)
            {
                base.OnScroll(se);
                Invalidate();
            }

            protected override void OnMouseWheel(MouseEventArgs e)
            {
                base.OnMouseWheel(e);
                Invalidate();
            }
        }
    }
}
