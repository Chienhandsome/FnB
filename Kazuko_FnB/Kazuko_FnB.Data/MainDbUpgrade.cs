using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Kết quả một lần nâng cấp cột CSDL chính (nang-cap-csdl-va-du-lieu-pos-tap.md §2).</summary>
    public sealed class MainDbUpgradeResult
    {
        /// <summary>Số cột vừa thêm trong lần chạy này.</summary>
        public int AddedCount { get; set; }
        /// <summary>Câu báo khi không thêm được cột (vd tài khoản máy chủ không có quyền ALTER); rỗng nếu ổn.</summary>
        public string ErrorMessage { get; set; }
    }

    /// <summary>
    /// Thêm các cột mới vào DATA.FDB khi mở CSDL (nang-cap-csdl-va-du-lieu-pos-tap.md §2, Chiến chốt 14/12).
    /// Mỗi cột: chưa có trong RDB$RELATION_FIELDS thì ALTER TABLE ... ADD (cho phép NULL, không default),
    /// mỗi lệnh DDL một giao dịch riêng, commit trước khi dùng. Idempotent, chạy một lần mỗi phiên cho mỗi CSDL.
    /// Chỉ được thêm đúng các cột trong <see cref="Columns"/>.
    /// </summary>
    public static class MainDbUpgrade
    {
        private sealed class ColumnSpec
        {
            public string Table;
            public string Column;
            /// <summary>Kiểu cố định; null = cột chữ, lấy charset theo <see cref="CharsetFrom"/>.</summary>
            public string FixedType;
            public int TextLength;
            /// <summary>Cột chữ có sẵn để lấy charset/collation (và độ dài nếu TextLength = 0).</summary>
            public string CharsetFrom;
        }

        private static readonly ColumnSpec[] Columns =
        {
            new ColumnSpec { Table = "DNHACUNGCAP", Column = "MASOTHUE", TextLength = 20, CharsetFrom = "NAME" },
            new ColumnSpec { Table = "DNHANVIEN", Column = "SOCCCD", TextLength = 20, CharsetFrom = "NAME" },
            new ColumnSpec { Table = "DNHANVIEN", Column = "NGAYSINH", FixedType = "DATE" },
            new ColumnSpec { Table = "DNHANVIEN", Column = "GIOITINH", FixedType = "SMALLINT" },
            new ColumnSpec { Table = "DNHANVIEN", Column = "NGAYCAPCCCD", FixedType = "DATE" },
            // Cùng kiểu/charset/độ dài với TDONHANG.ID (TextLength = 0).
            new ColumnSpec { Table = "TDONHANG", Column = "TDONHANGGOCID", TextLength = 0, CharsetFrom = "ID" }
        };

        private static readonly object Lock = new object();
        private static readonly Dictionary<string, HashSet<string>> PresentByPath =
            new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

        /// <summary>CSDL còn thiếu ít nhất một cột mới (= chưa từng mở bằng app mới, §1 mục 2).</summary>
        public static bool NeedsUpgrade(string databasePath)
        {
            HashSet<string> present = DbHelper.Read(databasePath, ReadPresent);
            foreach (ColumnSpec c in Columns)
                if (!present.Contains(Key(c.Table, c.Column)))
                    return true;
            return false;
        }

        /// <summary>Thêm các cột còn thiếu. Không văng lỗi: lỗi quyền/khóa trả về trong <see cref="MainDbUpgradeResult.ErrorMessage"/>.</summary>
        public static MainDbUpgradeResult EnsureColumns(string databasePath)
        {
            var result = new MainDbUpgradeResult();
            if (DataLocation.IsRemotePath(databasePath))
            {
                result.ErrorMessage = "Chỉ làm được ở máy chủ.";
                return result;
            }
            HashSet<string> present;
            try
            {
                present = DbHelper.Read(databasePath, ReadPresent);
            }
            catch (Exception ex)
            {
                result.ErrorMessage = "Không đọc được cấu trúc CSDL: " + UserError.Text(ex);
                return result;
            }

            foreach (ColumnSpec c in Columns)
            {
                if (present.Contains(Key(c.Table, c.Column)))
                    continue;
                try
                {
                    using (FbConnection conn = KazukoConnection.Open(databasePath))
                    {
                        string type = ResolveType(conn, c);
                        using (FbTransaction tx = conn.BeginTransaction())
                        {
                            DbHelper.Exec(conn, tx, "ALTER TABLE " + c.Table + " ADD " + c.Column + " " + type);
                            DbHelper.Commit(conn, tx);
                        }
                    }
                    present.Add(Key(c.Table, c.Column));
                    result.AddedCount++;
                }
                catch (Exception ex)
                {
                    result.ErrorMessage = "Không nâng cấp được CSDL (thêm cột " + c.Table + "." + c.Column
                        + "). Các ô Mã số thuế/CCCD sẽ ẩn. Chi tiết: " + UserError.Text(ex);
                    break;
                }
            }

            lock (Lock)
                PresentByPath[Normalize(databasePath)] = present;
            return result;
        }

        /// <summary>Cột mới đã có trong CSDL chưa (đọc từ lần nâng cấp gần nhất, chưa có thì đọc CSDL và nhớ lại).</summary>
        public static bool HasColumn(string databasePath, string table, string column)
        {
            if (string.IsNullOrWhiteSpace(databasePath))
                return false;
            string path = Normalize(databasePath);
            HashSet<string> present;
            lock (Lock)
                PresentByPath.TryGetValue(path, out present);
            if (present == null)
            {
                try
                {
                    present = DbHelper.Read(databasePath, ReadPresent);
                }
                catch (Exception)
                {
                    return false;
                }
                lock (Lock)
                    PresentByPath[path] = present;
            }
            return present.Contains(Key(table, column));
        }

        public static bool HasSupplierTaxCode(string databasePath)
        {
            return HasColumn(databasePath, "DNHACUNGCAP", "MASOTHUE");
        }

        public static bool HasEmployeeIdCard(string databasePath)
        {
            return HasColumn(databasePath, "DNHANVIEN", "SOCCCD")
                && HasColumn(databasePath, "DNHANVIEN", "NGAYSINH")
                && HasColumn(databasePath, "DNHANVIEN", "GIOITINH")
                && HasColumn(databasePath, "DNHANVIEN", "NGAYCAPCCCD");
        }

        public static bool HasReturnSourceLink(string databasePath)
        {
            return HasColumn(databasePath, "TDONHANG", "TDONHANGGOCID");
        }

        private static HashSet<string> ReadPresent(FbConnection conn)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (ColumnSpec c in Columns)
            {
                object n = DbHelper.Scalar(conn, null,
                    "SELECT COUNT(*) FROM RDB$RELATION_FIELDS WHERE RDB$RELATION_NAME = @T AND RDB$FIELD_NAME = @F",
                    "@T", c.Table, "@F", c.Column);
                if (Convert.ToInt32(n) > 0)
                    set.Add(Key(c.Table, c.Column));
            }
            return set;
        }

        /// <summary>Kiểu DDL cho cột: kiểu cố định, hoặc VARCHAR theo charset/collation của cột chữ sẵn có cùng bảng.</summary>
        private static string ResolveType(FbConnection conn, ColumnSpec c)
        {
            if (c.FixedType != null)
                return c.FixedType;

            DataTable dt = DbHelper.Table(conn, null,
                "SELECT F.RDB$CHARACTER_LENGTH AS LEN, TRIM(CS.RDB$CHARACTER_SET_NAME) AS CS, TRIM(CO.RDB$COLLATION_NAME) AS CO " +
                "FROM RDB$RELATION_FIELDS RF " +
                "JOIN RDB$FIELDS F ON F.RDB$FIELD_NAME = RF.RDB$FIELD_SOURCE " +
                "LEFT JOIN RDB$CHARACTER_SETS CS ON CS.RDB$CHARACTER_SET_ID = F.RDB$CHARACTER_SET_ID " +
                "LEFT JOIN RDB$COLLATIONS CO ON CO.RDB$CHARACTER_SET_ID = F.RDB$CHARACTER_SET_ID " +
                "AND CO.RDB$COLLATION_ID = COALESCE(RF.RDB$COLLATION_ID, F.RDB$COLLATION_ID, 0) " +
                "WHERE RF.RDB$RELATION_NAME = @T AND RF.RDB$FIELD_NAME = @F",
                "@T", c.Table, "@F", c.CharsetFrom);
            string charset = dt.Rows.Count > 0 ? DbHelper.Str(dt.Rows[0]["CS"]) : null;
            string collation = dt.Rows.Count > 0 ? DbHelper.Str(dt.Rows[0]["CO"]) : null;
            int length = c.TextLength;
            if (length <= 0)
                length = dt.Rows.Count > 0 && !(dt.Rows[0]["LEN"] is DBNull) ? Convert.ToInt32(dt.Rows[0]["LEN"]) : 40;
            if (string.IsNullOrEmpty(charset))
                charset = "UTF8";

            string type = "VARCHAR(" + length + ") CHARACTER SET " + charset;
            if (!string.IsNullOrEmpty(collation) && !string.Equals(collation, charset, StringComparison.OrdinalIgnoreCase))
                type += " COLLATE " + collation;
            return type;
        }

        private static string Key(string table, string column)
        {
            return table + "." + column;
        }

        private static string Normalize(string path)
        {
            return (path ?? "").Trim();
        }
    }
}
