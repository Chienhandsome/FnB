using System;
using System.Collections.Generic;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Luật tiền, kho, nợ khi gói thiếu phần (docs/specs/ban-theo-goi/phan-a-cach-lam.md §4, dot-3.md §1).
    /// Đủ phần thì mọi hàm ở đây trả đúng như khi chưa có gói.
    /// </summary>
    public static class FeatureRules
    {
        public const string MustPayInFull = "Khách phải trả đủ. Gói đang dùng chưa có phần ghi nợ.";
        public const string PurchaseMustPayInFull = "Phiếu nhập phải trả đủ tiền. Gói đang dùng chưa có phần Công nợ.";
        public const string VoucherOverValue = "Số tiền voucher lớn hơn giá trị ghi trên voucher.";

        /// <summary>
        /// Có tính nợ cũ của khách vào số phải trả không. Không có phần Công nợ thì không, trừ khi đang sửa hóa đơn
        /// đã từng thu nợ cũ: bỏ nợ cũ ở đó sẽ thành trả lại tiền cho khách.
        /// </summary>
        internal static bool CountsOldDebtIn(FbConnection conn, FbTransaction tx, FeatureSet parts, IList<string> billIds)
        {
            return parts.Debt || ServicePaymentRepository.AnyPaidBillCollectedOldDebtIn(conn, tx, billIds);
        }

        /// <summary>
        /// Số nợ được giữ lại khi sửa hóa đơn đang nợ mà gói không có Công nợ: không quá số đang nợ, cùng khách.
        /// Có phần Công nợ thì trả 0, để công tắc "Cho phép khách nợ" quyết định như trước.
        /// </summary>
        public static decimal DebtKeptOnEdit(FeatureSet parts, ServiceOrderHeader old, ExistingPaymentSnapshot pay, string customerId)
        {
            if (parts.Debt || old == null || pay == null
                || !string.Equals(old.CustomerId ?? "", customerId ?? "", StringComparison.Ordinal))
                return 0m;
            return Math.Max(0m, old.TongCong + pay.NoCu - pay.TienThanhToan);
        }

        /// <summary>Nguyên liệu phải trừ khi thu tiền. Không có phần Kho thì không ghi dòng nào.</summary>
        internal static List<MaterialExportItem> ExportsForPaymentIn(
            FbConnection conn, FbTransaction tx, FeatureSet parts, ServiceOrderHeader bill)
        {
            return parts.Stock
                ? ServicePaymentRepository.ComputeMaterialExportsIn(conn, tx, bill)
                : new List<MaterialExportItem>();
        }

        /// <summary>
        /// Nguyên liệu phải trừ sau khi sửa hóa đơn, theo chính hóa đơn đó: đã từng trừ thì tính tiếp; bán lúc chưa có
        /// phần Kho thì không trừ thêm. Hóa đơn vốn không có món nào cần nguyên liệu thì tính bình thường.
        /// </summary>
        internal static List<MaterialExportItem> ExportsForUpdateIn(
            FbConnection conn, FbTransaction tx, FeatureSet parts, ServiceOrderHeader old, ServiceOrderHeader working)
        {
            if (parts.IsPackaged
                && !ServicePaymentRepository.HasMaterialExportsIn(conn, tx, working.Id)
                && (!parts.Stock || SoldWithoutStockIn(conn, tx, old)))
                return new List<MaterialExportItem>();
            return ServicePaymentRepository.ComputeMaterialExportsIn(conn, tx, working);
        }

        /// <summary>Hóa đơn chưa có dòng nguyên liệu nào mà theo định lượng thì đáng lẽ phải có.</summary>
        internal static bool SoldWithoutStockIn(FbConnection conn, FbTransaction tx, ServiceOrderHeader bill)
        {
            return ServicePaymentRepository.ComputeMaterialExportsIn(conn, tx, bill).Count > 0;
        }

        /// <summary>Hóa đơn đang mang khuyến mại (giảm hóa đơn, giảm dòng, hàng tặng, dòng trừ).</summary>
        internal static bool HasPromotion(ServiceOrderHeader bill)
        {
            return bill != null && (bill.BillDiscountFromPromo
                || (bill.Lines != null && bill.Lines.Exists(l => l != null && (l.KhuyenMai == 30 || l.IsPromoDeduction))));
        }

        /// <summary>
        /// Đợt khuyến mại dùng cho một hóa đơn đang mở. Không có phần Khuyến mại thì chỉ hóa đơn đã được giảm từ trước
        /// mới tính tiếp đến khi thu tiền, để giá không tự tăng trước mặt khách.
        /// </summary>
        internal static List<ActivePromotionBundle> PromotionsForIn(
            FbConnection conn, FbTransaction tx, ServiceOrderHeader bill, DateTime saleDate)
        {
            if (!FeatureGate.Has(FeaturePart.KhuyenMai) && !HasPromotion(bill))
                return new List<ActivePromotionBundle>();
            return PromotionRepository.LoadActiveBundlesIn(conn, tx, saleDate);
        }

        /// <summary>
        /// Voucher khi không có phần Khuyến mại: chỉ dùng nốt voucher đã phát, không gõ tay số tiền.
        /// Hóa đơn cũ được giữ số đã dùng. Trả null nếu hợp lệ.
        /// </summary>
        public static string CheckVoucher(FeatureSet parts, decimal amount, string voucherId, decimal voucherValue, decimal usedBefore)
        {
            if (parts.Promotion || amount <= 0m || amount <= usedBefore)
                return null;
            if (string.IsNullOrEmpty(voucherId))
                return ServicePaymentConstants.VoucherRequiredFromList;
            return amount > voucherValue ? VoucherOverValue : null;
        }

        /// <summary>Điểm khi không có phần Tích điểm: không dùng thêm. Hóa đơn cũ được giữ số đã trừ.</summary>
        public static string CheckPoints(FeatureSet parts, decimal pointsMoney, decimal usedBefore)
        {
            return parts.Points || pointsMoney <= usedBefore ? null : FeatureGate.RequireMessage;
        }

        /// <summary>
        /// Không có phần Công nợ: phiếu nhập mới phải trả đủ; phiếu cũ đang nợ sửa được nhưng nợ không được tăng.
        /// </summary>
        public static string CheckPurchaseDebt(PurchaseRow row, PurchaseRow existing)
        {
            if (FeatureGate.Has(FeaturePart.CongNo))
                return null;
            decimal allowed = existing == null ? 0m : Math.Max(0m, existing.TongCong - existing.PaidAmount);
            return row.TongCong - row.PaidAmount > allowed ? PurchaseMustPayInFull : null;
        }

        /// <summary>
        /// Phiếu thu chi thường gắn khách hoặc nhà cung cấp là một cách thu nợ, trả nợ. Không có phần Công nợ thì phiếu vẫn vào
        /// quỹ nhưng không làm đổi công nợ, giống ô "Không thay đổi công nợ".
        /// </summary>
        internal static void KeepDebtUnchanged(VoucherRow row)
        {
            if ((!string.IsNullOrEmpty(row.CustomerId) && !FeatureGate.Has(FeaturePart.CongNo))
                || (!string.IsNullOrEmpty(row.SupplierId) && !FeatureGate.HasAll(FeaturePart.CongNo, FeaturePart.Kho)))
                row.NoDebtChange = true;
        }

        /// <summary>
        /// Trạm bếp theo gói. Không có phần Màn hình bếp thì mọi trạm in giấy, để món không bị mất; trạm chưa có máy in dùng
        /// được thì in ra máy in mặc định của Windows. Trả bản chép, cấu hình trạm trong CSDL giữ nguyên.
        /// </summary>
        public static KitchenStation StationForPlan(
            KitchenStation st, ICollection<string> installedPrinters, string defaultPrinter, out string notice)
        {
            notice = null;
            if (st == null || !KdsRules.UsesScreen(st.DisplayMode) || FeatureGate.Has(FeaturePart.Bep))
                return st;
            string printer = (st.PrinterName ?? "").Trim();
            bool screenOnly = !KdsRules.UsesPaper(st.DisplayMode);
            if (printer.Length == 0 || (screenOnly && installedPrinters != null && !installedPrinters.Contains(printer)))
            {
                printer = (defaultPrinter ?? "").Trim();
                notice = "Gói đang dùng chưa có màn hình bếp nên món của trạm \"" + st.Name + "\" được in ra máy in \"" + printer
                    + "\". Muốn in ở máy khác, vào Cấu hình máy in, chọn máy in cho trạm.";
            }
            return new KitchenStation
            {
                Id = st.Id,
                Name = st.Name,
                PrinterName = printer,
                Copies = st.Copies,
                Active = st.Active,
                SortOrder = st.SortOrder,
                DisplayMode = KitchenDisplayMode.Paper
            };
        }

        /// <summary>Câu từ chối khi phiếu mới thuộc phần chưa có; null là được làm.</summary>
        public static string DenyCreate(params string[] parts)
        {
            return FeatureGate.HasAll(parts) ? null : FeatureGate.RequireMessage;
        }
    }
}
