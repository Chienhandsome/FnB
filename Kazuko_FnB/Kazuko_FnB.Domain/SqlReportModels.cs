using System;
using System.Collections.Generic;
using System.Data;

namespace Kazuko_FnB.Domain
{
    /// <summary>Mã nội bộ các báo cáo SQL triển khai theo đợt (B1: công nợ &amp; tồn quỹ; B2: báo cáo quản trị).</summary>
    public enum SqlReportCode
    {
        None = 0,
        CustomerDebtPeriod = 1,          // CN-KH-KY (3277f782)
        SupplierDebtPeriod = 2,          // CN-NCC-KY (0fa7c207)
        CustomerDebtReconcile = 3,       // DC-KH (46022918)
        SupplierDebtReconcile = 4,       // DC-NCC (0d555613)
        CustomerDebtSummary = 5,         // TH-KH (2fec6d44)
        SupplierDebtSummary = 6,         // TH-NCC (14b4bc7d)
        CashFundBalance = 7,             // TONQUY (4c7c3a16)
        GrossProfitSummaryByCost = 8,    // LG-TH-VON (3063bf7d)
        GrossProfitSummaryByBuyPrice = 9,// LG-TH-NHAP (24236ec6)
        GrossProfitDetailByCost = 10,    // LG-CT-VON (ae8442a0)
        GrossProfitDetailByBuyPrice = 11,// LG-CT-NHAP (af533035)
        Top20BestSellingItems = 12,      // TOP20 (dea509ea)
        SalesSituationAnalysis = 13,     // PHANTICH (43bddb35)
        SalesByHour = 14,                // THEOGIO (36309424)
        SalesDetailByDay = 15,           // CT-NGAY (f5321aa7)
        SalesDetailByInvoice = 16,       // CT-HD (dd8dbc0c)
        RevenueByItemType = 17,          // LOAIDO (5a167ba4)
        MonthlySalesValue = 18,          // THANG-GT (b36b6d81)
        MonthlySalesQuantity = 19,       // THANG-SL (b1c4dfb1)
        ChartSalesByGroup = 20,          // BD-NHOM (5870b82b)
        ChartRevenueByDayInMonth = 21,   // BD-NGAY (7c69ef99)
        ChartRevenueByMonthInYear = 22,  // BD-THANG (0dd3d9b7)
        ChartSalesByEmployee = 23,       // BD-NV (12ef0b05)
        InventoryStock = 24,             // TONKHO (4b5b6d54)
        StockInOutSummary = 25,          // XNT (cc7ff016)
        StockInOutDetail = 26,           // XNT-CT (dc1361e9)
        StockCard = 27,                  // THEKHO (e3689095)
        ExpiryInventoryStock = 28,       // HSD-TON (04b53620)
        ExpiredStock = 29,               // HSD-HET (bea7422c)
        StockByExpiry = 30,              // HSD-THEO (791e3b0d)
        ProductFormula = 31,             // DINHLUONG (84e983b5)
        SystemPermissionDetail = 32      // PHANQUYEN (8df4e25d)
    }

    /// <summary>Kiểu điều khiển tham số lọc đọc từ SREPORT.PARAMS.</summary>
    public enum SqlReportParamControl
    {
        Date = 0,
        Lookup = 1,
        Int = 2,
        Checkbox = 3,
        Text = 4
    }

    /// <summary>Định nghĩa một tham số lọc trong SREPORT.PARAMS.</summary>
    public sealed class SqlReportParamDefinition
    {
        public string Name { get; set; }
        public string Label { get; set; }
        public SqlReportParamControl ControlType { get; set; }
        public string LookupTable { get; set; }
        public bool MustInput { get; set; }

        public SqlReportParamDefinition Clone()
        {
            return new SqlReportParamDefinition
            {
                Name = Name,
                Label = Label,
                ControlType = ControlType,
                LookupTable = LookupTable,
                MustInput = MustInput
            };
        }
    }

    /// <summary>Mục chọn trong combo LOOKUP của màn báo cáo SQL.</summary>
    public sealed class SqlReportLookupItem
    {
        public string Id { get; set; }
        public string Name { get; set; }

