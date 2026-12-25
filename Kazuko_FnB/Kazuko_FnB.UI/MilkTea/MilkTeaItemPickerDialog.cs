using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.MilkTea
{
    /// <summary>Hộp chọn một mặt hàng đang bán từ Danh mục mặt hàng (dùng cho chọn Size và Topping).</summary>
    internal sealed class MilkTeaItemPickerDialog : ThemedDialog
    {
        private readonly List<MilkTeaItemLookup> _allItems;
        private readonly HashSet<string> _excludedIds;
        private readonly Font _bodyFont;

        private readonly InputBox _txtSearch = new InputBox { Placeholder = "Tìm theo tên, mã hàng hoặc nhóm..." };
        private readonly DataGridView _grid = new DataGridView { Dock = DockStyle.Fill };
        private readonly FlatButton _btnSelect;
        private readonly FlatButton _btnClose;

        public MilkTeaItemLookup SelectedItem { get; private set; }

        public MilkTeaItemPickerDialog(
            string title,
            IList<MilkTeaItemLookup> items,
            ICollection<string> excludedProductIds = null)
            : base(title, "Chọn một mặt hàng từ Danh mục mặt hàng", 640, 460)
        {
            _allItems = items != null ? new List<MilkTeaItemLookup>(items) : new List<MilkTeaItemLookup>();
            _excludedIds = excludedProductIds != null
                ? new HashSet<string>(excludedProductIds, StringComparer.Ordinal)
                : new HashSet<string>(StringComparer.Ordinal);
            _bodyFont = AppFonts.Body(ThemeManager.BodyFontSize);

            AllowResize = true;
            _btnClose = AddButton("Đóng", null, delegate { DialogResult = DialogResult.Cancel; Close(); });
            _btnSelect = AddButton("Chọn", "primary", delegate { CommitSelection(); });
            CancelButton = _btnClose;
            AcceptButton = _btnSelect;

            BuildLayout();
            PopulateGrid();
            ApplyDialogTheme();

            Shown += delegate
            {
                _txtSearch.Inner.Focus();
            };
        }

        private void BuildLayout()
        {
            float s = Dpi;
            var topBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = (int)Math.Round(40 * s),
                Padding = new Padding(0, 0, 0, (int)Math.Round(8 * s))
            };
            _txtSearch.Dock = DockStyle.Fill;
            _txtSearch.Inner.Font = _bodyFont;
            _txtSearch.TextChanged += delegate { PopulateGrid(); };
            topBar.Controls.Add(_txtSearch);

            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.MultiSelect = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.RowHeadersVisible = false;
            _grid.AutoGenerateColumns = false;
            _grid.Font = _bodyFont;
            _grid.RowTemplate.Height = Math.Max((int)Math.Round(30 * s), 28);
            _grid.ColumnHeadersHeight = (int)Math.Round(32 * s);
            _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            _grid.DataError += delegate (object sender, DataGridViewDataErrorEventArgs e) { e.ThrowException = false; };
            _grid.SelectionChanged += delegate { UpdateButtons(); };
            _grid.CellDoubleClick += delegate (object sender, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex >= 0)
                    CommitSelection();
            };

            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colCode",
                HeaderText = "Mã hàng",
                Width = (int)Math.Round(90 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colName",
                HeaderText = "Tên mặt hàng",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colGroup",
                HeaderText = "Nhóm hàng",
                Width = (int)Math.Round(135 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
            var colPrice = new DataGridViewTextBoxColumn
            {
                Name = "colPrice",
                HeaderText = "Giá bán",
                Width = (int)Math.Round(90 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            colPrice.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _grid.Columns.Add(colPrice);

            var colRecipe = new DataGridViewTextBoxColumn
            {
                Name = "colRecipe",
                HeaderText = "Định lượng",
                Width = (int)Math.Round(88 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            colRecipe.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            _grid.Columns.Add(colRecipe);

            Body.Controls.Add(_grid);
            Body.Controls.Add(topBar);
            _grid.BringToFront();
        }

        private void PopulateGrid()
        {
            string filter = CatalogRepository.Fold((_txtSearch.Text ?? "").Trim());
            _grid.Rows.Clear();
            ThemeTokens t = ThemeManager.Current;

            for (int i = 0; i < _allItems.Count; i++)
            {
                MilkTeaItemLookup item = _allItems[i];
                if (_excludedIds.Contains(item.ProductId))
                    continue;
                if (filter.Length > 0)
                {
                    string hay = CatalogRepository.Fold((item.Name ?? "") + " " + (item.Code ?? "") + " " + (item.GroupName ?? ""));
                    if (hay.IndexOf(filter, StringComparison.Ordinal) < 0)
                        continue;
                }
                int idx = _grid.Rows.Add(
                    item.Code ?? "",
                    item.Name ?? "",
                    item.GroupName ?? "",
                    item.SellPrice.ToString("#,##0", AppCulture.Vi),
                    item.HasRecipe ? "Có" : "Chưa có");
                _grid.Rows[idx].Tag = item;
                if (!item.HasRecipe)
                    _grid.Rows[idx].Cells["colRecipe"].Style.ForeColor = t.Warning;
            }

            if (_grid.Rows.Count > 0)
            {
                _grid.ClearSelection();
                _grid.Rows[0].Selected = true;
                _grid.CurrentCell = _grid.Rows[0].Cells[0];
            }
            UpdateButtons();
        }

        private void UpdateButtons()
        {
            _btnSelect.Enabled = _grid.CurrentRow != null && _grid.CurrentRow.Tag is MilkTeaItemLookup;
        }

        private void CommitSelection()
        {
            if (_grid.CurrentRow == null)
                return;
            var item = _grid.CurrentRow.Tag as MilkTeaItemLookup;
            if (item == null)
                return;
            SelectedItem = item;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _bodyFont.Dispose();
            base.Dispose(disposing);
        }
    }
}
