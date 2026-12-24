using System;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>Gia hạn giữ bàn và đóng màn gọi món khi bàn đã sang máy khác (may-chu-may-con/nghiep-vu.md §3).</summary>
    internal sealed partial class TouchOrderForm
    {
        private bool _renewingHold;

        private void OnRenewHoldTick(object sender, EventArgs e)
        {
            if (_table == null || _bill == null || _previewMode || _renewingHold)
                return;
            _renewingHold = true;
            try
            {
                _service.RenewLock(_table.Id);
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