        public override string ToString()
        {
            return Name ?? "";
        }
    }

    /// <summary>Mô tả cột hiển thị trên lưới DataGridView (dữ liệu Table0 vẫn giữ nguyên tên cột SQL gốc).</summary>
    public sealed class SqlReportColumnMeta
    {
        public string ColumnName { get; set; }
        public string HeaderText { get; set; }
        public bool IsDecimal { get; set; }
        public bool IsDate { get; set; }
        public bool IsDateTime { get; set; }
        public bool IsHidden { get; set; }
        public bool ExcludeFromGrid { get; set; }
    }

    /// <summary>Khai báo một báo cáo SQL đã triển khai trong hệ thống.</summary>
    public sealed class SqlReportDefinition
    {
        public SqlReportDefinition()
        {
            FallbackParams = new List<SqlReportParamDefinition>();
            Columns = new List<SqlReportColumnMeta>();
        }

        public SqlReportCode Code { get; set; }
        public string ShortCode { get; set; }
        public string ReportIdPrefix { get; set; }
        public string DefaultTitle { get; set; }
        public string DefaultFileName { get; set; }
        public string ScreenNote { get; set; }
        public int Batch { get; set; }
        public bool RequiresViewCostPermission { get; set; }
        public List<SqlReportParamDefinition> FallbackParams { get; private set; }
        public List<SqlReportColumnMeta> Columns { get; private set; }
    }

    /// <summary>Thông tin báo cáo đọc từ bảng SREPORT (chỉ đọc).</summary>
    public sealed class SqlReportMetadata
    {
        public SqlReportMetadata()
        {
            Parameters = new List<SqlReportParamDefinition>();
        }

        public string ReportId { get; set; }
        public string ReportName { get; set; }
        public string LastTemplateId { get; set; }
        public string ParamsXml { get; set; }
        public SqlReportCode Code { get; set; }
        public List<SqlReportParamDefinition> Parameters { get; private set; }
    }

    /// <summary>Tham số đầu vào để thực thi một báo cáo SQL.</summary>
    public sealed class SqlReportRequest
    {
        public SqlReportRequest()
        {
            ParamValues = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            ParamDisplayTexts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        public string ReportId { get; set; }
        public SqlReportCode Code { get; set; }
        public string ReportTitle { get; set; }
        public Dictionary<string, object> ParamValues { get; private set; }
        public Dictionary<string, string> ParamDisplayTexts { get; private set; }
    }

    /// <summary>Kết quả thực thi một báo cáo SQL: DataTable tên "Table0" (và Table1.. nếu nhiều bảng) có đúng tên cột SQL gốc.</summary>
    public sealed class SqlReportResult : IDisposable
    {
        public SqlReportResult()
        {
            Columns = new List<SqlReportColumnMeta>();
            ExtraTables = new List<DataTable>();
            PositionalReportParams = new Dictionary<int, object>();
        }

        public string ReportId { get; set; }
        public SqlReportCode Code { get; set; }
        public string ReportTitle { get; set; }
        public DataTable Table { get; set; }
        public List<DataTable> ExtraTables { get; private set; }
        public Dictionary<int, object> PositionalReportParams { get; private set; }
        public List<SqlReportColumnMeta> Columns { get; set; }
        public bool AccessDenied { get; set; }
        public string ErrorMessage { get; set; }

        public void Dispose()
        {
            if (Table != null)
            {
                Table.Dispose();
                Table = null;
            }
            if (ExtraTables != null)
            {
                for (int i = 0; i < ExtraTables.Count; i++)
                {
                    if (ExtraTables[i] != null)
                        ExtraTables[i].Dispose();
                }
                ExtraTables.Clear();
            }
        }
    }

    /// <summary>Tổng hợp số liệu dùng cho AfterGetData của báo cáo Đối chiếu công nợ (KH / NCC).</summary>
    public sealed class DebtReconcileAggregates
    {
        public decimal OpeningBuy { get; set; }
        public decimal PeriodBuy { get; set; }
        public decimal OpeningPaid { get; set; }
        public decimal ClosingBuy { get; set; }
        public decimal ClosingPaid { get; set; }
    }

