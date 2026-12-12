using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    internal sealed partial class ServiceOrderView
    {
        /// <summary>
        /// Thống kê (F9), y hệt gốc nhà hàng: kiểm quyền, in nốt phiếu chế biến, mở hộp Thống kê;
        /// chọn Mở thì nạp bill đó vào chính màn này ở dạng chỉ xem (bill đã thanh toán).
        /// </summary>
        private void DoStats()
        {
            if (!TouchStatsCalculator.CanOpenServiceStats(_session))
            {
                ShowWarning("Bạn không có quyền truy cập chức năng này.");
                return;
            }

            if (_currentBill != null && _currentBill.PaidFlag == 0)
                DoKitchenPrint(true);

            string billId;
            using (var dlg = new ServiceStatsDialog(_session) { SuppressPopup = SuppressPopup })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK)
                    return;
                billId = dlg.SelectedBillId;
            }
            OpenPaidBillFromStats(billId);
        }

        private void OpenPaidBillFromStats(string billId)
        {
            if (string.IsNullOrEmpty(billId))
                return;
            ServiceOrderHeader bill = _service.LoadBill(billId);
            if (bill == null)
            {
                ShowWarning("Không tìm thấy hóa đơn.");
                return;
            }

            // Nhả khóa bàn đang chọn, bỏ chọn bàn rồi hiển thị bill đã thanh toán (các nút thao tác tự tắt).
            _service.SelectTable(null, _currentTable != null ? _currentTable.Id : null);
            _lockRenewTimer.Stop();
            _currentTable = null;
            _tableMap.SelectTableVisual(null);
            _currentBill = bill;
            _lastPaidBillId = billId;
            RenderCurrentBill();
        }
    }
}
