using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>Kết quả đọc và kiểm tra dữ liệu nhập Excel cho chi tiết đơn đặt hàng.</summary>
    public sealed class BookingExcelImportResult
    {
        public bool Ok { get; set; }
        public List<string> Errors { get; set; }
        public List<BookingLine> Lines { get; set; }
        public int SkippedEmptyOrZeroCount { get; set; }
        public int SkippedNegativeCount { get; set; }

        public BookingExcelImportResult()
        {
            Errors = new List<string>();
            Lines = new List<BookingLine>();
        }
    }

    /// <summary>
    /// Bộ chuyển đổi và nhập Excel cho đơn đặt hàng (docs/specs/nhap-excel.md §2).
    /// Dùng lại toàn bộ luật thuần từ <see cref="QuoteExcelImporter"/> (tự gán cột, kiểm ánh xạ, đọc số chặt,
    /// bỏ SL trống/0/âm, lỗi hủy cả đợt, không gộp, giá trống = 0, ghi chú trống) và tính thành tiền dòng bằng
    /// <see cref="BookingRules.CalcLineAmount"/>.
    /// </summary>
    public static class BookingExcelImporter
    {
        public static string ValidateMapping(QuoteExcelColumnMap map, bool useProductCode)
        {
            return QuoteExcelImporter.ValidateMapping(map, useProductCode);
        }

        public static QuoteExcelColumnMap AutoDetectColumns(IList<string> headers, bool useProductCode, bool useTwoUnits)
        {
            return QuoteExcelImporter.AutoDetectColumns(headers, useProductCode, useTwoUnits);
        }

        public static List<QuoteSaleItem> ToQuoteSaleItems(IList<BookingSaleItem> items)
        {
            var result = new List<QuoteSaleItem>();
            if (items == null)
                return result;
            for (int i = 0; i < items.Count; i++)
            {
                BookingSaleItem item = items[i];
                if (item == null)
                    continue;
                result.Add(new QuoteSaleItem
                {
                    Id = item.Id,
                    Code = item.Code ?? "",
                    Name = item.Name ?? "",
                    UnitId = item.UnitId,
                    UnitName = item.UnitName ?? "",
                    BigUnitId = item.BigUnitId,
                    BigUnitName = item.BigUnitName ?? "",
                    QuyDoi = item.QuyDoi,
                    SellPrice = item.SellPrice,
                    BigSellPrice = item.BigSellPrice
                });
            }
            return result;
        }

        public static BookingExcelImportResult Import(
            IList<string[]> rows,
            QuoteExcelColumnMap map,
            bool useProductCode,
            bool useTwoUnits,
            IList<BookingSaleItem> activeItems,
            IList<LookupItem> activeUnits)
        {
            QuoteExcelImportResult raw = QuoteExcelImporter.Import(
                rows, map, useProductCode, useTwoUnits, ToQuoteSaleItems(activeItems), activeUnits);
            return FromQuoteResult(raw);
        }

        public static BookingExcelImportResult Import(
            IList<QuoteExcelCell[]> rows,
            QuoteExcelColumnMap map,
            bool useProductCode,
            bool useTwoUnits,
            IList<BookingSaleItem> activeItems,
            IList<LookupItem> activeUnits)
        {
            QuoteExcelImportResult raw = QuoteExcelImporter.Import(
                rows, map, useProductCode, useTwoUnits, ToQuoteSaleItems(activeItems), activeUnits);
            return FromQuoteResult(raw);
        }

        /// <summary>
        /// Chuyển kết quả từ <see cref="QuoteExcelImporter"/> sang danh sách <see cref="BookingLine"/>
        /// đủ trường để lưu xuống TDATHANGCHITIET, thành tiền tính qua <see cref="BookingRules.CalcLineAmount"/>,
        /// ghi chú để trống giống <see cref="BookingItemRules"/>.
        /// </summary>
        public static BookingExcelImportResult FromQuoteResult(QuoteExcelImportResult quoteResult)
        {
            var result = new BookingExcelImportResult();
            if (quoteResult == null)
                return result;

            result.Ok = quoteResult.Ok;
            result.SkippedEmptyOrZeroCount = quoteResult.SkippedEmptyOrZeroCount;
            result.SkippedNegativeCount = quoteResult.SkippedNegativeCount;
            if (quoteResult.Errors != null)
                result.Errors.AddRange(quoteResult.Errors);

            if (!quoteResult.Ok || quoteResult.Lines == null)
                return result;

            for (int i = 0; i < quoteResult.Lines.Count; i++)
            {
                QuoteLine q = quoteResult.Lines[i];
                if (q == null)
                    continue;
                result.Lines.Add(new BookingLine
                {
                    ProductId = q.ProductId,
                    ProductName = q.ProductName ?? "",
                    UnitId = q.UnitId,
                    UnitName = q.UnitName ?? "",
                    Quantity = q.Quantity,
                    Price = q.Price,
                    DiscountPct = q.DiscountPct,
                    Amount = BookingRules.CalcLineAmount(q.Quantity, q.Price, q.DiscountPct),
                    Note = null
                });
            }
            return result;
        }
    }
}
