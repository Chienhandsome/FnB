using System;
using System.Collections.Generic;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Bộ dựng hàm tra thuế suất riêng theo nhóm mặt hàng cho bill bán hàng và hóa đơn điện tử
    /// (docs/specs/tram-che-bien/nghiep-vu.md §5, hddt-nhieu-thue-suat.md §7).
    /// - Bill bán hàng: lỗi đọc file phụ trả delegate null mọi dòng (tính theo công thức cũ, đúng mặc định đã duyệt).
    /// - Dòng thiếu ProductGroupId nhưng có ProductId: tra một lô qua <see cref="ProductGroupRepository"/>.
    /// - HĐĐT: lỗi đọc file phụ ném <see cref="EInvoiceException"/> để chặn xuất, không đoán thuế suất.
    /// </summary>
    public static class GroupTaxRateResolver
    {
        private static readonly Func<ServiceOrderLine, decimal?> NullLineResolver = delegate { return null; };

        /// <summary>Dựng hàm tra thuế suất dòng cho bill ngoài transaction (mở kết nối đọc nếu cần tra nhóm theo ProductId).</summary>
        public static Func<ServiceOrderLine, decimal?> CreateForBill(
            string databasePath,
            IEnumerable<ServiceOrderLine> lines)
        {
            return CreateForBillCore(null, null, databasePath, lines);
        }

        /// <summary>Dựng hàm tra thuế suất dòng trong kết nối/transaction đang mở.</summary>
        public static Func<ServiceOrderLine, decimal?> CreateForBillIn(
            FbConnection conn,
            FbTransaction tx,
            string databasePath,
            IEnumerable<ServiceOrderLine> lines)
        {
            return CreateForBillCore(conn, tx, databasePath, lines);
        }

        /// <summary>
        /// Nạp thuế suất nhóm đã kế thừa nhóm cha vào từng dòng của <paramref name="bill"/> trước khi dựng HĐĐT.
        /// Nếu file phụ trạm/nhóm bị lỗi thì ném <see cref="EInvoiceException"/> để chặn xuất (không đoán).
        /// </summary>
        public static void PopulateEInvoiceLineTaxRates(string databasePath, EInvoiceBillInfo bill)
        {
            if (bill == null || bill.Lines == null)
                return;

            KitchenStationSnapshot snap = KitchenStationCache.GetSnapshot(databasePath);
            if (snap == null || snap.HasError)
            {
                string err = snap != null && !string.IsNullOrEmpty(snap.LoadError)
                    ? snap.LoadError
                    : "Không đọc được cấu hình thuế suất theo nhóm; không thể xuất hóa đơn điện tử.";
                throw new EInvoiceException(err);
            }

            for (int i = 0; i < bill.Lines.Count; i++)
            {
                EInvoiceBillLine line = bill.Lines[i];
                if (line == null)
                    continue;
                line.GroupTaxRate = string.IsNullOrWhiteSpace(line.GroupId)
                    ? null
                    : snap.ResolveTaxRate(line.GroupId.Trim());
            }
        }

        private static Func<ServiceOrderLine, decimal?> CreateForBillCore(
            FbConnection conn,
            FbTransaction tx,
            string databasePath,
            IEnumerable<ServiceOrderLine> lines)
        {
            KitchenStationSnapshot snap = KitchenStationCache.GetSnapshot(databasePath);
            if (snap == null || snap.HasError || !HasAnyConfiguredTaxRate(snap))
                return NullLineResolver;

            Dictionary<string, string> productGroupMap = LoadMissingProductGroups(conn, tx, databasePath, lines);
            return line =>
            {
                if (line == null)
                    return null;
                string groupId = line.ProductGroupId;
                if (string.IsNullOrWhiteSpace(groupId)
                    && productGroupMap != null
                    && !string.IsNullOrWhiteSpace(line.ProductId))
                {
                    productGroupMap.TryGetValue(line.ProductId.Trim(), out groupId);
                }
                if (string.IsNullOrWhiteSpace(groupId))
                    return null;
                return snap.ResolveTaxRate(groupId.Trim());
            };
        }

        private static bool HasAnyConfiguredTaxRate(KitchenStationSnapshot snap)
        {
            if (snap == null || snap.ResolvedByGroupId == null || snap.ResolvedByGroupId.Count == 0)
                return false;
            foreach (ProductGroupStationSetting setting in snap.ResolvedByGroupId.Values)
            {
                if (setting != null && setting.TaxRate.HasValue)
                    return true;
            }
            return false;
        }

        private static Dictionary<string, string> LoadMissingProductGroups(
            FbConnection conn,
            FbTransaction tx,
            string databasePath,
            IEnumerable<ServiceOrderLine> lines)
        {
            if (lines == null)
                return null;

            List<string> missingIds = null;
            HashSet<string> seen = null;
            foreach (ServiceOrderLine line in lines)
            {
                if (line == null || line.IsComboChild || line.IsMaterialExport)
                    continue;
                if (!string.IsNullOrWhiteSpace(line.ProductGroupId) || string.IsNullOrWhiteSpace(line.ProductId))
                    continue;
                string pid = line.ProductId.Trim();
                if (seen == null)
                {
                    seen = new HashSet<string>(StringComparer.Ordinal);
                    missingIds = new List<string>();
                }
                if (seen.Add(pid))
                    missingIds.Add(pid);
            }

            if (missingIds == null || missingIds.Count == 0)
                return null;

            if (conn != null)
                return ProductGroupRepository.LoadProductGroupIdsByProductIdsIn(conn, tx, missingIds);
            return ProductGroupRepository.LoadProductGroupIdsByProductIds(databasePath, missingIds);
        }
    }
}
