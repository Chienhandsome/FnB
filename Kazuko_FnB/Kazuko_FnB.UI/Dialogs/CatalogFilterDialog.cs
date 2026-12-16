using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>Hộp "Thiết lập bộ lọc" (spec docs/specs/bo-loc-danh-muc/giao-dien.md §2).</summary>
    internal sealed class CatalogFilterDialog : ThemedDialog
    {
        private static readonly string[] DefaultChoices =
        {
            "", "Hôm nay", "Tuần này", "Tháng này", "Năm nay", "7 ngày gần nhất", "15 ngày gần nhất",
            "30 ngày gần nhất", "45 ngày gần nhất", "90 ngày gần nhất", "Tất cả"
        };

        private readonly CatalogFilterSetup _setup;
        private readonly List<CatalogFilterItem> _used;
        private readonly DataGridView _left = NewGrid();
        private readonly DataGridView _right = NewGrid();
        private readonly InputBox _find = new InputBox();
        private readonly ComboBox _default = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        private readonly FlatButton _add = new FlatButton { Text = "Thêm >>" };
        private readonly FlatButton _remove = new FlatButton { Text = "<< Xóa" };
        private readonly FlatButton _up = new FlatButton { Text = "Chuyển lên" };
        private readonly FlatButton _down = new FlatButton { Text = "Chuyển xuống" };
        private bool _filling;

        public CatalogFilterDialog(CatalogFilterSetup setup)
            : base("Thiết lập bộ lọc", "", 900, 600)
        {
            _setup = setup;
            _used = setup.Items.Select(i => new CatalogFilterItem { ColId = i.ColId, Key = i.Key, DefaultValue = i.DefaultValue }).ToList();
            Build();
            FillLeft(null);
            FillRight(0);
        }

        public IList<CatalogFilterItem> Items
        {
            get { return _used; }
        }

        private static DataGridView NewGrid()
        {
            return new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                MultiSelect = false,
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect
            };
        }

        private void Build()
        {
            float s = Dpi;
            Font font = AppFonts.Body(10f);
            var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 2 };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 104 * s));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 132 * s));
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 42 * s));

            _left.Columns.Add("data", "Cột không sử dụng");
            _right.Columns.Add("data", "Cột đang sử dụng");
            _right.Columns.Add("value", "Giá trị ban đầu");
            foreach (DataGridView g in new[] { _left, _right })
            {
                g.Font = font;
                g.RowTemplate.Height = (int)(32 * s);
                g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
                g.ColumnHeadersHeight = (int)(34 * s);
                foreach (DataGridViewColumn c in g.Columns)
                {
                    c.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                    c.SortMode = DataGridViewColumnSortMode.NotSortable;
                }
                g.CellPainting += PaintColumnName;
            }
            _right.Columns[0].FillWeight = 57;
            _right.Columns[1].FillWeight = 43;
            table.Controls.Add(_left, 0, 0);
            table.Controls.Add(_right, 2, 0);
            table.Controls.Add(Stack(_add, _remove), 1, 0);
            table.Controls.Add(Stack(_up, _down), 3, 0);

            _find.Dock = DockStyle.Fill;
            _find.Placeholder = "Tìm cột...";
            _find.Inner.Font = font;
            table.Controls.Add(_find, 0, 1);
            var bottom = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
            bottom.Controls.Add(NewLabel("Giá trị ban đầu:", font, (int)(120 * s), (int)(32 * s)));
            _default.Font = font;
            foreach (string d in DefaultChoices)
                _default.Items.Add(d);
            bottom.Controls.Add(new FieldFrame(_default, 0) { Size = new Size((int)(170 * s), (int)(32 * s)) });
            table.Controls.Add(bottom, 2, 1);
            Body.Controls.Add(table);

            _add.Click += delegate { AddSelected(); };
            _remove.Click += delegate { RemoveSelected(); };
            _up.Click += delegate { Move(-1); };
            _down.Click += delegate { Move(1); };
            _left.CellDoubleClick += delegate(object o, DataGridViewCellEventArgs e) { if (e.RowIndex >= 0) AddSelected(); };
            _right.CellDoubleClick += delegate(object o, DataGridViewCellEventArgs e) { if (e.RowIndex >= 0) RemoveSelected(); };
            _right.SelectionChanged += delegate { SyncState(); };
            _right.CurrentCellChanged += delegate { SyncState(); }; // SelectionChanged chạy trước khi CurrentRow đổi
            _find.TextChanged += delegate { FillLeft(null); };
            _default.SelectedIndexChanged += delegate { SetDefault(); };

            AddButton("Đóng", null, delegate { DialogResult = DialogResult.Cancel; });
            AddButton("Chấp nhận", "primary", delegate { DialogResult = DialogResult.OK; });
        }

        private static Label NewLabel(string text, Font font, int width = 0, int height = 0)
        {
            var label = new Label { Text = text, Font = font, TextAlign = ContentAlignment.MiddleLeft };
            if (width > 0)
                label.Size = new Size(width, height);
            else
                label.Dock = DockStyle.Fill;
            return label;
        }

        private Control Stack(FlatButton first, FlatButton second)
        {
            float s = Dpi;
            var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
            panel.Padding = new Padding((int)(4 * s), (int)(100 * s), 0, 0);
            int width = first == _add ? (int)(92 * s) : (int)(122 * s);
            foreach (FlatButton b in new[] { first, second })
            {
                b.Size = new Size(width, (int)(40 * s));
                b.Margin = new Padding(0, 0, 0, (int)(8 * s));
                panel.Controls.Add(b);
            }
            return panel;
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            ThemeTokens t = ThemeManager.Current;
            float s = Dpi;
            // Danh sách chọn cột: chữ canh trái có lề, dòng đang chọn tô nhạt để màu ô chọn vẫn đọc được.
            Color selected = Draw.Mix(t.Surface, t.Primary, 0.18f);
            var pad = new Padding((int)(8 * s), 0, (int)(4 * s), 0);
            foreach (DataGridView g in new[] { _left, _right })
            {
                g.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
                g.ColumnHeadersDefaultCellStyle.Padding = pad;
                g.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
                foreach (DataGridViewCellStyle style in new[] { g.DefaultCellStyle, g.AlternatingRowsDefaultCellStyle })
                {
                    style.Padding = pad;
                    style.SelectionBackColor = selected;
                    style.SelectionForeColor = t.Text;
                }
            }
        }

        /// <summary>Tên cột đậm nhạt hai phần: tên trường (cột chọn thì màu chủ đạo), tên bảng mờ.</summary>
        private void PaintColumnName(object sender, DataGridViewCellPaintingEventArgs e)
        {
            var grid = (DataGridView)sender;
            if (e.RowIndex < 0 || e.ColumnIndex != 0)
                return;
            var column = grid.Rows[e.RowIndex].Tag as CatalogFilterColumn;
            if (column == null)
                return;

            ThemeTokens t = ThemeManager.Current;
            e.Paint(e.CellBounds, DataGridViewPaintParts.All & ~DataGridViewPaintParts.ContentForeground);
            const TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter
                | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix
                | TextFormatFlags.NoPadding;
            int pad = (int)(8 * Dpi);
            var area = new Rectangle(e.CellBounds.X + pad, e.CellBounds.Y, e.CellBounds.Width - pad * 2, e.CellBounds.Height);
            TextRenderer.DrawText(e.Graphics, column.Caption, e.CellStyle.Font, area,
                column.Kind == CatalogFilterKind.Choice ? t.Primary : t.Text, flags);
            // Đo không kèm cờ cắt "…": kèm theo thì bề rộng trả về bị co, hai phần chữ đè lên nhau.
            int used = TextRenderer.MeasureText(e.Graphics, column.Caption, e.CellStyle.Font, new Size(int.MaxValue, area.Height),
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding).Width + (int)(6 * Dpi);
            if (used < area.Width)
                TextRenderer.DrawText(e.Graphics, column.TableCaption, e.CellStyle.Font,
                    new Rectangle(area.X + used, area.Y, area.Width - used, area.Height), t.TextMuted, flags);
            e.Handled = true;
        }

        private void FillLeft(string selectColId)
        {
            string term = CatalogRepository.Fold(_find.Text.Trim());
            _left.Rows.Clear();
            foreach (CatalogFilterColumn c in _setup.Columns)
            {
                if (_used.Any(u => u.ColId == c.ColId) || !CatalogRepository.Fold(c.DisplayName).Contains(term))
                    continue;
                int i = _left.Rows.Add(c.DisplayName);
                _left.Rows[i].Tag = c;
                if (c.ColId == selectColId)
                    _left.CurrentCell = _left.Rows[i].Cells[0];
            }
            SyncState();
        }

        private void FillRight(int select)
        {
            _filling = true;
            _right.Rows.Clear();
            foreach (CatalogFilterItem item in _used)
            {
                CatalogFilterColumn c = _setup.Find(item.ColId);
                int i = _right.Rows.Add(c.DisplayName, item.DefaultValue);
                _right.Rows[i].Tag = c;
            }
            if (_right.Rows.Count > 0)
                _right.CurrentCell = _right.Rows[Math.Max(0, Math.Min(select, _right.Rows.Count - 1))].Cells[0];
            _filling = false;
            SyncState();
        }

        private int Current
        {
            get { return _right.CurrentRow == null ? -1 : _right.CurrentRow.Index; }
        }

        private void SyncState()
        {
            if (_filling)
                return;
            int i = Current;
            bool isDate = i >= 0 && i < _used.Count && _setup.Find(_used[i].ColId).Kind == CatalogFilterKind.Date;
            _filling = true;
            _default.Enabled = isDate;
            if (isDate)
            {
                string value = _used[i].DefaultValue ?? "";
                if (!_default.Items.Contains(value))
                    _default.Items.Add(value); // giá trị app gốc đã lưu mà danh sách không có
                _default.SelectedItem = value;
            }
            else
            {
                _default.SelectedIndex = -1;
            }
            _filling = false;
            _add.Enabled = _left.CurrentRow != null;
            _remove.Enabled = i >= 0;
            _up.Enabled = i > 0;
            _down.Enabled = i >= 0 && i < _used.Count - 1;
        }

        private void SetDefault()
        {
            int i = Current;
            if (_filling || i < 0 || _default.SelectedItem == null)
                return;
            _used[i].DefaultValue = (string)_default.SelectedItem;
            _right.Rows[i].Cells[1].Value = _used[i].DefaultValue;
        }

        private void AddSelected()
        {
            if (_left.CurrentRow == null)
                return;
            var c = (CatalogFilterColumn)_left.CurrentRow.Tag;
            _used.Add(new CatalogFilterItem { ColId = c.ColId, Key = c.Key, DefaultValue = "" });
            FillRight(_used.Count - 1);
            FillLeft(null);
        }

        private void RemoveSelected()
        {
            int i = Current;
            if (i < 0)
                return;
            string colId = _used[i].ColId;
            _used.RemoveAt(i);
            FillRight(i);
            FillLeft(colId);
        }

        private new void Move(int step)
        {
            int i = Current;
            int j = i + step;
            if (i < 0 || j < 0 || j >= _used.Count)
                return;
            CatalogFilterItem item = _used[i];
            _used.RemoveAt(i);
            _used.Insert(j, item);
            FillRight(j);
        }
    }
}
