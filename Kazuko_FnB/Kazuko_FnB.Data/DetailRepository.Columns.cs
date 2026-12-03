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

        /// <summary>Lưới chính của form quản lý (dòng Data không có TABLEID) của bảng đang hiện với đúng LOAI.</summary>
        private static List<LayoutRow> ManagerLayout(FbConnection conn, string tableId, int loai)
        {
            XmlDocument doc = ReadXml(conn,
                "SELECT FIRST 1 AELAYOUT FROM SFORM WHERE STABLEDESCID = @T AND FORMTYPE = @F AND LOAI = @L AND STATUS = @S",
                "@T", tableId, "@F", FormTypeManager, "@L", loai, "@S", ActiveStatus);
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

        private List<DetailColumn> BuildColumns(FbConnection conn, TabConfig config, TabSource source, int loai,
            int managerLoai)
        {
            var result = new List<DetailColumn>();
            if (!IsIdentifier(source.GridTable))
                return result;
            List<ColumnMeta> metas = ReadColumns(conn, source.GridTableId, source.GridTable, managerLoai);
            // Phiếu nhập: mọi số tiền đều là giá nhập (màn Nhập kho cũng ẩn cả tổng cộng khi thiếu quyền).
            if (source.GridTable == "TDONHANG" && loai == PurchaseLoai && !SeesBuyPrice())
                metas.RemoveAll(m => m.Column.Kind == DetailKind.Money);

            List<LayoutRow> layout = null;
            if (loai >= 0)
                layout = ManagerLayout(conn, source.GridTableId, loai);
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

        private static ColumnMeta WithCode(FbConnection conn, ColumnMeta meta, string refTableId)
        {
            DataTable t = DbHelper.Table(conn, null,
                "SELECT FIRST 1 ID, CAPTION FROM SCOLUMN WHERE STABLEDESCID = @T AND NAME = 'CODE' AND STATUS = 30",
                "@T", refTableId);
            if (t.Rows.Count == 0)
                return meta;
            string caption = DbHelper.Str(t.Rows[0]["CAPTION"]);
            meta.CodeColumnId = DbHelper.Str(t.Rows[0]["ID"]);
            meta.Code = new DetailColumn
            {
                Field = meta.Column.SourceColumn + "_CODE",
                Header = string.IsNullOrWhiteSpace(caption) ? "Mã" : caption.Trim(),
                Kind = DetailKind.Text,
                Width = 100,
                SourceColumn = meta.Column.SourceColumn,
                RefTable = meta.Column.RefTable,
                RefField = "CODE"
            };
            return meta;
        }

        /// <summary>Cột được phép hiện của bảng, theo thứ tự siêu dữ liệu.</summary>
        private List<ColumnMeta> ReadColumns(FbConnection conn, string tableId, string table, int managerLoai)
        {
            Dictionary<string, int> fields = ReadFields(conn, table);
            DataTable sc = DbHelper.Table(conn, null,
                "SELECT C.ID, C.NAME, C.CAPTION, C.CONTROLTYPE, C.FORMAT, R.ID AS REFID, R.NAME AS REFNAME, R.TABLETYPE AS REFTYPE, " +
                "F.NAME AS FUNCTIONNAME " +
                "FROM SCOLUMN C LEFT JOIN STABLEDESC R ON R.ID = C.REFTABLEID " +
                "LEFT JOIN SFUNCTION F ON F.ID = C.SFUNCTIONID " +
                "WHERE C.STABLEDESCID = @T AND C.STATUS = 30", "@T", tableId);

            bool seeBuyPrice = SeesBuyPrice();
            var list = new List<ColumnMeta>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (DataRow r in sc.Rows)
            {
                string name = Upper(DbHelper.Str(r["NAME"]));
                string control = DbHelper.Str(r["CONTROLTYPE"]) ?? "Text";
                int fieldType;
                if (!IsIdentifier(name) || name == "ID" || !fields.TryGetValue(name, out fieldType) || !seen.Add(name))
                    continue;
                if (control == "NotShow" || control == "Image" || control == "RadioButton" || fieldType == FirebirdBlobType)
                    continue;
                string function = DbHelper.Str(r["FUNCTIONNAME"]);
                if (!string.IsNullOrEmpty(function) && !_access.IsAdmin && _access.CanView != null && !_access.CanView(function))
                    continue;
                if (!seeBuyPrice && IsBuyPrice(table, name, managerLoai))
                    continue;

                string caption = DbHelper.Str(r["CAPTION"]);
                var column = new DetailColumn
                {
                    Field = name,
                    SourceColumn = name,
                    Header = string.IsNullOrWhiteSpace(caption) ? name : caption.Trim(),
                    Kind = KindOf(control, DbHelper.Str(r["FORMAT"])),
                    Width = 120
                };
                string refTable = control == "Lookup" ? Upper(DbHelper.Str(r["REFNAME"])) : null;
                bool hasCode = false;
                if (refTable != null)
                {
                    Dictionary<string, int> refFields = IsIdentifier(refTable) ? ReadFields(conn, refTable) : null;
                    if (refFields == null || !refFields.ContainsKey("NAME") || !refFields.ContainsKey("ID"))
                        continue; // không đổi được ra tên: bỏ, không hiện mã GUID.
                    column.RefTable = refTable;
                    column.RefField = "NAME";
                    column.Width = 150;
                    hasCode = refFields.ContainsKey("CODE") && DbHelper.Int(r["REFTYPE"]) != 0;
                }
                else if (column.Kind == DetailKind.Money)
                    column.Width = 110;
                else if (column.Kind == DetailKind.Date)
                    column.Width = 95;
                else if (column.Kind == DetailKind.DateTime)
                    column.Width = 135;
                var meta = new ColumnMeta { Id = DbHelper.Str(r["ID"]), Column = column };
                list.Add(hasCode ? WithCode(conn, meta, DbHelper.Str(r["REFID"])) : meta);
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
