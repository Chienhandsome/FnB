using System;
using System.Collections.Generic;
using System.Globalization;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// 4 chỉ số tổng trên màn Danh sách HĐĐT (docs/specs/hddt-appfood-kzpos/index.md §2.6):
    /// Số bill có HĐĐT, Tiền hàng trước thuế, Tổng tiền có thuế, Tổng thuế.
    /// </summary>
    public sealed class EInvoiceListSummary
    {
        public int IssuedBillCount { get; set; }
        public decimal Subtotal { get; set; }
        public decimal Total { get; set; }
        public decimal TaxAmount { get; set; }
    }

    /// <summary>
    /// Tính 4 chỉ số tổng của Danh sách HĐĐT trên các dòng đang lọc (thuần C#, không phụ thuộc WinForms).
    /// Chỉ cộng các dòng có Record != null và Status == Succeeded; không cộng Replaced, Lỗi, Chờ, Đã bỏ, Chưa xuất.
    /// Số tiền lấy thẳng từ Record.Subtotal / Record.TaxAmount / Record.Total đã lưu ở HDDT_HOADON, cộng bằng decimal,
    /// không tính lại từ bill.
    /// </summary>
    public static class EInvoiceListSummaryCalculator
    {
        private static readonly CultureInfo ViCulture = CultureInfo.GetCultureInfo("vi-VN");

        public static EInvoiceListSummary Calculate(IEnumerable<EInvoiceListRow> rows)
        {
            var result = new EInvoiceListSummary();
            if (rows == null)
                return result;

            var distinctBillIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int countWithoutBillId = 0;
            decimal subtotal = 0m;
            decimal taxAmount = 0m;
            decimal total = 0m;

            foreach (EInvoiceListRow row in rows)
            {
                if (row == null || row.Record == null || row.Status != EInvoiceStatus.Succeeded)
                    continue;

                EInvoiceRecord rec = row.Record;
                string billId = row.Bill != null && !string.IsNullOrEmpty(row.Bill.Id)
                    ? row.Bill.Id
                    : rec.BillId;

                if (!string.IsNullOrEmpty(billId))
                    distinctBillIds.Add(billId);
                else
                    countWithoutBillId++;

                subtotal += rec.Subtotal;
                taxAmount += rec.TaxAmount;
                total += rec.Total;
            }

            result.IssuedBillCount = distinctBillIds.Count + countWithoutBillId;
            result.Subtotal = subtotal;
            result.TaxAmount = taxAmount;
            result.Total = total;
            return result;
        }

        /// <summary>Định dạng số đếm với dấu chấm ngăn nghìn (vi-VN).</summary>
        public static string FormatCount(int count)
        {
            return count.ToString("#,##0", ViCulture);
        }

        /// <summary>
        /// Định dạng số tiền theo vi-VN (dấu chấm ngăn nghìn, dấu phẩy thập phân).
        /// Số nguyên hiện gọn không có phần thập phân; số lẻ lưu ở NUMERIC(18,4) giữ tối đa 4 chữ số thập phân.
        /// </summary>
        public static string FormatMoney(decimal value)
        {
            return value.ToString("#,##0.####", ViCulture);
        }
    }
}
