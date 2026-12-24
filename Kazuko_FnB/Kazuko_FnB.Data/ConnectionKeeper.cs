using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FirebirdSql.Data.FirebirdClient;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Giữ một kết nối rảnh tới mỗi CSDL mở qua dịch vụ. Không còn kết nối nào thì dịch vụ đóng tệp, lần mở sau phải
    /// nạp lại từ đầu: đo 24/12, mỗi lần mở và đọc mất 15,5 ms, có kết nối giữ sẵn còn 2,7 ms.
    /// </summary>
    internal static class ConnectionKeeper
    {
        private static readonly TimeSpan MaxAge = TimeSpan.FromMinutes(10);
        private static readonly object Sync = new object();
        private static readonly Dictionary<string, Kept> Items = new Dictionary<string, Kept>(StringComparer.OrdinalIgnoreCase);

        private sealed class Kept
        {
            public DateTime SinceUtc;
            public FbConnection Connection;
        }

        /// <summary>Gọi sau mỗi lần mở được. Kết nối giữ quá 10 phút thì thay, phòng khi dịch vụ đã chạy lại.</summary>
        public static void Touch(string connectionString)
        {
            var mine = new Kept { SinceUtc = DateTime.UtcNow };
            FbConnection old = null;
            lock (Sync)
            {
                Kept kept;
                if (Items.TryGetValue(connectionString, out kept))
                {
                    if (mine.SinceUtc - kept.SinceUtc < MaxAge)
                        return;
                    old = kept.Connection;
                }
                Items[connectionString] = mine;
            }
            Task.Run(delegate { Fill(connectionString, mine, old); });
        }

        private static void Fill(string connectionString, Kept mine, FbConnection old)
        {
            FbConnection conn = null;
            try
            {
                conn = new FbConnection(connectionString);
                conn.Open();
            }
            catch (Exception)
            {
                // Chỉ để chạy nhanh: không giữ được thì các lần mở sau vẫn chạy đúng.
                Close(conn);
                conn = null;
            }
            bool wanted;
            lock (Sync)
            {
                Kept now;
                wanted = conn != null && Items.TryGetValue(connectionString, out now) && ReferenceEquals(now, mine);
                if (wanted)
                    mine.Connection = conn;
            }
            if (!wanted)
                Close(conn);
            Close(old);
        }

        /// <summary>Bỏ hết: trước khi thay tệp CSDL, bật hoặc tắt máy chủ.</summary>
        public static void Release()
        {
            var all = new List<Kept>();
            lock (Sync)
            {
                all.AddRange(Items.Values);
                Items.Clear();
            }
            foreach (Kept k in all)
                Close(k.Connection);
        }

        private static void Close(FbConnection conn)
        {
            if (conn == null)
                return;
            try
            {
                conn.Dispose();
            }
            catch (Exception)
            {
                // Kết nối đã đứt: thư viện có thể ném lỗi khi đóng.
            }
        }
    }
}
