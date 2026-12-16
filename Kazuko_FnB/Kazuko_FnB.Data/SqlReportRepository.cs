using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Repository chỉ đọc cho khung báo cáo SQL dùng chung (đợt B1 công nợ &amp; tồn quỹ; đợt B2 quản trị ở SqlReportRepository.B2.cs).
    /// Mọi câu SQL tham số hóa; mọi cột tiền trả về trong DataTable "Table0" đều có kiểu decimal (không double).
    /// Không ghi vào bất kỳ bảng nào.
    /// </summary>
    public sealed partial class SqlReportRepository
    {
        private readonly string _databasePath;

        public SqlReportRepository(string databasePath)
        {
            if (string.IsNullOrEmpty(databasePath))
                throw new ArgumentException("Chưa có đường dẫn cơ sở dữ liệu.", "databasePath");
            _databasePath = databasePath;
        }

        public DateTime GetServerDate()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                object v = DbHelper.Scalar(conn, null, "SELECT CURRENT_TIMESTAMP FROM RDB$DATABASE");
                return v == null || v is DBNull ? DbHelper.Now().Date : Convert.ToDateTime(v).Date;
            });
        }

        public SqlReportMetadata LoadMetadata(string reportId)
        {
            SqlReportDefinition def;
            SqlReportRegistry.TryResolve(reportId, out def);

            var meta = new SqlReportMetadata
            {
                ReportId = (reportId ?? "").Trim(),
                ReportName = def != null ? def.DefaultTitle : "",
                Code = def != null ? def.Code : SqlReportCode.None
            };

            if (!string.IsNullOrEmpty(meta.ReportId))
            {
                DbHelper.Read(_databasePath, conn =>
                {
                    DataTable dt = DbHelper.Table(conn, null,
                        "SELECT FIRST 1 ID, NAME, LASTTEMPLATEID, PARAMS FROM SREPORT WHERE ID = @Id",
                        "@Id", meta.ReportId);
                    if (dt.Rows.Count > 0)
                    {
                        DataRow r = dt.Rows[0];
                        string name = (DbHelper.Str(r["NAME"]) ?? "").Trim();
                        if (name.Length > 0)
                            meta.ReportName = name;
                        meta.LastTemplateId = (DbHelper.Str(r["LASTTEMPLATEID"]) ?? "").Trim();
                        meta.ParamsXml = SqlReportParamsParser.DecodeBlobOrString(r["PARAMS"]);
                    }
                    return 0;
                });
            }

            List<SqlReportParamDefinition> parsed = SqlReportParamsParser.Parse(meta.ParamsXml, def);
            meta.Parameters.AddRange(parsed);
            return meta;
        }

        /// <summary>Đọc danh sách mục chọn LOOKUP theo danh sách bảng danh mục được phép (chống nối chuỗi SQL).</summary>
        public List<SqlReportLookupItem> LoadLookupItems(string tableName)
        {
            string key = (tableName ?? "").Trim().ToUpperInvariant();
            if (key == "DNGANHANG")
                key = "DTAIKHOANNGANHANG";
            if (key == "DNHOMHANGHOA")
                key = "DNHOMMATHANG";

            return DbHelper.Read(_databasePath, conn =>
            {
                switch (key)
                {
                    case "DNHOMKHACHHANG":
                        return ReadLookupTable(conn, "SELECT ID, NAME FROM DNHOMKHACHHANG WHERE STATUS = @S ORDER BY SORTORDER, NAME", true);
                    case "DNHOMNHACUNGCAP":
                        return ReadLookupTable(conn, "SELECT ID, NAME FROM DNHOMNHACUNGCAP WHERE STATUS = @S ORDER BY SORTORDER, NAME", true);
                    case "DNHOMMATHANG":
                        return ReadLookupTable(conn, "SELECT ID, NAME FROM DNHOMMATHANG WHERE STATUS = @S ORDER BY SORTORDER, NAME", true);
                    case "DKHACHHANG":
                        return ReadLookupTable(conn, "SELECT ID, NAME FROM DKHACHHANG WHERE STATUS = @S ORDER BY NAME", true);
                    case "DNHACUNGCAP":
                        return ReadLookupTable(conn, "SELECT ID, NAME FROM DNHACUNGCAP WHERE STATUS = @S ORDER BY NAME", true);
                    case "DTAIKHOANNGANHANG":
                        return ReadLookupTable(conn, "SELECT ID, NAME FROM DTAIKHOANNGANHANG WHERE STATUS = @S AND " + BankAccountRepository.BankItemFilter + " ORDER BY NAME", true);
                    case "DKHOHANG":
                        return ReadLookupTable(conn, "SELECT ID, NAME FROM DKHOHANG WHERE STATUS = @S AND " + WarehouseRepository.WarehouseItemFilter + " ORDER BY NAME", true);
                    case "DMATHANG":
                        return ReadLookupTable(conn, "SELECT ID, NAME FROM DMATHANG WHERE STATUS = @S ORDER BY NAME", true);
                    case "SGROUPUSER":
                        return ReadLookupTable(conn, "SELECT ID, NAME FROM SGROUPUSER WHERE STATUS = @S ORDER BY SORTORDER, NAME", true);
                    case "SUSER":
                        return ReadLookupTable(conn, "SELECT ID, CASE WHEN COALESCE(TRIM(NAME), '') = '' THEN COALESCE(USERNAME, '') ELSE NAME END FROM SUSER WHERE STATUS = @S ORDER BY 2", true);
                    case "DLOAIQUY":
                        return LoadFundTypes(conn);
                    default:
                        return new List<SqlReportLookupItem>();
                }
            });
        }

        public DataTable ExecuteCustomerDebtPeriod(DateTime fromDate, DateTime toDate, string customerGroupId)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB1Sql.CustomerDebtPeriod;
                    cmd.Parameters.Add("@FromDate", FbDbType.TimeStamp).Value = fromDate.Date;
                    cmd.Parameters.Add("@ToDate", FbDbType.TimeStamp).Value = EndOfDay(toDate);
                    cmd.Parameters.Add("@DNHOMKHACHID", FbDbType.VarChar).Value = customerGroupId ?? "";
                    return SqlReportReaders.ReadDebtPeriodTable(cmd);
                }
            });
        }

        public DataTable ExecuteSupplierDebtPeriod(DateTime fromDate, DateTime toDate, string supplierGroupId)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB1Sql.SupplierDebtPeriod;
                    cmd.Parameters.Add("@FromDate", FbDbType.TimeStamp).Value = fromDate.Date;
                    cmd.Parameters.Add("@ToDate", FbDbType.TimeStamp).Value = EndOfDay(toDate);
                    cmd.Parameters.Add("@DNHOMKHACHID", FbDbType.VarChar).Value = supplierGroupId ?? "";
                    return SqlReportReaders.ReadDebtPeriodTable(cmd);
                }
            });
        }

        public DataTable ExecuteCustomerDebtReconcile(
            DateTime fromDate,
            DateTime toDate,
            string customerId,
            out DebtReconcileAggregates aggregates)
        {
            DebtReconcileAggregates localAgg = null;
            DateTime from = fromDate.Date;
            DateTime to = EndOfDay(toDate);
            string cust = customerId ?? "";

            DataTable dt = DbHelper.Read(_databasePath, conn =>
            {
                DataTable mainTable;
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB1Sql.CustomerDebtReconcile;
                    cmd.Parameters.Add("@FromDate", FbDbType.TimeStamp).Value = from;
                    cmd.Parameters.Add("@ToDate", FbDbType.TimeStamp).Value = to;
                    cmd.Parameters.Add("@DKHACHHANGID", FbDbType.VarChar).Value = cust;
                    mainTable = SqlReportReaders.ReadReconcileTable(cmd, true);
                }

                localAgg = new DebtReconcileAggregates
                {
                    OpeningBuy = QueryScalarDec(conn, SqlReportB1Sql.CustomerReconcileOpeningBuy, from, to, "@DKHACHHANGID", cust),
                    PeriodBuy = QueryScalarDec(conn, SqlReportB1Sql.CustomerReconcilePeriodBuy, from, to, "@DKHACHHANGID", cust),
                    OpeningPaid = QueryScalarDec(conn, SqlReportB1Sql.CustomerReconcileOpeningPaid, from, to, "@DKHACHHANGID", cust),
                    ClosingBuy = QueryScalarDec(conn, SqlReportB1Sql.CustomerReconcileClosingBuy, from, to, "@DKHACHHANGID", cust),
                    ClosingPaid = QueryScalarDec(conn, SqlReportB1Sql.CustomerReconcileClosingPaid, from, to, "@DKHACHHANGID", cust)
                };
                return mainTable;
            });

            aggregates = localAgg ?? new DebtReconcileAggregates();
            return dt;
        }

        public DataTable ExecuteSupplierDebtReconcile(
            DateTime fromDate,
            DateTime toDate,
            string supplierId,
            out DebtReconcileAggregates aggregates)
        {
            DebtReconcileAggregates localAgg = null;
            DateTime from = fromDate.Date;
            DateTime to = EndOfDay(toDate);
            string sup = supplierId ?? "";

            DataTable dt = DbHelper.Read(_databasePath, conn =>
            {
                DataTable mainTable;
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB1Sql.SupplierDebtReconcile;
                    cmd.Parameters.Add("@FromDate", FbDbType.TimeStamp).Value = from;
                    cmd.Parameters.Add("@ToDate", FbDbType.TimeStamp).Value = to;
                    cmd.Parameters.Add("@DNHACUNGCAPID", FbDbType.VarChar).Value = sup;
                    mainTable = SqlReportReaders.ReadReconcileTable(cmd, false);
                }

                localAgg = new DebtReconcileAggregates
                {
                    OpeningBuy = QueryScalarDec(conn, SqlReportB1Sql.SupplierReconcileOpeningBuy, from, to, "@DNHACUNGCAPID", sup),
                    PeriodBuy = QueryScalarDec(conn, SqlReportB1Sql.SupplierReconcilePeriodBuy, from, to, "@DNHACUNGCAPID", sup),
                    OpeningPaid = QueryScalarDec(conn, SqlReportB1Sql.SupplierReconcileOpeningPaid, from, to, "@DNHACUNGCAPID", sup),
                    ClosingBuy = QueryScalarDec(conn, SqlReportB1Sql.SupplierReconcileClosingBuy, from, to, "@DNHACUNGCAPID", sup),
                    ClosingPaid = QueryScalarDec(conn, SqlReportB1Sql.SupplierReconcileClosingPaid, from, to, "@DNHACUNGCAPID", sup)
                };
                return mainTable;
            });

            aggregates = localAgg ?? new DebtReconcileAggregates();
            return dt;
        }

        public DataTable ExecuteCustomerDebtSummary(string customerGroupId)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB1Sql.CustomerDebtSummary;
                    cmd.Parameters.Add("@DNHOMKHACHID", FbDbType.VarChar).Value = customerGroupId ?? "";
                    return SqlReportReaders.ReadDebtSummaryTable(cmd);
                }
            });
        }

        public DataTable ExecuteSupplierDebtSummary(string supplierGroupId)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB1Sql.SupplierDebtSummaryFixed;
                    cmd.Parameters.Add("@DNHOMNHACUNGCAPID", FbDbType.VarChar).Value = supplierGroupId ?? "";
                    return SqlReportReaders.ReadDebtSummaryTable(cmd);
                }
            });
        }

        public DataTable ExecuteCashFundBalance(
            DateTime fromDate,
            DateTime toDate,
            string fundTypeId,
            string bankAccountId,
            out CashFundOpeningRaw opening)
        {
            CashFundOpeningRaw localOpening = null;
            DateTime from = fromDate.Date;
            DateTime to = EndOfDay(toDate);
            string fundType = fundTypeId ?? "";
            string bankId = bankAccountId ?? "";

            DataTable dt = DbHelper.Read(_databasePath, conn =>
            {
                DataTable mainTable;
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB1Sql.CashFundBalance;
                    cmd.Parameters.Add("@FromDate", FbDbType.TimeStamp).Value = from;
                    cmd.Parameters.Add("@ToDate", FbDbType.TimeStamp).Value = to;
                    cmd.Parameters.Add("@DLOAIQUYID", FbDbType.VarChar).Value = fundType;
                    cmd.Parameters.Add("@DNGANHANGID", FbDbType.VarChar).Value = bankId;
                    mainTable = SqlReportReaders.ReadCashFundTable(cmd);
                }

                decimal voucherOpen = QueryCashFundOpeningDec(conn, SqlReportB1Sql.CashFundVoucherOpening, from, fundType, bankId);
                decimal orderOpen = QueryCashFundOpeningDec(conn, SqlReportB1Sql.CashFundOrderOpening, from, fundType, bankId);
                localOpening = new CashFundOpeningRaw
                {
                    VoucherOpening = voucherOpen,
                    OrderOpening = orderOpen
                };
                return mainTable;
            });

            opening = localOpening ?? new CashFundOpeningRaw();
            return dt;
        }

        // ------------------------------------------------------------------ Helpers

        private static DateTime EndOfDay(DateTime d)
        {
            return new DateTime(d.Year, d.Month, d.Day, 23, 59, 59);
        }

        private static List<SqlReportLookupItem> ReadLookupTable(FbConnection conn, string sql, bool withStatus)
        {
            var list = new List<SqlReportLookupItem>();
            using (FbCommand cmd = conn.CreateCommand())
            {
                cmd.CommandText = sql;
                if (withStatus)
                    cmd.Parameters.Add("@S", FbDbType.Integer).Value = ReportMenuConstants.ActiveStatus;
                using (FbDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        string id = (DbHelper.Str(r[0]) ?? "").Trim();
                        if (id.Length == 0)
                            continue;
                        list.Add(new SqlReportLookupItem
                        {
                            Id = id,
                            Name = (DbHelper.Str(r[1]) ?? "").Trim()
                        });
                    }
                }
            }
            return list;
        }

        private static List<SqlReportLookupItem> LoadFundTypes(FbConnection conn)
        {
            bool hasStatus = TableHasColumn(conn, "DLOAIQUY", "STATUS");
            string sql = hasStatus
                ? "SELECT ID, NAME FROM DLOAIQUY WHERE COALESCE(STATUS, 30) = @S ORDER BY ID"
                : "SELECT ID, NAME FROM DLOAIQUY ORDER BY ID";
            List<SqlReportLookupItem> items = ReadLookupTable(conn, sql, hasStatus);
            if (items.Count == 0)
            {
                items.Add(new SqlReportLookupItem { Id = "0", Name = "Tiền mặt" });
                items.Add(new SqlReportLookupItem { Id = "1", Name = "Ngân hàng" });
                items.Add(new SqlReportLookupItem { Id = "2", Name = "Thẻ" });
            }
            return items;
        }

        private static bool TableHasColumn(FbConnection conn, string tableName, string columnName)
        {
            object v = DbHelper.Scalar(conn, null,
                "SELECT COUNT(*) FROM RDB$RELATION_FIELDS WHERE RDB$RELATION_NAME = @T AND RDB$FIELD_NAME = @C",
                "@T", tableName, "@C", columnName);
            return DbHelper.Int(v) > 0;
        }

        private static decimal QueryScalarDec(
            FbConnection conn,
            string sql,
            DateTime fromDate,
            DateTime toDate,
            string partnerParamName,
            string partnerId)
        {
            using (FbCommand cmd = conn.CreateCommand())
            {
                cmd.CommandText = sql;
                cmd.Parameters.Add("@TUNGAY", FbDbType.TimeStamp).Value = fromDate;
                cmd.Parameters.Add("@DENNGAY", FbDbType.TimeStamp).Value = toDate;
                cmd.Parameters.Add(partnerParamName, FbDbType.VarChar).Value = partnerId ?? "";
                return DbHelper.Dec(cmd.ExecuteScalar());
            }
        }

        private static decimal QueryCashFundOpeningDec(
            FbConnection conn,
            string sql,
            DateTime fromDate,
            string fundTypeId,
            string bankAccountId)
        {
            using (FbCommand cmd = conn.CreateCommand())
            {
                cmd.CommandText = sql;
                cmd.Parameters.Add("@FromDate", FbDbType.TimeStamp).Value = fromDate;
                cmd.Parameters.Add("@DLOAIQUYID", FbDbType.VarChar).Value = fundTypeId ?? "";
                cmd.Parameters.Add("@DNGANHANGID", FbDbType.VarChar).Value = bankAccountId ?? "";
                return DbHelper.Dec(cmd.ExecuteScalar());
            }
        }
    }
}
