using System;
using System.Collections.Generic;
using System.Data;

namespace Kazuko_FnB.Domain
{
    /// <summary>Thông tin khai báo một báo cáo tự sinh đã nối menu.</summary>
    public sealed class AutoReportEntry
    {
        public string ReportIdPrefix { get; set; }
        public string DefaultTitle { get; set; }
        public int Batch { get; set; }
        public bool ApplyCostVisibility { get; set; }
        public string ScreenNote { get; set; }
    }

    /// <summary>Bảng đăng ký các báo cáo tự sinh đã triển khai theo tiền tố 8 ký tự của SREPORT.ID (đợt B5 bán hàng, B6 kho).</summary>
    public static partial class AutoReportRegistry
    {
        public const string AllLookupLabel = "Tất cả";

        public const string SalesSummaryByDayPrefix = "e618e79e";
        public const string ItemSummaryByDayPrefix = "fe3d424e";
        public const string UnpaidRevenueSummaryPrefix = "be2fae41";
        public const string SalesReportByDayPrefix = "d6cb9177";

        public const string SalesSummaryByEmployeePrefix = "c2d91a51";
        public const string ItemSummaryByEmployeePrefix = "dfc0b19b";
        public const string SalesReportByEmployeePrefix = "884275a8";

        public const string SalesSummaryByAreaPrefix = "c16c5634";
        public const string SalesSummaryByTablePrefix = "78bea6a7";
        public const string InvoiceListByAreaPrefix = "73df4d41";
        public const string InvoiceListByTablePrefix = "829f8cd4";
        public const string ItemSummaryByAreaPrefix = "6e6f752a";
        public const string ItemSummaryByTablePrefix = "52f9eb05";
        public const string SalesSummaryByDisplayGroupPrefix = "e823e37d";
        public const string InvoiceListByDisplayGroupPrefix = "c92e213d";
        public const string ItemSummaryByDisplayGroupPrefix = "0ce4bafd";

        public const string SalesSummaryByCashierPrefix = "2023666a";
        public const string SalesReportByCashierPrefix = "7866832c";
        public const string ItemSummaryByCashierPrefix = "1748f494";

        public const string ItemSummaryByCustomerPrefix = "28671197";
        public const string SalesSummaryByCustomerPrefix = "a2f952ff";
        public const string SalesReportByCustomerPrefix = "13ea9445";

        public const string SalesCommissionByNvkdPrefix = "aa5ccc8d";
        public const string PromotionItemDetailPrefix = "07005fb8";

        private static readonly List<AutoReportEntry> Entries = BuildEntries();

        public static IList<AutoReportEntry> AllEntries
        {
            get { return Entries.AsReadOnly(); }
        }

        public static List<AutoReportEntry> GetByBatch(int batch)
        {
            var result = new List<AutoReportEntry>();
            for (int i = 0; i < Entries.Count; i++)
            {
                if (Entries[i].Batch == batch)
                    result.Add(Entries[i]);
            }
            return result;
        }

        public static bool IsImplemented(string reportId)
        {
            AutoReportEntry entry;
            return TryResolve(reportId, out entry);
        }

