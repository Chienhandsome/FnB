using System;
using System.Collections.Generic;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Giữ bàn khi nhiều máy cùng bán (may-chu-may-con/nghiep-vu.md §3). Người giữ là "tài khoản @ máy".</summary>
    public sealed partial class ServiceOrderRepository
    {
        /// <summary>Bàn đầu tiên trong danh sách đang bị người khác giữ. Gọi sau khi đã khóa các dòng bàn.</summary>
        public static bool FindOtherHolderIn(
            FbConnection conn,
            FbTransaction tx,
            IEnumerable<string> tableIds,
            string holderId,
            out string tableId,
            out string tableName,
            out string holder)
        {
            foreach (string id in tableIds)
            {
                if (!IsTableLockedByOtherIn(conn, tx, id, holderId, out holder))
                    continue;
                tableId = id;
                tableName = DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT NAME FROM DBAN WHERE ID = @I", "@I", id));
                return true;
            }
            tableId = "";
            tableName = "";
            holder = "";
            return false;
        }

        /// <summary>Ghi người giữ và giờ giữ. Chỉ gọi khi đã khóa dòng bàn và biết chắc không ai khác đang giữ.</summary>
        public static void HoldTableIn(FbConnection conn, FbTransaction tx, string tableId, string holderId)
        {
            if (string.IsNullOrEmpty(tableId) || string.IsNullOrEmpty(holderId))
                return;
            DbHelper.Exec(conn, tx,
                "UPDATE DBAN SET TAIKHOANGIU = @U, GIULUC = CURRENT_TIMESTAMP WHERE ID = @I",
                "@U", holderId, "@I", tableId);
        }

        /// <summary>Giữ hoặc gia hạn bàn nếu không ai khác đang giữ. Trả câu báo khi bàn đang của người khác, null khi giữ được.</summary>
        public string TryHoldTables(IEnumerable<string> tableIds, string holderId)
        {
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                WriteLocks.TakeTablesIn(conn, tx, tableIds);
                string tableId, tableName, holder;
                if (FindOtherHolderIn(conn, tx, tableIds, holderId, out tableId, out tableName, out holder))
                {
                    error = TableHolder.BusyMessage(tableName, holder);
                    return;
                }
                foreach (string id in tableIds)
                    HoldTableIn(conn, tx, id, holderId);
            });
            return error;
        }

        public static string LoadBillTableIdIn(FbConnection conn, FbTransaction tx, string billId)
        {
            return string.IsNullOrEmpty(billId)
                ? ""
                : DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT DBANID FROM TDONHANG WHERE ID = @I", "@I", billId)) ?? "";
        }

        public string LoadBillTableId(string billId)
        {
            return DbHelper.Read(_databasePath, conn => LoadBillTableIdIn(conn, null, billId));
        }
    }
}
