using System;
using System.Collections.Generic;

namespace Kazuko_FnB.Domain
{
    /// <summary>
    /// Khai báo 28 báo cáo kho tự sinh đợt B6 (spec docs/specs/bao-cao/b6-kho-tu-sinh.md):
    /// Xuất bán hàng (3), Kiểm kê (4), Xuất khác (6), Nhập hàng (9), Chuyển kho (6).
    /// Áp quyền "Xem giá nhập" (D4) cho Nhập hàng, Xuất khác, Chuyển kho, Xuất bán hàng; Kiểm kê không áp.
    /// Ba báo cáo tổng hợp mặt hàng nhập kèm chú thích trên màn về SUM(DONGIA).
    /// </summary>
    public static partial class AutoReportRegistry
    {
        public const string PurchaseItemUnitPriceSumNote = "Đơn giá là tổng đơn giá các dòng";

        // Xuất bán hàng (3)
        public const string StockSalesOutByDayPrefix = "2e7fc029";
        public const string StockSalesOutByOrderPrefix = "718fa999";
        public const string StockMaterialOutByOrderPrefix = "14273915";

        // Kiểm kê (4) - không áp D4 (không có cột tiền)
        public const string StockTakeListByDayPrefix = "17faf5c4";
        public const string StockTakeListByEmployeePrefix = "f10371be";
        public const string StockTakeItemSummaryByDayPrefix = "ea30a0cb";
        public const string StockTakeItemSummaryByEmployeePrefix = "b155c9cc";

        // Xuất khác (6)
        public const string StockOtherOutListByDayPrefix = "31880d2e";
        public const string StockOtherOutListByEmployeePrefix = "e2d3b083";
        public const string StockOtherOutSummaryByDayPrefix = "d60b4698";
        public const string StockOtherOutSummaryByEmployeePrefix = "efcf82c2";
        public const string StockOtherOutItemByDayPrefix = "d578658d";
        public const string StockOtherOutItemByEmployeePrefix = "8231192b";

        // Nhập hàng (9)
        public const string StockPurchaseListByDayPrefix = "6f05434d";
        public const string StockPurchaseListBySupplierPrefix = "380d3976";
        public const string StockPurchaseListByEmployeePrefix = "47018baf";
        public const string StockPurchaseSummaryByDayPrefix = "2ca28b4f";
        public const string StockPurchaseSummaryBySupplierPrefix = "9386e7c0";
        public const string StockPurchaseSummaryByEmployeePrefix = "98aa8988";
        public const string StockPurchaseItemBySupplierPrefix = "cfded01e";
        public const string StockPurchaseItemByEmployeePrefix = "40f739fa";
        public const string StockPurchaseItemByDayPrefix = "e91fe369";

        // Chuyển kho (6)
        public const string StockTransferListByDayPrefix = "658e1891";
        public const string StockTransferListByOutEmployeePrefix = "c633486e";
        public const string StockTransferListByInEmployeePrefix = "e6af21c3";
        public const string StockTransferItemByDayPrefix = "f139fd9c";
        public const string StockTransferItemByOutEmployeePrefix = "281af06c";
        public const string StockTransferItemByInEmployeePrefix = "d7c873b9";

        /// <summary>Báo cáo tự sinh có áp luật ẩn/gán 0 cột tiền theo quyền "Xem giá nhập" (D4) hay không.</summary>
        public static bool AppliesCostVisibility(string reportId)
        {
            AutoReportEntry entry;
            return TryResolve(reportId, out entry) && entry != null && entry.ApplyCostVisibility;
        }

        /// <summary>Chú thích hiển thị trên màn báo cáo (nếu có, vd 3 báo cáo tổng hợp mặt hàng nhập).</summary>
        public static string GetScreenNote(string reportId)
        {
            AutoReportEntry entry;
            if (TryResolve(reportId, out entry) && entry != null)
                return entry.ScreenNote ?? "";
            return "";
        }

