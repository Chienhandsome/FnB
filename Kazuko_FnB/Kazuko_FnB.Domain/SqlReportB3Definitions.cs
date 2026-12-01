using System.Collections.Generic;
using System.Data;

namespace Kazuko_FnB.Domain
{
    /// <summary>Dữ liệu thô đọc từ DB cho báo cáo Chi tiết bán hàng theo ngày (CT-NGAY: Table0 hóa đơn + Table1 dòng hàng).</summary>
    public sealed class SalesDetailByDayRawData
    {
        public DataTable Table0 { get; set; }
        public DataTable Table1 { get; set; }
    }

    /// <summary>
    /// Khai báo 9 báo cáo SQL bán hàng &amp; biểu đồ đợt B3 (docs/specs/bao-cao/b3-ban-hang-bieu-do.md):
    /// CT-NGAY, CT-HD, LOAIDO, THANG-GT, THANG-SL, BD-NHOM, BD-NGAY, BD-THANG, BD-NV.
    /// </summary>
    public static class SqlReportB3Definitions
    {
        public const string SalesDetailByDayPrefix = "f5321aa7";
        public const string SalesDetailByInvoicePrefix = "dd8dbc0c";
        public const string RevenueByItemTypePrefix = "5a167ba4";
        public const string MonthlySalesValuePrefix = "b36b6d81";
        public const string MonthlySalesQuantityPrefix = "b1c4dfb1";
        public const string ChartSalesByGroupPrefix = "5870b82b";
        public const string ChartRevenueByDayInMonthPrefix = "7c69ef99";
        public const string ChartRevenueByMonthInYearPrefix = "0dd3d9b7";
        public const string ChartSalesByEmployeePrefix = "12ef0b05";

        /// <summary>Tiền tố SREPORTTEMPLATE.ID của mẫu in gốc THANG-GT và THANG-SL cần sửa Total trong bộ nhớ (Quy tắc 5).</summary>
        public const string MonthlySalesValueTemplatePrefix = "414aa9d0";
        public const string MonthlySalesQuantityTemplatePrefix = "551bdd16";

