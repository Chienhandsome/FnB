using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>Xử lý xuất mẫu, nạp file Excel, ghép cột, tô dòng lỗi, xóa dòng lỗi và lưu 1 giao dịch.</summary>
    internal sealed partial class ProductQuickAddDialog
    {
        private const int MaxWarningErrors = 15;

        private void LoadInitialLookups()
        {
            try
            {
                _snapshot = _repo.LoadSnapshot();
            }
            catch (DataAccessException ex)
            {
                ShowWarning("Không đọc được dữ liệu danh mục: " + UserError.Text(ex));
                _snapshot = new ProductQuickAddLookupSnapshot();
            }
            PopulateCommonLookups();
            AttachCatalogLinks();
        }

        // ------------------------------------------------------------------ Xuất file mẫu

        private void ExportTemplateInteractive(bool allColumns)
        {
            using (var sfd = new SaveFileDialog())
            {
                sfd.Title = allColumns ? "Lưu file mẫu (tất cả cột)" : "Lưu file mẫu (các cột đang hiển thị)";
                sfd.Filter = "Excel 97-2003 (*.xls)|*.xls|Excel (*.xlsx)|*.xlsx";
                sfd.DefaultExt = "xls";
                sfd.AddExtension = true;
                sfd.OverwritePrompt = true;
                sfd.FileName = allColumns ? "MauMatHang_TatCaCot.xls" : "MauMatHang_HienThi.xls";
                if (sfd.ShowDialog(this) != DialogResult.OK)
                    return;
                if (ExportTemplateToFile(allColumns, sfd.FileName))
                {
                    LastInfoForTest = "Đã xuất file mẫu: " + sfd.FileName;
                    if (!SuppressPopup)
                        ExportedFileOpener.AskAndOpen(this, sfd.FileName);
                }
            }
        }

        internal bool ExportTemplateToFile(bool allColumns, string filePath)
        {
            List<ProductExcelFieldSpec> specs = allColumns
                ? ProductQuickAddSchema.GetAllFields(_canViewPrice, _useProductCode, _useTwoUnits)
                : ProductQuickAddSchema.GetVisibleFields(_catalogVisibleHeaders, _canViewPrice, _useProductCode, _useTwoUnits);
            List<string> headers = ProductQuickAddSchema.ExtractHeaders(specs);
            try
            {
                ProductQuickAddExcelWriter.WriteTemplate(filePath, headers);
                return true;
            }
            catch (Exception ex)
            {
                ShowWarning("Không xuất được file mẫu: " + UserError.Text(ex));
                return false;
            }
        }

        // ------------------------------------------------------------------ Chọn file & ghép cột

        private void BrowseAndLoadFile()
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Title = "Chọn file Excel mặt hàng";
                ofd.Filter = "Excel (*.xlsx;*.xls)|*.xlsx;*.xls|Tất cả (*.*)|*.*";
                if (ofd.ShowDialog(this) != DialogResult.OK)
                    return;
                LoadExcelFile(ofd.FileName, true);
            }
        }

        internal bool LoadExcelFile(string filePath, bool openMapDialog)
        {
            QuoteExcelSheetData sheet;
            try
            {
                sheet = QuoteExcelReader.ReadFirstSheet(filePath);
            }
            catch (Exception ex)
            {
                ShowWarning("Không đọc được tệp Excel: " + UserError.Text(ex));
                return false;
            }

            if (sheet.Headers.Count == 0)
            {
                ShowWarning("Tệp Excel không có dữ liệu.");
                return false;
            }

            Dictionary<ProductExcelField, int> detected = ProductQuickAddSchema.AutoDetectColumns(
                sheet.Headers, _canViewPrice, _useProductCode, _useTwoUnits);

            Dictionary<ProductExcelField, int> chosenMap = detected;
            if (openMapDialog)
            {
                Dictionary<ProductExcelField, int> edited = PromptColumnMap(sheet.Headers, detected);
                if (edited == null)
                    return false;
                chosenMap = SanitizeColumnMap(edited);
            }

            _sheetHeaders = sheet.Headers;
            _rawRows = sheet.Rows;
            _columnMap = chosenMap;
            RevalidateAndRender();
            _tabs.SelectedTab = _tabData;
            return true;
        }

        private void OpenColumnMapDialog()
        {
            if (_sheetHeaders == null || _sheetHeaders.Count == 0)
            {
                ShowWarning("Mời bạn chọn file Excel trước khi ghép cột.");
                return;
            }
            Dictionary<ProductExcelField, int> edited = PromptColumnMap(_sheetHeaders, _columnMap);
            if (edited == null)
                return;
            _columnMap = SanitizeColumnMap(edited);
            RevalidateAndRender();
        }

        private Dictionary<ProductExcelField, int> PromptColumnMap(
            IList<string> headers,
            Dictionary<ProductExcelField, int> initialMap)
        {
            if (ColumnMapOverrideForTest != null)
                return ColumnMapOverrideForTest(headers, new Dictionary<ProductExcelField, int>(initialMap));

            using (var dlg = new ProductExcelColumnMapDialog(headers, initialMap, _canViewPrice, _useProductCode, _useTwoUnits))
            {
                return dlg.ShowDialog(this) == DialogResult.OK ? dlg.ColumnMap : null;
            }
        }

        /// <summary>Loại bỏ mọi cột bị cấm theo quyền/cấu hình (Giá nhập/Giá vốn khi thiếu quyền xem giá, 2 ĐVT khi tắt).</summary>
        private Dictionary<ProductExcelField, int> SanitizeColumnMap(IDictionary<ProductExcelField, int> map)
        {
            var clean = new Dictionary<ProductExcelField, int>();
            List<ProductExcelFieldSpec> allowed = ProductQuickAddSchema.GetAllFields(_canViewPrice, _useProductCode, _useTwoUnits);
            for (int i = 0; i < allowed.Count; i++)
            {
                ProductExcelField f = allowed[i].Field;
                int idx;
                clean[f] = map != null && map.TryGetValue(f, out idx) ? idx : -1;
            }
            return clean;
        }

        // ------------------------------------------------------------------ Kiểm tra & hiển thị lưới

        private ProductSaveOptions BuildSaveOptions()
        {
            return new ProductSaveOptions
            {
                AllowDuplicateName = SystemConfig.ChoPhepTrungTenMatHang,
                CodeRequired = SystemConfig.SuDungMaHang,
                AutoUpdateBuyPrice = SystemConfig.TuDongCapNhatGiaNhapDinhLuong,
                AutoUpdateCostPrice = SystemConfig.TuDongCapNhatGiaVonDinhLuong
            };
        }

        private void RevalidateAndRender()
        {
            _lastValidation = ProductQuickAddService.ValidateRows(
                _rawRows,
                _columnMap,
                ReadCommonValues(),
                _snapshot,
                _canViewPrice,
                _useTwoUnits,
                BuildSaveOptions(),
                SystemConfig.TuDongSinhMaVach);

            List<ProductExcelFieldSpec> fieldsToShow = ResolveDisplayFields();
            BuildGridColumns(fieldsToShow);
            PopulateGridRows();
            ApplyGridRowStyles();
            UpdateActionStates();
        }

        private List<ProductExcelFieldSpec> ResolveDisplayFields()
        {
            List<ProductExcelFieldSpec> baseVisible = ProductQuickAddSchema.GetVisibleFields(
                _catalogVisibleHeaders, _canViewPrice, _useProductCode, _useTwoUnits);
            var added = new HashSet<ProductExcelField>();
            var list = new List<ProductExcelFieldSpec>();
            for (int i = 0; i < baseVisible.Count; i++)
            {
                if (added.Add(baseVisible[i].Field))
                    list.Add(baseVisible[i]);
            }

            List<ProductExcelFieldSpec> allAllowed = ProductQuickAddSchema.GetAllFields(_canViewPrice, _useProductCode, _useTwoUnits);
            for (int i = 0; i < allAllowed.Count; i++)
            {
                ProductExcelFieldSpec spec = allAllowed[i];
                int colIdx;
                if (_columnMap.TryGetValue(spec.Field, out colIdx) && colIdx >= 0 && added.Add(spec.Field))
                    list.Add(spec);
            }
            return list;
        }

        private void BuildGridColumns(List<ProductExcelFieldSpec> fields)
        {
            float s = Dpi;
            _gridFields = fields ?? new List<ProductExcelFieldSpec>();
            _grid.Columns.Clear();

            var colStatus = new DataGridViewTextBoxColumn
            {
                Name = "colStatus",
                HeaderText = "Trạng thái",
                ReadOnly = true,
                SortMode = DataGridViewColumnSortMode.NotSortable,
                Width = (int)(190 * s),
                MinimumWidth = (int)(120 * s)
            };
            _grid.Columns.Add(colStatus);

            for (int i = 0; i < _gridFields.Count; i++)
            {
                ProductExcelFieldSpec spec = _gridFields[i];
                int headerW = TextRenderer.MeasureText(spec.Header, _grid.ColumnHeadersDefaultCellStyle.Font).Width + (int)(26 * s);
                int baseW = spec.Field == ProductExcelField.Name ? (int)(160 * s) : (int)(95 * s);
                var col = new DataGridViewTextBoxColumn
                {
                    Name = "col_" + spec.Field,
                    HeaderText = spec.Header,
                    ReadOnly = true,
                    SortMode = DataGridViewColumnSortMode.NotSortable,
                    Width = Math.Max(baseW, headerW),
                    MinimumWidth = (int)(60 * s)
                };
                if (spec.Kind == ProductExcelDataKind.Decimal)
                    col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                else if (spec.Kind == ProductExcelDataKind.Bool)
                    col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                _grid.Columns.Add(col);
            }
        }

        private void PopulateGridRows()
        {
            _grid.Rows.Clear();
            if (_lastValidation == null || _lastValidation.Rows == null)
                return;

            for (int r = 0; r < _lastValidation.Rows.Count; r++)
            {
                ProductQuickAddParsedRow parsed = _lastValidation.Rows[r];
                var cells = new object[_gridFields.Count + 1];
                cells[0] = parsed.HasError ? parsed.ErrorSummary : "Hợp lệ";
                for (int c = 0; c < _gridFields.Count; c++)
                {
                    string val;
                    cells[c + 1] = parsed.DisplayValues.TryGetValue(_gridFields[c].Field, out val) ? val : "";
                }
                int rowIdx = _grid.Rows.Add(cells);
                DataGridViewRow gridRow = _grid.Rows[rowIdx];
                gridRow.Tag = parsed;
                if (parsed.HasError)
                {
                    for (int c = 0; c < gridRow.Cells.Count; c++)
                        gridRow.Cells[c].ToolTipText = parsed.ErrorSummary;
                }
            }
        }

        private void ApplyGridRowStyles()
        {
            ThemeTokens t = ThemeManager.Current;
            Color errBack = ErrorRowBackColor(t);
            Color errSelBack = ErrorRowSelectionBackColor(t);

            for (int r = 0; r < _grid.Rows.Count; r++)
            {
                DataGridViewRow gridRow = _grid.Rows[r];
                var parsed = gridRow.Tag as ProductQuickAddParsedRow;
                if (parsed != null && parsed.HasError)
                {
                    gridRow.DefaultCellStyle.BackColor = errBack;
                    gridRow.DefaultCellStyle.ForeColor = t.Text;
                    gridRow.DefaultCellStyle.SelectionBackColor = errSelBack;
                    gridRow.DefaultCellStyle.SelectionForeColor = t.OnPrimary;
                    gridRow.Cells["colStatus"].Style.ForeColor = t.Danger;
                }
                else
                {
                    gridRow.DefaultCellStyle.BackColor = Color.Empty;
                    gridRow.DefaultCellStyle.ForeColor = Color.Empty;
                    gridRow.DefaultCellStyle.SelectionBackColor = Color.Empty;
                    gridRow.DefaultCellStyle.SelectionForeColor = Color.Empty;
                    if (_grid.Columns.Contains("colStatus"))
                        gridRow.Cells["colStatus"].Style.ForeColor = t.Success;
                }
            }
            _grid.Invalidate();
        }

        private void UpdateActionStates()
        {
            int total = _lastValidation == null ? 0 : _lastValidation.Rows.Count;
            int errors = _lastValidation == null ? 0 : _lastValidation.ErrorRowCount;
            _btnMapColumns.Enabled = _sheetHeaders != null && _sheetHeaders.Count > 0;
            _btnDeleteError.Enabled = errors > 0;
            _btnAccept.Enabled = total > 0;

            _lblStatus.Text = total == 0
                ? "Chưa chọn file"
                : string.Format("{0} dòng · {1} lỗi", total, errors);

            if (total == 0)
            {
                _lblSummary.Text = "";
                return;
            }
            if (errors > 0)
            {
                _lblSummary.Text = "Lỗi đầu tiên: " + (_lastValidation.FirstErrorMessage ?? "");
            }
            else
            {
                int ng = _lastValidation.NewGroupNames.Count;
                int nu = _lastValidation.NewUnitNames.Count;
                _lblSummary.Text = ng == 0 && nu == 0
                    ? "Tất cả dòng hợp lệ. Bấm Chấp nhận để lưu."
                    : string.Format("Hợp lệ · Sẽ tạo mới khi Chấp nhận: {0} nhóm, {1} đơn vị tính.", ng, nu);
            }
        }

        // ------------------------------------------------------------------ Xóa dòng lỗi & Chấp nhận lưu

        private void DeleteErrorRows()
        {
            if (_lastValidation == null || !_lastValidation.HasErrors)
                return;

            var kept = new List<QuoteExcelCell[]>();
            for (int i = 0; i < _lastValidation.Rows.Count; i++)
            {
                if (!_lastValidation.Rows[i].HasError && i < _rawRows.Count)
                    kept.Add(_rawRows[i]);
            }
            _rawRows = kept;
            RevalidateAndRender();
        }

        private void AcceptAndSave()
        {
            LastWarningForTest = null;
            LastInfoForTest = null;

            if (!AppSession.Can(ProductText.FunctionName, RoleModes.Add))
            {
                ShowWarning(ProductQuickAddText.NoPermission);
                return;
            }
            if (_rawRows == null || _rawRows.Count == 0)
            {
                ShowWarning(ProductQuickAddText.NoData);
                return;
            }

            // Nạp lại dữ liệu mới nhất từ DB trước khi kiểm tra để phát hiện trùng vừa phát sinh.
            try
            {
                _snapshot = _repo.LoadSnapshot();
            }
            catch (DataAccessException ex)
            {
                ShowWarning("Không đọc được dữ liệu kiểm tra: " + UserError.Text(ex));
                return;
            }

            RevalidateAndRender();
            if (_lastValidation.HasErrors)
            {
                _tabs.SelectedTab = _tabData;
                FocusFirstErrorRow();
                ShowWarning(FormatWarningErrors(_lastValidation.AllErrors));
                return;
            }

            if (_lastValidation.NewGroupNames.Count > 0 || _lastValidation.NewUnitNames.Count > 0)
            {
                string confirmText = ProductQuickAddText.ConfirmCreateMissing(
                    _lastValidation.NewGroupNames, _lastValidation.NewUnitNames);
                if (!ConfirmCreateMissing(confirmText))
                    return;
            }

            ProductQuickAddSaveResult saveRes;
            try
            {
                saveRes = ProductQuickAddService.SaveValidatedBatch(
                    _databasePath,
                    _lastValidation,
                    _actorId,
                    BuildSaveOptions(),
                    SystemConfig.TuDongSinhMaVach,
                    SystemConfig.ChieuDaiMaVach,
                    FaultAfterProductIndexForTest);
            }
            catch (DataAccessException ex)
            {
                ShowWarning("Không lưu được dữ liệu: " + UserError.Text(ex));
                return;
            }
            catch (Exception ex)
            {
                ShowWarning("Không lưu được dữ liệu: " + UserError.Text(ex));
                return;
            }

            if (!saveRes.Ok)
            {
                ShowWarning(saveRes.ErrorMessage ?? "Không lưu được dữ liệu.");
                return;
            }

            SaveResult = saveRes;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void FocusFirstErrorRow()
        {
            for (int r = 0; r < _grid.Rows.Count; r++)
            {
                var parsed = _grid.Rows[r].Tag as ProductQuickAddParsedRow;
                if (parsed != null && parsed.HasError)
                {
                    _grid.ClearSelection();
                    _grid.Rows[r].Selected = true;
                    _grid.CurrentCell = _grid.Rows[r].Cells[0];
                    _grid.FirstDisplayedScrollingRowIndex = r;
                    return;
                }
            }
        }

        private bool ConfirmCreateMissing(string text)
        {
            if (ConfirmCreateMissingOverrideForTest != null)
                return ConfirmCreateMissingOverrideForTest(text);
            return Msg.Confirm(this, text);
        }

        internal static string FormatWarningErrors(IList<string> errors)
        {
            if (errors == null || errors.Count == 0)
                return "";
            int take = Math.Min(errors.Count, MaxWarningErrors);
            bool truncated = errors.Count > MaxWarningErrors;
            var lines = new string[truncated ? take + 1 : take];
            for (int i = 0; i < take; i++)
                lines[i] = errors[i];
            if (truncated)
                lines[take] = "... và " + (errors.Count - take) + " lỗi khác";
            return string.Join(Environment.NewLine, lines);
        }

        private void ShowWarning(string message)
        {
            LastWarningForTest = message;
            if (!SuppressPopup)
                Msg.Warning(this, message);
        }

        private void ShowInfo(string message)
        {
            LastInfoForTest = message;
            if (!SuppressPopup)
                Msg.Info(this, message);
        }
    }
}
