using System;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Phần truy vấn chỉ đọc cho 7 báo cáo quản trị đợt B2 (LG-TH-VON, LG-TH-NHAP, LG-CT-VON, LG-CT-NHAP,
    /// TOP20, PHANTICH, THEOGIO). Mọi câu SQL tham số hóa; biên Đến ngày là cuối ngày 23:59:59 như B1.
    /// </summary>
    public sealed partial class SqlReportRepository
    {
        public DataTable ExecuteGrossProfitSummaryByCost(DateTime fromDate, DateTime toDate, string productGroupId)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB2Sql.GrossProfitSummaryByCost;
                    cmd.Parameters.Add("@FromDate", FbDbType.TimeStamp).Value = fromDate.Date;
                    cmd.Parameters.Add("@ToDate", FbDbType.TimeStamp).Value = EndOfDay(toDate);
                    cmd.Parameters.Add("@DNHOMHANGHOAID", FbDbType.VarChar).Value = productGroupId ?? "";
                    return SqlReportB2Readers.ReadGrossProfitTable(cmd, "MAHANG");
                }
            });
        }

        public DataTable ExecuteGrossProfitSummaryByBuyPrice(DateTime fromDate, DateTime toDate, string productGroupId)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB2Sql.GrossProfitSummaryByBuyPrice;
                    cmd.Parameters.Add("@FromDate", FbDbType.TimeStamp).Value = fromDate.Date;
                    cmd.Parameters.Add("@ToDate", FbDbType.TimeStamp).Value = EndOfDay(toDate);
                    cmd.Parameters.Add("@DNHOMHANGHOAID", FbDbType.VarChar).Value = productGroupId ?? "";
                    return SqlReportB2Readers.ReadGrossProfitTable(cmd, "MAHANG");
                }
            });
        }

        public DataTable ExecuteGrossProfitDetailByCost(DateTime fromDate, DateTime toDate)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB2Sql.GrossProfitDetailByCost;
                    cmd.Parameters.Add("@FromDate", FbDbType.TimeStamp).Value = fromDate.Date;
                    cmd.Parameters.Add("@ToDate", FbDbType.TimeStamp).Value = EndOfDay(toDate);
                    return SqlReportB2Readers.ReadGrossProfitTable(cmd, "CODE");
                }
            });
        }

        public DataTable ExecuteGrossProfitDetailByBuyPrice(DateTime fromDate, DateTime toDate)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB2Sql.GrossProfitDetailByBuyPrice;
                    cmd.Parameters.Add("@FromDate", FbDbType.TimeStamp).Value = fromDate.Date;
                    cmd.Parameters.Add("@ToDate", FbDbType.TimeStamp).Value = EndOfDay(toDate);
                    return SqlReportB2Readers.ReadGrossProfitTable(cmd, "CODE");
                }
            });
        }

        public DataTable ExecuteTop20BestSellingItems(DateTime fromDate, DateTime toDate, string productGroupId)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB2Sql.Top20BestSellingItems;
                    cmd.Parameters.Add("@FromDate", FbDbType.TimeStamp).Value = fromDate.Date;
                    cmd.Parameters.Add("@ToDate", FbDbType.TimeStamp).Value = EndOfDay(toDate);
                    cmd.Parameters.Add("@DNHOMMATHANGID", FbDbType.VarChar).Value = productGroupId ?? "";
                    return SqlReportB2Readers.ReadTop20Table(cmd);
                }
            });
        }

        public SalesAnalysisRawData ExecuteSalesSituationAnalysis(DateTime fromDate, DateTime toDate)
        {
            DateTime from = fromDate.Date;
            DateTime to = EndOfDay(toDate);

            return DbHelper.Read(_databasePath, conn =>
            {
                var raw = new SalesAnalysisRawData();

                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB2Sql.SalesAnalysisTable0;
                    cmd.Parameters.Add("@FromDate", FbDbType.TimeStamp).Value = from;
                    cmd.Parameters.Add("@ToDate", FbDbType.TimeStamp).Value = to;
                    raw.Table0 = SqlReportB2Readers.ReadSalesAnalysisTable0(cmd);
                }

                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB2Sql.SalesAnalysisTable1;
                    cmd.Parameters.Add("@FromDate", FbDbType.TimeStamp).Value = from;
                    cmd.Parameters.Add("@ToDate", FbDbType.TimeStamp).Value = to;
                    raw.Table1 = SqlReportB2Readers.ReadSalesAnalysisTable1(cmd);
                }

                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB2Sql.SalesAnalysisTable2;
                    cmd.Parameters.Add("@FromDate", FbDbType.TimeStamp).Value = from;
                    cmd.Parameters.Add("@ToDate", FbDbType.TimeStamp).Value = to;
                    raw.Table2 = SqlReportB2Readers.ReadSalesAnalysisTable2(cmd);
                }

                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB2Sql.SalesAnalysisClosingStock;
                    cmd.Parameters.Add("@ToDate", FbDbType.TimeStamp).Value = to;
                    raw.ClosingStock = DbHelper.Dec(cmd.ExecuteScalar());
                }

                return raw;
            });
        }

        public DataTable ExecuteSalesByHour(DateTime fromDate, DateTime toDate)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB2Sql.SalesByHour;
                    cmd.Parameters.Add("@FromDate", FbDbType.TimeStamp).Value = fromDate.Date;
                    cmd.Parameters.Add("@ToDate", FbDbType.TimeStamp).Value = EndOfDay(toDate);
                    return SqlReportB2Readers.ReadSalesByHourTable(cmd);
                }
            });
        }
    }
}
