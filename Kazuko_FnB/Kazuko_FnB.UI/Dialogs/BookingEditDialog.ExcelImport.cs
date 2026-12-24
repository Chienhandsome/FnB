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
    /// Phần nút "Nhập từ excel" của <see cref="BookingEditDialog"/> (docs/specs/nhap-excel.md §2).
    /// Dùng lại <see cref="QuoteExcelImportDialog"/> và <see cref="BookingExcelImporter"/>;
    /// chỉ đổ dòng vào lưới và tính lại tổng bằng <see cref="BookingRules"/>, không ghi CSDL cho tới khi Lưu.
    /// </summary>
    internal sealed partial class BookingEditDialog
    {
        internal FlatButton ImportExcelButtonForTest { get { return _btnImportExcel; } }
        internal List<BookingLine> LinesForTest { get { return _lines; } }
        internal string LastInfoForTest { get; private set; }
        internal Func<IList<QuoteSaleItem>, IList<LookupItem>, bool, bool, QuoteExcelImportResult> ExcelImportOverrideForTest { get; set; }

        internal void ImportExcel()
        {
            LastInfoForTest = null;
            if (_readOnly)
                return;
            _detailGrid.EndEdit();

            List<LookupItem> units;
            try
            {
                units = _formRepo.LoadAll("DDONVITINH");
            }
            catch (DataAccessException ex)
            {
                ShowWarning("Không đọc được danh sách đơn vị tính: " + UserError.Text(ex));
                return;
            }

            List<QuoteSaleItem> items = BookingExcelImporter.ToQuoteSaleItems(_saleItems);
            bool useProductCode = SystemConfig.SuDungMaHang;
            QuoteExcelImportResult rawResult;
            if (ExcelImportOverrideForTest != null)
            {
                rawResult = ExcelImportOverrideForTest(items, units, useProductCode, _useTwoUnits);
            }
            else
            {
                using (var dlg = new QuoteExcelImportDialog(items, units, useProductCode, _useTwoUnits, "Chọn tệp Excel đặt hàng"))
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK)
                        return;
                    rawResult = dlg.Result;
                }
            }
            ApplyExcelImportResult(rawResult);
        }

        internal void ApplyExcelImportResult(QuoteExcelImportResult importResult)
        {
            if (_readOnly || importResult == null || !importResult.Ok)
                return;
            ApplyExcelImportResult(BookingExcelImporter.FromQuoteResult(importResult));
        }

        internal void ApplyExcelImportResult(BookingExcelImportResult importResult)
        {
            LastInfoForTest = null;
            if (_readOnly || importResult == null || !importResult.Ok)
                return;
            if (importResult.Lines != null && importResult.Lines.Count > 0)
            {
                _lines.AddRange(importResult.Lines);
                RebuildDetailGrid();
                RecalcTotals();
                OnDirtyChanged();
            }
            if (importResult.SkippedNegativeCount > 0)
                ShowInfo(QuoteText.SkippedNegativeNotice(importResult.SkippedNegativeCount));
        }

        private void ShowInfo(string message)
        {
            LastInfoForTest = message;
            if (!SuppressPopup)
                Msg.Info(this, message);
        }
    }
}
