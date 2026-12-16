using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Danh mục Loại phòng (DLOAIPHONG), docs/specs/danh-muc-loai-phong/ (duyệt 14/12).
    /// Danh sách phẳng; tên không trùng theo collation cột (UNICODE_CI_AI); xóa = đưa vào thùng rác (STATUS -30),
    /// xóa vĩnh viễn chặn khi DBAN hoặc TSUACHUA còn dùng.
    /// SORTORDER ghi dạng số nguyên vì màn Theo dõi đặt phòng ép kiểu cột này sang INTEGER.
    /// </summary>
    public sealed class RoomTypeRepository
    {
        private const string TableName = "DLOAIPHONG";
        private const string FlatFilter = "(ITEMTYPE IS NULL OR ITEMTYPE = 0)";
        private const string Columns = "ID, NAME, SIMAGEID, MAUCHU, MAUNEN, NOTE";

        public const string NameEmpty = "Trường \"Tên loại phòng\" không được trống!";
        public const string Gone = "Loại phòng không còn tồn tại.";

        private readonly string _databasePath;

        public RoomTypeRepository(string databasePath)
        {
            _databasePath = databasePath;
        }

        public static string NameDuplicate(string name)
        {
            return "Loại phòng '" + name + "' đã tồn tại trong hệ thống!";
        }

        /// <summary>Thông báo chặn xóa: nêu số bàn và số phiếu sửa chữa còn gắn loại (Q1).</summary>
        public static string InUse(string name, int rooms, int repairs)
        {
            var parts = new List<string>();
            if (rooms > 0)
                parts.Add(rooms + " bàn");
            if (repairs > 0)
                parts.Add(repairs + " phiếu sửa chữa");
            return "Bạn không thể xóa loại phòng '" + name + "' vì đang được dùng ở " + string.Join(" và ", parts) + ".";
        }

        public List<RoomTypeRow> LoadAll()
        {
            return LoadByStatus(RecycleBin.ActiveStatus);
        }

        public List<RoomTypeRow> LoadRecycled()
        {
            return LoadByStatus(RecycleBin.RecycledStatus);
        }

        private List<RoomTypeRow> LoadByStatus(int status)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT " + Columns + " FROM DLOAIPHONG WHERE STATUS = @S AND " + FlatFilter + " ORDER BY NAME",
                    "@S", status);
                var list = new List<RoomTypeRow>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    list.Add(RowFrom(r));
                return list;
            });
        }

        public List<LookupItem> LoadLookupItems()
        {
            var items = new List<LookupItem>();
            foreach (RoomTypeRow row in LoadAll())
                items.Add(new LookupItem { Id = row.Id, Name = row.Name });
            return items;
        }

        public RoomTypeRow Load(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null, "SELECT " + Columns + " FROM DLOAIPHONG WHERE ID = @I", "@I", id);
                return dt.Rows.Count == 0 ? null : RowFrom(dt.Rows[0]);
            });
        }

        /// <summary>Thêm (Id rỗng) hoặc sửa. Trả Id đã lưu; lỗi nghiệp vụ trả null và đặt <paramref name="error"/>.</summary>
        public string Save(
            RoomTypeRow row,
            string actorId,
            out string error,
            Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            string err = null;
            string savedId = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                string name = ProductText.NormalizeName(row.Name);
                if (name.Length == 0)
                {
                    err = NameEmpty;
                    return;
                }
                // NAME so theo collation UNICODE_CI_AI của cột: "vip" trùng "VIP". Bản trong thùng rác không chặn.
                if (IsNameTakenIn(conn, tx, name, row.Id))
                {
                    err = NameDuplicate(name);
                    return;
                }
                string note = string.IsNullOrWhiteSpace(row.Note) ? null : row.Note.Trim();
                string imageId = string.IsNullOrEmpty(row.ImageId) ? null : row.ImageId;
                string id = row.Id;
                if (string.IsNullOrEmpty(id))
                {
                    id = DbHelper.NewId();
                    object maxAuto = DbHelper.Scalar(conn, tx, "SELECT MAX(AUTOID) FROM DLOAIPHONG");
                    long autoId = maxAuto == null || maxAuto is DBNull ? 1 : Convert.ToInt64(maxAuto) + 1;
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO DLOAIPHONG (ID, NAME, SIMAGEID, MAUCHU, MAUNEN, NOTE, STATUS, USERCREATEDID, TIMECREATED, " +
                        "SORTORDER, PARENTID, PARENTDIR, ITEMTYPE, AUTOID) VALUES (@ID, @NAME, @IMG, @CHU, @NEN, @NOTE, @STATUS, " +
                        "@UC, @TC, @SORT, '', '', 0, @AUTO)",
                        "@ID", id, "@NAME", name, "@IMG", imageId, "@CHU", row.ForeArgb, "@NEN", row.BackArgb, "@NOTE", note,
                        "@STATUS", RecycleBin.ActiveStatus, "@UC", actorId, "@TC", DbHelper.Now(), "@SORT", NextSortOrder(conn, tx), "@AUTO", autoId);
                }
                else
                {
                    int updated = DbHelper.Exec(conn, tx,
                        "UPDATE DLOAIPHONG SET NAME = @NAME, SIMAGEID = @IMG, MAUCHU = @CHU, MAUNEN = @NEN, NOTE = @NOTE, " +
                        "USERMODIFIEDID = @UM, TIMEMODIFIED = @TM WHERE ID = @ID AND STATUS = @S",
                        "@NAME", name, "@IMG", imageId, "@CHU", row.ForeArgb, "@NEN", row.BackArgb, "@NOTE", note,
                        "@UM", actorId, "@TM", DbHelper.Now(), "@ID", id, "@S", RecycleBin.ActiveStatus);
                    if (updated == 0)
                    {
                        err = Gone;
                        return;
                    }
                }
                InsertAudit(conn, tx, auditEntriesFactory, id);
                row.Name = name;
                savedId = id;
            });
            error = err;
            return err == null ? savedId : null;
        }

        /// <summary>Đưa vào thùng rác (không chặn vì đang dùng). Trả null khi được, ngược lại trả lỗi.</summary>
        public string MoveToRecycle(string id, string actorId, Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                string name = NameOf(conn, tx, id);
                if (name == null || RecycleBin.MoveIn(conn, tx, TableName, id, actorId) == 0)
                {
                    error = Gone;
                    return;
                }
                ClearDefaultIfMatches(conn, tx, id);
                InsertAudit(conn, tx, auditEntriesFactory, name);
            });
            return error;
        }

        /// <summary>Khôi phục từ thùng rác; chặn khi đã có loại phòng đang dùng trùng tên.</summary>
        public string Restore(string id, string actorId)
        {
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                string name = NameOf(conn, tx, id);
                if (name == null)
                {
                    error = Gone;
                    return;
                }
                if (IsNameTakenIn(conn, tx, name, id))
                {
                    error = RecycleText.RestoreDuplicate("loại phòng", name);
                    return;
                }
                if (RecycleBin.RestoreIn(conn, tx, TableName, id, actorId) == 0)
                    error = Gone;
            });
            return error;
        }

        /// <summary>Xóa hẳn. Trả null khi xóa được, ngược lại trả thông báo chặn (còn bàn hoặc phiếu sửa chữa dùng).</summary>
        public string Delete(string id, Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                string name = NameOf(conn, tx, id);
                if (name == null)
                {
                    error = Gone;
                    return;
                }
                int rooms = DbHelper.Int(DbHelper.Scalar(conn, tx, "SELECT COUNT(*) FROM DBAN WHERE DLOAIPHONGID = @I", "@I", id));
                int repairs = DbHelper.Int(DbHelper.Scalar(conn, tx, "SELECT COUNT(*) FROM TSUACHUA WHERE DLOAIPHONGID = @I", "@I", id));
                if (rooms + repairs > 0)
                {
                    error = InUse(name, rooms, repairs);
                    return;
                }
                DbHelper.Exec(conn, tx, "DELETE FROM DLOAIPHONG WHERE ID = @I", "@I", id);
                ClearDefaultIfMatches(conn, tx, id);
                InsertAudit(conn, tx, auditEntriesFactory, name);
            });
            return error;
        }

        public string LoadDefaultId()
        {
            return DbHelper.Read(_databasePath, conn => DbHelper.Str(DbHelper.Scalar(conn, null,
                "SELECT FIRST 1 DEFAULTID FROM STABLEDESC WHERE NAME = @T", "@T", TableName)));
        }

        public void SaveDefaultId(string id)
        {
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                DbHelper.Exec(conn, tx, "UPDATE STABLEDESC SET DEFAULTID = @D WHERE NAME = @T",
                    "@D", string.IsNullOrEmpty(id) ? null : id, "@T", TableName);
            });
        }

        private static void ClearDefaultIfMatches(FbConnection conn, FbTransaction tx, string id)
        {
            DbHelper.Exec(conn, tx,
                "UPDATE STABLEDESC SET DEFAULTID = NULL WHERE NAME = @T AND DEFAULTID = @I",
                "@T", TableName, "@I", id);
        }

        private static bool IsNameTakenIn(FbConnection conn, FbTransaction tx, string name, string excludeId)
        {
            return DbHelper.Int(DbHelper.Scalar(conn, tx,
                "SELECT COUNT(*) FROM DLOAIPHONG WHERE STATUS = @S AND " + FlatFilter + " AND NAME = @N AND ID <> @I",
                "@S", RecycleBin.ActiveStatus, "@N", name, "@I", excludeId ?? "")) > 0;
        }

        private static string NameOf(FbConnection conn, FbTransaction tx, string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            return DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT NAME FROM DLOAIPHONG WHERE ID = @I", "@I", id));
        }

        private static void InsertAudit(
            FbConnection conn, FbTransaction tx, Func<string, IEnumerable<ActivityLogEntry>> factory, string value)
        {
            if (factory == null)
                return;
            IEnumerable<ActivityLogEntry> entries = factory(value);
            if (entries != null)
                ActivityLogRepository.InsertBatch(conn, tx, entries);
        }

        // Số nguyên lớn nhất + 1; giá trị không phải số bị bỏ qua (BookingCalendarRepository ép kiểu INTEGER).
        private static string NextSortOrder(FbConnection conn, FbTransaction tx)
        {
            DataTable dt = DbHelper.Table(conn, tx, "SELECT SORTORDER FROM DLOAIPHONG");
            int max = 0;
            foreach (DataRow r in dt.Rows)
            {
                int v;
                string s = DbHelper.Str(r["SORTORDER"]);
                if (s != null && int.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) && v > max)
                    max = v;
            }
            return (max + 1).ToString(CultureInfo.InvariantCulture);
        }

        private static RoomTypeRow RowFrom(DataRow r)
        {
            return new RoomTypeRow
            {
                Id = DbHelper.Str(r["ID"]),
                Name = DbHelper.Str(r["NAME"]) ?? "",
                ImageId = DbHelper.Str(r["SIMAGEID"]),
                ForeArgb = r["MAUCHU"] is DBNull ? 0 : Convert.ToInt32(r["MAUCHU"]),
                BackArgb = r["MAUNEN"] is DBNull ? 0 : Convert.ToInt32(r["MAUNEN"]),
                Note = DbHelper.Str(r["NOTE"])
            };
        }
    }
}