        public static bool TryResolve(string reportId, out AutoReportEntry entry)
        {
            entry = null;
            if (string.IsNullOrWhiteSpace(reportId))
                return false;
            string trimmed = reportId.Trim();
            for (int i = 0; i < Entries.Count; i++)
            {
                if (trimmed.StartsWith(Entries[i].ReportIdPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    entry = Entries[i];
                    return true;
                }
            }
            return false;
        }

        private static List<AutoReportEntry> BuildEntries()
        {
            var list = new List<AutoReportEntry>
            {
                Make(SalesSummaryByDayPrefix, "TỔNG HỢP BÁN HÀNG THEO NGÀY", 5),
                Make(ItemSummaryByDayPrefix, "TỔNG HỢP MẶT HÀNG BÁN THEO NGÀY", 5),
                Make(UnpaidRevenueSummaryPrefix, "TỔNG HỢP DOANH THU CHƯA THANH TOÁN", 5),
                Make(SalesReportByDayPrefix, "BÁO CÁO BÁN HÀNG THEO NGÀY", 5),

                Make(SalesSummaryByEmployeePrefix, "TỔNG HỢP BÁN THEO NHÂN VIÊN", 5),
                Make(ItemSummaryByEmployeePrefix, "TỔNG HỢP MẶT HÀNG BÁN THEO NHÂN VIÊN", 5),
                Make(SalesReportByEmployeePrefix, "BÁO CÁO BÁN HÀNG THEO NHÂN VIÊN", 5),

                Make(SalesSummaryByAreaPrefix, "TỔNG HỢP BÁN HÀNG THEO KHU VỰC", 5),
                Make(SalesSummaryByTablePrefix, "TỔNG HỢP BÁN HÀNG THEO BÀN PHÒNG", 5),
                Make(InvoiceListByAreaPrefix, "DANH SÁCH HÓA ĐƠN THEO KHU VỰC", 5),
                Make(InvoiceListByTablePrefix, "DANH SÁCH HÓA ĐƠN THEO BÀN", 5),
                Make(ItemSummaryByAreaPrefix, "TỔNG HỢP MẶT HÀNG BÁN THEO KHU VỰC", 5),
                Make(ItemSummaryByTablePrefix, "TỔNG HỢP MẶT HÀNG BÁN THEO BÀN", 5),
                Make(SalesSummaryByDisplayGroupPrefix, "TỔNG HỢP BÁN HÀNG THEO NHÓM HIỂN THỊ", 5),
                Make(InvoiceListByDisplayGroupPrefix, "DANH SÁCH HÓA ĐƠN THEO NHÓM HIỂN THỊ", 5),
                Make(ItemSummaryByDisplayGroupPrefix, "TỔNG HỢP MẶT HÀNG BÁN THEO NHÓM HIỂN THỊ", 5),

                Make(SalesSummaryByCashierPrefix, "TỔNG HỢP BÁN THEO THU NGÂN", 5),
                Make(SalesReportByCashierPrefix, "BÁO CÁO BÁN HÀNG THEO THU NGÂN", 5),
                Make(ItemSummaryByCashierPrefix, "TỔNG HỢP MẶT HÀNG BÁN THEO THU NGÂN", 5),

                Make(ItemSummaryByCustomerPrefix, "TỔNG HỢP MẶT HÀNG BÁN THEO KHÁCH HÀNG", 5),
                Make(SalesSummaryByCustomerPrefix, "TỔNG HỢP BÁN THEO KHÁCH HÀNG", 5),
                Make(SalesReportByCustomerPrefix, "BÁO CÁO BÁN HÀNG THEO KHÁCH HÀNG", 5),

                Make(SalesCommissionByNvkdPrefix, "TỔNG HỢP HOA HỒNG THEO NVKD", 5),
                Make(PromotionItemDetailPrefix, "BÁO CÁO CHI TIẾT HÀNG KHUYẾN MẠI", 5)
            };
            AddB6Entries(list);
            AddB7Entries(list);
            return list;
        }

        private static AutoReportEntry Make(string prefix, string title, int batch, bool applyCostVisibility = false, string screenNote = null)
        {
            return new AutoReportEntry
            {
                ReportIdPrefix = prefix,
                DefaultTitle = title,
                Batch = batch,
                ApplyCostVisibility = applyCostVisibility,
                ScreenNote = screenNote ?? ""
            };
        }
    }

    /// <summary>Metadata một bảng đọc từ STABLEDESC.</summary>
    public sealed class AutoReportTableMeta
    {
        public string Id { get; set; }
        public string Name { get; set; }
    }

    /// <summary>Metadata một cột đọc từ SCOLUMN.</summary>
    public sealed class AutoReportColumnMeta
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Caption { get; set; }
        public string TableDescId { get; set; }
        public string RefTableId { get; set; }
        public string Format { get; set; }
    }

