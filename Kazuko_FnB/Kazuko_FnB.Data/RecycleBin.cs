using System;
using System.Text.RegularExpressions;
using FirebirdSql.Data.FirebirdClient;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Thùng rác danh mục theo quy ước No1Lib (docs/specs/thung-rac-danh-muc.md §1, §3):
    /// STATUS = 30 đang dùng, STATUS = -30 trong thùng rác. Xóa vĩnh viễn vẫn dùng hàm xóa (kiểm tham chiếu)
    /// sẵn có của từng danh mục.
    /// </summary>
    public static class RecycleBin
    {
        public const int ActiveStatus = 30;
        public const int RecycledStatus = -30;

        private static readonly Regex Identifier = new Regex("^[A-Za-z][A-Za-z0-9_]*$");

        /// <summary>Đưa một bản ghi đang dùng vào thùng rác. Trả số dòng đổi (0 nếu không còn hoặc đã ở thùng rác).</summary>
        public static int MoveIn(FbConnection conn, FbTransaction tx, string table, string id, string actorId)
        {
            return SetStatus(conn, tx, table, id, actorId, ActiveStatus, RecycledStatus);
        }

        /// <summary>Khôi phục một bản ghi từ thùng rác. Trả số dòng đổi (0 nếu không còn trong thùng rác).</summary>
        public static int RestoreIn(FbConnection conn, FbTransaction tx, string table, string id, string actorId)
        {
            return SetStatus(conn, tx, table, id, actorId, RecycledStatus, ActiveStatus);
        }

        private static int SetStatus(FbConnection conn, FbTransaction tx, string table, string id, string actorId, int from, int to)
        {
            if (string.IsNullOrEmpty(table) || !Identifier.IsMatch(table))
                throw new ArgumentException("Tên bảng không hợp lệ.", "table");
            if (string.IsNullOrEmpty(id))
                return 0;
            return DbHelper.Exec(conn, tx,
                "UPDATE " + table + " SET STATUS = @TO, USERMODIFIEDID = @U, TIMEMODIFIED = @T WHERE ID = @I AND STATUS = @FROM",
                "@TO", to, "@U", actorId, "@T", DbHelper.Now(), "@I", id, "@FROM", from);
        }
    }
}
