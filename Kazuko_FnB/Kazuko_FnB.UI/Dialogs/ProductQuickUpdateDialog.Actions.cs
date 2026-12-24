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
    /// <summary>Thao tác nạp Excel, kiểm tra, xóa dữ liệu / dòng lỗi và lưu Cập nhật nhanh mặt hàng.</summary>
    internal sealed partial class ProductQuickUpdateDialog
    {
        internal List<ProductQuickUpdateField> AvailableCommonFieldsForTest()
        {
            return new List<ProductQuickUpdateField>(_commonEditors.Keys);
        }

        internal bool AnyCommonFieldCheckedForTest()
        {
            foreach (CommonPropEditor ed in _commonEditors.Values)
                if (ed.Check.Checked)
                    return true;
            return false;
        }

        internal bool LoadExcelForTest(string filePath, IDictionary<ProductQuickUpdateField, int> explicitMap)
        {
            QuoteExcelSheetData sheet = QuoteExcelReader.ReadFirstSheet(filePath);
            if (sheet.Headers.Count == 0)
                return false;
            IDictionary<ProductQuickUpdateField, int> map = explicitMap
                ?? ProductQuickUpdateSchema.AutoDetectColumns(sheet.Headers, _canViewBuyPrice);
            ApplySheetAndMap(sheet, map);
            return true;
        }

        internal bool SetCommonPropertyForTest(ProductQuickUpdateField field, bool isChecked, object value)
        {
            CommonPropEditor ed;
            if (!_commonEditors.TryGetValue(field, out ed))
                return false;
            ed.Check.Checked = isChecked;
            if (isChecked)
            {
                var combo = ed.Input as LookupCombo;
                if (combo != null)
                    combo.SelectId(Convert.ToString(value));
                else if (ed.Input is NumberBox)
                    ((NumberBox)ed.Input).Value = Convert.ToDecimal(value);
                else if (ed.Input is ThemedCheckBox)
                    ((ThemedCheckBox)ed.Input).Checked = value is bool && (bool)value;
                else if (ed.Input is TextBox)
                    ((TextBox)ed.Input).Text = Convert.ToString(value) ?? "";
            }
            RevalidateAndRender();
            return true;
        }

        private void OnChooseExcelClick()
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Title = "Chọn file Excel cập nhật nhanh mặt hàng";
                ofd.Filter = "Tệp Excel (*.xls;*.xlsx)|*.xls;*.xlsx";
                ofd.Multiselect = false;
                if (ofd.ShowDialog(this) != DialogResult.OK)
                    return;

                QuoteExcelSheetData sheet;
                try
                {
                    sheet = QuoteExcelReader.ReadFirstSheet(ofd.FileName);
                }
                catch (Exception ex)
                {
                    ShowError("Không đọc được file Excel: " + UserError.Text(ex));
                    return;
                }
                if (sheet.Headers.Count == 0)
                {
                    ShowWarning("File Excel không có dữ liệu hoặc thiếu dòng tiêu đề.");
                    return;
                }

                using (var mapDlg = new ProductQuickUpdateColumnMapDialog(sheet.Headers, _canViewBuyPrice))
                {
                    mapDlg.SuppressPopup = SuppressPopup;
                    if (mapDlg.ShowDialog(this) != DialogResult.OK)
                        return;
                    ApplySheetAndMap(sheet, mapDlg.ColumnMap);
                }
            }
        }

        private void ApplySheetAndMap(QuoteExcelSheetData sheet, IDictionary<ProductQuickUpdateField, int> columnMap)
        {
            _context = _service.LoadContext();
            _mappedFields = new List<ProductQuickUpdateField>();
            List<ProductQuickUpdateFieldSpec> selectable = ProductQuickUpdateSchema.GetSelectableFields(_canViewBuyPrice);
            for (int i = 0; i < selectable.Count; i++)
            {
                int colIdx;
                if (columnMap != null && columnMap.TryGetValue(selectable[i].Field, out colIdx) && colIdx >= 0)
                    _mappedFields.Add(selectable[i].Field);
            }

            _rows = ProductQuickUpdateService.BuildRowsFromSheet(sheet.Rows, columnMap, _canViewBuyPrice);
            RebuildGridColumns();
            RevalidateAndRender();
        }

        private void OnClearDataClick()
        {
            _rows.Clear();
            _mappedFields.Clear();
            RebuildGridColumns();
            RevalidateAndRender();
        }

        private void OnRemoveErrorsClick()
        {
            if (_rows.Count == 0)
                return;
            var kept = new List<ProductQuickUpdateRow>(_rows.Count);
            for (int i = 0; i < _rows.Count; i++)
            {
                if (!_rows[i].HasError)
                    kept.Add(_rows[i]);
            }
            _rows = kept;
            RevalidateAndRender();
        }

        private void RebuildGridColumns()
        {
            float s = Dpi;
            _grid.Columns.Clear();
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colKeyName",
                HeaderText = "Tên mặt hàng",
                Width = (int)(190 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            });

            for (int i = 0; i < _mappedFields.Count; i++)
            {
                ProductQuickUpdateFieldSpec spec = ProductQuickUpdateSchema.GetSpec(_mappedFields[i]);
                if (spec == null)
                    continue;
                var col = new DataGridViewTextBoxColumn
                {
                    Name = "col_" + spec.Field,
                    HeaderText = spec.DisplayName,
                    Width = (int)(115 * s),
                    SortMode = DataGridViewColumnSortMode.NotSortable
                };
                if (spec.Kind == ProductQuickUpdateFieldKind.Money || spec.Kind == ProductQuickUpdateFieldKind.Quantity)
                    col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                _grid.Columns.Add(col);
            }

            var errCol = new DataGridViewTextBoxColumn
            {
                Name = "colError",
                HeaderText = "Trạng thái / Lỗi",
                Width = (int)(220 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
            };
            _grid.Columns.Add(errCol);
        }

        private ProductQuickUpdateCommonValues CollectCommonValues()
        {
            var common = new ProductQuickUpdateCommonValues();
            foreach (KeyValuePair<ProductQuickUpdateField, CommonPropEditor> kv in _commonEditors)
            {
                CommonPropEditor ed = kv.Value;
                if (!ed.Check.Checked)
                    continue;
                var combo = ed.Input as LookupCombo;
                if (combo != null)
                    common.Set(kv.Key, combo.SelectedId);
                else if (ed.Input is NumberBox)
                    common.Set(kv.Key, ((NumberBox)ed.Input).Value);
                else if (ed.Input is ThemedCheckBox)
                    common.Set(kv.Key, ((ThemedCheckBox)ed.Input).Checked);
                else if (ed.Input is TextBox)
                    common.Set(kv.Key, ((TextBox)ed.Input).Text);
            }
            return common;
        }

        private void RevalidateAndRender()
        {
            ProductQuickUpdateCommonValues common = CollectCommonValues();
            _validation = ProductQuickUpdateService.Validate(
                _rows, _mappedFields, common, _context, _canViewBuyPrice, _useTwoUnits,
                SystemConfig.TuDongCapNhatGiaNhapDinhLuong,
                SystemConfig.TuDongCapNhatGiaVonDinhLuong);

            _grid.Rows.Clear();
            for (int i = 0; i < _rows.Count; i++)
            {
                ProductQuickUpdateRow r = _rows[i];
                var vals = new object[_mappedFields.Count + 2];
                vals[0] = r.RawName ?? "";
                for (int f = 0; f < _mappedFields.Count; f++)
                {
                    QuoteExcelCell c;
                    vals[f + 1] = r.Cells.TryGetValue(_mappedFields[f], out c) && c != null ? (c.Text ?? "") : "";
                }
                vals[_mappedFields.Count + 1] = r.HasError
                    ? r.ErrorText
                    : (r.ResolvedChanges.Count > 0 ? "Hợp lệ (" + r.ResolvedChanges.Count + " trường)" : "Giữ nguyên (không đổi)");
                int idx = _grid.Rows.Add(vals);
                _grid.Rows[idx].Tag = r;
            }
            ReapplyRowErrorColors();

            _btnClearData.Enabled = _rows.Count > 0;
            _btnRemoveErrors.Enabled = _validation.HasErrors;
            _btnAccept.Enabled = _rows.Count > 0 && !_validation.HasErrors && _validation.EffectiveUpdateRowCount > 0;
            _lblSummary.Text = "Tổng: " + _rows.Count + " dòng · Lỗi: " + _validation.ErrorRowCount
                + " · Sẽ cập nhật: " + _validation.EffectiveUpdateRowCount + " mặt hàng";
        }

        private void ReapplyRowErrorColors()
        {
            ThemeTokens t = ThemeManager.Current;
            Color errBack = Draw.Mix(t.Surface, t.Danger, 0.14f);
            for (int i = 0; i < _grid.Rows.Count; i++)
            {
                var r = _grid.Rows[i].Tag as ProductQuickUpdateRow;
                if (r != null && r.HasError)
                {
                    _grid.Rows[i].DefaultCellStyle.BackColor = errBack;
                    _grid.Rows[i].DefaultCellStyle.ForeColor = t.Danger;
                }
                else
                {
                    _grid.Rows[i].DefaultCellStyle.BackColor = t.Surface;
                    _grid.Rows[i].DefaultCellStyle.ForeColor = t.Text;
                }
            }
        }

        private void OnAcceptClick()
        {
            RevalidateAndRender();
            if (_rows.Count == 0 || _validation.HasErrors || _validation.EffectiveUpdateRowCount == 0)
            {
                ShowWarning(_validation.HasErrors
                    ? "Còn " + _validation.ErrorRowCount + " dòng lỗi. Vui lòng xóa dòng lỗi trước khi cập nhật."
                    : "Không có mặt hàng hoặc trường nào thay đổi để cập nhật.");
                return;
            }

            string confirmMsg = "Bạn có chắc chắn muốn cập nhật " + _validation.EffectiveUpdateRowCount
                + " mặt hàng với các trường: " + string.Join(", ", _validation.EffectiveFieldNames.ToArray()) + "?";
            LastMessageForTest = confirmMsg;
            bool ok = ConfirmSaveOverrideForTest != null
                ? ConfirmSaveOverrideForTest(confirmMsg)
                : Msg.Confirm(this, confirmMsg);
            if (!ok)
                return;

            try
            {
                ProductQuickUpdateSaveResult result = _service.Save(_validation, _session, FaultAfterRowIndexForTest);
                SaveResult = result;
                if (!result.Ok)
                {
                    ShowWarning(result.ErrorMessage);
                    return;
                }
                LastMessageForTest = "Đã cập nhật " + result.UpdatedCount + " mặt hàng.";
                if (!SuppressPopup)
                    Msg.Info(this, LastMessageForTest);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                SaveResult = ProductQuickUpdateSaveResult.Fail(UserError.Text(ex));
                ShowError("Không cập nhật được mặt hàng: " + UserError.Text(ex));
            }
        }

        private void ShowWarning(string message)
        {
            LastMessageForTest = message;
            if (!SuppressPopup)
                Msg.Warning(this, message);
        }

        private void ShowError(string message)
        {
            LastMessageForTest = message;
            if (!SuppressPopup)
                Msg.Error(this, message);
        }
    }
}
