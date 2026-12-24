using System;
using System.Diagnostics;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Gom số liệu 5 ô thống kê màn Truy cập nhanh (docs/specs/o-thong-ke-trang-chu/nghiep-vu.md).
    /// Mỗi ô đọc riêng; ô nào lỗi thì để null và ghi Trace, các ô khác vẫn có số. Chỉ đọc.
    /// </summary>
    public sealed class HomeStatsService
    {
        private readonly UserSession _session;

        public HomeStatsService(UserSession session)
        {
            _session = session;
        }

        /// <summary>Đọc số liệu; không có phiên hoặc đường dẫn CSDL thì trả toàn null.</summary>
        public HomeStats Load()
        {
            var stats = new HomeStats();
            if (_session == null || string.IsNullOrEmpty(_session.DatabasePath))
                return stats;

            var repo = new HomeStatsRepository(_session.DatabasePath);
            string storeId = _session.CurrentStore == null ? null : _session.CurrentStore.Id;
            stats.NoStore = string.IsNullOrEmpty(storeId);

            if (!string.IsNullOrEmpty(storeId))
            {
                Try("doanh thu, số đơn", delegate
                {
                    DateTime today = repo.GetServerDate();
                    var scope = new BillReportScope
                    {
                        FromDate = today,
                        ToDate = today,
                        StoreId = storeId,
                        UserId = _session.UserId,
                        IsAdmin = _session.IsAdmin
                    };
                    decimal revenue;
                    int orders;
                    repo.LoadSales(scope, out revenue, out orders);
                    stats.Revenue = revenue;
                    stats.OrderCount = orders;
                });

                if (FeatureGate.Has(FeaturePart.Kho))
                    Try("tồn kho sắp hết", delegate { stats.LowStockCount = repo.CountLowStock(storeId); });
            }

            Try("bàn đang phục vụ", delegate
            {
                int serving, total;
                repo.LoadTableCounts(out serving, out total);
                stats.ServingTables = serving;
                stats.TotalTables = total;
            });

            if (FeatureGate.Has(FeaturePart.CongNo))
            {
                Try("công nợ phải thu", delegate
                {
                    stats.CustomerDebt = SumPositiveDebt(new DebtRepository(_session.DatabasePath).LoadCustomerDebts());
                });
            }

            return stats;
        }

        /// <summary>Σ nợ của các khách có số nợ &gt; 0 (khách trả dư không trừ vào).</summary>
        public static decimal SumPositiveDebt(System.Collections.Generic.IEnumerable<DebtPartnerRow> rows)
        {
            decimal sum = 0m;
            if (rows == null)
                return sum;
            foreach (DebtPartnerRow r in rows)
            {
                if (r != null && r.RemainingDebt > 0m)
                    sum += r.RemainingDebt;
            }
            return sum;
        }

        private static void Try(string what, Action work)
        {
            try
            {
                work();
            }
            catch (Exception ex)
            {
                Trace.WriteLine("[HomeStats] Lỗi đọc " + what + ": " + ex);
            }
        }
    }
}
