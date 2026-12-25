using System;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>Gia hạn giữ bàn và đóng màn gọi món khi bàn đã sang máy khác (may-chu-may-con/nghiep-vu.md §3).</summary>
    internal sealed partial class TouchOrderForm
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
            if (_table == null || _bill == null || _previewMode || _renewingHold)
                return;
            _renewingHold = true;
            try
            {
                if (_service.RenewLock(_table.Id) && _reloadAfterLost && HoldLostGuard.IsFrontmost(this))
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
            ServiceOrderHeader bill = _service.LoadBill(_bill.Id);
            if (bill == null || bill.PaidFlag != 0)
            {
                LeaveLostTable(_table.Id, null);
                return;
            }
            _bill = bill;
            RenderBill();
        }

        private void OnTableHoldLost(object sender, TableHoldLostEventArgs e)
        {
            if (_previewMode || !IsHandleCreated || IsDisposed)
                return;
            bool notify = _renewingHold;
            BeginInvoke((Action)delegate { LeaveLostTable(e.TableId, notify ? e.Message : null); });
        }

        private void LeaveLostTable(string tableId, string message)
        {
            if (IsDisposed || !Visible || _table == null || !string.Equals(_table.Id, tableId, StringComparison.Ordinal))
                return;
            if (!HoldLostGuard.IsFrontmost(this))
                return;

            _lockRenewTimer.Stop();
            if (message != null)
                ShowWarning(message);
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
