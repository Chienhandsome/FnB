using System;
using System.Collections.Generic;
using System.Globalization;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services.MilkTea
{
    /// <summary>
    /// Nghiệp vụ báo cáo "Topping đã bán" (Kivaro Trà Sữa đợt 4):
    /// - Kiểm quyền xem chung với báo cáo mặt hàng bán (<see cref="ItemSalesConstants"/>).
    /// - Gộp số phần = SUM(SLXUAT - SLNHAP) dòng con, số ly = SUM(SLXUAT - SLNHAP) dòng cha
    ///   (mỗi topping chỉ cộng 1 lần cho mỗi dòng cha, trừ dòng trả ly âm).
    /// </summary>
    public sealed class ToppingSalesService
    {
        private static readonly CompareInfo ViCompare = AppCulture.Vi.CompareInfo;
        private readonly ToppingSalesRepository _repo;

        public ToppingSalesService(string databasePath)
        {
            _repo = new ToppingSalesRepository(databasePath);
        }

        public static bool CanView(UserSession session, FunctionPermissions perms = null)
        {
            if (session == null)
                return false;
            if (session.IsAdmin)
                return true;
            FunctionPermissions effective = perms ?? session.Permissions;
            if (effective == null)
                return false;
            if (effective.IsAdmin)
                return true;
            return (effective.ModeById(ItemSalesConstants.FunctionId) & RoleModes.View) == RoleModes.View
                || (effective.ModeByName(ItemSalesConstants.FunctionName) & RoleModes.View) == RoleModes.View;
        }

        public DateTime GetServerDate()
        {
            return _repo.GetServerDate();
        }

        public List<StoreRecord> LoadAllowedStores(string userId, bool isAdmin)
        {
            return _repo.LoadAllowedStores(userId, isAdmin);
        }

        public List<ToppingSalesRow> LoadReport(BillReportScope scope)
        {
            List<ToppingSalesRawRow> raw = _repo.LoadRawToppingLines(scope);
            return Aggregate(raw);
        }

        /// <summary>
        /// Tổng hợp danh sách dòng thô thành bảng kết quả "Topping đã bán".
        /// Mỗi topping chỉ tính 1 lần số ly cho mỗi dòng cha (theo ParentLineId), kể cả khi dòng cha có nhiều dòng con trùng topping.
        /// </summary>
        public static List<ToppingSalesRow> Aggregate(IList<ToppingSalesRawRow> rawRows)
        {
            if (rawRows == null || rawRows.Count == 0)
                return new List<ToppingSalesRow>();

            var buckets = new Dictionary<string, Bucket>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < rawRows.Count; i++)
            {
                ToppingSalesRawRow r = rawRows[i];
                if (r == null)
                    continue;
                string key = !string.IsNullOrWhiteSpace(r.ToppingId)
                    ? r.ToppingId.Trim()
                    : ("name:" + (r.ToppingName ?? "").Trim());
                if (key.Length == 0)
                    continue;

                Bucket b;
                if (!buckets.TryGetValue(key, out b))
                {
                    b = new Bucket
                    {
                        ToppingId = r.ToppingId ?? "",
                        ToppingName = string.IsNullOrWhiteSpace(r.ToppingName) ? "(Không tên)" : r.ToppingName.Trim()
                    };
                    buckets[key] = b;
                }
                else if (string.IsNullOrWhiteSpace(b.ToppingName) && !string.IsNullOrWhiteSpace(r.ToppingName))
                {
                    b.ToppingName = r.ToppingName.Trim();
                }

                b.PortionCount += r.ChildNetQty;
                string parentKey = r.ParentLineId ?? "";
                if (parentKey.Length == 0 || b.SeenParentLineIds.Add(parentKey))
                    b.CupCount += r.ParentNetQty;
            }

            var result = new List<ToppingSalesRow>(buckets.Count);
            foreach (Bucket b in buckets.Values)
            {
                if (b.PortionCount == 0m && b.CupCount == 0m)
                    continue;
                result.Add(new ToppingSalesRow
                {
                    ToppingId = b.ToppingId,
                    ToppingName = b.ToppingName,
                    PortionCount = b.PortionCount,
                    CupCount = b.CupCount
                });
            }

            result.Sort(delegate (ToppingSalesRow a, ToppingSalesRow b)
            {
                int cmp = b.PortionCount.CompareTo(a.PortionCount);
                if (cmp != 0)
                    return cmp;
                cmp = b.CupCount.CompareTo(a.CupCount);
                if (cmp != 0)
                    return cmp;
                return ViCompare.Compare(a.ToppingName ?? "", b.ToppingName ?? "", CompareOptions.IgnoreCase);
            });
            return result;
        }

        public static ToppingSalesSummary Summarize(IList<ToppingSalesRow> rows)
        {
            var summary = new ToppingSalesSummary();
            if (rows == null)
                return summary;
            summary.ToppingKindCount = rows.Count;
            for (int i = 0; i < rows.Count; i++)
            {
                ToppingSalesRow r = rows[i];
                if (r == null)
                    continue;
                summary.TotalPortions += r.PortionCount;
                summary.TotalCups += r.CupCount;
            }
            return summary;
        }

        private sealed class Bucket
        {
            public string ToppingId;
            public string ToppingName;
            public decimal PortionCount;
            public decimal CupCount;
            public readonly HashSet<string> SeenParentLineIds = new HashSet<string>(StringComparer.Ordinal);
        }
    }
}
