using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Thùng rác phòng/bàn (docs/specs/thung-rac-danh-muc.md §3). Xóa vĩnh viễn dùng <see cref="DeleteRoom(string, Func{string, IEnumerable{ActivityLogEntry}})"/>.</summary>
    public sealed partial class RoomRepository
    {
        /// <summary>Mọi bàn trong thùng rác (STATUS = -30), xếp theo tên — cùng câu SELECT như <see cref="LoadRooms"/>.</summary>
        public List<RoomRow> LoadRecycledRooms()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT " + SelectList + " " + SelectFrom + "WHERE R.STATUS = @S ORDER BY R.NAME",
                    "@S", RecycleBin.RecycledStatus);
                var list = new List<RoomRow>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    list.Add(RowFrom(r));
                return list;
            });
        }

        /// <summary>Đưa bàn vào thùng rác (STATUS = -30); không chặn vì đang được dùng.</summary>
        public RoomDeleteResult MoveRoomToRecycle(string id, string actorId)
        {
            return MoveRoomToRecycle(id, actorId, null);
        }

        /// <summary>Đưa bàn vào thùng rác (STATUS = -30); không chặn vì đang được dùng. Ghi lưu vết cùng transaction.</summary>
        public RoomDeleteResult MoveRoomToRecycle(
            string id,
            string actorId,
            Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            var result = new RoomDeleteResult { Blocks = new List<ReferenceBlock>() };
            if (string.IsNullOrEmpty(id))
            {
                result.ErrorMessage = "Không có bàn để xóa.";
                return result;
            }
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                string name = DbHelper.Str(DbHelper.Scalar(conn, tx,
                    "SELECT NAME FROM DBAN WHERE ID = @I", "@I", id));
                if (name == null || RecycleBin.MoveIn(conn, tx, "DBAN", id, actorId) == 0)
                {
                    result.ErrorMessage = RoomText.RoomGone;
                    return;
                }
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

        /// <summary>Khôi phục bàn từ thùng rác; chặn khi đã có bàn đang dùng trùng tên trong cùng khu vực.</summary>
        public RoomDeleteResult RestoreRoom(string id, string actorId)
        {
            var result = new RoomDeleteResult { Blocks = new List<ReferenceBlock>() };
            if (string.IsNullOrEmpty(id))
            {
                result.ErrorMessage = "Không có bàn để khôi phục.";
                return result;
            }
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                DataTable dt = DbHelper.Table(conn, tx,
                    "SELECT NAME, DKHUVUCID FROM DBAN WHERE ID = @I AND STATUS = @R",
                    "@I", id, "@R", RecycleBin.RecycledStatus);
                if (dt.Rows.Count == 0)
                {
                    result.ErrorMessage = "Bàn không còn trong thùng rác.";
                    return;
                }
                string name = DbHelper.Str(dt.Rows[0]["NAME"]) ?? "";
                string areaId = DbHelper.Str(dt.Rows[0]["DKHUVUCID"]) ?? "";
                string norm = ProductText.NormalizeName(name);
                if (norm.Length > 0 && IsNameTakenIn(conn, tx, norm, id, areaId))
                {
                    result.ErrorMessage = RecycleText.RestoreDuplicate("bàn", name);
                    return;
                }
                RecycleBin.RestoreIn(conn, tx, "DBAN", id, actorId);
                result.Ok = true;
            });
            return result;
        }
    }
}
