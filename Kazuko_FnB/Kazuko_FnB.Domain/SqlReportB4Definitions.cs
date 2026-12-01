using System.Collections.Generic;
using System.Data;

namespace Kazuko_FnB.Domain
{
    /// <summary>Dữ liệu thô đọc từ DB cho báo cáo Thẻ kho (THEKHO: tồn đầu kỳ + danh sách phiếu trong kỳ).</summary>
    public sealed class StockCardRawData
    {
        public decimal OpeningQuantity { get; set; }
        public DataTable Movements { get; set; }
    }

    /// <summary>
    /// Khai báo 7 báo cáo kho SQL đợt B4 (docs/specs/bao-cao/b4-kho.md):
    /// TONKHO, XNT, XNT-CT, THEKHO, HSD-TON, HSD-HET, HSD-THEO.
    /// </summary>
    public static class SqlReportB4Definitions
    {
        public const string InventoryStockPrefix = "4b5b6d54";
        public const string StockInOutSummaryPrefix = "cc7ff016";
        public const string StockInOutDetailPrefix = "dc1361e9";
        public const string StockCardPrefix = "e3689095";
        public const string ExpiryInventoryStockPrefix = "04b53620";
        public const string ExpiredStockPrefix = "bea7422c";
        public const string StockByExpiryPrefix = "791e3b0d";

