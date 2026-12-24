using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Nhóm bàn thanh toán chung (NHOMGUID) và danh sách bàn phải khóa khi thanh toán.</summary>
    public sealed partial class ServicePaymentRepository
    {
        /// <summary>
        /// Gán NHOMGUID mới cho các bill được chọn trong "Thanh toán chung" (§3.7.3).
        /// Nếu bill nào đã thuộc nhóm cũ thì gộp luôn cả nhóm cũ vào nhóm mới; trả về map billId -> oldGroupGuid để hoàn tác khi hủy.
        /// <paramref name="holderId"/> khác null (nhiều máy trạm): bàn nào đang bị máy khác giữ thì dừng, không thì giữ hết các bàn của nhóm.
        /// </summary>
        public GroupAssignResult AssignPaymentGroup(IList<string> selectedBillIds, string actorId, string holderId)
        {
            var result = new GroupAssignResult();
            if (selectedBillIds == null || selectedBillIds.Count < 2)
            {
                result.ErrorMessage = ServicePaymentConstants.GroupMinTables;
                return result;
            }

            string newGroupGuid = DbHelper.NewId();
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                List<string> tableIds = LoadGroupTableIdsIn(conn, tx, selectedBillIds);
                WriteLocks.TakeTablesIn(conn, tx, tableIds);
                string busyId, busyName, holder;
                if (holderId != null
                    && ServiceOrderRepository.FindOtherHolderIn(conn, tx, tableIds, holderId, out busyId, out busyName, out holder))
                {
                    result.ErrorMessage = TableHolder.BusyMessage(busyName, holder);
                    return;
                }

                var allIds = new HashSet<string>(StringComparer.Ordinal);
                var existingGroups = new HashSet<string>(StringComparer.Ordinal);

                foreach (string id in selectedBillIds)
                {
                    if (string.IsNullOrEmpty(id))
                        continue;
                    DataTable dt = DbHelper.Table(conn, tx,
                        "SELECT ID, COALESCE(NHOMGUID, '') AS NHOMGUID FROM TDONHANG " +
                        "WHERE ID = @I AND COALESCE(DATHANHTOAN, 0) = 0 AND COALESCE(STATUS, 0) <> @Del",
                        "@I", id, "@Del", DeletedStatus);
                    if (dt.Rows.Count == 0)
                    {
                        result.ErrorMessage = ServiceOrderConstants.BillAlreadyPaid;
                        return;
                    }
                    allIds.Add(id);
                    string oldG = DbHelper.Str(dt.Rows[0]["NHOMGUID"]) ?? "";
                    result.PreviousGroupGuids[id] = oldG;
                    if (oldG.Length > 0)
                        existingGroups.Add(oldG);
                }

                // Bill đã thuộc nhóm cũ thì kéo cả nhóm cũ vào nhóm mới (§3.7.3).
                foreach (string oldG in existingGroups)
                {
                    DataTable dtOld = DbHelper.Table(conn, tx,
                        "SELECT ID, COALESCE(NHOMGUID, '') AS NHOMGUID FROM TDONHANG " +
                        "WHERE NHOMGUID = @G AND COALESCE(DATHANHTOAN, 0) = 0 AND COALESCE(STATUS, 0) <> @Del",
                        "@G", oldG, "@Del", DeletedStatus);
                    foreach (DataRow r in dtOld.Rows)
                    {
                        string bid = DbHelper.Str(r["ID"]);
                        if (!string.IsNullOrEmpty(bid))
                        {
                            allIds.Add(bid);
                            if (!result.PreviousGroupGuids.ContainsKey(bid))
                                result.PreviousGroupGuids[bid] = DbHelper.Str(r["NHOMGUID"]) ?? "";
                        }
                    }
                }

                if (allIds.Count < 2)
                {
                    result.ErrorMessage = ServicePaymentConstants.GroupMinTables;
                    return;
                }

                DateTime now = InvoiceNumberRepository.GetServerTimestamp(conn, tx);
                foreach (string bid in allIds)
                {
                    DbHelper.Exec(conn, tx,
                        "UPDATE TDONHANG SET NHOMGUID = @G, USERMODIFIEDID = @U, TIMEMODIFIED = @T " +
                        "WHERE ID = @I AND COALESCE(DATHANHTOAN, 0) = 0",
                        "@G", newGroupGuid, "@U", actorId ?? "", "@T", now, "@I", bid);
                }
                if (holderId != null)
                    foreach (string tableId in tableIds)
                        ServiceOrderRepository.HoldTableIn(conn, tx, tableId, holderId);
                result.TableIds = tableIds;
                result.GroupGuid = newGroupGuid;
                result.Ok = true;
            });

            return result;
        }

        /// <summary>Khôi phục NHOMGUID về trạng thái trước khi mở Thanh toán chung khi người dùng hủy hộp thanh toán (§3.7.3).</summary>
        public void RestorePaymentGroup(IDictionary<string, string> previousGroupGuids, string actorId)
        {
            if (previousGroupGuids == null || previousGroupGuids.Count == 0)
                return;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                WriteLocks.TakeTablesIn(conn, tx, LoadGroupTableIdsIn(conn, tx, new List<string>(previousGroupGuids.Keys)));
                DateTime now = InvoiceNumberRepository.GetServerTimestamp(conn, tx);
                foreach (KeyValuePair<string, string> kv in previousGroupGuids)
                {
                    object prev = string.IsNullOrEmpty(kv.Value) ? (object)null : kv.Value;
                    DbHelper.Exec(conn, tx,
                        "UPDATE TDONHANG SET NHOMGUID = @G, USERMODIFIEDID = @U, TIMEMODIFIED = @T " +
                        "WHERE ID = @I AND COALESCE(DATHANHTOAN, 0) = 0",
                        "@G", prev, "@U", actorId ?? "", "@T", now, "@I", kv.Key);
                }
            });
        }

        /// <summary>Bàn của các bill và của mọi bill chưa thanh toán cùng nhóm với chúng.</summary>
        public static List<string> LoadGroupTableIdsIn(
            FbConnection conn,
            FbTransaction tx,
            IList<string> billIds,
            string groupGuid = null)
        {
            var tables = new List<string>();
            var groups = new HashSet<string>(StringComparer.Ordinal);
            if (!string.IsNullOrEmpty(groupGuid))
                groups.Add(groupGuid);
            foreach (string billId in billIds)
            {
                if (string.IsNullOrEmpty(billId))
                    continue;
                foreach (DataRow r in DbHelper.Table(conn, tx,
                    "SELECT DBANID, NHOMGUID FROM TDONHANG WHERE ID = @I", "@I", billId).Rows)
                {
                    AddTable(tables, DbHelper.Str(r["DBANID"]));
                    string group = DbHelper.Str(r["NHOMGUID"]);
                    if (!string.IsNullOrEmpty(group) && string.IsNullOrEmpty(groupGuid))
                        groups.Add(group);
                }
            }
            foreach (string group in groups)
            {
                foreach (DataRow r in DbHelper.Table(conn, tx,
                    "SELECT DBANID FROM TDONHANG WHERE NHOMGUID = @G AND COALESCE(DATHANHTOAN, 0) = 0 AND COALESCE(STATUS, 0) <> @Del",
                    "@G", group, "@Del", DeletedStatus).Rows)
                    AddTable(tables, DbHelper.Str(r["DBANID"]));
            }
            return tables;
        }

        private static void AddTable(List<string> tables, string tableId)
        {
            if (!string.IsNullOrEmpty(tableId) && !tables.Contains(tableId))
                tables.Add(tableId);
        }
    }
}
