using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using System.Xml;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Cột của lưới tab: lấy từ SCOLUMN của bảng đang hiện, thứ tự và ẩn hiện theo cấu hình lưới.</summary>
    public sealed partial class DetailRepository
    {
        private const string BuyPriceFunction = "Xem giá nhập";
        private const int PurchaseLoai = 1;
        private const int FirebirdBlobType = 261;

        private sealed class LayoutRow
        {
            public string ColumnId;
            public bool Visible;
        }

        private sealed class ColumnMeta
        {
            public string Id;
            public DetailColumn Column;
            /// <summary>Cột CODE của bảng được trỏ (nếu có trong siêu dữ liệu): app gốc luôn thêm kèm cột tên.</summary>
            public DetailColumn Code;
            public string CodeColumnId;
        }

        private sealed class RawColumn
        {
            public string Id;
            public string Name;
            public string Caption;
            public string Control;
            public string Format;
            public string RefId;
            public string RefTable;
            public int RefType;
            public string FunctionName;
        }

        private sealed class CodeColumnInfo
        {
            public string Id;
            public string Caption;
        }

        private sealed class BatchColumnMeta
        {
            public readonly Dictionary<string, List<RawColumn>> ColumnsByTableId =
                new Dictionary<string, List<RawColumn>>(StringComparer.Ordinal);
            public readonly Dictionary<string, Dictionary<string, int>> FieldsByTable =
                new Dictionary<string, Dictionary<string, int>>(StringComparer.OrdinalIgnoreCase);
            public readonly Dictionary<string, CodeColumnInfo> CodeByTableId =
                new Dictionary<string, CodeColumnInfo>(StringComparer.Ordinal);
        }

        private static List<LayoutRow> ParseLayout(string base64)
        {
            var rows = new List<LayoutRow>();
            if (string.IsNullOrWhiteSpace(base64))
                return rows;
            XmlDocument doc;
            try
            {
                doc = ParseXml(Encoding.UTF8.GetString(Convert.FromBase64String(base64)));
            }
            catch (FormatException)
            {
                return rows;
            }
            if (doc == null)
                return rows;
            foreach (XmlNode data in doc.SelectNodes("//Data"))
            {
                string id = Text(data, "SCOLUMNID");
                if (string.IsNullOrEmpty(id))
                    continue;
                string use = Text(data, "USE");
                rows.Add(new LayoutRow { ColumnId = id, Visible = use != "0" });
            }
            return rows;
        }

        /// <summary>Lưới chính của form quản lý (dòng Data không có TABLEID) trong AELAYOUT.</summary>
        private static List<LayoutRow> ExtractMainLayout(XmlDocument doc)
        {
            if (doc == null)
                return null;
            foreach (XmlNode data in doc.SelectNodes("/DocumentElement/Data"))
            {
                if (!string.IsNullOrEmpty(Text(data, "TABLEID")))
                    continue;
                List<LayoutRow> rows = ParseLayout(Text(data, "DATA"));
                if (rows.Count > 0)
                    return rows;
            }
            return null;
        }

        /// <summary>
        /// Đọc theo lô toàn bộ SCOLUMN, RDB$RELATION_FIELDS và cột CODE của bảng tham chiếu cho mọi tab sẽ hiện,
        /// trên cùng một kết nối.
        /// </summary>
        private static BatchColumnMeta LoadBatchColumnMeta(FbConnection conn, List<CandidateTab> candidates)
        {
            var meta = new BatchColumnMeta();
            var gridTableIds = new List<string>();
            var seenGridIds = new HashSet<string>(StringComparer.Ordinal);
            var tableNames = new List<string>();
            var seenTables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (CandidateTab c in candidates)
            {
                if (!IsIdentifier(c.Source.GridTable))
                    continue;
                if (!string.IsNullOrEmpty(c.Source.GridTableId) && seenGridIds.Add(c.Source.GridTableId))
                    gridTableIds.Add(c.Source.GridTableId);
                if (seenTables.Add(c.Source.GridTable))
                    tableNames.Add(c.Source.GridTable);
            }
            if (gridTableIds.Count == 0)
                return meta;

            LoadRawColumnsBatch(conn, gridTableIds, meta.ColumnsByTableId, tableNames, seenTables);
            LoadFieldsBatch(conn, tableNames, meta.FieldsByTable);

            var codeTableIds = new List<string>();
            var seenCodeIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (List<RawColumn> cols in meta.ColumnsByTableId.Values)
            {
                foreach (RawColumn col in cols)
                {
                    if (col.Control != "Lookup" || col.RefTable == null || !IsIdentifier(col.RefTable)
                        || col.RefType == 0 || string.IsNullOrEmpty(col.RefId))
                        continue;
                    Dictionary<string, int> refFields;
                    if (meta.FieldsByTable.TryGetValue(col.RefTable, out refFields)
                        && refFields.ContainsKey("NAME") && refFields.ContainsKey("ID")
                        && refFields.ContainsKey("CODE") && seenCodeIds.Add(col.RefId))
                        codeTableIds.Add(col.RefId);
                }
            }
            if (codeTableIds.Count > 0)
                LoadCodeColumnsBatch(conn, codeTableIds, meta.CodeByTableId);

            return meta;
        }

        private static void LoadRawColumnsBatch(FbConnection conn, List<string> tableIds,
            Dictionary<string, List<RawColumn>> map, List<string> tableNames, HashSet<string> seenTables)
        {
            for (int start = 0; start < tableIds.Count; start += InChunkSize)
            {
                int count = Math.Min(InChunkSize, tableIds.Count - start);
                var args = new List<object>();
                string inClause = BuildInClause(tableIds, start, count, "@T", args);
                DataTable sc = DbHelper.Table(conn, null,
                    "SELECT C.STABLEDESCID, C.ID, C.NAME, C.CAPTION, C.CONTROLTYPE, C.FORMAT, " +
                    "R.ID AS REFID, R.NAME AS REFNAME, R.TABLETYPE AS REFTYPE, F.NAME AS FUNCTIONNAME " +
                    "FROM SCOLUMN C LEFT JOIN STABLEDESC R ON R.ID = C.REFTABLEID " +
                    "LEFT JOIN SFUNCTION F ON F.ID = C.SFUNCTIONID " +
                    "WHERE C.STABLEDESCID IN (" + inClause + ") AND C.STATUS = 30", args.ToArray());
                foreach (DataRow r in sc.Rows)
                {
                    string tid = DbHelper.Str(r["STABLEDESCID"]);
                    if (string.IsNullOrEmpty(tid))
                        continue;
                    string control = DbHelper.Str(r["CONTROLTYPE"]) ?? "Text";
                    string refTable = control == "Lookup" ? Upper(DbHelper.Str(r["REFNAME"])) : null;
                    if (refTable != null && IsIdentifier(refTable) && seenTables.Add(refTable))
                        tableNames.Add(refTable);
                    List<RawColumn> list;
                    if (!map.TryGetValue(tid, out list))
                        map[tid] = list = new List<RawColumn>();
                    list.Add(new RawColumn
                    {
                        Id = DbHelper.Str(r["ID"]),
                        Name = Upper(DbHelper.Str(r["NAME"])),
                        Caption = DbHelper.Str(r["CAPTION"]),
                        Control = control,
                        Format = DbHelper.Str(r["FORMAT"]),
                        RefId = DbHelper.Str(r["REFID"]),
                        RefTable = refTable,
                        RefType = DbHelper.Int(r["REFTYPE"]),
                        FunctionName = DbHelper.Str(r["FUNCTIONNAME"])
                    });
                }
            }
        }

        private static void LoadFieldsBatch(FbConnection conn, List<string> tableNames,
            Dictionary<string, Dictionary<string, int>> fieldsByTable)
        {
            for (int start = 0; start < tableNames.Count; start += InChunkSize)
            {
                int count = Math.Min(InChunkSize, tableNames.Count - start);
                var args = new List<object>();
                string inClause = BuildInClause(tableNames, start, count, "@N", args);
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT TRIM(R.RDB$RELATION_NAME) AS REL, TRIM(R.RDB$FIELD_NAME) AS N, F.RDB$FIELD_TYPE AS T " +
                    "FROM RDB$RELATION_FIELDS R INNER JOIN RDB$FIELDS F ON F.RDB$FIELD_NAME = R.RDB$FIELD_SOURCE " +
                    "WHERE R.RDB$RELATION_NAME IN (" + inClause + ")", args.ToArray());
                foreach (DataRow r in dt.Rows)
                {
                    string rel = DbHelper.Str(r["REL"]);
                    if (string.IsNullOrEmpty(rel))
                        continue;
                    Dictionary<string, int> d;
                    if (!fieldsByTable.TryGetValue(rel, out d))
                        fieldsByTable[rel] = d = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                    d[DbHelper.Str(r["N"])] = DbHelper.Int(r["T"]);
                }
            }
        }

        private static void LoadCodeColumnsBatch(FbConnection conn, List<string> refTableIds,
            Dictionary<string, CodeColumnInfo> codeByTableId)
        {
            for (int start = 0; start < refTableIds.Count; start += InChunkSize)
            {
                int count = Math.Min(InChunkSize, refTableIds.Count - start);
                var args = new List<object>();
                string inClause = BuildInClause(refTableIds, start, count, "@T", args);
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT STABLEDESCID, ID, CAPTION FROM SCOLUMN " +
                    "WHERE STABLEDESCID IN (" + inClause + ") AND NAME = 'CODE' AND STATUS = 30", args.ToArray());
                foreach (DataRow r in dt.Rows)
                {
                    string tid = DbHelper.Str(r["STABLEDESCID"]);
                    if (!string.IsNullOrEmpty(tid) && !codeByTableId.ContainsKey(tid))
                        codeByTableId[tid] = new CodeColumnInfo
                        {
                            Id = DbHelper.Str(r["ID"]),
                            Caption = DbHelper.Str(r["CAPTION"])
                        };
                }
            }
        }

        private List<DetailColumn> BuildColumns(TabConfig config, TabSource source, int loai, int managerLoai,
            Dictionary<string, List<LayoutRow>> managerLayouts, BatchColumnMeta batchMeta)
        {
            var result = new List<DetailColumn>();
            if (!IsIdentifier(source.GridTable))
                return result;
            List<ColumnMeta> metas = ReadColumns(source.GridTableId, source.GridTable, managerLoai, batchMeta);
            // Phiếu nhập: mọi số tiền đều là giá nhập (màn Nhập kho cũng ẩn cả tổng cộng khi thiếu quyền).
            if (source.GridTable == "TDONHANG" && loai == PurchaseLoai && !SeesBuyPrice())
                metas.RemoveAll(m => m.Column.Kind == DetailKind.Money);

            List<LayoutRow> layout = null;
            if (loai >= 0)
                managerLayouts.TryGetValue(source.GridTableId + "|" + loai, out layout);
            if (layout == null)
                config.Layouts.TryGetValue(source.RefTableId, out layout);

            if (layout == null)
            {
                foreach (ColumnMeta m in metas)
                {
                    if (m.Code != null)
                        result.Add(m.Code);
                    result.Add(m.Column);
                }
                return result;
            }

            var byId = new Dictionary<string, ColumnMeta>(StringComparer.Ordinal);
            foreach (ColumnMeta m in metas)
                byId[m.Id] = m;
            var placed = new HashSet<string>(StringComparer.Ordinal);
            var placedCodes = new HashSet<DetailColumn>();
            foreach (LayoutRow row in layout)
            {
                ColumnMeta m;
                if (byId.TryGetValue(row.ColumnId, out m))
                {
                    if (placed.Add(m.Id) && row.Visible)
                        result.Add(m.Column);
                    continue;
                }
                foreach (ColumnMeta owner in metas)
                {
                    // Dòng cấu hình trỏ tới cột CODE của bảng được tham chiếu.
                    if (owner.Code != null && owner.CodeColumnId == row.ColumnId && placedCodes.Add(owner.Code))
                    {
                        if (row.Visible)
                            result.Add(owner.Code);
                        break;
                    }
                }
            }
            foreach (ColumnMeta m in metas)
                if (!placed.Contains(m.Id))
                    result.Add(m.Column); // cột mới chưa có trong cấu hình: app gốc vẫn hiện
            foreach (ColumnMeta m in metas)
            {
                int at = m.Code == null || placedCodes.Contains(m.Code) ? -1 : result.IndexOf(m.Column);
                if (at >= 0)
                    result.Insert(at, m.Code);
            }
            return result;
        }

        private static ColumnMeta WithCode(ColumnMeta meta, string refTableId,
            Dictionary<string, CodeColumnInfo> codeByTableId)
        {
            CodeColumnInfo info;
            if (string.IsNullOrEmpty(refTableId) || !codeByTableId.TryGetValue(refTableId, out info))
                return meta;
            meta.CodeColumnId = info.Id;
            meta.Code = new DetailColumn
            {
                Field = meta.Column.SourceColumn + "_CODE",
                Header = string.IsNullOrWhiteSpace(info.Caption) ? "Mã" : info.Caption.Trim(),
                Kind = DetailKind.Text,
                Width = 100,
                SourceColumn = meta.Column.SourceColumn,
                RefTable = meta.Column.RefTable,
                RefField = "CODE"
            };
            return meta;
        }

        /// <summary>Cột được phép hiện của bảng, theo thứ tự siêu dữ liệu (đọc từ lô đã nạp).</summary>
        private List<ColumnMeta> ReadColumns(string tableId, string table, int managerLoai, BatchColumnMeta batchMeta)
        {
            var list = new List<ColumnMeta>();
            Dictionary<string, int> fields;
            List<RawColumn> rawCols;
            if (!batchMeta.FieldsByTable.TryGetValue(table, out fields)
                || !batchMeta.ColumnsByTableId.TryGetValue(tableId, out rawCols))
                return list;

            bool seeBuyPrice = SeesBuyPrice();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (RawColumn r in rawCols)
            {
                string name = r.Name;
                string control = r.Control;
                int fieldType;
                if (!IsIdentifier(name) || name == "ID" || !fields.TryGetValue(name, out fieldType) || !seen.Add(name))
                    continue;
                if (control == "NotShow" || control == "Image" || control == "RadioButton" || fieldType == FirebirdBlobType)
                    continue;
                if (!string.IsNullOrEmpty(r.FunctionName) && !_access.IsAdmin && _access.CanView != null
                    && !_access.CanView(r.FunctionName))
                    continue;
                if (!seeBuyPrice && IsBuyPrice(table, name, managerLoai))
                    continue;

                var column = new DetailColumn
                {
                    Field = name,
                    SourceColumn = name,
                    Header = string.IsNullOrWhiteSpace(r.Caption) ? name : r.Caption.Trim(),
                    Kind = KindOf(control, r.Format),
                    Width = 120
                };
                bool hasCode = false;
                if (r.RefTable != null)
                {
                    Dictionary<string, int> refFields = null;
                    if (IsIdentifier(r.RefTable))
                        batchMeta.FieldsByTable.TryGetValue(r.RefTable, out refFields);
                    if (refFields == null || !refFields.ContainsKey("NAME") || !refFields.ContainsKey("ID"))
                        continue; // không đổi được ra tên: bỏ, không hiện mã GUID.
                    column.RefTable = r.RefTable;
                    column.RefField = "NAME";
                    column.Width = 150;
                    hasCode = refFields.ContainsKey("CODE") && r.RefType != 0;
                }
                else if (column.Kind == DetailKind.Money)
                    column.Width = 110;
                else if (column.Kind == DetailKind.Date)
                    column.Width = 95;
                else if (column.Kind == DetailKind.DateTime)
                    column.Width = 135;
                var meta = new ColumnMeta { Id = r.Id, Column = column };
                list.Add(hasCode ? WithCode(meta, r.RefId, batchMeta.CodeByTableId) : meta);
            }
            return list;
        }

        private bool SeesBuyPrice()
        {
            return _access.IsAdmin || _access.CanView == null || _access.CanView(BuyPriceFunction);
        }

        /// <summary>Cột để lộ giá nhập, giá vốn: bỏ hẳn khỏi truy vấn khi không có quyền.</summary>
        private static bool IsBuyPrice(string table, string column, int managerLoai)
        {
            if (column == "GIAVON" || column == "GIANHAP")
                return true;
            if (table != "TDONHANGCHITIET" || managerLoai != PurchaseLoai)
                return false;
            return column == "DONGIA" || column == "THANHTIEN" || column == "TIENGIAMGIA" || column == "TILEGIAMGIA";
        }

        private static DetailKind KindOf(string control, string format)
        {
            switch (control)
            {
                case "Number": return DetailKind.Money;
                case "CheckBox": return DetailKind.Bool;
                case "Date":
                    return (format ?? "").ToUpperInvariant().Contains("TIME") ? DetailKind.DateTime : DetailKind.Date;
                default: return DetailKind.Text;
            }
        }

        /// <summary>Cột thật của bảng → mã kiểu Firebird; bảng không tồn tại trả rỗng.</summary>
        private static Dictionary<string, int> ReadFields(FbConnection conn, string table)
        {
            DataTable t = DbHelper.Table(conn, null,
                "SELECT TRIM(R.RDB$FIELD_NAME) AS N, F.RDB$FIELD_TYPE AS T FROM RDB$RELATION_FIELDS R " +
                "INNER JOIN RDB$FIELDS F ON F.RDB$FIELD_NAME = R.RDB$FIELD_SOURCE WHERE R.RDB$RELATION_NAME = @N",
                "@N", table);
            var d = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow r in t.Rows)
                d[DbHelper.Str(r["N"])] = DbHelper.Int(r["T"]);
            return d;
        }
    }
}
