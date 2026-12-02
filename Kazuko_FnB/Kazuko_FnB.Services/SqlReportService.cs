using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Dịch vụ điều phối báo cáo SQL dùng chung và logic hậu xử lý AfterGetData (đợt B1 công nợ/quỹ, đợt B2 quản trị).
    /// Toàn bộ tính toán tiền dùng kiểu decimal; không chứa SQL trực tiếp (gọi SqlReportRepository).
    /// </summary>
    public sealed partial class SqlReportService
    {
        private readonly string _databasePath;
        private readonly SqlReportRepository _repository;

        public SqlReportService(string databasePath)
        {
            _databasePath = databasePath;
            _repository = new SqlReportRepository(databasePath);
        }

        /// <summary>Kiểm tra quyền "Xem giá nhập" (SFUNCTION ID 1edce531-ffba-4b06-be16-3d7d6bbedb9e) trên đúng phiên.</summary>
        public static bool CanViewCost(UserSession session)
        {
            if (session == null)
                return false;
            if (session.IsAdmin)
                return true;
            if (session.Permissions == null)
                return false;
            return session.Permissions.Can(ItemSalesConstants.ViewCostPermissionName, RoleModes.View)
                || (session.Permissions.ModeById(ItemSalesConstants.ViewCostFunctionId) & RoleModes.View) == RoleModes.View;
        }

        /// <summary>Báo cáo lãi gộp chỉ cho phép khi quản trị hoặc có quyền "Xem giá nhập"; báo cáo khác luôn được chạy.</summary>
        public static bool CanAccessReport(SqlReportDefinition def, UserSession session)
        {
            if (def == null)
                return false;
            if (!def.RequiresViewCostPermission)
                return true;
            return CanViewCost(session);
        }

        public DateTime GetServerDate()
        {
            return _repository.GetServerDate();
        }

        public SqlReportMetadata LoadMetadata(string reportId)
        {
            return _repository.LoadMetadata(reportId);
        }

        public List<SqlReportLookupItem> LoadLookupItems(string tableName)
        {
            return _repository.LoadLookupItems(tableName);
        }

        /// <summary>Kiểm tra các tham số bắt buộc (MUSTINPUT) không được để trống.</summary>
        public static bool ValidateRequiredParams(
            IList<SqlReportParamDefinition> paramDefs,
            IDictionary<string, object> values,
            out string errorMessage)
        {
            errorMessage = null;
            if (paramDefs == null)
                return true;

            for (int i = 0; i < paramDefs.Count; i++)
            {
                SqlReportParamDefinition p = paramDefs[i];
                if (p == null || !p.MustInput)
                    continue;

                object raw = null;
                if (values != null)
                    values.TryGetValue(p.Name, out raw);

                bool missing = false;
                if (p.ControlType == SqlReportParamControl.Date)
                    missing = !(raw is DateTime);
                else if (p.ControlType == SqlReportParamControl.Int)
                    missing = raw == null;
                else if (p.ControlType == SqlReportParamControl.Lookup || p.ControlType == SqlReportParamControl.Text)
                    missing = string.IsNullOrWhiteSpace(Convert.ToString(raw, CultureInfo.InvariantCulture));

                if (missing)
                {
                    string label = string.IsNullOrWhiteSpace(p.Label) ? (p.Name ?? "") : p.Label.Trim();
                    errorMessage = "Vui lòng nhập/chọn '" + label + "'.";
                    return false;
                }
            }
            return true;
        }

        /// <summary>Thực thi báo cáo SQL theo phiên hiện tại (AppSession.Current).</summary>
        public SqlReportResult Execute(SqlReportRequest request)
        {
            return Execute(request, AppSession.Current);
        }

        /// <summary>Thực thi báo cáo SQL theo mã báo cáo, kiểm quyền "Xem giá nhập" (nếu cần) và áp dụng AfterGetData.</summary>
        public SqlReportResult Execute(SqlReportRequest request, UserSession session)
        {
            if (request == null)
                throw new ArgumentNullException("request");

            SqlReportDefinition def = SqlReportRegistry.GetByCode(request.Code);
            if (def == null)
                SqlReportRegistry.TryResolve(request.ReportId, out def);
            if (def == null)
                throw new NotSupportedException("Báo cáo này chưa được hỗ trợ thực thi SQL.");

            string resolvedTitle = string.IsNullOrWhiteSpace(request.ReportTitle) ? def.DefaultTitle : request.ReportTitle.Trim();
            if (!CanAccessReport(def, session))
            {
                return new SqlReportResult
                {
                    ReportId = request.ReportId ?? "",
                    Code = def.Code,
                    ReportTitle = resolvedTitle,
                    Table = new DataTable("Table0"),
                    Columns = new List<SqlReportColumnMeta>(),
                    AccessDenied = true,
                    ErrorMessage = SqlReportRegistry.NoViewCostPermissionMessage
                };
            }

            DateTime today = _repository.GetServerDate();
            DateTime defaultFrom = new DateTime(today.Year, today.Month, 1);
            DateTime fromDate = ReadDate(request.ParamValues, "@FromDate", defaultFrom);
            DateTime toDate = ReadDate(request.ParamValues, "@ToDate", today);

            DataTable table;
            var extraTables = new List<DataTable>();
            var positionalParams = new Dictionary<int, object>();

            switch (def.Code)
            {
                case SqlReportCode.CustomerDebtPeriod:
                    table = _repository.ExecuteCustomerDebtPeriod(
                        fromDate, toDate, ReadString(request.ParamValues, "@DNHOMKHACHID"));
                    break;

                case SqlReportCode.SupplierDebtPeriod:
                    table = _repository.ExecuteSupplierDebtPeriod(
                        fromDate, toDate, ReadString(request.ParamValues, "@DNHOMKHACHID"));
                    break;

                case SqlReportCode.CustomerDebtReconcile:
                    {
                        DebtReconcileAggregates agg;
                        table = _repository.ExecuteCustomerDebtReconcile(
                            fromDate, toDate, ReadString(request.ParamValues, "@DKHACHHANGID"), out agg);
                        SqlReportPostProcessor.AppendDebtReconcileSummaryRows(table, agg);
                        break;
                    }

                case SqlReportCode.SupplierDebtReconcile:
                    {
                        DebtReconcileAggregates agg;
                        table = _repository.ExecuteSupplierDebtReconcile(
                            fromDate, toDate, ReadString(request.ParamValues, "@DNHACUNGCAPID"), out agg);
                        SqlReportPostProcessor.AppendDebtReconcileSummaryRows(table, agg);
                        break;
                    }

                case SqlReportCode.CustomerDebtSummary:
                    table = _repository.ExecuteCustomerDebtSummary(
                        ReadString(request.ParamValues, "@DNHOMKHACHID"));
                    break;

                case SqlReportCode.SupplierDebtSummary:
                    table = _repository.ExecuteSupplierDebtSummary(
                        ReadString(request.ParamValues, "@DNHOMNHACUNGCAPID"));
                    break;

                case SqlReportCode.CashFundBalance:
                    {
                        CashFundOpeningRaw opening;
                        table = _repository.ExecuteCashFundBalance(
                            fromDate,
                            toDate,
                            ReadString(request.ParamValues, "@DLOAIQUYID"),
                            ReadString(request.ParamValues, "@DNGANHANGID"),
                            out opening);
                        SqlReportPostProcessor.ApplyCashFundOpeningAndRunningBalance(table, opening);
                        break;
                    }

                case SqlReportCode.GrossProfitSummaryByCost:
                    table = _repository.ExecuteGrossProfitSummaryByCost(
                        fromDate, toDate, ReadProductGroupParam(request.ParamValues, "@DNHOMHANGHOAID", "@DNHOMMATHANGID"));
                    break;

                case SqlReportCode.GrossProfitSummaryByBuyPrice:
                    table = _repository.ExecuteGrossProfitSummaryByBuyPrice(
                        fromDate, toDate, ReadProductGroupParam(request.ParamValues, "@DNHOMHANGHOAID", "@DNHOMMATHANGID"));
                    break;

                case SqlReportCode.GrossProfitDetailByCost:
                    table = _repository.ExecuteGrossProfitDetailByCost(fromDate, toDate);
                    break;

                case SqlReportCode.GrossProfitDetailByBuyPrice:
                    table = _repository.ExecuteGrossProfitDetailByBuyPrice(fromDate, toDate);
                    break;

                case SqlReportCode.Top20BestSellingItems:
                    table = _repository.ExecuteTop20BestSellingItems(
                        fromDate, toDate, ReadProductGroupParam(request.ParamValues, "@DNHOMMATHANGID", "@DNHOMHANGHOAID"));
                    break;

                case SqlReportCode.SalesSituationAnalysis:
                    {
                        SalesAnalysisRawData raw = _repository.ExecuteSalesSituationAnalysis(fromDate, toDate);
                        SalesAnalysisMetrics metrics = SqlReportPostProcessor.ApplySalesAnalysis(raw, fromDate, toDate);
                        table = raw.Table0;
                        if (raw.Table1 != null)
                            extraTables.Add(raw.Table1);
                        if (raw.Table2 != null)
                            extraTables.Add(raw.Table2);
                        positionalParams[0] = metrics.ClosingStock;
                        positionalParams[1] = metrics.TotalSoldQty;
                        positionalParams[2] = metrics.SellingDays;
                        positionalParams[3] = metrics.AveragePerDay;
                        break;
                    }

                case SqlReportCode.SalesByHour:
                    table = _repository.ExecuteSalesByHour(fromDate, toDate);
                    break;

                default:
                    if (!TryExecuteB3(def.Code, request, fromDate, toDate, today, out table, extraTables)
                        && !TryExecuteB4(def.Code, request, fromDate, toDate, out table)
                        && !TryExecuteB7(def.Code, request, out table))
                    {
                        throw new NotSupportedException("Báo cáo này chưa được hỗ trợ thực thi SQL.");
                    }
                    break;
            }

            table.TableName = "Table0";
            var result = new SqlReportResult
            {
                ReportId = request.ReportId ?? "",
                Code = def.Code,
                ReportTitle = resolvedTitle,
                Table = table,
                Columns = new List<SqlReportColumnMeta>(def.Columns)
            };
            ApplyB4CostVisibility(result, session);
            for (int i = 0; i < extraTables.Count; i++)
                result.ExtraTables.Add(extraTables[i]);
            foreach (KeyValuePair<int, object> kv in positionalParams)
                result.PositionalReportParams[kv.Key] = kv.Value;
            return result;
        }

        private static string ReadProductGroupParam(IDictionary<string, object> values, string primaryName, string fallbackName)
        {
            string val = ReadString(values, primaryName);
            if (val.Length == 0 && !string.IsNullOrEmpty(fallbackName))
                val = ReadString(values, fallbackName);
            return val;
        }

        private static DateTime ReadDate(IDictionary<string, object> values, string name, DateTime fallback)
        {
            if (values != null)
            {
                object raw;
                if (values.TryGetValue(name, out raw) && raw is DateTime)
                    return ((DateTime)raw).Date;
            }
            return fallback.Date;
        }

        private static string ReadString(IDictionary<string, object> values, string name)
        {
            if (values != null)
            {
                object raw;
                if (values.TryGetValue(name, out raw) && raw != null && !(raw is DBNull))
                    return (Convert.ToString(raw, CultureInfo.InvariantCulture) ?? "").Trim();
            }
            return "";
        }
    }

    /// <summary>
    /// Logic hậu xử lý thuần C# (AfterGetData từ code.cs gốc) cho DC-KH, DC-NCC và TONQUY.
    /// Hoàn toàn dùng kiểu decimal (không double) và không truy vấn DB trực tiếp.
    /// </summary>
    public static class SqlReportPostProcessor
    {
        public const string RowOpeningDebt = "NỢ ĐẦU KỲ";
        public const string RowPeriodBuy = "PHÁT SINH MUA TRONG KỲ";
        public const string RowPeriodPaid = "THANH TOÁN TRONG KỲ";
        public const string RowClosingDebt = "NỢ CUỐI KỲ";
        public const string RowOpeningFund = "TỒN ĐẦU KỲ";

        /// <summary>
        /// AfterGetData của Đối chiếu công nợ (DC-KH và DC-NCC):
        /// tính nợ đầu, phát sinh mua, thanh toán trong kỳ (suy ngược = Nợ đầu + Phát sinh − Nợ cuối), nợ cuối
        /// và thêm 4 dòng LOAI = 2 vào cuối Table0 đúng như code.cs gốc.
        /// </summary>
        public static void AppendDebtReconcileSummaryRows(DataTable table, DebtReconcileAggregates agg)
        {
            if (table == null)
                throw new ArgumentNullException("table");
            DebtReconcileAggregates src = agg ?? new DebtReconcileAggregates();

            decimal noDauKy = src.OpeningBuy - src.OpeningPaid;
            decimal psMua = src.PeriodBuy;
            decimal noCuoiKy = src.ClosingBuy - src.ClosingPaid;
            decimal thanhToanTrongKy = noDauKy + psMua - noCuoiKy;

            AddReconcileSummaryRow(table, 2, RowOpeningDebt, noDauKy);
            AddReconcileSummaryRow(table, 2, RowPeriodBuy, psMua);
            AddReconcileSummaryRow(table, 2, RowPeriodPaid, thanhToanTrongKy);
            AddReconcileSummaryRow(table, 2, RowClosingDebt, noCuoiKy);
        }

        /// <summary>
        /// AfterGetData của Báo cáo tồn quỹ (TONQUY):
        /// tính tồn đầu kỳ = tồn thu chi đầu kỳ + tồn mua bán đầu kỳ, cộng dồn cột TON từng dòng
        /// (TON = tồn trước + THU − CHI) và chèn dòng LOAI = 0 "TỒN ĐẦU KỲ" lên đầu Table0 đúng như code.cs gốc.
        /// </summary>
        public static void ApplyCashFundOpeningAndRunningBalance(DataTable table, CashFundOpeningRaw opening)
        {
            if (table == null)
                throw new ArgumentNullException("table");
            CashFundOpeningRaw src = opening ?? new CashFundOpeningRaw();

            decimal tonDauKy = src.VoucherOpening + src.OrderOpening;
            DataRow openingRow = table.NewRow();
            openingRow["LOAI"] = 0;
            openingRow["DIENGIAI"] = RowOpeningFund;
            openingRow["TON"] = tonDauKy;

            decimal running = tonDauKy;
            for (int i = 0; i < table.Rows.Count; i++)
            {
                DataRow row = table.Rows[i];
                running = running + ToDecimal(row["THU"]) - ToDecimal(row["CHI"]);
                row["TON"] = running;
            }

            table.Rows.InsertAt(openingRow, 0);
        }

        /// <summary>
        /// AfterGetData của Phân tích tình hình bán hàng (PHANTICH, code.cs gốc):
        /// tính tổng SL bán từ Table0, số ngày bán = (Đến − Từ).TotalDays + 1, bình quân/ngày = Round(tổng SL / số ngày, 2),
        /// và thêm cột TILE = Round(100 × SOLUONG / tổng SL, 2) cho Table1 và Table2 bằng decimal.
        /// </summary>
        public static SalesAnalysisMetrics ApplySalesAnalysis(SalesAnalysisRawData raw, DateTime fromDate, DateTime toDate)
        {
            if (raw == null)
                throw new ArgumentNullException("raw");

            DataTable dt0 = raw.Table0 ?? new DataTable("Table0");
            DataTable dt1 = raw.Table1 ?? new DataTable("Table1");
            DataTable dt2 = raw.Table2 ?? new DataTable("Table2");

            decimal tongSlBan = 0m;
            if (dt0.Columns.Contains("SOLUONG"))
            {
                for (int i = 0; i < dt0.Rows.Count; i++)
                    tongSlBan += ToDecimal(dt0.Rows[i]["SOLUONG"]);
            }

            TimeSpan ts = toDate.Date - fromDate.Date;
            decimal thoiGianBan = (decimal)ts.TotalDays + 1m;
            decimal binhQuan = thoiGianBan == 0m ? 0m : Math.Round(tongSlBan / thoiGianBan, 2);

            ApplySharePercentColumn(dt1, tongSlBan);
            ApplySharePercentColumn(dt2, tongSlBan);

            return new SalesAnalysisMetrics
            {
                ClosingStock = raw.ClosingStock,
                TotalSoldQty = tongSlBan,
                SellingDays = thoiGianBan,
                AveragePerDay = binhQuan
            };
        }

        private static void ApplySharePercentColumn(DataTable dt, decimal tongSlBan)
        {
            if (dt == null)
                return;
            if (!dt.Columns.Contains("TILE"))
                dt.Columns.Add("TILE", typeof(decimal));
            if (!dt.Columns.Contains("SOLUONG"))
                return;
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                decimal sl = ToDecimal(dt.Rows[i]["SOLUONG"]);
                dt.Rows[i]["TILE"] = tongSlBan == 0m ? 0m : Math.Round(100m * sl / tongSlBan, 2);
            }
        }

        public static decimal ToDecimal(object value)
        {
            if (value == null || value is DBNull)
                return 0m;
            if (value is decimal)
                return (decimal)value;
            try
            {
                return Convert.ToDecimal(value, CultureInfo.InvariantCulture);
            }
            catch (FormatException)
            {
                return 0m;
            }
            catch (InvalidCastException)
            {
                return 0m;
            }
        }

        private static void AddReconcileSummaryRow(DataTable dt, int loai, string dienGiai, decimal giaTri)
        {
            DataRow r = dt.NewRow();
            r["LOAI"] = loai;
            r["TENHANG"] = dienGiai;
            r["TONGCONG"] = giaTri;
            dt.Rows.Add(r);
        }
    }
}
