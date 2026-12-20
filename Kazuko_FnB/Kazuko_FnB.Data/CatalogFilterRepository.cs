using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Đọc/ghi STABLEDESC.FILTERCONFIG và giá trị các cột lọc của danh mục.</summary>
    public sealed class CatalogFilterRepository
    {
        private const string RecipeTable = "DDINHLUONG";
        private const string RecipeParent = "DMATHANGID";
        private const int IdBatchSize = 200;
        private static readonly string[] RecipeColumns = { "NOTE", "DMATHANGID", "DVATTUID" };

        private static readonly HashSet<string> SystemColumns = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "ID", "STATUS", "USERMODIFIEDID", "TIMEMODIFIED", "TIMECREATED", "USERCREATEDID",
            "SORTORDER", "PARENTID", "PARENTDIR", "ITEMTYPE", "AUTOID", "SIMAGEID"
        };

        private readonly string _databasePath;

        public CatalogFilterRepository(string databasePath)
        {
            _databasePath = databasePath;
        }

        /// <param name="formName">SFORM.NAME khi màn giữ cấu hình ở SFORM; cột vẫn lấy theo tableName.</param>
        public CatalogFilterSetup LoadSetup(string tableName, string formName = null)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable head = DbHelper.Table(conn, null,
                    "SELECT FIRST 1 ID, DESCRIPTION, FILTERCONFIG FROM STABLEDESC WHERE NAME = @n", "@n", tableName);
                if (head.Rows.Count == 0)
                    throw new InvalidOperationException("Không tìm thấy định nghĩa bảng " + tableName + ".");
                DataRow h = head.Rows[0];
                var setup = new CatalogFilterSetup
                {
                    StableDescId = Convert.ToString(h["ID"]),
                    TableName = tableName,
                    TableCaption = Text(h["DESCRIPTION"], tableName),
                    Xml = DecodeXml(h["FILTERCONFIG"])
                };
                setup.Columns.AddRange(ReadColumns(conn, setup.StableDescId, tableName, setup.TableCaption, null, false));
                if (string.Equals(tableName, "DMATHANG", StringComparison.OrdinalIgnoreCase))
                {
                    DataTable child = DbHelper.Table(conn, null,
                        "SELECT FIRST 1 ID, DESCRIPTION FROM STABLEDESC WHERE NAME = @n", "@n", RecipeTable);
                    if (child.Rows.Count > 0)
                        setup.Columns.AddRange(ReadColumns(conn, Convert.ToString(child.Rows[0]["ID"]), RecipeTable,
                            Text(child.Rows[0]["DESCRIPTION"], "Định lượng"), RecipeColumns, true));
                }

                if (formName != null)
                {
                    DataTable form = DbHelper.Table(conn, null,
                        "SELECT FIRST 1 ID, FILTERCONFIG FROM SFORM WHERE NAME = @n", "@n", formName);
                    if (form.Rows.Count == 0)
                        throw new InvalidOperationException("Không tìm thấy định nghĩa màn " + formName + ".");
                    setup.FormName = formName;
                    setup.FormId = Convert.ToString(form.Rows[0]["ID"]);
                    setup.Xml = DecodeXml(form.Rows[0]["FILTERCONFIG"]);
                }
                return setup;
            });
        }

        /// <summary>Chỉ nạp danh sách mục chọn cho các bảng tham chiếu đang thật sự dùng làm ô lọc (tránh đọc cả bảng lớn như TDONHANG).</summary>
        public void LoadChoices(CatalogFilterSetup setup, ICollection<string> refTables)
        {
            if (setup == null || refTables == null || refTables.Count == 0)
                return;
            var need = new List<string>();
            foreach (string table in refTables)
            {
                if (string.IsNullOrEmpty(table))
                    continue;
                string upper = table.ToUpperInvariant();
                if (!setup.Choices.ContainsKey(upper) && !need.Contains(upper) && CatalogRepository.IsIdentifier(upper))
                    need.Add(upper);
            }
            if (need.Count == 0)
                return;
            DbHelper.Read(_databasePath, conn =>
            {
                foreach (string table in need)
                {
                    if (CatalogRepository.TableExists(conn, table))
                        setup.Choices[table] = ReadChoices(conn, table);
                }
                return true;
            });
        }

        /// <summary>Chỉ đọc giá trị cột lọc cho đúng các bản ghi có ID trong danh sách, tham số hóa và chia lô (tránh đọc cả bảng chứng từ).</summary>
        public CatalogFilterData LoadDataByIds(CatalogFilterSetup setup, ICollection<string> ids)
        {
            var data = new CatalogFilterData();
            if (setup == null || ids == null || ids.Count == 0)
                return data;
            if (!CatalogRepository.IsIdentifier(setup.TableName))
                return data;

            var distinctIds = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in ids)
                if (!string.IsNullOrEmpty(id) && seen.Add(id))
                    distinctIds.Add(id);
            if (distinctIds.Count == 0)
                return data;

            List<CatalogFilterColumn> main = setup.Columns.Where(c => !c.IsChild && !c.IsBuiltIn).ToList();
            List<CatalogFilterColumn> child = setup.Columns.Where(c => c.IsChild).ToList();
            if (main.Count == 0)
                return data;

            return DbHelper.Read(_databasePath, conn =>
            {
                ReadBatches(conn, Select("ID", main, setup.TableName) + " WHERE \"ID\" IN (", distinctIds, main,
                    delegate(string id, Dictionary<string, object> values) { data.Rows[id] = values; });
                if (child.Count > 0)
                    ReadBatches(conn, Select(RecipeParent, child, RecipeTable) + " WHERE STATUS = 30 AND \"" + RecipeParent + "\" IN (",
                        distinctIds, child, delegate(string id, Dictionary<string, object> values) { AddChild(data, id, values); });
                return data;
            });
        }

        private static void ReadBatches(FbConnection conn, string prefix, List<string> ids,
            List<CatalogFilterColumn> columns, Action<string, Dictionary<string, object>> add)
        {
            for (int offset = 0; offset < ids.Count; offset += IdBatchSize)
            {
                int take = Math.Min(IdBatchSize, ids.Count - offset);
                var sql = new StringBuilder(prefix);
                var args = new object[take * 2];
                for (int i = 0; i < take; i++)
                {
                    if (i > 0)
                        sql.Append(", ");
                    string param = "@id" + i;
                    sql.Append(param);
                    args[i * 2] = param;
                    args[i * 2 + 1] = ids[offset + i];
                }
                sql.Append(')');
                Read(conn, sql.ToString(), columns, add, args);
            }
        }

        private static void AddChild(CatalogFilterData data, string parentId, Dictionary<string, object> values)
        {
            List<Dictionary<string, object>> list;
            if (!data.ChildRows.TryGetValue(parentId, out list))
                data.ChildRows[parentId] = list = new List<Dictionary<string, object>>();
            list.Add(values);
        }

        public CatalogFilterData LoadData(CatalogFilterSetup setup)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                var data = new CatalogFilterData();
                List<CatalogFilterColumn> main = setup.Columns.Where(c => !c.IsChild && !c.IsBuiltIn).ToList();
                Read(conn, Select("ID", main, setup.TableName), main, delegate(string id, Dictionary<string, object> values)
                {
                    data.Rows[id] = values;
                });

                List<CatalogFilterColumn> child = setup.Columns.Where(c => c.IsChild).ToList();
                if (child.Count > 0)
                {
                    string sql = Select(RecipeParent, child, RecipeTable) + " WHERE STATUS = 30";
                    Read(conn, sql, child, delegate(string id, Dictionary<string, object> values) { AddChild(data, id, values); });
                }
                return data;
            });
        }

        /// <summary>Ghi cấu hình (UTF-8 không BOM) và lưu vết trong cùng một transaction.</summary>
        public void Save(CatalogFilterSetup setup, string xml, IEnumerable<ActivityLogEntry> entries)
        {
            bool onForm = setup.FormName != null;
            string sql = onForm
                ? "UPDATE SFORM SET FILTERCONFIG = @x WHERE ID = @id"
                : "UPDATE STABLEDESC SET FILTERCONFIG = @x WHERE ID = @id";
            byte[] bytes = new UTF8Encoding(false).GetBytes(xml);
            DbHelper.InTransaction(_databasePath, delegate(FbConnection conn, FbTransaction tx)
            {
                if (DbHelper.Exec(conn, tx, sql, "@x", bytes, "@id", onForm ? setup.FormId : setup.StableDescId) != 1)
                    throw new InvalidOperationException("Không ghi được cấu hình bộ lọc.");
                if (entries != null)
                    ActivityLogRepository.InsertBatch(conn, tx, entries);
            });
        }

        private static List<CatalogFilterColumn> ReadColumns(FbConnection conn, string stableDescId, string table,
            string tableCaption, string[] only, bool isChild)
        {
            var list = new List<CatalogFilterColumn>();
            if (!CatalogRepository.IsIdentifier(table) || !CatalogRepository.TableExists(conn, table))
                return list;
            List<string> real = CatalogRepository.ReadTableColumns(conn, table);
            DataTable sc = DbHelper.Table(conn, null,
                "SELECT c.ID, c.NAME, c.CAPTION, c.CONTROLTYPE, c.FORMAT, " +
                "(SELECT r.NAME FROM STABLEDESC r WHERE r.ID = c.REFTABLEID) AS REFNAME " +
                "FROM SCOLUMN c WHERE c.STABLEDESCID = @id AND c.STATUS = 30", "@id", stableDescId);
            var done = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string name in only ?? real.ToArray())
            {
                DataRow r = sc.Rows.Cast<DataRow>().FirstOrDefault(x =>
                    string.Equals(Text(x["NAME"], ""), name, StringComparison.OrdinalIgnoreCase));
                if (r == null || !real.Contains(name) || SystemColumns.Contains(name) || !done.Add(name))
                    continue;

                string control = Text(r["CONTROLTYPE"], "Text");
                string refTable = Text(r["REFNAME"], "").ToUpperInvariant();
                CatalogFilterKind kind;
                if (control == "Text")
                    kind = CatalogFilterKind.Text;
                else if (control == "CheckBox")
                    kind = CatalogFilterKind.Flag;
                else if (control == "Date" && !string.Equals(Text(r["FORMAT"], ""), "TIME", StringComparison.OrdinalIgnoreCase)) // cột giờ cũng khai là Date
                    kind = CatalogFilterKind.Date;
                else if (control == "Lookup" && CatalogRepository.IsIdentifier(refTable)
                         && CatalogRepository.TableExists(conn, refTable))
                    kind = CatalogFilterKind.Choice;
                else
                    continue; // số, ảnh, ẩn: không đưa vào bộ lọc

                list.Add(new CatalogFilterColumn
                {
                    ColId = Convert.ToString(r["ID"]),
                    TableName = table,
                    ColumnName = name,
                    Caption = Text(r["CAPTION"], name == "NOTE" ? "Ghi chú" : name),
                    TableCaption = tableCaption,
                    Kind = kind,
                    RefTable = kind == CatalogFilterKind.Choice ? refTable : null,
                    IsChild = isChild
                });
            }
            return list;
        }

        /// <summary>Mục chọn của một bảng tham chiếu, xếp theo cây nếu bảng có PARENTID.</summary>
        private static List<CatalogFilterChoice> ReadChoices(FbConnection conn, string table)
        {
            var result = new List<CatalogFilterChoice>();
            List<string> cols = CatalogRepository.ReadTableColumns(conn, table);
            if (!cols.Contains("ID") || !cols.Contains("NAME"))
                return result;
            bool tree = cols.Contains("PARENTID");
            var sql = new StringBuilder("SELECT \"ID\", \"NAME\"");
            if (tree)
                sql.Append(", \"PARENTID\"");
            sql.Append(" FROM \"").Append(table).Append('"');
            if (cols.Contains("STATUS"))
                sql.Append(" WHERE STATUS = 30");
            sql.Append(" ORDER BY ").Append(cols.Contains("SORTORDER") ? "\"SORTORDER\", " : "").Append("\"NAME\"");

            var all = new List<CatalogFilterChoice>();
            using (FbCommand cmd = DbHelper.Command(conn, null, sql.ToString()))
            using (FbDataReader r = cmd.ExecuteReader())
                while (r.Read())
                    all.Add(new CatalogFilterChoice
                    {
                        Id = Convert.ToString(r[0]),
                        Name = r[1] is DBNull ? "" : Convert.ToString(r[1]),
                        ParentId = tree && !(r[2] is DBNull) ? Convert.ToString(r[2]) : null
                    });
            if (!tree)
                return all;

            var ids = new HashSet<string>(all.Select(c => c.Id), StringComparer.Ordinal);
            ILookup<string, CatalogFilterChoice> byParent = all.ToLookup(
                c => c.ParentId != null && c.ParentId != c.Id && ids.Contains(c.ParentId) ? c.ParentId : "");
            AddBranch(result, byParent, "", 0);
            return result;
        }

        private static void AddBranch(List<CatalogFilterChoice> into, ILookup<string, CatalogFilterChoice> byParent,
            string parent, int depth)
        {
            if (depth > 32)
                return;
            foreach (CatalogFilterChoice c in byParent[parent])
            {
                c.Depth = depth;
                into.Add(c);
                AddBranch(into, byParent, c.Id, depth + 1);
            }
        }

        // Tên bảng/cột đã kiểm với RDB$ ở ReadColumns, không lấy từ người dùng.
        private static string Select(string idColumn, List<CatalogFilterColumn> columns, string table)
        {
            var sql = new StringBuilder("SELECT \"").Append(idColumn).Append('"');
            foreach (CatalogFilterColumn c in columns)
                sql.Append(", \"").Append(c.ColumnName).Append('"');
            return sql.Append(" FROM \"").Append(table).Append('"').ToString();
        }

        private static void Read(FbConnection conn, string sql, List<CatalogFilterColumn> columns,
            Action<string, Dictionary<string, object>> add, params object[] args)
        {
            using (FbCommand cmd = DbHelper.Command(conn, null, sql, args))
            using (FbDataReader r = cmd.ExecuteReader())
                while (r.Read())
                {
                    if (r.IsDBNull(0))
                        continue;
                    var values = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < columns.Count; i++)
                        values[columns[i].ColId] = r.IsDBNull(i + 1) ? null : r.GetValue(i + 1);
                    add(Convert.ToString(r[0]), values);
                }
        }

        private static string DecodeXml(object value)
        {
            var bytes = value as byte[];
            string text = bytes != null ? Encoding.UTF8.GetString(bytes) : (value is DBNull ? "" : Convert.ToString(value));
            return (text ?? "").Trim('﻿', ' ', '\r', '\n', '\t', '\0');
        }

        private static string Text(object value, string fallback)
        {
            string s = value is DBNull ? null : Convert.ToString(value);
            return string.IsNullOrWhiteSpace(s) ? fallback : s.Trim();
        }
    }
}
