using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Đứt mạng giữa lúc ghi: chưa biết đã lưu chưa, app sẽ tra lại khi có mạng.</summary>
    public sealed class SaveUnknownException : DataAccessException
    {
        public SaveUnknownException(Exception inner)
            : base("Mất kết nối tới máy chủ đúng lúc lưu. Khi có kết nối lại, phần mềm sẽ kiểm tra và báo đã lưu hay chưa.", inner)
        {
        }
    }

    /// <summary>
    /// Các lần ghi bị đứt mạng giữa chừng (may-chu-may-con/ket-noi.md §4). App không tự ghi lại; có mạng thì tra theo mã
    /// chứng từ rồi nói rõ đã ghi hay chưa.
    /// </summary>
    public static class UnknownSaves
    {
        private sealed class Watched
        {
            public string DatabasePath;
            public string Sql;
            public object[] Args;
            public string WhenSaved;
            public string WhenNotSaved;
        }

        private static readonly ConditionalWeakTable<FbTransaction, Watched> InProgress = new ConditionalWeakTable<FbTransaction, Watched>();
        private static readonly List<Watched> Waiting = new List<Watched>();
        private const int OldLinksGoneMs = 5000;
        private static DateTime? _brokenAt;

        /// <summary>Hóa đơn sắp thanh toán. Gọi trong giao dịch, trước khi ghi.</summary>
        public static void WatchPayment(FbTransaction tx, string billId, string billName)
        {
            Watch(tx, "SELECT COUNT(*) FROM TDONHANG WHERE ID = @I AND COALESCE(DATHANHTOAN, 0) <> 0", new object[] { "@I", billId },
                "Hóa đơn " + billName + " đã thanh toán. Nếu chưa in thì hãy in lại.",
                "Hóa đơn " + billName + " chưa thanh toán. Mời làm lại.");
        }

        /// <summary>
        /// Phiếu sắp ghi vào <paramref name="table"/>. <paramref name="modifiedAt"/>: giờ sửa sẽ ghi; null khi lập phiếu mới.
        /// </summary>
        public static void WatchDocument(FbTransaction tx, string table, string id, string number, DateTime? modifiedAt)
        {
            string sql = "SELECT COUNT(*) FROM " + table + " WHERE ID = @I";
            object[] args = { "@I", id };
            if (modifiedAt != null)
            {
                sql += " AND TIMEMODIFIED = @T";
                args = new object[] { "@I", id, "@T", modifiedAt.Value };
            }
            Watch(tx, sql, args,
                "Phiếu " + number + " đã lưu rồi. Hãy đóng hộp phiếu, đừng bấm Lưu lần nữa.",
                "Phiếu " + number + " chưa lưu. Mời bấm Lưu lại.");
        }

        private static void Watch(FbTransaction tx, string sql, object[] args, string whenSaved, string whenNotSaved)
        {
            InProgress.Remove(tx);
            InProgress.Add(tx, new Watched { Sql = sql, Args = args, WhenSaved = whenSaved, WhenNotSaved = whenNotSaved });
        }

        /// <summary>
        /// Giao dịch hỏng vì đứt mạng. Trả lỗi để ném khi có việc phải tra lại; null khi chắc chắn chưa ghi gì và không cần báo.
        /// </summary>
        internal static SaveUnknownException Lost(string databasePath, FbTransaction tx, bool committing, Exception ex)
        {
            MarkBroken();
            Watched w;
            if (!InProgress.TryGetValue(tx, out w))
            {
                if (!committing)
                    return null;
                w = new Watched
                {
                    WhenNotSaved = "Lần lưu lúc " + ServerClock.Now.ToString("HH:mm:ss") + " bị đứt mạng nên chưa rõ đã ghi hay chưa. "
                        + "Hãy xem lại dữ liệu trước khi lưu lần nữa."
                };
            }
            w.DatabasePath = databasePath;
            lock (Waiting)
                Waiting.Add(w);
            return new SaveUnknownException(ex);
        }

        /// <summary>Có lần ghi vừa bị đứt mà chưa gọi <see cref="Settle"/>.</summary>
        public static bool NeedSettling
        {
            get
            {
                lock (Waiting)
                    return _brokenAt != null;
            }
        }

        /// <summary>Ghi nhớ các kết nối mở trước lúc này đã hỏng.</summary>
        public static void MarkBroken()
        {
            lock (Waiting)
                _brokenAt = ServerClock.Now;
        }

        /// <summary>
        /// Có mạng lại: bảo máy chủ bỏ các kết nối cũ của máy này để nhả khóa, chờ chúng dứt hẳn rồi tra các lần lưu dở.
        /// Trả các câu để báo; null khi kết nối cũ chưa dứt, gọi lại sau.
        /// </summary>
        public static List<string> Settle(string databasePath)
        {
            DateTime? brokenAt;
            Watched[] all;
            lock (Waiting)
            {
                brokenAt = _brokenAt;
                all = Waiting.ToArray();
            }
            if (brokenAt != null && DataLocation.IsRemotePath(databasePath))
            {
                AttachmentRepository.DisconnectMineBefore(databasePath, brokenAt.Value);
                for (int i = 0; AttachmentRepository.CountMineBefore(databasePath, brokenAt.Value) > 0; i++)
                {
                    if (i >= OldLinksGoneMs / 200)
                        return null;
                    Thread.Sleep(200);
                }
            }
            var messages = new List<string>();
            foreach (Watched w in all)
            {
                bool saved = w.Sql != null
                    && DbHelper.Read(w.DatabasePath, conn => DbHelper.Int(DbHelper.Scalar(conn, null, w.Sql, w.Args)) > 0);
                string text = saved ? w.WhenSaved : w.WhenNotSaved;
                if (!messages.Contains(text))
                    messages.Add(text);
            }
            lock (Waiting)
            {
                foreach (Watched w in all)
                    Waiting.Remove(w);
                if (_brokenAt == brokenAt)
                    _brokenAt = null;
            }
            return messages;
        }
    }
}
