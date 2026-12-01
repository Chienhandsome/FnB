using System;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Phần truy vấn chỉ đọc cho 9 báo cáo bán hàng và biểu đồ đợt B3
    /// (CT-NGAY, CT-HD, LOAIDO, THANG-GT, THANG-SL, BD-NHOM, BD-NGAY, BD-THANG, BD-NV).
    /// Mọi câu SQL tham số hóa; biên Đến ngày là cuối ngày 23:59:59 như B1, B2.
    /// </summary>
    public sealed partial class SqlReportRepository
    {
        public SalesDetailByDayRawData ExecuteSalesDetailByDay(DateTime fromDate, DateTime toDate)
        {
            DateTime from = fromDate.Date;
            DateTime to = EndOfDay(toDate);

            return DbHelper.Read(_databasePath, conn =>
            {
                var raw = new SalesDetailByDayRawData();
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB3Sql.SalesDetailByDayTable0;
                    cmd.Parameters.Add("@FromDate", FbDbType.TimeStamp).Value = from;
                    cmd.Parameters.Add("@ToDate", FbDbType.TimeStamp).Value = to;
                    raw.Table0 = SqlReportB3Readers.ReadSalesDetailByDayTable0(cmd);
                }
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB3Sql.SalesDetailByDayTable1;
                    cmd.Parameters.Add("@FromDate", FbDbType.TimeStamp).Value = from;
                    cmd.Parameters.Add("@ToDate", FbDbType.TimeStamp).Value = to;
                    raw.Table1 = SqlReportB3Readers.ReadSalesDetailByDayTable1(cmd);
                }
                return raw;
            });
        }

        public DataTable ExecuteSalesDetailByInvoice(DateTime fromDate, DateTime toDate)
        {
            DateTime from = fromDate.Date;
            DateTime to = EndOfDay(toDate);

            return DbHelper.Read(_databasePath, conn =>
            {
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB3Sql.SalesDetailByInvoice;
                    cmd.Parameters.Add("@FromDate", FbDbType.TimeStamp).Value = from;
                    cmd.Parameters.Add("@ToDate", FbDbType.TimeStamp).Value = to;
                    return SqlReportB3Readers.ReadSalesDetailByInvoiceTable(cmd);
                }
            });
        }

        public DataTable ExecuteRevenueByItemType(DateTime? fromDate, DateTime? toDate)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB3Sql.RevenueByItemType;
                    cmd.Parameters.Add("@FromDate", FbDbType.TimeStamp).Value =
                        fromDate.HasValue ? (object)fromDate.Value.Date : DBNull.Value;
                    cmd.Parameters.Add("@ToDate", FbDbType.TimeStamp).Value =
                        toDate.HasValue ? (object)EndOfDay(toDate.Value) : DBNull.Value;
                    return SqlReportB3Readers.ReadRevenueByItemTypeTable(cmd);
                }
            });
        }

        public DataTable ExecuteMonthlySalesValue(int month, int year)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB3Sql.MonthlySalesValue;
                    cmd.Parameters.Add("@MONTH", FbDbType.Integer).Value = month;
                    cmd.Parameters.Add("@YEAR", FbDbType.Integer).Value = year;
                    return SqlReportB3Readers.ReadMonthlySalesTable(cmd);
                }
            });
        }

        public DataTable ExecuteMonthlySalesQuantity(int month, int year)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB3Sql.MonthlySalesQuantity;
                    cmd.Parameters.Add("@MONTH", FbDbType.Integer).Value = month;
                    cmd.Parameters.Add("@YEAR", FbDbType.Integer).Value = year;
                    return SqlReportB3Readers.ReadMonthlySalesTable(cmd);
                }
            });
        }

        public DataTable ExecuteChartSalesByGroup(DateTime fromDate, DateTime toDate)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB3Sql.ChartSalesByGroup;
                    cmd.Parameters.Add("@FromDate", FbDbType.TimeStamp).Value = fromDate.Date;
                    cmd.Parameters.Add("@ToDate", FbDbType.TimeStamp).Value = EndOfDay(toDate);
                    return SqlReportB3Readers.ReadNameTotalTable(cmd);
                }
            });
        }

        public DataTable ExecuteChartRevenueByDayRaw(int year)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB3Sql.ChartRevenueByDayInMonth;
                    cmd.Parameters.Add("@Year", FbDbType.Integer).Value = year;
                    return SqlReportB3Readers.ReadChartRevenueByDayRaw(cmd);
                }
            });
        }

        public DataTable ExecuteChartRevenueByMonthRaw(int year)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB3Sql.ChartRevenueByMonthInYear;
                    cmd.Parameters.Add("@Year", FbDbType.Integer).Value = year;
                    cmd.Parameters.Add("@PrevYear", FbDbType.Integer).Value = year - 1;
                    return SqlReportB3Readers.ReadChartRevenueByMonthRaw(cmd);
                }
            });
        }

        public DataTable ExecuteChartSalesByEmployee(DateTime fromDate, DateTime toDate)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB3Sql.ChartSalesByEmployee;
                    cmd.Parameters.Add("@FromDate", FbDbType.TimeStamp).Value = fromDate.Date;
                    cmd.Parameters.Add("@ToDate", FbDbType.TimeStamp).Value = EndOfDay(toDate);
                    return SqlReportB3Readers.ReadNameTotalTable(cmd);
                }
            });
        }
    }
}
