using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Thùng rác ca làm việc (DCALAMVIEC, docs/specs/thung-rac-danh-muc.md §3).</summary>
    public sealed partial class ShiftRepository
    {
        /// <summary>Mọi ca làm việc trong thùng rác (STATUS = -30), xếp theo tên — cùng câu SELECT như <see cref="LoadAll"/>.</summary>
        public List<ShiftRow> LoadRecycledShifts()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    BuildSelectSql(conn, null) + "WHERE C.STATUS = @S AND " + AliasItemFilter + " ORDER BY C.NAME",
                    "@S", RecycleBin.RecycledStatus);
                var list = new List<ShiftRow>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    list.Add(RowFrom(r));
                return list;
            });
        }

        /// <summary>Đưa ca làm việc vào thùng rác (STATUS = -30); không chặn vì đang được dùng.</summary>
        public ShiftDeleteResult MoveShiftToRecycle(string id, string actorId)
        {
            return MoveShiftToRecycle(id, actorId, null);
        }

        /// <summary>Đưa ca làm việc vào thùng rác (STATUS = -30); không chặn vì đang được dùng. Ghi lưu vết cùng transaction.</summary>
        public ShiftDeleteResult MoveShiftToRecycle(
            string id,
            string actorId,
            Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            var result = new ShiftDeleteResult { Blocks = new List<ReferenceBlock>() };
            if (string.IsNullOrEmpty(id))
            {
                result.ErrorMessage = ShiftText.NotFound;
                return result;
            }
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                string name = DbHelper.Str(DbHelper.Scalar(conn, tx,
                    "SELECT NAME FROM DCALAMVIEC WHERE ID = @I", "@I", id));
                if (name == null || RecycleBin.MoveIn(conn, tx, ShiftText.TableName, id, actorId) == 0)
                {
                    result.ErrorMessage = ShiftText.NotFound;
                    return;
                }
                ClearDefaultIfMatchesIn(conn, tx, id);
                if (auditEntriesFactory != null)
                {
                    IEnumerable<ActivityLogEntry> entries = auditEntriesFactory(name);
                    if (entries != null)
                        ActivityLogRepository.InsertBatch(conn, tx, entries);
                }
                result.Ok = true;
            });
            return result;
        }

        /// <summary>Khôi phục ca làm việc từ thùng rác; chặn khi đã có ca đang dùng trùng tên.</summary>
        public ShiftDeleteResult RestoreShift(string id, string actorId)
        {
            var result = new ShiftDeleteResult { Blocks = new List<ReferenceBlock>() };
            if (string.IsNullOrEmpty(id))
            {
                result.ErrorMessage = "Không có ca làm việc để khôi phục.";
                return result;
            }
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                DataTable dt = DbHelper.Table(conn, tx,
                    "SELECT NAME FROM DCALAMVIEC WHERE ID = @I AND STATUS = @R",
                    "@I", id, "@R", RecycleBin.RecycledStatus);
                if (dt.Rows.Count == 0)
                {
                    result.ErrorMessage = "Ca làm việc không còn trong thùng rác.";
                    return;
                }
                string name = DbHelper.Str(dt.Rows[0]["NAME"]) ?? "";
                if (name.Length > 0 && IsNameTakenIn(conn, tx, name, id))
                {
                    result.ErrorMessage = RecycleText.RestoreDuplicate("ca làm việc", name);
                    return;
                }
                RecycleBin.RestoreIn(conn, tx, ShiftText.TableName, id, actorId);
                result.Ok = true;
            });
            return result;
        }
    }
}
