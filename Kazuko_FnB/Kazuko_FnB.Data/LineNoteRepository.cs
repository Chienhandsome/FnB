using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Đọc cây ghi chú pha chế sẵn (DGHICHUPHACHE) cho hộp thoại ghi chú dòng món.</summary>
    public sealed class LineNoteRepository
    {
        private const int ActiveStatus = 30;
        private readonly string _databasePath;

        public LineNoteRepository(string databasePath)
        {
            if (string.IsNullOrEmpty(databasePath))
                throw new ArgumentException("Chưa có đường dẫn cơ sở dữ liệu.", "databasePath");
            _databasePath = databasePath;
        }

        /// <summary>Mọi nút đang hoạt động, sắp theo SORTORDER rồi tên; ParentId rỗng là nút gốc.</summary>
        public List<LineNoteNode> LoadAll()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT ID, NAME, PARENTID FROM DGHICHUPHACHE " +
                    "WHERE STATUS = @S AND NAME IS NOT NULL ORDER BY SORTORDER, NAME",
                    "@S", ActiveStatus);
                var list = new List<LineNoteNode>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                {
                    list.Add(new LineNoteNode
                    {
                        Id = DbHelper.Str(r["ID"]) ?? "",
                        ParentId = DbHelper.Str(r["PARENTID"]) ?? "",
                        Name = (DbHelper.Str(r["NAME"]) ?? "").Trim()
                    });
                }
                return list;
            });
        }
    }
}
