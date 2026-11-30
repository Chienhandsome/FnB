using System.Collections.Generic;
using System.Data;

namespace Kazuko_FnB.Domain
{
    /// <summary>Dữ liệu thô đọc từ DB cho báo cáo Phân tích tình hình bán hàng (PHANTICH: 3 bảng + tồn cuối kỳ).</summary>
    public sealed class SalesAnalysisRawData
    {
        public DataTable Table0 { get; set; }
        public DataTable Table1 { get; set; }
        public DataTable Table2 { get; set; }
        public decimal ClosingStock { get; set; }
    }

    /// <summary>4 chỉ số tính trong AfterGetData của PHANTICH (truyền vào rpt.Parameters[0..3]).</summary>
    public sealed class SalesAnalysisMetrics
    {
        public decimal ClosingStock { get; set; }
        public decimal TotalSoldQty { get; set; }
        public decimal SellingDays { get; set; }
        public decimal AveragePerDay { get; set; }
    }

    /// <summary>
    /// Khai báo 7 báo cáo SQL quản trị đợt B2 (docs/specs/bao-cao/b2-quan-tri.md):
    /// LG-TH-VON, LG-TH-NHAP, LG-CT-VON, LG-CT-NHAP, TOP20, PHANTICH, THEOGIO.
    /// </summary>
    internal static class SqlReportB2Definitions
    {
        public const string GrossProfitDiscountNote =
            "Dòng GIẢM GIÁ TỔNG BILL ở bản chi tiết gồm cả hóa đơn chưa thanh toán; bản tổng hợp chỉ tính hóa đơn đã thanh toán.";

        public const string GrossProfitGrandchildNote =
            "Chọn nhóm cha không bao gồm mặt hàng của nhóm cháu (giống app gốc).";

