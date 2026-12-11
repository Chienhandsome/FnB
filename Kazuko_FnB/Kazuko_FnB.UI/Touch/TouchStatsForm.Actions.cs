using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Touch
{
    internal sealed partial class TouchStatsForm
    {
        internal bool SuppressPopup { get; set; }
        internal string LastWarningForTest { get; private set; }
        internal string LastPrintMessageForTest { get; private set; }
        internal IPrintOutputHandler PrintOutputHandlerForTest { get; set; }
        internal Func<IWin32Window, IList<PrintTemplateRecord>, PrintSelectionResult> PrintTemplatePickerForTest { get; set; }
        internal Func<string, List<PrintTemplateRecord>> PrintTemplateLoaderForTest { get; set; }
        internal IKitchenPrinterStore KitchenPrinterStoreForTest { get; set; }
        internal Func<string, string, UserSession> ReLoginOverrideForTest { get; set; }

        internal DateTime SelectedDateForTest { get { return _selectedDate; } }
        internal TouchStatsTab ActiveTabForTest { get { return _activeTab; } }
        internal TouchStatsData CurrentDataForTest { get { return _data; } }
        internal TouchStatsBillRow SelectedBillForTest { get { return _selectedBill; } }
        internal Label TitleLabelForTest { get { return _lblTitle; } }
        internal TouchButton DateButtonForTest { get { return _btnDate; } }
        internal Label TienMatLabelForTest { get { return _lblValTienMat; } }
        internal Label ChuyenKhoanLabelForTest { get { return _lblValChuyenKhoan; } }
        internal Label TruTichLuyLabelForTest { get { return _lblValTruTichLuy; } }
        internal Label VoucherLabelForTest { get { return _lblValVoucher; } }
        internal Label ThuChiLabelForTest { get { return _lblValThuChi; } }
        internal Label AtmLabelForTest { get { return _lblValAtm; } }
        internal Label TheTraTruocLabelForTest { get { return _lblValTheTraTruoc; } }
        internal Label CongNoLabelForTest { get { return _lblValCongNo; } }
        internal Label TongLabelForTest { get { return _lblValTong; } }
        internal TouchButton BillsTabButtonForTest { get { return _btnTabBills; } }
        internal TouchButton CashFlowTabButtonForTest { get { return _btnTabCashFlow; } }
        internal TouchButton ItemsTabButtonForTest { get { return _btnTabItems; } }
        internal TouchPagedGrid ListGridForTest { get { return _listGrid; } }
        internal Panel ListPanelForTest { get { return _listPanel; } }
        internal Panel DetailPanelForTest { get { return _detailPanel; } }
        internal Label DetailNoLabelForTest { get { return _lblDetailNo; } }
        internal Label DetailGuestsLabelForTest { get { return _lblDetailGuests; } }
        internal Label DetailTimeLabelForTest { get { return _lblDetailTime; } }
        internal Label DetailTableLabelForTest { get { return _lblDetailTable; } }
        internal TouchPagedGrid DetailLineGridForTest { get { return _detailLineGrid; } }
        internal Label DetailTotalLabelForTest { get { return _lblDetailTotal; } }
        internal TouchButton PrintReportButtonForTest { get { return _btnPrintReport; } }
        internal TouchButton ReprintButtonForTest { get { return _btnReprint; } }
        internal TouchButton ExitButtonForTest { get { return _btnExit; } }

        private void WireEvents()
        {
            _btnDate.Click += delegate { DoPickDate(); };
            _btnTabBills.Click += delegate { SwitchTab(TouchStatsTab.Bills); };
            _btnTabCashFlow.Click += delegate { SwitchTab(TouchStatsTab.CashFlows); };
            _btnTabItems.Click += delegate { SwitchTab(TouchStatsTab.Items); };
            _listGrid.TileTapped += OnListTileTapped;
            _btnPrintReport.Click += delegate { DoPrintShiftReport(); };
            _btnReprint.Click += delegate { DoReprintSelectedBill(); };
            _btnExit.Click += delegate { Close(); };
        }

        public void ReloadForDate(DateTime date)
        {
            _selectedDate = date.Date;
            _btnDate.Text = _selectedDate.ToString("dd/MM/yyyy");
            _selectedBill = null;
            _selectedBillLines.Clear();
            _btnReprint.Enabled = false;

            _data = _statsService.LoadForCurrentUser(_selectedDate);
            RenderSummary();
            RenderActiveTab(true);
            RenderDetailPanel();
            PerformLayout();
        }

        internal int FindBillIndexByIdForTest(string billId)
        {
            if (_data == null || _data.Bills == null || string.IsNullOrEmpty(billId))
                return -1;
            for (int i = 0; i < _data.Bills.Count; i++)
            {
                if (string.Equals(_data.Bills[i].Id, billId, StringComparison.Ordinal))
                    return i;
            }
            return -1;
        }

        internal void TriggerReprintForTest()
        {
            DoReprintSelectedBill();
        }

        private void SwitchTab(TouchStatsTab tab)
        {
            _activeTab = tab;
            RenderActiveTab(true);
            PerformLayout();
            _tableHeader.Invalidate();
        }

        private void RenderSummary()
        {
            bool isUsd = _statsService.IsUsdMode();
            TouchStatsSummary s = _data != null && _data.Summary != null ? _data.Summary : new TouchStatsSummary();
            _lblValTienMat.Text = TouchStatsCalculator.FormatMoney(s.TienMat, isUsd);
            _lblValChuyenKhoan.Text = TouchStatsCalculator.FormatMoney(s.ChuyenKhoan, isUsd);
            _lblValTruTichLuy.Text = TouchStatsCalculator.FormatMoney(s.TruTichLuy, isUsd);
            _lblValVoucher.Text = TouchStatsCalculator.FormatMoney(s.Voucher, isUsd);
            _lblValThuChi.Text = TouchStatsCalculator.FormatMoney(s.ThuChi, isUsd);
            _lblValAtm.Text = TouchStatsCalculator.FormatMoney(s.The, isUsd);
            _lblValTheTraTruoc.Text = TouchStatsCalculator.FormatMoney(s.TheTraTruoc, isUsd);
            _lblValCongNo.Text = TouchStatsCalculator.FormatMoney(s.CongNo, isUsd);
            _lblValTong.Text = TouchStatsCalculator.FormatMoney(s.Tong, isUsd);
        }

        private void RenderActiveTab(bool resetPage)
        {
            StyleTabButton(_btnTabBills, _activeTab == TouchStatsTab.Bills);
            StyleTabButton(_btnTabCashFlow, _activeTab == TouchStatsTab.CashFlows);
            StyleTabButton(_btnTabItems, _activeTab == TouchStatsTab.Items);

            if (_activeTab == TouchStatsTab.Bills)
                RenderBillsTab(resetPage);
            else if (_activeTab == TouchStatsTab.CashFlows)
                RenderCashFlowsTab(resetPage);
            else
                RenderItemsTab(resetPage);
        }

        private static void StyleTabButton(TouchButton btn, bool active)
        {
            btn.FillColor = active ? TouchPalette.StatsTabActiveBack : TouchPalette.StatsTabInactiveBack;
            btn.IsSelected = active;
            btn.Invalidate();
        }

        private void RenderBillsTab(bool resetPage)
        {
            bool isUsd = _statsService.IsUsdMode();
            _listGrid.ShowSettingsButton = true;
            _listGrid.SurfaceBackColor = TouchPalette.StatsListSurface;
            _listGrid.CellGap = 5;
            _listGrid.ColumnWeights = null;
            _listGrid.ColumnRightAlign = null;
            ApplyBillsGridConfig();
            _listGrid.EmptyText = "Không có hóa đơn nào trong ngày.";

            List<TouchStatsBillRow> bills = _data != null && _data.Bills != null ? _data.Bills : new List<TouchStatsBillRow>();
            var tiles = new List<TouchGridTile>(bills.Count);
            for (int i = 0; i < bills.Count; i++)
            {
                TouchStatsBillRow b = bills[i];
                bool selected = _selectedBill != null && string.Equals(b.Id, _selectedBill.Id, StringComparison.Ordinal);
                string totalText = _canViewPrice ? TouchStatsCalculator.FormatMoney(b.TongCong, isUsd) : "";
                tiles.Add(new TouchGridTile
                {
                    Tag = b,
                    IsItemRow = true,
                    IsSelected = selected,
                    Title = b.Name ?? "",
                    Subtitle = b.TableName ?? "",
                    RightTopText = totalText,
                    BackColor = selected ? TouchPalette.StatsBillSelectedBack : TouchPalette.StatsBillTileBack,
                    BorderColor = TouchPalette.TableTileBorder,
                    PreserveBackColor = selected,
                    ColumnValues = BuildStatsBillColumnValues(b, totalText)
                });
            }
            _listGrid.SetItems(tiles, resetPage);
        }

        private void RenderCashFlowsTab(bool resetPage)
        {
            bool isUsd = _statsService.IsUsdMode();
            _listGrid.ShowSettingsButton = false;
            _listGrid.ApplyGridConfig(null);
            _listGrid.SurfaceBackColor = TouchPalette.BillSurface;
            _listGrid.CellGap = 1;
            _listGrid.ColumnWeights = CashFlowColWeights;
            _listGrid.ColumnRightAlign = CashFlowColRight;
            _listGrid.Columns = 1;
            _listGrid.Rows = TableGridRows;
            _listGrid.EmptyText = "Không có phiếu thu chi nào trong ngày.";

            List<TouchStatsCashFlowRow> rows = _data != null && _data.CashFlows != null ? _data.CashFlows : new List<TouchStatsCashFlowRow>();
            var tiles = new List<TouchGridTile>(rows.Count);
            for (int i = 0; i < rows.Count; i++)
            {
                TouchStatsCashFlowRow c = rows[i];
                tiles.Add(new TouchGridTile
                {
                    Tag = c,
                    Cells = new[]
                    {
                        c.Name ?? "",
                        c.ObjectName ?? "",
                        c.Description ?? "",
                        TouchStatsCalculator.FormatMoney(c.Thu, isUsd),
                        TouchStatsCalculator.FormatMoney(c.Chi, isUsd)
                    }
                });
            }
            _listGrid.SetItems(tiles, resetPage);
        }

        private void RenderItemsTab(bool resetPage)
        {
            bool isUsd = _statsService.IsUsdMode();
            _listGrid.ShowSettingsButton = false;
            _listGrid.ApplyGridConfig(null);
            _listGrid.SurfaceBackColor = TouchPalette.BillSurface;
            _listGrid.CellGap = 1;
            _listGrid.ColumnWeights = ItemColWeights;
            _listGrid.ColumnRightAlign = ItemColRight;
            _listGrid.Columns = 1;
            _listGrid.Rows = TableGridRows;
            _listGrid.EmptyText = "Không có mặt hàng bán nào trong ngày.";

            List<TouchStatsItemRow> items = _data != null && _data.Items != null ? _data.Items : new List<TouchStatsItemRow>();
            var tiles = new List<TouchGridTile>(items.Count);
            for (int i = 0; i < items.Count; i++)
            {
                TouchStatsItemRow it = items[i];
                tiles.Add(new TouchGridTile
                {
                    Tag = it,
                    Cells = new[]
                    {
                        it.ProductCode ?? "",
                        it.ItemName ?? "",
                        it.UnitName ?? "",
                        NumberInput.FormatForDisplay(it.Quantity, 2, true),
                        _canViewPrice ? TouchStatsCalculator.FormatMoney(it.UnitPrice, isUsd) : "",
                        _canViewPrice ? NumberInput.FormatForDisplay(it.DiscountRate, 2, true) : "",
                        _canViewPrice ? TouchStatsCalculator.FormatMoney(it.Amount, isUsd) : ""
                    }
                });
            }
            _listGrid.SetItems(tiles, resetPage);
        }

        private void OnListTileTapped(object sender, TouchTileTapEventArgs e)
        {
            if (_activeTab != TouchStatsTab.Bills)
                return;
            var bill = e.Tile != null ? e.Tile.Tag as TouchStatsBillRow : null;
            if (bill == null)
                return;
            _selectedBill = bill;
            _selectedBillLines = _statsService.LoadBillLines(bill.Id) ?? new List<ServiceOrderLine>();
            _btnReprint.Enabled = true;
            RenderBillsTab(false);
            RenderDetailPanel();
        }

        private void RenderDetailPanel()
        {
            bool isUsd = _statsService.IsUsdMode();
            if (_selectedBill == null)
            {
                _lblDetailNo.Text = "SỐ";
                _lblDetailGuests.Text = "SỐ KHÁCH   0";
                _lblDetailTime.Text = "GIỜ   :   :";
                _lblDetailTable.Text = "BÀN";
                _lblDetailTotal.Text = "0";
                _detailLineGrid.SetItems(new List<TouchGridTile>(), true);
                return;
            }

            string startStr = _selectedBill.BatDau.HasValue ? _selectedBill.BatDau.Value.ToString("HH:mm") : "--:--";
            DateTime? endVal = _selectedBill.KetThuc ?? _selectedBill.GioThanhToan;
            string endStr = endVal.HasValue ? endVal.Value.ToString("HH:mm") : "--:--";

            _lblDetailNo.Text = "SỐ  " + (_selectedBill.Name ?? "");
            _lblDetailGuests.Text = "SỐ KHÁCH  " + _selectedBill.SoKhach;
            _lblDetailTime.Text = "GIỜ  " + startStr + " : " + endStr;
            _lblDetailTable.Text = "BÀN: " + (_selectedBill.TableName ?? "");
            _lblDetailTotal.Text = _canViewPrice
                ? TouchStatsCalculator.FormatMoney(_selectedBill.TongCong, isUsd)
                : "";

            var tiles = new List<TouchGridTile>(_selectedBillLines.Count);
            for (int i = 0; i < _selectedBillLines.Count; i++)
            {
                ServiceOrderLine l = _selectedBillLines[i];
                string note = ServiceOrderItemRules.FormatLineNote(l);
                string unitPriceStr = _canViewPrice && !l.IsComboChild
                    ? TouchStatsCalculator.FormatMoney(l.UnitPrice, isUsd)
                    : "";
                string subtitle = BuildLineSubtitle(unitPriceStr, note);
                string qtyStr = NumberInput.FormatForDisplay(l.Quantity, 2, true);
                string nameStr = ServiceOrderItemRules.FormatLineDisplayName(l);
                string amountStr = _canViewPrice ? TouchStatsCalculator.FormatMoney(l.Amount, isUsd) : "";
                string discStr = _canViewPrice && l.DiscountRate > 0m
                    ? "-" + NumberInput.FormatForDisplay(l.DiscountRate, 2, true) + "%"
                    : "";

                tiles.Add(new TouchGridTile
                {
                    Tag = l,
                    IsLineRow = true,
                    LeftColText = qtyStr,
                    Title = nameStr,
                    Subtitle = subtitle,
                    RightTopText = amountStr,
                    RightBottomText = discStr,
                    ForeColor = l.IsPromoGift ? TouchPalette.PromoFore : TouchPalette.TextDark,
                    HasStatusForeColor = l.IsPromoGift,
                    ColumnValues = BuildStatsLineColumnValues(unitPriceStr, qtyStr, nameStr, note, discStr, amountStr)
                });
            }
            _detailLineGrid.SetItems(tiles, true);
        }

        private static string BuildLineSubtitle(string unitPriceStr, string note)
        {
            bool hasPrice = !string.IsNullOrEmpty(unitPriceStr);
            bool hasNote = !string.IsNullOrWhiteSpace(note);
            if (hasPrice && hasNote)
                return unitPriceStr + " · " + note.Trim();
            if (hasPrice)
                return unitPriceStr;
            return hasNote ? note.Trim() : "";
        }

        private void DoPickDate()
        {
            DateTime? picked = TouchDatePickerDialog.Ask(this, _selectedDate, _serverDate, SuppressPopup);
            if (!picked.HasValue)
                return;
            ReloadForDate(picked.Value.Date);
        }

        private void DoPrintShiftReport()
        {
            if (_shiftPrintCoordinator.IsBusy)
                return;

            DateTime now = _statsService.GetServerTimestamp();
            _shiftPrintCoordinator.Print(
                this,
                _btnPrintReport,
                _session.DatabasePath,
                _session,
                _data,
                now,
                SuppressPopup,
                PrintOutputHandlerForTest,
                PrintTemplatePickerForTest,
                PrintTemplateLoaderForTest,
                delegate (string msg) { LastPrintMessageForTest = msg; });
        }

        private void DoReprintSelectedBill()
        {
            if (_selectedBill == null || string.IsNullOrEmpty(_selectedBill.Id))
            {
                Warn(TouchStatsConstants.SelectBillFirstMessage);
                return;
            }
            if (_invoicePrintCoordinator.IsBusy)
                return;

            TempPrintPrepareResult prep = _tableService.PrepareReprintPaidBill(_selectedBill.Id, null);
            if (prep.NeedsReLogin)
            {
                UserSession verified = ReLoginOverrideForTest != null
                    ? ReLoginOverrideForTest(prep.RequiredFunctionId, "In lại bill")
                    : TouchReLoginDialog.Ask(this, _session.DatabasePath, prep.RequiredFunctionId, "In lại bill", SuppressPopup);
                if (verified == null)
                {
                    if (SuppressPopup && ReLoginOverrideForTest == null)
                        Warn(prep.ErrorMessage);
                    return;
                }
                prep = _tableService.PrepareReprintPaidBill(_selectedBill.Id, verified);
            }
            if (!prep.Ok)
            {
                Warn(prep.ErrorMessage);
                return;
            }

            Func<IWin32Window, IList<PrintTemplateRecord>, PrintSelectionResult> picker = PrintTemplatePickerForTest;
            if (picker == null && SystemConfig.LuaChonMauKhiIn)
            {
                picker = delegate (IWin32Window owner, IList<PrintTemplateRecord> ordered)
                {
                    PrintTemplateRecord def = ordered != null && ordered.Count > 0 ? ordered[0] : null;
                    return TouchPrintTemplatePickerDialog.Ask(owner, ordered, def, SuppressPopup);
                };
            }

            IKitchenPrinterStore store = KitchenPrinterStoreForTest ?? KitchenPrintCoordinator.CreateDefaultPrinterStore();
            _invoicePrintCoordinator.ReprintPaidBill(
                this,
                _btnReprint,
                _session.DatabasePath,
                _session,
                prep.Document,
                store,
                PrintOutputHandlerForTest,
                picker,
                PrintTemplateLoaderForTest,
                delegate (string msg) { LastPrintMessageForTest = msg; });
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
                Close();
        }
    }
}
