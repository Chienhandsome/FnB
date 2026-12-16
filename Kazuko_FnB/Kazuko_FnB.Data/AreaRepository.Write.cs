using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    public sealed partial class AreaRepository
    {
        /// <summary>
        /// Lưu khu vực (thêm/sửa) trong MỘT transaction gồm cả bảng giá, truy cập và mặt hàng mặc định (5.2);
        /// kiểm trùng tên trong cùng transaction. Trả ID đã lưu; lỗi thì trả ErrorMessage (null khi lưu được).
        /// </summary>
        public AreaSaveResult Save(AreaRow row, List<PriceAssignment> prices, List<string> accessUserIds,
            List<AreaDefaultItem> defaultItems, string actorId)
        {
            return Save(row, prices, accessUserIds, defaultItems, actorId, null);
        }

        /// <summary>Lưu khu vực kèm ghi lưu vết trong cùng transaction.</summary>
        public AreaSaveResult Save(AreaRow row, List<PriceAssignment> prices, List<string> accessUserIds,
            List<AreaDefaultItem> defaultItems, string actorId,
            Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            var result = new AreaSaveResult();
            if (row == null)
            {
                result.ErrorMessage = "Không có dữ liệu khu vực.";
                return result;
            }
            if (prices == null)
                prices = new List<PriceAssignment>();
            if (accessUserIds == null)
                accessUserIds = new List<string>();
            if (defaultItems == null)
                defaultItems = new List<AreaDefaultItem>();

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
                        result.ErrorMessage = RoomText.AreaNameEmpty;
                        return;
                    }
                    string excludeId = isNew ? "" : row.Id;
                    if (IsNameTakenIn(conn, tx, name, excludeId))
                    {
                        result.ErrorMessage = RoomText.AreaNameDuplicate(name);
                        return;
                    }

                    // Kiểm pass → mới gán Id/dấu vết.
                    row.Name = name;
                    DateTime now = DbHelper.Now();
                    if (isNew)
                    {
                        row.Id = DbHelper.NewId();
                        row.Status = ActiveStatus;
                        row.CreatedById = actorId;
                        row.CreatedAt = now;
                        row.ModifiedById = null;
                        row.ModifiedAt = null;
                        int autoId = NextAutoId(conn, tx);
                        DbHelper.Exec(conn, tx,
                            "INSERT INTO DKHUVUC (ID, NAME, STEMPLATEID, DKHOHANGID, DGIAMATHANGID, DGIATHEOGIOID, TUGIO, DENGIO, " +
                            "TIENMOBAN, DONGIA, DBANGGIAID, CACHTINHGIO, DBIEUTUONGID, SIMAGEID, TABHIENTHI, NOTE, STATUS, " +
                            "PARENTID, PARENTDIR, ITEMTYPE, AUTOID, SORTORDER, " +
                            "USERCREATEDID, TIMECREATED, USERMODIFIEDID, TIMEMODIFIED) " +
                            "VALUES (@ID, @NAME, @STEMPLATEID, @DKHOHANGID, @DGIAMATHANGID, @DGIATHEOGIOID, @TUGIO, @DENGIO, " +
                            "@TIENMOBAN, @DONGIA, @DBANGGIAID, @CACHTINHGIO, @DBIEUTUONGID, @SIMAGEID, @TABHIENTHI, @NOTE, @STATUS, " +
                            "'', '', NULL, @AUTOID, 'ZZZZ', " +
                            "@USERCREATEDID, @TIMECREATED, NULL, NULL)",
                            AreaParams(row, autoId));
                    }
                    else
                    {
                        row.ModifiedById = actorId;
                        row.ModifiedAt = now;
                        int updated = DbHelper.Exec(conn, tx,
                            "UPDATE DKHUVUC SET NAME = @NAME, STEMPLATEID = @STEMPLATEID, DKHOHANGID = @DKHOHANGID, " +
                            "DGIAMATHANGID = @DGIAMATHANGID, DGIATHEOGIOID = @DGIATHEOGIOID, TUGIO = @TUGIO, DENGIO = @DENGIO, " +
                            "TIENMOBAN = @TIENMOBAN, DONGIA = @DONGIA, DBANGGIAID = @DBANGGIAID, CACHTINHGIO = @CACHTINHGIO, " +
                            "DBIEUTUONGID = @DBIEUTUONGID, SIMAGEID = @SIMAGEID, TABHIENTHI = @TABHIENTHI, NOTE = @NOTE, " +
                            "USERMODIFIEDID = @USERMODIFIEDID, TIMEMODIFIED = @TIMEMODIFIED WHERE ID = @ID",
                            AreaParams(row, 0));
                        if (updated == 0)
                        {
                            // Dòng đã bị xóa (hoặc Id không tồn tại): không ghi tiếp các bảng con, không báo thành công.
                            result.ErrorMessage = RoomText.AreaGone;
                            return;
                        }
                    }

                    // Ba bảng con: xóa hết dòng cũ rồi ghi lại (cùng transaction, 5.2).
                    DbHelper.Exec(conn, tx, "DELETE FROM DBANGGIATHEOKHUVUC WHERE DKHUVUCID = @A", "@A", row.Id);
                    foreach (PriceAssignment p in prices)
                    {
                        if (string.IsNullOrEmpty(p.PriceListId))
                            continue;
                        DbHelper.Exec(conn, tx,
                            "INSERT INTO DBANGGIATHEOKHUVUC (ID, NOTE, STATUS, USERCREATEDID, TIMECREATED, USERMODIFIEDID, TIMEMODIFIED, DKHUVUCID, DBANGGIAID) " +
                            "VALUES (@I, NULL, @S, @U, @T, NULL, NULL, @A, @P)",
                            "@I", DbHelper.NewId(), "@S", ActiveStatus, "@U", actorId, "@T", now,
                            "@A", row.Id, "@P", p.PriceListId);
                    }

                    DbHelper.Exec(conn, tx, "DELETE FROM DTKTHEOKHUVUC WHERE DKHUVUCID = @A", "@A", row.Id);
                    foreach (string userId in accessUserIds)
                    {
                        if (string.IsNullOrEmpty(userId))
                            continue;
                        DbHelper.Exec(conn, tx,
                            "INSERT INTO DTKTHEOKHUVUC (ID, NOTE, STATUS, USERCREATEDID, TIMECREATED, USERMODIFIEDID, TIMEMODIFIED, DKHUVUCID, SUSERID) " +
                            "VALUES (@I, NULL, @S, @U, @T, NULL, NULL, @A, @U2)",
                            "@I", DbHelper.NewId(), "@S", ActiveStatus, "@U", actorId, "@T", now,
                            "@A", row.Id, "@U2", userId);
                    }

                    DbHelper.Exec(conn, tx, "DELETE FROM DMATHANGMACDINH WHERE DKHUVUCID = @A", "@A", row.Id);
                    foreach (AreaDefaultItem item in defaultItems)
                    {
                        if (string.IsNullOrEmpty(item.ProductId) || item.Quantity <= 0m)
                            continue;
                        DbHelper.Exec(conn, tx,
                            "INSERT INTO DMATHANGMACDINH (ID, NOTE, STATUS, USERCREATEDID, TIMECREATED, USERMODIFIEDID, TIMEMODIFIED, DKHUVUCID, DMATHANGID, SOLUONG) " +
                            "VALUES (@I, NULL, @S, @U, @T, NULL, NULL, @A, @P, @Q)",
                            "@I", DbHelper.NewId(), "@S", ActiveStatus, "@U", actorId, "@T", now,
                            "@A", row.Id, "@P", item.ProductId, "@Q", item.Quantity);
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
        private static void ResetNew(AreaRow row, string oldName)
        {
            row.Id = null;
            row.CreatedById = null;
            row.CreatedAt = null;
            row.Name = oldName;
        }

        /// <summary>
        /// Xóa HẲN khu vực. Bị chặn khi còn bàn đang dùng (Q4). Các dòng bảng giá/truy cập/mặt hàng mặc định
        /// gắn kèm bị xóa theo trong cùng transaction. Trả null khi xóa được, ngược lại trả thông báo chặn.
        /// </summary>
        public string Delete(string areaId)
        {
            return Delete(areaId, null);
        }

        /// <summary>Xóa HẲN khu vực kèm ghi lưu vết trong cùng transaction.</summary>
        public string Delete(string areaId, Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            if (string.IsNullOrEmpty(areaId))
                return "Không có khu vực để xóa.";
            AreaRow row = Load(areaId);
            if (row == null)
                return RoomText.AreaGone;
            int rooms = CountRooms(areaId);
            if (rooms > 0)
                return ReferenceChecker.BlockedMessage("khu vực", row.Name, rooms);
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                // Kiểm lại trong transaction (không để bàn mới chen vào giữa lúc kiểm và lúc xóa).
                int again = DbHelper.Int(DbHelper.Scalar(conn, tx,
                    "SELECT COUNT(*) FROM DBAN WHERE DKHUVUCID = @A AND STATUS = @S",
                    "@A", areaId, "@S", ActiveStatus));
                if (again > 0)
                {
                    error = ReferenceChecker.BlockedMessage("khu vực", row.Name, again);
                    return;
                }
                DbHelper.Exec(conn, tx, "DELETE FROM DBANGGIATHEOKHUVUC WHERE DKHUVUCID = @A", "@A", areaId);
                DbHelper.Exec(conn, tx, "DELETE FROM DTKTHEOKHUVUC WHERE DKHUVUCID = @A", "@A", areaId);
                DbHelper.Exec(conn, tx, "DELETE FROM DMATHANGMACDINH WHERE DKHUVUCID = @A", "@A", areaId);
                if (DbHelper.Exec(conn, tx, "DELETE FROM DKHUVUC WHERE ID = @I", "@I", areaId) == 0)
                {
                    error = RoomText.AreaGone;
                    return;
                }
                ClearDefaultIfMatches(conn, tx, areaId);
                if (auditEntriesFactory != null)
                {
                    IEnumerable<ActivityLogEntry> entries = auditEntriesFactory(row.Name);
                    if (entries != null)
                        ActivityLogRepository.InsertBatch(conn, tx, entries);
                }
            });
            return error;
        }
    }
}
