using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Phần nút "Nhập từ excel" của <see cref="StockTakeEditDialog"/> (docs/specs/nhap-excel-kiem-ke.md):
    /// kiểm kho, mở <see cref="StockTakeExcelImportDialog"/> lấy tồn đúng như <c>AddProduct</c> (truyền excludeOrderId),
    /// đổ từng dòng mới vào lưới (không gộp) và không ghi CSDL cho tới khi bấm Lưu.
    /// </summary>
    internal sealed partial class StockTakeEditDialog
    {
        internal FlatButton ImportExcelButtonForTest { get { return _btnImportExcel; } }
        internal Func<StockTakeExcelImportDialog, DialogResult> ExcelImportDialogOpenerForTest { get; set; }

        internal void ImportExcel()
        {
            if (_readOnly)
                return;
            _detailGrid.EndEdit();

            string warehouseId = _warehouse.SelectedId;
            if (string.IsNullOrEmpty(warehouseId))
            {
                ShowWarning(StockTakeConstants.WarehouseRequired);
                _warehouse.Focus();
                return;
            }

            List<LookupItem> units;
            try
            {
                units = new FormRepository(_session.DatabasePath).LoadAll("DDONVITINH");
            }
            catch (DataAccessException ex)
            {
                ShowWarning("Không đọc được danh sách đơn vị tính: " + UserError.Text(ex));
                return;
            }

            bool useProductCode = SystemConfig.SuDungMaHang;
            bool useTwoUnits = SystemConfig.SuDung2DonViTinh;
            string excludeOrderId = _isNew ? "" : (_row == null ? "" : (_row.Id ?? ""));
            Func<string, decimal> getStockBalance = delegate (string productId)
            {
                return _service.GetStockBalance(productId, warehouseId, excludeOrderId);
            };

            StockTakeExcelImportResult importResult;
            using (var dlg = new StockTakeExcelImportDialog(_products, units, useProductCode, useTwoUnits, getStockBalance))
            {
                dlg.SuppressPopup = SuppressPopup;
                DialogResult dr = ExcelImportDialogOpenerForTest != null
                    ? ExcelImportDialogOpenerForTest(dlg)
                    : dlg.ShowDialog(this);
                if (dr != DialogResult.OK)
                    return;
                importResult = dlg.Result;
            }

            ApplyExcelImportResult(importResult);
        }

        internal void ApplyExcelImportResult(StockTakeExcelImportResult importResult)
        {
            if (_readOnly || importResult == null || !importResult.Ok)
                return;
            if (importResult.Lines == null || importResult.Lines.Count == 0)
                return;

            _lines.AddRange(importResult.Lines);
            RebuildDetailGrid();
            UpdateWarehouseLock();
            OnDirtyChanged();
        }
    }
}
