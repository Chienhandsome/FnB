using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Hộp "Kiểm đồ" (trả đồ) cảm ứng trên màn gọi món:
    /// - Liệt kê các nhóm mặt hàng đã gọi (từ ReturnItemRules.BuildReturnableGroups): Tên hàng, Đơn giá, % giảm, SL đã gọi, SL trả.
    /// - Không dùng thanh cuộn Windows (dùng TouchPagedGrid).
    /// - Chạm một dòng mở bàn phím số tiêu đề "NHẬP SỐ LƯỢNG TRẢ", tối đa bằng SL đã gọi.
    /// - Nút THỰC HIỆN và HỦY BỎ.
    /// Hỗ trợ IScreenPreview cho id "cam-ung-kiem-do" và hook không chặn cho selftest.
    /// </summary>
    internal sealed class TouchReturnItemsDialog : BaseForm, IScreenPreview
    {
        public const int DefaultRows = 7;

        internal static Func<string, List<ReturnableItemRow>, List<ReturnableItemRow>> PromptOverrideForTest { get; set; }

        private static readonly float[] ColWeights = { 38f, 18f, 12f, 16f, 16f };
        private static readonly bool[] ColRightAlign = { false, true, true, true, true };
        private static readonly string[] ColHeaders = { "TÊN HÀNG", "ĐƠN GIÁ", "GIẢM %", "SL ĐÃ GỌI", "SL TRẢ" };

        private readonly List<ReturnableItemRow> _rows;
        private readonly bool _canViewPrice;
        private readonly bool _built;

        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label();
        private readonly Label _lblHint = new Label();
        private readonly Panel _listPanel = new Panel();
        private readonly Panel _tableHeader = new Panel();
        private readonly TouchPagedGrid _itemGrid = new TouchPagedGrid(1, DefaultRows, 0f);
        private readonly Label _lblStatus = new Label();
        private readonly TouchButton _btnApply = new TouchButton { Text = "THỰC HIỆN" };
        private readonly TouchButton _btnCancel = new TouchButton { Text = "HỦY BỎ" };

        private readonly Font _titleFont;
        private readonly Font _hintFont;
        private readonly Font _tableHeaderFont;
        private readonly Font _statusFont;
        private readonly Font _btnFont;

        public List<ReturnableItemRow> ConfirmedReturns { get; private set; }
        internal bool SuppressPopup { get; set; }
        internal string LastWarningForTest { get; private set; }

        internal Label TitleLabelForTest { get { return _lblTitle; } }
        internal Label StatusLabelForTest { get { return _lblStatus; } }
        internal TouchPagedGrid ItemGridForTest { get { return _itemGrid; } }
        internal TouchButton ApplyButtonForTest { get { return _btnApply; } }
        internal TouchButton CancelButtonForTest { get { return _btnCancel; } }
        internal IList<ReturnableItemRow> RowsForTest { get { return _rows; } }

        public TouchReturnItemsDialog(string billName, string tableName, List<ReturnableItemRow> items, bool canViewPrice)
        {
            _rows = items ?? new List<ReturnableItemRow>();
            _canViewPrice = canViewPrice;
            ConfirmedReturns = new List<ReturnableItemRow>();

            Text = "KIỂM ĐỒ";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.OrderBackground;

            float s = DeviceDpi / 96f;
            Size = new Size(Math.Min(1366, (int)(1080 * s)), Math.Min(720, (int)(640 * s)));

            _titleFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);
            _hintFont = TouchPalette.CreateBodyFont(0f, FontStyle.Regular);
            _tableHeaderFont = TouchPalette.CreateHeadingFont(-0.5f, FontStyle.Bold);
            _statusFont = TouchPalette.CreateHeadingFont(0f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(1.5f, FontStyle.Bold);

            BuildControls(billName, tableName);
            _built = true;
            RenderRows(true);
            PerformLayout();
        }

        public static List<ReturnableItemRow> Ask(
            IWin32Window owner,
            string billName,
            string tableName,
            List<ReturnableItemRow> items,
            bool canViewPrice,
            bool suppressPopup = false)
        {
            if (PromptOverrideForTest != null)
                return PromptOverrideForTest(billName, items);
            if (suppressPopup || items == null)
                return null;
            using (var dlg = new TouchReturnItemsDialog(billName, tableName, items, canViewPrice))
            {
                dlg.WindowState = FormWindowState.Maximized;
                return dlg.ShowDialog(owner) == DialogResult.OK ? dlg.ConfirmedReturns : null;
            }
        }

        public static TouchReturnItemsDialog CreateForPreview(UserSession session)
        {
            string billName = "HD0001";
            string tableName = "Bàn 01";
            List<ReturnableItemRow> items = null;
            bool canViewPrice = true;

            if (session != null)
            {
                var svc = new TableService(session);
                canViewPrice = svc.CanViewPrice();
                List<ServiceTableInfo> tables = svc.LoadTables();
                if (tables != null)
                {
                    for (int i = 0; i < tables.Count; i++)
                    {
                        ServiceTableInfo tb = tables[i];
                        if (tb == null || string.IsNullOrEmpty(tb.ActiveBillId))
                            continue;
                        ServiceOrderHeader bill = svc.LoadBill(tb.ActiveBillId);
                        if (bill == null)
                            continue;
                        List<ReturnableItemRow> groups = ReturnItemRules.BuildReturnableGroups(bill.Lines);
                        if (groups.Count > 0)
                        {
                            billName = bill.Name ?? billName;
                            tableName = !string.IsNullOrEmpty(bill.TableName) ? bill.TableName : (tb.Name ?? tableName);
                            items = groups;
                            break;
                        }
                    }
                }
            }

            if (items == null || items.Count == 0)
            {
                items = new List<ReturnableItemRow>
                {
                    new ReturnableItemRow { GroupKey = "p1", ItemName = "Trà đào cam sả", UnitName = "Ly", UnitPrice = 38000m, DiscountRate = 0m, OrderQty = 4m, UsedQty = 3m, ReturnQty = 1m },
                    new ReturnableItemRow { GroupKey = "p2", ItemName = "Cà phê sữa đá", UnitName = "Ly", UnitPrice = 32000m, DiscountRate = 10m, OrderQty = 3m, UsedQty = 3m, ReturnQty = 0m },
                    new ReturnableItemRow { GroupKey = "p3", ItemName = "Phở bò đặc biệt", UnitName = "Tô", UnitPrice = 55000m, DiscountRate = 0m, OrderQty = 2m, UsedQty = 2m, ReturnQty = 0m },
                    new ReturnableItemRow { GroupKey = "p4", ItemName = "Combo trà bánh", UnitName = "Phần", UnitPrice = 85000m, DiscountRate = 5m, OrderQty = 2m, UsedQty = 2m, ReturnQty = 0m }
                };
            }

            var dlg = new TouchReturnItemsDialog(billName, tableName, items, canViewPrice);
            dlg.SuppressPopup = true;
            dlg.WindowState = FormWindowState.Normal;
            dlg.Size = new Size(1366, 768);
            dlg.PerformLayout();
            return dlg;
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

        internal int FindRowIndexByProductIdForTest(string productId)
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                if (string.Equals(_rows[i].ProductId, productId, StringComparison.Ordinal))
                    return i;
            }
            return -1;
        }

        private void BuildControls(string billName, string tableName)
        {
            string title = "KIỂM ĐỒ / TRẢ ĐỒ";
            if (!string.IsNullOrWhiteSpace(tableName) && !string.IsNullOrWhiteSpace(billName))
                title = string.Format("KIỂM ĐỒ - BÀN {0} - SỐ {1}", tableName.Trim().ToUpper(), billName.Trim().ToUpper());
            else if (!string.IsNullOrWhiteSpace(billName))
                title = "KIỂM ĐỒ - SỐ " + billName.Trim().ToUpper();

            _header.BackColor = TouchPalette.DarkRedBannerBack;
            _lblTitle.Text = title;
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.DarkRedBannerBack;
            _lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            _lblTitle.AutoEllipsis = true;
            _header.Controls.Add(_lblTitle);

            _lblHint.Text = "Chạm một mặt hàng trong danh sách để nhập số lượng trả lại.";
            _lblHint.Font = _hintFont;
            _lblHint.ForeColor = TouchPalette.TextLight;
            _lblHint.BackColor = TouchPalette.OrderBackground;
            _lblHint.TextAlign = ContentAlignment.MiddleLeft;
            _lblHint.AutoEllipsis = true;

            _listPanel.BackColor = TouchPalette.BillSurface;
            _tableHeader.BackColor = TouchPalette.StatsTableHeaderBack;
            _tableHeader.Paint += PaintTableHeader;

            _itemGrid.SurfaceBackColor = TouchPalette.BillSurface;
            _itemGrid.CellGap = 2;
            _itemGrid.ColumnWeights = ColWeights;
            _itemGrid.ColumnRightAlign = ColRightAlign;
            _itemGrid.EmptyText = SalesManageConstants.NoReturnableItems;
            _itemGrid.TileTapped += OnItemRowTapped;

            _listPanel.Controls.Add(_tableHeader);
            _listPanel.Controls.Add(_itemGrid);

            _lblStatus.Font = _statusFont;
            _lblStatus.ForeColor = TouchPalette.TextLight;
            _lblStatus.BackColor = TouchPalette.OrderBackground;
            _lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            _lblStatus.AutoEllipsis = true;

            StyleButton(_btnApply, TouchPalette.LineEditPlusBack);
            _btnApply.Click += delegate { AcceptReturns(); };

            StyleButton(_btnCancel, TouchPalette.LineEditCancelBack);
            _btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            Controls.AddRange(new Control[]
            {
                _header, _lblHint, _listPanel, _lblStatus, _btnApply, _btnCancel
            });
        }

        private void StyleButton(TouchButton btn, Color fill)
        {
            btn.Font = _btnFont;
            btn.FillColor = fill;
            btn.ForeColor = TouchPalette.TextLight;
            btn.BorderColor = TouchPalette.ButtonLightBorder;
            btn.CornerRadius = 8;
        }

        private void PaintTableHeader(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(TouchPalette.StatsTableHeaderBack);
            float s = DeviceDpi / 96f;
            int outerPad = Math.Max(2, (int)(3 * s));
            int pad = Math.Max(4, (int)(6 * s));

            float totalW = 0f;
            for (int i = 0; i < ColWeights.Length; i++)
                totalW += ColWeights[i];

            int rowW = Math.Max(20, _tableHeader.ClientSize.Width - outerPad * 2);
            int h = _tableHeader.ClientSize.Height;
            float x = outerPad;
            for (int i = 0; i < ColHeaders.Length; i++)
            {
                int cw = i == ColHeaders.Length - 1
                    ? Math.Max(10, outerPad + rowW - (int)Math.Round(x))
                    : Math.Max(10, (int)Math.Round(rowW * (ColWeights[i] / totalW)));
                var r = new Rectangle((int)Math.Round(x) + pad, 0, Math.Max(4, cw - pad * 2), h);
                TextFormatFlags flags = (ColRightAlign[i] ? TextFormatFlags.Right : TextFormatFlags.Left)
                    | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
                TextRenderer.DrawText(g, ColHeaders[i], _tableHeaderFont, r, TouchPalette.TextLight, flags);
                x += cw;
            }
        }

        private void RenderRows(bool resetPage)
        {
            var tiles = new List<TouchGridTile>(_rows.Count);
            int markedCount = 0;
            decimal totalReturnQty = 0m;

            for (int i = 0; i < _rows.Count; i++)
            {
                ReturnableItemRow row = _rows[i];
                bool hasReturn = row.ReturnQty > 0m;
                if (hasReturn)
                {
                    markedCount++;
                    totalReturnQty += row.ReturnQty;
                }

                string priceCell = _canViewPrice ? NumberInput.FormatForDisplay(row.UnitPrice, 2, true) : "";
                string discCell = _canViewPrice ? NumberInput.FormatForDisplay(row.DiscountRate, 2, true) : "";
                string orderCell = NumberInput.FormatForDisplay(row.OrderQty, 2, true);
                string returnCell = NumberInput.FormatForDisplay(row.ReturnQty, 2, true);

                tiles.Add(new TouchGridTile
                {
                    Tag = row,
                    IsSelected = hasReturn,
                    ForeColor = hasReturn ? TouchPalette.TotalHighlightFore : TouchPalette.TextDark,
                    Cells = new[]
                    {
                        row.ItemName ?? "",
                        priceCell,
                        discCell,
                        orderCell,
                        returnCell
                    }
                });
            }

            _itemGrid.SetItems(tiles, resetPage);
            _lblStatus.ForeColor = TouchPalette.TextLight;
            _lblStatus.Text = markedCount > 0
                ? string.Format("Đã chọn trả: {0} mặt hàng (tổng SL: {1})",
                    markedCount, NumberInput.FormatForDisplay(totalReturnQty, 2, true))
                : "Chưa chọn mặt hàng nào để trả.";
        }

        private void OnItemRowTapped(object sender, TouchTileTapEventArgs e)
        {
            var row = e.Tile != null ? e.Tile.Tag as ReturnableItemRow : null;
            if (row == null)
                return;

            string orderText = NumberInput.FormatForDisplay(row.OrderQty, 2, true);
            decimal? entered = TouchNumpadDialog.Ask(this, new TouchNumpadRequest
            {
                Title = "NHẬP SỐ LƯỢNG TRẢ",
                Subtitle = (row.ItemName ?? "") + " (SL gọi: " + orderText + ")",
                InitialValue = row.ReturnQty,
                MinValue = 0m,
                MaxValue = Math.Max(99999m, row.OrderQty),
                AllowDecimal = true,
                DecimalPlaces = 2
            }, SuppressPopup);

            if (!entered.HasValue)
                return;

            if (entered.Value < 0m)
            {
                Warn("Số lượng trả lại không hợp lệ.");
                return;
            }

            if (entered.Value > row.OrderQty)
            {
                Warn(ReturnItemRules.FormatReturnQtyExceeded(entered.Value, row.OrderQty));
                return;
            }

            ReturnItemRules.ApplyReturnQty(row, entered.Value);
            RenderRows(false);
        }

        private void AcceptReturns()
        {
            ConfirmedReturns.Clear();
            for (int i = 0; i < _rows.Count; i++)
            {
                if (_rows[i].ReturnQty > 0m)
                    ConfirmedReturns.Add(_rows[i]);
            }
            if (ConfirmedReturns.Count == 0)
            {
                Warn("Mời bạn nhập số lượng trả lại lớn hơn 0 cho ít nhất một mặt hàng.");
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        }

        private void Warn(string message)
        {
            LastWarningForTest = message;
            _lblStatus.ForeColor = TouchPalette.LoginErrorFore;
            _lblStatus.Text = message ?? "";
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
            if (!_built || w < 360 || h < 280)
                return;

            float s = DeviceDpi / 96f;
            int pad = Math.Max(8, (int)(10 * s));
            int gap = Math.Max(6, (int)(8 * s));
            int innerW = Math.Max(200, w - pad * 2);

            int headerH = Math.Max(42, Math.Min((int)(52 * s), h * 8 / 100));
            _header.SetBounds(pad, pad, innerW, headerH);
            _lblTitle.SetBounds(pad, 0, Math.Max(40, innerW - pad * 2), headerH);

            int hintH = Math.Max(24, (int)(26 * s));
            _lblHint.SetBounds(pad, _header.Bottom + gap, innerW, hintH);

            int btnH = Math.Max(48, (int)(54 * s));
            int btnW = Math.Max(160, Math.Min((int)(200 * s), (innerW - gap * 2) / 3));
            int btnY = h - pad - btnH;
            int cancelX = w - pad - btnW;
            int applyX = cancelX - gap - btnW;

            _btnApply.SetBounds(applyX, btnY, btnW, btnH);
            _btnCancel.SetBounds(cancelX, btnY, btnW, btnH);
            _lblStatus.SetBounds(pad, btnY, Math.Max(100, applyX - pad - gap), btnH);

            int listTop = _lblHint.Bottom + gap;
            int listH = Math.Max(120, btnY - listTop - gap);
            _listPanel.SetBounds(pad, listTop, innerW, listH);

            int th = Math.Max(32, (int)(36 * s));
            _tableHeader.SetBounds(0, 0, innerW, th);
            _itemGrid.SetBounds(0, th, innerW, Math.Max(60, listH - th));
            _tableHeader.Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(TouchPalette.ButtonLightBorder, 2f))
                e.Graphics.DrawRectangle(pen, 1, 1, ClientSize.Width - 2, ClientSize.Height - 2);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _hintFont.Dispose();
                _tableHeaderFont.Dispose();
                _statusFont.Dispose();
                _btnFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