    /// <summary>Danh mục bảng (STABLEDESC) và cột (SCOLUMN) dùng làm đầu vào thuần cho hàm dựng SQL.</summary>
    public sealed class AutoReportSchemaCatalog
    {
        public AutoReportSchemaCatalog()
        {
            TablesById = new Dictionary<string, AutoReportTableMeta>(StringComparer.OrdinalIgnoreCase);
            ColumnsById = new Dictionary<string, AutoReportColumnMeta>(StringComparer.OrdinalIgnoreCase);
        }

        public Dictionary<string, AutoReportTableMeta> TablesById { get; private set; }
        public Dictionary<string, AutoReportColumnMeta> ColumnsById { get; private set; }

        public string GetTableName(string tableDescId)
        {
            if (string.IsNullOrWhiteSpace(tableDescId))
                return "";
            AutoReportTableMeta meta;
            if (TablesById.TryGetValue(tableDescId.Trim(), out meta) && meta != null)
                return (meta.Name ?? "").Trim().ToUpperInvariant();
            return "";
        }

        public AutoReportColumnMeta GetColumn(string colId)
        {
            if (string.IsNullOrWhiteSpace(colId))
                return null;
            AutoReportColumnMeta meta;
            return ColumnsById.TryGetValue(colId.Trim(), out meta) ? meta : null;
        }
    }

    /// <summary>Một dòng cấu hình cột trong XML SREPORT.MASTERVIEW.</summary>
    public sealed class AutoReportMasterField
    {
        public bool Checked { get; set; }
        public string ColId { get; set; }
        public string TableId { get; set; }
        public string Total { get; set; }
        public string Sort { get; set; }
        public string Condition { get; set; }
        public string Replace { get; set; }
        public string Caption { get; set; }
        public string ParentId { get; set; }
        public bool CustomField { get; set; }
        public string Alias { get; set; }
        public int OrderIndex { get; set; }
    }

    /// <summary>Một ô lọc đọc từ XML SREPORT.FILTERCONFIG.</summary>
    public sealed class AutoReportFilterConfigItem
    {
        public string Name { get; set; }
        public string ColId { get; set; }
        public string SortOrder { get; set; }
        public string DefaultValue { get; set; }
        public int OrderIndex { get; set; }
    }

    /// <summary>Một cột hiển thị đọc từ XML SREPORTTEMPLATE.CONFIG.</summary>
    public sealed class AutoReportTemplateColumn
    {
        public string DataField { get; set; }
        public string OriginalDataField { get; set; }
        public string Cot { get; set; }
        public string Caption { get; set; }
        public int HienThi { get; set; }
        public int Index { get; set; }
        public int Width { get; set; }
        public int Nhom1 { get; set; }
        public int Nhom2 { get; set; }
        public int TongNhom1 { get; set; }
        public int TongNhom2 { get; set; }
        public int TongCong { get; set; }
        public string ControlType { get; set; }
        public string Format { get; set; }
        public int OrderIndex { get; set; }

        public AutoReportTemplateColumn CloneWithDataField(string resolvedDataField)
        {
            return new AutoReportTemplateColumn
            {
                DataField = resolvedDataField,
                OriginalDataField = string.IsNullOrWhiteSpace(OriginalDataField) ? DataField : OriginalDataField,
                Cot = Cot,
                Caption = Caption,
                HienThi = HienThi,
                Index = Index,
                Width = Width,
                Nhom1 = Nhom1,
                Nhom2 = Nhom2,
                TongNhom1 = TongNhom1,
                TongNhom2 = TongNhom2,
                TongCong = TongCong,
                ControlType = ControlType,
                Format = Format,
                OrderIndex = OrderIndex
            };
        }

