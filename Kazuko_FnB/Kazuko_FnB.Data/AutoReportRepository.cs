using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Repository chỉ đọc cho máy báo cáo tự sinh (SREPORT, SREPORTTEMPLATE, SCOLUMN, STABLEDESC, danh mục lọc).
    /// Mọi câu SQL tham số hóa; toàn bộ cột tiền/số thực chuyển sang kiểu decimal (không double/float).
    /// Tuyệt đối không ghi vào bất kỳ bảng nào.
    /// </summary>
    public sealed class AutoReportRepository
    {
        private readonly string _databasePath;

        public AutoReportRepository(string databasePath)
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

        /// <summary>Tìm ID đầy đủ của báo cáo đang hoạt động (STATUS = 30) theo tiền tố 8 ký tự.</summary>
        public string FindReportIdByPrefix(string prefix)
        {
            if (string.IsNullOrWhiteSpace(prefix))
                return "";
            return DbHelper.Read(_databasePath, conn =>
                (DbHelper.Str(DbHelper.Scalar(conn, null,
                    "SELECT FIRST 1 ID FROM SREPORT WHERE STATUS = @S AND LOWER(ID) STARTING WITH CAST(@P AS VARCHAR(36))",
                    "@S", ReportMenuConstants.ActiveStatus,
                    "@P", prefix.Trim().ToLowerInvariant())) ?? "").Trim());
        }

        /// <summary>Đọc toàn bộ danh mục bảng (STABLEDESC) và cột (SCOLUMN) để dựng SQL tự sinh.</summary>
        public AutoReportSchemaCatalog LoadSchemaCatalog()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                var catalog = new AutoReportSchemaCatalog();

                DataTable dtTables = DbHelper.Table(conn, null, "SELECT ID, NAME FROM STABLEDESC");
                foreach (DataRow r in dtTables.Rows)
                {
                    string id = (DbHelper.Str(r["ID"]) ?? "").Trim();
                    string name = (DbHelper.Str(r["NAME"]) ?? "").Trim().ToUpperInvariant();
                    if (id.Length > 0 && name.Length > 0)
                        catalog.TablesById[id] = new AutoReportTableMeta { Id = id, Name = name };
                }

                DataTable dtCols = DbHelper.Table(conn, null,
                    "SELECT ID, NAME, CAPTION, STABLEDESCID, REFTABLEID, FORMAT FROM SCOLUMN");
                foreach (DataRow r in dtCols.Rows)
                {
                    string id = (DbHelper.Str(r["ID"]) ?? "").Trim();
                    string name = (DbHelper.Str(r["NAME"]) ?? "").Trim().ToUpperInvariant();
                    if (id.Length == 0 || name.Length == 0)
                        continue;
                    catalog.ColumnsById[id] = new AutoReportColumnMeta
                    {
                        Id = id,
                        Name = name,
                        Caption = (DbHelper.Str(r["CAPTION"]) ?? "").Trim(),
                        TableDescId = (DbHelper.Str(r["STABLEDESCID"]) ?? "").Trim(),
                        RefTableId = (DbHelper.Str(r["REFTABLEID"]) ?? "").Trim(),
                        Format = (DbHelper.Str(r["FORMAT"]) ?? "").Trim()
                    };
                }

                return catalog;
            });
        }

        /// <summary>Đọc cấu hình SREPORT (MASTERVIEW, FILTERCONFIG, LASTTEMPLATEID) và mọi mẫu trong SREPORTTEMPLATE.</summary>
        public AutoReportDefinition LoadDefinition(string reportId)
        {
            if (string.IsNullOrWhiteSpace(reportId))
                return null;

            string key = reportId.Trim();
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dtRep = DbHelper.Table(conn, null,
                    "SELECT FIRST 1 ID, NAME, LASTTEMPLATEID, SQLMODE, MASTERVIEW, FILTERCONFIG " +
                    "FROM SREPORT WHERE ID = @Id",
                    "@Id", key);
                if (dtRep.Rows.Count == 0)
                    return null;

                DataRow row = dtRep.Rows[0];
                string masterXml = SqlReportParamsParser.DecodeBlobOrString(row["MASTERVIEW"]);
                string filterXml = SqlReportParamsParser.DecodeBlobOrString(row["FILTERCONFIG"]);

                var def = new AutoReportDefinition
                {
                    ReportId = (DbHelper.Str(row["ID"]) ?? "").Trim(),
                    ReportName = (DbHelper.Str(row["NAME"]) ?? "").Trim(),
                    LastTemplateId = (DbHelper.Str(row["LASTTEMPLATEID"]) ?? "").Trim(),
                    SqlMode = DbHelper.Int(row["SQLMODE"]),
                    MasterViewXml = masterXml,
                    FilterConfigXml = filterXml
                };
                def.MasterFields.AddRange(AutoReportXmlParser.ParseMasterView(masterXml));
                def.FilterConfigs.AddRange(AutoReportXmlParser.ParseFilterConfig(filterXml));

                DataTable dtTpl = DbHelper.Table(conn, null,
                    "SELECT ID, NAME, SREPORTID, AUTOGENREPORT, CONFIG, TEMPLATE " +
                    "FROM SREPORTTEMPLATE WHERE SREPORTID = @Id ORDER BY NAME",
                    "@Id", def.ReportId);

                foreach (DataRow tr in dtTpl.Rows)
                {
                    string tplId = (DbHelper.Str(tr["ID"]) ?? "").Trim();
                    string cfgXml = SqlReportParamsParser.DecodeBlobOrString(tr["CONFIG"]);
                    bool hasFrx = !string.IsNullOrWhiteSpace(SqlReportParamsParser.DecodeBlobOrString(tr["TEMPLATE"]));
                    if (string.IsNullOrWhiteSpace(cfgXml)
                        && !string.Equals(tplId, def.LastTemplateId, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    string tplName = (DbHelper.Str(tr["NAME"]) ?? "").Trim();
                    var tpl = new AutoReportTemplateInfo
                    {
                        Id = tplId,
                        Name = tplName.Length > 0 ? tplName : tplId,
                        ReportId = (DbHelper.Str(tr["SREPORTID"]) ?? "").Trim(),
                        AutoGenReport = DbHelper.Int(tr["AUTOGENREPORT"]),
                        HasFrxTemplate = hasFrx,
                        ConfigXml = cfgXml
                    };
                    tpl.Columns.AddRange(AutoReportXmlParser.ParseTemplateConfig(cfgXml));
                    def.Templates.Add(tpl);
                }

                return def;
            });
        }

        /// <summary>
        /// Đọc danh sách mục chọn cho ô lọc khóa ngoại (ID, NAME từ bảng tham chiếu STATUS = 30)
        /// hoặc ô lọc cột chữ (DISTINCT NAME của bảng nguồn STATUS = 30).
        /// </summary>
        public List<SqlReportLookupItem> LoadFilterLookupItems(AutoReportFilterField filter)
        {
            var list = new List<SqlReportLookupItem>();
            if (filter == null || !filter.IsResolved)
                return list;

            if (filter.Kind == AutoReportFilterKind.ForeignKey)
            {
                string tableName = (filter.RefTableName ?? "").Trim().ToUpperInvariant();
                if (!CatalogRepository.IsIdentifier(tableName))
                    return list;

                return DbHelper.Read(_databasePath, conn => ReadForeignKeyLookup(conn, tableName));
            }

            if (filter.Kind == AutoReportFilterKind.TextChoice)
            {
                string tableName = (filter.TableName ?? "").Trim().ToUpperInvariant();
                string colName = (filter.ColumnName ?? "").Trim().ToUpperInvariant();
                if (!CatalogRepository.IsIdentifier(tableName) || !CatalogRepository.IsIdentifier(colName))
                    return list;

                return DbHelper.Read(_databasePath, conn => ReadTextChoiceLookup(conn, tableName, colName));
            }

            return list;
        }

        /// <summary>Thực thi câu SQL đã dựng (tham số hóa) và trả về DataTable "Table0" dùng kiểu decimal cho mọi cột số thực.</summary>
        public DataTable ExecuteQuery(AutoReportBuiltQuery query)
        {
            if (query == null || string.IsNullOrWhiteSpace(query.Sql))
                return new DataTable("Table0");

            return ExecuteSqlCore(query.Sql, query.Parameters);
        }

        /// <summary>Thực thi câu SQL chuẩn cùng tập tham số (phục vụ selftest đối chiếu từng dòng).</summary>
        public DataTable ExecuteRawSql(string sql, IList<AutoReportSqlParam> parameters)
        {
            if (string.IsNullOrWhiteSpace(sql))
                return new DataTable("Table0");

            return ExecuteSqlCore(sql, parameters);
        }

        private DataTable ExecuteSqlCore(string sql, IList<AutoReportSqlParam> parameters)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = sql;
                    if (parameters != null)
                    {
                        for (int i = 0; i < parameters.Count; i++)
                        {
                            AutoReportSqlParam p = parameters[i];
                            if (p == null || string.IsNullOrWhiteSpace(p.Name))
                                continue;
                            cmd.Parameters.Add(p.Name, MapParamType(p.ParamType)).Value = p.Value ?? DBNull.Value;
                        }
                    }

                    return ReadTableAsDecimal(cmd);
                }
            });
        }

        private static DataTable ReadTableAsDecimal(FbCommand cmd)
        {
            var dt = new DataTable("Table0");
            using (FbDataReader r = cmd.ExecuteReader())
            {
                int fieldCount = r.FieldCount;
                var isDecimalCol = new bool[fieldCount];
                var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                for (int i = 0; i < fieldCount; i++)
                {
                    string rawName = (r.GetName(i) ?? "").Trim();
                    if (rawName.Length == 0)
                        rawName = "COL" + i.ToString(CultureInfo.InvariantCulture);
                    string colName = rawName;
                    int suffix = 2;
                    while (!usedNames.Add(colName))
                        colName = rawName + "_" + (suffix++).ToString(CultureInfo.InvariantCulture);

                    Type srcType = r.GetFieldType(i) ?? typeof(string);
                    if (srcType == typeof(double) || srcType == typeof(float) || srcType == typeof(decimal))
                    {
                        isDecimalCol[i] = true;
                        dt.Columns.Add(colName, typeof(decimal));
                    }
                    else
                    {
                        dt.Columns.Add(colName, srcType);
                    }
                }

                while (r.Read())
                {
                    DataRow row = dt.NewRow();
                    for (int i = 0; i < fieldCount; i++)
                    {
                        object v = r.IsDBNull(i) ? null : r.GetValue(i);
                        if (isDecimalCol[i])
                        {
                            row[i] = v == null ? 0m : Convert.ToDecimal(v, CultureInfo.InvariantCulture);
                        }
                        else if (v == null)
                        {
                            row[i] = DBNull.Value;
                        }
                        else if (dt.Columns[i].DataType == typeof(string))
                        {
                            row[i] = Convert.ToString(v, CultureInfo.InvariantCulture) ?? "";
                        }
                        else
                        {
                            row[i] = v;
                        }
                    }
                    dt.Rows.Add(row);
                }
            }
            return dt;
        }

        private static List<SqlReportLookupItem> ReadForeignKeyLookup(FbConnection conn, string tableName)
        {
            var list = new List<SqlReportLookupItem>();
            if (!CatalogRepository.TableExists(conn, tableName))
                return list;

            List<string> cols = CatalogRepository.ReadTableColumns(conn, tableName);
            if (!cols.Contains("ID") || !cols.Contains("NAME"))
                return list;

            bool hasStatus = cols.Contains("STATUS")
                && !string.Equals(tableName, "TLUUVET", StringComparison.OrdinalIgnoreCase);
            bool isEmployee = string.Equals(tableName, "DNHANVIEN", StringComparison.OrdinalIgnoreCase) && cols.Contains("ITEMTYPE");
            bool isItemTypeFiltered = cols.Contains("ITEMTYPE")
                && (string.Equals(tableName, WarehouseText.TableName, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(tableName, CashReasonRepository.TableName, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(tableName, BankAccountRepository.TableName, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(tableName, ShiftText.TableName, StringComparison.OrdinalIgnoreCase));

            var where = new List<string>();
            if (hasStatus)
                where.Add("STATUS = @S");
            if (isEmployee)
                where.Add("(ITEMTYPE IS NULL OR ITEMTYPE = 0)");
            else if (isItemTypeFiltered)
                where.Add(WarehouseRepository.WarehouseItemFilter);

            string sql = "SELECT \"ID\", \"NAME\" FROM \"" + tableName + "\""
                + (where.Count > 0 ? " WHERE " + string.Join(" AND ", where.ToArray()) : "")
                + " ORDER BY \"NAME\"";

            using (FbCommand cmd = conn.CreateCommand())
            {
                cmd.CommandText = sql;
                if (hasStatus)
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

        private static List<SqlReportLookupItem> ReadTextChoiceLookup(FbConnection conn, string tableName, string colName)
        {
            var list = new List<SqlReportLookupItem>();
            if (!CatalogRepository.TableExists(conn, tableName))
                return list;

            List<string> cols = CatalogRepository.ReadTableColumns(conn, tableName);
            if (!cols.Contains(colName))
                return list;

            bool hasStatus = cols.Contains("STATUS")
                && !string.Equals(tableName, "TLUUVET", StringComparison.OrdinalIgnoreCase);
            bool isEmployee = string.Equals(tableName, "DNHANVIEN", StringComparison.OrdinalIgnoreCase) && cols.Contains("ITEMTYPE");
            bool isItemTypeFiltered = cols.Contains("ITEMTYPE")
                && (string.Equals(tableName, WarehouseText.TableName, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(tableName, CashReasonRepository.TableName, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(tableName, BankAccountRepository.TableName, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(tableName, ShiftText.TableName, StringComparison.OrdinalIgnoreCase));

            var where = new List<string>();
            where.Add("\"" + colName + "\" IS NOT NULL");
            if (hasStatus)
                where.Add("STATUS = @S");
            if (isEmployee)
                where.Add("(ITEMTYPE IS NULL OR ITEMTYPE = 0)");
            else if (isItemTypeFiltered)
                where.Add(WarehouseRepository.WarehouseItemFilter);

            string sql = "SELECT DISTINCT \"" + colName + "\" FROM \"" + tableName + "\""
                + " WHERE " + string.Join(" AND ", where.ToArray())
                + " ORDER BY \"" + colName + "\"";

            using (FbCommand cmd = conn.CreateCommand())
            {
                cmd.CommandText = sql;
                if (hasStatus)
                    cmd.Parameters.Add("@S", FbDbType.Integer).Value = ReportMenuConstants.ActiveStatus;
                using (FbDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        string val = (DbHelper.Str(r[0]) ?? "").Trim();
                        if (val.Length == 0)
                            continue;
                        list.Add(new SqlReportLookupItem { Id = val, Name = val });
                    }
                }
            }
            return list;
        }

        private static FbDbType MapParamType(AutoReportParamType paramType)
        {
            switch (paramType)
            {
                case AutoReportParamType.Timestamp:
                    return FbDbType.TimeStamp;
                case AutoReportParamType.Integer:
                    return FbDbType.Integer;
                case AutoReportParamType.Decimal:
                    return FbDbType.Decimal;
                default:
                    return FbDbType.VarChar;
            }
        }
    }
}
