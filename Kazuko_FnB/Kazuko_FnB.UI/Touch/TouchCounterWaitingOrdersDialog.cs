using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Hộp cảm ứng "Đơn đang chờ" cho chế độ Bán tại quầy (Kivaro Trà Sữa đợt 4):
    /// hiển thị số đơn (#027), giờ mở, số ly và tổng tiền (ẩn tiền nếu thiếu quyền xem đơn giá);
    /// chạm một đơn kiểm tra lại trạng thái mới nhất rồi trả về để mở lại đơn.
    /// </summary>
    internal sealed class TouchCounterWaitingOrdersDialog : BaseForm
    {
        public const int DefaultColumns = 2;
        public const int DefaultRows = 5;

        internal static Func<TableService, CounterOpenOrder> PromptOverrideForTest { get; set; }

        private readonly TableService _service;
        private readonly bool _canViewPrice;
        private readonly bool _built;

        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label { Text = "DANH SÁCH ĐƠN ĐANG CHỜ" };
        private readonly TouchPagedGrid _orderGrid = new TouchPagedGrid(DefaultColumns, DefaultRows, 1.2f);
        private readonly TouchButton _btnClose = new TouchButton { Text = "ĐÓNG" };

        private readonly Font _titleFont;
        private readonly Font _btnFont;

        private readonly List<CounterOpenOrder> _orders = new List<CounterOpenOrder>();

        public CounterOpenOrder SelectedOrder { get; private set; }
        internal bool SuppressPopup { get; set; }
        internal string LastWarningForTest { get; private set; }
        internal TouchPagedGrid OrderGridForTest { get { return _orderGrid; } }
        internal IList<CounterOpenOrder> OrdersForTest { get { return _orders; } }

        public TouchCounterWaitingOrdersDialog(TableService service)
        {
            if (service == null)
                throw new ArgumentNullException("service");
            _service = service;
            _canViewPrice = _service.CanViewPrice();

            Text = "Đơn đang chờ";
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.MapBackground;

            _titleFont = TouchPalette.CreateHeadingFont(1.5f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(1.5f, FontStyle.Bold);

            BuildControls();
            _built = true;
            ReloadData();
            PerformLayout();
        }

        public static CounterOpenOrder Ask(IWin32Window owner, TableService service, bool suppressPopup = false)
        {
            if (PromptOverrideForTest != null)
                return PromptOverrideForTest(service);
            if (suppressPopup || service == null)
                return null;
            using (var dlg = new TouchCounterWaitingOrdersDialog(service))
            {
                return dlg.ShowDialog(owner) == DialogResult.OK ? dlg.SelectedOrder : null;
            }
        }

        private void BuildControls()
        {
            _header.BackColor = TouchPalette.MapBackground;
            _header.Paint += PaintHeaderBanner;

            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.DialogBannerBack;
            _lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            _lblTitle.AutoEllipsis = true;
            _header.Controls.Add(_lblTitle);

            _orderGrid.SurfaceBackColor = TouchPalette.MapBackground;
            _orderGrid.CellGap = 6;
            _orderGrid.EmptyText = "Hiện không có đơn nào đang chờ.";
            _orderGrid.TileTapped += OnOrderTileTapped;

            _btnClose.Font = _btnFont;
            _btnClose.FillColor = TouchPalette.OpenBillCloseBack;
            _btnClose.ForeColor = TouchPalette.TextLight;
            _btnClose.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            Controls.Add(_header);
            Controls.Add(_orderGrid);
            Controls.Add(_btnClose);
        }

        private void PaintHeaderBanner(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float s = DeviceDpi / 96f;
            var rf = new RectangleF(1f, 1f, Math.Max(2f, _header.ClientSize.Width - 2.5f), Math.Max(2f, _header.ClientSize.Height - 2.5f));
            using (GraphicsPath path = Draw.Rounded(rf, 6f * s))
            {
                using (var br = new SolidBrush(TouchPalette.DialogBannerBack))
                    g.FillPath(br, path);
                using (var pen = new Pen(TouchPalette.ButtonLightBorder, 1.2f * s))
                    g.DrawPath(pen, path);
            }
        }

        public void ReloadData()
        {
            _orders.Clear();
            List<CounterOpenOrder> loaded = _service.LoadCounterOpenOrders();
            if (loaded != null)
                _orders.AddRange(loaded);

            var tiles = new List<TouchGridTile>(_orders.Count);
            for (int i = 0; i < _orders.Count; i++)
            {
                CounterOpenOrder o = _orders[i];
                string amountText = _canViewPrice
                    ? NumberInput.FormatForDisplay(o.TotalAmount, 0, true)
                    : "";
                string timeText = o.OpenedAt != DateTime.MinValue ? o.OpenedAt.ToString("HH:mm") : "--:--";
                string cupText = NumberInput.FormatForDisplay(o.CupCount, 2, true) + " ly";
                tiles.Add(new TouchGridTile
                {
                    Tag = o,
                    IsItemRow = true,
                    Title = "Đơn " + (o.OrderNo ?? ""),
                    Subtitle = timeText + " · " + cupText,
                    RightTopText = amountText,
                    BackColor = TouchPalette.OpenBillTileBack,
                    BorderColor = TouchPalette.TableTileBorder
                });
            }
            _orderGrid.SetItems(tiles, false);
        }

        private void OnOrderTileTapped(object sender, TouchTileTapEventArgs e)
        {
            var order = e.Tile != null ? e.Tile.Tag as CounterOpenOrder : null;
            if (order == null || string.IsNullOrEmpty(order.BillId))
                return;

            ServiceOrderHeader freshBill = _service.LoadBill(order.BillId);
            if (freshBill == null)
            {
                Warn(TouchOpenBillsDialog.BillCancelledMessage);
                ReloadData();
                return;
            }
            if (freshBill.PaidFlag != 0)
            {
                Warn(TouchOpenBillsDialog.BillPaidMessage);
                ReloadData();
                return;
            }

            SelectedOrder = order;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void Warn(string message)
        {
            LastWarningForTest = message;
            if (!SuppressPopup)
                Msg.Warning(this, message);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
            }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (!_built || w < 300 || h < 240)
                return;

            float s = DeviceDpi / 96f;
            int pad = Math.Max(6, (int)(8 * s));
            int gap = Math.Max(6, (int)(8 * s));
            int innerW = Math.Max(160, w - pad * 2);

            int headerH = Math.Max(38, Math.Min((int)(50 * s), h * 7 / 100));
            _header.SetBounds(pad, pad, innerW, headerH);
            int insetY = Math.Max(3, (int)(3 * s));
            _lblTitle.SetBounds(pad, insetY, Math.Max(60, innerW - pad * 2), Math.Max(20, headerH - insetY * 2));

            int btnW = Math.Max((int)(140 * s), Math.Min((int)(190 * s), w * 12 / 100));
            int btnH = Math.Max(48, Math.Min((int)(58 * s), h * 8 / 100));
            int btnY = h - pad - btnH;
            _btnClose.SetBounds(w - pad - btnW, btnY, btnW, btnH);

            int gridY = _header.Bottom + gap;
            int gridH = Math.Max(100, btnY - gridY - gap);
            _orderGrid.SetBounds(pad, gridY, innerW, gridH);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _btnFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
