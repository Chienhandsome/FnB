using System;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Menu chuột phải ô bàn, theo app gốc (Khu vực control: mnu_Opening): một menu chung, mục không dùng được thì mờ.
    /// - Thanh toán, Chuyển bàn, Gộp bàn, Hủy hóa đơn: chỉ khi bàn đang dùng hoặc đã in tạm tính (CoTheThanhToan).
    /// - Mở bàn, Mở bàn từ đặt trước: chỉ khi bàn chưa có bill (CoTheMoBan).
    /// - Refresh: luôn dùng được, nạp lại sơ đồ bàn.
    /// Thanh toán chung, In tạm tính là mục thêm của bản viết lại (gốc không có), để nhóm riêng.
    /// </summary>
    internal sealed partial class TableMapView
    {
        private readonly ThemedContextMenu _tableMenu = new ThemedContextMenu();
        private ToolStripMenuItem _miOpen;
        private ToolStripMenuItem _miOpenFromBooking;
        private ToolStripMenuItem _miPay;
        private ToolStripMenuItem _miMove;
        private ToolStripMenuItem _miMerge;
        private ToolStripMenuItem _miGroupPay;
        private ToolStripMenuItem _miTempPrint;
        private ToolStripMenuItem _miCancel;

        internal ThemedContextMenu TableMenuForTest { get { return _tableMenu; } }

        private void BuildContextMenus()
        {
            _miOpen = _tableMenu.AddItem("Mở bàn", delegate { Raise(OpenTableRequested); });
            // Chưa làm mở bàn từ phiếu đặt (liên kết TDATHANGID, spec su-dung-dich-vu Q11): báo chưa hỗ trợ.
            _miOpenFromBooking = _tableMenu.AddItem("Mở bàn từ đặt trước", delegate { RaiseUnsupported("Mở bàn từ đặt trước"); });
            _miPay = _tableMenu.AddItem("Thanh toán", Keys.F11, delegate { Raise(PayRequested); });
            _tableMenu.AddItem("Refresh", delegate { ReloadAll(); });
            _tableMenu.AddSeparator();
            _miMove = _tableMenu.AddItem("Chuyển bàn", delegate { Raise(MoveTableRequested); });
            _miMerge = _tableMenu.AddItem("Gộp bàn", delegate { Raise(MergeTableRequested); });
            _tableMenu.AddSeparator();
            _miGroupPay = _tableMenu.AddItem("Thanh toán chung", delegate { Raise(GroupPayRequested); });
            _miTempPrint = _tableMenu.AddItem("In tạm tính", delegate { Raise(TempPrintRequested); });
            _tableMenu.AddSeparator();
            _miCancel = _tableMenu.AddItem("Hủy hóa đơn", delegate { Raise(CancelBillRequested); });
        }

        /// <summary>Mở menu cho bàn vừa bấm phải, bật/tắt mục theo trạng thái bàn.</summary>
        private void ShowTableMenu(Control tile, ServiceTableInfo table, System.Drawing.Point at)
        {
            _contextTable = table;
            bool busy = table.Status == TableStatus.InUse || table.Status == TableStatus.TempPrinted;
            _miOpen.Enabled = !busy;
            _miOpenFromBooking.Enabled = !busy;
            _miPay.Enabled = busy;
            _miMove.Enabled = busy;
            _miMerge.Enabled = busy;
            _miGroupPay.Enabled = busy;
            _miTempPrint.Enabled = busy;
            _miCancel.Enabled = busy;
            _tableMenu.Show(tile, at);
        }

        private void Raise(EventHandler<ServiceTableInfo> handler)
        {
            if (_contextTable != null && handler != null)
                handler(this, _contextTable);
        }
    }
}
