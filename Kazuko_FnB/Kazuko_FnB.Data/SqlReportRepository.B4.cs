using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Phần truy vấn chỉ đọc cho 7 báo cáo kho đợt B4
    /// (TONKHO, XNT, XNT-CT, THEKHO, HSD-TON, HSD-HET, HSD-THEO) và lọc lookup DMATHANG cho THEKHO.
    /// Quy tắc biên ngày (spec Quy tắc 2):
    /// - Câu dùng DATEADD(1 DAY TO @ToDate) (TONKHO, HSD-TON, HSD-HET): truyền 0 giờ của ngày chọn (toDate.Date).
    /// - Câu dùng BETWEEN / NGAY &lt;= @DENNGAY (XNT, THEKHO, HSD-THEO): truyền 23:59:59 (EndOfDay).
    /// </summary>
    public sealed partial class SqlReportRepository
    {
        public List<SqlReportLookupItem> LoadLookupItems(string tableName, SqlReportCode reportCode)
        {
            string key = (tableName ?? "").Trim().ToUpperInvariant();
            if (reportCode == SqlReportCode.StockCard && key == "DMATHANG")
            {
                return DbHelper.Read(_databasePath, conn =>
                    ReadLookupTable(conn, SqlReportB4Sql.StockCardProductLookup, true));
            }
            return LoadLookupItems(tableName);
        }

        public DataTable ExecuteInventoryStock(DateTime toDate, string warehouseId, string productGroupId)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB4Sql.InventoryStock;
                    cmd.Parameters.Add("@ToDate", FbDbType.TimeStamp).Value = toDate.Date;
                    cmd.Parameters.Add("@DKHOHANGID", FbDbType.VarChar).Value = warehouseId ?? "";
                    cmd.Parameters.Add("@DNHOMMATHANGID", FbDbType.VarChar).Value = productGroupId ?? "";
                    return SqlReportB4Readers.ReadInventoryStockTable(cmd);
                }
            });
        }

        public DataTable ExecuteStockInOutSummaryRaw(
            DateTime fromDate,
            DateTime toDate,
            string warehouseId,
            string productGroupId)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB4Sql.StockInOutSummary;
                    cmd.Parameters.Add("@TUNGAY", FbDbType.TimeStamp).Value = fromDate.Date;
                    cmd.Parameters.Add("@DENNGAY", FbDbType.TimeStamp).Value = EndOfDay(toDate);
                    cmd.Parameters.Add("@DNHOMMATHANGID", FbDbType.VarChar).Value = productGroupId ?? "";
                    cmd.Parameters.Add("@DKHOID", FbDbType.VarChar).Value = warehouseId ?? "";
                    return SqlReportB4Readers.ReadStockInOutSummaryRaw(cmd);
                }
            });
        }

        public DataTable ExecuteStockInOutDetail(string warehouseId)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB4Sql.StockInOutDetail;
                    cmd.Parameters.Add("@DKHOHANGID", FbDbType.VarChar).Value = warehouseId ?? "";
                    return SqlReportB4Readers.ReadStockInOutDetailTable(cmd);
                }
            });
        }

        public StockCardRawData ExecuteStockCardRaw(
            DateTime fromDate,
            DateTime toDate,
            string productId,
            string warehouseId)
        {
            DateTime from = fromDate.Date;
            DateTime to = EndOfDay(toDate);
            string prod = productId ?? "";
            string wh = warehouseId ?? "";

            return DbHelper.Read(_databasePath, conn =>
            {
                var raw = new StockCardRawData();
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB4Sql.StockCardOpening;
                    cmd.Parameters.Add("@TUNGAY", FbDbType.TimeStamp).Value = from;
                    cmd.Parameters.Add("@DMATHANGID", FbDbType.VarChar).Value = prod;
                    cmd.Parameters.Add("@DKHOID", FbDbType.VarChar).Value = wh;
                    raw.OpeningQuantity = DbHelper.Dec(cmd.ExecuteScalar());
                }
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB4Sql.StockCardMovements;
                    cmd.Parameters.Add("@TUNGAY", FbDbType.TimeStamp).Value = from;
                    cmd.Parameters.Add("@DENNGAY", FbDbType.TimeStamp).Value = to;
                    cmd.Parameters.Add("@DMATHANGID", FbDbType.VarChar).Value = prod;
                    cmd.Parameters.Add("@DKHOID", FbDbType.VarChar).Value = wh;
                    raw.Movements = SqlReportB4Readers.ReadStockCardMovementsRaw(cmd);
                }
                return raw;
            });
        }

        public DataTable ExecuteExpiryInventoryStock(DateTime toDate, string warehouseId, string productGroupId)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB4Sql.ExpiryInventoryStock;
                    cmd.Parameters.Add("@ToDate", FbDbType.TimeStamp).Value = toDate.Date;
                    cmd.Parameters.Add("@DKHOHANGID", FbDbType.VarChar).Value = warehouseId ?? "";
                    cmd.Parameters.Add("@DNHOMMATHANGID", FbDbType.VarChar).Value = productGroupId ?? "";
                    return SqlReportB4Readers.ReadExpiryStockTable(cmd);
                }
            });
        }

        public DataTable ExecuteExpiredStock(DateTime toDate, string warehouseId, string productGroupId)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB4Sql.ExpiredStock;
                    cmd.Parameters.Add("@ToDate", FbDbType.TimeStamp).Value = toDate.Date;
                    cmd.Parameters.Add("@DKHOHANGID", FbDbType.VarChar).Value = warehouseId ?? "";
                    cmd.Parameters.Add("@DNHOMMATHANGID", FbDbType.VarChar).Value = productGroupId ?? "";
                    return SqlReportB4Readers.ReadExpiryStockTable(cmd);
                }
            });
        }

        public DataTable ExecuteStockByExpiry(
            DateTime fromDate,
            DateTime toDate,
            string warehouseId,
            string productGroupId)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB4Sql.StockByExpiry;
                    cmd.Parameters.Add("@FromDate", FbDbType.TimeStamp).Value = fromDate.Date;
                    cmd.Parameters.Add("@ToDate", FbDbType.TimeStamp).Value = EndOfDay(toDate);
                    cmd.Parameters.Add("@DKHOHANGID", FbDbType.VarChar).Value = warehouseId ?? "";
                    cmd.Parameters.Add("@DNHOMMATHANGID", FbDbType.VarChar).Value = productGroupId ?? "";
                    return SqlReportB4Readers.ReadExpiryStockTable(cmd);
                }
            });
        }
    }
}
