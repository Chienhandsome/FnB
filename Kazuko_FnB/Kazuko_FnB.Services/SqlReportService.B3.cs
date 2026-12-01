using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Phần điều phối thực thi và tải danh sách mẫu in (lọc mẫu rỗng) cho 9 báo cáo bán hàng và biểu đồ đợt B3.
    /// </summary>
    public sealed partial class SqlReportService
    {
        /// <summary>Đọc danh sách mẫu in hợp lệ (bỏ mẫu TEMPLATE rỗng) của báo cáo để hiển thị ô chọn mẫu.</summary>
        public List<PrintTemplateRecord> LoadReportTemplates(string reportId)
        {
            return new PrintTemplateRepository(_databasePath).LoadReportTemplates(reportId);
        }

        private bool TryExecuteB3(
            SqlReportCode code,
            SqlReportRequest request,
            DateTime fromDate,
            DateTime toDate,
            DateTime today,
            out DataTable table,
            List<DataTable> extraTables)
        {
            table = null;
            switch (code)
            {
                case SqlReportCode.SalesDetailByDay:
                    {
                        SalesDetailByDayRawData raw = _repository.ExecuteSalesDetailByDay(fromDate, toDate);
                        SqlReportB3PostProcessor.ApplySalesDetailByDay(raw.Table0, raw.Table1, SystemConfig.CoTienGio);
                        table = raw.Table0;
                        if (raw.Table1 != null)
                            extraTables.Add(raw.Table1);
                        return true;
                    }

                case SqlReportCode.SalesDetailByInvoice:
                    table = _repository.ExecuteSalesDetailByInvoice(fromDate, toDate);
                    return true;

                case SqlReportCode.RevenueByItemType:
                    {
                        DateTime? optFrom = ReadNullableDate(request.ParamValues, "@FromDate");
                        DateTime? optTo = ReadNullableDate(request.ParamValues, "@ToDate");
                        table = _repository.ExecuteRevenueByItemType(optFrom, optTo);
                        return true;
                    }

                case SqlReportCode.MonthlySalesValue:
                    {
                        int month = ReadInt(request.ParamValues, "@MONTH", today.Month);
                        int year = ReadInt(request.ParamValues, "@YEAR", today.Year);
                        table = _repository.ExecuteMonthlySalesValue(month, year);
                        return true;
                    }

                case SqlReportCode.MonthlySalesQuantity:
                    {
                        int month = ReadInt(request.ParamValues, "@MONTH", today.Month);
                        int year = ReadInt(request.ParamValues, "@YEAR", today.Year);
                        table = _repository.ExecuteMonthlySalesQuantity(month, year);
                        return true;
                    }

                case SqlReportCode.ChartSalesByGroup:
                    table = _repository.ExecuteChartSalesByGroup(fromDate, toDate);
                    return true;

                case SqlReportCode.ChartRevenueByDayInMonth:
                    {
                        int year = ReadInt(request.ParamValues, "@Year", today.Year);
                        using (DataTable raw = _repository.ExecuteChartRevenueByDayRaw(year))
                            table = SqlReportB3PostProcessor.BuildChartRevenueByDayTable(raw);
                        return true;
                    }

                case SqlReportCode.ChartRevenueByMonthInYear:
                    {
                        int year = ReadInt(request.ParamValues, "@Year", today.Year);
                        using (DataTable raw = _repository.ExecuteChartRevenueByMonthRaw(year))
                            table = SqlReportB3PostProcessor.BuildChartRevenueByMonthTable(raw, year);
                        return true;
                    }

                case SqlReportCode.ChartSalesByEmployee:
                    table = _repository.ExecuteChartSalesByEmployee(fromDate, toDate);
                    return true;

                default:
                    return false;
            }
        }

        private static DateTime? ReadNullableDate(IDictionary<string, object> values, string name)
        {
            if (values != null)
            {
                object raw;
                if (values.TryGetValue(name, out raw) && raw is DateTime)
                    return ((DateTime)raw).Date;
            }
            return null;
        }

        private static int ReadInt(IDictionary<string, object> values, string name, int fallback)
        {
            if (values != null)
            {
                object raw;
                if (values.TryGetValue(name, out raw) && raw != null && !(raw is DBNull))
                {
                    if (raw is int)
                        return (int)raw;
                    try
                    {
                        return Convert.ToInt32(raw, CultureInfo.InvariantCulture);
                    }
                    catch (FormatException)
                    {
                    }
                    catch (InvalidCastException)
                    {
                    }
                    catch (OverflowException)
                    {
                    }
                }
            }
            return fallback;
        }
    }

    /// <summary>
    /// Logic hậu xử lý thuần C# (AfterGetData) cho các báo cáo đợt B3:
    /// - CT-NGAY: khi CoTienGio bật, thêm một dòng trống PARENTID vào Table1 cho hóa đơn không có dòng hàng.
    /// - BD-NGAY: đủ 31 dòng có NGAY = 1..31 (sửa bug B-NGAY gốc để 0).
    /// - BD-THANG: đủ 12 dòng có THANG = 1..12, NAMNAY = năm chọn, NAMNGOAI = năm trước (sửa bug B-THANG12).
    /// Toàn bộ dùng kiểu decimal (không double) và không truy vấn DB trực tiếp.
    /// </summary>
    public static class SqlReportB3PostProcessor
    {
        public static void ApplySalesDetailByDay(DataTable table0, DataTable table1, bool coTienGio)
        {
            if (!coTienGio || table0 == null || table1 == null)
                return;
            if (!table0.Columns.Contains("ID") || !table1.Columns.Contains("PARENTID"))
                return;

            var parentsWithLines = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < table1.Rows.Count; i++)
            {
                string parentId = Convert.ToString(table1.Rows[i]["PARENTID"], CultureInfo.InvariantCulture) ?? "";
                if (parentId.Length > 0)
                    parentsWithLines.Add(parentId);
            }

            for (int i = 0; i < table0.Rows.Count; i++)
            {
                string orderId = Convert.ToString(table0.Rows[i]["ID"], CultureInfo.InvariantCulture) ?? "";
                if (orderId.Length == 0 || parentsWithLines.Contains(orderId))
                    continue;

                DataRow emptyRow = table1.NewRow();
                emptyRow["PARENTID"] = orderId;
                table1.Rows.Add(emptyRow);
                parentsWithLines.Add(orderId);
            }
        }

        public static DataTable BuildChartRevenueByDayTable(DataTable rawTable)
        {
            var dt = new DataTable("Table0");
            dt.Columns.Add("NGAY", typeof(int));
            for (int m = 1; m <= 12; m++)
                dt.Columns.Add("THANG" + m, typeof(decimal));

            var byDay = new Dictionary<int, DataRow>();
            if (rawTable != null && rawTable.Columns.Contains("NGAY"))
            {
                for (int i = 0; i < rawTable.Rows.Count; i++)
                {
                    DataRow src = rawTable.Rows[i];
                    int day = Convert.ToInt32(src["NGAY"], CultureInfo.InvariantCulture);
                    if (day >= 1 && day <= 31 && !byDay.ContainsKey(day))
                        byDay[day] = src;
                }
            }

            for (int day = 1; day <= 31; day++)
            {
                DataRow row = dt.NewRow();
                row["NGAY"] = day;
                DataRow src;
                byDay.TryGetValue(day, out src);
                for (int m = 1; m <= 12; m++)
                {
                    string col = "THANG" + m;
                    row[col] = (src != null && rawTable.Columns.Contains(col))
                        ? SqlReportPostProcessor.ToDecimal(src[col])
                        : 0m;
                }
                dt.Rows.Add(row);
            }

            return dt;
        }

        public static DataTable BuildChartRevenueByMonthTable(DataTable rawTable, int year)
        {
            var dt = new DataTable("Table0");
            dt.Columns.Add("THANG", typeof(int));
            dt.Columns.Add("NAMNAY", typeof(decimal));
            dt.Columns.Add("NAMNGOAI", typeof(decimal));

            var thisYear = new decimal[13];
            var prevYear = new decimal[13];
            int previousYear = year - 1;

            if (rawTable != null
                && rawTable.Columns.Contains("NAM")
                && rawTable.Columns.Contains("THANG")
                && rawTable.Columns.Contains("TONGCONG"))
            {
                for (int i = 0; i < rawTable.Rows.Count; i++)
                {
                    DataRow src = rawTable.Rows[i];
                    int nam = Convert.ToInt32(src["NAM"], CultureInfo.InvariantCulture);
                    int thang = Convert.ToInt32(src["THANG"], CultureInfo.InvariantCulture);
                    if (thang < 1 || thang > 12)
                        continue;
                    decimal val = SqlReportPostProcessor.ToDecimal(src["TONGCONG"]);
                    if (nam == year)
                        thisYear[thang] += val;
                    else if (nam == previousYear)
                        prevYear[thang] += val;
                }
            }

            for (int month = 1; month <= 12; month++)
            {
                DataRow row = dt.NewRow();
                row["THANG"] = month;
                row["NAMNAY"] = thisYear[month];
                row["NAMNGOAI"] = prevYear[month];
                dt.Rows.Add(row);
            }

            return dt;
        }
    }
}