        public static void AppendTo(List<SqlReportDefinition> list)
        {
            string summaryNote = GrossProfitDiscountNote + " " + GrossProfitGrandchildNote;

            var lgThVon = new SqlReportDefinition
            {
                Code = SqlReportCode.GrossProfitSummaryByCost,
                ShortCode = "LG-TH-VON",
                ReportIdPrefix = SqlReportRegistry.GrossProfitSummaryByCostPrefix,
                DefaultTitle = "TỔNG HỢP LÃI GỘP THEO MẶT HÀNG (GIÁ VỐN)",
                DefaultFileName = "TongHopLaiGopTheoMatHangGiaVon",
                ScreenNote = summaryNote,
                Batch = 2,
                RequiresViewCostPermission = true
            };
            lgThVon.FallbackParams.Add(SqlReportRegistry.MakeParam("@FromDate", "Từ ngày", SqlReportParamControl.Date, "", true));
            lgThVon.FallbackParams.Add(SqlReportRegistry.MakeParam("@ToDate", "Đến ngày", SqlReportParamControl.Date, "", true));
            lgThVon.FallbackParams.Add(SqlReportRegistry.MakeParam("@DNHOMHANGHOAID", "Nhóm hàng", SqlReportParamControl.Lookup, "DNHOMMATHANG", false));
            AddGrossProfitColumns(lgThVon.Columns, "MAHANG", "Nhóm hàng", "Giá vốn/đv");
            list.Add(lgThVon);

            var lgThNhap = new SqlReportDefinition
            {
                Code = SqlReportCode.GrossProfitSummaryByBuyPrice,
                ShortCode = "LG-TH-NHAP",
                ReportIdPrefix = SqlReportRegistry.GrossProfitSummaryByBuyPricePrefix,
                DefaultTitle = "TỔNG HỢP LÃI GỘP THEO MẶT HÀNG (GIÁ NHẬP)",
                DefaultFileName = "TongHopLaiGopTheoMatHangGiaNhap",
                ScreenNote = summaryNote,
                Batch = 2,
                RequiresViewCostPermission = true
            };
            lgThNhap.FallbackParams.Add(SqlReportRegistry.MakeParam("@FromDate", "Từ ngày", SqlReportParamControl.Date, "", true));
            lgThNhap.FallbackParams.Add(SqlReportRegistry.MakeParam("@ToDate", "Đến ngày", SqlReportParamControl.Date, "", true));
            lgThNhap.FallbackParams.Add(SqlReportRegistry.MakeParam("@DNHOMHANGHOAID", "Nhóm hàng", SqlReportParamControl.Lookup, "DNHOMMATHANG", false));
            AddGrossProfitColumns(lgThNhap.Columns, "MAHANG", "Nhóm hàng", "Giá nhập/đv");
            list.Add(lgThNhap);

            var lgCtVon = new SqlReportDefinition
            {
                Code = SqlReportCode.GrossProfitDetailByCost,
                ShortCode = "LG-CT-VON",
                ReportIdPrefix = SqlReportRegistry.GrossProfitDetailByCostPrefix,
                DefaultTitle = "CHI TIẾT LÃI THEO HÓA ĐƠN (GIÁ VỐN)",
                DefaultFileName = "ChiTietLaiTheoHoaDonGiaVon",
                ScreenNote = GrossProfitDiscountNote,
                Batch = 2,
                RequiresViewCostPermission = true
            };
            lgCtVon.FallbackParams.Add(SqlReportRegistry.MakeParam("@FromDate", "Từ ngày", SqlReportParamControl.Date, "", true));
            lgCtVon.FallbackParams.Add(SqlReportRegistry.MakeParam("@ToDate", "Đến ngày", SqlReportParamControl.Date, "", true));
            AddGrossProfitColumns(lgCtVon.Columns, "CODE", "Hóa đơn", "Giá vốn/đv");
            list.Add(lgCtVon);

            var lgCtNhap = new SqlReportDefinition
            {
                Code = SqlReportCode.GrossProfitDetailByBuyPrice,
                ShortCode = "LG-CT-NHAP",
                ReportIdPrefix = SqlReportRegistry.GrossProfitDetailByBuyPricePrefix,
                DefaultTitle = "CHI TIẾT LÃI THEO HÓA ĐƠN (GIÁ NHẬP)",
                DefaultFileName = "ChiTietLaiTheoHoaDonGiaNhap",
                ScreenNote = GrossProfitDiscountNote,
                Batch = 2,
                RequiresViewCostPermission = true
            };
            lgCtNhap.FallbackParams.Add(SqlReportRegistry.MakeParam("@FromDate", "Từ ngày", SqlReportParamControl.Date, "", true));
            lgCtNhap.FallbackParams.Add(SqlReportRegistry.MakeParam("@ToDate", "Đến ngày", SqlReportParamControl.Date, "", true));
            AddGrossProfitColumns(lgCtNhap.Columns, "CODE", "Hóa đơn", "Giá nhập/đv");
            list.Add(lgCtNhap);

            var top20 = new SqlReportDefinition
            {
                Code = SqlReportCode.Top20BestSellingItems,
                ShortCode = "TOP20",
                ReportIdPrefix = SqlReportRegistry.Top20BestSellingItemsPrefix,
                DefaultTitle = "BÁO CÁO 20 MẶT HÀNG BÁN CHẠY NHẤT",
                DefaultFileName = "BaoCao20MatHangBanChayNhat",
                Batch = 2,
                RequiresViewCostPermission = false
            };
            top20.FallbackParams.Add(SqlReportRegistry.MakeParam("@FromDate", "Từ ngày", SqlReportParamControl.Date, "", true));
            top20.FallbackParams.Add(SqlReportRegistry.MakeParam("@ToDate", "Đến ngày", SqlReportParamControl.Date, "", true));
            top20.FallbackParams.Add(SqlReportRegistry.MakeParam("@DNHOMMATHANGID", "Nhóm hàng", SqlReportParamControl.Lookup, "DNHOMMATHANG", false));
            top20.Columns.Add(new SqlReportColumnMeta { ColumnName = "CODE", HeaderText = "Mã hàng" });
            top20.Columns.Add(new SqlReportColumnMeta { ColumnName = "TENHANG", HeaderText = "Tên hàng" });
            top20.Columns.Add(new SqlReportColumnMeta { ColumnName = "DVT", HeaderText = "ĐVT" });
            top20.Columns.Add(new SqlReportColumnMeta { ColumnName = "GIABAN", HeaderText = "Giá bán", IsDecimal = true });
            top20.Columns.Add(new SqlReportColumnMeta { ColumnName = "SOLUONG", HeaderText = "Số lượng", IsDecimal = true });
            list.Add(top20);

            var phanTich = new SqlReportDefinition
            {
                Code = SqlReportCode.SalesSituationAnalysis,
                ShortCode = "PHANTICH",
                ReportIdPrefix = SqlReportRegistry.SalesSituationAnalysisPrefix,
                DefaultTitle = "PHÂN TÍCH TÌNH HÌNH BÁN HÀNG",
                DefaultFileName = "PhanTichTinhHinhBanHang",
                Batch = 2,
                RequiresViewCostPermission = false
            };
            phanTich.FallbackParams.Add(SqlReportRegistry.MakeParam("@FromDate", "Từ ngày", SqlReportParamControl.Date, "", true));
            phanTich.FallbackParams.Add(SqlReportRegistry.MakeParam("@ToDate", "Đến ngày", SqlReportParamControl.Date, "", true));
            phanTich.Columns.Add(new SqlReportColumnMeta { ColumnName = "NAME", HeaderText = "Mặt hàng" });
            phanTich.Columns.Add(new SqlReportColumnMeta { ColumnName = "DONGIA", HeaderText = "Đơn giá", IsDecimal = true });
            phanTich.Columns.Add(new SqlReportColumnMeta { ColumnName = "SOLUONG", HeaderText = "Số lượng", IsDecimal = true });
            phanTich.Columns.Add(new SqlReportColumnMeta { ColumnName = "THANHTIEN", HeaderText = "Thành tiền", IsDecimal = true });
            list.Add(phanTich);

            var theoGio = new SqlReportDefinition
            {
                Code = SqlReportCode.SalesByHour,
                ShortCode = "THEOGIO",
                ReportIdPrefix = SqlReportRegistry.SalesByHourPrefix,
                DefaultTitle = "BÁO CÁO BÁN HÀNG THEO GIỜ",
                DefaultFileName = "BaoCaoBanHangTheoGio",
                Batch = 2,
                RequiresViewCostPermission = false
            };
            theoGio.FallbackParams.Add(SqlReportRegistry.MakeParam("@FromDate", "Từ ngày", SqlReportParamControl.Date, "", true));
            theoGio.FallbackParams.Add(SqlReportRegistry.MakeParam("@ToDate", "Đến ngày", SqlReportParamControl.Date, "", true));
            theoGio.Columns.Add(new SqlReportColumnMeta { ColumnName = "GIOVAO", HeaderText = "Giờ vào" });
            theoGio.Columns.Add(new SqlReportColumnMeta { ColumnName = "ADD", HeaderText = "Đến giờ" });
            theoGio.Columns.Add(new SqlReportColumnMeta { ColumnName = "SOHOADON", HeaderText = "Số hóa đơn" });
            theoGio.Columns.Add(new SqlReportColumnMeta { ColumnName = "TONGCONG", HeaderText = "Tổng cộng", IsDecimal = true });
            list.Add(theoGio);
        }

