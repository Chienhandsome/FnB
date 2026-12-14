using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    public sealed partial class RoomRepository
    {
        /// <summary>
        /// Lưu bàn (thêm/sửa) trong một transaction; kiểm trùng tên trong cùng transaction.
        /// Bảng giá áp dụng ghi cùng transaction (5.2). Trả kết quả kèm ID đã lưu.
        /// </summary>
        public RoomSaveResult SaveRoom(RoomRow row, List<PriceAssignment> prices, string actorId)
        {
            return SaveRoom(row, prices, actorId, null);
        }

        /// <summary>Lưu bàn kèm ghi lưu vết trong cùng transaction.</summary>
        public RoomSaveResult SaveRoom(
            RoomRow row,
            List<PriceAssignment> prices,
            string actorId,
            Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            var result = new RoomSaveResult();
            if (row == null)
            {
                result.ErrorMessage = "Không có dữ liệu bàn.";
                return result;
            }
            if (prices == null)
                prices = new List<PriceAssignment>();

            // Trạng thái bản ghi trước khi lưu: nếu lỗi/ném ngoại lệ thì trả lại y nguyên để lần lưu sau
            // vẫn được coi là THÊM MỚI (không để lại Id "ma" làm repo tưởng là sửa) — mẫu SaveProduct.
            bool isNew = string.IsNullOrEmpty(row.Id);
            string oldName = row.Name;
            try
            {
                DbHelper.InTransaction(_databasePath, (conn, tx) =>
                {
                    // Kiểm trống/trùng TRƯỚC khi gán Id và trước khi ghi (không có dòng nào được ghi nếu lỗi).
                    string name = ProductText.NormalizeName(row.Name);
                    if (name.Length == 0)
                    {
                        result.ErrorMessage = RoomText.RoomNameEmpty;
                        return;
                    }
                    if (string.IsNullOrEmpty(row.AreaId))
                    {
                        result.ErrorMessage = RoomText.RoomAreaEmpty;
                        return;
                    }
                    string excludeId = isNew ? "" : row.Id;
                    if (IsNameTakenIn(conn, tx, name, excludeId, row.AreaId))
                    {
                        result.ErrorMessage = RoomText.RoomNameDuplicateInArea(AreaNameIn(conn, tx, row.AreaId), name);
                        return;
                    }

                    // Kiểm pass → mới gán Id/dấu vết.
                    row.Name = name;
                    if (isNew)
                    {
                        row.Id = DbHelper.NewId();
                        row.Status = ActiveStatus;
                        row.CreatedById = actorId;
                        row.CreatedAt = DbHelper.Now();
                        row.ModifiedById = null;
                        row.ModifiedAt = null;
                        DbHelper.Exec(conn, tx,
                            "INSERT INTO DBAN (ID, NAME, DKHUVUCID, DBANGGIAID, DONGIA, CACHTINHGIO, DNHOMHIENTHIID, " +
                            "TIENMOBAN, DLOAIPHONGID, NOTE, IPCONGTAC, STATUS, " +
                            "USERCREATEDID, TIMECREATED, USERMODIFIEDID, TIMEMODIFIED) " +
                            "VALUES (@ID, @NAME, @DKHUVUCID, @DBANGGIAID, @DONGIA, @CACHTINHGIO, @DNHOMHIENTHIID, " +
                            "@TIENMOBAN, @DLOAIPHONGID, @NOTE, @IPCONGTAC, @STATUS, " +
                            "@USERCREATEDID, @TIMECREATED, NULL, NULL)",
                            RoomParams(row));
                    }
                    else
                    {
                        row.ModifiedById = actorId;
                        row.ModifiedAt = DbHelper.Now();
                        int updated = DbHelper.Exec(conn, tx,
                            "UPDATE DBAN SET NAME = @NAME, DKHUVUCID = @DKHUVUCID, DBANGGIAID = @DBANGGIAID, " +
                            "DONGIA = @DONGIA, CACHTINHGIO = @CACHTINHGIO, DNHOMHIENTHIID = @DNHOMHIENTHIID, " +
                            "TIENMOBAN = @TIENMOBAN, DLOAIPHONGID = @DLOAIPHONGID, NOTE = @NOTE, IPCONGTAC = @IPCONGTAC, " +
                            "USERMODIFIEDID = @USERMODIFIEDID, TIMEMODIFIED = @TIMEMODIFIED WHERE ID = @ID",
                            RoomParams(row));
                        if (updated == 0)
                        {
                            // Dòng đã bị xóa (hoặc Id không tồn tại): không ghi tiếp bảng giá, không báo thành công.
                            result.ErrorMessage = RoomText.RoomGone;
                            return;
                        }
                    }

                    // Bảng giá áp dụng: xóa hết dòng cũ rồi ghi lại (cùng transaction, 5.2).
                    DbHelper.Exec(conn, tx, "DELETE FROM DBANGGIATHEOBAN WHERE DBANID = @R", "@R", row.Id);
                    foreach (PriceAssignment p in prices)
                    {
                        if (string.IsNullOrEmpty(p.PriceListId))
                            continue;
                        DbHelper.Exec(conn, tx,
                            "INSERT INTO DBANGGIATHEOBAN (ID, NOTE, STATUS, USERCREATEDID, TIMECREATED, USERMODIFIEDID, TIMEMODIFIED, DBANID, DBANGGIAID) " +
                            "VALUES (@I, NULL, @S, @U, @T, NULL, NULL, @R, @P)",
                            "@I", DbHelper.NewId(), "@S", ActiveStatus, "@U", actorId, "@T", DbHelper.Now(),
                            "@R", row.Id, "@P", p.PriceListId);
                    }

                    if (auditEntriesFactory != null)
                    {
                        IEnumerable<ActivityLogEntry> entries = auditEntriesFactory(row.Id);
                        if (entries != null)
                            ActivityLogRepository.InsertBatch(conn, tx, entries);
                    }

                    result.Ok = true;
                    result.SavedId = row.Id;
                });
            }
            catch
            {
                if (isNew)
                    ResetNew(row, oldName);
                throw;
            }
            if (!result.Ok && isNew)
                ResetNew(row, oldName);
            return result;
        }

        /// <summary>Trả đối tượng về trạng thái "chưa lưu" sau khi thêm mới thất bại.</summary>
        private static void ResetNew(RoomRow row, string oldName)
        {
            row.Id = null;
            row.CreatedById = null;
            row.CreatedAt = null;
            row.Name = oldName;
        }

        // ------------------------------------------------------------------ Xóa (Q3/Q4)

        /// <summary>
        /// Xóa HẲN bàn (không thùng rác, Q3): kiểm tham chiếu trước, rồi xóa bảng giá gắn kèm + chính bàn,
        /// tất cả trong CÙNG một giao dịch (không để tham chiếu mới chen vào giữa hai bước).
        /// </summary>
        public RoomDeleteResult DeleteRoom(string id)
        {
            return DeleteRoom(id, null);
        }

        /// <summary>Xóa HẲN bàn kèm ghi lưu vết trong cùng transaction.</summary>
        public RoomDeleteResult DeleteRoom(string id, Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            var result = new RoomDeleteResult { Blocks = new List<ReferenceBlock>() };
            if (string.IsNullOrEmpty(id))
            {
                result.ErrorMessage = "Không có bàn để xóa.";
                return result;
            }

            string name = DbHelper.Read(_databasePath, conn =>
                DbHelper.Str(DbHelper.Scalar(conn, null, "SELECT NAME FROM DBAN WHERE ID = @I", "@I", id)));
            if (name == null)
            {
                result.ErrorMessage = RoomText.RoomGone;
                return result;
            }

            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                result.Blocks = CheckRoomReferencesIn(conn, tx, id);
                foreach (ReferenceBlock b in result.Blocks)
                {
                    if (b.Count > 0)
                    {
                        result.ErrorMessage = ReferenceChecker.BlockedMessage("bàn", name, b.Count);
                        return;
                    }
                }
                DbHelper.Exec(conn, tx, "DELETE FROM DBANGGIATHEOBAN WHERE DBANID = @R", "@R", id);
                if (DbHelper.Exec(conn, tx, "DELETE FROM DBAN WHERE ID = @I", "@I", id) == 0)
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

        // ------------------------------------------------------------------ Thêm nhanh (2.2/3.11)

        /// <summary>
        /// "Thêm nhanh bàn": kiểm tra TOÀN BỘ tên (trong DB và trong chính lần sinh) trước khi ghi dòng đầu
        /// (spec 2.2/3.11), rồi ghi mọi bàn của mọi khu vực trong MỘT transaction.
        /// Bàn mới: CACHTINHGIO = theo khu vực, DONGIA = 0, TIENMOBAN = 0, STATUS = 30.
        /// </summary>
        public QuickAddResult QuickAddRooms(List<QuickAddRequest> requests, string actorId)
        {
            return QuickAddRooms(requests, actorId, null);
        }

        /// <summary>Thêm nhanh nhiều bàn kèm ghi lưu vết trong cùng transaction.</summary>
        public QuickAddResult QuickAddRooms(
            List<QuickAddRequest> requests,
            string actorId,
            Func<List<string>, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            var result = new QuickAddResult();
            if (requests == null || requests.Count == 0)
            {
                result.ErrorMessage = "Không có khu vực nào để thêm bàn.";
                return result;
            }
            int total = 0;
            foreach (QuickAddRequest req in requests)
                if (req != null && req.Names != null)
                    total += req.Names.Count;
            if (total == 0)
            {
                result.ErrorMessage = "Không có bàn nào để thêm.";
                return result;
            }

            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                // Kiểm toàn bộ trước khi ghi: trùng trong DB → lỗi "đã tồn tại trong dữ liệu";
                // trùng trong lần sinh → lỗi "bị trùng lặp". Dừng ở tên lỗi đầu, không ghi gì.
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (QuickAddRequest req in requests)
                {
                    if (req == null || req.Names == null)
                        continue;
                    foreach (string raw in req.Names)
                    {
                        string name = ProductText.NormalizeName(raw);
                        if (name.Length == 0)
                            continue;
                        if (!seen.Add((req.AreaId ?? "") + "|" + name))
                        {
                            result.ErrorMessage = RoomText.QuickAddDuplicate(name);
                            return;
                        }
                        if (IsNameTakenIn(conn, tx, name, "", req.AreaId))
                        {
                            result.ErrorMessage = RoomText.RoomNameDuplicateInArea(AreaNameIn(conn, tx, req.AreaId), name);
                            return;
                        }
                    }
                }

                var createdNames = new List<string>(total);
                DateTime now = DbHelper.Now();
                foreach (QuickAddRequest req in requests)
                {
                    if (req == null || req.Names == null || string.IsNullOrEmpty(req.AreaId))
                        continue;
                    foreach (string raw in req.Names)
                    {
                        string name = ProductText.NormalizeName(raw);
                        if (name.Length == 0)
                            continue;
                        DbHelper.Exec(conn, tx,
                            "INSERT INTO DBAN (ID, NAME, DKHUVUCID, DBANGGIAID, DONGIA, CACHTINHGIO, DNHOMHIENTHIID, " +
                            "TIENMOBAN, DLOAIPHONGID, NOTE, IPCONGTAC, STATUS, " +
                            "USERCREATEDID, TIMECREATED, USERMODIFIEDID, TIMEMODIFIED) " +
                            "VALUES (@ID, @NAME, @DKHUVUCID, NULL, 0, @CACHTINHGIO, NULL, 0, NULL, NULL, NULL, @STATUS, " +
                            "@USERCREATEDID, @TIMECREATED, NULL, NULL)",
                            "@ID", DbHelper.NewId(), "@NAME", name, "@DKHUVUCID", req.AreaId,
                            "@CACHTINHGIO", RoomCalc.ByArea, "@STATUS", ActiveStatus,
                            "@USERCREATEDID", actorId, "@TIMECREATED", now);
                        createdNames.Add(name);
                    }
                }

                if (createdNames.Count > 0 && auditEntriesFactory != null)
                {
                    IEnumerable<ActivityLogEntry> entries = auditEntriesFactory(createdNames);
                    if (entries != null)
                        ActivityLogRepository.InsertBatch(conn, tx, entries);
                }

                result.Ok = true;
                result.CreatedCount = createdNames.Count;
            });
            return result;
        }
    }
}