        internal static void AppendTo(List<SqlReportDefinition> list)
        {
            var tonKho = new SqlReportDefinition
            {
                Code = SqlReportCode.InventoryStock,
                ShortCode = "TONKHO",
                ReportIdPrefix = InventoryStockPrefix,
                DefaultTitle = "BÁO CÁO HÀNG TỒN KHO",
                DefaultFileName = "BaoCaoHangTonKho",
                Batch = 4,
                RequiresViewCostPermission = false
            };
            tonKho.FallbackParams.Add(SqlReportRegistry.MakeParam("@ToDate", "Ngày", SqlReportParamControl.Date, "", true));
            tonKho.FallbackParams.Add(SqlReportRegistry.MakeParam("@DKHOHANGID", "Kho", SqlReportParamControl.Lookup, "DKHOHANG", false));
            tonKho.FallbackParams.Add(SqlReportRegistry.MakeParam("@DNHOMMATHANGID", "Nhóm hàng", SqlReportParamControl.Lookup, "DNHOMMATHANG", false));
            tonKho.Columns.Add(new SqlReportColumnMeta { ColumnName = "NHOMHANG", HeaderText = "Nhóm hàng" });
            tonKho.Columns.Add(new SqlReportColumnMeta { ColumnName = "MAHANG", HeaderText = "Mã hàng" });
            tonKho.Columns.Add(new SqlReportColumnMeta { ColumnName = "TENHANG", HeaderText = "Tên hàng" });
            tonKho.Columns.Add(new SqlReportColumnMeta { ColumnName = "DVT", HeaderText = "ĐVT" });
            tonKho.Columns.Add(new SqlReportColumnMeta { ColumnName = "TONTOITHIEU", HeaderText = "Tồn tối thiểu", IsDecimal = true });
            tonKho.Columns.Add(new SqlReportColumnMeta { ColumnName = "TONTOIDA", HeaderText = "Tồn tối đa", IsDecimal = true });
            tonKho.Columns.Add(new SqlReportColumnMeta { ColumnName = "TON", HeaderText = "Tồn kho", IsDecimal = true });
            tonKho.Columns.Add(new SqlReportColumnMeta { ColumnName = "GIAVON", HeaderText = "Giá vốn", IsDecimal = true });
            tonKho.Columns.Add(new SqlReportColumnMeta { ColumnName = "GIATRIVON", HeaderText = "Giá trị vốn", IsDecimal = true });
            tonKho.Columns.Add(new SqlReportColumnMeta { ColumnName = "GIABAN", HeaderText = "Giá bán", IsDecimal = true });
            tonKho.Columns.Add(new SqlReportColumnMeta { ColumnName = "GIATRIBAN", HeaderText = "Giá trị bán", IsDecimal = true });
            list.Add(tonKho);

            var xnt = new SqlReportDefinition
            {
                Code = SqlReportCode.StockInOutSummary,
                ShortCode = "XNT",
                ReportIdPrefix = StockInOutSummaryPrefix,
                DefaultTitle = "BÁO CÁO TỔNG HỢP XUẤT NHẬP TỒN",
                DefaultFileName = "BaoCaoTongHopXuatNhapTon",
                Batch = 4,
                RequiresViewCostPermission = false
            };
            xnt.FallbackParams.Add(SqlReportRegistry.MakeParam("@FromDate", "Từ ngày", SqlReportParamControl.Date, "", true));
            xnt.FallbackParams.Add(SqlReportRegistry.MakeParam("@ToDate", "Đến ngày", SqlReportParamControl.Date, "", true));
            xnt.FallbackParams.Add(SqlReportRegistry.MakeParam("@DKHOHANGID", "Kho", SqlReportParamControl.Lookup, "DKHOHANG", false));
            xnt.FallbackParams.Add(SqlReportRegistry.MakeParam("@DNHOMHANGID", "Nhóm hàng", SqlReportParamControl.Lookup, "DNHOMMATHANG", false));
            xnt.Columns.Add(new SqlReportColumnMeta { ColumnName = "NHOMHANG", HeaderText = "Nhóm hàng" });
            xnt.Columns.Add(new SqlReportColumnMeta { ColumnName = "MAHANG", HeaderText = "Mã hàng" });
            xnt.Columns.Add(new SqlReportColumnMeta { ColumnName = "TENHANG", HeaderText = "Tên hàng" });
            xnt.Columns.Add(new SqlReportColumnMeta { ColumnName = "DVT", HeaderText = "ĐVT" });
            xnt.Columns.Add(new SqlReportColumnMeta { ColumnName = "GIAVON", HeaderText = "Giá vốn", IsDecimal = true });
            xnt.Columns.Add(new SqlReportColumnMeta { ColumnName = "TONDAU", HeaderText = "Tồn đầu", IsDecimal = true });
            xnt.Columns.Add(new SqlReportColumnMeta { ColumnName = "GIATRITONDAU", HeaderText = "Giá trị tồn đầu", IsDecimal = true });
            xnt.Columns.Add(new SqlReportColumnMeta { ColumnName = "NHAP", HeaderText = "Nhập", IsDecimal = true });
            xnt.Columns.Add(new SqlReportColumnMeta { ColumnName = "GIATRINHAP", HeaderText = "Giá trị nhập", IsDecimal = true });
            xnt.Columns.Add(new SqlReportColumnMeta { ColumnName = "XUAT", HeaderText = "Xuất", IsDecimal = true });
            xnt.Columns.Add(new SqlReportColumnMeta { ColumnName = "GIATRIXUAT", HeaderText = "Giá trị xuất", IsDecimal = true });
            xnt.Columns.Add(new SqlReportColumnMeta { ColumnName = "TON", HeaderText = "Tồn cuối", IsDecimal = true });
            xnt.Columns.Add(new SqlReportColumnMeta { ColumnName = "GIATRITON", HeaderText = "Giá trị tồn", IsDecimal = true });
            list.Add(xnt);

            var xntCt = new SqlReportDefinition
            {
                Code = SqlReportCode.StockInOutDetail,
                ShortCode = "XNT-CT",
                ReportIdPrefix = StockInOutDetailPrefix,
                DefaultTitle = "BÁO CÁO TỔNG HỢP XUẤT NHẬP TỒN CHI TIẾT",
                DefaultFileName = "BaoCaoTongHopXuatNhapTonChiTiet",
                Batch = 4,
                RequiresViewCostPermission = false
            };
            xntCt.FallbackParams.Add(SqlReportRegistry.MakeParam("@DKHOHANGID", "Kho", SqlReportParamControl.Lookup, "DKHOHANG", false));
            xntCt.Columns.Add(new SqlReportColumnMeta { ColumnName = "NHOM", HeaderText = "Nhóm hàng" });
            xntCt.Columns.Add(new SqlReportColumnMeta { ColumnName = "CODE", HeaderText = "Mã hàng" });
            xntCt.Columns.Add(new SqlReportColumnMeta { ColumnName = "NAME", HeaderText = "Tên hàng" });
            xntCt.Columns.Add(new SqlReportColumnMeta { ColumnName = "DVT", HeaderText = "ĐVT" });
            xntCt.Columns.Add(new SqlReportColumnMeta { ColumnName = "TONDAU", HeaderText = "Tồn đầu", IsDecimal = true });
            xntCt.Columns.Add(new SqlReportColumnMeta { ColumnName = "SLNHAPMUA", HeaderText = "Nhập mua", IsDecimal = true });
            xntCt.Columns.Add(new SqlReportColumnMeta { ColumnName = "SLNHAPDIEUCHINH", HeaderText = "Nhập điều chỉnh", IsDecimal = true });
            xntCt.Columns.Add(new SqlReportColumnMeta { ColumnName = "SLNHAPCHUYENKHO", HeaderText = "Nhập chuyển kho", IsDecimal = true });
            xntCt.Columns.Add(new SqlReportColumnMeta { ColumnName = "TONGNHAP", HeaderText = "Tổng nhập", IsDecimal = true });
            xntCt.Columns.Add(new SqlReportColumnMeta { ColumnName = "SLXUATBAN", HeaderText = "Xuất bán", IsDecimal = true });
            xntCt.Columns.Add(new SqlReportColumnMeta { ColumnName = "SLXUATVATTU", HeaderText = "Xuất vật tư", IsDecimal = true });
            xntCt.Columns.Add(new SqlReportColumnMeta { ColumnName = "SLXUATDIEUCHINH", HeaderText = "Xuất điều chỉnh", IsDecimal = true });
            xntCt.Columns.Add(new SqlReportColumnMeta { ColumnName = "SLXUATCHUYENKHO", HeaderText = "Xuất chuyển kho", IsDecimal = true });
            xntCt.Columns.Add(new SqlReportColumnMeta { ColumnName = "SLXUATKHAC", HeaderText = "Xuất khác", IsDecimal = true });
            xntCt.Columns.Add(new SqlReportColumnMeta { ColumnName = "TONGXUAT", HeaderText = "Tổng xuất", IsDecimal = true });
            xntCt.Columns.Add(new SqlReportColumnMeta { ColumnName = "TONKHO", HeaderText = "Tồn kho", IsDecimal = true });
            list.Add(xntCt);

            var theKho = new SqlReportDefinition
            {
                Code = SqlReportCode.StockCard,
                ShortCode = "THEKHO",
                ReportIdPrefix = StockCardPrefix,
                DefaultTitle = "THẺ KHO",
                DefaultFileName = "TheKho",
                Batch = 4,
                RequiresViewCostPermission = false
            };
            theKho.FallbackParams.Add(SqlReportRegistry.MakeParam("@FromDate", "Từ ngày", SqlReportParamControl.Date, "", true));
            theKho.FallbackParams.Add(SqlReportRegistry.MakeParam("@ToDate", "Đến ngày", SqlReportParamControl.Date, "", true));
            theKho.FallbackParams.Add(SqlReportRegistry.MakeParam("@DMATHANGID", "Mặt hàng", SqlReportParamControl.Lookup, "DMATHANG", true));
            theKho.FallbackParams.Add(SqlReportRegistry.MakeParam("@DKHOHANGID", "Kho", SqlReportParamControl.Lookup, "DKHOHANG", false));
            theKho.Columns.Add(new SqlReportColumnMeta { ColumnName = "MODE", HeaderText = "Mode", IsHidden = true });
            theKho.Columns.Add(new SqlReportColumnMeta { ColumnName = "SOPHIEU", HeaderText = "Số phiếu" });
            theKho.Columns.Add(new SqlReportColumnMeta { ColumnName = "NGAYTHANG", HeaderText = "Ngày tháng", IsDate = true });
            theKho.Columns.Add(new SqlReportColumnMeta { ColumnName = "DIENGIAI", HeaderText = "Diễn giải" });
            theKho.Columns.Add(new SqlReportColumnMeta { ColumnName = "SLNHAP", HeaderText = "SL nhập", IsDecimal = true });
            theKho.Columns.Add(new SqlReportColumnMeta { ColumnName = "SLXUAT", HeaderText = "SL xuất", IsDecimal = true });
            theKho.Columns.Add(new SqlReportColumnMeta { ColumnName = "SLTON", HeaderText = "SL tồn", IsDecimal = true });
            theKho.Columns.Add(new SqlReportColumnMeta { ColumnName = "GIANHAP", HeaderText = "Giá nhập", IsDecimal = true, IsHidden = true });
            theKho.Columns.Add(new SqlReportColumnMeta { ColumnName = "GIATRINHAP", HeaderText = "Giá trị nhập", IsDecimal = true, IsHidden = true });
            theKho.Columns.Add(new SqlReportColumnMeta { ColumnName = "GIAXUAT", HeaderText = "Giá xuất", IsDecimal = true, IsHidden = true });
            theKho.Columns.Add(new SqlReportColumnMeta { ColumnName = "GIATRIXUAT", HeaderText = "Giá trị xuất", IsDecimal = true, IsHidden = true });
            theKho.Columns.Add(new SqlReportColumnMeta { ColumnName = "GIATON", HeaderText = "Giá tồn", IsDecimal = true, IsHidden = true });
            theKho.Columns.Add(new SqlReportColumnMeta { ColumnName = "GIATRITON", HeaderText = "Giá trị tồn", IsDecimal = true, IsHidden = true });
            list.Add(theKho);

            var hsdTon = new SqlReportDefinition
            {
                Code = SqlReportCode.ExpiryInventoryStock,
                ShortCode = "HSD-TON",
                ReportIdPrefix = ExpiryInventoryStockPrefix,
                DefaultTitle = "BÁO CÁO HÀNG TỒN KHO CÓ HẠN DÙNG",
                DefaultFileName = "BaoCaoHangTonKhoCoHanDung",
                Batch = 4,
                RequiresViewCostPermission = false
            };
            hsdTon.FallbackParams.Add(SqlReportRegistry.MakeParam("@ToDate", "Tồn ngày", SqlReportParamControl.Date, "", true));
            hsdTon.FallbackParams.Add(SqlReportRegistry.MakeParam("@DKHOHANGID", "Kho", SqlReportParamControl.Lookup, "DKHOHANG", false));
            hsdTon.FallbackParams.Add(SqlReportRegistry.MakeParam("@DNHOMMATHANGID", "Nhóm hàng", SqlReportParamControl.Lookup, "DNHOMMATHANG", false));
            AddExpiryStockColumns(hsdTon.Columns);
            list.Add(hsdTon);

            var hsdHet = new SqlReportDefinition
            {
                Code = SqlReportCode.ExpiredStock,
                ShortCode = "HSD-HET",
                ReportIdPrefix = ExpiredStockPrefix,
                DefaultTitle = "BÁO CÁO HÀNG ĐÃ HẾT HẠN",
                DefaultFileName = "BaoCaoHangDaHetHan",
                Batch = 4,
                RequiresViewCostPermission = false
            };
            hsdHet.FallbackParams.Add(SqlReportRegistry.MakeParam("@ToDate", "Ngày hết hạn trước", SqlReportParamControl.Date, "", true));
            hsdHet.FallbackParams.Add(SqlReportRegistry.MakeParam("@DKHOHANGID", "Kho", SqlReportParamControl.Lookup, "DKHOHANG", false));
            hsdHet.FallbackParams.Add(SqlReportRegistry.MakeParam("@DNHOMMATHANGID", "Nhóm hàng", SqlReportParamControl.Lookup, "DNHOMMATHANG", false));
            AddExpiryStockColumns(hsdHet.Columns);
            list.Add(hsdHet);

            var hsdTheo = new SqlReportDefinition
            {
                Code = SqlReportCode.StockByExpiry,
                ShortCode = "HSD-THEO",
                ReportIdPrefix = StockByExpiryPrefix,
                DefaultTitle = "BÁO CÁO THEO HẠN DÙNG",
                DefaultFileName = "BaoCaoTheoHanDung",
                Batch = 4,
                RequiresViewCostPermission = false
            };
            hsdTheo.FallbackParams.Add(SqlReportRegistry.MakeParam("@FromDate", "Hạn sử dụng từ", SqlReportParamControl.Date, "", true));
            hsdTheo.FallbackParams.Add(SqlReportRegistry.MakeParam("@ToDate", "Hạn sử dụng đến", SqlReportParamControl.Date, "", true));
            hsdTheo.FallbackParams.Add(SqlReportRegistry.MakeParam("@DKHOHANGID", "Kho", SqlReportParamControl.Lookup, "DKHOHANG", false));
            hsdTheo.FallbackParams.Add(SqlReportRegistry.MakeParam("@DNHOMMATHANGID", "Nhóm hàng", SqlReportParamControl.Lookup, "DNHOMMATHANG", false));
            AddExpiryStockColumns(hsdTheo.Columns);
            list.Add(hsdTheo);
        }

        private static void AddExpiryStockColumns(List<SqlReportColumnMeta> cols)
        {
            cols.Add(new SqlReportColumnMeta { ColumnName = "NHOMHANG", HeaderText = "Nhóm hàng" });
            cols.Add(new SqlReportColumnMeta { ColumnName = "MAHANG", HeaderText = "Mã hàng" });
            cols.Add(new SqlReportColumnMeta { ColumnName = "TENHANG", HeaderText = "Tên hàng" });
            cols.Add(new SqlReportColumnMeta { ColumnName = "DVT", HeaderText = "ĐVT" });
            cols.Add(new SqlReportColumnMeta { ColumnName = "TON", HeaderText = "Tồn kho", IsDecimal = true });
            cols.Add(new SqlReportColumnMeta { ColumnName = "HANSUDUNG", HeaderText = "Hạn sử dụng", IsDate = true });
        }
    }
}
