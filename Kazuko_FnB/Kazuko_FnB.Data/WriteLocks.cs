using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Threading;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Khóa dòng khi nhiều máy cùng ghi (docs/specs/may-chu-may-con/nghiep-vu.md §1). Thứ tự cố định để không kẹt nhau:
    /// bàn (theo ID) rồi tới khóa chứng từ. Khóa nhả khi giao dịch kết thúc.
    /// </summary>
    public static class WriteLocks
    {
        /// <summary>Dòng SCONFIG có sẵn dùng làm khóa chứng từ; chỉ khóa, không đổi giá trị.</summary>
        private const string DocumentLockRow = "HeThongChayNhieuMayTram";

        /// <summary>Mã của dòng khóa, nhớ lại để lần sau tìm theo khóa chính. Đổi CSDL thì tìm không thấy và tra lại theo tên.</summary>
        private static volatile string _documentLockId;

        /// <summary>
        /// Cấp số, trừ kho, thanh toán đi lần lượt qua khóa này. Gọi TRƯỚC khi đọc tồn, số phiếu, số dư.
        /// Gọi lại trong cùng giao dịch không sao.
        /// </summary>
        public static void TakeDocumentsIn(FbConnection conn, FbTransaction tx)
        {
            string known = _documentLockId;
            if (known != null
                && LockRows(conn, tx, "SELECT ID FROM SCONFIG WHERE ID = @I AND NAME = @N WITH LOCK", "@I", known, "@N", DocumentLockRow).Rows.Count > 0)
                return;
            DataTable rows = LockRows(conn, tx, "SELECT ID FROM SCONFIG WHERE NAME = @N WITH LOCK", "@N", DocumentLockRow);
            if (rows.Rows.Count > 0)
            {
                // Có hơn một dòng cùng tên thì phải khóa hết, không dùng đường tắt.
                _documentLockId = rows.Rows.Count == 1 ? DbHelper.Str(rows.Rows[0]["ID"]) : null;
                return;
            }
            if (LockRows(conn, tx, "SELECT ID FROM SCONFIG WHERE ID = (SELECT MIN(C.ID) FROM SCONFIG C) WITH LOCK").Rows.Count == 0)
                throw new InvalidOperationException("Bảng cấu hình đang trống nên không khóa được chứng từ. Hãy kiểm tra lại dữ liệu.");
        }

        /// <summary>Khóa các dòng bàn theo thứ tự ID. Bỏ qua ID rỗng hoặc trùng.</summary>
        public static void TakeTablesIn(FbConnection conn, FbTransaction tx, IEnumerable<string> tableIds)
        {
            var ids = new SortedSet<string>(StringComparer.Ordinal);
            if (tableIds != null)
                foreach (string id in tableIds)
                    if (!string.IsNullOrEmpty(id))
                        ids.Add(id);
            foreach (string id in ids)
                LockRows(conn, tx, "SELECT ID FROM DBAN WHERE ID = @I WITH LOCK", "@I", id);
        }

        /// <summary>
        /// Chỉ câu khóa bị từ chối, chưa ghi gì, nên thử lại ngay trong giao dịch này. Nhiều máy tranh một dòng thì có thể
        /// bị từ chối liên tiếp dù không ai giữ lâu, nên thử tới hết hạn chờ khóa.
        /// </summary>
        private static DataTable LockRows(FbConnection conn, FbTransaction tx, string sql, params object[] args)
        {
            Stopwatch waited = Stopwatch.StartNew();
            while (true)
            {
                try
                {
                    return DbHelper.Table(conn, tx, sql, args);
                }
                catch (DataAccessException ex)
                {
                    if (!DbHelper.IsLockConflict(ex) || waited.Elapsed.TotalSeconds >= DbHelper.LockWaitSeconds)
                        throw;
                    Thread.Sleep(5);
                }
            }
        }
    }
}