        private static void AddGrossProfitColumns(
            List<SqlReportColumnMeta> cols,
            string codeColName,
            string groupHeader,
            string unitCostHeader)
        {
            cols.Add(new SqlReportColumnMeta { ColumnName = "LOAI", HeaderText = "Loại", IsHidden = true });
            cols.Add(new SqlReportColumnMeta { ColumnName = "NHOM", HeaderText = groupHeader });
            cols.Add(new SqlReportColumnMeta { ColumnName = codeColName, HeaderText = "Mã hàng" });
            cols.Add(new SqlReportColumnMeta { ColumnName = "TENHANG", HeaderText = "Tên hàng" });
            cols.Add(new SqlReportColumnMeta { ColumnName = "DVT", HeaderText = "ĐVT" });
            cols.Add(new SqlReportColumnMeta { ColumnName = "SOLUONG", HeaderText = "Số lượng", IsDecimal = true });
            cols.Add(new SqlReportColumnMeta { ColumnName = "DOITRA", HeaderText = "Đổi trả", IsDecimal = true });
            cols.Add(new SqlReportColumnMeta { ColumnName = "DONGIA", HeaderText = "Đơn giá", IsDecimal = true });
            cols.Add(new SqlReportColumnMeta { ColumnName = "GIANHAP", HeaderText = unitCostHeader, IsDecimal = true });
            cols.Add(new SqlReportColumnMeta { ColumnName = "GIATRIVON", HeaderText = "Giá trị vốn", IsDecimal = true });
            cols.Add(new SqlReportColumnMeta { ColumnName = "DOANHTHU", HeaderText = "Thành tiền", IsDecimal = true });
            cols.Add(new SqlReportColumnMeta { ColumnName = "GIAMGIA", HeaderText = "Giảm giá", IsDecimal = true });
            cols.Add(new SqlReportColumnMeta { ColumnName = "THUCTHU", HeaderText = "Tổng cộng", IsDecimal = true });
            cols.Add(new SqlReportColumnMeta { ColumnName = "LOINHUAN", HeaderText = "Lợi nhuận", IsDecimal = true });
        }
    }
}
