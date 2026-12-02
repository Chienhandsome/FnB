using System;
using System.Data;
using System.IO;
using System.Text;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Đọc và ghi nội dung mẫu in khi sửa bằng trình thiết kế (docs/specs/mau-hoa-don.md §8). Ghi chỉ ba cột
    /// TEMPLATE, TIMEMODIFIED, USERMODIFIEDID của đúng một mẫu; không đụng cột hay mẫu khác. SQL tham số hóa.
    /// </summary>
    public sealed class TemplateEditRepository
    {
        private readonly string _databasePath;

        public TemplateEditRepository(string databasePath)
        {
            _databasePath = databasePath;
        }

        /// <summary>Trả null khi không có mẫu với ID này.</summary>
        public TemplateEditRecord Load(string id)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null, "SELECT ID, NAME, TEMPLATE FROM STEMPLATE WHERE ID = @I", "@I", id);
                if (dt.Rows.Count == 0)
                    return null;
                DataRow r = dt.Rows[0];
                return new TemplateEditRecord { Id = DbHelper.Str(r["ID"]), Name = DbHelper.Str(r["NAME"]) ?? "", Content = ToBytes(r["TEMPLATE"]) };
            });
        }

        /// <summary>Ghi nội dung mới cho mẫu. Trả true khi đúng một dòng được cập nhật.</summary>
        public bool Update(string id, byte[] content, string userId)
        {
            if (string.IsNullOrEmpty(id) || content == null || content.Length == 0)
                return false;
            int rows = 0;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                rows = DbHelper.Exec(conn, tx,
                    "UPDATE STEMPLATE SET TEMPLATE = @T, TIMEMODIFIED = @M, USERMODIFIEDID = @U WHERE ID = @I",
                    "@T", content, "@M", DbHelper.Now(), "@U", userId ?? "", "@I", id);
            });
            return rows == 1;
        }

        /// <summary>Đọc nội dung bản gốc của mẫu (cùng ID) từ tệp TEMPLATE.FDB. Chỉ đọc. Trả null nếu thiếu tệp hoặc ID.</summary>
        public static byte[] LoadOriginal(string templateDatabasePath, string id)
        {
            if (string.IsNullOrEmpty(templateDatabasePath) || !File.Exists(templateDatabasePath) || string.IsNullOrEmpty(id))
                return null;
            return DbHelper.Read(templateDatabasePath, conn =>
                ToBytes(DbHelper.Scalar(conn, null, "SELECT TEMPLATE FROM STEMPLATE WHERE ID = @I", "@I", id)));
        }

        private static byte[] ToBytes(object raw)
        {
            if (raw == null || raw is DBNull)
                return null;
            var bytes = raw as byte[];
            if (bytes != null)
                return bytes.Length == 0 ? null : bytes;
            string text = Convert.ToString(raw);
            return string.IsNullOrEmpty(text) ? null : new UTF8Encoding(false).GetBytes(text);
        }
    }
}