    /// <summary>Hai thành phần tồn đầu kỳ đọc từ DB cho AfterGetData của Báo cáo tồn quỹ.</summary>
    public sealed class CashFundOpeningRaw
    {
        public decimal VoucherOpening { get; set; }
        public decimal OrderOpening { get; set; }
    }

    /// <summary>Bảng đăng ký các báo cáo SQL (B1: công nợ &amp; tồn quỹ; B2: quản trị) theo tiền tố SREPORT.ID.</summary>
    public static class SqlReportRegistry
    {
        public const string CustomerDebtPeriodPrefix = "3277f782";
        public const string SupplierDebtPeriodPrefix = "0fa7c207";
        public const string CustomerDebtReconcilePrefix = "46022918";
        public const string SupplierDebtReconcilePrefix = "0d555613";
        public const string CustomerDebtSummaryPrefix = "2fec6d44";
        public const string SupplierDebtSummaryPrefix = "14b4bc7d";
        public const string CashFundBalancePrefix = "4c7c3a16";

        public const string GrossProfitSummaryByCostPrefix = "3063bf7d";
        public const string GrossProfitSummaryByBuyPricePrefix = "24236ec6";
        public const string GrossProfitDetailByCostPrefix = "ae8442a0";
        public const string GrossProfitDetailByBuyPricePrefix = "af533035";
        public const string Top20BestSellingItemsPrefix = "dea509ea";
        public const string SalesSituationAnalysisPrefix = "43bddb35";
        public const string SalesByHourPrefix = "36309424";

        public const string AllLookupLabel = "Tất cả";
        public const string NoViewCostPermissionMessage = "Bạn không có quyền xem giá nhập";

        private static readonly List<SqlReportDefinition> Definitions = BuildDefinitions();

        public static IList<SqlReportDefinition> AllDefinitions
        {
            get { return Definitions.AsReadOnly(); }
        }

        public static List<SqlReportDefinition> GetByBatch(int batch)
        {
            var result = new List<SqlReportDefinition>();
            for (int i = 0; i < Definitions.Count; i++)
            {
                if (Definitions[i].Batch == batch)
                    result.Add(Definitions[i]);
            }
            return result;
        }

        public static bool IsImplemented(string reportId)
        {
            SqlReportDefinition def;
            return TryResolve(reportId, out def);
        }

