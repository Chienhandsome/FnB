using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Đọc và quản trị cây ghi chú pha chế sẵn (DGHICHUPHACHE) cho hộp thoại ghi chú dòng món.</summary>
    public sealed class LineNoteRepository
    {
        private const int ActiveStatus = 30;
        private const string DefaultSortOrder = "ZZZZ";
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
            return LoadByStatus(ActiveStatus);
        }

        /// <summary>Mọi ghi chú pha chế trong thùng rác (STATUS = -30), cùng cột như <see cref="LoadAll"/>.</summary>
        public List<LineNoteNode> LoadRecycled()
        {
            return LoadByStatus(RecycleBin.RecycledStatus);
        }

        private List<LineNoteNode> LoadByStatus(int status)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT ID, NAME, PARENTID, PARENTDIR, SORTORDER FROM DGHICHUPHACHE " +
                    "WHERE STATUS = @S AND NAME IS NOT NULL ORDER BY SORTORDER, NAME",
                    "@S", status);
                var list = new List<LineNoteNode>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                {
                    list.Add(new LineNoteNode
                    {
                        Id = DbHelper.Str(r["ID"]) ?? "",
                        ParentId = DbHelper.Str(r["PARENTID"]) ?? "",
                        ParentDir = DbHelper.Str(r["PARENTDIR"]) ?? "",
                        SortOrder = DbHelper.Str(r["SORTORDER"]) ?? "",
                        Name = (DbHelper.Str(r["NAME"]) ?? "").Trim()
                    });
                }
                return list;
            });
        }

        /// <summary>Thêm nút gốc (parentId rỗng) hoặc nút con vào DGHICHUPHACHE. Trả về ID mới hoặc null nếu cha không tồn tại.</summary>
        public string Add(string name, string parentId, string actorId)
        {
            return Add(name, parentId, actorId, null);
        }

        /// <summary>Thêm ghi chú món kèm ghi lưu vết trong cùng transaction.</summary>
        public string Add(
            string name,
            string parentId,
            string actorId,
            Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            string savedId = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                string cleanParentId = (parentId ?? "").Trim();
                string parentDir = "";
                string sortOrder = DefaultSortOrder;

                if (cleanParentId.Length > 0)
                {
                    DataTable parentDt = DbHelper.Table(conn, tx,
                        "SELECT PARENTDIR, SORTORDER FROM DGHICHUPHACHE WHERE ID = @I AND STATUS = @S",
                        "@I", cleanParentId, "@S", ActiveStatus);
                    if (parentDt.Rows.Count == 0)
                        return;
                    string pDir = DbHelper.Str(parentDt.Rows[0]["PARENTDIR"]) ?? "";
                    string pSort = DbHelper.Str(parentDt.Rows[0]["SORTORDER"]) ?? "";
                    parentDir = pDir + cleanParentId + ":";
                    sortOrder = pSort.Length > 0 ? pSort : DefaultSortOrder;
                }

                string id = DbHelper.NewId();
                DateTime now = DbHelper.Now();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DGHICHUPHACHE " +
                    "(ID, NAME, STATUS, USERCREATEDID, TIMECREATED, SORTORDER, PARENTID, PARENTDIR, ITEMTYPE) " +
                    "VALUES (@I, @N, @S, @U, @T, @SO, @P, @PD, 0)",
                    "@I", id,
                    "@N", name,
                    "@S", ActiveStatus,
                    "@U", actorId ?? "",
                    "@T", now,
                    "@SO", sortOrder,
                    "@P", cleanParentId,
                    "@PD", parentDir);
                if (auditEntriesFactory != null)
                {
                    IEnumerable<ActivityLogEntry> entries = auditEntriesFactory(id);
                    if (entries != null)
                        ActivityLogRepository.InsertBatch(conn, tx, entries);
                }
                savedId = id;
            });
            return savedId;
        }

        /// <summary>Đổi tên nút đang hoạt động; cập nhật USERMODIFIEDID và TIMEMODIFIED.</summary>
        public bool Rename(string id, string newName, string actorId)
        {
            return Rename(id, newName, actorId, null);
        }

        /// <summary>Đổi tên ghi chú món kèm ghi lưu vết trong cùng transaction.</summary>
        public bool Rename(string id, string newName, string actorId, IEnumerable<ActivityLogEntry> auditEntries)
        {
            if (string.IsNullOrEmpty(id))
                return false;
            bool ok = false;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                int n = DbHelper.Exec(conn, tx,
                    "UPDATE DGHICHUPHACHE SET NAME = @N, USERMODIFIEDID = @U, TIMEMODIFIED = @T " +
                    "WHERE ID = @I AND STATUS = @S",
                    "@N", newName,
                    "@U", actorId ?? "",
                    "@T", DbHelper.Now(),
                    "@I", id,
                    "@S", ActiveStatus);
                ok = n > 0;
                if (ok && auditEntries != null)
                    ActivityLogRepository.InsertBatch(conn, tx, auditEntries);
            });
            return ok;
        }

        /// <summary>Đếm số nút con đang hoạt động (STATUS = 30) nằm dưới nút id (không tính bản thân id).</summary>
        public int CountActiveDescendants(string id)
        {
            if (string.IsNullOrEmpty(id))
                return 0;
            return DbHelper.Read(_databasePath, conn =>
            {
                List<string> subtree = CollectSubtreeIds(conn, null, id, true);
                return subtree.Count > 0 ? subtree.Count - 1 : 0;
            });
        }

        /// <summary>Đưa nút id cùng toàn bộ nút con đang hoạt động vào thùng rác (STATUS = -30) trong một transaction.</summary>
        public int MoveToRecycle(string id, string actorId)
        {
            return MoveToRecycle(id, actorId, null);
        }

        /// <summary>Đưa nhánh ghi chú pha chế vào thùng rác (STATUS = -30) kèm ghi lưu vết trong cùng transaction.</summary>
        public int MoveToRecycle(
            string id,
            string actorId,
            Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            if (string.IsNullOrEmpty(id))
                return 0;
            int moved = 0;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                string rootName = DbHelper.Str(DbHelper.Scalar(conn, tx,
                    "SELECT NAME FROM DGHICHUPHACHE WHERE ID = @I AND STATUS = @S",
                    "@I", id, "@S", ActiveStatus));
                if (rootName == null)
                    return;
                List<string> ids = CollectSubtreeIds(conn, tx, id, true);
                for (int i = ids.Count - 1; i >= 0; i--)
                {
                    int changed = RecycleBin.MoveIn(conn, tx, "DGHICHUPHACHE", ids[i], actorId ?? "");
                    if (changed > 0)
                    {
                        moved += changed;
                        DbHelper.Exec(conn, tx,
                            "UPDATE STABLEDESC SET DEFAULTID = NULL WHERE NAME = @T AND DEFAULTID = @I",
                            "@T", "DGHICHUPHACHE", "@I", ids[i]);
                    }
                }
                if (moved > 0 && auditEntriesFactory != null)
                {
                    IEnumerable<ActivityLogEntry> entries = auditEntriesFactory(rootName);
                    if (entries != null)
                        ActivityLogRepository.InsertBatch(conn, tx, entries);
                }
            });
            return moved;
        }

        /// <summary>Khôi phục một ghi chú từ thùng rác (giữ nguyên PARENTID); chặn khi đã có ghi chú đang dùng trùng tên.</summary>
        public string Restore(string id, string actorId)
        {
            if (string.IsNullOrEmpty(id))
                return "Không có ghi chú pha chế để khôi phục.";
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                DataTable dt = DbHelper.Table(conn, tx,
                    "SELECT NAME FROM DGHICHUPHACHE WHERE ID = @I AND STATUS = @R",
                    "@I", id, "@R", RecycleBin.RecycledStatus);
                if (dt.Rows.Count == 0)
                {
                    error = "Ghi chú pha chế không còn trong thùng rác.";
                    return;
                }
                string name = (DbHelper.Str(dt.Rows[0]["NAME"]) ?? "").Trim();
                if (name.Length > 0 && IsNameTakenIn(conn, tx, name, id))
                {
                    error = RecycleText.RestoreDuplicate("ghi chú pha chế", name);
                    return;
                }
                if (RecycleBin.RestoreIn(conn, tx, "DGHICHUPHACHE", id, actorId ?? "") == 0)
                    error = "Ghi chú pha chế không còn trong thùng rác.";
            });
            return error;
        }

        private static bool IsNameTakenIn(FbConnection conn, FbTransaction tx, string name, string excludeId)
        {
            return DbHelper.Int(DbHelper.Scalar(conn, tx,
                "SELECT COUNT(*) FROM DGHICHUPHACHE WHERE STATUS = @S AND NAME = @N AND ID <> @I",
                "@S", ActiveStatus, "@N", name, "@I", excludeId ?? "")) > 0;
        }

        /// <summary>Xóa cứng nút id cùng toàn bộ nhánh con bên dưới trong một transaction duy nhất.</summary>
        public int DeleteSubtree(string id)
        {
            return DeleteSubtree(id, null);
        }

        /// <summary>Xóa cứng nhánh ghi chú món kèm ghi lưu vết trong cùng transaction.</summary>
        public int DeleteSubtree(string id, Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            if (string.IsNullOrEmpty(id))
                return 0;
            int deleted = 0;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                string rootName = DbHelper.Str(DbHelper.Scalar(conn, tx,
                    "SELECT NAME FROM DGHICHUPHACHE WHERE ID = @I", "@I", id)) ?? "";
                List<string> ids = CollectSubtreeIds(conn, tx, id, false);
                for (int i = ids.Count - 1; i >= 0; i--)
                {
                    deleted += DbHelper.Exec(conn, tx,
                        "DELETE FROM DGHICHUPHACHE WHERE ID = @I",
                        "@I", ids[i]);
                }
                if (deleted > 0 && auditEntriesFactory != null)
                {
                    IEnumerable<ActivityLogEntry> entries = auditEntriesFactory(rootName);
                    if (entries != null)
                        ActivityLogRepository.InsertBatch(conn, tx, entries);
                }
            });
            return deleted;
        }

        /// <summary>Duyệt BFS gom id gốc rồi tới các tầng con; xóa ngược từ cuối lên để xóa con trước cha.</summary>
        private static List<string> CollectSubtreeIds(FbConnection conn, FbTransaction tx, string rootId, bool activeOnly)
        {
            string sql = activeOnly
                ? "SELECT ID, PARENTID FROM DGHICHUPHACHE WHERE STATUS = @S"
                : "SELECT ID, PARENTID FROM DGHICHUPHACHE";
            DataTable dt = activeOnly
                ? DbHelper.Table(conn, tx, sql, "@S", ActiveStatus)
                : DbHelper.Table(conn, tx, sql);

            var childrenByParent = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            bool rootExists = false;
            foreach (DataRow r in dt.Rows)
            {
                string rowId = DbHelper.Str(r["ID"]) ?? "";
                string parentId = DbHelper.Str(r["PARENTID"]) ?? "";
                if (rowId == rootId)
                    rootExists = true;
                if (parentId.Length == 0 || rowId.Length == 0 || rowId == parentId)
                    continue;
                List<string> kids;
                if (!childrenByParent.TryGetValue(parentId, out kids))
                {
                    kids = new List<string>();
                    childrenByParent[parentId] = kids;
                }
                kids.Add(rowId);
            }

            var result = new List<string>();
            if (!rootExists)
                return result;

            var visited = new HashSet<string>(StringComparer.Ordinal);
            var queue = new Queue<string>();
            visited.Add(rootId);
            queue.Enqueue(rootId);
            while (queue.Count > 0)
            {
                string cur = queue.Dequeue();
                result.Add(cur);
                List<string> kids;
                if (!childrenByParent.TryGetValue(cur, out kids))
                    continue;
                for (int i = 0; i < kids.Count; i++)
                {
                    if (visited.Add(kids[i]))
                        queue.Enqueue(kids[i]);
                }
            }
            return result;
        }
    }
}
