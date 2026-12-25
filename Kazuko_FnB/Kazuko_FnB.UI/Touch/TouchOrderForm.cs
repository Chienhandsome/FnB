using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Màn gọi món cảm ứng G3 (bố cục và màu đúng ảnh gốc):
    /// bốn vùng từ trái sang: cột nút (~7%) | hóa đơn (~22%) | cột nhóm 1x8 + Tìm kiếm (~9%) | lưới món 2x8 (~62%).
    /// Thao tác thêm món và giữ khóa bàn nằm ở TouchOrderForm.Actions.cs.
    /// </summary>
    internal sealed partial class TouchOrderForm : BaseForm, IScreenPreview
    {
        public const int DefaultGroupColumns = 1;
        public const int DefaultGroupRows = 8;
        public const int DefaultItemColumns = 2;
        public const int DefaultItemRows = 8;
        public const int DefaultLineColumns = 1;
        public const int DefaultLineRows = 6;

        private readonly UserSession _session;
        private readonly TableService _service;
        private readonly KitchenPrintCoordinator _kitchenPrintCoordinator = new KitchenPrintCoordinator();
        private readonly bool _canViewPrice;
        private readonly bool _showCheckItems;

        // Vùng 1: Cột nút trái (~7%)
        private readonly Panel _leftCol = new Panel();
        private readonly TouchButton _btnCancelBill = new TouchButton { Text = "Hủy hóa đơn" };
        private readonly TouchButton _btnCheckItems = new TouchButton { Text = "Kiểm đồ" };
        private readonly TouchButton _btnDiscount = new TouchButton { Text = "Giảm giá" };
        private readonly TouchButton _btnMoveTable = new TouchButton { Text = "Chuyển bàn" };
        private readonly TouchButton _btnMergeTable = new TouchButton { Text = "Gộp bàn" };
        private readonly TouchButton _btnKitchen = new TouchButton { Text = "Chế biến" };
        private readonly TouchButton _btnPay = new TouchButton { Text = "Thanh toán" };
        private readonly TouchButton _btnClose = new TouchButton { Text = "Đóng cửa sổ" };

        // Vùng 2: Hóa đơn (~22%)
        private readonly Panel _billCol = new Panel();
        private readonly Panel _billHeader = new Panel();
        private readonly Panel _lineActionBar = new Panel { Visible = false };
        private readonly TouchButton _btnLinePlus = new TouchButton { Text = "+" };
        private readonly TouchButton _btnLineMinus = new TouchButton { Text = "-" };
        private readonly TouchButton _btnLineDelete = new TouchButton { Text = "Xóa" };
        private readonly TouchButton _btnLineMore = new TouchButton { Text = "Khác" };
        private readonly Label _lblDate = new Label();
        private readonly Label _lblBillNo = new Label();
        private readonly Label _lblTable = new Label();
        private readonly Label _lblGuestsCap = new Label { Text = "SỐ KHÁCH" };
        private readonly Label _lblGuestsVal = new Label();
        private readonly Label _lblCustomerCap = new Label { Text = "KHÁCH HÀNG" };
        private readonly Label _lblCustomerVal = new Label();
        private readonly TouchPagedGrid _lineGrid = new TouchPagedGrid(DefaultLineColumns, DefaultLineRows, -1f);
        private readonly Panel _totalsPanel = new Panel();
        private readonly Label _lblTienHangCap = new Label { Text = "TIỀN HÀNG" };
        private readonly Label _lblTienHangVal = new Label();
        private readonly Label _lblGiamGiaCap = new Label { Text = "GIẢM GIÁ" };
        private readonly Label _lblGiamGiaPct = new Label();
        private readonly Label _lblGiamGiaVal = new Label();
        private readonly Label _lblExtraCap = new Label();
        private readonly Label _lblExtraVal = new Label();
        private readonly Label _lblTongCongCap = new Label { Text = "TỔNG CỘNG" };
        private readonly Label _lblTongCongVal = new Label();

        // Vùng 3: Cột nhóm món + nút Tìm kiếm (~9%)
        private readonly Panel _groupCol = new Panel();
        private readonly TouchPagedGrid _groupGrid = new TouchPagedGrid(DefaultGroupColumns, DefaultGroupRows, -1.2f);
        private readonly TouchButton _btnSearch = new TouchButton { Text = "Tìm kiếm" };

        // Vùng 4: Lưới món (~62%)
        private readonly Panel _itemCol = new Panel();
        private readonly TouchPagedGrid _itemGrid = new TouchPagedGrid(DefaultItemColumns, DefaultItemRows, 0f);

        private readonly Timer _lockRenewTimer = new Timer();
        private readonly Font _btnFont;
        private readonly Font _headerBoldFont;
        private readonly Font _totalCapFont;
        private readonly Font _totalValFont;
        private readonly Font _totalBigFont;

        private ServiceTableInfo _table;
        private ServiceOrderHeader _bill;
        private readonly List<ProductGroupRow> _groups = new List<ProductGroupRow>();
        private readonly List<ServiceMenuItem> _allItems = new List<ServiceMenuItem>();
        private readonly List<ServiceMenuItem> _filteredItems = new List<ServiceMenuItem>();
        private string _selectedGroupId = "";
        private string _selectedLineId;
        private bool _previewMode;
        private bool _unlocked;

        internal bool SuppressPopup { get; set; }
        internal string LastMessageForTest { get; private set; }
        internal string LastWarningForTest { get; private set; }
        internal Func<ServiceMenuItem, decimal?> PriceChoiceOverrideForTest { get; set; }

        internal TouchPagedGrid LineGridForTest { get { return _lineGrid; } }
        internal TouchPagedGrid GroupGridForTest { get { return _groupGrid; } }
        internal TouchPagedGrid ItemGridForTest { get { return _itemGrid; } }
        internal Timer LockRenewTimerForTest { get { return _lockRenewTimer; } }
        internal ServiceOrderHeader CurrentBillForTest { get { return _bill; } }
        internal string SelectedLineIdForTest { get { return _selectedLineId; } }
        internal string SelectedGroupIdForTest { get { return _selectedGroupId; } }
        internal Label TienHangLabelForTest { get { return _lblTienHangVal; } }
        internal Label GiamGiaLabelForTest { get { return _lblGiamGiaVal; } }
        internal Label TongCongLabelForTest { get { return _lblTongCongVal; } }
        internal TouchButton CancelBillButtonForTest { get { return _btnCancelBill; } }
        internal TouchButton CheckItemsButtonForTest { get { return _btnCheckItems; } }
        internal TouchButton DiscountButtonForTest { get { return _btnDiscount; } }
        internal TouchButton MoveTableButtonForTest { get { return _btnMoveTable; } }
        internal TouchButton MergeTableButtonForTest { get { return _btnMergeTable; } }
        internal TouchButton KitchenButtonForTest { get { return _btnKitchen; } }
        internal TouchButton PayButtonForTest { get { return _btnPay; } }
        internal TouchButton CloseButtonForTest { get { return _btnClose; } }
        internal TouchButton SearchButtonForTest { get { return _btnSearch; } }

        public TouchOrderForm(UserSession session, TableService service, ServiceTableInfo table, ServiceOrderHeader bill)
        {
            if (session == null)
                throw new ArgumentNullException("session");
            _session = session;
            _service = service ?? new TableService(session);
            _canViewPrice = _service.CanViewPrice();
            _showCheckItems = SystemConfig.GetBool(SalesManageConstants.ConfigEnableCheckItems);
            _table = table;
            _bill = bill;

            Text = AppBrand.Name + " - Gọi món cảm ứng";
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.MapBackground;

            _btnFont = TouchPalette.CreateHeadingFont(-1.5f, FontStyle.Bold);
            _headerBoldFont = TouchPalette.CreateHeadingFont(-1.5f, FontStyle.Bold);
            _totalCapFont = TouchPalette.CreateHeadingFont(-1.5f, FontStyle.Bold);
            _totalValFont = TouchPalette.CreateHeadingFont(-0.5f, FontStyle.Bold);
            _totalBigFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);

            BuildControls();
            InitGridSettings();
            WireEvents();

            _lockRenewTimer.Interval = ServiceOrderConstants.TableLockRenewSeconds * 1000;
            _lockRenewTimer.Tick += OnRenewHoldTick;
            _service.TableHoldLost += OnTableHoldLost;
            SharedShopUi.Reconnected += OnReconnected;

            LoadCatalog();
            RenderBill();
        }

        public static TouchOrderForm CreateForPreview(UserSession session)
        {
            var svc = new TableService(session);
            List<ServiceTableInfo> tables = svc.LoadTables();
            ServiceTableInfo chosen = tables.Find(t => !string.IsNullOrEmpty(t.ActiveBillId))
                ?? (tables.Count > 0 ? tables[0] : null);
            ServiceOrderHeader bill = chosen != null && !string.IsNullOrEmpty(chosen.ActiveBillId)
                ? svc.LoadBill(chosen.ActiveBillId)
                : null;
            var form = new TouchOrderForm(session, svc, chosen, bill);
            form._previewMode = true;
            form.SuppressPopup = true;
            form.WindowState = FormWindowState.Normal;
            form.Size = new Size(1366, 768);
            return form;
        }

        public void Preview(string option)
        {
            if (string.IsNullOrEmpty(option))
                return;
            Size sz;
            if (TouchModeRunner.ParsePreviewSize(option, out sz))
            {
                WindowState = FormWindowState.Normal;
                Size = sz;
                PerformLayout();
                return;
            }
            if (option.StartsWith("select=", StringComparison.OrdinalIgnoreCase))
            {
                string tableName = option.Substring(7).Trim();
                SelectTableByNameForPreview(tableName);
            }
        }

        private bool ShowCheckItemsButton
        {
            get { return _showCheckItems && _bill != null && !string.IsNullOrEmpty(_bill.Id); }
        }

        private void BuildControls()
        {
            _leftCol.BackColor = TouchPalette.MapBackground;
            SetupLeftBtn(_btnCancelBill, TouchPalette.OrderCancelBack);
            SetupLeftBtn(_btnCheckItems, TouchPalette.OrderCheckItemsBack);
            SetupLeftBtn(_btnDiscount, TouchPalette.OrderDiscountBack);
            SetupLeftBtn(_btnMoveTable, TouchPalette.OrderMoveBack);
            SetupLeftBtn(_btnMergeTable, TouchPalette.OrderMergeBack);
            SetupLeftBtn(_btnSplitTable, TouchPalette.OrderMergeBack);
            SetupLeftBtn(_btnKitchen, TouchPalette.OrderKitchenBack);
            SetupLeftBtn(_btnPay, TouchPalette.OrderPayBack);
            SetupLeftBtn(_btnClose, TouchPalette.OrderCloseBack);

            _btnCheckItems.Visible = ShowCheckItemsButton;
            _btnPay.Visible = _canViewPrice;

            _leftCol.Controls.AddRange(new Control[]
            {
                _btnCancelBill, _btnCheckItems, _btnDiscount, _btnMoveTable,
                _btnMergeTable, _btnSplitTable, _btnKitchen, _btnPay, _btnClose
            });

            _billCol.BackColor = TouchPalette.BillSurface;
            _billHeader.BackColor = TouchPalette.BillHeaderSurface;
            foreach (Label l in new[] { _lblDate, _lblBillNo, _lblTable, _lblGuestsCap, _lblCustomerCap })
            {
                l.Font = _headerBoldFont;
                l.ForeColor = TouchPalette.TextDark;
                l.BackColor = TouchPalette.BillHeaderSurface;
                l.TextAlign = ContentAlignment.MiddleLeft;
                l.AutoEllipsis = (l == _lblBillNo || l == _lblTable);
                _billHeader.Controls.Add(l);
            }
            SetupPillLabel(_lblGuestsVal, TouchPalette.BillPillMain, _headerBoldFont, ContentAlignment.MiddleRight);
            SetupPillLabel(_lblCustomerVal, TouchPalette.BillPillMain, _headerBoldFont, ContentAlignment.MiddleLeft);
            _billHeader.Controls.Add(_lblGuestsVal);
            _billHeader.Controls.Add(_lblCustomerVal);

            _lineGrid.SurfaceBackColor = TouchPalette.BillSurface;
            _lineGrid.CellGap = 1;
            _lineGrid.EmptyText = "Chưa có món nào trên hóa đơn.";

            _totalsPanel.BackColor = TouchPalette.BillTotalSurface;
            _totalsPanel.Visible = _canViewPrice;
            foreach (Label l in new[] { _lblTienHangCap, _lblGiamGiaCap, _lblExtraCap, _lblTongCongCap })
            {
                l.Font = _totalCapFont;
                l.ForeColor = TouchPalette.TextDark;
                l.BackColor = TouchPalette.BillTotalSurface;
                l.TextAlign = ContentAlignment.MiddleLeft;
                _totalsPanel.Controls.Add(l);
            }
            SetupPillLabel(_lblTienHangVal, TouchPalette.BillPillPlain, _totalValFont, ContentAlignment.MiddleRight);
            SetupPillLabel(_lblGiamGiaPct, TouchPalette.BillPillMain, _headerBoldFont, ContentAlignment.MiddleRight);
            SetupPillLabel(_lblGiamGiaVal, TouchPalette.BillPillMain, _totalValFont, ContentAlignment.MiddleRight);
            SetupPillLabel(_lblExtraVal, TouchPalette.BillPillPlain, _headerBoldFont, ContentAlignment.MiddleRight);
            SetupPillLabel(_lblTongCongVal, TouchPalette.BillPillTotal, _totalBigFont, ContentAlignment.MiddleRight);
            _totalsPanel.Controls.AddRange(new Control[]
            {
                _lblTienHangVal, _lblGiamGiaPct, _lblGiamGiaVal, _lblExtraVal, _lblTongCongVal
            });

            _lineActionBar.BackColor = TouchPalette.LineActionOverlayBack;
            SetupLeftBtn(_btnLinePlus, TouchPalette.SuccessButtonBack);
            SetupLeftBtn(_btnLineMinus, TouchPalette.WarningButtonBack);
            SetupLeftBtn(_btnLineDelete, TouchPalette.DangerButtonBack);
            SetupLeftBtn(_btnLineMore, TouchPalette.PrimaryButtonBack);
            _lineActionBar.Controls.AddRange(new Control[]
            {
                _btnLinePlus, _btnLineMinus, _btnLineDelete, _btnLineMore
            });

            _billCol.Controls.AddRange(new Control[] { _billHeader, _lineGrid, _totalsPanel, _lineActionBar });
            _lineActionBar.BringToFront();

            _groupCol.BackColor = TouchPalette.MapBackground;
            _groupGrid.SurfaceBackColor = TouchPalette.MapBackground;
            _groupGrid.SelectedBorderColor = TouchPalette.SelectedOnLightBorder;
            _groupGrid.CellGap = 4;
            _groupGrid.EmptyText = "Chưa có nhóm";
            SetupLeftBtn(_btnSearch, TouchPalette.OrderSearchBack);
            _groupCol.Controls.Add(_groupGrid);
            _groupCol.Controls.Add(_btnSearch);

            _itemCol.BackColor = TouchPalette.MapBackground;
            _itemGrid.SurfaceBackColor = TouchPalette.MapBackground;
            _itemGrid.CellGap = 4;
            _itemGrid.EmptyText = "Không có mặt hàng nào.";
            _itemCol.Controls.Add(_itemGrid);

            Controls.AddRange(new Control[] { _leftCol, _billCol, _groupCol, _itemCol });
            Touch3DSurface.AttachBillFrameStyle(
                _billHeader,
                _lineGrid,
                _totalsPanel,
                _lblTienHangVal, _lblGiamGiaPct, _lblGiamGiaVal, _lblExtraVal, _lblTongCongVal);
        }

        private static void SetupPillLabel(Label l, Color back, Font font, ContentAlignment align)
        {
            l.Font = font;
            l.ForeColor = TouchPalette.TextLight;
            l.BackColor = back;
            l.TextAlign = align;
            l.Padding = new Padding(4, 0, 4, 0);
            l.AutoEllipsis = true;
        }

        private void SetupLeftBtn(TouchButton btn, Color fill)
        {
            btn.Font = _btnFont;
            btn.FillColor = fill;
            btn.ForeColor = TouchPalette.TextLight;
            btn.MultiLine = true;
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w < 400 || h < 300)
                return;

            float s = DeviceDpi / 96f;
            int pad = Math.Max(3, (int)(4 * s));
            int gap = Math.Max(3, (int)(4 * s));

            // Tỉ lệ ngang theo ảnh gốc: cột nút ~7%, hóa đơn ~22%, cột nhóm ~9%, lưới món ~62%
            int leftW = Math.Max((int)(92 * s), w * 7 / 100);
            int billW = Math.Max((int)(280 * s), w * 22 / 100);
            int groupW = Math.Max((int)(116 * s), w * 9 / 100);
            int itemW = Math.Max(200, w - leftW - billW - groupW);

            _leftCol.SetBounds(0, 0, leftW, h);
            _billCol.SetBounds(leftW, 0, billW, h);
            _groupCol.SetBounds(leftW + billW, 0, groupW, h);
            _itemCol.SetBounds(leftW + billW + groupW, 0, itemW, h);

            LayoutLeftButtons(leftW, h, pad, gap, s);
            LayoutBillColumn(billW, h, pad, gap, s);
            LayoutGroupColumn(groupW, h, pad, gap, s);
            _itemGrid.SetBounds(pad, pad, Math.Max(60, itemW - pad * 2), Math.Max(60, h - pad * 2));
        }

        private void LayoutLeftButtons(int colW, int colH, int pad, int gap, float s)
        {
            int bw = Math.Max(56, colW - pad * 2);
            var bottomButtons = new List<TouchButton>();
            bool showCheck = ShowCheckItemsButton;
            _btnCheckItems.Visible = showCheck;
            if (showCheck)
                bottomButtons.Add(_btnCheckItems);
            bottomButtons.Add(_btnDiscount);
            bottomButtons.Add(_btnMoveTable);
            bottomButtons.Add(_btnMergeTable);
            bottomButtons.Add(_btnSplitTable);
            bottomButtons.Add(_btnKitchen);
            if (_canViewPrice)
                bottomButtons.Add(_btnPay);
            bottomButtons.Add(_btnClose);

            int totalBtns = 1 + bottomButtons.Count;
            int maxBtnH = Math.Max(42, (colH - pad * 2 - gap * (totalBtns + 1)) / totalBtns);
            int btnH = Math.Min(Math.Max(48, (int)(56 * s)), maxBtnH);

            _btnCancelBill.SetBounds(pad, pad, bw, btnH);

            int y = colH - pad - btnH;
            for (int i = bottomButtons.Count - 1; i >= 0; i--)
            {
                bottomButtons[i].SetBounds(pad, y, bw, btnH);
                y -= btnH + gap;
            }
        }

        private void LayoutBillColumn(int colW, int colH, int pad, int gap, float s)
        {
            int rowH = Math.Max(24, (int)(26 * s));
            int headerH = rowH * 3 + gap * 2 + pad * 2;
            _billHeader.SetBounds(0, 0, colW, headerH);
            _lineActionBar.SetBounds(0, 0, colW, headerH);
            LayoutLineActionBar(colW, headerH, pad, gap);
            int innerW = Math.Max(80, colW - pad * 2);

            int y = pad;
            int dateW = innerW * 52 / 100;
            _lblDate.SetBounds(pad, y, dateW, rowH);
            _lblBillNo.SetBounds(pad + dateW, y, innerW - dateW, rowH);
            y += rowH + gap;

            int tableW = innerW * 48 / 100;
            int guestCapW = Math.Max((int)(72 * s), innerW * 30 / 100);
            int guestValW = Math.Max(34, innerW - tableW - guestCapW);
            _lblTable.SetBounds(pad, y, tableW, rowH);
            _lblGuestsCap.SetBounds(pad + tableW, y, guestCapW, rowH);
            _lblGuestsVal.SetBounds(pad + tableW + guestCapW, y, guestValW, rowH);
            y += rowH + gap;

            int custCapW = Math.Max((int)(90 * s), innerW * 36 / 100);
            _lblCustomerCap.SetBounds(pad, y, custCapW, rowH);
            _lblCustomerVal.SetBounds(pad + custCapW, y, Math.Max(40, innerW - custCapW), rowH);

            bool hasExtra = _bill != null && (_bill.PhiDichVu != 0m || _bill.TienThue != 0m);
            _lblExtraCap.Visible = hasExtra;
            _lblExtraVal.Visible = hasExtra;

            int totRowH = Math.Max(26, (int)(28 * s));
            int bigRowH = Math.Max(32, (int)(36 * s));
            int rowCount = hasExtra ? 4 : 3;
            int totalsH = _canViewPrice ? (totRowH * (rowCount - 1) + bigRowH + gap * (rowCount - 1) + pad * 2) : 0;

            int lineH = Math.Max(80, colH - headerH - totalsH);
            _lineGrid.SetBounds(0, headerH, colW, lineH);

            if (_canViewPrice)
            {
                _totalsPanel.SetBounds(0, colH - totalsH, colW, totalsH);
                int ty = pad;
                int capW = Math.Max((int)(90 * s), innerW * 36 / 100);
                int rightAreaW = Math.Max(80, innerW - capW - gap);
                int pctW = Math.Max(40, rightAreaW * 32 / 100);
                int valW = Math.Max(48, rightAreaW - pctW - gap);

                _lblTienHangCap.SetBounds(pad, ty, capW, totRowH);
                _lblTienHangVal.SetBounds(pad + capW + gap, ty, rightAreaW, totRowH);
                ty += totRowH + gap;

                _lblGiamGiaCap.SetBounds(pad, ty, capW, totRowH);
                _lblGiamGiaPct.SetBounds(pad + capW + gap, ty, pctW, totRowH);
                _lblGiamGiaVal.SetBounds(pad + capW + gap + pctW + gap, ty, valW, totRowH);
                ty += totRowH + gap;

                if (hasExtra)
                {
                    _lblExtraCap.SetBounds(pad, ty, capW, totRowH);
                    _lblExtraVal.SetBounds(pad + capW + gap, ty, rightAreaW, totRowH);
                    ty += totRowH + gap;
                }

                _lblTongCongCap.SetBounds(pad, ty, capW, bigRowH);
                _lblTongCongVal.SetBounds(pad + capW + gap, ty, rightAreaW, bigRowH);
            }
        }

        private void LayoutLineActionBar(int barW, int barH, int pad, int gap)
        {
            TouchButton[] btns = { _btnLinePlus, _btnLineMinus, _btnLineDelete, _btnLineMore };
            int availW = Math.Max(80, barW - pad * 2 - gap * (btns.Length - 1));
            int bh = Math.Max(36, barH - pad * 2);
            float bw = availW / (float)btns.Length;
            for (int i = 0; i < btns.Length; i++)
            {
                int x1 = pad + (int)Math.Round(i * (bw + gap));
                int x2 = i == btns.Length - 1 ? barW - pad : pad + (int)Math.Round(i * (bw + gap) + bw);
                btns[i].SetBounds(x1, pad, Math.Max(20, x2 - x1), bh);
            }
        }

        private void LayoutGroupColumn(int colW, int colH, int pad, int gap, float s)
        {
            int btnH = Math.Max(46, (int)(56 * s));
            int bw = Math.Max(60, colW - pad * 2);
            _btnSearch.SetBounds(pad, colH - pad - btnH, bw, btnH);
            _groupGrid.SetBounds(pad, pad, bw, Math.Max(80, _btnSearch.Top - pad - gap));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                StopAndUnlock();
                _service.TableHoldLost -= OnTableHoldLost;
                SharedShopUi.Reconnected -= OnReconnected;
                _lockRenewTimer.Dispose();
                _btnFont.Dispose();
                _headerBoldFont.Dispose();
                _totalCapFont.Dispose();
                _totalValFont.Dispose();
                _totalBigFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
