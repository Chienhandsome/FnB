using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Đọc và ghi bảng SQUICKNOTE cho chức năng Ghi chú nhanh (docs/specs/ghi-chu-nhanh.md).
    /// Bảng SQUICKNOTE không có cột NAME; cột NOTEDATA là BLOB byte chứa RTF.
    /// Chỉ đọc/ghi bản ghi của đúng USERCREATEDID; xóa cứng theo ID.
    /// </summary>
    public sealed class QuickNoteRepository
    {
        private readonly string _databasePath;

        public QuickNoteRepository(string databasePath)
        {
            _databasePath = databasePath;
        }

        /// <summary>Đếm tổng số ghi chú của một người dùng.</summary>
        public int Count(string userId)
        {
            if (string.IsNullOrEmpty(userId))
                return 0;
            return DbHelper.Read(_databasePath, conn =>
                DbHelper.Int(DbHelper.Scalar(conn, null,
                    "SELECT COUNT(*) FROM SQUICKNOTE WHERE USERCREATEDID = @U",
                    "@U", userId)));
        }

        /// <summary>Đọc ghi chú thứ <paramref name="zeroBasedIndex"/> của người dùng theo TIMECREATED tăng dần.</summary>
        public QuickNoteRecord LoadByIndex(string userId, int zeroBasedIndex)
        {
            if (string.IsNullOrEmpty(userId) || zeroBasedIndex < 0)
                return null;
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable ids = DbHelper.Table(conn, null,
                    "SELECT ID FROM SQUICKNOTE WHERE USERCREATEDID = @U ORDER BY TIMECREATED, ID",
                    "@U", userId);
                if (zeroBasedIndex >= ids.Rows.Count)
                    return null;
                string id = DbHelper.Str(ids.Rows[zeroBasedIndex][0]);
                return ReadById(conn, id);
            });
        }

        /// <summary>Đọc một ghi chú theo ID.</summary>
        public QuickNoteRecord LoadById(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            return DbHelper.Read(_databasePath, conn => ReadById(conn, id));
        }

        /// <summary>Đọc toàn bộ ghi chú của người dùng theo TIMECREATED tăng dần.</summary>
        public List<QuickNoteRecord> LoadAll(string userId)
        {
            var list = new List<QuickNoteRecord>();
            if (string.IsNullOrEmpty(userId))
                return list;
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT ID, NOTEDATA, TIMECREATED, TIMEMODIFIED, USERCREATEDID, USERMODIFIEDID " +
                    "FROM SQUICKNOTE WHERE USERCREATEDID = @U ORDER BY TIMECREATED, ID",
                    "@U", userId);
                foreach (DataRow row in dt.Rows)
                    list.Add(MapRow(row));
                return list;
            });
        }

        /// <summary>Tạo mới một ghi chú (STATUS = 30, TIMECREATED tăng nghiêm ngặt nếu tạo nhiều trong cùng giây).</summary>
        public QuickNoteRecord Create(string userId, byte[] noteData)
        {
            return Create(userId, noteData, null);
        }

        /// <summary>Tạo mới một ghi chú nhanh kèm ghi lưu vết trong cùng transaction.</summary>
        public QuickNoteRecord Create(
            string userId,
            byte[] noteData,
            Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            if (string.IsNullOrEmpty(userId))
                throw new ArgumentException("Thiếu mã người dùng.", "userId");
            string id = DbHelper.NewId();
            byte[] payload = noteData ?? new byte[0];
            DateTime createdAt = DbHelper.Now();
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                object maxObj = DbHelper.Scalar(conn, tx,
                    "SELECT MAX(TIMECREATED) FROM SQUICKNOTE WHERE USERCREATEDID = @U",
                    "@U", userId);
                if (maxObj != null && !(maxObj is DBNull))
                {
                    DateTime maxCreated = Convert.ToDateTime(maxObj);
                    if (createdAt <= maxCreated)
                        createdAt = maxCreated.AddSeconds(1);
                }
                DbHelper.Exec(conn, tx,
                    "INSERT INTO SQUICKNOTE (ID, STATUS, USERCREATEDID, TIMECREATED, NOTEDATA) " +
                    "VALUES (@I, 30, @U, @T, @D)",
                    "@I", id, "@U", userId, "@T", createdAt, "@D", payload);
                if (auditEntriesFactory != null)
                {
                    IEnumerable<ActivityLogEntry> entries = auditEntriesFactory(id);
                    if (entries != null)
                        ActivityLogRepository.InsertBatch(conn, tx, entries);
                }
            });
            return new QuickNoteRecord
            {
                Id = id,
                NoteData = payload,
                TimeCreated = createdAt,
                TimeModified = null,
                UserCreatedId = userId,
                UserModifiedId = null
            };
        }

        /// <summary>Cập nhật nội dung RTF, USERMODIFIEDID và TIMEMODIFIED của ghi chú.</summary>
        public bool Update(string id, byte[] noteData, string userId)
        {
            return Update(id, noteData, userId, null);
        }

        /// <summary>Cập nhật ghi chú nhanh kèm ghi lưu vết trong cùng transaction.</summary>
        public bool Update(string id, byte[] noteData, string userId, IEnumerable<ActivityLogEntry> auditEntries)
        {
            if (string.IsNullOrEmpty(id))
                return false;
            byte[] payload = noteData ?? new byte[0];
            int affected = 0;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                affected = DbHelper.Exec(conn, tx,
                    "UPDATE SQUICKNOTE SET NOTEDATA = @D, USERMODIFIEDID = @U, TIMEMODIFIED = @T WHERE ID = @I",
                    "@D", payload, "@U", userId ?? "", "@T", DbHelper.Now(), "@I", id);
                if (affected == 1 && auditEntries != null)
                    ActivityLogRepository.InsertBatch(conn, tx, auditEntries);
            });
            return affected == 1;
        }

        /// <summary>Xóa hẳn một ghi chú theo ID (không đặt STATUS).</summary>
        public bool Delete(string id)
        {
            return Delete(id, null);
        }

        /// <summary>Xóa hẳn một ghi chú nhanh kèm ghi lưu vết trong cùng transaction.</summary>
        public bool Delete(string id, IEnumerable<ActivityLogEntry> auditEntries)
        {
            if (string.IsNullOrEmpty(id))
                return false;
            int affected = 0;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                affected = DbHelper.Exec(conn, tx,
                    "DELETE FROM SQUICKNOTE WHERE ID = @I",
                    "@I", id);
                if (affected == 1 && auditEntries != null)
                    ActivityLogRepository.InsertBatch(conn, tx, auditEntries);
            });
            return affected == 1;
        }

        private static QuickNoteRecord ReadById(FbConnection conn, string id)
        {
            DataTable dt = DbHelper.Table(conn, null,
                "SELECT ID, NOTEDATA, TIMECREATED, TIMEMODIFIED, USERCREATEDID, USERMODIFIEDID " +
                "FROM SQUICKNOTE WHERE ID = @I",
                "@I", id);
            if (dt.Rows.Count == 0)
                return null;
            return MapRow(dt.Rows[0]);
        }

        private static QuickNoteRecord MapRow(DataRow row)
        {
            return new QuickNoteRecord
            {
                Id = DbHelper.Str(row["ID"]),
                NoteData = ToBytes(row["NOTEDATA"]),
                TimeCreated = ToDateTime(row["TIMECREATED"]),
                TimeModified = ToDateTime(row["TIMEMODIFIED"]),
                UserCreatedId = DbHelper.Str(row["USERCREATEDID"]),
                UserModifiedId = DbHelper.Str(row["USERMODIFIEDID"])
            };
        }

        private static DateTime? ToDateTime(object raw)
        {
            if (raw == null || raw is DBNull)
                return null;
            return Convert.ToDateTime(raw);
        }

        private static byte[] ToBytes(object raw)
        {
            if (raw == null || raw is DBNull)
                return null;
            var bytes = raw as byte[];
            if (bytes != null)
                return bytes;
            string text = Convert.ToString(raw);
            return string.IsNullOrEmpty(text) ? null : new UTF8Encoding(false).GetBytes(text);
        }
    }
}
