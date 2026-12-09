using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Kết quả quyết định gộp khi đơn hãng đã tồn tại trong _APPFOOD.FDB.</summary>
    public sealed class AppFoodMergeUpdate
    {
        public bool HasDbChanges { get; set; }
        public AppFoodStatus NewStatus { get; set; }
        public bool NewUnconfirmed { get; set; }
        public string PlatformStatus { get; set; }
        public string CancelReason { get; set; }
        public string CancelledBy { get; set; }
        public DateTime? PlatformCancelledAt { get; set; }
        public string RawData { get; set; }
        public string LogAction { get; set; }
        public string LogResult { get; set; }
        public string LogUser { get; set; }
        public bool LoadLinesOnReturn { get; set; }
    }

    public sealed class AppFoodUpsertResult
    {
        public bool Inserted { get; set; }
        public bool Updated { get; set; }
        public AppFoodOrder Order { get; set; }
    }

    /// <summary>Các truy vấn theo lô và upsert giao dịch đơn lẻ cho luồng polling AppFood (tránh N+1).</summary>
    public sealed partial class AppFoodRepository
    {
        /// <summary>Đọc toàn bộ đơn đang xử lý (Mới/Đã nhận/Đang chuẩn bị/Sẵn sàng) hoặc còn cờ chưa xác nhận kèm dòng món của một nền tảng trong tối đa 2 truy vấn.</summary>
        public List<AppFoodOrder> LoadActiveOrdersWithLines(AppFoodPlatform platform)
        {
            return DbHelper.Read(_path, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT " + OrderColumns + " FROM AF_DONHANG WHERE NENTANG = @P AND (TRANGTHAI IN (1, 2, 3, 4) OR CHUAXACNHAN = 1) ORDER BY GIONHAN ASC",
                    "@P", (int)platform);
                var list = new List<AppFoodOrder>(dt.Rows.Count);
                if (dt.Rows.Count == 0)
                    return list;

                var byId = new Dictionary<string, AppFoodOrder>(dt.Rows.Count, StringComparer.Ordinal);
                foreach (DataRow r in dt.Rows)
                {
                    AppFoodOrder o = OrderFrom(r);
                    list.Add(o);
                    byId[o.Id] = o;
                }

                DataTable lines = DbHelper.Table(conn, null,
                    "SELECT D.ID, D.AF_DONHANGID, D.TENMON, D.MAMON, D.SOLUONG, D.DONGIA, D.GHICHU, " +
                    "D.DMATHANGID, D.DDONVITINHID, D.TENDONVI, D.LOAIDOID " +
                    "FROM AF_DONCHITIET D JOIN AF_DONHANG H ON H.ID = D.AF_DONHANGID " +
                    "WHERE H.NENTANG = @P AND (H.TRANGTHAI IN (1, 2, 3, 4) OR H.CHUAXACNHAN = 1) ORDER BY D.AF_DONHANGID, D.STT",
                    "@P", (int)platform);
                foreach (DataRow r in lines.Rows)
                {
                    string orderId = DbHelper.Str(r["AF_DONHANGID"]);
                    AppFoodOrder o;
                    if (orderId != null && byId.TryGetValue(orderId, out o))
                    {
                        o.Lines.Add(LineFrom(r));
                    }
                }
                foreach (AppFoodOrder o in list)
                {
                    o.LineCount = o.Lines.Count;
                    int unmapped = 0;
                    foreach (AppFoodOrderLine l in o.Lines)
                    {
                        if (!l.IsMapped)
                            unmapped++;
                    }
                    o.UnmappedLineCount = unmapped;
                }
                return list;
            });
        }

        /// <summary>Đọc trước tập đơn hiện có theo danh sách mã đơn hãng (chia lô 50 để tránh giới hạn IN của Firebird).</summary>
        public Dictionary<string, AppFoodOrder> LoadOrdersByPlatformIds(AppFoodPlatform platform, IList<string> platformOrderIds)
        {
            var map = new Dictionary<string, AppFoodOrder>(StringComparer.Ordinal);
            if (platformOrderIds == null || platformOrderIds.Count == 0)
                return map;

            var distinct = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string raw in platformOrderIds)
            {
                string id = (raw ?? "").Trim();
                if (id.Length > 0 && seen.Add(id))
                    distinct.Add(id);
            }
            if (distinct.Count == 0)
                return map;

            DbHelper.Read(_path, conn =>
            {
                const int chunkSize = 50;
                for (int offset = 0; offset < distinct.Count; offset += chunkSize)
                {
                    int take = Math.Min(chunkSize, distinct.Count - offset);
                    var sb = new StringBuilder("SELECT ");
                    sb.Append(OrderColumns).Append(" FROM AF_DONHANG WHERE NENTANG = @P AND MADONHANG IN (");
                    var args = new List<object>(2 + take * 2) { "@P", (int)platform };
                    for (int i = 0; i < take; i++)
                    {
                        if (i > 0)
                            sb.Append(", ");
                        string param = "@M" + i;
                        sb.Append(param);
                        args.Add(param);
                        args.Add(distinct[offset + i]);
                    }
                    sb.Append(")");
                    DataTable dt = DbHelper.Table(conn, null, sb.ToString(), args.ToArray());
                    foreach (DataRow r in dt.Rows)
                    {
                        AppFoodOrder o = OrderFrom(r);
                        map[o.PlatformOrderId] = o;
                    }
                }
                return 0;
            });
            return map;
        }

        /// <summary>
        /// Upsert một đơn từ hãng theo (NENTANG, MADONHANG) trong MỘT giao dịch duy nhất (đơn + dòng + nhật ký).
        /// Nếu trùng khóa UNIQUE do hai máy cùng ghi thì tự động chuyển sang nhánh cập nhật.
        /// </summary>
        public AppFoodUpsertResult UpsertPlatformOrder(
            AppFoodOrder incoming,
            Func<AppFoodOrder, AppFoodMergeUpdate> decideUpdate,
            string logUser)
        {
            try
            {
                return UpsertOnce(incoming, decideUpdate, logUser);
            }
            catch (Exception ex)
            {
                if (!IsUniqueViolation(ex))
                    throw;
                return UpsertOnce(incoming, decideUpdate, logUser);
            }
        }

        private AppFoodUpsertResult UpsertOnce(
            AppFoodOrder incoming,
            Func<AppFoodOrder, AppFoodMergeUpdate> decideUpdate,
            string logUser)
        {
            AppFoodUpsertResult result = null;
            DbHelper.InTransaction(_path, (conn, tx) =>
            {
                DataTable dt = DbHelper.Table(conn, tx,
                    "SELECT " + OrderColumns + " FROM AF_DONHANG WHERE NENTANG = @P AND MADONHANG = @M",
                    "@P", (int)incoming.Platform, "@M", incoming.PlatformOrderId);

                if (dt.Rows.Count == 0)
                {
                    InsertOrderInTx(conn, tx, incoming);
                    WriteLog(conn, tx, incoming.Platform, incoming.PlatformOrderId, incoming.Id,
                        "Nhận đơn (" + AppFoodText.Source(incoming.Source) + ")",
                        AppFoodText.Status(incoming.Status), logUser);
                    result = new AppFoodUpsertResult { Inserted = true, Order = incoming };
                    return;
                }

                AppFoodOrder existing = OrderFrom(dt.Rows[0]);
                AppFoodMergeUpdate upd = decideUpdate == null ? null : decideUpdate(existing);
                bool changed = upd != null && upd.HasDbChanges;
                if (changed)
                {
                    DbHelper.Exec(conn, tx,
                        "UPDATE AF_DONHANG SET TRANGTHAI = @TT, CHUAXACNHAN = @CX, TRANGTHAIGOC = @TG, " +
                        "LYDOHUY = @LD, BENHUY = @BH, GIOHANGHUY = @GH, DULIEUGOC = @DL WHERE ID = @I",
                        "@TT", (int)upd.NewStatus,
                        "@CX", upd.NewUnconfirmed ? 1 : 0,
                        "@TG", Cut(upd.PlatformStatus, 100),
                        "@LD", Cut(upd.CancelReason, 500),
                        "@BH", Cut(upd.CancelledBy, 30),
                        "@GH", upd.PlatformCancelledAt.HasValue ? (object)upd.PlatformCancelledAt.Value : null,
                        "@DL", upd.RawData ?? existing.RawData,
                        "@I", existing.Id);

                    existing.Status = upd.NewStatus;
                    existing.Unconfirmed = upd.NewUnconfirmed;
                    existing.PlatformStatus = upd.PlatformStatus ?? "";
                    existing.CancelReason = upd.CancelReason ?? "";
                    existing.CancelledBy = upd.CancelledBy ?? "";
                    existing.PlatformCancelledAt = upd.PlatformCancelledAt;
                    if (upd.RawData != null)
                        existing.RawData = upd.RawData;
                }

                if (upd != null && !string.IsNullOrEmpty(upd.LogAction))
                {
                    WriteLog(conn, tx, existing.Platform, existing.PlatformOrderId, existing.Id,
                        upd.LogAction, upd.LogResult ?? "OK", upd.LogUser ?? logUser);
                }

                if (upd != null && upd.LoadLinesOnReturn)
                {
                    DataTable lineRows = DbHelper.Table(conn, tx,
                        "SELECT ID, TENMON, MAMON, SOLUONG, DONGIA, GHICHU, DMATHANGID, DDONVITINHID, TENDONVI, LOAIDOID " +
                        "FROM AF_DONCHITIET WHERE AF_DONHANGID = @I ORDER BY STT",
                        "@I", existing.Id);
                    foreach (DataRow lr in lineRows.Rows)
                        existing.Lines.Add(LineFrom(lr));
                }

                result = new AppFoodUpsertResult { Inserted = false, Updated = changed, Order = existing };
            });
            return result;
        }

        private static AppFoodOrderLine LineFrom(DataRow r)
        {
            return new AppFoodOrderLine
            {
                Id = DbHelper.Str(r["ID"]),
                PlatformItemName = DbHelper.Str(r["TENMON"]) ?? "",
                PlatformItemCode = DbHelper.Str(r["MAMON"]) ?? "",
                Quantity = DbHelper.Dec(r["SOLUONG"]),
                UnitPrice = DbHelper.Dec(r["DONGIA"]),
                Note = DbHelper.Str(r["GHICHU"]) ?? "",
                ProductId = DbHelper.Str(r["DMATHANGID"]) ?? "",
                UnitId = DbHelper.Str(r["DDONVITINHID"]) ?? "",
                UnitName = DbHelper.Str(r["TENDONVI"]) ?? "",
                DrinkTypeId = DbHelper.Str(r["LOAIDOID"]) ?? ""
            };
        }
    }
}
