using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Hộp thoại ghép cột file Excel với các trường mặt hàng (docs/specs/nhap-excel.md §3.1).
    /// Dùng DataGridView 2 cột (Trường mặt hàng / Cột trong file Excel) để gọn ở 150% DPI trên 1366x768.
    /// </summary>
    internal sealed class ProductExcelColumnMapDialog : ThemedDialog
    {
        private const string NoneChoice = "(Không chọn)";

        private readonly IList<string> _sheetHeaders;
        private readonly List<ProductExcelFieldSpec> _allowedFields;
        private readonly bool _canViewPrice;
        private readonly bool _useProductCode;
        private readonly bool _useTwoUnits;
        private readonly DataGridView _grid = new DataGridView();
        private readonly FlatButton _btnAuto;
        private readonly FlatButton _btnAccept;
        private readonly FlatButton _btnCancel;

        public Dictionary<ProductExcelField, int> ColumnMap { get; private set; }

        internal DataGridView GridForTest { get { return _grid; } }
        internal FlatButton AutoButtonForTest { get { return _btnAuto; } }
        internal FlatButton AcceptButtonForTest { get { return _btnAccept; } }

        public ProductExcelColumnMapDialog(
            IList<string> sheetHeaders,
            IDictionary<ProductExcelField, int> initialMap,
            bool canViewPrice,
            bool useProductCode,
            bool useTwoUnits)
            : base("GHÉP CỘT EXCEL MẶT HÀNG", "Chọn cột tương ứng trong file Excel cho từng trường mặt hàng.", 640, 440)
        {
            _sheetHeaders = sheetHeaders ?? new List<string>();
            _canViewPrice = canViewPrice;
            _useProductCode = useProductCode;
            _useTwoUnits = useTwoUnits;
            _allowedFields = ProductQuickAddSchema.GetAllFields(canViewPrice, useProductCode, useTwoUnits);
            ColumnMap = CloneOrDefault(initialMap);

            BuildGrid();

            _btnCancel = AddButton("Hủy bỏ", null, delegate { DialogResult = DialogResult.Cancel; Close(); });
            _btnAccept = AddButton("Chấp nhận", "primary", delegate { AcceptMapping(); });
            _btnAuto = AddButton("Tự động chọn", null, delegate { RunAutoDetect(); });
            CancelButton = _btnCancel;

            PopulateRows(ColumnMap);
        }

        private Dictionary<ProductExcelField, int> CloneOrDefault(IDictionary<ProductExcelField, int> initialMap)
        {
            var map = new Dictionary<ProductExcelField, int>();
            for (int i = 0; i < _allowedFields.Count; i++)
            {
                ProductExcelField f = _allowedFields[i].Field;
                int idx;
                map[f] = initialMap != null && initialMap.TryGetValue(f, out idx) ? idx : -1;
            }
            return map;
        }

        private void BuildGrid()
        {
            float s = Dpi;
            Font bodyFont = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);
            Font headFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize);

            _grid.Dock = DockStyle.Fill;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.RowHeadersVisible = false;
            _grid.MultiSelect = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.EditMode = DataGridViewEditMode.EditOnEnter;
            _grid.Font = bodyFont;
            _grid.ColumnHeadersDefaultCellStyle.Font = headFont;
            _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            _grid.ColumnHeadersHeight = (int)(32 * s);
            _grid.RowTemplate.Height = (int)(30 * s);
            _grid.DataError += delegate (object sender, DataGridViewDataErrorEventArgs e) { e.ThrowException = false; };

            var colField = new DataGridViewTextBoxColumn
            {
                Name = "colField",
                HeaderText = "Trường mặt hàng",
                ReadOnly = true,
                SortMode = DataGridViewColumnSortMode.NotSortable,
                Width = (int)(220 * s)
            };

            var choices = new List<HeaderOption>();
            choices.Add(new HeaderOption(-1, NoneChoice));
            for (int i = 0; i < _sheetHeaders.Count; i++)
                choices.Add(new HeaderOption(i, (i + 1) + ". " + _sheetHeaders[i]));

            var colExcel = new DataGridViewComboBoxColumn
            {
                Name = "colExcel",
                HeaderText = "Cột trong file Excel",
                DataSource = choices,
                DisplayMember = "Text",
                ValueMember = "Index",
                FlatStyle = FlatStyle.Flat,
                DisplayStyle = DataGridViewComboBoxDisplayStyle.ComboBox,
                SortMode = DataGridViewColumnSortMode.NotSortable,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
            };

            _grid.Columns.Add(colField);
            _grid.Columns.Add(colExcel);
            Body.Controls.Add(_grid);
        }

        private void PopulateRows(IDictionary<ProductExcelField, int> map)
        {
            _grid.Rows.Clear();
            for (int i = 0; i < _allowedFields.Count; i++)
            {
                ProductExcelFieldSpec spec = _allowedFields[i];
                int colIdx;
                if (map == null || !map.TryGetValue(spec.Field, out colIdx) || colIdx < 0 || colIdx >= _sheetHeaders.Count)
                    colIdx = -1;
                string label = spec.Field == ProductExcelField.Name ? spec.Header + " *" : spec.Header;
                int rowIndex = _grid.Rows.Add(label, colIdx);
                _grid.Rows[rowIndex].Tag = spec.Field;
            }
        }

        private void RunAutoDetect()
        {
            _grid.EndEdit();
            Dictionary<ProductExcelField, int> detected = ProductQuickAddSchema.AutoDetectColumns(
                _sheetHeaders, _canViewPrice, _useProductCode, _useTwoUnits);
            PopulateRows(detected);
        }

        private void AcceptMapping()
        {
            _grid.EndEdit();
            var result = new Dictionary<ProductExcelField, int>();
            for (int i = 0; i < _grid.Rows.Count; i++)
            {
                DataGridViewRow row = _grid.Rows[i];
                if (!(row.Tag is ProductExcelField))
                    continue;
                var field = (ProductExcelField)row.Tag;
                object val = row.Cells["colExcel"].Value;
                int idx = val is int ? (int)val : -1;
                result[field] = idx;
            }
            ColumnMap = result;
            DialogResult = DialogResult.OK;
            Close();
        }

        internal void SetFieldColumnForTest(ProductExcelField field, int columnIndex)
        {
            for (int i = 0; i < _grid.Rows.Count; i++)
            {
                if (_grid.Rows[i].Tag is ProductExcelField && (ProductExcelField)_grid.Rows[i].Tag == field)
                {
                    _grid.Rows[i].Cells["colExcel"].Value = columnIndex;
                    return;
                }
            }
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            if (_grid != null)
                ThemeApplier.ApplyGrid(_grid, ThemeManager.Current);
        }

        private sealed class HeaderOption
        {
            public int Index { get; private set; }
            public string Text { get; private set; }

            public HeaderOption(int index, string text)
            {
                Index = index;
                Text = text;
            }
        }
    }
}