        public static bool TryResolve(string reportId, out SqlReportDefinition definition)
        {
            definition = null;
            if (string.IsNullOrWhiteSpace(reportId))
                return false;
            string trimmed = reportId.Trim();
            for (int i = 0; i < Definitions.Count; i++)
            {
                if (trimmed.StartsWith(Definitions[i].ReportIdPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    definition = Definitions[i];
                    return true;
                }
            }
            return false;
        }

        public static SqlReportDefinition GetByCode(SqlReportCode code)
        {
            for (int i = 0; i < Definitions.Count; i++)
            {
                if (Definitions[i].Code == code)
                    return Definitions[i];
            }
            return null;
        }

        private static List<SqlReportDefinition> BuildDefinitions()
        {
            var list = new List<SqlReportDefinition>();

            var cnKh = new SqlReportDefinition
            {
                Code = SqlReportCode.CustomerDebtPeriod,
                ShortCode = "CN-KH-KY",
                ReportIdPrefix = CustomerDebtPeriodPrefix,
                DefaultTitle = "BÁO CÁO CÔNG NỢ KHÁCH HÀNG",
                DefaultFileName = "BaoCaoCongNoKhachHang"
            };
            cnKh.FallbackParams.Add(MakeParam("@FromDate", "Từ ngày", SqlReportParamControl.Date, "", true));
            cnKh.FallbackParams.Add(MakeParam("@ToDate", "Đến ngày", SqlReportParamControl.Date, "", true));
            cnKh.FallbackParams.Add(MakeParam("@DNHOMKHACHID", "Nhóm khách hàng", SqlReportParamControl.Lookup, "DNHOMKHACHHANG", false));
            AddDebtPeriodColumns(cnKh.Columns, "Mã khách", "Tên khách hàng", "Nhóm khách");
            list.Add(cnKh);

            var cnNcc = new SqlReportDefinition
            {
                Code = SqlReportCode.SupplierDebtPeriod,
                ShortCode = "CN-NCC-KY",
                ReportIdPrefix = SupplierDebtPeriodPrefix,
                DefaultTitle = "BÁO CÁO CÔNG NỢ NHÀ CUNG CẤP",
                DefaultFileName = "BaoCaoCongNoNhaCungCap"
            };
            cnNcc.FallbackParams.Add(MakeParam("@FromDate", "Từ ngày", SqlReportParamControl.Date, "", true));
            cnNcc.FallbackParams.Add(MakeParam("@ToDate", "Đến ngày", SqlReportParamControl.Date, "", true));
            cnNcc.FallbackParams.Add(MakeParam("@DNHOMKHACHID", "Nhóm nhà cung cấp", SqlReportParamControl.Lookup, "DNHOMNHACUNGCAP", false));
            AddDebtPeriodColumns(cnNcc.Columns, "Mã NCC", "Tên nhà cung cấp", "Nhóm NCC");
            list.Add(cnNcc);

            var dcKh = new SqlReportDefinition
            {
                Code = SqlReportCode.CustomerDebtReconcile,
                ShortCode = "DC-KH",
                ReportIdPrefix = CustomerDebtReconcilePrefix,
                DefaultTitle = "ĐỐI CHIẾU CÔNG NỢ KHÁCH HÀNG",
                DefaultFileName = "DoiChieuCongNoKhachHang"
            };
            dcKh.FallbackParams.Add(MakeParam("@FromDate", "Từ ngày", SqlReportParamControl.Date, "", true));
            dcKh.FallbackParams.Add(MakeParam("@ToDate", "Đến ngày", SqlReportParamControl.Date, "", true));
            dcKh.FallbackParams.Add(MakeParam("@DKHACHHANGID", "Khách hàng", SqlReportParamControl.Lookup, "DKHACHHANG", true));
            AddReconcileColumns(dcKh.Columns, true);
            list.Add(dcKh);

            var dcNcc = new SqlReportDefinition
            {
                Code = SqlReportCode.SupplierDebtReconcile,
                ShortCode = "DC-NCC",
                ReportIdPrefix = SupplierDebtReconcilePrefix,
                DefaultTitle = "ĐỐI CHIẾU CÔNG NỢ NHÀ CUNG CẤP",
                DefaultFileName = "DoiChieuCongNoNhaCungCap"
            };
            dcNcc.FallbackParams.Add(MakeParam("@FromDate", "Từ ngày", SqlReportParamControl.Date, "", true));
            dcNcc.FallbackParams.Add(MakeParam("@ToDate", "Đến ngày", SqlReportParamControl.Date, "", true));
            dcNcc.FallbackParams.Add(MakeParam("@DNHACUNGCAPID", "Nhà cung cấp", SqlReportParamControl.Lookup, "DNHACUNGCAP", true));
            AddReconcileColumns(dcNcc.Columns, false);
            list.Add(dcNcc);

            var thKh = new SqlReportDefinition
            {
                Code = SqlReportCode.CustomerDebtSummary,
                ShortCode = "TH-KH",
                ReportIdPrefix = CustomerDebtSummaryPrefix,
                DefaultTitle = "TỔNG HỢP CÔNG NỢ KHÁCH HÀNG",
                DefaultFileName = "TongHopCongNoKhachHang"
            };
            thKh.FallbackParams.Add(MakeParam("@DNHOMKHACHID", "Nhóm khách hàng", SqlReportParamControl.Lookup, "DNHOMKHACHHANG", false));
            AddDebtSummaryColumns(thKh.Columns, "Nhóm khách", "Mã khách", "Tên khách hàng");
            list.Add(thKh);

            var thNcc = new SqlReportDefinition
            {
                Code = SqlReportCode.SupplierDebtSummary,
                ShortCode = "TH-NCC",
                ReportIdPrefix = SupplierDebtSummaryPrefix,
                DefaultTitle = "TỔNG HỢP CÔNG NỢ NHÀ CUNG CẤP",
                DefaultFileName = "TongHopCongNoNhaCungCap"
            };
            thNcc.FallbackParams.Add(MakeParam("@DNHOMNHACUNGCAPID", "Nhóm nhà cung cấp", SqlReportParamControl.Lookup, "DNHOMNHACUNGCAP", false));
            AddDebtSummaryColumns(thNcc.Columns, "Nhóm NCC", "Mã NCC", "Tên nhà cung cấp");
            list.Add(thNcc);

            var tonQuy = new SqlReportDefinition
            {
                Code = SqlReportCode.CashFundBalance,
                ShortCode = "TONQUY",
                ReportIdPrefix = CashFundBalancePrefix,
                DefaultTitle = "BÁO CÁO TỒN QUỸ",
                DefaultFileName = "BaoCaoTonQuy",
                ScreenNote = "Lưu ý (Q3): Báo cáo giữ nguyên công thức app gốc (phiếu xuất trả NCC trong kỳ tính cột Thu, tồn đầu kỳ tính trừ)."
            };
            tonQuy.FallbackParams.Add(MakeParam("@FromDate", "Từ ngày", SqlReportParamControl.Date, "", true));
            tonQuy.FallbackParams.Add(MakeParam("@ToDate", "Đến ngày", SqlReportParamControl.Date, "", true));
            tonQuy.FallbackParams.Add(MakeParam("@DLOAIQUYID", "Loại quỹ", SqlReportParamControl.Lookup, "DLOAIQUY", false));
            tonQuy.FallbackParams.Add(MakeParam("@DNGANHANGID", "Tài khoản ngân hàng", SqlReportParamControl.Lookup, "DTAIKHOANNGANHANG", false));
            tonQuy.Columns.Add(new SqlReportColumnMeta { ColumnName = "LOAI", HeaderText = "Loại", IsHidden = true });
            tonQuy.Columns.Add(new SqlReportColumnMeta { ColumnName = "NGAY", HeaderText = "Ngày", IsDate = true });
            tonQuy.Columns.Add(new SqlReportColumnMeta { ColumnName = "SOPHIEU", HeaderText = "Số phiếu" });
            tonQuy.Columns.Add(new SqlReportColumnMeta { ColumnName = "DIENGIAI", HeaderText = "Diễn giải" });
            tonQuy.Columns.Add(new SqlReportColumnMeta { ColumnName = "THOIGIAN", HeaderText = "Thời gian", IsDateTime = true });
            tonQuy.Columns.Add(new SqlReportColumnMeta { ColumnName = "TAOBOI", HeaderText = "Tạo bởi" });
            tonQuy.Columns.Add(new SqlReportColumnMeta { ColumnName = "THU", HeaderText = "Thu", IsDecimal = true });
            tonQuy.Columns.Add(new SqlReportColumnMeta { ColumnName = "CHI", HeaderText = "Chi", IsDecimal = true });
            tonQuy.Columns.Add(new SqlReportColumnMeta { ColumnName = "TON", HeaderText = "Tồn", IsDecimal = true });
            list.Add(tonQuy);

            for (int i = 0; i < list.Count; i++)
                list[i].Batch = 1;
            SqlReportB2Definitions.AppendTo(list);
            SqlReportB3Definitions.AppendTo(list);
            SqlReportB4Definitions.AppendTo(list);
            SqlReportB7Definitions.AppendTo(list);

            return list;
        }

        internal static SqlReportParamDefinition MakeParam(string name, string label, SqlReportParamControl ctrl, string table, bool mustInput)
        {
            return new SqlReportParamDefinition
            {
                Name = name,
                Label = label,
                ControlType = ctrl,
                LookupTable = table,
                MustInput = mustInput
            };
        }

        private static void AddDebtPeriodColumns(List<SqlReportColumnMeta> cols, string codeHeader, string nameHeader, string groupHeader)
        {
            cols.Add(new SqlReportColumnMeta { ColumnName = "ID", HeaderText = "ID", IsHidden = true });
            cols.Add(new SqlReportColumnMeta { ColumnName = "NHOMKHACH", HeaderText = groupHeader });
            cols.Add(new SqlReportColumnMeta { ColumnName = "MAKHACH", HeaderText = codeHeader });
            cols.Add(new SqlReportColumnMeta { ColumnName = "TENKHACH", HeaderText = nameHeader });
            cols.Add(new SqlReportColumnMeta { ColumnName = "DIACHI", HeaderText = "Địa chỉ" });
            cols.Add(new SqlReportColumnMeta { ColumnName = "DIENTHOAI", HeaderText = "Điện thoại" });
            cols.Add(new SqlReportColumnMeta { ColumnName = "EMAIL", HeaderText = "Email" });
            cols.Add(new SqlReportColumnMeta { ColumnName = "NODAU", HeaderText = "Nợ đầu", IsDecimal = true });
            cols.Add(new SqlReportColumnMeta { ColumnName = "MUA", HeaderText = "Mua", IsDecimal = true });
            cols.Add(new SqlReportColumnMeta { ColumnName = "THANHTOAN", HeaderText = "Thanh toán", IsDecimal = true });
            cols.Add(new SqlReportColumnMeta { ColumnName = "NOCUOI", HeaderText = "Nợ cuối", IsDecimal = true });
        }

        private static void AddDebtSummaryColumns(List<SqlReportColumnMeta> cols, string groupHeader, string codeHeader, string nameHeader)
        {
            cols.Add(new SqlReportColumnMeta { ColumnName = "NHOMKHACH", HeaderText = groupHeader });
            cols.Add(new SqlReportColumnMeta { ColumnName = "MAKHACH", HeaderText = codeHeader });
            cols.Add(new SqlReportColumnMeta { ColumnName = "TENKHACH", HeaderText = nameHeader });
            cols.Add(new SqlReportColumnMeta { ColumnName = "DIACHI", HeaderText = "Địa chỉ" });
            cols.Add(new SqlReportColumnMeta { ColumnName = "DIENTHOAI", HeaderText = "Điện thoại" });
            cols.Add(new SqlReportColumnMeta { ColumnName = "EMAIL", HeaderText = "Email" });
            cols.Add(new SqlReportColumnMeta { ColumnName = "TONGNO", HeaderText = "Tổng nợ", IsDecimal = true });
        }

        private static void AddReconcileColumns(List<SqlReportColumnMeta> cols, bool hasDiscountRate)
        {
            cols.Add(new SqlReportColumnMeta { ColumnName = "LOAI", HeaderText = "Loại", IsHidden = true });
            cols.Add(new SqlReportColumnMeta { ColumnName = "NGAY", HeaderText = "Ngày", IsDate = true });
            cols.Add(new SqlReportColumnMeta { ColumnName = "SO", HeaderText = "Số phiếu" });
            cols.Add(new SqlReportColumnMeta { ColumnName = "MAHANG", HeaderText = "Mã hàng" });
            cols.Add(new SqlReportColumnMeta { ColumnName = "TENHANG", HeaderText = "Nội dung / Mặt hàng" });
            cols.Add(new SqlReportColumnMeta { ColumnName = "DVT", HeaderText = "ĐVT" });
            cols.Add(new SqlReportColumnMeta { ColumnName = "SOLUONG", HeaderText = "Số lượng", IsDecimal = true });
            cols.Add(new SqlReportColumnMeta { ColumnName = "DONGIA", HeaderText = "Đơn giá", IsDecimal = true });
            if (hasDiscountRate)
                cols.Add(new SqlReportColumnMeta { ColumnName = "TILEGIAMGIA", HeaderText = "% Giảm", IsDecimal = true });
            cols.Add(new SqlReportColumnMeta { ColumnName = "THANHTIEN", HeaderText = "Thành tiền", IsDecimal = true });
            cols.Add(new SqlReportColumnMeta { ColumnName = "TONGCONG", HeaderText = "Tổng cộng", IsDecimal = true });
            cols.Add(new SqlReportColumnMeta { ColumnName = "THANHTOAN", HeaderText = "Thanh toán", IsDecimal = true });
            cols.Add(new SqlReportColumnMeta { ColumnName = "THU", HeaderText = "Thu", IsDecimal = true });
            cols.Add(new SqlReportColumnMeta { ColumnName = "CHI", HeaderText = "Chi", IsDecimal = true });
        }
    }
}
