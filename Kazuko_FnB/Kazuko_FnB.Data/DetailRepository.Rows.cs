using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Dòng của một tab: SQL dựng từ tên bảng, cột đã đối chiếu với CSDL; giá trị luôn là tham số.</summary>
    public sealed partial class DetailRepository
    {
        /// <summary>Dòng của tab cho dòng chủ <paramref name="masterId"/>; tab không hợp lệ trả bảng rỗng.</summary>
        public DataTable LoadRows(DetailTab tab, string masterId)
        {
            if (tab == null || string.IsNullOrEmpty(masterId) || tab.Columns == null || tab.Columns.Count == 0
                || !IsIdentifier(tab.TableName) || !IsIdentifier(tab.KeyColumn)
                || (tab.LinkTable != null && !IsIdentifier(tab.LinkTable)))
                return new DataTable();

            return DbHelper.Read(_databasePath, conn =>
            {
                Dictionary<string, int> fields = ReadFields(conn, tab.TableName);
                Dictionary<string, int> keyFields = tab.LinkTable == null ? fields : ReadFields(conn, tab.LinkTable);
                var keys = new List<string> { tab.KeyColumn };
                if (tab.ExtraKeyColumns != null)
                    keys.AddRange(tab.ExtraKeyColumns);
                foreach (string key in keys)
                    if (!IsIdentifier(key) || !keyFields.ContainsKey(key))
                        return new DataTable();

                var sql = new StringBuilder("SELECT ");
                for (int i = 0; i < tab.Columns.Count; i++)
                {
                    DetailColumn c = tab.Columns[i];
                    if (!IsIdentifier(c.SourceColumn) || !fields.ContainsKey(c.SourceColumn) || !IsIdentifier(c.Field)
                        || (c.RefTable != null && (!IsIdentifier(c.RefTable) || !IsIdentifier(c.RefField))))
                        return new DataTable();
                    if (i > 0)
                        sql.Append(", ");
                    if (c.RefTable == null)
                        sql.Append("X.\"").Append(c.SourceColumn).Append('"');
                    else
                        sql.Append("(SELECT FIRST 1 R.\"").Append(c.RefField).Append("\" FROM \"").Append(c.RefTable)
                            .Append("\" R WHERE R.ID = X.\"").Append(c.SourceColumn).Append("\")");
                    sql.Append(" AS \"").Append(c.Field).Append('"');
                }
                if (fields.ContainsKey("ID"))
                    sql.Append(", X.\"ID\" AS \"__ROWID\"");

                var args = new List<object> { "@M", masterId };
                sql.Append(" FROM \"").Append(tab.TableName).Append("\" X WHERE ");
                if (tab.LinkTable == null)
                    sql.Append(KeyCondition("X", keys));
                else
                {
                    string parentKey = tab.TableName + "ID";
                    if (!keyFields.ContainsKey(parentKey))
                        return new DataTable();
                    sql.Append("EXISTS (SELECT 1 FROM \"").Append(tab.LinkTable).Append("\" C WHERE C.\"")
                        .Append(parentKey).Append("\" = X.ID AND ").Append(KeyCondition("C", keys)).Append(')');
                }
                if (tab.Loai >= 0 && fields.ContainsKey("LOAI"))
                {
                    sql.Append(" AND X.LOAI = @L");
                    args.Add("@L");
                    args.Add(tab.Loai);
                }
                if (fields.ContainsKey("STATUS"))
                {
                    sql.Append(" AND X.STATUS = @S");
                    args.Add("@S");
                    args.Add(ActiveStatus);
                }
                AppendStoreScope(conn, sql, args, tab, fields);
                if (fields.ContainsKey("NGAY"))
                    sql.Append(" ORDER BY X.NGAY DESC").Append(fields.ContainsKey("TIMECREATED") ? ", X.TIMECREATED DESC" : "");
                else if (fields.ContainsKey("NAME"))
                    sql.Append(" ORDER BY X.NAME");
                else if (fields.ContainsKey("TIMECREATED"))
                    sql.Append(" ORDER BY X.TIMECREATED");

                return DbHelper.Table(conn, null, sql.ToString(), args.ToArray());
            });
        }

        private static string KeyCondition(string alias, List<string> keys)
        {
            var parts = new List<string>();
            foreach (string key in keys)
                parts.Add(alias + ".\"" + key + "\" = @M");
            return "(" + string.Join(" OR ", parts.ToArray()) + ")";
        }

        /// <summary>
        /// Người không phải admin: chứng từ kho và phiếu thu chi chỉ trong cửa hàng, kho của mình, cùng điều kiện
        /// với màn phiếu tương ứng (nhập, kiểm kê theo kho nhập; xuất theo kho xuất; chuyển kho theo một trong hai).
        /// </summary>
        private void AppendStoreScope(FbConnection conn, StringBuilder sql, List<object> args, DetailTab tab,
            Dictionary<string, int> fields)
        {
            if (_access.IsAdmin || (tab.TableName != "TDONHANG" && tab.TableName != "TTHUCHI"))
                return;

            var stores = new List<string>();
            if (_access.StoreIds != null)
                stores.AddRange(_access.StoreIds);
            if (stores.Count == 0 && !string.IsNullOrEmpty(_access.UserId))
            {
                DataTable t = DbHelper.Table(conn, null,
                    "SELECT DCUAHANGID FROM TNGUOIDUNGTHEOCUAHANG WHERE SUSERID = @U", "@U", _access.UserId);
                foreach (DataRow r in t.Rows)
                    stores.Add(DbHelper.Str(r["DCUAHANGID"]));
            }
            if (stores.Count == 0)
            {
                sql.Append(" AND 1 = 0");
                return;
            }

            var names = new List<string>();
            for (int i = 0; i < stores.Count; i++)
            {
                names.Add("@C" + i);
                args.Add("@C" + i);
                args.Add(stores[i]);
            }
            string list = string.Join(", ", names.ToArray());
            if (tab.TableName == "TTHUCHI")
            {
                sql.Append(" AND X.DCUAHANGID IN (").Append(list).Append(')');
                return;
            }
            string warehouses = " IN (SELECT K.ID FROM DKHOHANG K WHERE K.DCUAHANGID IN (" + list + "))";
            if (tab.Loai == 1 || tab.Loai == 4)
                sql.Append(" AND X.DKHONHAPID").Append(warehouses);
            else if (tab.Loai == 2)
                sql.Append(" AND X.DKHOXUATID").Append(warehouses);
            else if (tab.Loai == 3)
                sql.Append(" AND (X.DKHOXUATID").Append(warehouses).Append(" OR X.DKHONHAPID").Append(warehouses).Append(')');
            else
                sql.Append(" AND (X.DCUAHANGID IN (").Append(list).Append(") OR X.DKHOXUATID").Append(warehouses).Append(')');
        }
    }
}
