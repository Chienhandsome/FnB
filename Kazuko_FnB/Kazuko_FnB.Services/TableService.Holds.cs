using System;
using System.Collections.Generic;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>Báo cho màn gọi món: bàn đang thao tác đã sang tay máy khác, phải rời bill.</summary>
    public sealed class TableHoldLostEventArgs : EventArgs
    {
        public string TableId { get; private set; }
        public string Message { get; private set; }

        public TableHoldLostEventArgs(string tableId, string message)
        {
            TableId = tableId;
            Message = message;
        }
    }

    /// <summary>
    /// Giữ bàn khi nhiều máy cùng bán (docs/specs/may-chu-may-con/nghiep-vu.md §1, §3). Mọi lệnh ghi bill khóa dòng bàn
    /// rồi kiểm lại quyền giữ trong cùng giao dịch. Quán không bật nhiều máy trạm chỉ khóa dòng, không giữ bàn.
    /// </summary>
    public sealed partial class TableService
    {
        private string _currentHeldTableId;
        private List<string> _groupHeldTableIds;

        /// <summary>Tên máy đang thao tác (mặc định là tên PC; điện thoại order gán theo địa chỉ IP).</summary>
        public string HolderMachine { get; set; }

        /// <summary>
        /// Người giữ bàn: luôn là tài khoản đăng nhập ở máy này, không phải người duyệt quyền hộ.
        /// </summary>
        public string HolderId
        {
            get { return TableHolder.Make(_session.UserName, HolderMachine); }
        }

        public static bool UsesHolds
        {
            get { return SystemConfig.HeThongChayNhieuMayTram; }
        }

        /// <summary>Phát trên luồng đang gọi khi thấy bàn đang bị máy khác giữ.</summary>
        public event EventHandler<TableHoldLostEventArgs> TableHoldLost;

        /// <summary>
        /// Chọn bàn trên sơ đồ. Nhiều máy trạm: giữ được bàn rồi mới nạp bill; bàn đang của máy khác thì báo và giữ nguyên bàn cũ.
        /// Bàn trống thì trả Ok với Bill = null, chưa giữ.
        /// </summary>
        public ServiceOpResult SelectTable(string tableId, string previousTableId = null)
        {
            bool changing = !string.IsNullOrEmpty(previousTableId)
                && !string.Equals(previousTableId, tableId, StringComparison.Ordinal);

            if (string.IsNullOrEmpty(tableId))
            {
                if (changing)
                    UnlockTable(previousTableId);
                return ServiceOpResult.Success(null);
            }

            ServiceTableInfo table = _repo.LoadTable(tableId, HolderId);
            if (table == null)
                return ServiceOpResult.Fail("Bàn không còn tồn tại.");
            if (UsesHolds && table.IsLockedByOther)
                return ServiceOpResult.Fail(ServiceOrderConstants.TableLockedByOther(table.Name, table.LockedByAccount));

            ServiceOrderHeader bill;
            string held = HoldAndLoadBill(tableId, !string.IsNullOrEmpty(table.ActiveBillId), out bill);
            if (held != null)
                return ServiceOpResult.Fail(held);

            _currentHeldTableId = bill != null ? tableId : null;
            if (changing)
                UnlockTable(previousTableId);
            return RefreshUnpaidBillOnSelect(bill, tableId);
        }

        private string HoldAndLoadBill(string tableId, bool expectBill, out ServiceOrderHeader bill)
        {
            bill = null;
            bool held = false;
            if (UsesHolds && expectBill)
            {
                string error = _repo.TryHoldTables(new[] { tableId }, HolderId);
                if (error != null)
                    return error;
                held = true;
            }
            bill = _repo.LoadActiveBillByTable(tableId);
            if (!UsesHolds || held == (bill != null))
                return null;
            if (held)
            {
                // Bill vừa được thanh toán ở máy khác: bàn trống thì không giữ.
                UnlockTable(tableId);
                return null;
            }
            // Bàn vừa được máy khác mở: giữ rồi nạp lại.
            string lateError = _repo.TryHoldTables(new[] { tableId }, HolderId);
            if (lateError != null)
                return lateError;
            bill = _repo.LoadActiveBillByTable(tableId);
            return null;
        }

        /// <summary>Gia hạn bàn đang giữ (và các bàn trong nhóm đang thanh toán chung). False: bàn đã sang tay máy khác.</summary>
        public bool RenewLock(string tableId)
        {
            if (!UsesHolds || string.IsNullOrEmpty(tableId))
                return true;
            string error = _repo.TryHoldTables(new[] { tableId }, HolderId);
            if (error != null)
            {
                RaiseHoldLost(tableId, error);
                return false;
            }
            _currentHeldTableId = tableId;
            if (_groupHeldTableIds != null)
                _repo.TryHoldTables(_groupHeldTableIds, HolderId);
            return true;
        }

        /// <summary>Nhả bàn, chỉ khi đúng máy này đang giữ.</summary>
        public void UnlockTable(string tableId)
        {
            if (string.IsNullOrEmpty(tableId))
                return;
            _repo.UnlockTable(tableId, HolderId);
            if (string.Equals(_currentHeldTableId, tableId, StringComparison.Ordinal))
                _currentHeldTableId = null;
        }

        private void ReleaseGroupHolds()
        {
            List<string> tables = _groupHeldTableIds;
            _groupHeldTableIds = null;
            if (tables == null)
                return;
            foreach (string id in tables)
                if (!string.Equals(id, _currentHeldTableId, StringComparison.Ordinal))
                    _repo.UnlockTable(id, HolderId);
        }

        /// <summary>
        /// Khóa các dòng bàn, kiểm không máy nào khác đang giữ, rồi khóa chứng từ nếu cần. Trả câu báo khi không được ghi.
        /// </summary>
        private string LockTablesIn(FbConnection conn, FbTransaction tx, bool documents, params string[] tableIds)
        {
            WriteLocks.TakeTablesIn(conn, tx, tableIds);
            string tableId, tableName, holder;
            if (UsesHolds && ServiceOrderRepository.FindOtherHolderIn(conn, tx, tableIds, HolderId, out tableId, out tableName, out holder))
            {
                string message = TableHolder.BusyMessage(tableName, holder);
                RaiseHoldLost(tableId, message);
                return message;
            }
            if (documents)
                WriteLocks.TakeDocumentsIn(conn, tx);
            return null;
        }

        /// <summary>Như <see cref="LockTablesIn"/> cho một bill; không biết bàn thì lấy bàn đang gắn với bill.</summary>
        private string LockBillIn(FbConnection conn, FbTransaction tx, string billId, string tableId, bool documents = false)
        {
            return LockTablesIn(conn, tx, documents, BillTableIn(conn, tx, billId, tableId));
        }

        private bool IsBillBlockedIn(FbConnection conn, FbTransaction tx, string billId, string tableId, out ServiceOpResult blocked)
        {
            string message = LockBillIn(conn, tx, billId, tableId);
            blocked = message == null ? null : ServiceOpResult.Fail(message);
            return message != null;
        }

        /// <summary>Chỉ khóa dòng bàn, không xét ai đang giữ: ghi nhận việc đã xảy ra rồi (giấy đã in).</summary>
        private string LockBillRowIn(FbConnection conn, FbTransaction tx, string billId)
        {
            string tableId = BillTableIn(conn, tx, billId, null);
            WriteLocks.TakeTablesIn(conn, tx, new[] { tableId });
            return tableId;
        }

        private static string BillTableIn(FbConnection conn, FbTransaction tx, string billId, string tableId)
        {
            return !string.IsNullOrEmpty(tableId) ? tableId : ServiceOrderRepository.LoadBillTableIdIn(conn, tx, billId);
        }

        /// <summary>
        /// Khóa mọi bàn của bill hoặc nhóm bill sắp thanh toán, rồi khóa chứng từ. <paramref name="tables"/> là các bàn đã khóa.
        /// </summary>
        private string LockPaymentIn(
            FbConnection conn,
            FbTransaction tx,
            string primaryBillId,
            string primaryTableId,
            string groupGuid,
            bool documents,
            out List<string> tables)
        {
            tables = ServicePaymentRepository.LoadGroupTableIdsIn(conn, tx, new[] { primaryBillId }, groupGuid);
            if (!string.IsNullOrEmpty(primaryTableId) && !tables.Contains(primaryTableId))
                tables.Add(primaryTableId);
            return LockTablesIn(conn, tx, documents, tables.ToArray());
        }

        /// <summary>Gửi bếp: chỉ máy đang giữ bàn được in (nghiep-vu.md §4). Trả câu báo khi bàn đang của máy khác.</summary>
        private string HoldForKitchen(string billId)
        {
            if (!UsesHolds)
                return null;
            string tableId = _repo.LoadBillTableId(billId);
            return tableId.Length == 0 ? null : _repo.TryHoldTables(new[] { tableId }, HolderId);
        }

        /// <summary>
        /// Gọi ngay trước khi in: kế hoạch có thể đã lập từ lâu (hộp xác nhận). Trả câu báo khi bàn đã sang máy khác
        /// hoặc máy khác vừa gửi bếp, để không in hai lần.
        /// </summary>
        public string CheckBeforeKitchenPrint(KitchenPrintPlan plan)
        {
            if (!UsesHolds || plan == null)
                return null;
            string held = HoldForKitchen(plan.BillId);
            if (held != null)
                return held;
            return GetNextKitchenPrintSeq(plan.BillId) == plan.NextPrintSeq ? null : ServicePrintConstants.KitchenSentElsewhere;
        }

        private void RaiseHoldLost(string tableId, string message)
        {
            EventHandler<TableHoldLostEventArgs> handler = TableHoldLost;
            if (handler != null)
                handler(this, new TableHoldLostEventArgs(tableId, message));
        }
    }
}
