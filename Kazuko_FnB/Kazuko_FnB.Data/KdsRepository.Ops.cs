using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Phần hủy/giảm món, đổi nhãn khi chuyển/gộp bàn, chuyển món và dọn dẹp dữ liệu cũ của <see cref="KdsRepository"/>.
    /// </summary>
    public sealed partial class KdsRepository
    {
        /// <summary>
        /// Đọc toàn bộ dòng KDS của đơn (và trạm nếu chỉ định) trong MỘT giao dịch, giao cho <paramref name="planMutations"/>
        /// tính toán trừ hủy thuần theo §5, rồi áp mọi xóa/cập nhật trong cùng giao dịch đó (không N+1).
        /// </summary>
        public int ApplyCancel(
            string orderId,
            string stationId,
            KdsSource? source,
            Func<IList<KdsItem>, IList<KdsCancelMutation>> planMutations,
            DateTime now,
            string device)
        {
            if (string.IsNullOrWhiteSpace(orderId) || planMutations == null)
                return 0;
            if (!KitchenStationStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return 0;

            int affected = 0;
            string safeDevice = Cut(device, 100);
            DbHelper.InTransaction(_storePath, (conn, tx) =>
            {
                List<KdsItem> existing = LoadByOrderIn(conn, tx, orderId.Trim(), stationId, source);
                if (existing.Count == 0)
                    return;

                IList<KdsCancelMutation> mutations = planMutations(existing);
                if (mutations == null || mutations.Count == 0)
                    return;

                long version = NextVersionIn(conn, tx);
                for (int i = 0; i < mutations.Count; i++)
                {
                    KdsCancelMutation m = mutations[i];
                    if (m == null || string.IsNullOrWhiteSpace(m.ItemId))
                        continue;

                    if (m.Kind == KdsCancelMutationKind.Delete)
                    {
                        affected += DbHelper.Exec(conn, tx,
                            "DELETE FROM TR_KDS_MON WHERE ID = @I",
                            "@I", m.ItemId);
                    }
                    else if (m.Kind == KdsCancelMutationKind.ReduceQuantity)
                    {
                        affected += DbHelper.Exec(conn, tx,
                            "UPDATE TR_KDS_MON SET SOLUONG = @Q, GIODOI = @T, THIETBI = @D, PHIENBAN = @V WHERE ID = @I",
                            "@Q", m.NewQuantity,
                            "@T", now,
                            "@D", safeDevice,
                            "@V", version,
                            "@I", m.ItemId);
                    }
                    else if (m.Kind == KdsCancelMutationKind.MarkCancelPending)
                    {
                        affected += DbHelper.Exec(conn, tx,
                            "UPDATE TR_KDS_MON SET SLHUY = @C, HUYCHUAXN = 1, GIODOI = @T, THIETBI = @D, PHIENBAN = @V WHERE ID = @I",
                            "@C", m.NewCancelledQuantity,
                            "@T", now,
                            "@D", safeDevice,
                            "@V", version,
                            "@I", m.ItemId);
                    }
                }
            });
            return affected;
        }

        /// <summary>
        /// Đổi nhãn chỗ (và TDONHANGID/MADONHANG khi gộp bàn) cho các món bàn chưa Xong theo TDONHANGID (nghiep-vu.md §5).
        /// </summary>
        public int UpdateOrderLocation(string oldOrderId, string newOrderId, string newOrderCode, string newLocationLabel, DateTime now)
        {
            if (string.IsNullOrWhiteSpace(oldOrderId) || !KitchenStationStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return 0;

            string targetOrderId = string.IsNullOrWhiteSpace(newOrderId) ? oldOrderId.Trim() : newOrderId.Trim();
            string safeCode = Cut(newOrderCode, 100);
            string safeLabel = Cut(newLocationLabel, 300);

            int updated = 0;
            DbHelper.InTransaction(_storePath, (conn, tx) =>
            {
                int count = DbHelper.Int(DbHelper.Scalar(conn, tx,
                    "SELECT COUNT(*) FROM TR_KDS_MON WHERE TDONHANGID = @O AND NGUON = 0 AND TRANGTHAI IN (0, 1, 2)",
                    "@O", oldOrderId.Trim()));
                if (count == 0)
                    return;

                long version = NextVersionIn(conn, tx);
                if (safeCode != null)
                {
                    updated = DbHelper.Exec(conn, tx,
                        "UPDATE TR_KDS_MON SET TDONHANGID = @N, MADONHANG = @C, NHANCHO = @L, GIODOI = @T, PHIENBAN = @V " +
                        "WHERE TDONHANGID = @O AND NGUON = 0 AND TRANGTHAI IN (0, 1, 2)",
                        "@N", Cut(targetOrderId, 40),
                        "@C", safeCode,
                        "@L", safeLabel,
                        "@T", now,
                        "@V", version,
                        "@O", oldOrderId.Trim());
                }
                else
                {
                    updated = DbHelper.Exec(conn, tx,
                        "UPDATE TR_KDS_MON SET TDONHANGID = @N, NHANCHO = @L, GIODOI = @T, PHIENBAN = @V " +
                        "WHERE TDONHANGID = @O AND NGUON = 0 AND TRANGTHAI IN (0, 1, 2)",
                        "@N", Cut(targetOrderId, 40),
                        "@L", safeLabel,
                        "@T", now,
                        "@V", version,
                        "@O", oldOrderId.Trim());
                }
            });
            return updated;
        }

        /// <summary>
        /// Chuyển hoặc tách các dòng KDS chưa Xong từ bill nguồn sang bill đích trong MỘT giao dịch (chuyển mặt hàng).
        /// </summary>
        public int ApplyItemTransfers(
            string sourceOrderId,
            string targetOrderId,
            string targetOrderCode,
            string targetLocationLabel,
            Func<IList<KdsItem>, IList<KdsItemTransferAction>> planTransfers,
            DateTime now)
        {
            if (string.IsNullOrWhiteSpace(sourceOrderId) || string.IsNullOrWhiteSpace(targetOrderId) || planTransfers == null)
                return 0;
            if (!KitchenStationStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return 0;

            string safeTargetId = Cut(targetOrderId.Trim(), 40);
            string safeTargetCode = Cut(targetOrderCode, 100);
            string safeTargetLabel = Cut(targetLocationLabel, 300);

            int affected = 0;
            DbHelper.InTransaction(_storePath, (conn, tx) =>
            {
                DataTable dt = DbHelper.Table(conn, tx,
                    "SELECT " + SelectColumns + " FROM TR_KDS_MON " +
                    "WHERE TDONHANGID = @O AND NGUON = 0 AND TRANGTHAI IN (0, 1, 2) " +
                    "ORDER BY GIOGUI DESC, PHIENBAN DESC, ID DESC",
                    "@O", sourceOrderId.Trim());
                List<KdsItem> existing = ItemsFrom(dt);
                if (existing.Count == 0)
                    return;

                IList<KdsItemTransferAction> actions = planTransfers(existing);
                if (actions == null || actions.Count == 0)
                    return;

                long version = NextVersionIn(conn, tx);
                for (int i = 0; i < actions.Count; i++)
                {
                    KdsItemTransferAction act = actions[i];
                    if (act == null || string.IsNullOrWhiteSpace(act.ItemId))
                        continue;

                    if (act.MoveWholeRow)
                    {
                        affected += DbHelper.Exec(conn, tx,
                            "UPDATE TR_KDS_MON SET TDONHANGID = @N, MADONHANG = @C, NHANCHO = @L, GIODOI = @T, PHIENBAN = @V " +
                            "WHERE ID = @I",
                            "@N", safeTargetId,
                            "@C", safeTargetCode,
                            "@L", safeTargetLabel,
                            "@T", now,
                            "@V", version,
                            "@I", act.ItemId);
                    }
                    else if (act.SplitTargetItem != null)
                    {
                        affected += DbHelper.Exec(conn, tx,
                            "UPDATE TR_KDS_MON SET SOLUONG = @Q, GIODOI = @T, PHIENBAN = @V WHERE ID = @I",
                            "@Q", act.RemainingSourceQuantity,
                            "@T", now,
                            "@V", version,
                            "@I", act.ItemId);
                        act.SplitTargetItem.OrderId = safeTargetId;
                        act.SplitTargetItem.OrderCode = safeTargetCode;
                        act.SplitTargetItem.LocationLabel = safeTargetLabel;
                        act.SplitTargetItem.UpdatedAt = now;
                        InsertRowIn(conn, tx, act.SplitTargetItem, version);
                    }
                }
            });
            return affected;
        }

        /// <summary>
        /// Dọn dẹp định kỳ / lúc mở app theo nghiep-vu.md §6:
        /// xóa dòng cũ hơn <paramref name="deleteAfter"/> (30 ngày) và tự chuyển Xong món chưa Xong quá <paramref name="staleAfter"/> (12 giờ).
        /// </summary>
        public KdsCleanupResult Cleanup(DateTime now, TimeSpan staleAfter, TimeSpan deleteAfter)
        {
            var result = new KdsCleanupResult();
            if (!KitchenStationStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return result;

            DateTime deleteCutoff = now - deleteAfter;
            DateTime staleCutoff = now - staleAfter;

            DbHelper.InTransaction(_storePath, (conn, tx) =>
            {
                int deleted = DbHelper.Exec(conn, tx,
                    "DELETE FROM TR_KDS_MON WHERE GIOGUI < @D",
                    "@D", deleteCutoff);

                int staleCount = DbHelper.Int(DbHelper.Scalar(conn, tx,
                    "SELECT COUNT(*) FROM TR_KDS_MON WHERE TRANGTHAI IN (0, 1, 2) AND GIOGUI < @S",
                    "@S", staleCutoff));

                int autoDone = 0;
                long version = 0L;
                if (deleted > 0 || staleCount > 0)
                {
                    version = NextVersionIn(conn, tx);
                    if (staleCount > 0)
                    {
                        autoDone = DbHelper.Exec(conn, tx,
                            "UPDATE TR_KDS_MON SET TRANGTHAI = @Done, HUYCHUAXN = 0, GIODOI = @Now, THIETBI = @Dev, PHIENBAN = @V " +
                            "WHERE TRANGTHAI IN (0, 1, 2) AND GIOGUI < @S",
                            "@Done", (int)KdsItemStatus.Done,
                            "@Now", now,
                            "@Dev", KdsConstants.AutoCleanupDevice,
                            "@V", version,
                            "@S", staleCutoff);
                    }
                }
                else
                {
                    version = GetCurrentVersionIn(conn, tx);
                }

                result.DeletedCount = deleted;
                result.AutoCompletedCount = autoDone;
                result.LatestVersion = version;
            });
            return result;
        }
    }
}
