using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.MilkTea;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    internal sealed partial class TouchOrderForm
    {
        private void WireEvents()
        {
            _btnCancelBill.Click += delegate { ClearLineSelection(); DoCancelBill(); };
            _btnCheckItems.Click += delegate { ClearLineSelection(); DoCheckItems(); };
            _btnDiscount.Click += delegate { ClearLineSelection(); DoApplyGroupDiscount(); };
            _btnMoveTable.Click += delegate { ClearLineSelection(); DoMoveTable(); };
            _btnMergeTable.Click += delegate { ClearLineSelection(); DoMergeTable(); };
            _btnSplitTable.Click += delegate { ClearLineSelection(); DoSplitTable(); };
            _btnKitchen.Click += delegate { ClearLineSelection(); DoKitchenPrint(false); };
            _btnPay.Click += delegate { ClearLineSelection(); DoPay(); };
            _btnSearch.Click += delegate { ClearLineSelection(); DoOpenSearchDialog(); };
            _btnClose.Click += delegate { DoCloseWindow(); };

            _btnLinePlus.Click += delegate { DoIncreaseSelected(1m); };
            _btnLineMinus.Click += delegate { DoReduceSelected(1m, true); };
            _btnLineDelete.Click += delegate { DoDeleteSelected(); };
            _btnLineMore.Click += delegate { DoOpenLineMoreDialog(); };

            _lineGrid.TileTapped += OnLineTileTapped;
            _lineGrid.EmptyAreaTapped += delegate { ClearLineSelection(); };
            _groupGrid.TileTapped += OnGroupTileTapped;
            _groupGrid.EmptyAreaTapped += delegate { ClearLineSelection(); };
            _itemGrid.TileTapped += OnItemTileTapped;
            _itemGrid.EmptyAreaTapped += delegate { ClearLineSelection(); };

            AttachOutsideTapHide(_leftCol);
            AttachOutsideTapHide(_totalsPanel);
            AttachOutsideTapHide(_groupCol);
            AttachOutsideTapHide(_itemCol);
            AttachOutsideTapHide(_billHeader);
            WireCustomerEvents();
            WireCounterEvents();
        }

        private void AttachOutsideTapHide(Control container)
        {
            container.MouseDown += delegate { ClearLineSelection(); };
            foreach (Control child in container.Controls)
            {
                if (child is Label)
                    child.MouseDown += delegate { ClearLineSelection(); };
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (!_previewMode && _table != null && _bill != null && SystemConfig.HeThongChayNhieuMayTram)
                _lockRenewTimer.Start();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            StopAndUnlock();
            base.OnFormClosing(e);
        }

        private void DoCloseWindow()
        {
            ClearLineSelection();
            TryAutoKitchenPrint();
            Close();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                e.Handled = true;
                DoCloseWindow();
            }
        }

        internal void PressEscapeForTest() { OnKeyDown(new KeyEventArgs(Keys.Escape)); }

        private void StopAndUnlock()
        {
            if (_lockRenewTimer.Enabled)
                _lockRenewTimer.Stop();
            if (!_unlocked && !_previewMode && _table != null)
            {
                _unlocked = true;
                try { _service.UnlockTable(_table.Id); } catch { }
            }
        }

        private void SelectTableByNameForPreview(string tableName)
        {
            if (string.IsNullOrEmpty(tableName))
                return;
            List<ServiceTableInfo> tables = _service.LoadTables();
            ServiceTableInfo match = tables.Find(t => string.Equals(t.Name, tableName, StringComparison.OrdinalIgnoreCase));
            if (match == null)
                return;
            _table = match;
            ServiceOpResult sel = _service.SelectTable(match.Id);
            if (sel.Ok && sel.Bill != null)
            {
                _bill = sel.Bill;
            }
            else if (sel.Ok)
            {
                ServiceOpResult open = _service.OpenTable(match.Id, true);
                if (open.Ok)
                    _bill = open.Bill;
            }
            if (_table != null)
            {
                try { _service.UnlockTable(_table.Id); } catch { }
            }
            RenderItems(false);
            RenderBill();
        }

        private void LoadCatalog()
        {
            _groups.Clear();
            List<ProductGroupRow> loadedGroups = _service.LoadMenuGroups();
            if (loadedGroups != null)
                _groups.AddRange(loadedGroups);

            _allItems.Clear();
            List<ServiceMenuItem> loadedItems = LoadMenuItemsWithMilkTea();
            if (loadedItems != null)
                _allItems.AddRange(loadedItems);

            // Bỏ ô "Tất cả": mở màn chọn sẵn nhóm đầu tiên như bản gốc.
            if (string.IsNullOrEmpty(_selectedGroupId)
                || !_groups.Exists(g => string.Equals(g.Id, _selectedGroupId, StringComparison.Ordinal)))
            {
                _selectedGroupId = _groups.Count > 0 ? _groups[0].Id : "";
            }

            RenderGroups();
            RenderItems(true);
        }

        private void RenderGroups()
        {
            var tiles = new List<TouchGridTile>(_groups.Count);
            for (int i = 0; i < _groups.Count; i++)
            {
                ProductGroupRow g = _groups[i];
                Color fill = TouchPalette.ResolveDataColor(g.ColorArgb, TouchPalette.DefaultGroupBack);
                tiles.Add(new TouchGridTile
                {
                    Tag = g.Id,
                    Title = g.Name ?? "",
                    BackColor = fill,
                    ForeColor = TouchPalette.ReadableForeColor(fill),
                    IsSelected = string.Equals(g.Id, _selectedGroupId, StringComparison.Ordinal),
                    PreserveBackColor = TouchPalette.HasDataColor(g.ColorArgb),
                    ColumnValues = BuildGroupColumnValues(g)
                });
            }
            _groupGrid.SetItems(tiles, false);
        }

        private void RenderItems(bool resetPage)
        {
            _filteredItems.Clear();
            List<ServiceMenuItem> filtered = ServiceOrderItemRules.FilterItemsByGroup(_allItems, _groups, _selectedGroupId);
            _filteredItems.AddRange(filtered);

            string priceLevelId = ResolveActivePriceLevelId();
            var tiles = new List<TouchGridTile>(_filteredItems.Count);
            for (int i = 0; i < _filteredItems.Count; i++)
            {
                ServiceMenuItem item = _filteredItems[i];
                Color fill = item.TempLocked
                    ? TouchPalette.TempLockedItemBack
                    : TouchPalette.ResolveDataColor(item.ColorArgb, TouchPalette.DefaultItemBack);
                decimal price = OrderCalculator.ResolveAreaPrice(item, priceLevelId);
                string priceText = item.TempLocked
                    ? "Tạm khóa"
                    : (_canViewPrice
                        ? (item.IsMilkTeaProduct
                            ? MilkTeaMenuBuilder.FormatPriceText(item, priceLevelId, 0)
                            : NumberInput.FormatForDisplay(price, 0, true))
                        : "");

                // Ô món một hàng ngang: tên căn trái (đậm), giá căn phải (đậm) như ảnh gốc.
                tiles.Add(new TouchGridTile
                {
                    Tag = item,
                    IsItemRow = true,
                    Title = item.Name ?? "",
                    RightTopText = priceText,
                    BackColor = fill,
                    ForeColor = TouchPalette.ReadableForeColor(fill),
                    IsMuted = item.TempLocked,
                    PreserveBackColor = item.TempLocked || TouchPalette.HasDataColor(item.ColorArgb),
                    ColumnValues = BuildItemColumnValues(item, priceText)
                });
            }
            _itemGrid.SetItems(tiles, resetPage);
        }

        private void RenderBill()
        {
            SyncCounterContext();
            _btnCheckItems.Visible = ShowCheckItemsButton;
            if (_bill == null)
            {
                _lblDate.Text = "NGÀY --";
                _lblBillNo.Text = "SỐ --";
                _lblTable.Text = "BÀN " + (_table != null ? (_table.Name ?? "") : "--");
                _lblGuestsVal.Text = "0";
                _lblCustomerVal.Text = "Khách lẻ";
                _lblTienHangVal.Text = "0";
                _lblGiamGiaPct.Text = "0";
                _lblGiamGiaVal.Text = "0";
                _lblTongCongVal.Text = "0";
                _lineGrid.SetItems(new List<TouchGridTile>(), true);
                _selectedLineId = null;
                SyncLineActionOverlay();
                UpdateCounterHeaderDisplay();
                PerformLayout();
                AdjustCounterLayoutIfCounterMode();
                return;
            }

            _lblDate.Text = "NGÀY " + _bill.Ngay.ToString("dd/MM/yyyy");
            _lblBillNo.Text = "SỐ " + (_bill.Name ?? "");
            _lblTable.Text = "BÀN " + (!string.IsNullOrEmpty(_bill.TableName) ? _bill.TableName : (_table != null ? _table.Name : ""));
            _lblGuestsVal.Text = Math.Max(1, _bill.GuestCount).ToString();
            string custName = string.IsNullOrWhiteSpace(_bill.CustomerName) ? "Khách lẻ" : _bill.CustomerName.Trim();
            _lblCustomerVal.Text = custName;

            var lineTiles = new List<TouchGridTile>(_bill.Lines.Count);
            bool selectionStillExists = false;
            for (int i = 0; i < _bill.Lines.Count; i++)
            {
                ServiceOrderLine l = _bill.Lines[i];
                if (IsHiddenMilkTeaToppingRow(l))
                    continue;
                bool selected = !string.IsNullOrEmpty(_selectedLineId)
                    && string.Equals(l.Id, _selectedLineId, StringComparison.Ordinal);
                if (selected)
                    selectionStillExists = true;

                string note = ServiceOrderItemRules.FormatLineNote(l);
                string unitPriceStr = _canViewPrice && !l.IsComboChild
                    ? NumberInput.FormatForDisplay(l.UnitPrice, 0, true)
                    : "";
                string subtitle = BuildLineSubtitle(unitPriceStr, note);

                string qtyStr = NumberInput.FormatForDisplay(l.Quantity, 2, true);
                string nameStr = ServiceOrderItemRules.FormatLineDisplayName(l);
                string amountStr = _canViewPrice ? NumberInput.FormatForDisplay(l.Amount, 0, true) : "";
                string discStr = _canViewPrice && l.DiscountRate > 0m
                    ? "-" + NumberInput.FormatForDisplay(l.DiscountRate, 2, true) + "%"
                    : "";

                lineTiles.Add(new TouchGridTile
                {
                    Tag = l,
                    IsLineRow = true,
                    IsSelected = selected,
                    LeftColText = qtyStr,
                    Title = nameStr,
                    Subtitle = subtitle,
                    RightTopText = amountStr,
                    RightBottomText = discStr,
                    ForeColor = l.IsPromoGift
                        ? TouchPalette.PromoFore
                        : (l.Quantity < 0m ? TouchPalette.TotalHighlightFore : TouchPalette.TextDark),
                    HasStatusForeColor = l.IsPromoGift || l.Quantity < 0m,
                    ColumnValues = BuildLineColumnValues(unitPriceStr, qtyStr, nameStr, note, discStr, amountStr)
                });
            }
            if (!selectionStillExists)
                _selectedLineId = null;

            _lineGrid.SetItems(lineTiles, false);
            SyncLineActionOverlay();

            if (_canViewPrice)
            {
                _lblTienHangVal.Text = NumberInput.FormatForDisplay(_bill.TienHang, 0, true);
                _lblGiamGiaPct.Text = NumberInput.FormatForDisplay(_bill.TileGiamGia, 2, true);
                _lblGiamGiaVal.Text = NumberInput.FormatForDisplay(_bill.TienGiamGia, 0, true);
                if (_bill.PhiDichVu != 0m || _bill.TienThue != 0m)
                {
                    _lblExtraCap.Text = "PHÍ / THUẾ";
                    _lblExtraVal.Text = NumberInput.FormatForDisplay(_bill.PhiDichVu + _bill.TienThue, 0, true);
                }
                _lblTongCongVal.Text = NumberInput.FormatForDisplay(_bill.TongCong, 0, true);
            }
            UpdateCounterHeaderDisplay();
            PerformLayout();
            AdjustCounterLayoutIfCounterMode();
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

        private void OnGroupTileTapped(object sender, TouchTileTapEventArgs e)
        {
            ClearLineSelection();
            string gid = e.Tile != null ? (e.Tile.Tag as string ?? "") : "";
            _selectedGroupId = gid;
            RenderGroups();
            RenderItems(true);
        }

        private void OnLineTileTapped(object sender, TouchTileTapEventArgs e)
        {
            var line = e.Tile != null ? e.Tile.Tag as ServiceOrderLine : null;
            ServiceOrderLine editable = _bill != null
                ? ServiceOrderItemRules.ResolveEditableParentLine(_bill.Lines, line)
                : null;
            if (editable == null)
            {
                ClearLineSelection();
                return;
            }
            // Chạm lại chính dòng đang chọn -> bỏ chọn và ẩn 4 nút.
            if (string.Equals(_selectedLineId, editable.Id, StringComparison.Ordinal))
            {
                ClearLineSelection();
                return;
            }
            _selectedLineId = editable.Id;
            RenderBill();
        }

        private void OnItemTileTapped(object sender, TouchTileTapEventArgs e)
        {
            ClearLineSelection();
            var item = e.Tile != null ? e.Tile.Tag as ServiceMenuItem : null;
            HandleItemTapped(item);
        }

        internal int FindItemVisibleIndexForTest(string productId)
        {
            for (int i = 0; i < _filteredItems.Count; i++)
            {
                if (string.Equals(_filteredItems[i].Id, productId, StringComparison.Ordinal))
                    return i;
            }
            return -1;
        }

        internal int FindGroupIndexForTest(string groupId)
        {
            for (int i = 0; i < _groups.Count; i++)
            {
                if (string.Equals(_groups[i].Id, groupId, StringComparison.Ordinal))
                    return i;
            }
            return -1;
        }

        private void HandleItemTapped(ServiceMenuItem item)
        {
            if (TryAddMilkTeaItem(item))
                return;
            ServiceAddItemPlan plan = ServiceOrderItemRules.PlanAddItem(
                IsReadyToAddItem(),
                item,
                ResolveActivePriceLevelId(),
                true);
            if (!plan.CanProceed)
            {
                ShowWarning(plan.BlockMessage);
                return;
            }

            decimal qty = 1m;
            decimal? customPrice = null;
            string customName = null;
            string customUnitId = null;
            string itemNote = "";

            // Thứ tự hỏi đúng theo mã gốc:
            // (a) món mở: tên và giá; (b) nhập số lượng (+ ghi chú) nếu bật cấu hình; (c) món thời giá: đơn giá; (d) chọn mức giá.
            if (plan.PromptKind == ServiceAddItemPromptKind.OpenItem)
            {
                TouchOpenItemResult openRes = TouchOpenItemDialog.Ask(this, item, _service.LoadUnits());
                if (openRes == null)
                    return;
                customName = openRes.ItemName;
                customPrice = openRes.UnitPrice;
                customUnitId = openRes.UnitId;
            }

            if (plan.AskQuantity)
            {
                TouchNumpadResult qtyRes = TouchNumpadDialog.AskWithNote(this, new TouchNumpadRequest
                {
                    Title = "NHẬP SỐ LƯỢNG",
                    Subtitle = customName ?? item.Name ?? "",
                    InitialValue = 1m,
                    MinValue = 0.01m,
                    MaxValue = 99999m,
                    AllowDecimal = true,
                    DecimalPlaces = 2,
                    ShowNote = true,
                    DatabasePath = _session.DatabasePath
                }, SuppressPopup);
                if (qtyRes == null)
                    return;
                qty = qtyRes.Value;
                itemNote = qtyRes.Note ?? "";
            }

            if (plan.PromptKind == ServiceAddItemPromptKind.PriceByTime)
            {
                decimal? enteredPrice = TouchNumpadDialog.Ask(this, new TouchNumpadRequest
                {
                    Title = "NHẬP ĐƠN GIÁ",
                    Subtitle = item.Name ?? "",
                    InitialValue = plan.DefaultPrice,
                    MinValue = 0m,
                    MaxValue = 999999999m,
                    AllowDecimal = true,
                    DecimalPlaces = 2
                }, SuppressPopup);
                if (!enteredPrice.HasValue)
                    return;
                customPrice = enteredPrice.Value;
            }
            else if (plan.PromptKind == ServiceAddItemPromptKind.PriceChoice)
            {
                decimal? picked = PriceChoiceOverrideForTest != null
                    ? PriceChoiceOverrideForTest(item)
                    : TouchPriceChoiceDialog.Ask(this, item, plan.DefaultPrice, SuppressPopup);
                if (!picked.HasValue)
                    return;
                customPrice = picked.Value;
            }

            ServiceOpResult res = ExecuteAddOrOpenCounterNormalItem(
                item.Id, qty, customPrice, customName, customUnitId, itemNote);
            if (!res.Ok)
            {
                ShowWarning(res.ErrorMessage);
                return;
            }

            _bill = res.Bill;
            RenderBill();
            NotifyPoleDisplayItemAdded(item, qty, customPrice, customName);
            if (!string.IsNullOrEmpty(res.PromotionWarning))
                ShowWarning(res.PromotionWarning);
        }

        private void ShowWarning(string message)
        {
            LastWarningForTest = message;
            if (!SuppressPopup)
                Msg.Warning(this, message);
        }
    }
}
