using System;
using System.Data;
using System.IO;
using System.Net.Sockets;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Tiện ích SQL viết tay dùng chung cho các repository ghi dữ liệu (không ORM).
    /// Tham số truyền dạng cặp: "@Ten", giaTri, "@Ten2", giaTri2, ... (null → NULL).
    /// SQL luôn tham số hóa; chỉ nằm trong lớp Data.
    /// </summary>
    public static class DbHelper
    {
        /// <summary>Lệnh ghi chờ máy khác nhả khóa tối đa chừng này giây rồi báo lỗi (may-chu-may-con/nghiep-vu.md §1).</summary>
        public const int LockWaitSeconds = 10;

        /// <summary>
        /// Mở giao dịch ghi: mỗi câu lệnh thấy dữ liệu đã lưu mới nhất, không chờ dòng người khác đang ghi dở khi đọc,
        /// và không chờ khóa vô hạn khi ghi.
        /// </summary>
        public static FbTransaction BeginWrite(FbConnection conn)
        {
            return conn.BeginTransaction(new FbTransactionOptions
            {
                TransactionBehavior = FbTransactionBehavior.ReadCommitted | FbTransactionBehavior.RecVersion
                    | FbTransactionBehavior.Wait | FbTransactionBehavior.Write,
                WaitTimeout = LockWaitSeconds
            });
        }

        /// <summary>Câu lệnh bị từ chối do máy khác đang giữ hoặc vừa sửa dòng đó (không phải lỗi mạng hay lỗi dữ liệu).</summary>
        public static bool IsLockConflict(Exception ex)
        {
            for (Exception e = ex; e != null; e = e.InnerException)
            {
                var fb = e as FbException;
                if (fb == null)
                    continue;
                switch (fb.ErrorCode)
                {
                    case 335544336: // isc_deadlock
                    case 335544345: // isc_lock_conflict
                    case 335544451: // isc_update_conflict
                    case 335544510: // isc_lock_timeout
                        return true;
                }
            }
            return false;
        }

        /// <summary>Đứt đường tới máy chủ: mạng, dịch vụ dừng, hoặc app tự cắt.</summary>
        public static bool IsConnectionLost(Exception ex)
        {
            for (Exception e = ex; e != null; e = e.InnerException)
            {
                if (e is IOException || e is SocketException || e is ObjectDisposedException)
                    return true;
                var fb = e as FbException;
                if (fb == null)
                {
                    if (!(e is DataAccessException) && BrokeProtocol(e))
                        return true;
                    continue;
                }
                switch (fb.ErrorCode)
                {
                    case 335544648: // isc_conn_lost
                    case 335544721: // isc_network_error
                    case 335544726: // isc_net_read_err
                    case 335544727: // isc_net_write_err
                    case 335544741: // isc_lost_db_connection
                    case 335544856: // isc_att_shutdown
                        return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Máy chủ đóng kết nối giữa chừng thì thư viện 2.5.2 nhận trả lời rỗng rồi ném lỗi bất kỳ (thường là tham chiếu rỗng)
        /// từ phần nói chuyện với máy chủ.
        /// </summary>
        private static bool BrokeProtocol(Exception ex)
        {
            string trace = ex.StackTrace;
            return trace != null && trace.IndexOf("FirebirdSql.Data.Client.Managed.", StringComparison.Ordinal) >= 0
                && ex.GetType().Name != "IscException";
        }

        /// <summary>Lỗi của thư viện Firebird, kể cả khi nó để lọt lỗi mạng chưa bọc.</summary>
        internal static bool IsDataError(Exception ex)
        {
            return !(ex is DataAccessException) && (ex is FbException || IsConnectionLost(ex));
        }

        /// <summary>ID mới (GUID chuỗi chữ thường, đúng dạng ID trong DATA.FDB).</summary>
        public static string NewId()
        {
            return Guid.NewGuid().ToString();
        }

        /// <summary>Giờ ghi vào cột TIMECREATED/TIMEMODIFIED (giờ máy chủ, bỏ phần nghìn giây).</summary>
        public static DateTime Now()
        {
            DateTime n = ServerClock.Now;
            return new DateTime(n.Year, n.Month, n.Day, n.Hour, n.Minute, n.Second);
        }

        public static FbCommand Command(FbConnection conn, FbTransaction tx, string sql, params object[] args)
        {
            FbCommand cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = sql;
            if (args != null)
            {
                if (args.Length % 2 != 0)
                    throw new ArgumentException("Tham số SQL phải là cặp tên - giá trị.", "args");
                for (int i = 0; i < args.Length; i += 2)
                    cmd.Parameters.AddWithValue((string)args[i], args[i + 1] ?? DBNull.Value);
            }
            return cmd;
        }

        public static int Exec(FbConnection conn, FbTransaction tx, string sql, params object[] args)
        {
            try
            {
                using (FbCommand cmd = Command(conn, tx, sql, args))
                    return cmd.ExecuteNonQuery();
            }
            catch (Exception ex) when (IsDataError(ex))
            {
                throw DataAccessException.From(ex);
            }
        }

        public static object Scalar(FbConnection conn, FbTransaction tx, string sql, params object[] args)
        {
            try
            {
                using (FbCommand cmd = Command(conn, tx, sql, args))
                {
                    object v = cmd.ExecuteScalar();
                    return v is DBNull ? null : v;
                }
            }
            catch (Exception ex) when (IsDataError(ex))
            {
                throw DataAccessException.From(ex);
            }
        }

        public static DataTable Table(FbConnection conn, FbTransaction tx, string sql, params object[] args)
        {
            try
            {
                var dt = new DataTable();
                using (FbCommand cmd = Command(conn, tx, sql, args))
                using (var da = new FbDataAdapter(cmd))
                    da.Fill(dt);
                return dt;
            }
            catch (Exception ex) when (IsDataError(ex))
            {
                throw DataAccessException.From(ex);
            }
        }

        /// <summary>
        /// Lưu giao dịch. Commit của thư viện 2.5.2 KHÔNG báo lỗi khi đứt mạng đúng lúc đó, nên qua mạng phải hỏi lại máy chủ một
        /// câu trên cùng kết nối: trả lời được thì chắc chắn đã lưu. Mọi chỗ ghi phải dùng hàm này thay cho tx.Commit().
        /// </summary>
        internal static void Commit(FbConnection conn, FbTransaction tx)
        {
            tx.Commit();
            if (new FbConnectionStringBuilder(conn.ConnectionString).ServerType == FbServerType.Embedded)
                return;
            if (Int(Scalar(conn, null, "SELECT 1 FROM RDB$DATABASE")) != 1)
                throw new IOException("Mất kết nối tới máy chủ dữ liệu lúc lưu.");
        }

        /// <summary>Mở kết nối, chạy <paramref name="work"/> trong một transaction; lỗi thì hoàn tác.</summary>
        public static void InTransaction(string databasePath, Action<FbConnection, FbTransaction> work)
        {
            FbConnection conn = KazukoConnection.Open(databasePath);
            FbTransaction tx = null;
            bool committing = false;
            try
            {
                tx = BeginWrite(conn);
                work(conn, tx);
                committing = true;
                Commit(conn, tx);
            }
            catch (Exception ex)
            {
                if (tx != null && IsConnectionLost(ex))
                {
                    SaveUnknownException unknown = UnknownSaves.Lost(databasePath, tx, committing, ex);
                    if (unknown != null)
                        throw unknown;
                }
                else if (tx != null)
                    Quietly(tx.Rollback);
                if (IsDataError(ex))
                    throw DataAccessException.From(ex);
                throw;
            }
            finally
            {
                if (tx != null)
                    Quietly(tx.Dispose);
                Quietly(conn.Dispose);
            }
        }

        /// <summary>Dọn dẹp trên kết nối có thể đã đứt: lỗi ở đây không được che lỗi thật.</summary>
        internal static void Quietly(Action work)
        {
            try
            {
                work();
            }
            catch (Exception ex) when (ex is FbException || ex is InvalidOperationException || IsConnectionLost(ex))
            {
            }
        }

        /// <summary>Mở kết nối chỉ đọc một lần cho một nhóm truy vấn; trong <see cref="ReadScope"/> thì dùng kết nối chung.</summary>
        public static T Read<T>(string databasePath, Func<FbConnection, T> work)
        {
            try
            {
                ReadScope scope = ReadScope.For(databasePath);
                if (scope != null)
                    return scope.Run(work);
                using (FbConnection conn = KazukoConnection.Open(databasePath))
                    return work(conn);
            }
            catch (Exception ex) when (IsDataError(ex))
            {
                throw DataAccessException.From(ex);
            }
        }

        /// <summary>Chạy <paramref name="work"/>, đổi FbException thành DataAccessException (cho code dùng FbCommand trực tiếp).</summary>
        public static T Guard<T>(Func<T> work)
        {
            try
            {
                return work();
            }
            catch (Exception ex) when (IsDataError(ex))
            {
                throw DataAccessException.From(ex);
            }
        }

        public static string Str(object v)
        {
            return v == null || v is DBNull ? null : Convert.ToString(v);
        }

        public static int Int(object v)
        {
            return v == null || v is DBNull ? 0 : Convert.ToInt32(v);
        }

        public static decimal Dec(object v)
        {
            return v == null || v is DBNull ? 0m : Convert.ToDecimal(v);
        }
    }
}
