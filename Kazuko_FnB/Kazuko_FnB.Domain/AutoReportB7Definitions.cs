using System.Collections.Generic;

namespace Kazuko_FnB.Domain
{
    /// <summary>
    /// Khai báo 21 báo cáo tự sinh đợt B7 (spec docs/specs/bao-cao/b7-danh-muc-dat-hang-quy.md):
    /// Quỹ (6), Đặt hàng (6), Danh mục tự sinh (8), Quản trị (1: món xóa/giảm/trả).
    /// Hai báo cáo SQL (84e983b5, 8df4e25d) đăng ký ở <see cref="SqlReportB7Definitions"/>;
    /// 5bdf118a (cấu hình bàn khu vực) không làm theo D5.
    /// </summary>
    public static partial class AutoReportRegistry
    {
        // Quỹ (6) - gốc TTHUCHI
        public const string IncomeVoucherListByDayPrefix = "dca65e7d";
        public const string IncomeVoucherListByReasonPrefix = "c1efc60a";
        public const string ExpenseVoucherListByDayPrefix = "434e4e68";
        public const string ExpenseVoucherListByReasonPrefix = "083ee655";
        public const string CashFlowSummaryByDayPrefix = "5321829a";
        public const string CashFlowSummaryByReasonPrefix = "574b96ad";

        // Đặt hàng (6) - gốc TDATHANG / TDATHANGCHITIET
        public const string BookingListByDayPrefix = "e4b09d18";
        public const string BookingListByCustomerPrefix = "e877d080";
        public const string BookingSummaryByDayPrefix = "e19289ea";
        public const string BookingSummaryByCustomerPrefix = "f1c65c5a";
        public const string BookingItemSummaryByCustomerPrefix = "26b318fb";
        public const string BookingItemSummaryByDayPrefix = "13a7e71b";

        // Danh mục tự sinh (8)
        public const string CustomerListByGroupPrefix = "e6ac0fcd";
        public const string CustomerListByEmployeePrefix = "132958ee";
        public const string SupplierListByGroupPrefix = "6e3181cd";
        public const string PromotionListPrefix = "69f7261d";
        public const string ProductListByGroupPrefix = "bb30b682";
        public const string ProductListByBrandPrefix = "aa2a5d6b";
        public const string CustomerBirthdayTodayPrefix = "12d5ec21";
        public const string PrepaidCardListPrefix = "76a32bd1";

        // Quản trị (1) - gốc TLUUVET
        public const string DeletedReducedReturnedItemsPrefix = "cf342e23";

        private static void AddB7Entries(List<AutoReportEntry> list)
        {
            // Quỹ (6)
            list.Add(Make(IncomeVoucherListByDayPrefix, "DANH SÁCH PHIẾU THU THEO NGÀY", 7));
            list.Add(Make(IncomeVoucherListByReasonPrefix, "DANH SÁCH PHIẾU THU THEO LÝ DO THU CHI", 7));
            list.Add(Make(ExpenseVoucherListByDayPrefix, "DANH SÁCH PHIẾU CHI THEO NGÀY", 7));
            list.Add(Make(ExpenseVoucherListByReasonPrefix, "DANH SÁCH PHIẾU CHI THEO LÝ DO THU CHI", 7));
            list.Add(Make(CashFlowSummaryByDayPrefix, "TỔNG HỢP THU CHI THEO NGÀY", 7));
            list.Add(Make(CashFlowSummaryByReasonPrefix, "TỔNG HỢP THU CHI THEO LÝ DO", 7));

            // Đặt hàng (6)
            list.Add(Make(BookingListByDayPrefix, "DANH SÁCH ĐẶT HÀNG THEO NGÀY", 7));
            list.Add(Make(BookingListByCustomerPrefix, "DANH SÁCH ĐẶT HÀNG THEO KHÁCH HÀNG", 7));
            list.Add(Make(BookingSummaryByDayPrefix, "TỔNG HỢP ĐẶT HÀNG THEO NGÀY", 7));
            list.Add(Make(BookingSummaryByCustomerPrefix, "TỔNG HỢP ĐẶT HÀNG THEO KHÁCH HÀNG", 7));
            list.Add(Make(BookingItemSummaryByCustomerPrefix, "TỔNG HỢP MẶT HÀNG ĐẶT THEO KHÁCH HÀNG", 7));
            list.Add(Make(BookingItemSummaryByDayPrefix, "TỔNG HỢP MẶT HÀNG ĐẶT THEO NGÀY", 7));

            // Danh mục tự sinh (8)
            list.Add(Make(CustomerListByGroupPrefix, "DANH SÁCH KHÁCH HÀNG THEO NHÓM", 7));
            list.Add(Make(CustomerListByEmployeePrefix, "DANH SÁCH KHÁCH HÀNG THEO NHÂN VIÊN", 7));
            list.Add(Make(SupplierListByGroupPrefix, "DANH SÁCH NHÀ CUNG CẤP THEO NHÓM", 7));
            list.Add(Make(PromotionListPrefix, "DANH SÁCH ĐỢT KHUYẾN MẠI", 7));
            list.Add(Make(ProductListByGroupPrefix, "DANH SÁCH MẶT HÀNG THEO NHÓM", 7));
            list.Add(Make(ProductListByBrandPrefix, "DANH SÁCH MẶT HÀNG THEO HÃNG SẢN XUẤT", 7));
            list.Add(Make(CustomerBirthdayTodayPrefix, "KHÁCH HÀNG ĐẾN NGÀY SINH NHẬT", 7));
            list.Add(Make(PrepaidCardListPrefix, "DANH SÁCH THẺ TRẢ TRƯỚC", 7));

            // Quản trị (1)
            list.Add(Make(DeletedReducedReturnedItemsPrefix, "DANH SÁCH MÓN XÓA, GIẢM, TRẢ LẠI", 7));
        }
    }
}