        public string DisplayCaption
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(Caption))
                    return Caption.Trim();
                if (!string.IsNullOrWhiteSpace(Cot))
                    return Cot.Trim();
                return (DataField ?? "").Trim();
            }
        }

        public bool IsVisible
        {
            get
            {
                return HienThi == 30
                    && !string.Equals((ControlType ?? "").Trim(), "NotShow", StringComparison.OrdinalIgnoreCase);
            }
        }

        public bool IsGroup1 { get { return Nhom1 == 30; } }
        public bool IsGroup2 { get { return Nhom2 == 30; } }
        public bool HasGroup1Total { get { return TongNhom1 == 30; } }
        public bool HasGroup2Total { get { return TongNhom2 == 30; } }
        public bool HasGrandTotal { get { return TongCong == 30; } }
        public bool IsDate { get { return string.Equals((ControlType ?? "").Trim(), "Date", StringComparison.OrdinalIgnoreCase); } }
        public bool IsNumber { get { return string.Equals((ControlType ?? "").Trim(), "Number", StringComparison.OrdinalIgnoreCase); } }
    }

    /// <summary>Một mẫu hiển thị/in của báo cáo tự sinh đọc từ SREPORTTEMPLATE.</summary>
    public sealed class AutoReportTemplateInfo
    {
        public AutoReportTemplateInfo()
        {
            Columns = new List<AutoReportTemplateColumn>();
        }

        public string Id { get; set; }
        public string Name { get; set; }
        public string ReportId { get; set; }
        public int AutoGenReport { get; set; }
        public bool HasFrxTemplate { get; set; }
        public bool IsAutoGenerated { get { return AutoGenReport == 30 || !HasFrxTemplate; } }
        public string ConfigXml { get; set; }
        public List<AutoReportTemplateColumn> Columns { get; private set; }

        public override string ToString()
        {
            return string.IsNullOrWhiteSpace(Name) ? (Id ?? "") : Name.Trim();
        }
    }

    /// <summary>Toàn bộ cấu hình một báo cáo tự sinh đọc từ SREPORT và SREPORTTEMPLATE.</summary>
    public sealed class AutoReportDefinition
    {
        public AutoReportDefinition()
        {
            MasterFields = new List<AutoReportMasterField>();
            FilterConfigs = new List<AutoReportFilterConfigItem>();
            Templates = new List<AutoReportTemplateInfo>();
        }

        public string ReportId { get; set; }
        public string ReportName { get; set; }
        public string LastTemplateId { get; set; }
        public int SqlMode { get; set; }
        public string MasterViewXml { get; set; }
        public string FilterConfigXml { get; set; }
        public List<AutoReportMasterField> MasterFields { get; private set; }
        public List<AutoReportFilterConfigItem> FilterConfigs { get; private set; }
        public List<AutoReportTemplateInfo> Templates { get; private set; }

        public AutoReportTemplateInfo DefaultTemplate
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(LastTemplateId))
                {
                    for (int i = 0; i < Templates.Count; i++)
                    {
                        if (string.Equals(Templates[i].Id, LastTemplateId.Trim(), StringComparison.OrdinalIgnoreCase))
                            return Templates[i];
                    }
                }
                return Templates.Count > 0 ? Templates[0] : null;
            }
        }
    }

    public enum AutoReportFilterKind
    {
        DateRange = 0,
        ForeignKey = 1,
        TextChoice = 2,
        Unsupported = 3,
        TextInput = 4
    }

    public enum AutoReportDatePreset
    {
        Today = 0,
        ThisWeek = 1,
        ThisMonth = 2,
        ThisYear = 3,
        Last7Days = 4,
        Last15Days = 5,
        Last30Days = 6,
        Last45Days = 7,
        Last90Days = 8,
        Custom = 9,
        BeforeToday = 10, Yesterday = 11, LastWeek = 12,
        LastMonth = 13, SpecificMonth = 14, ThisQuarter = 15, LastQuarter = 16,
        SpecificQuarter = 17, LastYear = 18, All = 19
    }

    /// <summary>Ô lọc đã phân giải xong sang bảng, alias và kiểu điều khiển.</summary>
    public sealed class AutoReportFilterField
    {
        public string ColId { get; set; }
        public string Label { get; set; }
        public string TableName { get; set; }
        public string ColumnName { get; set; }
        public string TableAlias { get; set; }
        public string RefTableName { get; set; }
        public string DefaultValue { get; set; }
        public AutoReportFilterKind Kind { get; set; }
        public bool IsResolved { get; set; }
    }

    /// <summary>Giá trị người dùng chọn cho một ô lọc (khóa theo ColId).</summary>
    public sealed class AutoReportFilterValue
    {
        public string ColId { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public string SelectedValue { get; set; }
        public string DisplayText { get; set; }
    }

    public enum AutoReportParamType
    {
        VarChar = 0,
        Timestamp = 1,
        Integer = 2,
        Decimal = 3
    }

    /// <summary>Một tham số SQL đã tham số hóa do hàm dựng SQL sinh ra.</summary>
    public sealed class AutoReportSqlParam
    {
        public string Name { get; set; }
        public object Value { get; set; }
        public AutoReportParamType ParamType { get; set; }
    }

    /// <summary>Kết quả hàm dựng SQL thuần (không cần kết nối DB).</summary>
    public sealed class AutoReportBuiltQuery
    {
        public AutoReportBuiltQuery()
        {
            Parameters = new List<AutoReportSqlParam>();
            TableAliasesByName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            ResolvedFilters = new List<AutoReportFilterField>();
            SelectedColumnNames = new List<string>();
            SelectedOriginalColumnNames = new List<string>();
            UnresolvedFilterNotes = new List<string>();
        }

        public string Sql { get; set; }
        public List<AutoReportSqlParam> Parameters { get; private set; }
        public bool HasGroupBy { get; set; }
        public string BaseTableName { get; set; }
        public Dictionary<string, string> TableAliasesByName { get; private set; }
        public List<AutoReportFilterField> ResolvedFilters { get; private set; }
        public List<string> SelectedColumnNames { get; private set; }
        public List<string> SelectedOriginalColumnNames { get; private set; }
        public List<string> UnresolvedFilterNotes { get; private set; }
    }

    public enum AutoReportRowKind
    {
        Data = 0,
        Group1Header = 1,
        Group2Header = 2,
        Group2Total = 3,
        Group1Total = 4,
        GrandTotal = 5
    }

    /// <summary>Một dòng đã sắp nhóm và tính tổng dùng chung cho lưới và bản in FastReport.</summary>
    public sealed class AutoReportDisplayRow
    {
        public AutoReportDisplayRow(int columnCount)
        {
            Values = new object[columnCount];
        }

        public AutoReportRowKind Kind { get; set; }
        public string GroupLabel { get; set; }
        public object[] Values { get; private set; }
    }

    /// <summary>Kết quả thực thi một báo cáo tự sinh.</summary>
    public sealed class AutoReportResult : IDisposable
    {
        public AutoReportResult()
        {
            VisibleColumns = new List<AutoReportTemplateColumn>();
            DisplayRows = new List<AutoReportDisplayRow>();
            GrandTotals = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            HiddenMoneyColumns = new List<string>();
        }

        public string ReportId { get; set; }
        public string ReportTitle { get; set; }
        public AutoReportTemplateInfo Template { get; set; }
        public DataTable Table { get; set; }
        public bool HasGroupBy { get; set; }
        public AutoReportBuiltQuery BuiltQuery { get; set; }
        public List<AutoReportTemplateColumn> VisibleColumns { get; private set; }
        public List<AutoReportDisplayRow> DisplayRows { get; private set; }
        public Dictionary<string, decimal> GrandTotals { get; private set; }
        public List<string> HiddenMoneyColumns { get; private set; }
        public string FilterSummaryText { get; set; }
        public bool AccessDenied { get; set; }
        public string ErrorMessage { get; set; }

        public void Dispose()
        {
            if (Table != null)
            {
                Table.Dispose();
                Table = null;
            }
        }
    }
}
