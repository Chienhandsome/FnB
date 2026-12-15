using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Danh mục Đơn vị tính (DDONVITINH), spec docs/specs/danh-muc-don-vi-tinh.md. Danh sách phẳng (ITEMTYPE 0/trống).
    /// Xóa = đưa vào thùng rác (STATUS -30); xóa vĩnh viễn chặn khi còn tham chiếu (spec §1).
    /// Giá trị mặc định ở STABLEDESC.DEFAULTID như app gốc.
    /// </summary>
    public sealed class UnitRepository
    {
        private const string Filter = "(ITEMTYPE IS NULL OR ITEMTYPE = 0)";

        /// <summary>Các cột trỏ tới ĐVT (spec §1).</summary>
        private static readonly string[][] References =
        {
            new[] { "DMATHANG", "DDONVITINHID" },
            new[] { "DMATHANG", "DDONVITINHCHANID" },
            new[] { "TBAOGIACHITIET", "DDONVITINHID" },
            new[] { "TDATHANGCHITIET", "DDONVITINHID" },
            new[] { "TDONHANGCHITIET", "DDONVITINHID" },
            new[] { "TINCHEBIEN", "DDONVITINHID" },
            new[] { "TLUUTAMCHITIET", "DDONVITINHID" }
        };

        private readonly string _databasePath;

        public UnitRepository(string databasePath)
        {
            _databasePath = databasePath;
        }

        public List<UnitRow> LoadAll()
        {
            return LoadByStatus(RecycleBin.ActiveStatus);
        }

        public List<UnitRow> LoadRecycled()
        {
            return LoadByStatus(RecycleBin.RecycledStatus);
        }

        private List<UnitRow> LoadByStatus(int status)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT ID, NAME, NOTE, SIMAGEID FROM DDONVITINH WHERE STATUS = @S AND " + Filter + " ORDER BY SORTORDER, NAME",
                    "@S", status);
                var list = new List<UnitRow>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    list.Add(RowFrom(r));
                return list;
            });
        }

        public UnitRow Load(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null, "SELECT ID, NAME, NOTE, SIMAGEID FROM DDONVITINH WHERE ID = @I", "@I", id);
                return dt.Rows.Count == 0 ? null : RowFrom(dt.Rows[0]);
            });
        }

        /// <summary>Thêm (Id rỗng) hoặc sửa. Trả Id đã lưu; lỗi nghiệp vụ trả null và đặt <paramref name="error"/>.</summary>
        public string Save(UnitRow row, string actorId, out string error, Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            string err = null;
            string savedId = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                string name = ProductText.NormalizeName(row.Name);
                if (name.Length == 0)
                {
                    err = UnitText.NameEmpty;
                    return;
                }
                if (IsNameTakenIn(conn, tx, name, row.Id))
                {
                    err = UnitText.NameDuplicate(name);
                    return;
                }
                string note = string.IsNullOrWhiteSpace(row.Note) ? null : row.Note.Trim();
                string image = string.IsNullOrEmpty(row.ImageId) ? null : row.ImageId;
                string id = row.Id;
                if (string.IsNullOrEmpty(id))
                {
                    id = DbHelper.NewId();
                    object maxAuto = DbHelper.Scalar(conn, tx, "SELECT MAX(AUTOID) FROM DDONVITINH");
                    long autoId = maxAuto == null || maxAuto is DBNull ? 1 : Convert.ToInt64(maxAuto) + 1;
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO DDONVITINH (ID, NAME, NOTE, SIMAGEID, STATUS, USERCREATEDID, TIMECREATED, SORTORDER, PARENTID, " +
                        "PARENTDIR, ITEMTYPE, AUTOID) VALUES (@ID, @NAME, @NOTE, @IMG, @STATUS, @UC, @TC, @SORT, '', '', 0, @AUTO)",
                        "@ID", id, "@NAME", name, "@NOTE", note, "@IMG", image, "@STATUS", RecycleBin.ActiveStatus, "@UC", actorId,
                        "@TC", DbHelper.Now(), "@SORT", NextSortOrder(conn, tx), "@AUTO", autoId);
                }
                else
                {
                    int updated = DbHelper.Exec(conn, tx,
                        "UPDATE DDONVITINH SET NAME = @NAME, NOTE = @NOTE, SIMAGEID = @IMG, USERMODIFIEDID = @UM, TIMEMODIFIED = @TM " +
                        "WHERE ID = @ID AND STATUS = @S",
                        "@NAME", name, "@NOTE", note, "@IMG", image, "@UM", actorId, "@TM", DbHelper.Now(), "@ID", id,
                        "@S", RecycleBin.ActiveStatus);
                    if (updated == 0)
                    {
                        err = UnitText.Gone;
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
                if (name == null || RecycleBin.MoveIn(conn, tx, UnitText.TableName, id, actorId) == 0)
                {
                    error = UnitText.Gone;
                    return;
                }
                ClearDefaultIfMatches(conn, tx, id);
                InsertAudit(conn, tx, auditEntriesFactory, name);
            });
            return error;
        }

        /// <summary>Khôi phục; chặn khi đã có ĐVT đang dùng trùng tên.</summary>
        public string Restore(string id, string actorId)
        {
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                string name = NameOf(conn, tx, id);
                if (name == null)
                {
                    error = UnitText.Gone;
                    return;
                }
                if (IsNameTakenIn(conn, tx, name, id))
                {
                    error = RecycleText.RestoreDuplicate("đơn vị tính", name);
                    return;
                }
                if (RecycleBin.RestoreIn(conn, tx, UnitText.TableName, id, actorId) == 0)
                    error = UnitText.Gone;
            });
            return error;
        }

        /// <summary>Xóa vĩnh viễn. Trả null khi xóa được, ngược lại trả thông báo chặn.</summary>
        public string DeletePermanently(string id, Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                string name = NameOf(conn, tx, id);
                if (name == null)
                {
                    error = UnitText.Gone;
                    return;
                }
                int refs = CountReferences(conn, tx, id);
                if (refs > 0)
                {
                    error = UnitText.Blocked(name, refs);
                    return;
                }
                DbHelper.Exec(conn, tx, "DELETE FROM DDONVITINH WHERE ID = @I", "@I", id);
                ClearDefaultIfMatches(conn, tx, id);
                InsertAudit(conn, tx, auditEntriesFactory, name);
            });
            return error;
        }

        public string LoadDefaultId()
        {
            return DbHelper.Read(_databasePath, conn => DbHelper.Str(DbHelper.Scalar(conn, null,
                "SELECT FIRST 1 DEFAULTID FROM STABLEDESC WHERE NAME = @T", "@T", UnitText.TableName)));
        }

        public void SaveDefaultId(string id)
        {
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                DbHelper.Exec(conn, tx, "UPDATE STABLEDESC SET DEFAULTID = @D WHERE NAME = @T",
                    "@D", string.IsNullOrEmpty(id) ? null : id, "@T", UnitText.TableName);
            });
        }

        private static int CountReferences(FbConnection conn, FbTransaction tx, string id)
        {
            int total = 0;
            foreach (string[] r in References)
                total += DbHelper.Int(DbHelper.Scalar(conn, tx, "SELECT COUNT(*) FROM " + r[0] + " WHERE " + r[1] + " = @I", "@I", id));
            return total;
        }

        // Cột NAME dùng collation UNICODE_CI_AI: so không phân biệt hoa thường và dấu. Bản trong thùng rác không chặn.
        private static bool IsNameTakenIn(FbConnection conn, FbTransaction tx, string name, string excludeId)
        {
            return DbHelper.Int(DbHelper.Scalar(conn, tx,
                "SELECT COUNT(*) FROM DDONVITINH WHERE STATUS = @S AND " + Filter + " AND NAME = @N AND ID <> @I",
                "@S", RecycleBin.ActiveStatus, "@N", name, "@I", excludeId ?? "")) > 0;
        }

        private static string NameOf(FbConnection conn, FbTransaction tx, string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            return DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT NAME FROM DDONVITINH WHERE ID = @I", "@I", id));
        }

        private static void ClearDefaultIfMatches(FbConnection conn, FbTransaction tx, string id)
        {
            DbHelper.Exec(conn, tx,
                "UPDATE STABLEDESC SET DEFAULTID = NULL WHERE NAME = @T AND DEFAULTID = @I", "@T", UnitText.TableName, "@I", id);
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

        // Cùng kiểu sắp xếp app gốc: ZZZZ, ZZZa, ZZZb, …
        private static string NextSortOrder(FbConnection conn, FbTransaction tx)
        {
            string max = DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT MAX(SORTORDER) FROM DDONVITINH"));
            if (string.IsNullOrEmpty(max))
                return "ZZZZ";
            char last = max[max.Length - 1];
            string head = max.Substring(0, max.Length - 1);
            if (last == 'Z')
                return head + "a";
            if (last < 'z')
                return head + (char)(last + 1);
            return max + "a";
        }

        private static UnitRow RowFrom(DataRow r)
        {
            return new UnitRow
            {
                Id = DbHelper.Str(r["ID"]),
                Name = DbHelper.Str(r["NAME"]) ?? "",
                Note = DbHelper.Str(r["NOTE"]),
                ImageId = DbHelper.Str(r["SIMAGEID"])
            };
        }
    }
}
