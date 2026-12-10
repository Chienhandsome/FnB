using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Touch
{
    internal enum TouchStatsTab
    {
        Bills = 0,
        CashFlows = 1,
        Items = 2
    }

    /// <summary>
    /// Màn Thống kê cảm ứng (POS cảm ứng mốc 2, đúng bố cục và màu gốc goc-thong-ke.jpg):
    /// - Thanh tiêu đề "THỐNG KÊ - TÀI KHOẢN: &lt;TÊN ĐĂNG NHẬP IN HOA&gt;" và ô chọn NGÀY bên phải.
    /// - 9 ô tổng: TIỀN MẶT, CHUYỂN KHOẢN, TRỪ TÍCH LŨY, VOUCHER, THU CHI, ATM, THẺ TRẢ TRƯỚC, CÔNG NỢ, TỔNG.
    /// - 3 tab: HÓA ĐƠN (lưới 2x8 + khung chi tiết bên phải), THU CHI, MẶT HÀNG (ẩn khung chi tiết, danh sách rộng hết).
    /// - Đáy: IN BÁO CÁO KẾT CA, IN LẠI (chỉ bật khi chọn hóa đơn; đổi ngày tắt lại), THOÁT.
    /// Phần nạp dữ liệu, sự kiện tab/chọn hóa đơn/đổi ngày/in nằm ở TouchStatsForm.Actions.cs.
    /// </summary>
    internal sealed partial class TouchStatsForm : BaseForm, IScreenPreview
    {
        public const int BillGridColumns = 2;
        public const int BillGridRows = 8;
        public const int TableGridRows = 8;
        public const int DetailLineRows = 8;

        internal static Action<UserSession> PromptOverrideForTest { get; set; }

        private static readonly float[] CashFlowColWeights = { 14f, 22f, 34f, 15f, 15f };
        private static readonly bool[] CashFlowColRight = { false, false, false, true, true };
        private static readonly string[] CashFlowColHeaders = { "SỐ PHIẾU", "ĐỐI TƯỢNG", "DIỄN GIẢI", "THU", "CHI" };

        private static readonly float[] ItemColWeights = { 12f, 32f, 10f, 10f, 13f, 8f, 15f };
        private static readonly bool[] ItemColRight = { false, false, false, true, true, true, true };
        private static readonly string[] ItemColHeaders = { "MÃ HÀNG", "TÊN HÀNG", "ĐVT", "SL", "ĐƠN GIÁ", "GIẢM %", "THÀNH TIỀN" };

        private readonly UserSession _session;
        private readonly TouchStatsService _statsService;
        private readonly TableService _tableService;
        private readonly ServiceInvoicePrintCoordinator _invoicePrintCoordinator = new ServiceInvoicePrintCoordinator();
        private readonly ShiftClosingPrintCoordinator _shiftPrintCoordinator = new ShiftClosingPrintCoordinator();
        private readonly bool _canViewPrice;
        private readonly bool _built;

        // Thanh tiêu đề
        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label();
        private readonly Label _lblDateCap = new Label { Text = "NGÀY" };
        private readonly TouchButton _btnDate = new TouchButton();

        // 9 ô tổng
        private readonly Label _lblCapTienMat = new Label { Text = "TIỀN MẶT" };
        private readonly Label _lblValTienMat = new Label();
        private readonly Label _lblCapChuyenKhoan = new Label { Text = "CHUYỂN KHOẢN" };
        private readonly Label _lblValChuyenKhoan = new Label();
        private readonly Label _lblCapTruTichLuy = new Label { Text = "TRỪ TÍCH LŨY" };
        private readonly Label _lblValTruTichLuy = new Label();
        private readonly Label _lblCapVoucher = new Label { Text = "VOUCHER" };
        private readonly Label _lblValVoucher = new Label();
        private readonly Label _lblCapThuChi = new Label { Text = "THU CHI" };
        private readonly Label _lblValThuChi = new Label();
        private readonly Label _lblCapAtm = new Label { Text = "ATM" };
        private readonly Label _lblValAtm = new Label();
        private readonly Label _lblCapTheTraTruoc = new Label { Text = "THẺ TRẢ TRƯỚC" };
        private readonly Label _lblValTheTraTruoc = new Label();
        private readonly Label _lblCapCongNo = new Label { Text = "CÔNG NỢ" };
        private readonly Label _lblValCongNo = new Label();
        private readonly Label _lblCapTong = new Label { Text = "TỔNG" };
        private readonly Label _lblValTong = new Label();

        // 3 tab
        private readonly TouchButton _btnTabBills = new TouchButton { Text = "HÓA ĐƠN" };
        private readonly TouchButton _btnTabCashFlow = new TouchButton { Text = "THU CHI" };
        private readonly TouchButton _btnTabItems = new TouchButton { Text = "MẶT HÀNG" };

        // Khung danh sách bên trái
        private readonly Panel _listPanel = new Panel();
        private readonly Panel _tableHeader = new Panel { Visible = false };
        private readonly TouchPagedGrid _listGrid = new TouchPagedGrid(BillGridColumns, BillGridRows, -0.5f);

        // Khung chi tiết hóa đơn bên phải (chỉ hiện ở tab HÓA ĐƠN)
        private readonly Panel _detailPanel = new Panel();
        private readonly Panel _detailHeader = new Panel();
        private readonly Label _lblDetailNo = new Label();
        private readonly Label _lblDetailGuests = new Label();
        private readonly Label _lblDetailTime = new Label();
        private readonly Label _lblDetailTable = new Label();
        private readonly TouchPagedGrid _detailLineGrid = new TouchPagedGrid(1, DetailLineRows, -1.2f);
        private readonly Panel _detailFooter = new Panel();
        private readonly Label _lblDetailTotal = new Label();

        // Đáy
        private readonly TouchButton _btnPrintReport = new TouchButton { Text = "IN BÁO CÁO KẾT CA" };
        private readonly TouchButton _btnReprint = new TouchButton { Text = "IN LẠI", Enabled = false };
        private readonly TouchButton _btnExit = new TouchButton { Text = "THOÁT" };

        private readonly Font _titleFont;
        private readonly Font _dateFont;
        private readonly Font _sumCapFont;
        private readonly Font _sumValFont;
        private readonly Font _tabFont;
        private readonly Font _tableHeaderFont;
        private readonly Font _detailMetaFont;
        private readonly Font _detailTotalFont;
        private readonly Font _bottomBtnFont;

        private DateTime _serverDate;
        private DateTime _selectedDate;
        private TouchStatsTab _activeTab = TouchStatsTab.Bills;
        private TouchStatsData _data = new TouchStatsData();
        private TouchStatsBillRow _selectedBill;
        private List<ServiceOrderLine> _selectedBillLines = new List<ServiceOrderLine>();

        public TouchStatsForm(UserSession session)
        {
            if (session == null)
                throw new ArgumentNullException("session");
            _session = session;
            _statsService = new TouchStatsService(session);
            _tableService = new TableService(session);
            _canViewPrice = _statsService.CanViewPrice();

            Text = "KAZUKO F&B - Thống kê cảm ứng";
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.StatsBackground;

            _titleFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);
            _dateFont = TouchPalette.CreateHeadingFont(1f, FontStyle.Bold);
            _sumCapFont = TouchPalette.CreateHeadingFont(-1.5f, FontStyle.Bold);
            _sumValFont = TouchPalette.CreateHeadingFont(-0.5f, FontStyle.Bold);
            _tabFont = TouchPalette.CreateHeadingFont(0.5f, FontStyle.Bold);
            _tableHeaderFont = TouchPalette.CreateHeadingFont(-1.5f, FontStyle.Bold);
            _detailMetaFont = TouchPalette.CreateHeadingFont(-1.5f, FontStyle.Bold);
            _detailTotalFont = TouchPalette.CreateHeadingFont(5f, FontStyle.Bold);
            _bottomBtnFont = TouchPalette.CreateHeadingFont(0.5f, FontStyle.Bold);

            _serverDate = _statsService.GetServerDate();
            _selectedDate = _serverDate;

            BuildControls();
            WireEvents();
            _built = true;

            ReloadForDate(_selectedDate);
            PerformLayout();
        }

        public static TouchStatsForm CreateForPreview(UserSession session)
        {
            var form = new TouchStatsForm(session);
            form.SuppressPopup = true;
            form.WindowState = FormWindowState.Normal;
            form.Size = new Size(1366, 768);
            form.PerformLayout();
            return form;
        }

        public void Preview(string option)
        {
            Size sz;
            if (TouchModeRunner.ParsePreviewSize(option, out sz))
            {
                WindowState = FormWindowState.Normal;
                Size = sz;
                PerformLayout();
            }
        }

        private void BuildControls()
        {
            _header.BackColor = TouchPalette.StatsBackground;
            _header.Paint += PaintHeaderBar;

            string accountUpper = (_session.UserName ?? _session.DisplayName ?? "").Trim().ToUpperInvariant();
            _lblTitle.Text = "THỐNG KÊ - TÀI KHOẢN: " + accountUpper;
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.StatsHeaderBack;
            _lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            _lblTitle.AutoEllipsis = true;

            _lblDateCap.Font = _sumCapFont;
            _lblDateCap.ForeColor = TouchPalette.TextLight;
            _lblDateCap.BackColor = TouchPalette.StatsHeaderBack;
            _lblDateCap.TextAlign = ContentAlignment.MiddleRight;

            _btnDate.Font = _dateFont;
            _btnDate.FillColor = TouchPalette.StatsPillBack;
            _btnDate.ForeColor = TouchPalette.TextDark;
            _btnDate.BorderColor = TouchPalette.ButtonLightBorder;
            _btnDate.CornerRadius = 6;
            _header.Controls.AddRange(new Control[] { _lblTitle, _lblDateCap, _btnDate });

            Label[] caps =
            {
                _lblCapTienMat, _lblCapChuyenKhoan, _lblCapTruTichLuy, _lblCapVoucher,
                _lblCapThuChi, _lblCapAtm, _lblCapTheTraTruoc, _lblCapCongNo, _lblCapTong
            };
            for (int i = 0; i < caps.Length; i++)
            {
                caps[i].Font = _sumCapFont;
                caps[i].ForeColor = TouchPalette.TextLight;
                caps[i].BackColor = TouchPalette.StatsBackground;
                caps[i].TextAlign = ContentAlignment.MiddleLeft;
                Controls.Add(caps[i]);
            }

            Label[] vals =
            {
                _lblValTienMat, _lblValChuyenKhoan, _lblValTruTichLuy, _lblValVoucher,
                _lblValThuChi, _lblValAtm, _lblValTheTraTruoc, _lblValCongNo, _lblValTong
            };
            for (int i = 0; i < vals.Length; i++)
            {
                SetupSummaryPill(vals[i]);
                Controls.Add(vals[i]);
            }

            SetupTabButton(_btnTabBills);
            SetupTabButton(_btnTabCashFlow);
            SetupTabButton(_btnTabItems);

            _listPanel.BackColor = TouchPalette.StatsListSurface;
            _tableHeader.BackColor = TouchPalette.StatsTableHeaderBack;
            _tableHeader.Paint += PaintTableHeader;
            _listGrid.SurfaceBackColor = TouchPalette.StatsListSurface;
            _listGrid.CellGap = 5;
            _listPanel.Controls.Add(_tableHeader);
            _listPanel.Controls.Add(_listGrid);

            _detailPanel.BackColor = TouchPalette.BillSurface;
            _detailHeader.BackColor = TouchPalette.BillSurface;
            _detailHeader.Paint += PaintDetailHeaderLine;
            foreach (Label l in new[] { _lblDetailNo, _lblDetailGuests, _lblDetailTime, _lblDetailTable })
            {
                l.Font = _detailMetaFont;
                l.ForeColor = TouchPalette.TextDark;
                l.BackColor = TouchPalette.BillSurface;
                l.AutoEllipsis = true;
                _detailHeader.Controls.Add(l);
            }
            _lblDetailNo.TextAlign = ContentAlignment.MiddleLeft;
            _lblDetailGuests.TextAlign = ContentAlignment.MiddleRight;
            _lblDetailTime.TextAlign = ContentAlignment.MiddleLeft;
            _lblDetailTable.TextAlign = ContentAlignment.MiddleRight;

            _detailLineGrid.SurfaceBackColor = TouchPalette.BillSurface;
            _detailLineGrid.CellGap = 1;
            _detailLineGrid.EmptyText = "Chọn một hóa đơn để xem chi tiết.";

            _detailFooter.BackColor = TouchPalette.BillSurface;
            _detailFooter.Paint += PaintDetailFooterLine;
            _lblDetailTotal.Font = _detailTotalFont;
            _lblDetailTotal.ForeColor = TouchPalette.TotalHighlightFore;
            _lblDetailTotal.BackColor = TouchPalette.BillSurface;
            _lblDetailTotal.TextAlign = ContentAlignment.MiddleRight;
            _lblDetailTotal.AutoEllipsis = true;
            _detailFooter.Controls.Add(_lblDetailTotal);

            _detailPanel.Controls.AddRange(new Control[] { _detailHeader, _detailLineGrid, _detailFooter });

            SetupBottomBtn(_btnPrintReport, TouchPalette.StatsPrintReportBack);
            SetupBottomBtn(_btnReprint, TouchPalette.StatsReprintBack);
            SetupBottomBtn(_btnExit, TouchPalette.StatsExitBack);

            Controls.AddRange(new Control[]
            {
                _header, _btnTabBills, _btnTabCashFlow, _btnTabItems,
                _listPanel, _detailPanel, _btnPrintReport, _btnReprint, _btnExit
            });
        }

        private void SetupSummaryPill(Label lbl)
        {
            lbl.Font = _sumValFont;
            lbl.ForeColor = TouchPalette.StatsPillFore;
            lbl.BackColor = TouchPalette.StatsPillBack;
            lbl.TextAlign = ContentAlignment.MiddleCenter;
            lbl.AutoEllipsis = true;
        }

        private void SetupTabButton(TouchButton btn)
        {
            btn.Font = _tabFont;
            btn.ForeColor = TouchPalette.TextLight;
            btn.BorderColor = TouchPalette.ButtonLightBorder;
            btn.CornerRadius = 6;
        }

        private void SetupBottomBtn(TouchButton btn, Color fill)
        {
            btn.Font = _bottomBtnFont;
            btn.FillColor = fill;
            btn.ForeColor = TouchPalette.TextLight;
            btn.BorderColor = TouchPalette.ButtonLightBorder;
            btn.CornerRadius = 8;
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (!_built || w < 480 || h < 360)
                return;

            float s = DeviceDpi / 96f;
            int pad = Math.Max(6, (int)(8 * s));
            int gap = Math.Max(5, (int)(6 * s));
            int innerW = w - pad * 2;

            // 1. Thanh tiêu đề
            int headerH = Math.Max(38, (int)(44 * s));
            _header.SetBounds(pad, pad, innerW, headerH);
            int dateBtnW = Math.Max(116, (int)(136 * s));
            int dateCapW = Math.Max(48, (int)(56 * s));
            int dateInset = Math.Max(4, (int)(5 * s));
            _btnDate.SetBounds(innerW - dateBtnW - dateInset, dateInset, dateBtnW, headerH - dateInset * 2);
            _lblDateCap.SetBounds(_btnDate.Left - dateCapW - gap, dateInset, dateCapW, headerH - dateInset * 2);
            _lblTitle.SetBounds(dateInset, dateInset, Math.Max(120, _lblDateCap.Left - dateInset * 2), headerH - dateInset * 2);

            // 2. 3 hàng tổng + tab
            int rowH = Math.Max(26, (int)(30 * s));
            int tabH = Math.Max(34, (int)(38 * s));
            int colGap = Math.Max(8, (int)(10 * s));
            int colW = Math.Max(160, (innerW - colGap * 3) / 4);

            int r1Y = _header.Bottom + gap;
            PlaceSummaryPair(_lblCapTienMat, _lblValTienMat, pad, r1Y, colW, rowH);
            PlaceSummaryPair(_lblCapChuyenKhoan, _lblValChuyenKhoan, pad + (colW + colGap), r1Y, colW, rowH);
            PlaceSummaryPair(_lblCapTruTichLuy, _lblValTruTichLuy, pad + (colW + colGap) * 2, r1Y, colW, rowH);
            PlaceSummaryPair(_lblCapVoucher, _lblValVoucher, pad + (colW + colGap) * 3, r1Y, innerW - (colW + colGap) * 3, rowH);

            int r2Y = r1Y + rowH + gap;
            PlaceSummaryPair(_lblCapThuChi, _lblValThuChi, pad, r2Y, colW, rowH);
            PlaceSummaryPair(_lblCapAtm, _lblValAtm, pad + (colW + colGap), r2Y, colW, rowH);
            PlaceSummaryPair(_lblCapTheTraTruoc, _lblValTheTraTruoc, pad + (colW + colGap) * 2, r2Y, colW, rowH);
            PlaceSummaryPair(_lblCapCongNo, _lblValCongNo, pad + (colW + colGap) * 3, r2Y, innerW - (colW + colGap) * 3, rowH);

            int r3Y = r2Y + rowH + gap;
            int tabW = Math.Max(110, Math.Min((int)(140 * s), (colW * 2 - gap * 2) / 3));
            _btnTabBills.SetBounds(pad, r3Y, tabW, tabH);
            _btnTabCashFlow.SetBounds(_btnTabBills.Right + gap, r3Y, tabW, tabH);
            _btnTabItems.SetBounds(_btnTabCashFlow.Right + gap, r3Y, tabW, tabH);
            PlaceSummaryPair(_lblCapTong, _lblValTong, pad + (colW + colGap) * 3, r3Y + (tabH - rowH) / 2, innerW - (colW + colGap) * 3, rowH);

            // 3. Thanh đáy
            int bottomH = Math.Max(44, (int)(52 * s));
            int bottomY = h - pad - bottomH;
            int reportBtnW = Math.Max(180, (int)(220 * s));
            int reprintBtnW = Math.Max(120, (int)(145 * s));
            int exitBtnW = Math.Max(126, (int)(150 * s));
            _btnPrintReport.SetBounds(pad, bottomY, reportBtnW, bottomH);
            _btnReprint.SetBounds(_btnPrintReport.Right + gap, bottomY, reprintBtnW, bottomH);
            _btnExit.SetBounds(w - pad - exitBtnW, bottomY, exitBtnW, bottomH);

            // 4. Nội dung chính (danh sách + khung chi tiết bên phải khi ở tab HÓA ĐƠN)
            int bodyTop = r3Y + tabH + gap;
            int bodyH = Math.Max(140, bottomY - bodyTop - gap);
            bool showDetail = _activeTab == TouchStatsTab.Bills;
            _detailPanel.Visible = showDetail;

            if (showDetail)
            {
                int detailW = Math.Max((int)(310 * s), innerW * 30 / 100);
                int listW = Math.Max(220, innerW - detailW - gap);
                _listPanel.SetBounds(pad, bodyTop, listW, bodyH);
                _detailPanel.SetBounds(_listPanel.Right + gap, bodyTop, innerW - listW - gap, bodyH);
                LayoutDetailPanel(s);
            }
            else
            {
                _listPanel.SetBounds(pad, bodyTop, innerW, bodyH);
            }

            LayoutListPanel(s);
        }

        private static void PlaceSummaryPair(Label cap, Label val, int x, int y, int colW, int h)
        {
            int capW = Math.Max(60, colW * 48 / 100);
            int valW = Math.Max(50, colW - capW - 4);
            cap.SetBounds(x, y, capW, h);
            val.SetBounds(x + capW + 4, y, valW, h);
        }

        private void LayoutListPanel(float s)
        {
            int lw = _listPanel.ClientSize.Width;
            int lh = _listPanel.ClientSize.Height;
            bool showTableHeader = _activeTab != TouchStatsTab.Bills;
            _tableHeader.Visible = showTableHeader;
            if (showTableHeader)
            {
                int th = Math.Max(28, (int)(32 * s));
                _tableHeader.SetBounds(0, 0, lw, th);
                _listGrid.SetBounds(0, th, lw, Math.Max(40, lh - th));
            }
            else
            {
                _listGrid.SetBounds(0, 0, lw, lh);
            }
        }

        private void LayoutDetailPanel(float s)
        {
            int dw = _detailPanel.ClientSize.Width;
            int dh = _detailPanel.ClientSize.Height;
            int p = Math.Max(6, (int)(8 * s));
            int metaRowH = Math.Max(24, (int)(26 * s));
            int headerH = metaRowH * 2 + p * 2;
            int footerH = Math.Max(38, (int)(44 * s));

            _detailHeader.SetBounds(0, 0, dw, headerH);
            int innerW = Math.Max(80, dw - p * 2);
            int leftW = innerW * 54 / 100;
            int rightW = innerW - leftW;
            _lblDetailNo.SetBounds(p, p, leftW, metaRowH);
            _lblDetailGuests.SetBounds(p + leftW, p, rightW, metaRowH);
            _lblDetailTime.SetBounds(p, p + metaRowH, leftW, metaRowH);
            _lblDetailTable.SetBounds(p + leftW, p + metaRowH, rightW, metaRowH);

            _detailFooter.SetBounds(0, dh - footerH, dw, footerH);
            _lblDetailTotal.SetBounds(p, 3, innerW, footerH - 6);

            _detailLineGrid.SetBounds(0, headerH, dw, Math.Max(40, dh - headerH - footerH));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _dateFont.Dispose();
                _sumCapFont.Dispose();
                _sumValFont.Dispose();
                _tabFont.Dispose();
                _tableHeaderFont.Dispose();
                _detailMetaFont.Dispose();
                _detailTotalFont.Dispose();
                _bottomBtnFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