        private static void AddB6Entries(List<AutoReportEntry> list)
        {
            // Xuất bán hàng (3)
            list.Add(Make(StockSalesOutByDayPrefix, "BÁO CÁO XUẤT BÁN HÀNG THEO NGÀY", 6, true));
            list.Add(Make(StockSalesOutByOrderPrefix, "BÁO CÁO XUẤT BÁN HÀNG THEO ĐƠN", 6, true));
            list.Add(Make(StockMaterialOutByOrderPrefix, "BÁO CÁO XUẤT ĐỊNH LƯỢNG THEO ĐƠN", 6, true));

            // Kiểm kê (4) - không áp D4
            list.Add(Make(StockTakeListByDayPrefix, "DANH SÁCH PHIẾU KIỂM KÊ THEO NGÀY", 6, false));
            list.Add(Make(StockTakeListByEmployeePrefix, "DANH SÁCH PHIẾU KIỂM KÊ THEO NHÂN VIÊN", 6, false));
            list.Add(Make(StockTakeItemSummaryByDayPrefix, "TỔNG HỢP MẶT HÀNG PHIẾU KIỂM KÊ THEO NGÀY", 6, false));
            list.Add(Make(StockTakeItemSummaryByEmployeePrefix, "TỔNG HỢP MẶT HÀNG PHIẾU KIỂM KÊ THEO NHÂN VIÊN", 6, false));

            // Xuất khác (6)
            list.Add(Make(StockOtherOutListByDayPrefix, "DANH SÁCH PHIẾU XUẤT KHO THEO NGÀY", 6, true));
            list.Add(Make(StockOtherOutListByEmployeePrefix, "DANH SÁCH PHIẾU XUẤT KHO THEO NV XUẤT", 6, true));
            list.Add(Make(StockOtherOutSummaryByDayPrefix, "TỔNG HỢP XUẤT KHÁC THEO NGÀY", 6, true));
            list.Add(Make(StockOtherOutSummaryByEmployeePrefix, "TỔNG HỢP XUẤT KHÁC THEO NV XUẤT", 6, true));
            list.Add(Make(StockOtherOutItemByDayPrefix, "TỔNG HỢP MẶT HÀNG XUẤT THEO NGÀY", 6, true));
            list.Add(Make(StockOtherOutItemByEmployeePrefix, "TỔNG HỢP MẶT HÀNG XUẤT THEO NV XUẤT", 6, true));

            // Nhập hàng (9)
            list.Add(Make(StockPurchaseListByDayPrefix, "DANH SÁCH PHIẾU NHẬP KHO THEO NGÀY", 6, true));
            list.Add(Make(StockPurchaseListBySupplierPrefix, "DANH SÁCH PHIẾU NHẬP KHO THEO NCC", 6, true));
            list.Add(Make(StockPurchaseListByEmployeePrefix, "DANH SÁCH PHIẾU NHẬP KHO THEO NV NHẬP", 6, true));
            list.Add(Make(StockPurchaseSummaryByDayPrefix, "TỔNG HỢP NHẬP THEO NGÀY", 6, true));
            list.Add(Make(StockPurchaseSummaryBySupplierPrefix, "TỔNG HỢP NHẬP THEO NCC", 6, true));
            list.Add(Make(StockPurchaseSummaryByEmployeePrefix, "TỔNG HỢP NHẬP THEO NV NHẬP", 6, true));
            list.Add(Make(StockPurchaseItemBySupplierPrefix, "TỔNG HỢP MẶT HÀNG PHIẾU NHẬP THEO NCC", 6, true, PurchaseItemUnitPriceSumNote));
            list.Add(Make(StockPurchaseItemByEmployeePrefix, "TỔNG HỢP MẶT HÀNG PHIẾU NHẬP THEO NV NHẬP", 6, true, PurchaseItemUnitPriceSumNote));
            list.Add(Make(StockPurchaseItemByDayPrefix, "TỔNG HỢP MẶT HÀNG NHẬP KHO THEO NGÀY", 6, true, PurchaseItemUnitPriceSumNote));

            // Chuyển kho (6)
            list.Add(Make(StockTransferListByDayPrefix, "DANH SÁCH PHIẾU CHUYỂN KHO THEO NGÀY", 6, true));
            list.Add(Make(StockTransferListByOutEmployeePrefix, "DANH SÁCH PHIẾU CHUYỂN KHO THEO NV XUẤT", 6, true));
            list.Add(Make(StockTransferListByInEmployeePrefix, "DANH SÁCH PHIẾU CHUYỂN KHO THEO NV NHẬP", 6, true));
            list.Add(Make(StockTransferItemByDayPrefix, "TỔNG HỢP MẶT HÀNG CHUYỂN KHO THEO NGÀY", 6, true));
            list.Add(Make(StockTransferItemByOutEmployeePrefix, "TỔNG HỢP MẶT HÀNG CHUYỂN KHO THEO NV CHUYỂN", 6, true));
            list.Add(Make(StockTransferItemByInEmployeePrefix, "TỔNG HỢP MẶT HÀNG CHUYỂN KHO THEO NV NHẬN", 6, true));
        }
    }
}
