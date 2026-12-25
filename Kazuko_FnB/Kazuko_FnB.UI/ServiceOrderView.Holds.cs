using System;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI
{
    /// <summary>Gia hạn giữ bàn và rời bill khi bàn đã sang máy khác (may-chu-may-con/nghiep-vu.md §3).</summary>
    internal sealed partial class ServiceOrderView
    {
        private bool _renewingHold;
        private bool _reloadAfterLost;

        /// <summary>Vừa có mạng lại: bill có thể đã đổi ở máy khác. Đang mở hộp thì chờ đóng hộp rồi mới nạp lại.</summary>
        private void OnReconnected()
        {
            _reloadAfterLost = true;
            OnRenewHoldTick(this, EventArgs.Empty);
        }

        private void OnRenewHoldTick(object sender, EventArgs e)
        {
            if (_currentTable == null || _currentBill == null || _renewingHold)
                return;
            _renewingHold = true;
            try
            {
                if (_service.RenewLock(_currentTable.Id) && _reloadAfterLost && HoldLostGuard.IsFrontmost(FindForm()))
                {
                    _reloadAfterLost = false;
                    ReloadAfterLost();
                }
            }
            catch (DataAccessException)
            {
                // Dữ liệu đang bận: nhịp sau thử lại, hạn giữ còn dài hơn nhiều nhịp.
            }
            finally
            {
                _renewingHold = false;
            }
        }

        private void ReloadAfterLost()
        {
            ServiceOrderHeader bill = _service.LoadBill(_currentBill.Id);
            if (bill == null || bill.PaidFlag != 0)
                LeaveLostTable(_currentTable.Id, null);
            else
                ReloadCurrentBillAndTable();
        }

        private void OnTableHoldLost(object sender, TableHoldLostEventArgs e)
        {
            if (!IsHandleCreated || IsDisposed)
                return;
            // Lệnh ghi bị chặn đã tự báo; chỉ nhịp gia hạn mới cần báo ở đây.
            bool notify = _renewingHold;
            BeginInvoke((Action)delegate { LeaveLostTable(e.TableId, notify ? e.Message : null); });
        }

        private void LeaveLostTable(string tableId, string message)
        {
            if (IsDisposed || _currentTable == null || !string.Equals(_currentTable.Id, tableId, StringComparison.Ordinal))
                return;
            if (!HoldLostGuard.IsFrontmost(FindForm()))
                return;

            StopAutoKitchenPrint();
            _lockRenewTimer.Stop();
            _currentTable = null;
            _currentBill = null;
            _tableMap.ReloadAll();
            _tableMap.SelectTableVisual(null);
            RenderCurrentBill();
            if (message != null)
                ShowWarning(message);
        }
    }
}
