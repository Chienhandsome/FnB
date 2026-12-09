using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Đọc/ghi bảng TR_KDS_MON trong file phụ &lt;CSDL&gt;_TRAM.FDB (docs/specs/kds/nghiep-vu.md §2–§6).
    /// Mọi câu SQL tham số hóa; không đặt @param trong COALESCE/CASE; mọi lần ghi tăng PHIENBAN qua GEN_TR_KDS_MON.
    /// Các thao tác đọc/hủy/đổi nhãn/dọn dẹp KHÔNG tạo file mới khi file phụ chưa tồn tại.
    /// </summary>
    public sealed partial class KdsRepository
    {
        private const string SelectColumns =
            "ID, TRAMID, NGUON, TDONHANGID, MADONHANG, NHANCHO, DMATHANGID, TENHANG, DONVI, " +
            "SOLUONG, GHICHU, TRANGTHAI, SLHUY, HUYCHUAXN, GIOGUI, GIODOI, NGUOIGUI, THIETBI, PHIENBAN";

        private readonly string _mainDatabasePath;
        private readonly string _storePath;

        public KdsRepository(string mainDatabasePath)
        {
            if (string.IsNullOrWhiteSpace(mainDatabasePath))
                throw new ArgumentException("Thiếu đường dẫn CSDL chính.", "mainDatabasePath");
            _mainDatabasePath = mainDatabasePath;
            _storePath = KitchenStationStore.PathFor(mainDatabasePath);
        }

        public string StorePath
        {
            get { return _storePath; }
        }

        // ------------------------------------------------------------------ Đọc dữ liệu

        /// <summary>Mốc thay đổi hiện tại của TR_KDS_MON (0 nếu file chưa có hoặc chưa có ghi nào).</summary>
        public long GetCurrentVersion()
        {
            if (!KitchenStationStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return 0L;
            return DbHelper.Read(_storePath, conn => GetCurrentVersionIn(conn, null));
        }

        /// <summary>Đọc một dòng KDS theo ID; null nếu không có.</summary>
        public KdsItem LoadById(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || !KitchenStationStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return null;
            return DbHelper.Read(_storePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT " + SelectColumns + " FROM TR_KDS_MON WHERE ID = @I",
                    "@I", id.Trim());
                return dt.Rows.Count == 0 ? null : ItemFrom(dt.Rows[0]);
            });
        }

        /// <summary>
        /// Đọc các dòng của một trạm có PHIENBAN lớn hơn <paramref name="afterVersion"/> (0 = đọc toàn bộ dòng của trạm),
        /// sắp theo giờ gửi cũ trước. Xuất <paramref name="currentVersion"/> để vòng hỏi sau biết mốc mới.
        /// </summary>
        public List<KdsItem> LoadByStation(string stationId, long afterVersion, out long currentVersion)
        {
            currentVersion = 0L;
            if (string.IsNullOrWhiteSpace(stationId) || !KitchenStationStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return new List<KdsItem>();

            long latest = 0L;
            List<KdsItem> items = DbHelper.Read(_storePath, conn =>
            {
                latest = GetCurrentVersionIn(conn, null);
                if (afterVersion > 0L && latest <= afterVersion)
                    return new List<KdsItem>();

                DataTable dt = afterVersion > 0L
                    ? DbHelper.Table(conn, null,
                        "SELECT " + SelectColumns + " FROM TR_KDS_MON " +
                        "WHERE TRAMID = @T AND PHIENBAN > @V ORDER BY GIOGUI, ID",
                        "@T", stationId.Trim(), "@V", afterVersion)
                    : DbHelper.Table(conn, null,
                        "SELECT " + SelectColumns + " FROM TR_KDS_MON " +
                        "WHERE TRAMID = @T ORDER BY GIOGUI, ID",
                        "@T", stationId.Trim());
                return ItemsFrom(dt);
            });
            currentVersion = latest;
            return items;
        }

        /// <summary>
        /// Đọc các món cần hiển thị trên màn hình của một trạm (Đang chờ / Chuẩn bị / Đang chế biến,
        /// món hủy chưa xác nhận, và món Đã xong từ <paramref name="doneSince"/> trở lại đây).
        /// </summary>
        public List<KdsItem> LoadActiveAndRecentDoneByStation(string stationId, DateTime doneSince, out long currentVersion)
        {
            currentVersion = 0L;
            if (string.IsNullOrWhiteSpace(stationId) || !KitchenStationStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return new List<KdsItem>();

            long latest = 0L;
            List<KdsItem> items = DbHelper.Read(_storePath, conn =>
            {
                latest = GetCurrentVersionIn(conn, null);
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT " + SelectColumns + " FROM TR_KDS_MON " +
                    "WHERE TRAMID = @T AND (TRANGTHAI IN (0, 1, 2) OR HUYCHUAXN <> 0 OR (TRANGTHAI = 3 AND GIODOI >= @D)) " +
                    "ORDER BY GIOGUI, ID",
                    "@T", stationId.Trim(), "@D", doneSince);
                return ItemsFrom(dt);
            });
            currentVersion = latest;
            return items;
        }

        /// <summary>Đọc toàn bộ dòng KDS của một bill/đơn (mới nhất trước).</summary>
        public List<KdsItem> LoadByOrder(string orderId, KdsSource? source = null)
        {
            if (string.IsNullOrWhiteSpace(orderId) || !KitchenStationStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return new List<KdsItem>();
            return DbHelper.Read(_storePath, conn => LoadByOrderIn(conn, null, orderId.Trim(), null, source));
        }

        // ------------------------------------------------------------------ Thêm & đổi trạng thái

        /// <summary>Thêm một lô món vào TR_KDS_MON trong MỘT giao dịch. Tự tạo file phụ nếu chưa có. Trả PHIENBAN mới.</summary>
        public long InsertBatch(IList<KdsItem> items)
        {
            if (items == null || items.Count == 0)
                return 0L;

            KitchenStationStore.EnsureCreated(_mainDatabasePath);

            long version = 0L;
            DbHelper.InTransaction(_storePath, (conn, tx) =>
            {
                version = NextVersionIn(conn, tx);
                for (int i = 0; i < items.Count; i++)
                {
                    KdsItem it = items[i];
                    if (it == null || string.IsNullOrWhiteSpace(it.StationId))
                        continue;
                    InsertRowIn(conn, tx, it, version);
                }
            });
            return version;
        }

        /// <summary>
        /// Đổi trạng thái có điều kiện trạng thái cũ (UPDATE ... WHERE ID = @I AND TRANGTHAI = @O).
        /// Trả true nếu đổi thành công, false nếu thiết bị khác đã đổi trước đó (nghiep-vu.md §4).
        /// </summary>
        public bool TryUpdateStatus(string id, KdsItemStatus expectedOldStatus, KdsItemStatus newStatus, DateTime now, string device)
        {
            if (string.IsNullOrWhiteSpace(id) || !KitchenStationStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return false;

            bool ok = false;
            string safeDevice = Cut(device, 100);
            DbHelper.InTransaction(_storePath, (conn, tx) =>
            {
                long version = NextVersionIn(conn, tx);
                int updated = DbHelper.Exec(conn, tx,
                    "UPDATE TR_KDS_MON SET TRANGTHAI = @N, GIODOI = @T, THIETBI = @D, PHIENBAN = @V " +
                    "WHERE ID = @I AND TRANGTHAI = @O",
                    "@N", (int)newStatus,
                    "@T", now,
                    "@D", safeDevice,
                    "@V", version,
                    "@I", id.Trim(),
                    "@O", (int)expectedOldStatus);
                ok = updated == 1;
            });
            return ok;
        }

        /// <summary>
        /// Xác nhận bếp đã nhận hủy (tắt cờ HUYCHUAXN; nếu hủy hết số lượng thì chuyển trạng thái sang Hủy theo §5).
        /// </summary>
        public bool ConfirmCancel(string id, Func<KdsItem, KdsItemStatus> resolveStatusAfterConfirm, DateTime now, string device)
        {
            if (string.IsNullOrWhiteSpace(id) || resolveStatusAfterConfirm == null)
                return false;
            if (!KitchenStationStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return false;

            bool ok = false;
            string safeDevice = Cut(device, 100);
            DbHelper.InTransaction(_storePath, (conn, tx) =>
            {
                DataTable dt = DbHelper.Table(conn, tx,
                    "SELECT " + SelectColumns + " FROM TR_KDS_MON WHERE ID = @I AND HUYCHUAXN <> 0",
                    "@I", id.Trim());
                if (dt.Rows.Count == 0)
                    return;

                KdsItem current = ItemFrom(dt.Rows[0]);
                KdsItemStatus nextStatus = resolveStatusAfterConfirm(current);
                long version = NextVersionIn(conn, tx);
                int updated = DbHelper.Exec(conn, tx,
                    "UPDATE TR_KDS_MON SET TRANGTHAI = @S, HUYCHUAXN = 0, GIODOI = @T, THIETBI = @D, PHIENBAN = @V " +
                    "WHERE ID = @I AND HUYCHUAXN <> 0",
                    "@S", (int)nextStatus,
                    "@T", now,
                    "@D", safeDevice,
                    "@V", version,
                    "@I", current.Id);
                ok = updated == 1;
            });
            return ok;
        }

        // ------------------------------------------------------------------ Helpers

        private static List<KdsItem> LoadByOrderIn(FbConnection conn, FbTransaction tx, string orderId, string stationId, KdsSource? source)
        {
            bool hasStation = !string.IsNullOrWhiteSpace(stationId);
            DataTable dt;
            if (hasStation && source.HasValue)
            {
                dt = DbHelper.Table(conn, tx,
                    "SELECT " + SelectColumns + " FROM TR_KDS_MON " +
                    "WHERE TDONHANGID = @O AND TRAMID = @T AND NGUON = @S ORDER BY GIOGUI DESC, PHIENBAN DESC, ID DESC",
                    "@O", orderId, "@T", stationId.Trim(), "@S", (int)source.Value);
            }
            else if (hasStation)
            {
                dt = DbHelper.Table(conn, tx,
                    "SELECT " + SelectColumns + " FROM TR_KDS_MON " +
                    "WHERE TDONHANGID = @O AND TRAMID = @T ORDER BY GIOGUI DESC, PHIENBAN DESC, ID DESC",
                    "@O", orderId, "@T", stationId.Trim());
            }
            else if (source.HasValue)
            {
                dt = DbHelper.Table(conn, tx,
                    "SELECT " + SelectColumns + " FROM TR_KDS_MON " +
                    "WHERE TDONHANGID = @O AND NGUON = @S ORDER BY GIOGUI DESC, PHIENBAN DESC, ID DESC",
                    "@O", orderId, "@S", (int)source.Value);
            }
            else
            {
                dt = DbHelper.Table(conn, tx,
                    "SELECT " + SelectColumns + " FROM TR_KDS_MON " +
                    "WHERE TDONHANGID = @O ORDER BY GIOGUI DESC, PHIENBAN DESC, ID DESC",
                    "@O", orderId);
            }
            return ItemsFrom(dt);
        }

        private static void InsertRowIn(FbConnection conn, FbTransaction tx, KdsItem it, long version)
        {
            string id = string.IsNullOrWhiteSpace(it.Id) ? DbHelper.NewId() : Cut(it.Id.Trim(), 40);
            DateTime sentAt = it.SentAt == DateTime.MinValue ? DbHelper.Now() : it.SentAt;
            DateTime updatedAt = it.UpdatedAt == DateTime.MinValue ? sentAt : it.UpdatedAt;

            DbHelper.Exec(conn, tx,
                "INSERT INTO TR_KDS_MON (" + SelectColumns + ") " +
                "VALUES (@ID, @TR, @NG, @TD, @MD, @NC, @MH, @TH, @DV, @SL, @GC, @TT, @SH, @HX, @GG, @GD, @NV, @TB, @PB)",
                "@ID", id,
                "@TR", Cut(it.StationId.Trim(), 40),
                "@NG", (int)it.Source,
                "@TD", Cut(it.OrderId, 40),
                "@MD", Cut(it.OrderCode, 100),
                "@NC", Cut(it.LocationLabel, 300),
                "@MH", Cut(it.ProductId, 40),
                "@TH", Cut(it.ItemName, 300),
                "@DV", Cut(it.UnitName, 100),
                "@SL", it.Quantity,
                "@GC", Cut(it.Note, 1000),
                "@TT", (int)it.Status,
                "@SH", it.CancelledQuantity,
                "@HX", it.CancelUnconfirmed ? 1 : 0,
                "@GG", sentAt,
                "@GD", updatedAt,
                "@NV", Cut(it.SentBy, 100),
                "@TB", Cut(it.Device, 100),
                "@PB", version);

            it.Id = id;
            it.SentAt = sentAt;
            it.UpdatedAt = updatedAt;
            it.Version = version;
        }

        private static long NextVersionIn(FbConnection conn, FbTransaction tx)
        {
            return ReadLong(DbHelper.Scalar(conn, tx, "SELECT GEN_ID(GEN_TR_KDS_MON, 1) FROM RDB$DATABASE"));
        }

        private static long GetCurrentVersionIn(FbConnection conn, FbTransaction tx)
        {
            return ReadLong(DbHelper.Scalar(conn, tx, "SELECT GEN_ID(GEN_TR_KDS_MON, 0) FROM RDB$DATABASE"));
        }

        private static List<KdsItem> ItemsFrom(DataTable dt)
        {
            var list = new List<KdsItem>(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
                list.Add(ItemFrom(r));
            return list;
        }

        private static KdsItem ItemFrom(DataRow r)
        {
            return new KdsItem
            {
                Id = DbHelper.Str(r["ID"]) ?? "",
                StationId = DbHelper.Str(r["TRAMID"]) ?? "",
                Source = DbHelper.Int(r["NGUON"]) == (int)KdsSource.AppFood ? KdsSource.AppFood : KdsSource.Table,
                OrderId = DbHelper.Str(r["TDONHANGID"]) ?? "",
                OrderCode = DbHelper.Str(r["MADONHANG"]) ?? "",
                LocationLabel = DbHelper.Str(r["NHANCHO"]) ?? "",
                ProductId = DbHelper.Str(r["DMATHANGID"]) ?? "",
                ItemName = DbHelper.Str(r["TENHANG"]) ?? "",
                UnitName = DbHelper.Str(r["DONVI"]) ?? "",
                Quantity = DbHelper.Dec(r["SOLUONG"]),
                Note = DbHelper.Str(r["GHICHU"]) ?? "",
                Status = ParseStatus(DbHelper.Int(r["TRANGTHAI"])),
                CancelledQuantity = DbHelper.Dec(r["SLHUY"]),
                CancelUnconfirmed = DbHelper.Int(r["HUYCHUAXN"]) != 0,
                SentAt = ReadDateTime(r["GIOGUI"]),
                UpdatedAt = ReadDateTime(r["GIODOI"]),
                SentBy = DbHelper.Str(r["NGUOIGUI"]) ?? "",
                Device = DbHelper.Str(r["THIETBI"]) ?? "",
                Version = ReadLong(r["PHIENBAN"])
            };
        }

        private static KdsItemStatus ParseStatus(int raw)
        {
            switch (raw)
            {
                case (int)KdsItemStatus.Preparing: return KdsItemStatus.Preparing;
                case (int)KdsItemStatus.Cooking: return KdsItemStatus.Cooking;
                case (int)KdsItemStatus.Done: return KdsItemStatus.Done;
                case (int)KdsItemStatus.Cancelled: return KdsItemStatus.Cancelled;
                default: return KdsItemStatus.Waiting;
            }
        }

        private static long ReadLong(object v)
        {
            return v == null || v is DBNull ? 0L : Convert.ToInt64(v);
        }

        private static DateTime ReadDateTime(object v)
        {
            return v == null || v is DBNull ? DateTime.MinValue : Convert.ToDateTime(v);
        }

        private static string Cut(string s, int maxLen)
        {
            if (string.IsNullOrEmpty(s))
                return null;
            return s.Length <= maxLen ? s : s.Substring(0, maxLen);
        }
    }
}