        internal static void AppendTo(List<SqlReportDefinition> list)
        {
            var ctNgay = new SqlReportDefinition
            {
                Code = SqlReportCode.SalesDetailByDay,
                ShortCode = "CT-NGAY",
                ReportIdPrefix = SalesDetailByDayPrefix,
                DefaultTitle = "BÁO CÁO CHI TIẾT BÁN HÀNG THEO NGÀY",
                DefaultFileName = "BaoCaoChiTietBanHangTheoNgay",
                Batch = 3,
                RequiresViewCostPermission = false
            };
            ctNgay.FallbackParams.Add(SqlReportRegistry.MakeParam("@FromDate", "Từ ngày", SqlReportParamControl.Date, "", true));
            ctNgay.FallbackParams.Add(SqlReportRegistry.MakeParam("@ToDate", "Đến ngày", SqlReportParamControl.Date, "", true));
            ctNgay.Columns.Add(new SqlReportColumnMeta { ColumnName = "ID", HeaderText = "ID", IsHidden = true });
            ctNgay.Columns.Add(new SqlReportColumnMeta { ColumnName = "NGAY", HeaderText = "Ngày", IsDate = true });
            ctNgay.Columns.Add(new SqlReportColumnMeta { ColumnName = "NAME", HeaderText = "Số phiếu" });
            ctNgay.Columns.Add(new SqlReportColumnMeta { ColumnName = "KHACHHANG", HeaderText = "Khách hàng" });
            ctNgay.Columns.Add(new SqlReportColumnMeta { ColumnName = "TIENHANG", HeaderText = "Tiền hàng", IsDecimal = true });
            ctNgay.Columns.Add(new SqlReportColumnMeta { ColumnName = "TIENGIO", HeaderText = "Tiền giờ", IsDecimal = true });
            ctNgay.Columns.Add(new SqlReportColumnMeta { ColumnName = "PHIDICHVU", HeaderText = "Phí dịch vụ", IsDecimal = true });
            ctNgay.Columns.Add(new SqlReportColumnMeta { ColumnName = "TIENTHUE", HeaderText = "Tiền thuế", IsDecimal = true });
            ctNgay.Columns.Add(new SqlReportColumnMeta { ColumnName = "TIENGIAMGIA", HeaderText = "Giảm giá", IsDecimal = true });
            ctNgay.Columns.Add(new SqlReportColumnMeta { ColumnName = "TONGCONG", HeaderText = "Tổng cộng", IsDecimal = true });
            ctNgay.Columns.Add(new SqlReportColumnMeta { ColumnName = "TIENTHANHTOAN", HeaderText = "Thanh toán", IsDecimal = true });
            ctNgay.Columns.Add(new SqlReportColumnMeta { ColumnName = "CONGNO", HeaderText = "Công nợ", IsDecimal = true });
            list.Add(ctNgay);

            var ctHd = new SqlReportDefinition
            {
                Code = SqlReportCode.SalesDetailByInvoice,
                ShortCode = "CT-HD",
                ReportIdPrefix = SalesDetailByInvoicePrefix,
                DefaultTitle = "CHI TIẾT BÁN HÀNG THEO HÓA ĐƠN",
                DefaultFileName = "ChiTietBanHangTheoHoaDon",
                Batch = 3,
                RequiresViewCostPermission = false
            };
            ctHd.FallbackParams.Add(SqlReportRegistry.MakeParam("@FromDate", "Từ ngày", SqlReportParamControl.Date, "", true));
            ctHd.FallbackParams.Add(SqlReportRegistry.MakeParam("@ToDate", "Đến ngày", SqlReportParamControl.Date, "", true));
            ctHd.Columns.Add(new SqlReportColumnMeta { ColumnName = "SOPHIEU", HeaderText = "Số phiếu" });
            ctHd.Columns.Add(new SqlReportColumnMeta { ColumnName = "GIOTHANHTOAN", HeaderText = "Giờ thanh toán", IsDateTime = true });
            ctHd.Columns.Add(new SqlReportColumnMeta { ColumnName = "NHANVIEN", HeaderText = "Nhân viên" });
            ctHd.Columns.Add(new SqlReportColumnMeta { ColumnName = "THUNGAN", HeaderText = "Thu ngân" });
            ctHd.Columns.Add(new SqlReportColumnMeta { ColumnName = "TENHANG", HeaderText = "Tên hàng" });
            ctHd.Columns.Add(new SqlReportColumnMeta { ColumnName = "DVT", HeaderText = "ĐVT" });
            ctHd.Columns.Add(new SqlReportColumnMeta { ColumnName = "SOLUONG", HeaderText = "Số lượng", IsDecimal = true });
            ctHd.Columns.Add(new SqlReportColumnMeta { ColumnName = "DONGIA", HeaderText = "Đơn giá", IsDecimal = true });
            ctHd.Columns.Add(new SqlReportColumnMeta { ColumnName = "TILEGIAMGIA", HeaderText = "% Giảm", IsDecimal = true });
            ctHd.Columns.Add(new SqlReportColumnMeta { ColumnName = "THANHTIEN", HeaderText = "Thành tiền", IsDecimal = true });
            ctHd.Columns.Add(new SqlReportColumnMeta { ColumnName = "CKDONHANG", HeaderText = "% CK đơn", IsDecimal = true });
            ctHd.Columns.Add(new SqlReportColumnMeta { ColumnName = "TIENGIAMGIA", HeaderText = "Giảm giá đơn", IsDecimal = true });
            ctHd.Columns.Add(new SqlReportColumnMeta { ColumnName = "TONGCONG", HeaderText = "Tổng đơn", IsDecimal = true });
            ctHd.Columns.Add(new SqlReportColumnMeta { ColumnName = "TOTAL", HeaderText = "Tổng kỳ", IsDecimal = true });
            list.Add(ctHd);

            var loaiDo = new SqlReportDefinition
            {
                Code = SqlReportCode.RevenueByItemType,
                ShortCode = "LOAIDO",
                ReportIdPrefix = RevenueByItemTypePrefix,
                DefaultTitle = "TỔNG HỢP DOANH THU THEO LOẠI ĐỒ",
                DefaultFileName = "TongHopDoanhThuTheoLoaiDo",
                Batch = 3,
                RequiresViewCostPermission = false
            };
            loaiDo.FallbackParams.Add(SqlReportRegistry.MakeParam("@FromDate", "Từ ngày", SqlReportParamControl.Date, "", false));
            loaiDo.FallbackParams.Add(SqlReportRegistry.MakeParam("@ToDate", "Đến ngày", SqlReportParamControl.Date, "", false));
            loaiDo.Columns.Add(new SqlReportColumnMeta { ColumnName = "NGAY", HeaderText = "Ngày", IsDate = true });
            loaiDo.Columns.Add(new SqlReportColumnMeta { ColumnName = "DOAN", HeaderText = "Đồ ăn", IsDecimal = true });
            loaiDo.Columns.Add(new SqlReportColumnMeta { ColumnName = "DOUONG", HeaderText = "Đồ uống", IsDecimal = true });
            loaiDo.Columns.Add(new SqlReportColumnMeta { ColumnName = "DICHVU", HeaderText = "Dịch vụ", IsDecimal = true });
            loaiDo.Columns.Add(new SqlReportColumnMeta { ColumnName = "DOKHAC", HeaderText = "Đồ khác", IsDecimal = true });
            loaiDo.Columns.Add(new SqlReportColumnMeta { ColumnName = "TONGCONG", HeaderText = "Tổng cộng", IsDecimal = true });
            list.Add(loaiDo);

            var thangGt = new SqlReportDefinition
            {
                Code = SqlReportCode.MonthlySalesValue,
                ShortCode = "THANG-GT",
                ReportIdPrefix = MonthlySalesValuePrefix,
                DefaultTitle = "BÁO CÁO TỔNG HỢP GIÁ TRỊ BÁN THEO THÁNG",
                DefaultFileName = "BaoCaoTongHopGiaTriBanTheoThang",
                Batch = 3,
                RequiresViewCostPermission = false
            };
            thangGt.FallbackParams.Add(SqlReportRegistry.MakeParam("@MONTH", "Tháng", SqlReportParamControl.Int, "", false));
            thangGt.FallbackParams.Add(SqlReportRegistry.MakeParam("@YEAR", "Năm", SqlReportParamControl.Int, "", false));
            AddMonthlySalesColumns(thangGt.Columns);
            list.Add(thangGt);

            var thangSl = new SqlReportDefinition
            {
                Code = SqlReportCode.MonthlySalesQuantity,
                ShortCode = "THANG-SL",
                ReportIdPrefix = MonthlySalesQuantityPrefix,
                DefaultTitle = "BÁO CÁO TỔNG HỢP SỐ LƯỢNG BÁN THEO THÁNG",
                DefaultFileName = "BaoCaoTongHopSoLuongBanTheoThang",
                Batch = 3,
                RequiresViewCostPermission = false
            };
            thangSl.FallbackParams.Add(SqlReportRegistry.MakeParam("@MONTH", "Tháng", SqlReportParamControl.Int, "", false));
            thangSl.FallbackParams.Add(SqlReportRegistry.MakeParam("@YEAR", "Năm", SqlReportParamControl.Int, "", false));
            AddMonthlySalesColumns(thangSl.Columns);
            list.Add(thangSl);

            var bdNhom = new SqlReportDefinition
            {
                Code = SqlReportCode.ChartSalesByGroup,
                ShortCode = "BD-NHOM",
                ReportIdPrefix = ChartSalesByGroupPrefix,
                DefaultTitle = "BIỂU ĐỒ DOANH SỐ THEO NHÓM",
                DefaultFileName = "BieuDoDoanhSoTheoNhom",
                Batch = 3,
                RequiresViewCostPermission = false
            };
            bdNhom.FallbackParams.Add(SqlReportRegistry.MakeParam("@FromDate", "Từ ngày", SqlReportParamControl.Date, "", true));
            bdNhom.FallbackParams.Add(SqlReportRegistry.MakeParam("@ToDate", "Đến ngày", SqlReportParamControl.Date, "", true));
            bdNhom.Columns.Add(new SqlReportColumnMeta { ColumnName = "NAME", HeaderText = "Nhóm hàng" });
            bdNhom.Columns.Add(new SqlReportColumnMeta { ColumnName = "TONGCONG", HeaderText = "Doanh số", IsDecimal = true });
            list.Add(bdNhom);

            var bdNgay = new SqlReportDefinition
            {
                Code = SqlReportCode.ChartRevenueByDayInMonth,
                ShortCode = "BD-NGAY",
                ReportIdPrefix = ChartRevenueByDayInMonthPrefix,
                DefaultTitle = "BIỂU ĐỒ DOANH THU NGÀY TRONG THÁNG",
                DefaultFileName = "BieuDoDoanhThuNgayTrongThang",
                Batch = 3,
                RequiresViewCostPermission = false
            };
            bdNgay.FallbackParams.Add(SqlReportRegistry.MakeParam("@Year", "Năm", SqlReportParamControl.Int, "", true));
            bdNgay.Columns.Add(new SqlReportColumnMeta { ColumnName = "NGAY", HeaderText = "Ngày" });
            for (int m = 1; m <= 12; m++)
                bdNgay.Columns.Add(new SqlReportColumnMeta { ColumnName = "THANG" + m, HeaderText = "Tháng " + m, IsDecimal = true });
            list.Add(bdNgay);

            var bdThang = new SqlReportDefinition
            {
                Code = SqlReportCode.ChartRevenueByMonthInYear,
                ShortCode = "BD-THANG",
                ReportIdPrefix = ChartRevenueByMonthInYearPrefix,
                DefaultTitle = "BIỂU ĐỒ DOANH THU THÁNG TRONG NĂM",
                DefaultFileName = "BieuDoDoanhThuThangTrongNam",
                Batch = 3,
                RequiresViewCostPermission = false
            };
            bdThang.FallbackParams.Add(SqlReportRegistry.MakeParam("@Year", "Năm", SqlReportParamControl.Int, "", true));
            bdThang.Columns.Add(new SqlReportColumnMeta { ColumnName = "THANG", HeaderText = "Tháng" });
            bdThang.Columns.Add(new SqlReportColumnMeta { ColumnName = "NAMNAY", HeaderText = "Năm nay", IsDecimal = true });
            bdThang.Columns.Add(new SqlReportColumnMeta { ColumnName = "NAMNGOAI", HeaderText = "Năm ngoái", IsDecimal = true });
            list.Add(bdThang);

            var bdNv = new SqlReportDefinition
            {
                Code = SqlReportCode.ChartSalesByEmployee,
                ShortCode = "BD-NV",
                ReportIdPrefix = ChartSalesByEmployeePrefix,
                DefaultTitle = "BIỂU ĐỒ THEO NHÂN VIÊN KINH DOANH",
                DefaultFileName = "BieuDoTheoNhanVienKinhDoanh",
                Batch = 3,
                RequiresViewCostPermission = false
            };
            bdNv.FallbackParams.Add(SqlReportRegistry.MakeParam("@FromDate", "Từ ngày", SqlReportParamControl.Date, "", true));
            bdNv.FallbackParams.Add(SqlReportRegistry.MakeParam("@ToDate", "Đến ngày", SqlReportParamControl.Date, "", true));
            bdNv.Columns.Add(new SqlReportColumnMeta { ColumnName = "NAME", HeaderText = "Nhân viên" });
            bdNv.Columns.Add(new SqlReportColumnMeta { ColumnName = "TONGCONG", HeaderText = "Doanh số", IsDecimal = true });
            list.Add(bdNv);
        }

        private static void AddMonthlySalesColumns(List<SqlReportColumnMeta> cols)
        {
            cols.Add(new SqlReportColumnMeta { ColumnName = "NHOM", HeaderText = "Nhóm hàng" });
            cols.Add(new SqlReportColumnMeta { ColumnName = "CODE", HeaderText = "Mã hàng" });
            cols.Add(new SqlReportColumnMeta { ColumnName = "NAME", HeaderText = "Tên hàng" });
            cols.Add(new SqlReportColumnMeta { ColumnName = "DVT", HeaderText = "ĐVT" });
            for (int d = 1; d <= 31; d++)
            {
                string colName = "D" + d.ToString("00");
                cols.Add(new SqlReportColumnMeta { ColumnName = colName, HeaderText = d.ToString("00"), IsDecimal = true });
            }
        }
    }
}
