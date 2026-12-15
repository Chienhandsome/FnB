using System;
using System.Collections.Generic;
using System.Globalization;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Tính tổng 4 ô và bảng theo nền tảng cho tab Báo cáo AppFood (docs/specs/hddt-appfood-kzpos §3.4, AC9).
    /// Nguồn dữ liệu: _APPFOOD.FDB (AF_DONHANG, AF_DONCHITIET), dùng decimal cho tiền và số lượng, không đọc TDONHANG.
    /// - Đơn hủy = TRANGTHAI là Từ chối (6) hoặc Hủy (7).
    /// - Món hủy = tổng SOLUONG (AF_DONCHITIET) của các đơn hủy.
    /// - Tổng tiền hãng thu = tổng TONGTHU (AF_DONHANG) của các đơn KHÔNG hủy (không cộng đơn Từ chối/Hủy).
    /// </summary>
    public static class AppFoodReportCalculator
    {
        private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

        public static bool IsCancelledStatus(AppFoodStatus status)
        {
            return status == AppFoodStatus.Rejected || status == AppFoodStatus.Cancelled;
        }

        public static AppFoodReportSummary Calculate(IEnumerable<AppFoodReportOrderRow> rows)
        {
            var summary = new AppFoodReportSummary();
            if (rows == null)
                return summary;

            var byPlatform = new Dictionary<AppFoodPlatform, AppFoodPlatformReportRow>();
            foreach (AppFoodReportOrderRow r in rows)
            {
                if (r == null)
                    continue;

                bool cancelled = IsCancelledStatus(r.Status);
                summary.TotalOrders++;
                summary.TotalItems += r.ItemQuantity;
                if (cancelled)
                {
                    summary.CancelledOrders++;
                    summary.CancelledItems += r.ItemQuantity;
                }
                else
                {
                    summary.TotalCollected += r.CollectedTotal;
                }

                AppFoodPlatformReportRow pRow;
                if (!byPlatform.TryGetValue(r.Platform, out pRow))
                {
                    pRow = new AppFoodPlatformReportRow { Platform = r.Platform };
                    byPlatform[r.Platform] = pRow;
                }
                pRow.TotalOrders++;
                pRow.TotalItems += r.ItemQuantity;
                if (cancelled)
                {
                    pRow.CancelledOrders++;
                    pRow.CancelledItems += r.ItemQuantity;
                }
                else
                {
                    pRow.CollectedTotal += r.CollectedTotal;
                }
            }

            foreach (AppFoodPlatform p in Enum.GetValues(typeof(AppFoodPlatform)))
            {
                AppFoodPlatformReportRow pRow;
                if (!byPlatform.TryGetValue(p, out pRow))
                    continue;
                pRow.CancelRatePercent = pRow.TotalOrders > 0
                    ? Math.Round(pRow.CancelledOrders * 100m / pRow.TotalOrders, 2, MidpointRounding.AwayFromZero)
                    : 0m;
                summary.Platforms.Add(pRow);
            }

            return summary;
        }

        public static string FormatCount(int value)
        {
            return value.ToString("#,##0", Vi);
        }

        public static string FormatQty(decimal value)
        {
            return value.ToString("#,##0.###", Vi);
        }

        public static string FormatMoney(decimal value)
        {
            return value.ToString("#,##0.##", Vi);
        }

        public static string FormatPercent(decimal value)
        {
            return value.ToString("0.##", Vi) + "%";
        }

        public static string FormatCancelledCard(int cancelledOrders, decimal cancelledItems)
        {
            return FormatCount(cancelledOrders) + " đơn / " + FormatQty(cancelledItems) + " món";
        }
    }
}
