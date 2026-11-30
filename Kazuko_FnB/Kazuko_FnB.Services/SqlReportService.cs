using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Dịch vụ điều phối báo cáo SQL dùng chung và logic hậu xử lý AfterGetData (đợt B1).
    /// Toàn bộ tính toán tiền dùng kiểu decimal; không chứa SQL trực tiếp (gọi SqlReportRepository).
    /// </summary>
    public sealed class SqlReportService
    {
        private readonly SqlReportRepository _repository;

        public SqlReportService(string databasePath)
        {
            _repository = new SqlReportRepository(databasePath);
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

        /// <summary>Thực thi báo cáo SQL theo mã báo cáo và áp dụng logic AfterGetData (nếu có).</summary>
        public SqlReportResult Execute(SqlReportRequest request)
        {
            if (request == null)
                throw new ArgumentNullException("request");

            SqlReportDefinition def = SqlReportRegistry.GetByCode(request.Code);
            if (def == null)
                SqlReportRegistry.TryResolve(request.ReportId, out def);
            if (def == null)
                throw new NotSupportedException("Báo cáo này chưa được hỗ trợ thực thi SQL.");

            DateTime today = _repository.GetServerDate();
            DateTime defaultFrom = new DateTime(today.Year, today.Month, 1);
            DateTime fromDate = ReadDate(request.ParamValues, "@FromDate", defaultFrom);
            DateTime toDate = ReadDate(request.ParamValues, "@ToDate", today);

            DataTable table;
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

                default:
                    throw new NotSupportedException("Báo cáo này chưa được hỗ trợ thực thi SQL.");
            }

            table.TableName = "Table0";
            return new SqlReportResult
            {
                ReportId = request.ReportId ?? "",
                Code = def.Code,
                ReportTitle = string.IsNullOrWhiteSpace(request.ReportTitle) ? def.DefaultTitle : request.ReportTitle.Trim(),
                Table = table,
                Columns = new List<SqlReportColumnMeta>(def.Columns)
            };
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
